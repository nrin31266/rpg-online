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
        private ArenaEconomySession economy;
        private GroundLootSession lootSession;
        private WorldInteractableSession interactables;
        private ArenaAudioPresenter audioPresenter;

        private bool subscribedCombat;
        private bool subscribedEconomy;
        private bool subscribedInteractables;
        private bool q5AdvanceGoldGranted;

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
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (lootSession == null) lootSession = GetComponent<GroundLootSession>() ?? FindAnyObjectByType<GroundLootSession>();
            if (interactables == null) interactables = GetComponent<WorldInteractableSession>() ?? FindAnyObjectByType<WorldInteractableSession>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
        }

        private void SubscribeAll()
        {
            ResolveDependencies();
            if (combat != null && !subscribedCombat)
            {
                combat.OnMobDied += HandleMobDied;
                subscribedCombat = true;
            }
            if (economy != null && !subscribedEconomy)
            {
                economy.OnItemGained += HandleItemGained;
                economy.OnItemEquipped += HandleItemEquipped;
                economy.OnMpPotionUsed += HandleMpPotionUsed;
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
                subscribedCombat = false;
            }
            if (economy != null && subscribedEconomy)
            {
                economy.OnItemGained -= HandleItemGained;
                economy.OnItemEquipped -= HandleItemEquipped;
                economy.OnMpPotionUsed -= HandleMpPotionUsed;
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

            machine.OnNpcTalked(npcKey);
            var postState = machine.GetQuestState(matchedDef.id, level);
            if (postState == QuestState.ReadyToTurnIn)
                audioPresenter?.PlayQuestComplete();
            else
                audioPresenter?.PlayUiClick();

            questSpeechLine = BuildTalkQuestSpeech(matchedDef, matchedStep, npcKey, level, effectiveClass);
            OnQuestStateChanged?.Invoke();
            return true;
        }

        public string GetPostQuestActionSpeechHint(QuestNpcMenuOption option, NpcId contextNpc)
        {
            ResolveDependencies();
            if (string.IsNullOrEmpty(option.QuestId)) return "Hãy kiểm tra bảng Nhiệm vụ [Q] để đi tiếp nhé.";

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
                        return "Chào mừng tới Vân Khê Thôn! Con hãy trò chuyện với Yên Thảo, Bách Luyện, Mộc An rồi ra cổng làng nhé.";
                    if (def.id == "Q2")
                        return "Con hãy sang bãi Tây, kiểm tra Giá Vật Tư và nhặt Vải Bọc Chuôi mang về cho ta.";
                    if (def.id == "Q6")
                        return "Hãy gặp cả Phong Du (Kiếm) và Diệp Lam (Cung) để tìm hiểu trước khi bái sư nhập môn.";
                    return $"Nhiệm vụ {def.title}: {s0.summary}.";
                }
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

            string optTag = focus.isOptional ? "[Phụ] " : string.Empty;
            if (focusState == QuestState.ReadyToTurnIn)
            {
                string turnInNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(focus.turnInNpcId, effectiveClass));
                return $"{optTag}[{focus.id}] {focus.title} (Xong)\n> Trả NV: {turnInNpc}";
            }

            if (focusState == QuestState.Available)
            {
                string giverNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(focus.giverNpcId, effectiveClass));
                return $"Nhận NV: {optTag}[{focus.id}] {focus.title}\n> Gặp {giverNpc}";
            }

            int stepIdx = machine.GetActiveStepIndex(focus.id);
            if (stepIdx >= 0 && stepIdx < focus.steps.Length)
            {
                var step = focus.steps[stepIdx];
                int req = Math.Max(1, step.requiredCount);
                int prog = Math.Min(req, machine.GetStepProgress(focus.id));
                return $"{optTag}[{focus.id}] {focus.title}\n• {step.summary} ({prog}/{req})";
            }

            return $"{optTag}[{focus.id}] {focus.title}\n> Xem chi tiết [Q]";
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
                        if (!resolved && focus.id == "Q11")
                            resolved = TryResolveAnchorPos("anchor_west_camp", out worldPos, out propName);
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
                            targetLabel = !string.IsNullOrEmpty(rackName) ? $"Lấy · {rackName}" : "Lấy · Giá Vật Tư";
                        }
                        else
                        {
                            string sourceMobId = step.targetId == "q_dau_troc_khi" ? "arena-131" : string.Empty;
                            resolved = TryGetMobTargetPosition(sourceMobId, false, playerPos, out worldPos, out string mobName);
                            targetLabel = $"Săn · {mobName}";
                        }
                        break;
                    }
                    case QuestObjectiveKind.Kill:
                    {
                        resolved = TryGetMobTargetPosition(step.targetId, step.requiresLinhBien, playerPos, out worldPos, out string mobName);
                        targetLabel = step.targetId == "arena-141" ? "NV · Boss" : $"Hạ · {mobName}";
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
                        worldPos = playerPos + Vector2.up * 2.2f;
                        resolved = true;
                        targetLabel = "Mở Túi [B] trang bị";
                        break;
                    }
                    case QuestObjectiveKind.TriggerAction:
                    {
                        if (step.targetId == "SellQ4Sample")
                        {
                            resolved = TryGetNpcPosition("BachLuyen", out worldPos);
                            targetLabel = "Gặp · Bách Luyện";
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
                            worldPos = playerPos + Vector2.up * 2.2f;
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
                    return "Khí sắc con còn non lắm! Nhớ ghé Bách Luyện bên lò rèn rồi hãy ra cổng làng nhé.";
                case "Q1_S2":
                    return "Kiếm tốt cần biết bảo dưỡng. Qua gặp Mộc An ở kho nghỉ rồi ra quan sát cổng làng đi.";
                case "Q1_S3":
                    return "Đồ nặng cứ gửi chỗ ta. Giờ con ra cổng làng quan sát một vòng rồi về báo Lâm Bá!";
                case "Q6_S1":
                    return machine.GetActiveStepIndex("Q6") <= 1
                        ? "Kiếm đạo lấy thân pháp cận chiến làm gốc. Con hãy qua hỏi thêm Diệp Lam về Cung thuật nhé!"
                        : "Con đã rõ cả Kiếm lẫn Cung rồi! Hãy chọn một môn phái phù hợp để nhập môn.";
                case "Q6_S2":
                    return machine.GetActiveStepIndex("Q6") <= 1
                        ? "Cung đạo giữ cự ly, bắn tỉa chuẩn xác. Con hãy qua hỏi thêm Phong Du về Kiếm thuật nhé!"
                        : "Con đã hiểu cả hai đường Kiếm – Cung rồi! Hãy quyết định môn phái mình theo đuổi.";
                case "Q11_S2":
                    return "Nguyên liệu cổ ấn đây rồi! Mau mang qua Bách Luyện phục hồi thành 3 mảnh ấn.";
                case "Q11_S3":
                    return "Ta đã rèn lại 3 mảnh cổ ấn. Hãy mang chúng đi đặt tại 3 điểm trấn ấn!";
                default:
                    return $"Đã trao đổi cùng {NpcDisplayName(npcKey)} cho nhiệm vụ [{def.id}] {def.title}.";
            }
        }

        private bool TryGetNpcPosition(string npcKey, out Vector2 pos)
        {
            pos = default;
            if (arena == null || arena.Npcs == null) return false;
            if (!TryParseNpcId(npcKey, out var npcId)) return false;
            int idx = (int)npcId;
            if (idx < 0 || idx >= arena.Npcs.Length || arena.Npcs[idx].view == null) return false;
            Vector3 p = arena.Npcs[idx].view.transform.position;
            pos = new Vector2(p.x, p.y + 2.5f);
            return true;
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
            if (!interactables.TryGetAnchorPosition(id, out Vector3 worldPos)) return false;
            pos = new Vector2(worldPos.x, worldPos.y + 1.6f);
            if (interactables.TryGetDef(id, out var def) && def != null && !string.IsNullOrEmpty(def.displayName))
                displayName = def.displayName;
            return true;
        }

        private bool TryResolveAreaPos(string areaId, out Vector2 pos, out string displayName)
        {
            if (TryResolveAnchorPos(areaId, out pos, out displayName))
                return true;
            if (areaId == "VK_VillageExit")
                return TryResolveAnchorPos("exit_west_portal", out pos, out displayName)
                    || TryResolveAnchorPos("anchor_west_camp", out pos, out displayName);
            if (areaId == "CoAnCamDia")
                return TryResolveAnchorPos("gate_west_trial", out pos, out displayName)
                    || TryResolveAnchorPos("exit_west_portal", out pos, out displayName);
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

        private bool TryGetMobTargetPosition(string mobId, bool requiresLinhBien, Vector2 playerPos, out Vector2 pos, out string label)
        {
            pos = default;
            label = "Quái vật";
            var mobs = combat?.Mobs;
            if (mobs == null || mobs.Length == 0) return false;

            int exactAlive = -1, exactAny = -1, fallbackAlive = -1, fallbackAny = -1;
            float bestExactAlive = float.MaxValue, bestExactAny = float.MaxValue;
            float bestFallAlive = float.MaxValue, bestFallAny = float.MaxValue;

            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                if (m.view == null || m.view.Definition == null) continue;
                var def = m.view.Definition;
                Vector2 mPos = m.hp > 0 ? (Vector2)m.view.transform.position : m.home;
                float distSq = (mPos - playerPos).sqrMagnitude;

                bool exactMatch = !string.IsNullOrEmpty(mobId) &&
                    (def.id == mobId || (mobId == "arena-0" && def.dummy)) &&
                    (!requiresLinhBien || m.IsLinhBien);
                if (exactMatch)
                {
                    if (m.hp > 0 && distSq < bestExactAlive) { bestExactAlive = distSq; exactAlive = i; }
                    if (distSq < bestExactAny) { bestExactAny = distSq; exactAny = i; }
                }

                bool roleMatch = (mobId == "arena-141" && def.boss)
                    || (requiresLinhBien && m.IsLinhBien)
                    || (mobId != "arena-141" && mobId != "arena-0" && !requiresLinhBien && !def.dummy);
                if (roleMatch)
                {
                    if (m.hp > 0 && distSq < bestFallAlive) { bestFallAlive = distSq; fallbackAlive = i; }
                    if (distSq < bestFallAny) { bestFallAny = distSq; fallbackAny = i; }
                }
            }

            int picked = exactAlive >= 0 ? exactAlive : exactAny >= 0 ? exactAny : fallbackAlive >= 0 ? fallbackAlive : fallbackAny;
            if (picked < 0) return false;

            var chosen = mobs[picked];
            var cDef = chosen.view.Definition;
            Vector2 cPos = chosen.hp > 0 ? (Vector2)chosen.view.transform.position : chosen.home;
            pos = cPos + Vector2.up * (cDef.boss ? 3.2f : 2.1f);
            label = CleanMobDisplayName(cDef.displayName);
            return true;
        }

        private static string CleanMobDisplayName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Quái";
            int sep = raw.IndexOf(" / ", StringComparison.Ordinal);
            if (sep >= 0) raw = raw.Substring(0, sep);
            int dash = raw.IndexOf(" — ", StringComparison.Ordinal);
            if (dash >= 0) raw = raw.Substring(0, dash);
            return raw;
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

            switch (option.Kind)
            {
                case QuestNpcMenuOptionKind.AcceptQuest:
                {
                    if (!machine.TryAcceptQuest(option.QuestId, level, playerClass, out string reason))
                        return ActionResult.Fail(reason);

                    if (option.QuestId == "Q3" && economy != null)
                    {
                        var equipped = economy.GetEquipped(EquipmentSlot.Weapon);
                        if (economy.CountItem("wpn_khuyet_nhan_kiem") == 0 &&
                            (equipped == null || equipped.templateId != "wpn_khuyet_nhan_kiem"))
                        {
                            economy.GrantQuestReward(0, 0, "wpn_khuyet_nhan_kiem", 1, playerPos);
                        }
                    }
                    else if (option.QuestId == "Q5" && !q5AdvanceGoldGranted && economy != null)
                    {
                        q5AdvanceGoldGranted = true;
                        economy.GrantQuestReward(0, 320, null, 0, playerPos);
                    }

                    OnQuestStateChanged?.Invoke();
                    var def = QuestCatalog.Get(option.QuestId);
                    return ActionResult.Success(def != null ? $"Đã nhận nhiệm vụ: {def.title}" : "Đã nhận nhiệm vụ");
                }

                case QuestNpcMenuOptionKind.TurnInQuest:
                {
                    if (!machine.TryTurnInQuest(option.QuestId, playerClass, out var reward, out string reason))
                        return ActionResult.Fail(reason);

                    if (economy != null && reward != null)
                    {
                        int expGrant = reward.exp;
                        if (reward.catchUpTargetLevel > level)
                        {
                            int curTotal = ProgressionCurve.CumulativeExpAtLevel(level) + economy.CurrentExp;
                            int targetTotal = ProgressionCurve.CumulativeExpAtLevel(reward.catchUpTargetLevel);
                            expGrant = Math.Max(expGrant, Math.Max(0, targetTotal - curTotal));
                        }

                        int effClass = machine.SelectedClassId != 0 ? machine.SelectedClassId : playerClass;
                        string primaryItem = effClass == 1 ? reward.classRewardSwordItemId
                            : effClass == 2 ? reward.classRewardBowItemId
                            : null;
                        int primaryQty = string.IsNullOrEmpty(primaryItem) ? 0 : 1;

                        if (string.IsNullOrEmpty(primaryItem) && reward.itemIds != null && reward.itemIds.Length > 0)
                        {
                            primaryItem = reward.itemIds[0];
                            primaryQty = reward.itemQuantities != null && reward.itemQuantities.Length > 0 ? reward.itemQuantities[0] : 1;
                            economy.GrantQuestReward(expGrant, reward.gold, primaryItem, primaryQty, playerPos);
                            for (int i = 1; i < reward.itemIds.Length; i++)
                            {
                                int q = reward.itemQuantities != null && i < reward.itemQuantities.Length ? reward.itemQuantities[i] : 1;
                                economy.GrantQuestReward(0, 0, reward.itemIds[i], q, playerPos);
                            }
                        }
                        else
                        {
                            economy.GrantQuestReward(expGrant, reward.gold, primaryItem, primaryQty, playerPos);
                            if (reward.itemIds != null)
                            {
                                for (int i = 0; i < reward.itemIds.Length; i++)
                                {
                                    int q = reward.itemQuantities != null && i < reward.itemQuantities.Length ? reward.itemQuantities[i] : 1;
                                    economy.GrantQuestReward(0, 0, reward.itemIds[i], q, playerPos);
                                }
                            }
                        }

                        string manualItem = effClass == 1 ? reward.classRewardManualSwordItemId
                            : effClass == 2 ? reward.classRewardManualBowItemId
                            : null;
                        if (!string.IsNullOrEmpty(manualItem))
                            economy.GrantQuestReward(0, 0, manualItem, 1, playerPos);
                    }

                    audioPresenter?.PlayQuestComplete();
                    OnQuestStateChanged?.Invoke();
                    var def = QuestCatalog.Get(option.QuestId);
                    return ActionResult.Success(def != null ? $"Hoàn thành: {def.title}" : "Hoàn thành nhiệm vụ");
                }

                case QuestNpcMenuOptionKind.QuestAction:
                {
                    string actionId = option.ActionId;
                    var def = QuestCatalog.Get(option.QuestId);
                    int stepIdx = machine.GetActiveStepIndex(option.QuestId);
                    if (def != null && stepIdx >= 0 && stepIdx < def.steps.Length &&
                        def.steps[stepIdx].objectiveKind == QuestObjectiveKind.Talk)
                    {
                        string npcKey = useFallbackActionContext && !string.IsNullOrEmpty(actionId)
                            ? actionId
                            : ToQuestNpcKey(contextNpc);
                        machine.OnNpcTalked(npcKey);
                    }
                    else if (actionId == "ChooseClass" && !useFallbackActionContext)
                    {
                        if (contextNpc == NpcId.PhongDu)
                            machine.OnActionTriggered("ChooseClassSword");
                        else if (contextNpc == NpcId.DiepLam)
                            machine.OnActionTriggered("ChooseClassBow");
                        else
                            machine.OnActionTriggered("ChooseClass");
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
            OnQuestStateChanged?.Invoke();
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

        private void HandleMobDied(BambooProbeCombatSession.MobDeathInfo info)
        {
            machine.OnMobKilled(info.MobId, info.IsLinhBien, info.IsBoss);
            OnQuestStateChanged?.Invoke();
        }

        private void HandleItemGained(string templateId, int quantity)
        {
            machine.OnItemCollected(templateId, quantity);
            OnQuestStateChanged?.Invoke();
        }

        private void HandleItemEquipped(string templateId)
        {
            machine.OnItemEquipped(templateId);
            OnQuestStateChanged?.Invoke();
        }

        private void HandleMpPotionUsed()
        {
            machine.OnActionTriggered("UseMpPotion");
            OnQuestStateChanged?.Invoke();
        }

        private void HandleWorldInteracted(string id, WorldInteractableKind kind)
        {
            if (kind == WorldInteractableKind.QuestProp)
                machine.OnPropInteracted(id);
            else if (kind == WorldInteractableKind.EdgeExit || kind == WorldInteractableKind.SpecialGate)
                machine.OnAreaEntered(id);
            OnQuestStateChanged?.Invoke();
        }
    }
}
