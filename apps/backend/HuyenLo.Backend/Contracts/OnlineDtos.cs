using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HuyenLo.Backend.Contracts;

public sealed record ApiError(string Code, string Message);

public sealed record AuthRequest(string Username, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record LogoutRequest(string RefreshToken);

public sealed record AuthResponse(
    long AccountId,
    string Username,
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessExpiresAtUtc,
    IReadOnlyList<CharacterSummaryDto> Characters);

public sealed record CreateCharacterRequest(string Name, int HeadIndex);

public sealed record CharacterSummaryDto(
    long CharacterId,
    string Name,
    int Level,
    int ClassId,
    int HeadIndex,
    int OutfitId,
    long Gold,
    string LastMapId);

public sealed record TicketResponse(
    Guid TicketId,
    long CharacterId,
    DateTimeOffset ExpiresAtUtc,
    string GameServerHost,
    int GameServerPort);

public sealed record ClaimLeaseRequest(Guid TicketId, long CharacterId, string ServerInstanceId);

public sealed record HeartbeatLeasesRequest(string ServerInstanceId, IReadOnlyList<LeaseRefDto> Leases);

public sealed record LeaseRefDto(long CharacterId, long SessionGeneration);

public sealed record ReleaseLeaseRequest(long CharacterId, long SessionGeneration, string ServerInstanceId, CheckpointWriteDto? FinalCheckpoint);

public sealed record CheckpointWriteDto(
    long CharacterId,
    long SessionGeneration,
    long CheckpointSeq,
    string MapId,
    int Hp,
    int Mp,
    float? SafeX,
    float? SafeY);

public sealed record CharacterCoreDto(
    long Id,
    long AccountId,
    string Name,
    int Level,
    long Exp,
    int ClassId,
    int? ClassChosenLevel,
    int HeadIndex,
    int OutfitId,
    long Gold,
    int Journey,
    bool ResetUsed,
    bool MpTutorialArmed,
    bool MpTutorialCompleted,
    long Revision);

public sealed record AttributesDto(int Str, int Vit, int Intl, int Agi, int Unspent);

public sealed record ItemInstanceDto(
    long Id,
    int Location,
    int Slot,
    string TemplateId,
    int Rarity,
    int Enhancement,
    int Quantity,
    int Binding);

public sealed record QuestProgressDto(string QuestId, int State, int ActiveGroup, string StateJson);

public sealed record CheckpointDto(
    string MapId,
    int Hp,
    int Mp,
    float? SafeX,
    float? SafeY,
    long CheckpointSeq,
    long SessionGeneration);

public sealed record QuestRight(Guid Id, string QuestId, string Source, string MapId, string TemplateId, float X, float Y);

public sealed record FoodEffectDto(string TemplateId, long ExpiresAtMs);

public sealed record CharacterAggregateDto(
    CharacterCoreDto Character,
    AttributesDto Attributes,
    IReadOnlyList<ItemInstanceDto> Items,
    IReadOnlyList<int> SkillIds,
    IReadOnlyList<QuestProgressDto> Quests,
    IReadOnlyList<string> UnlockFlags,
    CheckpointDto Checkpoint,
    long SessionGeneration,
    IReadOnlyList<QuestRight> Rights,
    FoodEffectDto? Food = null);

public sealed record EconomyCommitRequest(
    Guid CommandId,
    long CharacterId,
    long SessionGeneration,
    long ExpectedRevision,
    long? Gold,
    long? Exp,
    int? Level,
    int? Journey,
    int? ClassId,
    int? ClassChosenLevel,
    bool? ResetUsed,
    bool? MpTutorialArmed,
    bool? MpTutorialCompleted,
    int? OutfitId,
    AttributesDto? Attributes,
    IReadOnlyList<ItemInstanceDto>? Items,
    IReadOnlyList<int>? SkillIds,
    IReadOnlyList<QuestProgressDto>? Quests,
    IReadOnlyList<string>? UnlockFlags,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? FoodTemplateId = null);

public sealed record CommitResultDto(bool Ok, long NewRevision, CharacterCoreDto Character, string Message,
    IReadOnlyList<ItemInstanceDto>? Items = null, FoodEffectDto? Food = null);

public sealed record QuestCommitRequest(
    Guid CommandId,
    long CharacterId,
    long SessionGeneration,
    long ExpectedRevision,
    long? Gold,
    long? Exp,
    int? Level,
    int? Journey,
    int? ClassId,
    int? ClassChosenLevel,
    bool? ResetUsed,
    bool? MpTutorialArmed,
    bool? MpTutorialCompleted,
    int? OutfitId,
    AttributesDto? Attributes,
    IReadOnlyList<ItemInstanceDto>? Items,
    IReadOnlyList<int>? SkillIds,
    IReadOnlyList<QuestProgressDto>? Quests,
    IReadOnlyList<string>? UnlockFlags,
    CheckpointWriteDto? Checkpoint = null,
    QuestRight[]? Rights = null,
    string? ClaimRight = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? FoodTemplateId = null);

public sealed record LootSpawnBatchRequest(IReadOnlyList<WorldLootSpawnDto> Drops);

public sealed record WorldLootSpawnDto(
    Guid ItemInstanceId,
    Guid DeathId,
    string MapId,
    string PayloadJson,
    long? OwnerCharacterId,
    DateTimeOffset ProtectUntilUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record WorldLootActiveDto(
    Guid ItemInstanceId,
    Guid DeathId,
    string MapId,
    string PayloadJson,
    long? OwnerCharacterId,
    DateTimeOffset ProtectUntilUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record LootClaimRequest(
    Guid CommandId,
    Guid ItemInstanceId,
    long CharacterId,
    long SessionGeneration,
    long ExpectedRevision,
    int TargetSlot,
    bool MergeExisting,
    int MergeQuantity,
    string? MapId = null);

public sealed record PotionDebit(Guid CommandId, long CharacterId, string ServerInstanceId,
    long SessionGeneration, long Sequence, long ItemId, string TemplateId, long ExpectedRevision, bool Recovery,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? MatchId = null);

public sealed record LootClaimResponse(bool Ok, long NewRevision, ItemInstanceDto ClaimedItem, string Message);

public sealed record PvpPreArenaState(long CharacterId, string MapId, int Hp, int Mp, float? SafeX, float? SafeY);

public sealed record PvpHoldRequest(
    Guid InviteId,
    string ServerInstanceId,
    long StakeEach,
    long CharAId,
    long CharAGeneration,
    PvpPreArenaState PreArenaA,
    long CharBId,
    long CharBGeneration,
    PvpPreArenaState PreArenaB, long RevisionA, long RevisionB);

public sealed record PvpActiveRequest(Guid InviteId, Guid MatchId, string ServerInstanceId);

public sealed record PvpSettleRequest(Guid MatchId, string Outcome, long? WinnerCharacterId, string ServerInstanceId);

public sealed record PvpAbortRequest(Guid InviteId, string ServerInstanceId, string? Reason = null);

public sealed record DuelBalance(long Id, long Gold, int Journey, long Revision, long CheckpointSeq, bool Q9Ready);
public sealed record PvpEscrowResultDto(bool Ok, Guid InviteId, Guid? MatchId, string Phase, string? Outcome,
    long? WinnerCharacterId, long Fee, DuelBalance[] Players);

public static class ValidationRules
{
    public static bool IsValidCredential(string? raw, string label, out string error)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length < 4)
        {
            error = $"{label} phải có ít nhất 4 ký tự.";
            return false;
        }
        if (raw.Length > 20)
        {
            error = $"{label} tối đa 20 ký tự.";
            return false;
        }
        foreach (char c in raw)
        {
            bool valid = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
            if (!valid)
            {
                error = $"{label} chỉ gồm chữ thường (a-z) và số (0-9).";
                return false;
            }
        }
        error = string.Empty;
        return true;
    }

    public static bool IsValidCharacterName(string? raw, out string trimmed, out string error)
    {
        trimmed = (raw ?? string.Empty).Trim();
        if (trimmed.Length < 2 || trimmed.Length > 16)
        {
            error = "Tên nhân vật phải từ 2 đến 16 ký tự.";
            return false;
        }
        foreach (char c in trimmed)
        {
            if (c < ' ' || c == '<' || c == '>')
            {
                error = "Tên nhân vật không được chứa ký tự điều khiển hoặc < >.";
                return false;
            }
        }
        error = string.Empty;
        return true;
    }

    public static bool IsValidPvpStake(long stake)
    {
        return stake >= 1000 && stake <= 10000 && stake % 1000 == 0;
    }

    public static string ComputePayloadHash(object payload)
    {
        string json = JsonSerializer.Serialize(payload);
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }
}
