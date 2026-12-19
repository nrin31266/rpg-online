using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    // One input owns one skill and one spawn. Never transfer a queued attack to a respawn.
    internal struct ManualStrike
    {
        internal enum Step { Cancel, Wait, Walk, Cast }
        internal int Skill, Slot, Life;
        internal bool Active;
        float deadline, progressAt, progressX;

        internal bool Begin(int skill, int slot, int life, float now, float readyAt, float x)
        {
            Active = readyAt <= now + .18f;
            Skill = skill;
            Slot = slot;
            Life = life;
            deadline = now + (readyAt > now ? .18f : 1.6f);
            progressX = x;
            progressAt = now;
            return Active;
        }

        internal Step Advance(float now, float readyAt, int slot, int life, Vector2 feet,
            Vector2 confirmed, Vector2 target, bool moving)
        {
            if (!Active || now > deadline || slot != Slot || life != Life) return Finish(Step.Cancel);
            if (now < readyAt) return moving ? Finish(Step.Cancel) : Step.Wait;
            var delta = target - feet;
            float range = BambooProbeCombatSession.Skills[Skill].range;
            float vertical = BambooProbeCombatSession.SkillVerticalLimit(Skill);
            if (Mathf.Abs(delta.y) > vertical) return Finish(Step.Cancel);
            if (delta.sqrMagnitude <= range * range)
            {
                Vector2 serverDelta = target - confirmed;
                if (serverDelta.sqrMagnitude <= range * range && Mathf.Abs(serverDelta.y) <= vertical)
                    return Finish(Step.Cast);
                if (moving) return Finish(Step.Cancel);
                if (delta.magnitude <= range - .1f) return Step.Wait;
            }
            if (moving || Mathf.Abs(delta.x) > range + 4.5f || Skill < 4 && Mathf.Abs(delta.y) > .35f)
                return Finish(Step.Cancel);
            if (Mathf.Abs(feet.x - progressX) > .05f) { progressX = feet.x; progressAt = now; }
            return now - progressAt > .35f ? Finish(Step.Cancel) : Step.Walk;
        }

        Step Finish(Step step) { Active = false; return step; }
    }

    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class CombatView
        {
            readonly List<(TMP_Text label, Vector2 origin, float born)> popups = new();
            readonly float[] ready = new float[7];
            readonly Button[] actions = new Button[7];
            readonly TMP_Text[] labels = new TMP_Text[7];
            readonly RectTransform[] hazards = new RectTransform[3];
            static readonly string[] Patterns = { "Đòn thường", "Nham Trảo", "Địa Chấn", "Nham Thạch Rơi" };
            TMP_Text vitals, focus, warning, hunt, count;
            RectTransform controls, hpBar, hpFill;
            Image marker;
            bool pinned;
            BossPatternEvent pattern;
            int species = -1, skill, selected = -1, selectedLife;
            BambooProbeInput.AttackMode autoMode;
            float approachUntil;
            ManualStrike strike;
            bool hunting, countDirty = true;
            float locked, nextHunt, warnUntil, hintUntil;
            string hint;

            static void Place(RectTransform rect, float anchorX, float anchorY, float x, float y)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(anchorX, anchorY);
                rect.anchoredPosition = new Vector2(x, y);
            }

            TMP_Text Label(string id, int width, int height, float x, float y, float anchor, Color color)
            {
                var text = CreateText(id, controls, zone.theme, "", 15, color, TextAlignmentOptions.Center,
                    bold: true, outlined: true);
                text.raycastTarget = false;
                text.rectTransform.sizeDelta = new Vector2(width, height);
                Place(text.rectTransform, anchor, 1, x, y);
                return text;
            }

            TMP_Text ButtonText(string caption, float x, float width, Action clicked)
            {
                var b = CreateButton(caption, controls, zone.theme, caption, width, 36, 14, clicked);
                Place((RectTransform)b.transform, 0, 0, x, 30);
                return b.GetComponentInChildren<TMP_Text>();
            }

            bool Arena => zone.id == Simulation.ArenaMockZoneManager.LuanVoDaiZoneId;
            bool NoCombat => samples.Length == 0 && !Arena;
            internal CombatOwner Status => self;
            internal bool Hunting => hunting;
            internal bool CanHunt { get; private set; }
            internal int FocusSlot => hunting ? self.focus : selected;
            internal MobSample[] Samples => samples;
            internal BambooProbeMobDefinition[] Definitions => definitions;
            internal string DeveloperInfo => $"Mục tiêu {(hunting ? self.focus : selected)}  ·  Chiêu {skill}  ·  Hồi {(Learned(skill) ? Mathf.Max(0f, ready[skill] - Time.unscaledTime) : 0):0.00}s";
            internal bool HasPinnedTarget => pinned && !hunting && selected >= 0 && HasTarget;
            internal bool HasTarget => marker && marker.gameObject.activeSelf;
            internal void FocusMob(int index, bool locked)
            {
                if (!hunting && (selected != index || pinned != locked)) Select(index, locked);
            }

            internal float AutoMobDistanceSquared(Vector2 feet)
            {
                if (strike.Active || hunting || pinned || autoMode != BambooProbeInput.AttackMode.Manual) return 0;
                if (selected >= 0 && samples[selected].hp > 0 && samples[selected].life == selectedLife)
                {
                    float current = (samples[selected].position - feet).sqrMagnitude;
                    if (current <= 36) return current;
                }
                int candidate = Nearest(feet, 6);
                return candidate >= 0 ? (samples[candidate].position - feet).sqrMagnitude : float.PositiveInfinity;
            }

            internal void NearbyFocus(bool enabled)
            {
                if (strike.Active || hunting || pinned || Arena || autoMode != BambooProbeInput.AttackMode.Manual) return;
                if (enabled && selected >= 0 && samples[selected].life == selectedLife && samples[selected].hp > 0 &&
                    (samples[selected].position - bridge.prediction.Position).sqrMagnitude <= 36) return;
                int index = enabled ? Nearest(bridge.prediction.Position, 6f) : -1;
                if (selected != index) Select(index);
            }

            internal int SelectedSkill => skill;
            internal void ChooseSkill(int index)
            {
                if (Learned(index)) bridge.preferences.selectedSkill = skill = index;
            }

            internal void BindMinimap(UI.ArenaTravelChart chart)
            {
                chart.BindLocal(new Simulation.ArenaMockZoneManager.ZoneEntry {
                    zoneId = zone.id, cameraBounds = zone.bounds, defaultEntryPos = zone.entry,
                    mapRoot = zone.gameObject, npcPlacements = zone.npcs
                }, zone.avatar.transform, zone.exits.Select(e => e.feet).ToArray(), samples.Length,
                    i => (samples[i].position, samples[i].hp > 0, definitions[i].boss, (samples[i].effects & 2) != 0));
            }

            internal void StartHunt(string id)
            {
                species = id == null ? -1 : Array.FindIndex(zone.species, d => d.id == id);
                if (id != null && species < 0) return;
                Toggle(true);
            }
            internal void CastSlot(int slot)
            {
                if (NoCombat || bridge.economy.Open || bridge.hud.Inspecting) return;
                int first = Learned(0) ? 0 : Learned(1) ? 1 : 4;
                if (slot > 0 && first == 0) return;
                if (slot == -2)
                {
                    if (Arena) return;
                    strike = default;
                    hunting = false;
                    autoMode = autoMode switch
                    {
                        BambooProbeInput.AttackMode.Manual => BambooProbeInput.AttackMode.Approach,
                        BambooProbeInput.AttackMode.Approach => BambooProbeInput.AttackMode.Stationary,
                        _ => BambooProbeInput.AttackMode.Manual
                    };
                    approachUntil = Time.unscaledTime + 3;
                }
                else if (slot < 0 && autoMode != BambooProbeInput.AttackMode.Manual) Toggle(false);
                else if (slot < 0) Manual(skill);
                else ChooseSkill(first + slot);
            }

            internal void StopHunt() => Toggle(false);
            internal void CancelStrike() => strike = default;
            internal void EndManualAssist()
            {
                CancelStrike();
                autoMode = BambooProbeInput.AttackMode.Manual;
            }

            void BuildHud()
            {
                controls = CreateRect("Combat", canvas);
                controls.SetAsFirstSibling();
                Stretch(controls);
                if (!bridge.sharedHud) vitals = Label("Vitals", 320, 58, 165, -33, 0, Color.white);
                focus = Label("Target", 340, 54, 0, -32, .5f, TextGold);
                warning = Label("Warning", 460, 38, 0, -76, .5f, new Color(1, .52f, .3f));
                count = Label("MapInfo", 250, 70, -130, -194, 1, Color.white);
                // Screen() projects relative to the canvas centre, unlike the top-anchored labels.
                marker = CreateSlicedImage("Focus", controls, zone.theme.focusAuto);
                marker.raycastTarget = false;
                marker.preserveAspect = true;
                marker.rectTransform.sizeDelta = new Vector2(15, 13);
                marker.gameObject.SetActive(false);
                var track = CreateSlicedImage("TargetHP", controls, null);
                track.color = new Color(.1f, .05f, .06f, .85f);
                track.raycastTarget = false;
                hpBar = track.rectTransform;
                hpBar.sizeDelta = new Vector2(230, 8);
                Place(hpBar, .5f, 1, 0, -54);
                var fill = CreateSlicedImage("Value", hpBar, null);
                fill.raycastTarget = false;
                fill.color = new Color(.9f, .25f, .18f);
                hpFill = fill.rectTransform;
                Stretch(hpFill, 1, 1, 1, 1);
                hpFill.pivot = new Vector2(0, .5f);
                if (NoCombat) return;
                for (int i = 0; i < hazards.Length; i++)
                {
                    var h = CreateSlicedImage("Danger", controls, null);
                    h.color = new Color(1, .12f, 0, .38f);
                    h.raycastTarget = false;
                    hazards[i] = h.rectTransform;
                    hazards[i].gameObject.SetActive(false);
                }
                if (!bridge.sharedHud)
                for (int i = 0; i < actions.Length; i++)
                {
                    int index = i;
                    actions[i] = CreateButton("Skill" + i, controls, zone.theme, "", 112, 42, 15, () => Manual(index));
                    labels[i] = actions[i].GetComponentInChildren<TMP_Text>();
                    actions[i].gameObject.SetActive(false);
                }
                CanHunt = !Arena && definitions.Any(d => !d.boss && !d.dummy);
                if (!CanHunt) return;
                if (!bridge.sharedHud) hunt = ButtonText("Tự săn [G]", 85, 146, () => bridge.economy.ToggleHuntMenu());
            }

            bool Learned(int i) => (uint)i < 7 && (self.skills & (1 << i)) != 0;

            void RefreshHud()
            {
                if (bridge.sharedHud)
                {
                    bridge.sharedHud.PresentVitals(self.level, self.exp, self.hp, self.maxHp,
                        self.mp, self.maxMp, false, self.gold);
                    return;
                }
                vitals.text = $"Cấp {self.level}   <color=#FF9986>HP {self.hp}/{self.maxHp}</color>   <color=#91DFFF>MP {self.mp}/{self.maxMp}</color>\n" +
                    $"EXP {self.exp}    Vàng {self.gold}    Hành trình {self.journey}";
                if (NoCombat) return;
                int n = 0;
                for (int i = 6; i >= 0; i--)
                {
                    actions[i].gameObject.SetActive(Learned(i));
                    if (Learned(i)) Place((RectTransform)actions[i].transform, 1, 0, -68 - 116 * n++, 31);
                }
            }

            void Toggle(bool value)
            {
                EndManualAssist();
                hunting = value && CanHunt && self.hp > 0;
                if (hunt) hunt.text = hunting ? "Dừng [G]" : "Tự săn [G]";
            }

            int Nearest(Vector2 from, float limit)
            {
                int best = -1;
                foreach (var s in samples)
                {
                    if (s.hp <= 0) continue;
                    float d = Vector2.Distance(from, s.position);
                    if (d >= limit) continue;
                    limit = d;
                    best = s.slot;
                }
                return best;
            }

            void Select(int index, bool explicitTarget = false)
            {
                CancelStrike();
                pinned = explicitTarget && index >= 0;
                selected = index;
                selectedLife = index >= 0 ? samples[index].life : 0;
                bridge.network.ClientManager.Broadcast(new SelectFocusIntent {
                    epoch = bridge.epoch, slot = selected, life = selectedLife });
            }

            void Manual(int index)
            {
                if (hunting) Toggle(false);
                if (!Learned(index) || self.hp <= 0) return;
                if (!zone.avatar.HasWeapon) { Hint("Cần trang bị vũ khí để tấn công"); Toggle(false); return; }
                ChooseSkill(index);
                if (Arena)
                {
                    if (!bridge.economy.CanFight) return;
                    float time = Time.unscaledTime;
                    if (time >= locked && time >= ready[index] && time >= nextHunt)
                    {
                        bridge.economy.DuelAction(DuelOp.Cast, index);
                        nextHunt = time + .16f;
                    }
                    return;
                }
                if (selected < 0) Select(Nearest(bridge.prediction.Position, 15));
                if (selected < 0) { Hint("Không có mục tiêu"); return; }
                if (self.mp < Combat.Skills[skill].mp) { Hint("Không đủ MP"); return; }
                float now = Time.unscaledTime;
                if (!strike.Begin(index, selected, selectedLife, now, Mathf.Max(ready[index], Mathf.Max(locked, nextHunt)),
                    bridge.prediction.Position.x)) Hint("Đang hồi chiêu");
            }

            void StepStrike(float now, bool moving, ref MoveInputPayload input)
            {
                if (!strike.Active) return;
                int index = strike.Skill;
                if (selected < 0 || samples[selected].hp <= 0 || !Learned(index) || !zone.avatar.HasWeapon ||
                    self.mp < Combat.Skills[index].mp) { CancelStrike(); return; }
                var mob = samples[selected];
                var prediction = bridge.prediction;
                var result = strike.Advance(now, Mathf.Max(ready[index], Mathf.Max(locked, nextHunt)), selected,
                    mob.life, prediction.Position, prediction.ConfirmedPosition, mob.position, moving);
                if (result == ManualStrike.Step.Wait) { input.horizontal = 0; return; }
                if (result == ManualStrike.Step.Cast && zone.ClearPath(prediction.Position + Vector2.up * .8f,
                    mob.position + Vector2.up * .8f))
                {
                    bridge.network.ClientManager.Broadcast(new CastSkillIntent {
                        epoch = bridge.epoch, slot = strike.Slot, life = strike.Life, skill = index });
                    nextHunt = now + .16f;
                    return;
                }
                if (result == ManualStrike.Step.Walk && autoMode != BambooProbeInput.AttackMode.Stationary && prediction.CanWalkTo(mob.position, Combat.Skills[index].range,
                    Combat.SkillVerticalLimit(index)))
                {
                    input.horizontal = (sbyte)Math.Sign(mob.position.x - prediction.Position.x);
                    return;
                }
                CancelStrike();
                if (!moving) Hint("Ngoài tầm hoặc đường bị chặn");
            }

            void Hint(string text) { hint = text; hintUntil = Time.unscaledTime + 1; }

            internal void Input(Keyboard keys, ref MoveInputPayload input)
            {
                if (self.hp <= 0 || bridge.hud.Inspecting || NoCombat) { CancelStrike(); return; }
                float now = Time.unscaledTime;
                // An already-held horizontal key yields to the strike until a new input edge.
                bool interrupt = input.pressed || input.jump || input.down ||
                    (keys != null && BambooProbeInput.HorizontalPressed(bridge.move));
                bool moving = interrupt || input.horizontal != 0;
                if (interrupt || bridge.economy.HasWorldPin || bridge.hud.Focused != 0) CancelStrike();
                if (moving && (hunting || autoMode != BambooProbeInput.AttackMode.Manual)) Toggle(false);
                if (now < locked) input = default;
                if (keys != null && !bridge.economy.HasWorldPin && bridge.hud.Focused == 0)
                {
                    if (!Arena && !hunting && !moving && keys.tKey.wasPressedThisFrame)
                    {
                        CancelStrike();
                        var mode = keys.shiftKey.isPressed ? BambooProbeInput.AttackMode.Stationary : BambooProbeInput.AttackMode.Approach;
                        autoMode = mode == autoMode ? BambooProbeInput.AttackMode.Manual : mode;
                        approachUntil = now + 3;
                        Hint(autoMode == BambooProbeInput.AttackMode.Manual ? "Dừng tự đánh" :
                            autoMode == BambooProbeInput.AttackMode.Stationary ? "Tự đánh tại chỗ" : "Tự đánh và tiếp cận");
                    }
                    int first = Learned(0) ? 0 : Learned(1) ? 1 : 4;
                    if (keys.digit3Key.wasPressedThisFrame) ChooseSkill(first);
                    if (first != 0 && keys.digit4Key.wasPressedThisFrame) ChooseSkill(first + 1);
                    if (first != 0 && keys.digit5Key.wasPressedThisFrame) ChooseSkill(first + 2);
                    if (keys.digit1Key.wasPressedThisFrame) Manual(first);
                    if (first != 0 && keys.digit2Key.wasPressedThisFrame) Manual(first + 1);
                    bool execute = (Arena ? keys.eKey.isPressed : keys.eKey.wasPressedThisFrame) ||
                        keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
                    if (autoMode != BambooProbeInput.AttackMode.Manual && execute)
                    {
                        Toggle(false);
                        return;
                    }
                    if (autoMode != BambooProbeInput.AttackMode.Manual && now >= locked)
                    {
                        if (bridge.hud.Focused != 0 || !Learned(skill) || !zone.avatar.HasWeapon || self.mp < Combat.Skills[skill].mp)
                        {
                            Toggle(false);
                            Hint(!zone.avatar.HasWeapon ? "Cần trang bị vũ khí để tấn công" : "Dừng tự đánh");
                        }
                        else
                        {
                            if (selected < 0 && now >= nextHunt)
                            {
                                int nearest = Nearest(bridge.prediction.Position, 10);
                                if (nearest >= 0) { Select(nearest); approachUntil = now + 3; }
                                else nextHunt = now + .2f;
                            }
                            if (selected >= 0)
                            {
                                Vector2 delta = samples[selected].position - bridge.prediction.Position;
                                float range = Combat.Skills[skill].range;
                                if (delta.sqrMagnitude <= range * range)
                                {
                                    execute = true;
                                    approachUntil = now + 3;
                                }
                                else if (autoMode == BambooProbeInput.AttackMode.Approach)
                                {
                                    // Send walking input only. Never override the motor or bypass server reach checks.
                                    if (now > approachUntil || Mathf.Abs(delta.y) > Combat.SkillVerticalLimit(skill) ||
                                        !bridge.prediction.CanWalkTo(samples[selected].position, range))
                                    { Toggle(false); Hint("Hãy đến gần mục tiêu"); }
                                    else input.horizontal = (sbyte)Math.Sign(delta.x);
                                }
                            }
                        }
                    }
                    if (execute && !hunting && Learned(skill) && (autoMode == BambooProbeInput.AttackMode.Manual ||
                        !strike.Active && now >= ready[skill] && now >= locked && now >= nextHunt)) Manual(skill);
                }
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                    (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject()))
                {
                    Vector2 point = bridge.view.ScreenToWorldPoint(mouse.position.ReadValue());
                    bridge.economy.ClearWorldPin();
                    bridge.hud.Focus(0);
                    int clicked = Nearest(point - Vector2.up * .65f, 1.1f);
                    Select(clicked, explicitTarget: clicked != selected || !pinned);
                }
                StepStrike(now, interrupt, ref input);
            }

            internal void TickHunt()
            {
                float now = Time.unscaledTime;
                if (!hunting || self.hp <= 0 || NoCombat || now < nextHunt || !Learned(skill) || now < ready[skill] ||
                    !bridge.prediction.CanStepHunt) return;
                if (bridge.economy.CollectHuntDrop(now)) { nextHunt = now + .12f; return; }
                if (self.mp < Combat.Skills[skill].mp) { nextHunt = now + 1; Hint("Tự săn · Chờ hồi MP"); return; }
                nextHunt = now + .25f;
                bridge.network.ClientManager.Broadcast(new AutoHuntStepIntent {
                    epoch = bridge.epoch, skill = skill, priority = bridge.preferences.priority, species = species });
            }

            internal void Warn(BossPatternEvent ev)
            {
                pattern = ev;
                warnUntil = Time.unscaledTime + ev.remaining;
#if HUYENLO_SMOKE
                Debug.Log($"PATTERN id={ev.pattern} life={ev.life} duration={ev.remaining:F2}");
#endif
            }

            Vector2 Screen(Vector2 feet) => Vector2.Scale(canvas.rect.size,
                (Vector2)bridge.view.WorldToViewportPoint(feet) - Vector2.one * .5f);

            void Danger(int index, Vector2 center, float width, float height)
            {
                var h = hazards[index];
                h.gameObject.SetActive(true);
                h.anchoredPosition = Screen(center);
                h.sizeDelta = new Vector2(width, height) * canvas.rect.height / (2 * bridge.view.orthographicSize);
            }

            void DrawHud(float now)
            {
                controls.gameObject.SetActive(!bridge.hud.Inspecting);
                for (int i = popups.Count - 1; i >= 0; i--)
                {
                    var item = popups[i];
                    float age = now - item.born;
                    if (age > .82f) { Destroy(item.label.gameObject); popups.RemoveAt(i); continue; }
                    item.label.rectTransform.anchoredPosition = Screen(item.origin + Vector2.up * (1 + age));
                    item.label.alpha = Mathf.Clamp01(3 - 3.6f * age);
                }
                if (selected >= 0 && (samples[selected].life != selectedLife || samples[selected].hp <= 0 ||
                    (samples[selected].position - bridge.prediction.Position).sqrMagnitude > 225))
                    Select(-1);
                int target = hunting ? self.focus : selected;
                bool focused = self.epoch != 0 && target >= 0 && target < samples.Length && samples[target].hp > 0;
                focused &= bridge.hud.Focused == 0 && !bridge.economy.HasWorldPin;
                marker.gameObject.SetActive(focused);
                focus.gameObject.SetActive(!bridge.sharedHud);
                hpBar.gameObject.SetActive(focused && !bridge.sharedHud);
                if (!focused) focus.text = !Arena && self.epoch != 0 && self.hp == 0 ? "Đã gục ngã" : "";
                if (focused)
                {
                    var m = samples[target];
                    bool showPin = pinned && !hunting && zone.theme.focusPinned;
                    var icon = showPin ? zone.theme.focusPinned : zone.theme.focusAuto;
                    if (marker.sprite != icon)
                    {
                        marker.sprite = icon;
                        marker.rectTransform.sizeDelta = showPin ? new Vector2(22, 19) : new Vector2(15, 13);
                    }
                    var bar = bars[target];
                    marker.rectTransform.anchoredPosition = bar != null && bar.lastActive
                        ? bar.root.anchoredPosition + Vector2.up * (string.IsNullOrEmpty(bar.lastLabel) ? 13 : 30)
                        : Screen(m.position + Vector2.up * 2);
                    var d = definitions[target];
                    string status = ((m.effects & 1) != 0 ? " Bỏng" : "") + ((m.effects & 2) != 0 ? " Đóng băng" : "") +
                        ((m.effects & 4) != 0 ? " Chậm" : "") + ((m.effects & 8) != 0 ? " Cuồng Mạch" : "");
                    int max = m.maxHp;
                    hpFill.localScale = new Vector3(Mathf.Clamp01((float)m.hp / Mathf.Max(1, max)), 1, 1);
                    if (bridge.sharedHud)
                    {
                        var name = $"{d.displayName} · Lv.{zone.mobs[target].level}" + (m.linh ? " · Linh Biến" : "");
                        bridge.sharedHud.PresentOnlineFocus(zone.theme, name, showPin ? "Khóa" : "Tự chọn",
                            status.Trim(), showPin, m.hp, max, m.effects, (m.effects & MobSample.IceBar) != 0);
                    }
                    else focus.text = $"{d.displayName}{(m.linh ? " Linh Biến" : "")}   HP {m.hp}/{max}{status}";
                }
                if (bridge.sharedHud && self.epoch != 0)
                    bridge.sharedHud.PresentSkills(zone.theme, bridge.economy.ClassId, zone.avatar.HasWeapon,
                        self.skills, self.mp, skill, ready, now, hunting);
                if (bridge.sharedHud)
                    bridge.sharedHud.PresentOnlineAuto(autoMode, hunting,
                        (uint)species < zone.species.Length ? zone.species[species].displayName : null,
                        focused && samples[target].linh);
                if (NoCombat) return;
                if (!bridge.sharedHud)
                for (int i = 0; i < labels.Length; i++)
                {
                    if (!Learned(i)) continue;
                    float wait = ready[i] - now;
                    labels[i].text = wait > 0 ? $"{wait:F1}s" : i == 0 ? "Đánh [E]" : $"[{(i - 1) % 3 + 1}] {Combat.Skills[i].mp} MP";
                    actions[i].interactable = (!Arena || bridge.economy.CanFight) && self.hp > 0 && wait <= 0;
                }
                bool showCount = bridge.preferences.showCounts;
                count.gameObject.SetActive(showCount && !bridge.sharedHud);
                if (showCount && countDirty)
                {
                    int ordinary = 0, rare = 0, bosses = 0;
                    foreach (var m in samples)
                    {
                        if (m.hp <= 0) continue;
                        var def = definitions[m.slot];
                        if (def.boss) bosses++;
                        else if (!def.dummy)
                        {
                            ordinary++;
                            if (m.linh) rare++;
                        }
                    }
                    count.text = $"Quái {ordinary} (Linh Biến {rare})\nNPC {zone.npcs.Length}   Thủ lĩnh {bosses}";
                    countDirty = false;
                }
                if (bridge.sharedHud) bridge.sharedHud.PresentMapCount(showCount ? count.text : null);
                foreach (var h in hazards) h.gameObject.SetActive(false);
                warning.text = now < hintUntil ? hint :
                    autoMode == BambooProbeInput.AttackMode.Approach ? "Tự đánh [T]" :
                    autoMode == BambooProbeInput.AttackMode.Stationary ? "Đánh tại chỗ [Shift T]" : "";
                if (now >= warnUntil || samples[pattern.slot].life != pattern.life || samples[pattern.slot].hp <= 0) return;
                warning.text = $"{Patterns[pattern.pattern]}   {warnUntil - now:F1}s";
                if (pattern.pattern == (int)BossPattern.NhamThachRoi)
                {
                    Danger(0, pattern.rock0, 3.2f, 3.2f);
                    Danger(1, pattern.rock1, 3.2f, 3.2f);
                    Danger(2, pattern.rock2, 3.2f, 3.2f);
                }
                else if (pattern.pattern == (int)BossPattern.DiaChan)
                    Danger(0, pattern.origin + Vector2.up * .2f, 11, .7f);
                else Danger(0, pattern.origin + new Vector2(pattern.facing * 1.3f, .65f), 3.3f, 1.5f);
            }

#if HUYENLO_SMOKE
            internal void Drive(string command)
            {
                var args = command.Split(':');
                if (args[0] == "auto")
                {
                    bridge.preferences.priority = args[1] == "1";
                    ChooseSkill(int.Parse(args[2]));
                    species = int.Parse(args[3]);

                    Toggle(true);
                }
                if (args[0] == "stop") Toggle(false);
                if (args[0] == "cast")
                {
                    int i = int.Parse(args[1]);
                    bridge.network.ClientManager.Broadcast(new CastSkillIntent {
                        epoch = bridge.epoch + int.Parse(args[4]), slot = i, skill = int.Parse(args[2]),
                        life = int.Parse(args[3]) });
                }
            }

            internal void Observe()
            {
                Debug.Log($"VITALS hp={self.hp} mp={self.mp} level={self.level} exp={self.exp} gold={self.gold} journey={self.journey} skills={self.skills} maxHp={self.maxHp} maxMp={self.maxMp}");
                foreach (var s in samples)
                    if (s.life > 0 && (s.slot < 2 || s.slot == self.focus || s.effects != 0 || s.hp == 0 ||
                        Vector2.Distance(bridge.prediction.Position, s.position) < 6))
                        Debug.Log($"MOB slot={s.slot} life={s.life} hp={s.hp} state={s.state} effects={s.effects} linh={s.linh} x={s.position.x:F2} y={s.position.y:F2} target={s.target} mob={zone.mobs[s.slot].definitionId}");
            }
#endif
        }
    }
}
