using System;
using System.Collections.Generic;
using System.Text;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Pure C# authoritative state machine for Q1-Q12 progression, NPC markers/menus, and MP tutorial onboarding.
    /// </summary>
    public sealed class QuestStateMachine
    {
        private sealed class RuntimeProgress
        {
            public QuestState state;
            public int stepIndex;
            public int stepProgress;
        }

        private readonly Dictionary<string, RuntimeProgress> states = new Dictionary<string, RuntimeProgress>(16);
        private readonly HashSet<string> villageVisits = new HashSet<string>();
        private int hpBought, mpBought;
        private bool q6TalkedPhongDu;
        private bool q6TalkedDiepLam;

        public int SelectedClassId { get; private set; }
        public bool Q9OptionalStarted { get; private set; }
        public bool MpPotionTutorialArmed { get; private set; }
        public bool MpPotionTutorialCompleted { get; private set; }
        public int Q11PlacedSealsMask { get; private set; }

        readonly bool online;

        public QuestStateMachine() : this(false) { }

        public QuestStateMachine(bool online)
        {
            this.online = online;
            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                states[QuestCatalog.All[i].id] = new RuntimeProgress
                {
                    state = QuestState.Locked,
                    stepIndex = 0,
                    stepProgress = 0
                };
            }
        }

        // Rebuild the state used for availability and turn-in from committed rows only.
        public void RestoreOnline(string id, QuestState state, int group, int count, int seals = 0)
        {
            if (!online || !states.TryGetValue(id, out var entry)) throw new ArgumentException(nameof(id));
            entry.state = state;
            entry.stepIndex = group;
            entry.stepProgress = count;
            if (id == "Q11") Q11PlacedSealsMask = seals & 7;
            if (id == "Q9") Q9OptionalStarted = true;
        }

        public void SetSelectedClass(int playerClass)
        {
            if (playerClass >= 0 && playerClass <= 2)
                SelectedClassId = playerClass;
        }

        public QuestState GetQuestState(string questId, int playerLevel)
        {
            var def = QuestCatalog.Get(questId);
            if (def == null || !states.TryGetValue(questId, out var prog))
                return QuestState.Locked;

            if (prog.state == QuestState.InProgress ||
                prog.state == QuestState.ReadyToTurnIn ||
                prog.state == QuestState.Completed)
                return prog.state;

            return ArePrerequisitesMet(def) && playerLevel >= def.requiredLevel
                ? QuestState.Available
                : QuestState.Locked;
        }

        public bool IsQuestCompleted(string questId)
            => states.TryGetValue(questId ?? string.Empty, out var prog) && prog.state == QuestState.Completed;

        public bool IsQuestActive(string questId)
            => states.TryGetValue(questId ?? string.Empty, out var prog) &&
               (prog.state == QuestState.InProgress || prog.state == QuestState.ReadyToTurnIn);

        public int GetActiveStepIndex(string questId)
            => states.TryGetValue(questId ?? string.Empty, out var prog) ? prog.stepIndex : 0;

        public int GetStepProgress(string questId)
            => states.TryGetValue(questId ?? string.Empty, out var prog) ? prog.stepProgress : 0;

        public bool TryAcceptQuest(string questId, int playerLevel, int playerClass, out string reason)
        {
            var def = QuestCatalog.Get(questId);
            if (def == null)
            {
                reason = "Nhiệm vụ không tồn tại";
                return false;
            }

            if (playerClass >= 0 && playerClass <= 2 && SelectedClassId == 0)
                SelectedClassId = playerClass;

            var current = GetQuestState(questId, playerLevel);
            if (current == QuestState.Completed)
            {
                reason = "Nhiệm vụ đã hoàn thành";
                return false;
            }
            if (current == QuestState.InProgress || current == QuestState.ReadyToTurnIn)
            {
                reason = "Nhiệm vụ đang thực hiện";
                return false;
            }
            if (!ArePrerequisitesMet(def))
            {
                reason = "Chưa hoàn thành nhiệm vụ tiền đề";
                return false;
            }
            if (playerLevel < def.requiredLevel)
            {
                reason = $"Cần đạt Lv.{def.requiredLevel}";
                return false;
            }

            var prog = states[questId];
            prog.state = def.steps.Length > 0 ? QuestState.InProgress : QuestState.ReadyToTurnIn;
            prog.stepIndex = 0;
            prog.stepProgress = 0;

            if (questId == "Q1") villageVisits.Clear();
            if (questId == "Q5") hpBought = mpBought = 0;
            if (questId == "Q9")
                Q9OptionalStarted = true;
            if (questId == "Q6")
            {
                q6TalkedPhongDu = false;
                q6TalkedDiepLam = false;
            }
            if (questId == "Q11")
                Q11PlacedSealsMask = 0;

            reason = string.Empty;
            return true;
        }

        public bool TryTurnInQuest(string questId, int playerClass, out QuestRewardDefinition reward, out string reason)
        {
            reward = null;
            var def = QuestCatalog.Get(questId);
            if (def == null || !states.TryGetValue(questId, out var prog))
            {
                reason = "Nhiệm vụ không tồn tại";
                return false;
            }

            if (prog.state != QuestState.ReadyToTurnIn)
            {
                reason = "Nhiệm vụ chưa sẵn sàng trả";
                return false;
            }

            int effectiveClass = SelectedClassId != 0 ? SelectedClassId : playerClass;
            string resolvedTurnIn = QuestDefinition.ResolveNpcId(def.turnInNpcId, effectiveClass);
            if (string.IsNullOrEmpty(resolvedTurnIn))
            {
                reason = "Chưa xác định người hướng dẫn trả nhiệm vụ";
                return false;
            }

            prog.state = QuestState.Completed;
            reward = def.reward;
            reason = string.Empty;
            return true;
        }

        public void OnNpcTalked(string npcId)
        {
            if (string.IsNullOrEmpty(npcId))
                return;

            var village = states["Q1"];
            if (village.state == QuestState.InProgress && IsVillageContact(npcId))
            {
                villageVisits.Add(npcId);
                var quest = QuestCatalog.Get("Q1");
                while (village.state == QuestState.InProgress && villageVisits.Contains(quest.steps[village.stepIndex].targetId))
                    AdvanceStep(quest, village, 1);
            }

            // Q6 allows talking to PhongDu and DiepLam in either order.
            if (states.TryGetValue("Q6", out var q6) && q6.state == QuestState.InProgress && q6.stepIndex <= 1)
            {
                if (npcId == "PhongDu") q6TalkedPhongDu = true;
                if (npcId == "DiepLam") q6TalkedDiepLam = true;

                if (q6TalkedPhongDu && q6TalkedDiepLam)
                {
                    q6.stepIndex = 2;
                    q6.stepProgress = 0;
                }
                else if (q6TalkedPhongDu && q6.stepIndex == 0)
                {
                    q6.stepIndex = 1;
                    q6.stepProgress = 0;
                }
            }

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (def.id == "Q6" || def.id == "Q1")
                    continue;

                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind == QuestObjectiveKind.Talk && step.targetId == npcId)
                    AdvanceStep(def, prog, 1);
            }
        }

        private bool IsVillageContact(string npc) =>
            (npc == "YenThao" || npc == "BachLuyen" || npc == "MocAn") && !villageVisits.Contains(npc);

        public QuestStepDefinition CurrentStep(string id)
        {
            if (!states.TryGetValue(id, out var prog) || prog.state != QuestState.InProgress) return null;
            return QuestCatalog.Get(id).steps[prog.stepIndex];
        }

        public int OutstandingPurchase(string item)
        {
            if (item == "food_1_mach_huong_binh" && CurrentStep("Q4")?.targetId == "BuyFood") return 1;
            if (CurrentStep("Q5") == null) return 0;
            var steps = QuestCatalog.Get("Q5").steps;
            return item == "pot_hp_1" ? Math.Max(0, steps[1].requiredCount - hpBought) :
                item == "pot_mp_1" ? Math.Max(0, steps[2].requiredCount - mpBought) : 0;
        }

        // Orders can be bought in either order, including before equipping the armour.
        public void OnPotionPurchase(string id, int count)
        {
            var prog = states["Q5"];
            if (prog.state != QuestState.InProgress || count <= 0) return;
            if (id == "pot_hp_1") hpBought += count;
            else if (id == "pot_mp_1") mpBought += count;
            else return;
            CreditPotions(prog);
        }

        private void CreditPotions(RuntimeProgress prog)
        {
            var def = QuestCatalog.Get("Q5");
            while (prog.state == QuestState.InProgress)
            {
                var step = def.steps[prog.stepIndex];
                int count = step.targetId == "BuyHp" ? hpBought : step.targetId == "BuyMp" ? mpBought : 0;
                if (count <= prog.stepProgress) break;
                AdvanceStep(def, prog, count - prog.stepProgress);
            }
        }

        public void OnMobKilled(string mobId, bool isLinhBien, bool isBoss, string mapId, int skillIndex = -1)
        {
            if (string.IsNullOrEmpty(mobId))
                return;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind != QuestObjectiveKind.Kill)
                    continue;
                if (step.targetMapId != mapId) continue;
                if (step.requiresIntroSkill && (SelectedClassId == 0 || skillIndex != (SelectedClassId == 1 ? 1 : 4))) continue;
                if (step.targetId != mobId)
                    continue;
                if (step.requiresLinhBien && !isLinhBien)
                    continue;
                if (mobId == "arena-141" && !isBoss)
                    continue;

                AdvanceStep(def, prog, 1);
            }
        }

        public void OnItemCollected(string itemId, int quantity, string mapId)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0)
                return;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind == QuestObjectiveKind.Collect && step.targetId == itemId && step.targetMapId == mapId)
                    AdvanceStep(def, prog, quantity);
            }
        }

        public void OnItemEquipped(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind != QuestObjectiveKind.Equip)
                    continue;

                bool matches = step.targetId == itemId ||
                    (step.targetId == "ClassWeapon1" &&
                     ((SelectedClassId == 1 && itemId == "wpn_kiem_1_bach_hac") ||
                      (SelectedClassId == 2 && itemId == "wpn_cung_1_linh_vu")));
                if (matches)
                {
                    AdvanceStep(def, prog, 1);
                    if (def.id == "Q5") CreditPotions(prog);
                }
            }
        }

        public void OnAreaEntered(string areaId)
        {
            if (string.IsNullOrEmpty(areaId))
                return;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind == QuestObjectiveKind.EnterArea && step.targetId == areaId)
                    AdvanceStep(def, prog, 1);
            }
        }

        public void OnPropInteracted(string propId)
        {
            if (string.IsNullOrEmpty(propId))
                return;

            // Q11 supports free-order placement across SealPlacement_1..3 while in steps 3..5.
            if (states.TryGetValue("Q11", out var q11) && q11.state == QuestState.InProgress && q11.stepIndex >= 3)
            {
                int bit = propId == "SealPlacement_1" ? 1
                    : propId == "SealPlacement_2" ? 2
                    : propId == "SealPlacement_3" ? 4
                    : 0;
                if (bit != 0 && (Q11PlacedSealsMask & bit) == 0)
                {
                    Q11PlacedSealsMask |= bit;
                    var q11Def = QuestCatalog.Get("Q11");
                    AdvanceStep(q11Def, q11, 1);
                    return;
                }
            }

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (def.id == "Q11")
                    continue;

                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind == QuestObjectiveKind.Interact && step.targetId == propId)
                    AdvanceStep(def, prog, 1);
            }
        }

        public void OnActionTriggered(string actionId)
        {
            if (string.IsNullOrEmpty(actionId))
                return;

            if (actionId == "UseMpPotion")
            {
                if (MpPotionTutorialArmed && !MpPotionTutorialCompleted)
                    MpPotionTutorialCompleted = true;
            }

            if (actionId == "BuyHp" || actionId == "BuyMp") return;
            string normalizedAction = actionId;
            if (actionId == "ChooseClassSword")
            {
                SelectedClassId = 1;
                normalizedAction = "ChooseClass";
            }
            else if (actionId == "ChooseClassBow")
            {
                SelectedClassId = 2;
                normalizedAction = "ChooseClass";
            }

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                var step = def.steps[prog.stepIndex];
                if (step.objectiveKind == QuestObjectiveKind.TriggerAction && step.targetId == normalizedAction)
                {
                    if (def.id == "Q6" && normalizedAction == "ChooseClass")
                    {
                        if (SelectedClassId == 0)
                            continue;
                        MpPotionTutorialArmed = true;
                    }
                    AdvanceStep(def, prog, 1);
                }
            }
        }

        public NpcQuestMarker GetNpcMarker(string npcId, int playerLevel, int playerClass)
        {
            if (string.IsNullOrEmpty(npcId))
                return NpcQuestMarker.None;

            int effectiveClass = SelectedClassId != 0 ? SelectedClassId : playerClass;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (states[def.id].state == QuestState.ReadyToTurnIn &&
                    QuestDefinition.ResolveNpcId(def.turnInNpcId, effectiveClass) == npcId)
                    return NpcQuestMarker.TurnInQuestion;
            }

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (GetQuestState(def.id, playerLevel) == QuestState.Available &&
                    QuestDefinition.ResolveNpcId(def.giverNpcId, effectiveClass) == npcId)
                    return NpcQuestMarker.AvailableExclamation;
            }

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state == QuestState.InProgress && IsNpcTargetOfActiveStep(def, prog, npcId, effectiveClass))
                    return NpcQuestMarker.ActiveStepExclamation;
            }

            return NpcQuestMarker.None;
        }

        public List<QuestNpcMenuOption> GetNpcQuestMenuOptions(string npcId, int playerLevel, int playerClass)
        {
            var options = new List<QuestNpcMenuOption>();
            if (string.IsNullOrEmpty(npcId))
                return options;

            int effectiveClass = SelectedClassId != 0 ? SelectedClassId : playerClass;

            // 1. ReadyToTurnIn quests first
            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (states[def.id].state == QuestState.ReadyToTurnIn &&
                    QuestDefinition.ResolveNpcId(def.turnInNpcId, effectiveClass) == npcId)
                {
                    options.Add(new QuestNpcMenuOption(
                        QuestNpcMenuOptionKind.TurnInQuest,
                        def.id,
                        $"Hoàn thành: {def.title}"));
                }
            }

            // 2. Available quests next
            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                if (GetQuestState(def.id, playerLevel) == QuestState.Available &&
                    QuestDefinition.ResolveNpcId(def.giverNpcId, effectiveClass) == npcId)
                {
                    string prefix = def.isOptional ? "Nhận [Tùy chọn]: " : "Nhận nhiệm vụ: ";
                    options.Add(new QuestNpcMenuOption(
                        QuestNpcMenuOptionKind.AcceptQuest,
                        def.id,
                        prefix + def.title));
                }
            }

            // 3. InProgress quest steps targeting this NPC
            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress)
                    continue;

                if (IsNpcTargetOfActiveStep(def, prog, npcId, effectiveClass))
                {
                    var step = def.steps[prog.stepIndex];
                    if (def.id == "Q1") step = Array.Find(def.steps, s => s.targetId == npcId);
                    string actionLabel = step.stepId switch
                    {
                        "Q1_S1" => "Chào Yên Thảo",
                        "Q1_S2" => "Chào Bách Luyện",
                        "Q1_S3" => "Chào Mộc An",
                        "Q6_S1" => "Thỉnh giáo Kiếm",
                        "Q6_S2" => "Thỉnh giáo Cung",
                        "Q11_S2" => "Trình nguyên liệu",
                        "Q11_S3" => "Rèn 3 Trấn Ấn",
                        _ => $"{def.title}: {step.summary}"
                    };
                    options.Add(new QuestNpcMenuOption(
                        QuestNpcMenuOptionKind.QuestAction,
                        def.id,
                        actionLabel,
                        step.targetId));
                }
            }

            return options;
        }

        public string GetActiveTrackerSummary(int playerClass)
        {
            int effectiveClass = SelectedClassId != 0 ? SelectedClassId : playerClass;
            var sb = new StringBuilder();

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var prog = states[def.id];
                if (prog.state != QuestState.InProgress && prog.state != QuestState.ReadyToTurnIn)
                    continue;

                if (sb.Length > 0)
                    sb.Append('\n');

                string optionalTag = def.isOptional ? "[Tùy chọn] " : string.Empty;
                if (prog.state == QuestState.ReadyToTurnIn)
                {
                    string turnInNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(def.turnInNpcId, effectiveClass));
                    sb.Append($"{optionalTag}{def.id} {def.title}: Quay về gặp {turnInNpc} để báo cáo");
                }
                else
                {
                    var step = def.steps[prog.stepIndex];
                    string countSuffix = step.requiredCount > 1
                        ? $" ({prog.stepProgress}/{step.requiredCount})"
                        : string.Empty;
                    sb.Append($"{optionalTag}{def.id} {def.title}: {step.summary}{countSuffix}");
                }
            }

            return sb.Length > 0 ? sb.ToString() : "Chưa có nhiệm vụ đang nhận";
        }

        private bool ArePrerequisitesMet(QuestDefinition def)
        {
            // A pre-ONL-11 journal may have Q12 and its tier III kit without a Q11 row.
            if (online && def.id == "Q11" && (IsQuestActive("Q12") || IsQuestCompleted("Q12"))) return false;
            if (def.prerequisiteQuestIds == null)
                return true;

            for (int i = 0; i < def.prerequisiteQuestIds.Length; i++)
            {
                if (!IsQuestCompleted(def.prerequisiteQuestIds[i]))
                    return false;
            }
            return true;
        }

        private void AdvanceStep(QuestDefinition def, RuntimeProgress prog, int delta)
        {
            var step = def.steps[prog.stepIndex];
            prog.stepProgress = Math.Min(step.requiredCount, prog.stepProgress + delta);
            if (prog.stepProgress < step.requiredCount)
                return;

            prog.stepIndex++;
            prog.stepProgress = 0;
            if (prog.stepIndex >= def.steps.Length)
            {
                prog.stepIndex = def.steps.Length;
                prog.state = QuestState.ReadyToTurnIn;
            }
        }

        private bool IsNpcTargetOfActiveStep(QuestDefinition def, RuntimeProgress prog, string npcId, int effectiveClass)
        {
            if (prog.stepIndex < 0 || prog.stepIndex >= def.steps.Length)
                return false;

            if (def.id == "Q1") return IsVillageContact(npcId);
            if (def.id == "Q6" && prog.stepIndex <= 1)
            {
                return (npcId == "PhongDu" && !q6TalkedPhongDu) ||
                       (npcId == "DiepLam" && !q6TalkedDiepLam);
            }

            var step = def.steps[prog.stepIndex];
            if (step.objectiveKind == QuestObjectiveKind.Talk)
                return QuestDefinition.ResolveNpcId(step.targetId, effectiveClass) == npcId;

            if (step.objectiveKind == QuestObjectiveKind.TriggerAction)
            {
                if (step.targetId == "SellQ4Sample")
                    return npcId == "BachLuyen";
                if (step.targetId == "BuyFood" || step.targetId == "BuyHp" || step.targetId == "BuyMp")
                    return npcId == "YenThao";
                if (step.targetId == "CompletePvpMatch")
                    return npcId == "HaoVu";
                if (step.targetId == "ChooseClass")
                    return npcId == "PhongDu" || npcId == "DiepLam";
            }

            return false;
        }

        public void DevSetProgressBeforeQuest(string targetQuestId, int selectedClassId = 0)
        {
            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var prog = states[QuestCatalog.All[i].id];
                prog.state = QuestState.Locked;
                prog.stepIndex = 0;
                prog.stepProgress = 0;
            }
            q6TalkedPhongDu = false;
            q6TalkedDiepLam = false;
            villageVisits.Clear();
            hpBought = mpBought = 0;
            Q9OptionalStarted = false;
            MpPotionTutorialArmed = false;
            MpPotionTutorialCompleted = false;
            Q11PlacedSealsMask = 0;

            var target = QuestCatalog.Get(targetQuestId);
            if (target == null) return;

            SelectedClassId = target.order >= 7 ? (selectedClassId == 2 ? 2 : 1) : 0;
            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var q = QuestCatalog.All[i];
                if (!q.isOptional && q.order < target.order)
                {
                    var prog = states[q.id];
                    prog.state = QuestState.Completed;
                    prog.stepIndex = q.steps != null ? q.steps.Length : 0;
                    prog.stepProgress = 0;
                }
            }
        }

        private static string NpcDisplayName(string npcId)
        {
            switch (npcId)
            {
                case "LamBa": return "Lâm Bá";
                case "YenThao": return "Yên Thảo";
                case "BachLuyen": return "Bách Luyện";
                case "MocAn": return "Mộc An";
                case "PhongDu": return "Phong Du";
                case "DiepLam": return "Diệp Lam";
                case "HaoVu": return "Hạo Vũ";
                default: return npcId ?? "NPC";
            }
        }
    }
}
