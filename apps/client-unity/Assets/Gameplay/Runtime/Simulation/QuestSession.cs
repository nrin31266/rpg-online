using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using UnityEngine;

namespace HuyenLo.Probes.Simulation
{
    /// <summary>
    /// Scene-level MonoBehaviour bridge for the pure-domain QuestStateMachine (Q1-Q12).
    /// </summary>
    public sealed class QuestSession : MonoBehaviour
    {
        private QuestStateMachine machine = new QuestStateMachine();

        private BambooProbeArena arena;
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private ArenaEconomySession economy;
        private GroundLootSession lootSession;
        private WorldInteractableSession interactables;
        private ArenaAudioPresenter audioPresenter;
        private ArenaFeedbackFxPresenter feedbackFx;
        private HuyenLo.Probes.UI.ArenaUiRouter uiRouter;
        [SerializeField] private ArenaMockZoneManager zoneManager;

        private bool subscribedCombat;
        private bool subscribedEconomy;
        private bool subscribedInteractables;
        private bool q5AdvanceGoldGranted;
        private bool q7AdvanceGoldGranted;
        private string lastQuestActionSpeechLine;

        public QuestStateMachine Machine => machine;
        public event Action OnQuestStateChanged;

        public string ActiveTrackerSummary
        {
            get
            {
                ResolveDependencies();
                int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
                return machine.GetActiveTrackerSummary(playerClass);
            }
        }

        private void Awake()
        {
            ResolveDependencies();
        }

        private void Start()
        {
            SubscribeAll();
        }

        private void OnEnable()
        {
            SubscribeAll();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        private void ResolveDependencies()
        {
            if (arena == null) arena = GetComponent<BambooProbeArena>() ?? FindAnyObjectByType<BambooProbeArena>();
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (motor == null) motor = GetComponent<BambooProbeMotor>() ?? FindAnyObjectByType<BambooProbeMotor>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (lootSession == null) lootSession = GetComponent<GroundLootSession>() ?? FindAnyObjectByType<GroundLootSession>();
            if (interactables == null) interactables = GetComponent<WorldInteractableSession>() ?? FindAnyObjectByType<WorldInteractableSession>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
            if (feedbackFx == null) feedbackFx = GetComponent<ArenaFeedbackFxPresenter>() ?? FindAnyObjectByType<ArenaFeedbackFxPresenter>();
            if (uiRouter == null) uiRouter = FindAnyObjectByType<HuyenLo.Probes.UI.ArenaUiRouter>();
            if (zoneManager == null) zoneManager = GetComponent<ArenaMockZoneManager>() ?? FindAnyObjectByType<ArenaMockZoneManager>();
        }

        private void SubscribeAll()
        {
            ResolveDependencies();
            if (combat != null && !subscribedCombat)
            {
                combat.OnMobDied += HandleMobDied;
                combat.OnPlayerSkillCast += HandlePlayerSkillCast;
                subscribedCombat = true;
            }
            if (economy != null && !subscribedEconomy)
            {
                economy.OnItemGained += HandleItemGained;
                economy.OnItemEquipped += HandleItemEquipped;
                economy.OnSkillLearned += HandleSkillLearned;
                economy.OnMpPotionUsed += HandleMpPotionUsed;
                economy.OnItemPurchased += HandleItemPurchased;
                economy.OnFoodUsed += HandleFoodUsed;
                economy.OnAttributeAllocated += HandleAttributeAllocated;
                economy.OnEquipmentEnhanced += HandleEquipmentEnhanced;
                economy.OnClassChanged += HandleClassChanged;
                subscribedEconomy = true;
            }
            if (interactables != null && !subscribedInteractables)
            {
                interactables.OnInteracted += HandleWorldInteracted;
                subscribedInteractables = true;
            }
        }

        private void UnsubscribeAll()
        {
            if (combat != null && subscribedCombat)
            {
                combat.OnMobDied -= HandleMobDied;
                combat.OnPlayerSkillCast -= HandlePlayerSkillCast;
                subscribedCombat = false;
            }
            if (economy != null && subscribedEconomy)
            {
                economy.OnItemGained -= HandleItemGained;
                economy.OnItemEquipped -= HandleItemEquipped;
                economy.OnSkillLearned -= HandleSkillLearned;
                economy.OnMpPotionUsed -= HandleMpPotionUsed;
                economy.OnItemPurchased -= HandleItemPurchased;
                economy.OnFoodUsed -= HandleFoodUsed;
                economy.OnAttributeAllocated -= HandleAttributeAllocated;
                economy.OnEquipmentEnhanced -= HandleEquipmentEnhanced;
                economy.OnClassChanged -= HandleClassChanged;
                subscribedEconomy = false;
            }
            if (interactables != null && subscribedInteractables)
            {
                interactables.OnInteracted -= HandleWorldInteracted;
                subscribedInteractables = false;
            }
        }

        public bool TryAdvanceNpcTalk(NpcId npcId, out string questSpeechLine)
        {
            ResolveDependencies();
            questSpeechLine = null;
            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            int effectiveClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass;
            string npcKey = ToQuestNpcKey(npcId);

            QuestDefinition matchedDef = null;
            QuestStepDefinition matchedStep = null;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (machine.GetQuestState(def.id, level) != QuestState.InProgress)
                    continue;

                int stepIdx = machine.GetActiveStepIndex(def.id);
                if (stepIdx < 0 || stepIdx >= def.steps.Length)
                    continue;

                if (def.id == "Q6" && stepIdx <= 1 && (npcKey == "PhongDu" || npcKey == "DiepLam"))
                {
                    var npcOpts = machine.GetNpcQuestMenuOptions(npcKey, level, playerClass);
                    for (int k = 0; k < npcOpts.Count; k++)
                    {
                        if (npcOpts[k].QuestId == "Q6" && npcOpts[k].Kind == QuestNpcMenuOptionKind.QuestAction)
                        {
                            matchedDef = def;
                            matchedStep = def.steps[npcKey == "PhongDu" ? 0 : 1];
                            break;
                        }
                    }
                    if (matchedDef != null) break;
                    continue;
                }

                var step = def.steps[stepIdx];
                if (step.objectiveKind == QuestObjectiveKind.Talk &&
                    QuestDefinition.ResolveNpcId(step.targetId, effectiveClass) == npcKey)
                {
                    matchedDef = def;
                    matchedStep = step;
                    break;
                }
            }

            if (matchedDef == null)
                return false;

            if (!TryCommitNpcTalk(matchedStep, npcKey, out string reason))
            {
                questSpeechLine = reason;
                return true;
            }
            var postState = machine.GetQuestState(matchedDef.id, level);
            if (postState == QuestState.ReadyToTurnIn)
                audioPresenter?.PlayQuestComplete();
            else
                audioPresenter?.PlayUiClick();

            questSpeechLine = BuildTalkQuestSpeech(matchedDef, matchedStep, npcKey, level, effectiveClass);
            OnQuestStateChanged?.Invoke();
            return true;
        }

        private bool TryCommitNpcTalk(QuestStepDefinition step, string npcKey, out string reason)
        {
            reason = "";
            if (step.stepId == "Q11_S3")
            {
                if (economy == null)
                {
                    reason = "Không tìm thấy hành trang để rèn Trấn Ấn";
                    return false;
                }
                var materials = new[] { (id: "q_nguyen_lieu_co_an", quantity: 3) };
                var seals = new List<(string id, int quantity)>(3);
                for (int i = 0; i < 3; i++)
                {
                    string id = $"q_manh_tran_an_{i + 1}";
                    if ((machine.Q11PlacedSealsMask & (1 << i)) == 0 && economy.CountItem(id) == 0)
                        seals.Add((id, 1));
                }
                if (!economy.CanExchangeQuestItems(seals, out reason, materials)) return false;

                economy.ConsumeQuestItem(materials[0].id, materials[0].quantity);
                Vector2 pos = combat != null ? (Vector2)combat.transform.position : Vector2.zero;
                foreach (var seal in seals)
                    economy.GrantQuestReward(0, 0, seal.id, seal.quantity, pos, "Bách Luyện");
                feedbackFx?.PlayQuestSparkle(pos, combat != null ? combat.transform : null);
                uiRouter?.ShowToast(true, "Bách Luyện đã rèn đủ 3 Mảnh Trấn Ấn.", UI.ToastCategory.Quest);
            }
            machine.OnNpcTalked(npcKey);
            return true;
        }

        public string GetPostQuestActionSpeechHint(QuestNpcMenuOption option, NpcId contextNpc)
        {
            ResolveDependencies();
            if (string.IsNullOrEmpty(option.QuestId)) return "Hãy kiểm tra bảng Nhiệm vụ [Q] để tiếp tục tu hành.";

            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            int effectiveClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass;
            string npcKey = ToQuestNpcKey(contextNpc);

            if (option.Kind == QuestNpcMenuOptionKind.AcceptQuest)
            {
                var def = QuestCatalog.Get(option.QuestId);
                if (def != null && def.steps != null && def.steps.Length > 0)
                {
                    var s0 = def.steps[0];
                    if (def.id == "Q1")
                        return "Khí mạch vừa thức tỉnh, con hãy ghé chào Yên Thảo, Bách Luyện và Mộc An trong Vân Khê Thôn rồi quay lại gặp ta.";
                    if (def.id == "Q2")
                        return "Hãy sang Thanh Trúc Viện phía tây Vân Khê Thôn, mở Hòm Binh Khí lấy Vải Bọc Chuôi mang về.";
                    if (def.id == "Q4")
                        return "Sang Sương Hoa Nguyên diệt Nấm Yêu thu đủ 5 Nấm Sương về đây, ta sẽ tặng con bộ Hắc Giáp hộ thân!";
                    if (def.id == "Q5")
                        return "Hãy mặc Hắc Giáp, dùng 120 Vàng lộ phí mua và ăn 1 phần thức ăn trước khi ra Sương Hoa Nguyên diệt 8 Sương Lang!";
                    if (def.id == "Q6")
                        return "Con đã tới Thanh Trúc Viện. Hãy thỉnh giáo cả Kiếm và Cung rồi hãy chọn phái mình muốn theo.";
                    if (def.id == "Q7")
                        return "Ta đã chuẩn bị nhẫn, Huyền Tinh Thạch và lộ phí cho con. Hãy cường hóa Thanh Phong Giới lên +1 rồi đeo vào tay!";
                    return $"[{def.id}] {def.title}: {s0.summary}.";
                }
            }
            else if (option.Kind == QuestNpcMenuOptionKind.QuestAction)
            {
                if (!string.IsNullOrEmpty(lastQuestActionSpeechLine))
                {
                    string s = lastQuestActionSpeechLine;
                    lastQuestActionSpeechLine = null;
                    return s;
                }
                return $"Đã hoàn tất bước cho nhiệm vụ [{option.QuestId}].";
            }
            else if (option.Kind == QuestNpcMenuOptionKind.TurnInQuest)
            {
                // If another quest just unlocked on this NPC, prompt the player cleanly.
                for (int i = 0; i < QuestCatalog.All.Length; i++)
                {
                    var cand = QuestCatalog.All[i];
                    if (!cand.isOptional &&
                        machine.GetQuestState(cand.id, level) == QuestState.Available &&
                        QuestDefinition.ResolveNpcId(cand.giverNpcId, effectiveClass) == npcKey)
                    {
                        return $"Làm tốt lắm! Hãy mở lại bảng đối thoại với ta để nhận tiếp [{cand.id}] {cand.title}.";
                    }
                }

                for (int i = 0; i < QuestCatalog.All.Length; i++)
                {
                    var cand = QuestCatalog.All[i];
                    if (!cand.isOptional && machine.GetQuestState(cand.id, level) == QuestState.Available)
                    {
                        string giver = QuestDefinition.ResolveNpcId(cand.giverNpcId, effectiveClass);
                        return $"Xuất sắc! Hãy tìm gặp {NpcDisplayName(giver)} để nhận tiếp [{cand.id}] {cand.title}.";
                    }
                }
                return "Làm tốt lắm! Hãy mở [Q] để xem chặng rèn luyện tiếp theo.";
            }

            return option.Label;
        }

        public string GetHudTrackerBody()
        {
            ResolveDependencies();
            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            int effectiveClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass;

            var focus = FindPriorityQuest(level, out var focusState);
            if (focus == null)
            {
                QuestDefinition lockedNext = null;
                for (int i = 0; i < QuestCatalog.All.Length; i++)
                {
                    var q = QuestCatalog.All[i];
                    if (!q.isOptional && !machine.IsQuestCompleted(q.id))
                    {
                        lockedNext = q;
                        break;
                    }
                }
                if (lockedNext != null)
                    return $"Tiếp theo: [{lockedNext.id}] {lockedNext.title}\n> Cần Lv.{lockedNext.requiredLevel} (hiện Lv.{level})";
                return "Đã hoàn tất Q1–Q12\n> Tự do luyện cấp & săn Boss";
            }

            string optTag = focus.isOptional ? "<color=#A9C7D8>[Phụ]</color> " : string.Empty;
            if (focusState == QuestState.ReadyToTurnIn)
            {
                string turnInNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(focus.turnInNpcId, effectiveClass));
                return $"{optTag}<color=#F6D57A>[{focus.id}] {focus.title}</color> <color=#76F2A2>(Xong)</color>\n<color=#76F2A2>> Trả NV:</color> <color=#FFE89E>{turnInNpc}</color>";
            }

            if (focusState == QuestState.Available)
            {
                string giverNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(focus.giverNpcId, effectiveClass));
                return $"<color=#8AD8FF>Nhận NV:</color> {optTag}<color=#F6D57A>[{focus.id}] {focus.title}</color>\n<color=#8AD8FF>> Gặp</color> <color=#FFE89E>{giverNpc}</color>";
            }

            int stepIdx = machine.GetActiveStepIndex(focus.id);
            if (stepIdx >= 0 && stepIdx < focus.steps.Length)
            {
                var step = focus.steps[stepIdx];
                int req = Math.Max(1, step.requiredCount);
                int prog = Math.Min(req, machine.GetStepProgress(focus.id));
                string countColor = prog >= req ? "#76F2A2" : "#FFD66E";
                return $"{optTag}<color=#F6D57A>[{focus.id}] {focus.title}</color>\n• {step.summary} <color={countColor}>({prog}/{req})</color>";
            }

            return $"{optTag}<color=#F6D57A>[{focus.id}] {focus.title}</color>\n<color=#A9C7D8>> Xem chi tiết [Q]</color>";
        }

        public bool TryResolveQuestTarget(out Vector2 worldPos, out string targetLabel, out string directionHint)
        {
            ResolveDependencies();
            worldPos = default;
            targetLabel = null;
            directionHint = null;

            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            int effectiveClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass;
            Vector2 playerPos = combat != null ? (Vector2)combat.transform.position : Vector2.zero;

            var focus = FindPriorityQuest(level, out var focusState);
            if (focus == null)
                return false;

            bool resolved = false;
            if (focusState == QuestState.ReadyToTurnIn)
            {
                string turnInNpc = QuestDefinition.ResolveNpcId(focus.turnInNpcId, effectiveClass);
                resolved = TryGetNpcPosition(turnInNpc, out worldPos);
                targetLabel = $"Trả NV · {NpcDisplayName(turnInNpc)}";
            }
            else if (focusState == QuestState.Available)
            {
                string giverNpc = QuestDefinition.ResolveNpcId(focus.giverNpcId, effectiveClass);
                resolved = TryGetNpcPosition(giverNpc, out worldPos);
                targetLabel = $"Nhận NV · {NpcDisplayName(giverNpc)}";
            }
            else if (focusState == QuestState.InProgress)
            {
                int stepIdx = machine.GetActiveStepIndex(focus.id);
                if (stepIdx < 0 || stepIdx >= focus.steps.Length)
                    return false;

                var step = focus.steps[stepIdx];
                switch (step.objectiveKind)
                {
                    case QuestObjectiveKind.Talk:
                    {
                        string npcKey = ResolveActiveTalkNpc(focus, stepIdx, step, level, playerClass, effectiveClass);
                        resolved = TryGetNpcPosition(npcKey, out worldPos);
                        targetLabel = $"Gặp · {NpcDisplayName(npcKey)}";
                        break;
                    }
                    case QuestObjectiveKind.Interact:
                    {
                        string propId = step.targetId;
                        if (focus.id == "Q11" && stepIdx >= 3)
                        {
                            propId = (machine.Q11PlacedSealsMask & 1) == 0 ? "SealPlacement_1"
                                : (machine.Q11PlacedSealsMask & 2) == 0 ? "SealPlacement_2"
                                : "SealPlacement_3";
                        }
                        resolved = TryResolveAnchorPos(propId, out worldPos, out string propName);
                        targetLabel = !string.IsNullOrEmpty(propName) ? $"Tương tác · {propName}" : $"Tương tác · {step.summary}";
                        break;
                    }
                    case QuestObjectiveKind.Collect:
                    {
                        if (TryFindGroundDropPos(step.targetId, playerPos, out worldPos))
                        {
                            resolved = true;
                            targetLabel = $"Nhặt · {step.summary}";
                        }
                        else if (step.targetId == "q_vai_boc_chuoi" && TryResolveAnchorPos("HV_Q2_SupplyRack", out worldPos, out string rackName))
                        {
                            resolved = true;
                            targetLabel = !string.IsNullOrEmpty(rackName) ? $"Lấy · {rackName}" : "Lấy · Giá Vật Dụng";
                        }
                        break;
                    }
                    case QuestObjectiveKind.Kill:
                    {
                        resolved = false;
                        break;
                    }
                    case QuestObjectiveKind.EnterArea:
                    {
                        resolved = TryResolveAreaPos(step.targetId, out worldPos, out string areaName);
                        targetLabel = !string.IsNullOrEmpty(areaName) ? $"Tới · {areaName}" : $"Tới · {step.summary}";
                        break;
                    }
                    case QuestObjectiveKind.Equip:
                    {
                        worldPos = playerPos + Vector2.up * 2.00f;
                        resolved = true;
                        targetLabel = "Mở Túi [B] trang bị";
                        break;
                    }
                    case QuestObjectiveKind.TriggerAction:
                    {
                        if (step.targetId == "BuyFood")
                        {
                            resolved = TryGetNpcPosition("YenThao", out worldPos);
                            targetLabel = "Mua thức ăn · Yên Thảo";
                        }
                        else if (step.targetId == "UseFood")
                        {
                            worldPos = playerPos + Vector2.up * 2.00f;
                            resolved = true;
                            targetLabel = "Dùng thức ăn [F] / [R]";
                        }
                        else if (step.targetId == "LearnIntroManual")
                        {
                            worldPos = playerPos + Vector2.up * 2.00f;
                            resolved = true;
                            targetLabel = "Học bí kíp [F]";
                        }
                        else if (step.targetId == "ChooseClass")
                        {
                            resolved = TryGetNearestMentorPosition(playerPos, out worldPos, out string mentorName);
                            targetLabel = $"Chọn phái · {mentorName}";
                        }
                        else if (step.targetId == "EnhanceRingPlus1")
                        {
                            resolved = TryGetNpcPosition("BachLuyen", out worldPos);
                            targetLabel = "Cường hóa · Bách Luyện";
                        }
                        else if (step.targetId == "CompletePvpMatch")
                        {
                            resolved = TryGetNpcPosition("HaoVu", out worldPos);
                            targetLabel = "Luận võ · Hạo Vũ";
                        }
                        else
                        {
                            worldPos = playerPos + Vector2.up * 2.00f;
                            resolved = true;
                            targetLabel = step.summary;
                        }
                        break;
                    }
                }
            }

            if (!resolved)
                return false;

            float dx = worldPos.x - playerPos.x;
            directionHint = Mathf.Abs(dx) <= 2.5f
                ? "Gần ngay đây"
                : $"{(dx < 0f ? "Sang trái" : "Sang phải")} · {Mathf.RoundToInt(Mathf.Abs(dx))}m";
            return true;
        }

        private QuestDefinition FindPriorityQuest(int level, out QuestState state)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                QuestState wanted = pass == 0 ? QuestState.ReadyToTurnIn
                    : pass == 1 ? QuestState.InProgress
                    : QuestState.Available;

                QuestDefinition optionalFallback = null;
                for (int i = 0; i < QuestCatalog.All.Length; i++)
                {
                    var def = QuestCatalog.All[i];
                    if (machine.GetQuestState(def.id, level) != wanted)
                        continue;
                    if (!def.isOptional)
                    {
                        state = wanted;
                        return def;
                    }
                    if (optionalFallback == null)
                        optionalFallback = def;
                }

                if (optionalFallback != null)
                {
                    state = wanted;
                    return optionalFallback;
                }
            }

            state = QuestState.Locked;
            return null;
        }

        private string ResolveActiveTalkNpc(QuestDefinition def, int stepIdx, QuestStepDefinition step, int level, int playerClass, int effectiveClass)
        {
            if (def.id == "Q6" && stepIdx <= 1)
            {
                if (machine.GetNpcMarker("PhongDu", level, playerClass) == NpcQuestMarker.ActiveStepExclamation)
                    return "PhongDu";
                if (machine.GetNpcMarker("DiepLam", level, playerClass) == NpcQuestMarker.ActiveStepExclamation)
                    return "DiepLam";
            }
            return QuestDefinition.ResolveNpcId(step.targetId, effectiveClass);
        }

        private string BuildTalkQuestSpeech(QuestDefinition def, QuestStepDefinition step, string npcKey, int level, int effectiveClass)
        {
            switch (step.stepId)
            {
                case "Q1_S1":
                    return "Đan dược hộ thân, luyện đan dưỡng mạch. Ghé lò rèn chào Bách Luyện trước khi rời khu dược nhé.";
                case "Q1_S2":
                    return "Binh khí muốn sắc phải biết tôi rèn. Con sang thương khố chào Mộc An rồi về phục mệnh Lâm Bá đi.";
                case "Q1_S3":
                    return "Hành lý nặng cứ cất ở thương khố ta. Giờ con đủ lễ ra mắt rồi, quay về báo lại với Lâm Bá!";
                case "Q6_S1":
                    return machine.GetActiveStepIndex("Q6") <= 1
                        ? "Kiếm đạo lấy thân pháp áp sát làm gốc. Con hãy qua thỉnh giáo thêm Diệp Lam về Cung thuật!"
                        : "Kiếm – Cung đều đã tỏ tường. Đã đến lúc quyết định môn phái con muốn theo đuổi rồi!";
                case "Q6_S2":
                    return machine.GetActiveStepIndex("Q6") <= 1
                        ? "Cung đạo giữ cự ly, bách bộ xuyên dương. Con hãy qua gặp thêm Phong Du để hiểu Kiếm thuật!"
                        : "Hai đường Kiếm – Cung con đều đã thấu. Hãy lựa chọn truyền thừa phù hợp với căn cốt của mình!";
                case "Q11_S2":
                    return "Nguyên liệu cổ ấn đây rồi! Mau giao cho Bách Luyện tôi luyện phục hồi thành 3 Mảnh Trấn Ấn.";
                case "Q11_S3":
                    return "3 Mảnh Trấn Ấn đã thành hình! Hãy mang đi kích hoạt tại Trúc Ảnh Lâm, Bạch Vân Nhai và Xích Nham Cốc.";
                default:
                    return $"Đã trao đổi cùng {NpcDisplayName(npcKey)} cho nhiệm vụ [{def.id}] {def.title}.";
            }
        }

        private string ResolveCurrentZoneId()
        {
            if (zoneManager == null) zoneManager = GetComponent<ArenaMockZoneManager>() ?? FindAnyObjectByType<ArenaMockZoneManager>();
            return zoneManager != null && !string.IsNullOrEmpty(zoneManager.CurrentZoneId)
                ? zoneManager.CurrentZoneId
                : ArenaMockZoneManager.SandboxZoneId;
        }

        private string ExpectedZoneForNpc(string npcKey)
        {
            if (npcKey == "PhongDu" || npcKey == "DiepLam")
                return ArenaMockZoneManager.ThanhTrucVienZoneId;
            return ArenaMockZoneManager.VanKheZoneId;
        }

        private bool TryGetNpcPosition(string npcKey, out Vector2 pos)
        {
            pos = default;
            if (arena == null || arena.Npcs == null) return false;
            if (!TryParseNpcId(npcKey, out var npcId)) return false;
            int idx = (int)npcId;
            if (idx < 0 || idx >= arena.Npcs.Length || arena.Npcs[idx].view == null) return false;

            if (arena.Npcs[idx].view.gameObject.activeInHierarchy)
            {
                Vector3 p = arena.Npcs[idx].view.transform.position;
                pos = new Vector2(p.x, p.y + 1.95f);
                return true;
            }

            return false;
        }

        private bool TryGetNearestMentorPosition(Vector2 playerPos, out Vector2 pos, out string mentorName)
        {
            bool hasPd = TryGetNpcPosition("PhongDu", out var pdPos);
            bool hasDl = TryGetNpcPosition("DiepLam", out var dlPos);
            if (hasPd && hasDl)
            {
                bool pickPd = Mathf.Abs(pdPos.x - playerPos.x) <= Mathf.Abs(dlPos.x - playerPos.x);
                pos = pickPd ? pdPos : dlPos;
                mentorName = pickPd ? "Phong Du" : "Diệp Lam";
                return true;
            }
            if (hasPd) { pos = pdPos; mentorName = "Phong Du"; return true; }
            if (hasDl) { pos = dlPos; mentorName = "Diệp Lam"; return true; }
            pos = default;
            mentorName = "Phong Du / Diệp Lam";
            return false;
        }

        private bool TryResolveAnchorPos(string id, out Vector2 pos, out string displayName)
        {
            pos = default;
            displayName = null;
            if (interactables == null || string.IsNullOrEmpty(id)) return false;
            if (!interactables.IsAnchorActiveInCurrentZone(id)) return false;
            if (!interactables.TryGetAnchorPosition(id, out Vector3 worldPos)) return false;
            pos = new Vector2(worldPos.x, worldPos.y + 1.35f);
            if (interactables.TryGetDef(id, out var def) && def != null && !string.IsNullOrEmpty(def.displayName))
                displayName = def.displayName;
            return true;
        }

        private bool TryResolveAreaPos(string areaId, out Vector2 pos, out string displayName)
        {
            if (TryResolveAnchorPos(areaId, out pos, out displayName))
                return true;
            string zoneId = ResolveCurrentZoneId();
            if (areaId == "VK_VillageExit" && zoneId == ArenaMockZoneManager.SandboxZoneId)
            {
                float px = combat != null ? combat.transform.position.x : 9.5f;
                pos = px < 60f ? new Vector2(4.5f, 3.5f) : new Vector2(119f, 3.5f);
                displayName = "Lối ra làng";
                return true;
            }
            if (areaId == "CoAnCamDia" && zoneId == ArenaMockZoneManager.CoAnCamDiaZoneId)
            {
                return TryResolveAnchorPos("anchor_coan", out pos, out displayName);
            }
            pos = default;
            displayName = null;
            return false;
        }

        private bool TryFindGroundDropPos(string templateId, Vector2 playerPos, out Vector2 pos)
        {
            pos = default;
            if (lootSession == null || string.IsNullOrEmpty(templateId)) return false;
            var entries = lootSession.Container.Entries;
            float bestDistSq = float.MaxValue;
            bool found = false;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e.TemplateId != templateId) continue;
                float d = (e.Position - playerPos).sqrMagnitude;
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    pos = e.Position + Vector2.up * 0.9f;
                    found = true;
                }
            }
            return found;
        }

        private static bool TryParseNpcId(string key, out NpcId id)
        {
            switch (key)
            {
                case "LamBa": id = NpcId.LamBa; return true;
                case "YenThao": id = NpcId.YenThao; return true;
                case "BachLuyen": id = NpcId.BachLuyen; return true;
                case "MocAn": id = NpcId.MocAn; return true;
                case "PhongDu": id = NpcId.PhongDu; return true;
                case "DiepLam": id = NpcId.DiepLam; return true;
                case "HaoVu": id = NpcId.HaoVu; return true;
                default: id = NpcId.LamBa; return false;
            }
        }

        public static string NpcDisplayName(string npcKey) => npcKey switch
        {
            "LamBa" => "Lâm Bá",
            "YenThao" => "Yên Thảo",
            "BachLuyen" => "Bách Luyện",
            "MocAn" => "Mộc An",
            "PhongDu" => "Phong Du",
            "DiepLam" => "Diệp Lam",
            "HaoVu" => "Hạo Vũ",
            _ => string.IsNullOrEmpty(npcKey) ? "NPC" : npcKey
        };

        public NpcQuestMarker GetNpcMarker(NpcId npcId)
        {
            ResolveDependencies();
            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            return machine.GetNpcMarker(ToQuestNpcKey(npcId), level, playerClass);
        }

        public IReadOnlyList<QuestNpcMenuOption> GetNpcMenuOptions(NpcId npcId)
        {
            ResolveDependencies();
            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            return machine.GetNpcQuestMenuOptions(ToQuestNpcKey(npcId), level, playerClass);
        }

        public ActionResult ExecuteNpcQuestOption(QuestNpcMenuOption option)
            => ExecuteNpcQuestOption(option, NpcId.LamBa, useFallbackActionContext: true);

        public ActionResult ExecuteNpcQuestOption(QuestNpcMenuOption option, NpcId contextNpc)
            => ExecuteNpcQuestOption(option, contextNpc, useFallbackActionContext: false);

        private ActionResult ExecuteNpcQuestOption(QuestNpcMenuOption option, NpcId contextNpc, bool useFallbackActionContext)
        {
            ResolveDependencies();
            int level = combat != null ? combat.PlayerLevel : 1;
            int playerClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            Vector2 playerPos = combat != null ? (Vector2)combat.transform.position : Vector2.zero;

            if (!useFallbackActionContext)
            {
                var options = machine.GetNpcQuestMenuOptions(ToQuestNpcKey(contextNpc), level, playerClass);
                if (!options.Exists(current => current.Kind == option.Kind && current.QuestId == option.QuestId))
                    return ActionResult.Fail("NPC này hiện không có thao tác nhiệm vụ đó");
            }

            switch (option.Kind)
            {
                case QuestNpcMenuOptionKind.AcceptQuest:
                {
                    var supplies = GetMissingStartSupplies(option.QuestId);
                    if (economy != null && !economy.CanExchangeQuestItems(supplies, out string reason))
                        return ActionResult.Fail(reason);
                    if (!machine.TryAcceptQuest(option.QuestId, level, playerClass, out reason))
                        return ActionResult.Fail(reason);
                    foreach (var item in supplies)
                        economy.GrantQuestReward(0, 0, item.id, item.quantity, playerPos, NpcDisplayName(ToQuestNpcKey(contextNpc)));

                    if (option.QuestId == "Q3" && economy != null)
                    {
                        var equipped = economy.GetEquipped(EquipmentSlot.Weapon);
                        if (equipped != null && equipped.templateId == "wpn_khuyet_nhan_kiem")
                            machine.OnItemEquipped("wpn_khuyet_nhan_kiem");
                    }
                    else if (option.QuestId == "Q5" && economy != null)
                    {
                        var equippedArmor = economy.GetEquipped(EquipmentSlot.Armor);
                        if (equippedArmor != null && equippedArmor.templateId == "arm_1_hac_giap")
                            machine.OnItemEquipped("arm_1_hac_giap");
                        if (!q5AdvanceGoldGranted)
                        {
                            q5AdvanceGoldGranted = true;
                            economy.GrantQuestReward(0, 120, null, 0, playerPos, "Yên Thảo");
                        }
                    }
                    else if (option.QuestId == "Q7" && economy != null)
                    {
                        if (HasEnhancedTutorialRing(out bool equippedRing))
                        {
                            machine.OnActionTriggered("EnhanceRingPlus1");
                            if (equippedRing) machine.OnItemEquipped("ring_1_thanh_phong");
                        }
                        else if (!q7AdvanceGoldGranted && economy.Gold < 100)
                        {
                            q7AdvanceGoldGranted = true;
                            economy.GrantQuestReward(0, 100 - economy.Gold, null, 0, playerPos, "Bách Luyện");
                        }
                    }

                    audioPresenter?.PlayUiClick();
                    OnQuestStateChanged?.Invoke();
                    var def = QuestCatalog.Get(option.QuestId);
                    return ActionResult.Success(def != null ? $"Đã nhận: [{def.id}] {def.title}" : "Đã nhận nhiệm vụ");
                }

                case QuestNpcMenuOptionKind.TurnInQuest:
                {
                    var def = QuestCatalog.Get(option.QuestId);
                    var reward = def?.reward;
                    int effectiveClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass;
                    var grants = new List<(string id, int quantity)>(4);
                    var consumes = new List<(string id, int quantity)>();
                    int shownExp = 0;
                    long shownGold = 0;
                    if (economy != null && reward != null && machine.GetQuestState(option.QuestId, level) == QuestState.ReadyToTurnIn)
                    {
                        void AddReward(string id, int quantity)
                        {
                            if (!string.IsNullOrEmpty(id) && quantity > 0) grants.Add((id, quantity));
                        }

                        AddReward(effectiveClass == 1 ? reward.classRewardSwordItemId :
                            effectiveClass == 2 ? reward.classRewardBowItemId : null, 1);
                        if (reward.itemIds != null)
                        {
                            for (int i = 0; i < reward.itemIds.Length; i++)
                                AddReward(reward.itemIds[i], reward.itemQuantities != null && i < reward.itemQuantities.Length
                                    ? reward.itemQuantities[i] : 1);
                        }
                        AddReward(effectiveClass == 1 ? reward.classRewardManualSwordItemId :
                            effectiveClass == 2 ? reward.classRewardManualBowItemId : null, 1);

                        foreach (var step in def.steps)
                        {
                            if (string.IsNullOrEmpty(step.consumesItemId)) continue;
                            int owned = economy.CountItem(step.consumesItemId);
                            // Q11 spends its required items during restoration. Clear any surplus at turn-in.
                            int quantity = def.id == "Q11" ? owned : Math.Max(owned, step.consumesItemQuantity);
                            if (quantity > 0) consumes.Add((step.consumesItemId, quantity));
                        }
                        if (!economy.CanExchangeQuestItems(grants, out string capacityReason, consumes))
                            return ActionResult.Fail(capacityReason);

                        shownExp = reward.exp;
                        if (reward.catchUpTargetLevel > level)
                        {
                            int currentTotal = ProgressionCurve.CumulativeExpAtLevel(level) + economy.CurrentExp;
                            int targetTotal = ProgressionCurve.CumulativeExpAtLevel(reward.catchUpTargetLevel);
                            shownExp = Math.Max(shownExp, targetTotal - currentTotal);
                        }
                        shownGold = reward.gold;
                    }

                    if (!machine.TryTurnInQuest(option.QuestId, playerClass, out _, out string reason))
                        return ActionResult.Fail(reason);

                    int levelBefore = level;
                    if (economy != null)
                    {
                        string npc = NpcDisplayName(QuestDefinition.ResolveNpcId(def.turnInNpcId, effectiveClass));
                        foreach (var item in consumes)
                            economy.ConsumeQuestItem(item.id, item.quantity);
                        foreach (var item in grants)
                            economy.GrantQuestReward(0, 0, item.id, item.quantity, playerPos, npc);
                        economy.GrantQuestReward(shownExp, shownGold, null, 0, playerPos, npc);
                        economy.RecordQuestJourney(option.QuestId);
                        if (option.QuestId == "Q9") economy.RecordPvpJourneyWin();
                    }
                    audioPresenter?.PlayQuestComplete();
                    bool leveledUpOnTurnIn = combat != null && combat.PlayerLevel > levelBefore;
                    if (!leveledUpOnTurnIn)
                        feedbackFx?.PlayQuestSparkle(playerPos, combat != null ? combat.transform : null);
                    OnQuestStateChanged?.Invoke();
                    string bonus = shownGold > 0 && shownExp > 0 ? $" (+{shownGold:N0} Vàng · +{shownExp} EXP)"
                        : shownGold > 0 ? $" (+{shownGold:N0} Vàng)"
                        : shownExp > 0 ? $" (+{shownExp} EXP)"
                        : "";
                    return ActionResult.Success(def != null ? $"Hoàn thành [{def.id}] {def.title}{bonus}" : $"Hoàn thành nhiệm vụ{bonus}");
                }

                case QuestNpcMenuOptionKind.QuestAction:
                {
                    string actionId = option.ActionId;
                    var def = QuestCatalog.Get(option.QuestId);
                    int stepIdx = machine.GetActiveStepIndex(option.QuestId);
                    lastQuestActionSpeechLine = null;
                    if (def != null && stepIdx >= 0 && stepIdx < def.steps.Length &&
                        def.steps[stepIdx].objectiveKind == QuestObjectiveKind.Talk)
                    {
                        var matchedStep = def.steps[stepIdx];
                        if (def.id == "Q6" && stepIdx <= 1 && !useFallbackActionContext)
                            matchedStep = def.steps[contextNpc == NpcId.PhongDu ? 0 : 1];
                        string npcKey = useFallbackActionContext && !string.IsNullOrEmpty(actionId)
                            ? actionId
                            : ToQuestNpcKey(contextNpc);
                        if (!TryCommitNpcTalk(matchedStep, npcKey, out string reason))
                            return ActionResult.Fail(reason);
                        audioPresenter?.PlayUiClick();
                        lastQuestActionSpeechLine = BuildTalkQuestSpeech(def, matchedStep, npcKey, level, machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass);
                    }
                    else if (actionId == "ChooseClass" && !useFallbackActionContext)
                    {
                        return ActionResult.Fail("Hãy chọn Nhập môn Kiếm hoặc Nhập môn Cung với người hướng dẫn");
                    }
                    else
                    {
                        machine.OnActionTriggered(actionId);
                    }

                    OnQuestStateChanged?.Invoke();
                    return ActionResult.Success(option.Label);
                }

                default:
                    return ActionResult.Fail("Tùy chọn nhiệm vụ không hợp lệ");
            }
        }

        public void DevResetToQ1()
        {
            machine = new QuestStateMachine();
            q5AdvanceGoldGranted = false;
            q7AdvanceGoldGranted = false;
            lastQuestActionSpeechLine = null;
            OnQuestStateChanged?.Invoke();
        }

        public void DevJumpBeforeQuest(string questId)
        {
            ResolveDependencies();
            var def = QuestCatalog.Get(questId);
            if (def == null) return;

            int curClass = combat != null ? combat.PlayerClass : machine.SelectedClassId;
            int targetClass = def.order <= 6 ? 0 : (curClass == 2 ? 2 : 1);

            q5AdvanceGoldGranted = def.order > 5;
            q7AdvanceGoldGranted = def.order > 7;
            lastQuestActionSpeechLine = null;
            machine.DevSetProgressBeforeQuest(questId, targetClass);
            economy?.DevPrepareKitForQuest(def.order, def.requiredLevel, targetClass);
            economy?.ResetJourneyTracking();

            uiRouter?.CloseAllModals();
            uiRouter?.ClearNpcFocus();
            uiRouter?.ClearDropFocus();
            uiRouter?.ClearInteractableFocus();

            string giverZone = ExpectedZoneForNpc(def.giverNpcId);
            if (zoneManager != null)
            {
                var giverZoneEntry = zoneManager.FindZone(giverZone);
                Vector2 spawnPos = giverZoneEntry != null && giverZoneEntry.defaultEntryPos != Vector2.zero
                    ? giverZoneEntry.defaultEntryPos
                    : new Vector2(16.5f, 2.30f);
                var zoneEntry = giverZoneEntry;
                if (zoneEntry != null && zoneEntry.npcPlacements != null && TryParseNpcId(def.giverNpcId, out var giverNpcId))
                {
                    for (int i = 0; i < zoneEntry.npcPlacements.Length; i++)
                    {
                        if (zoneEntry.npcPlacements[i].npcId == giverNpcId)
                        {
                            var npcPos = zoneEntry.npcPlacements[i].position;
                            spawnPos = new Vector2(Mathf.Max(2.5f, npcPos.x - 2.2f), npcPos.y + 0.05f);
                            break;
                        }
                    }
                }
                zoneManager.SwitchZone(giverZone, spawnPos);
            }

            OnQuestStateChanged?.Invoke();
            uiRouter?.ShowToast(true, $"Đã chuẩn bị hành trang Lv.{def.requiredLevel} trước <b>[{def.id}] {def.title}</b> — gặp <b>{NpcDisplayName(def.giverNpcId)}</b> để nhận!", UI.ToastCategory.Quest);
        }

        public void CompleteQ9PracticeDuel()
        {
            ApplyQuestProgress(() => machine.OnActionTriggered("CompletePvpMatch"));
        }

        public static string ToQuestNpcKey(NpcId id) => id switch
        {
            NpcId.LamBa => "LamBa",
            NpcId.YenThao => "YenThao",
            NpcId.BachLuyen => "BachLuyen",
            NpcId.MocAn => "MocAn",
            NpcId.PhongDu => "PhongDu",
            NpcId.DiepLam => "DiepLam",
            NpcId.HaoVu => "HaoVu",
            _ => id.ToString()
        };

        public void NotifyZoneEntered(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return;
            ApplyQuestProgress(() =>
            {
                machine.OnAreaEntered(zoneId);
                if (zoneId == ArenaMockZoneManager.CoAnCamDiaZoneId)
                    machine.OnAreaEntered("CoAnCamDia");
            });
        }

        private void ApplyQuestProgress(Action mutator)
        {
            ResolveDependencies();
            int level = combat != null ? combat.PlayerLevel : 1;
            var beforeFocus = FindPriorityQuest(level, out var beforeState);
            mutator?.Invoke();
            var afterFocus = FindPriorityQuest(level, out var afterState);

            if (afterFocus != null && afterState == QuestState.ReadyToTurnIn &&
                (beforeFocus == null || beforeFocus.id != afterFocus.id || beforeState != QuestState.ReadyToTurnIn))
            {
                Vector3 pos = combat != null ? (Vector3)combat.PlayerCenter : transform.position;
                int effClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : (combat != null ? combat.PlayerClass : 0);
                string turnInName = NpcDisplayName(QuestDefinition.ResolveNpcId(afterFocus.turnInNpcId, effClass));
                audioPresenter?.PlayQuestComplete();
                feedbackFx?.PlayQuestSparkle(pos, combat != null ? combat.transform : null);
                uiRouter?.ShowToast(true, $"Đã xong mục tiêu [{afterFocus.id}] — quay về gặp {turnInName} để trả nhiệm vụ!");
            }

            OnQuestStateChanged?.Invoke();
        }

        private void HandleMobDied(BambooProbeCombatSession.MobDeathInfo info)
        {
            ResolveDependencies();
            int playerLv = combat != null ? combat.PlayerLevel : 1;
            economy?.RecordMobJourneyKill(info.IsDummy, info.IsLinhBien, info.IsBoss, info.MobLevel, playerLv);

            bool wasQ4Step0 = machine.IsQuestActive("Q4") && machine.GetActiveStepIndex("Q4") == 0;
            bool wasQ8Step0 = machine.IsQuestActive("Q8") && machine.GetActiveStepIndex("Q8") == 0;
            bool wasQ10Step0 = machine.IsQuestActive("Q10") && machine.GetActiveStepIndex("Q10") == 0;
            bool wasQ11Step0 = machine.IsQuestActive("Q11") && machine.GetActiveStepIndex("Q11") == 0;

            ApplyQuestProgress(() => machine.OnMobKilled(info.MobId, info.IsLinhBien, info.IsBoss));

            if (wasQ4Step0 && info.MobId == "arena-53" && lootSession != null)
            {
                int owned = economy != null ? economy.CountItem("q_nam_suong") : 0;
                if (owned < 5 && UnityEngine.Random.value < 0.35f)
                {
                    lootSession.SpawnQuestDrop(info.Position, "q_nam_suong", 1, "Q4");
                    uiRouter?.ShowToast(true, "Rơi <b>Nấm Sương</b> — bấm [E] nhặt!", UI.ToastCategory.Loot);
                }
            }

            if (wasQ8Step0 && info.MobId == "arena-131" && lootSession != null)
            {
                int owned = economy != null ? economy.CountItem("q_dau_troc_khi") : 0;
                if (owned < 5 && UnityEngine.Random.value < 0.30f)
                {
                    lootSession.SpawnQuestDrop(info.Position, "q_dau_troc_khi", 1, "Q8");
                    uiRouter?.ShowToast(true, "Rơi <b>Dấu Trọc Khí</b> — bấm [E] nhặt!", UI.ToastCategory.Loot);
                }
            }

            if (wasQ10Step0 && info.MobId == "arena-222" && lootSession != null)
            {
                int owned = economy != null ? economy.CountItem("q_vat_chung_doat_mach") : 0;
                if (owned < 6 && UnityEngine.Random.value < 0.30f)
                {
                    lootSession.SpawnQuestDrop(info.Position, "q_vat_chung_doat_mach", 1, "Q10");
                    uiRouter?.ShowToast(true, "Rơi <b>Vật Chứng Đoạt Mạch</b> — bấm [E] nhặt!", UI.ToastCategory.Loot);
                }
            }

            if (wasQ11Step0 && info.MobId == "arena-203" && lootSession != null)
            {
                int owned = economy != null ? economy.CountItem("q_nguyen_lieu_co_an") : 0;
                if (owned < 3 && UnityEngine.Random.value < 0.28f)
                {
                    lootSession.SpawnQuestDrop(info.Position, "q_nguyen_lieu_co_an", 1, "Q11");
                    uiRouter?.ShowToast(true, "Rơi <b>Nguyên Liệu Cổ Ấn</b> — bấm [E] nhặt!", UI.ToastCategory.Loot);
                }
            }
        }

        private void HandleItemGained(string templateId, int quantity)
            => ApplyQuestProgress(() => machine.OnItemCollected(templateId, quantity));

        private void HandleItemEquipped(string templateId)
        {
            if (templateId == "ring_1_thanh_phong" && machine.GetActiveStepIndex("Q7") == 1 &&
                economy.GetEquipped(EquipmentSlot.Ring)?.enhanceLevel < 1)
                return;
            ApplyQuestProgress(() =>
            {
                machine.OnItemEquipped(templateId);
                CreditPreviouslyLearnedIntro();
            });
        }

        private void HandleSkillLearned(int skillIndex)
        {
            if (skillIndex != (machine.SelectedClassId == 1 ? 1 : 4)) return;
            ApplyQuestProgress(CreditPreviouslyLearnedIntro);
        }

        private void HandleMpPotionUsed()
            => ApplyQuestProgress(() => machine.OnActionTriggered("UseMpPotion"));

        private void HandleItemPurchased(string templateId, NpcId npcId)
        {
            var def = economy != null && economy.Catalog != null ? economy.Catalog.Get(templateId) : null;
            if (npcId == NpcId.YenThao && def != null && def.category == ItemCategory.Food)
                ApplyQuestProgress(() => machine.OnActionTriggered("BuyFood"));
        }

        private void HandleFoodUsed()
            => ApplyQuestProgress(() => machine.OnActionTriggered("UseFood"));

        private void HandleAttributeAllocated()
            => ApplyQuestProgress(() => machine.OnActionTriggered("AllocateAttribute"));

        private void HandleEquipmentEnhanced(string templateId, int newLevel)
        {
            if (newLevel >= 1 && templateId == "ring_1_thanh_phong")
                ApplyQuestProgress(() => machine.OnActionTriggered("EnhanceRingPlus1"));
        }

        private bool HasEnhancedTutorialRing(out bool equipped)
        {
            const string ring = "ring_1_thanh_phong";
            var worn = economy.GetEquipped(EquipmentSlot.Ring);
            equipped = worn?.templateId == ring && worn.enhanceLevel >= 1;
            if (equipped) return true;
            for (int i = 0; i < economy.Bag.Capacity; i++)
            {
                var item = economy.Bag.GetSlot(i);
                if (item?.templateId == ring && item.enhanceLevel >= 1) return true;
            }
            return false;
        }

        private List<(string id, int quantity)> GetMissingStartSupplies(string questId)
        {
            var items = new List<(string id, int quantity)>(2);
            if (economy == null) return items;

            void Need(EquipmentSlot slot, string id)
            {
                if (economy.GetEquipped(slot)?.templateId != id && economy.CountItem(id) == 0)
                    items.Add((id, 1));
            }

            switch (questId)
            {
                case "Q3": Need(EquipmentSlot.Weapon, "wpn_khuyet_nhan_kiem"); break;
                case "Q5": Need(EquipmentSlot.Armor, "arm_1_hac_giap"); break;
                case "Q7":
                    Need(EquipmentSlot.Ring, "ring_1_thanh_phong");
                    if (!HasEnhancedTutorialRing(out _) && economy.CountItem(EnhancementRules.EnhanceStoneTemplateId) == 0)
                        items.Add((EnhancementRules.EnhanceStoneTemplateId, 1));
                    break;
            }
            return items;
        }

        private List<(string id, int quantity)> GetMissingIntroClassSupplies(int newClass)
        {
            var items = new List<(string id, int quantity)>(2);
            string weapon = newClass == 1 ? "wpn_kiem_1_bach_hac" : "wpn_cung_1_linh_vu";
            if (economy.GetEquipped(EquipmentSlot.Weapon)?.templateId != weapon && economy.CountItem(weapon) == 0)
                items.Add((weapon, 1));
            string manual = newClass == 1 ? "man_thanh_phong_kiem_pho" : "man_linh_vu_cung_pho";
            if (!combat.IsSkillUnlocked(newClass == 1 ? 1 : 4) && economy.CountItem(manual) == 0)
                items.Add((manual, 1));
            return items;
        }

        internal bool CanGrantIntroClassSupplies(int newClass, int reservedSlots, out string reason)
        {
            reason = "";
            if (newClass == 0 || !machine.IsQuestActive("Q6") || machine.GetActiveStepIndex("Q6") != 2)
                return true;
            ResolveDependencies();
            return economy.CanExchangeQuestItems(GetMissingIntroClassSupplies(newClass), out reason, reservedSlots: reservedSlots);
        }

        private void HandleClassChanged(int newClass)
        {
            if (newClass == 0 || !machine.IsQuestActive("Q6") || machine.GetActiveStepIndex("Q6") != 2)
                return;
            string mentor = newClass == 1 ? "Phong Du" : "Diệp Lam";
            Vector2 pos = combat.transform.position;
            foreach (var item in GetMissingIntroClassSupplies(newClass))
                economy.GrantQuestReward(0, 0, item.id, item.quantity, pos, mentor);

            ApplyQuestProgress(() =>
            {
                machine.OnActionTriggered(newClass == 1 ? "ChooseClassSword" : "ChooseClassBow");
                machine.OnItemEquipped(economy.GetEquipped(EquipmentSlot.Weapon)?.templateId);
                CreditPreviouslyLearnedIntro();
            });
        }

        private void CreditPreviouslyLearnedIntro()
        {
            if (!machine.IsQuestActive("Q6") || machine.GetActiveStepIndex("Q6") < 4) return;
            int introSkill = machine.SelectedClassId == 1 ? 1 : 4;
            if (combat != null && combat.IsSkillUnlocked(introSkill))
                machine.OnActionTriggered("LearnIntroManual");
            if (economy != null && economy.Attributes.Spent > 0)
                machine.OnActionTriggered("AllocateAttribute");
        }

        private void HandlePlayerSkillCast(int skillIndex)
        {
            if (machine.IsQuestActive("Q6") && machine.GetActiveStepIndex("Q6") == 6)
                ApplyQuestProgress(() => machine.OnActionTriggered("CastIntroSkill"));
        }

        private void HandleWorldInteracted(string id, WorldInteractableKind kind)
        {
            ApplyQuestProgress(() =>
            {
                if (kind == WorldInteractableKind.QuestProp)
                    machine.OnPropInteracted(id);
                else if (kind == WorldInteractableKind.EdgeExit || kind == WorldInteractableKind.SpecialGate)
                    machine.OnAreaEntered(id);
            });
        }
    }
}
