using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HuyenLo.Probes.UI;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        CombatView combat;

        void RegisterCombat()
        {
            var client = network.ClientManager;
            client.RegisterBroadcast<MobMovement>((s, _) => { if (s.epoch == epoch) combat?.Move(s); });
            client.RegisterBroadcast<MobDeltaSnapshot>((s, _) => { if (s.epoch == epoch) combat?.Apply(s); });
            client.RegisterBroadcast<CombatOwner>((s, _) => { if (s.epoch == epoch) combat?.Vitals(s); });
            client.RegisterBroadcast<JourneySession>((s, _) => {
                if (s.epoch != epoch || economy == null) return;
                economy.journey = s;
#if HUYENLO_SMOKE
                Debug.Log($"JOURNEY epoch={s.epoch} points={s.points} normal={s.normal} linh={s.linh} bosses={s.bosses} quests={s.quests} chapters={s.chapters} wins={s.wins}");
#endif
            });
            client.RegisterBroadcast<CastEvent>((s, _) => { if (s.epoch == epoch) combat?.Play(s); });
            client.RegisterBroadcast<DamagePopupRpc>((s, _) => { if (s.epoch == epoch) combat?.Damage(s); });
            client.RegisterBroadcast<BossPatternEvent>((s, _) => { if (s.epoch == epoch) combat?.Warn(s); });
        }

        sealed partial class CombatView
        {
            readonly FishNetRuntimeBridge bridge;
            readonly OnlineZone zone;
            readonly uint owner;
            readonly PlayerActorRig rig;
            readonly BambooProbeMotor motor;
            readonly Material material;
            readonly Combat.Mob[] mobs;
            readonly ArenaWorldHudOverlay.MobEntry[] bars;
            readonly BambooProbeMobDefinition[] definitions;
            readonly MobSample[] samples;
            readonly uint[] ticks, motionTicks;
            readonly RectTransform canvas;
            CombatOwner self;
            float diedAt;

            internal void Dress(PublicPlayer p) => rig.Configure(zone.avatar.Appearances, zone.skills,
                material, p.outfit, p.head, p.bow, p.armed, localPlayer: true);

            internal CombatView(FishNetRuntimeBridge bridge, PublicPlayer player)
            {
                this.bridge = bridge;
                owner = player.spawn;
                zone = bridge.zone;
                canvas = bridge.hud.canvas;
                definitions = zone.mobs.Select(m => zone.species.First(d => d.id == m.definitionId)).ToArray();
                samples = new MobSample[zone.mobs.Length];
                mobs = new Combat.Mob[samples.Length];
                bars = new ArenaWorldHudOverlay.MobEntry[samples.Length];
                ticks = new uint[samples.Length];
                motionTicks = new uint[samples.Length];
                motor = zone.avatar.GetComponent<BambooProbeMotor>();
                material = zone.avatar.GetComponentInChildren<SpriteRenderer>(true)?.sharedMaterial;
                // Keep the existing prediction anchor and profile visuals. Render both actors with the same rig.
                foreach (var r in zone.avatar.GetComponentsInChildren<SpriteRenderer>(true)) r.forceRenderingOff = true;
                rig = new GameObject("OwnerRig").AddComponent<PlayerActorRig>();
                rig.transform.SetParent(zone.avatar.transform, false);
                rig.Configure(zone.avatar.Appearances, zone.skills, material, player.outfit, player.head, player.bow, player.armed, localPlayer: true);
                BuildHud();
            }

            // Unreliable motion must never suppress a delayed reliable death or state change.
            internal void Move(MobMovement update)
            {
                foreach (var m in update.changes)
                {
                    int i = m.slot;
                    if ((uint)i >= samples.Length || samples[i].life != m.life || update.tick <= motionTicks[i]) continue;
                    motionTicks[i] = update.tick;
                    samples[i].point = m.point;
                }
            }

            internal void Apply(MobDeltaSnapshot update)
            {
                float now = Time.unscaledTime;
                foreach (var s in update.mobs)
                {
                    int i = s.slot;
                    if ((uint)i >= samples.Length || ticks[i] > update.tick || s.life < samples[i].life) continue;
                    ticks[i] = update.tick;
                    var previous = samples[i];
                    if (s.life != previous.life || (s.hp > 0) != (previous.hp > 0)) countDirty = true;
                    samples[i] = s;
                    if (s.life == previous.life && motionTicks[i] > update.tick) samples[i].point = previous.point;
                    else motionTicks[i] = update.tick;
                    var m = mobs[i];
                    if (m == null) continue;
                    if (s.life != previous.life) { Reset(i); continue; }
                    if (s.hp <= 0 && previous.hp > 0) m.deathAt = now;
                    if (s.hp < previous.hp)
                    {
                        m.hitAt = now;
                        m.hitDirection = -m.facing;
                        int skill = (s.effects >> MobSample.ImpactShift) - 1;
                        if (skill >= 0 && zone.skills) m.view.ShowSkillImpact(zone.skills.ImpactClip(skill));
                    }
                    if (s.state == (byte)Combat.MobState.Attack && previous.state != s.state)
                    {
                        m.actionAt = now;
                        m.aim = Target(s.target, s.position);
                        m.ranged = s.ranged;
                        if (m.ranged)
                        {
                            m.flight ??= new Combat.HomingFlight();
                            m.flight.Start(s.position + Vector2.up * .8f, m.aim);
                        }
                    }
                }
            }

            Vector2 Target(uint spawn, Vector2 fallback) =>
                (spawn == owner ? (Vector2)motor.transform.position :
                    bridge.peers.TryGetValue(spawn, out var peer) ? (Vector2)peer.Position : fallback) + Vector2.up * .8f;

            void Reset(int i)
            {
                var s = samples[i];
                var config = zone.mobs[i];
                var def = definitions[i];
                var view = mobs[i]?.view ?? BambooProbeMobPreview.CreateNetworkView(zone.transform, def, zone.combat, material);
                view.ResetPreview();
                mobs[i] = new Combat.Mob { view = view, position = s.position, life = s.life, level = config.level,
                    element = (s.effects & MobSample.IceBar) != 0 ? Combat.MobElement.Ice : Combat.MobElement.Fire,
                    linhBien = s.linh, stats = Combat.BuildMobStats(def, config.level, s.linh, zone.combat),
                    deathAt = -100, animationOffset = i * .17f };
            }

            void PresentMobs(float now)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    var s = samples[i];
                    if (s.life == 0) continue;
                    Vector2 vp = bridge.view.WorldToViewportPoint(s.position);
                    bool visible = vp.x >= -.15f && vp.x <= 1.15f && vp.y >= -.3f && vp.y <= 1.2f;
                    if (!visible)
                    {
                        bars[i]?.Hide();
                        if (mobs[i] != null) mobs[i].view.gameObject.SetActive(false);
                        continue;
                    }
                    if (mobs[i] == null) Reset(i);
                    var m = mobs[i];
                    m.view.gameObject.SetActive(true);
                    m.hp = s.hp;
                    m.state = (Combat.MobState)s.state;
                    m.position = Vector2.Lerp(m.position, s.position, 1 - Mathf.Exp(-24 * Time.unscaledDeltaTime));
                    m.view.transform.position = m.position;
                    m.facing = m.attackFacing = s.left ? -1 : 1;
                    m.aim = Target(s.target, s.position);
                    m.effectReleased = now - m.actionAt > .25f;
                    m.frozenUntil = (s.effects & 2) != 0 ? now + 1 : 0;
                    m.burnUntil = (s.effects & 1) != 0 ? now + 1 : 0;
                    m.view.PresentCombat(m, now, zone.combat.mobLock, (s.effects & 8) != 0);
                    if (m.hp <= 0) { bars[i]?.Hide(); continue; }
                    if (bars[i] == null)
                    {
                        bars[i] = ArenaWorldHudOverlay.CreateMobEntry(controls, zone.theme);
                        bars[i].root.localScale = Vector3.one * .75f;
                        bars[i].root.SetAsFirstSibling();
                    }
                    string status = (s.effects & 2) != 0 ? "Đóng Băng" : (s.effects & 4) != 0 ? "Làm Chậm" :
                        (s.effects & 1) != 0 ? "Bỏng" : (s.effects & 8) != 0 ? "Cuồng Mạch" : "";
                    ArenaWorldHudOverlay.PresentMobBar(bars[i], m, s.maxHp, bridge.view, canvas.rect.size,
                        zone.theme, definitions[i].displayName, status, out _, out _);
                }
            }

            internal void Vitals(CombatOwner state)
            {
                if (state.hp == 0)
                {
                    if (self.hp > 0) diedAt = Time.unscaledTime;
                    bridge.prediction.Stop();
                    StopHunt();
                }
                else if (self.epoch != 0 && self.hp == 0)
                {
                    bridge.prediction.Resume();
                    bridge.economy?.Revived();
                }
                if (self.epoch == state.epoch && self.level > 0 && state.level > self.level)
                {
                    bridge.cues.PlayLevelUp();
                    bridge.economy?.LevelUp(state.level);
                    if (bridge.effects) bridge.effects.PlayLevelUp(rig.transform.position, rig.transform);
                }
                self = state;
                skill = bridge.preferences.ResolveSkill(state.skills);
                RefreshHud();
            }

            internal void Play(CastEvent s)
            {
                PlayerActorRig actor = s.spawn == owner ? rig :
                    bridge.peers.TryGetValue(s.spawn, out var peer) ? peer.rig : null;
                if (!actor) return;
                var spec = Combat.Skills[s.skill];
                actor.PlaySkill(s.skill, s.aim.x < s.from.x ? -1 : 1, s.from, s.aim, s.hitDelay, spec.actionLock, Time.unscaledTime);
                if (actor == rig)
                {
                    bridge.cues.PlayCue(ArenaAudioPresenter.ResolveAttackCue(bridge.economy.ClassId, s.skill));
                    ready[s.skill] = Time.unscaledTime + spec.cooldown;
                    locked = Time.unscaledTime + spec.actionLock;
                }
#if HUYENLO_SMOKE
                Debug.Log($"CAST spawn={s.spawn} skill={s.skill} slot={s.slot} life={s.life}");
#endif
            }

            internal void Damage(DamagePopupRpc s)
            {
                if (s.slot == -1 && bridge.economy.InArena)
                {
                    if (s.player == 0) return;
                }
                else if ((uint)s.slot >= samples.Length || s.life != samples[s.slot].life) return;
                if (s.amount > 0)
                {
                    PlayerActorRig target = s.player == owner ? rig :
                        s.player != 0 && bridge.peers.TryGetValue(s.player, out var victim) ? victim.rig : null;
                    if (target)
                    {
                        int skill = s.DuelImpactSkill;
                        var clip = skill >= 0 && zone.skills ? zone.skills.ImpactClip(skill) : null;
                        if (skill >= 0 && (clip == null || clip.Length == 0) && zone.combat)
                            clip = zone.combat.swordImpact;
                        target.NetworkHit(Time.unscaledTime, clip);
#if HUYENLO_SMOKE
                        if (clip != null && clip.Length > 0)
                            Debug.Log($"DUEL_IMPACT skill={skill} local={target == rig} frames={clip.Length}");
#endif
                    }
                    if (s.player == owner) bridge.cues.PlayCue(ArenaAudioCue.PlayerHurt);
                    else if (s.fromOwner) bridge.cues.PlayCue(ArenaAudioCue.HitImpact);
                }
                var vp = bridge.view.WorldToViewportPoint(s.position);
                if (vp.x < -.05f || vp.x > 1.05f || vp.y < -.1f || vp.y > 1.1f) return;
                var label = CreateText("Damage", canvas, zone.theme,
                    (s.critical ? "Chí mạng " : "") + BambooProbeCombatText.Label(s.amount, s.critical),
                    s.critical ? 21 : 17, BambooProbeCombatText.Tint(s.amount, s.critical, s.player != 0),
                    TextAlignmentOptions.Center, bold: true, outlined: true);
                label.rectTransform.sizeDelta = new Vector2(186, 32);
                label.raycastTarget = false;
                popups.Add((label, s.position, Time.unscaledTime));
#if HUYENLO_SMOKE
                Debug.Log($"DAMAGE slot={s.slot} life={s.life} player={s.player} amount={s.amount} crit={s.critical}");
#endif
            }

            internal void Draw()
            {
                float now = Time.unscaledTime;
                rig.PresentNetwork(now, motor.Facing, Mathf.Abs(motor.Velocity.x) > .1f,
                    self.epoch != 0 && self.hp <= 0, now - diedAt, !motor.Grounded, motor.Velocity.y);
                PresentMobs(now);
                DrawHud(now);
            }
        }
    }
}
