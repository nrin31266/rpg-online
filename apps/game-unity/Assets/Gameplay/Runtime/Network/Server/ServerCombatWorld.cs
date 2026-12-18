#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using FishNet.Managing;
using FishNet.Transporting;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using UnityEngine;
using Random = UnityEngine.Random;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;
using State = HuyenLo.Probes.BambooProbeCombatSession.MobState;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed partial class Player
        {
            public EvaluatedCharacterStats stats;
            public JourneySession journey;
            public int sentJourneyPoints;
            public int skills;
            public float lockUntil, nextAuto, nextFocus, nextCast;
            public readonly float[] cooldown = new float[Combat.Skills.Length];
            public Mob focus;
            public int focusLife;
            public Cast action;
            public string key;
            public bool Alive => state.checkpoint.hp > 0;
            public Vector2 Feet => motor.Position;
            public Vector2 Center => Feet + Vector2.up * .8f;
        }

        sealed class Population
        {
            public OnlineZone zone;
            public Mob[] mobs;
            public readonly List<Player> viewers = new();
            public readonly List<MobSample> changes = new(20);
            public readonly List<MobMotion> movement = new(40);
        }

        sealed class Mob
        {
            public Population world;
            public OnlineZone.MobSpawn spawn;
            public BambooProbeMobDefinition def;
            public BambooProbeCombatDefinition.Fighter stats;
            public BossEncounterState boss;
            public int slot, life, hp, facing = 1;
            public bool linh, engaged, ranged, resolved, dirty;
            public float nextAttack, hitAt, recover, respawn, patrol, rest, unreachable;
            public DateTimeOffset bossDue;
            public float burnNext, burnEnd, frozen, protectedUntil;
            public int burnAttack;
            public long burner;
            public Vector2 pos;
            public Vector2 Home => spawn.home + (def.flying ? Vector2.up * .9f : Vector2.zero);
            public Vector2 Center => pos + Vector2.up * .8f;
            public State state;
            public Player target;
            public readonly Dictionary<long, Contribution> damage = new();
            public readonly Dictionary<long, int> threat = new();
            public MobSample last;
            public bool RareAllowed => !def.dummy && !def.boss && spawn.level >= 8;
            public bool Valid(int generation) => hp > 0 && life == generation;
        }

        readonly Dictionary<OnlineZone, Population> populations = new();
        float combatClock;

        void RegisterCombat(NetworkManager manager)
        {
            manager.ServerManager.RegisterBroadcast<SelectFocusIntent>(SelectFocus);
            manager.ServerManager.RegisterBroadcast<CastSkillIntent>(CastSkill);
            manager.ServerManager.RegisterBroadcast<AutoHuntStepIntent>(Hunt);
        }

        void BootCombat()
        {
            foreach (var zone in host.Maps.Values)
            {
                var world = new Population { zone = zone, mobs = new Mob[zone.mobs.Length] };
                populations.Add(zone, world);
                for (int i = 0; i < zone.mobs.Length; i++)
                {
                    var spawn = zone.mobs[i];
                    world.mobs[i] = new Mob { slot = i, spawn = spawn, world = world,
                        def = zone.species.Single(d => d.id == spawn.definitionId) };
                }
                // Reserve one slot per eligible species before any bonus rolls consume the map cap.
                foreach (var species in world.mobs.Where(m => m.RareAllowed).GroupBy(m => m.def))
                {
                    var pool = species.Where(m => !m.spawn.fixedAppearance || m.spawn.linhBien).ToArray();
                    if (pool.Length == 0 || world.mobs.Count(m => m.linh) >= 6) continue;
                    SpawnMob(pool.FirstOrDefault(m => m.spawn.linhBien) ?? pool[Random.Range(0, pool.Length)], true);
                }
                foreach (var m in world.mobs)
                    if (m.life == 0) SpawnMob(m);
                Debug.Log($"POPULATION {zone.id} slots={world.mobs.Length} linh={world.mobs.Count(m => m.linh)}");
            }
        }

        void SpawnMob(Mob m, bool guaranteed = false)
        {
            var mobs = m.world.mobs;
            m.linh = m.RareAllowed && (guaranteed ||
                (m.spawn.fixedAppearance ? m.spawn.linhBien : Random.value < Combat.LinhBienChance) &&
                mobs.Count(x => x.hp > 0 && x.linh) < 6 &&
                mobs.Count(x => x.hp > 0 && x.linh && x.def == m.def) < Combat.MaxLinhBienPerSpeciesPerMap);
            m.stats = Combat.BuildMobStats(m.def, m.spawn.level, m.linh, m.world.zone.combat);
            if (m.def.boss)
            {
                // Online release baseline. The offline probe has its own tuned multiplier.
                m.stats.hp = 32000;
                m.stats.attack = 160;
                m.stats.defense = 25;
                m.stats.accuracy = 140;
                m.stats.evasion = 60;
            }
            m.hp = m.stats.hp;
            m.pos = m.Home;
            m.state = State.Idle;
            m.life++;
            m.dirty = true;
            m.engaged = false;
            m.target = null;
            m.damage.Clear();
            m.threat.Clear();
            m.burnEnd = m.burnNext = m.frozen = m.protectedUntil = m.unreachable = 0;
            m.nextAttack = combatClock + .5f;
            m.rest = combatClock + Random.value;
            m.patrol = m.spawn.patrolX.y;
            if (m.def.boss) m.boss = new BossEncounterState(m.Home, m.hp, m.stats.attack);
        }

        static void RefreshStats(Player p)
        {
            uint spawn = p.profile.player.spawn;
            p.profile = PlayerProfile.Project(p.state, p.zone.catalog);
            p.profile.player.spawn = spawn;
            p.stats = PlayerProfile.Read(p.profile, p.zone.catalog).stats;
            p.skills = 0;
            int cls = p.state.character.classId;
            foreach (int i in p.state.skillIds ?? Array.Empty<int>())
                if ((uint)i < Combat.Skills.Length && p.state.character.level >= Combat.Skills[i].level &&
                    (i == 0 ? cls == 0 : i < 4 ? cls == 1 : cls == 2)) p.skills |= 1 << i;
        }

        void PrepareCombat(Player p)
        {
            if (populations.Count == 0) BootCombat();
            p.action = null;
            p.focus = null;
            p.key = p.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            RefreshStats(p);
            var cp = p.state.checkpoint;
            cp.hp = Math.Min(cp.hp, p.stats.MaxHp);
            cp.mp = Math.Min(cp.mp, p.stats.MaxMp);
            p.profile.player.hp = cp.hp;
        }

        void SendOwner(Player p)
        {
            if (!Active(p)) return;
            var c = p.state.character;
            NetworkManager.ServerManager.Broadcast(p.connection, new CombatOwner {
                epoch = p.epoch, hp = p.state.checkpoint.hp, mp = p.state.checkpoint.mp,
                maxHp = p.stats.MaxHp, maxMp = p.stats.MaxMp, skills = p.skills,
                level = c.level, exp = c.exp, gold = c.gold, journey = c.journey,
                focus = p.focus?.Valid(p.focusLife) == true ? p.focus.slot : -1
            });
        }

        MobSample SampleMob(Mob m) => new MobSample {
            slot = m.slot, life = m.life, hp = m.hp, maxHp = m.stats.hp, ranged = m.ranged, position = m.pos, left = m.facing < 0,
            state = (byte)m.state, linh = m.linh, target = m.target?.profile.player.spawn ?? 0,
            effects = (byte)((m.burnEnd > combatClock ? 1 : 0) | (m.frozen > combatClock ? 2 : 0) |
                (m.boss?.IsSlowed == true ? 4 : 0) | (m.boss?.CuongMachActive == true ? 8 : 0))
        };

        void SendMovement(Population world)
        {
            if (world.movement.Count == 0) return;
            var msg = new MobMovement { tick = tick, changes = world.movement.ToArray() };
            world.movement.Clear();
            foreach (var p in world.viewers)
            {
                if (!Active(p)) continue;
                msg.epoch = p.epoch;
                NetworkManager.ServerManager.Broadcast(p.connection, msg, true, Channel.Unreliable);
            }
        }

        void Flush(Population world, Player only)
        {
            var buffer = world.changes;
            if (buffer.Count == 0) return;
            var msg = new MobDeltaSnapshot { tick = tick, mobs = buffer.ToArray() };
            buffer.Clear();
            void Send(Player p)
            {
                if (!Active(p)) return;
                msg.epoch = p.epoch;
                NetworkManager.ServerManager.Broadcast(p.connection, msg, true, Channel.Reliable);
            }
            if (only != null) Send(only);
            else foreach (var p in world.viewers) Send(p);
        }

        void SendCombatBaseline(Player p)
        {
            SendOwner(p);
            var world = populations[p.zone];
            foreach (var m in world.mobs)
            {
                world.changes.Add(SampleMob(m));
                if (world.changes.Count == 20) Flush(world, p);
            }
            Flush(world, p);
            foreach (var m in world.mobs)
                if (m.hp > 0 && m.boss?.ActiveAction.Active == true) Telegraph(p, m);
        }

        void StepCombat(float dt)
        {
            if (populations.Count == 0) BootCombat();
            combatClock += dt;
            foreach (var world in populations.Values) world.viewers.Clear();
            foreach (var p in writers.Values)
                if (InWorld(p)) populations[p.zone].viewers.Add(p);
            foreach (var w in populations.Values)
            {
                foreach (var p in w.viewers)
                    if (p.duel == null && p.action != null && combatClock >= p.action.hitAt) Resolve(p);
                foreach (var m in w.mobs)
                {
                    if (m.hp <= 0)
                    {
                        if (m.def.boss ? DateTimeOffset.UtcNow >= m.bossDue : combatClock >= m.respawn) SpawnMob(m);
                    }
                    else if (w.viewers.Count > 0 || m.engaged || m.burnEnd > 0)
                    {
                        if (m.burnEnd > 0 && combatClock >= m.burnNext)
                        {
                            m.burnNext++;
                            if (m.burnNext > m.burnEnd + .001f) m.burnEnd = 0;
                            Hurt(m, m.burner, Combat.BurnDamage(m.burnAttack, m.stats.defense), false, -1);
                        }
                        if (m.hp > 0 && !m.def.dummy && combatClock >= m.frozen)
                        {
                            if (m.boss != null) StepBoss(m, dt);
                            else StepNormal(m, dt);
                        }
                    }
                    if (w.viewers.Count == 0 || !m.dirty && !SnapshotTick) continue;
                    var s = SampleMob(m);
                    if (m.dirty || s.effects != m.last.effects || s.target != m.last.target ||
                        s.state != m.last.state || s.left != m.last.left || s.hp != m.last.hp)
                    {
                        w.changes.Add(s);
                        if (w.changes.Count == 20) Flush(w, null);
                    }
                    else if (s.position != m.last.position || tick % 100 == 0)
                    {
                        w.movement.Add(new MobMotion { slot = s.slot, life = s.life, point = s.point });
                        if (w.movement.Count == 40) SendMovement(w);
                    }
                    m.dirty = false;
                    m.last = s;
                }
                Flush(w, null);
                SendMovement(w);
            }
        }
    }
}
#endif
