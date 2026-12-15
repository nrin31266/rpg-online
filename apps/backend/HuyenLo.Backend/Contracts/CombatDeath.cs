namespace HuyenLo.Backend.Contracts;

public sealed record CombatDeath(Guid DeathId, string ServerInstanceId, string MapId, string MobId,
    bool LinhBien, CombatGrant[] Grants, CombatDrop[] Drops, int Slot, int Life);
public sealed record CombatGrant(long CharacterId, long SessionGeneration, long ExpectedRevision,
    int Level, int Exp, int GoldGain, int JourneyGain, int StrGain, int VitGain, int IntelGain,
    int UnspentGain, string? QuestId, int ActiveGroup, int QuestDamage,
    QuestProgressDto? Progress = null, QuestRight[]? Rights = null, string? Outcome = null);
public sealed record CombatDrop(Guid ItemInstanceId, long Owner, string Payload, long ProtectUntil, long ExpiresAt);
