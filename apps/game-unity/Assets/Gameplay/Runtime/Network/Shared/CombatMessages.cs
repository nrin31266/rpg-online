using FishNet.Broadcast;
using UnityEngine;

namespace HuyenLo.Probes.Network
{
    // Slots index the exported scene. Life changes on respawn or a boss reset.
    public struct SelectFocusIntent : IBroadcast { public int epoch, slot, life; }
    public struct CastSkillIntent : IBroadcast { public int epoch, slot, life, skill; }
    public struct AutoHuntStepIntent : IBroadcast
    {
        public int epoch, skill, species;
        public bool priority;
    }

    public struct MobSample
    {
        public int slot, life, hp, maxHp;
        public NetworkPoint point;
        [FishNet.CodeGenerating.ExcludeSerialization]
        public Vector2 position { get => point.Read(); set => point = new NetworkPoint(value); }
        public uint target;
        // Lower nibble = statuses. Upper bits describe presentation only.
        public const byte IceBar = 1 << 4;
        public const int ImpactShift = 5;
        public byte state, effects;
        public bool left, linh, ranged;
    }

    public struct MobMotion
    {
        public int slot, life;
        public NetworkPoint point;
    }

    public struct MobMovement : IBroadcast
    {
        public int epoch;
        public uint tick;
        public MobMotion[] changes;
    }

    public struct MobDeltaSnapshot : IBroadcast
    {
        public int epoch;
        public uint tick;
        public MobSample[] mobs;
    }

    public struct CombatOwner : IBroadcast
    {
        public int epoch, hp, maxHp, mp, maxMp, level, exp, skills, focus, journey;
        public long gold;
    }

    // Owner-only snapshot. Retained on resume, never used to calculate rewards.
    public struct JourneySession : IBroadcast
    {
        public int epoch, points, normal, linh, bosses, quests, chapters, wins;
    }

    public struct CastEvent : IBroadcast
    {
        public int epoch, skill, slot, life;
        public uint spawn;
        public float hitDelay;
        public Vector2 from, aim;
    }

    public struct BossPatternEvent : IBroadcast
    {
        public int epoch, slot, life, pattern, facing;
        public Vector2 origin, rock0, rock1, rock2;
        public float remaining;
    }

    public struct DamagePopupRpc : IBroadcast
    {
        // Mob slots carry the spawn life. A duel has no mob (slot -1), so that
        // payload carries the landed skill + 1. Zero remains compatible with older senders.
        public int epoch, slot, life, amount;
        public int DuelImpactSkill => slot == -1 && player != 0 && amount > 0 && life is >= 1 and <= 7 ? life - 1 : -1;
        public uint player;
        public Vector2 position;
        public bool critical, fromOwner;
    }
}
