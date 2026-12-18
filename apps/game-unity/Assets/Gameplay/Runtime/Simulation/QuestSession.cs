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

                if (def.id == "Q1")
                {
                    var options = machine.GetNpcQuestMenuOptions(npcKey, level, playerClass);
                    if (!options.Exists(o => o.QuestId == def.id && o.Kind == QuestNpcMenuOptionKind.QuestAction)) continue;
                    matchedDef = def;
                    matchedStep = Array.Find(def.steps, x => x.targetId == npcKey);
                    break;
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
                var materials = new[] { (id: "q_nguyen_lieu_co_an", quantity: QuestCatalog.Get("Q11").steps[0].requiredCount) };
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

            if (option.Kind == QuestNpcMenuOptionKind.QuestAction)
            {
                var response = lastQuestActionSpeechLine;
                lastQuestActionSpeechLine = null;
                return response ?? option.Label;
            }
            return QuestReply(option, contextNpc, (combat != null && combat.PlayerClass == 1) || machine.SelectedClassId == 1);
        }

        public static string QuestReply(QuestNpcMenuOption option, NpcId contextNpc, bool sword)
        {
            if (option.Kind == QuestNpcMenuOptionKind.AcceptQuest)
                return option.QuestId switch
                {
                    "Q1" => "Sáng nay ta chẳng nghe tiếng chim bên bến. Con ghé thăm Yên Thảo, Bách Luyện và Mộc An, xem họ có thấy gì lạ không.",
                    "Q2" => "Bách Luyện cần vải bọc chuôi kiếm. Qua lối tây, nhảy lên bậc đá ở Thanh Trúc Viện. Cuộn vải còn trong hòm binh khí đấy.",
                    "Q3" => "Ta vừa bọc lại chuôi cho vừa tay con. Trang bị kiếm, sang Thanh Trúc Viện phá bốn bù nhìn. Nhớ bước vào tầm rồi mới vung kiếm.",
                    "Q4" => "Bụng rỗng mà vào rừng sao? Ăn Mạch Hương Bính để hồi sức dần. Ta cần năm Nấm Sương từ đám Nấm Yêu ngoài cửa đông.",
                    "Q5" => "Sương Lang đã kéo xuống ven thôn. Mặc Hắc Giáp, lấy 320 Vàng này mua hai bình hồi máu và hai bình hồi linh lực. Hãy đẩy lùi tám con.",
                    "Q6" => "Người cầm kiếm bước tới nơi cung thủ thường lùi. Hãy nghe cả ta và Diệp Lam trước khi chọn đường của mình.",
                    "Q7" => "Thấy vết rạn trên mặt nhẫn chứ? Con thử dùng Huyền Tinh Thạch cường hóa Thanh Phong Giới lên +1 rồi đeo vào xem.",
                    "Q8" => "Trúc Giáp Thú vừa húc đổ cả bụi trúc già. Tìm năm Dấu Trọc Khí trên giáp chúng rồi lần theo dấu con Linh Biến.",
                    "Q9" => "Đánh yêu vật đã quen rồi, giờ thử sức với đồng môn nhé? Trên đài, chỉ cần sơ hở một nhịp là đổi thế ngay.",
                    "Q10" => "Ba đoàn hàng bị chặn mà Vàng vẫn còn nguyên. Chỉ mất bản đồ mạch đá. Tìm ba vật chứng ở Bạch Vân Nhai rồi lần sang Xích Nham Cốc.",
                    "Q11" => "Bọn Lực Sĩ đang vác đá khắc ấn ra khỏi cốc. Lấy lại sáu phần Nguyên Liệu Cổ Ấn, mang cho Lâm Bá xem trước khi ta nhóm lò.",
                    "Q12" => "Đất vẫn rung. Hãy mang vũ khí mới, học đại chiêu và chuẩn bị thuốc. Qua mười Đao Vệ là đến chỗ Cự Thú. Khi nó dồn sức tung Địa Chấn, hãy nhảy lên ngay trước lúc mặt đất rung. Ta đợi con ở bến.",
                    _ => option.Label
                };
            return option.QuestId switch
            {
                "Q1" => "Đến cả Yên Thảo cũng thấy lạ ư? Để ta xem lại dòng nước. Con đến chỗ Mộc An, có việc nhờ con đấy.",
                "Q2" => "Tốt, cả cuộn vải còn khô nguyên. Bách Luyện đang đợi con bên lò rèn, thanh kiếm đầu tiên của con sắp xong rồi.",
                "Q3" => "Chuôi kiếm đã in dấu tay con rồi đấy. Trước khi ra cửa đông, ghé dược điếm. Yên Thảo đang cần người biết dùng kiếm.",
                "Q4" => "Rễ nấm đen cả rồi. Nước từ thượng nguồn có vấn đề. Nhận lấy Hắc Giáp này, ta còn một việc khó hơn muốn nhờ con.",
                "Q5" => "Sương Lang chưa bao giờ bỏ rừng đi xa thế. Con cần một người thầy. Tìm Phong Du ở Thanh Trúc Viện đi.",
                "Q6" => contextNpc == NpcId.DiepLam
                    ? "Con đã biết để dành đường lùi cho mũi tên tiếp theo. Giờ hãy về nhờ Bách Luyện chỉ cách dẫn linh lực qua trang bị."
                    : "Con đã biết chờ đến lúc đối phương chùng chân mới áp sát. Về lò rèn đi, Bách Luyện còn một bài học cho con.",
                "Q7" => sword
                    ? "Nhẫn giữ khí, thuốc giữ người. Mang cả hai đến gặp Phong Du ở Thanh Trúc Viện. Đệ tử vừa gửi tin về những thân trúc gãy trong rừng."
                    : "Nhẫn giữ khí, thuốc giữ người. Mang cả hai đến gặp Diệp Lam ở Thanh Trúc Viện. Cô ấy vừa gửi tin về những thân trúc gãy trong rừng.",
                "Q8" => "Bụi đá đỏ trong vết nứt này từ đâu tới? Đổi giáp và binh khí, học chiêu đánh nhiều mục tiêu rồi hỏi Hạo Vũ về con đường qua nhai.",
                "Q9" => "Nhớ lại lúc con để lộ sơ hở trên đài. Ra khỏi thôn, chỉ một bước chân ấy cũng có thể quyết định cả trận.",
                "Q10" => "Ghép hai nửa bản đồ lại xem. Đường hầm dẫn thẳng đến nơi phong ấn Cự Thú! Mau báo cho Bách Luyện.",
                "Q11" => "Ba ấn đã sáng, vậy mà mặt đất vẫn rung. Mang binh khí và bí kíp này đến gặp Lâm Bá. Chúng ta đến muộn một bước rồi.",
                "Q12" => "Sáng nay ta lại nghe tiếng chim ngoài bến. Lâu lắm rồi Vân Khê mới có một buổi sáng yên tĩnh như thế. Về nhà thôi, con.",
                _ => option.Label
            };
        }

        public QuestState GetPriorityQuestState()
        {
            ResolveDependencies();
            int level = combat != null ? combat.PlayerLevel : 1;
            FindPriorityQuest(level, out var state);
            return state;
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
                    return $"Tiếp theo · <color=#FFE27A>{lockedNext.title}</color>\n> Cần <color=#8CE2FF>Lv.{lockedNext.requiredLevel}</color> (hiện Lv.{level})";
                return "<color=#7EEB9E>Vân Khê đã bình yên</color>\n> Tự do luyện cấp & săn <color=#FF948A>Thủ lĩnh</color>";
            }

            string optTag = focus.isOptional ? "<color=#8CE2FF>[Phụ]</color> " : string.Empty;
            if (focusState == QuestState.ReadyToTurnIn)
            {
                string turnInNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(focus.turnInNpcId, effectiveClass));
                return $"{optTag}<b><color=#FFE27A>{focus.title}</color></b> <color=#7EEB9E>(Xong)</color>\n<color=#7EEB9E>> Trả NV:</color> <b><color=#FFE27A>{turnInNpc}</color></b>";
            }

            if (focusState == QuestState.Available)
            {
                string giverNpc = NpcDisplayName(QuestDefinition.ResolveNpcId(focus.giverNpcId, effectiveClass));
                return $"<color=#8CE2FF>Nhận NV:</color> {optTag}<b><color=#FFE27A>{focus.title}</color></b>\n<color=#8CE2FF>> Gặp</color> <b><color=#FFE27A>{giverNpc}</color></b>";
            }

            int stepIdx = machine.GetActiveStepIndex(focus.id);
            if (stepIdx >= 0 && stepIdx < focus.steps.Length)
            {
                var step = focus.steps[stepIdx];
                int req = Math.Max(1, step.requiredCount);
                int prog = Math.Min(req, machine.GetStepProgress(focus.id));
                if (step.requiresIntroSkill)
                {
                    string skill = effectiveClass == 1 ? "Thanh Phong Trảm" : "Linh Vũ Tiễn";
                    string target = step.targetId == "arena-0"
                        ? "<color=#FF948A>Bù Nhìn</color> · <color=#8CE2FF>Thanh Trúc Viện</color>"
                        : "<color=#FF948A>Sương Lang</color> · <color=#8CE2FF>Sương Hoa Nguyên</color>";
                    return $"<b><color=#FFE27A>{skill}</color></b> <color=#FFB86B>({prog}/{req})</color>\n> Hạ {target}";
                }
                if (focus.id == "Q11" && step.objectiveKind == QuestObjectiveKind.Interact)
                {
                    var seal = NextSeal();
                    string highlightedSeal = HuyenLo.Probes.UI.ArenaUiStyle.HighlightForDarkPanel(seal.summary);
                    return $"<b><color=#FFE27A>Đặt Trấn Ấn</color></b> <color=#FFB86B>({stepIdx - 3}/3)</color>\n{highlightedSeal}";
                }
                string countColor = prog >= req ? "#7EEB9E" : "#FFB86B";
                string highlightedSummary = HuyenLo.Probes.UI.ArenaUiStyle.HighlightForDarkPanel(step.summary);
                return $"{optTag}<b><color=#FFE27A>{focus.title}</color></b>\n• {highlightedSummary} <b><color={countColor}>({prog}/{req})</color></b>";
            }

            return $"{optTag}<b><color=#FFE27A>{focus.title}</color></b>\n<color=#8CE2FF>> Xem chi tiết [Q]</color>";
        }

        private static readonly string[] Journey =
        {
            ArenaMockZoneManager.ThanhTrucVienZoneId, ArenaMockZoneManager.VanKheZoneId,
            ArenaMockZoneManager.SuongHoaZoneId, ArenaMockZoneManager.TrucAnhLamZoneId,
            ArenaMockZoneManager.BachVanNhaiZoneId, ArenaMockZoneManager.XichNhamCocZoneId,
            ArenaMockZoneManager.CoAnCamDiaZoneId
        };

        internal QuestStepDefinition NextSeal() => NextSeal(machine.Q11PlacedSealsMask);

        public static QuestStepDefinition NextSeal(int placed)
        {
            var steps = QuestCatalog.Get("Q11").steps;
            for (int i = 0; i < 3; i++)
                if ((placed & (1 << i)) == 0) return steps[3 + i];
            return steps[5];
        }

        private string QuestDestination(QuestDefinition quest, QuestState state, int playerClass) =>
            QuestDestination(quest, state, playerClass, machine.GetActiveStepIndex(quest.id), machine.Q11PlacedSealsMask);

        public static string QuestDestination(QuestDefinition quest, QuestState state, int playerClass, int index, int placed)
        {
            if (quest == null) return null;
            if (state == QuestState.Available || state == QuestState.ReadyToTurnIn)
                return ExpectedZoneForNpc(QuestDefinition.ResolveNpcId(
                    state == QuestState.Available ? quest.giverNpcId : quest.turnInNpcId, playerClass));
            if (state != QuestState.InProgress || (uint)index >= quest.steps.Length) return null;
            var step = quest.steps[index];
            if (step.objectiveKind == QuestObjectiveKind.Equip) return null;
            if (step.targetId == "CompletePvpMatch") return ArenaMockZoneManager.VanKheZoneId;
            if (quest.id == "Q11" && step.objectiveKind == QuestObjectiveKind.Interact) step = NextSeal(placed);
            foreach (var zone in Journey)
                if (MapForZone(zone) == step.targetMapId) return zone;
            return null;
        }

        public static string NextQuestZone(string origin, string destination)
        {
            int current = Array.IndexOf(Journey, origin);
            int target = Array.IndexOf(Journey, destination);
            return current < 0 || target < 0 || current == target ? null : Journey[current + Math.Sign(target - current)];
        }

        private bool TryGuideToExit(string destination, out Vector2 position, out string label, out string hint)
        {
            position = default;
            label = hint = null;
            string origin = ResolveCurrentZoneId();
            string next = NextQuestZone(origin, destination);
            if (next == null || interactables == null) return false;
            int direction = Array.IndexOf(Journey, next) - Array.IndexOf(Journey, origin);
            var anchors = interactables.Anchors;
            for (int i = 0; i < anchors.Count; i++)
            {
                var exit = anchors[i];
                if (exit == null || exit.kind != WorldInteractableKind.EdgeExit ||
                    exit.zoneId != origin || exit.destinationZoneId != next || exit.anchor == null) continue;
                position = (Vector2)exit.anchor.position + Vector2.up * 1.8f;
                label = zoneManager.FindZone(next).displayName;
                hint = direction > 0 ? "Sang phải" : "Sang trái";
                return true;
            }
            return false;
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

            string currentZone = ResolveCurrentZoneId();
            string destination = QuestDestination(focus, focusState, effectiveClass);
            if (destination != null && destination != currentZone && currentZone != ArenaMockZoneManager.SandboxZoneId)
                return TryGuideToExit(destination, out worldPos, out targetLabel, out directionHint);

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
                            propId = NextSeal().targetId;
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
                        targetLabel = "Mở Túi [F] trang bị";
                        break;
                    }
                    case QuestObjectiveKind.TriggerAction:
                    {
                        if (step.targetId == "BuyFood" || step.targetId == "BuyHp" || step.targetId == "BuyMp")
                        {
                            resolved = TryGetNpcPosition("YenThao", out worldPos);
                            targetLabel = "Tiệm Yên Thảo";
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

        internal QuestDefinition FindPriorityQuest(int level, out QuestState state)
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
                    return "Mấy hôm nay ai vào rừng cũng mang thương tích trở về. Đến nấm ven suối cũng mọc gai. Nhớ ghé tiệm dược trước khi ra ngoài nhé.";
                case "Q1_S2":
                    return "Bùn đỏ bám cả vào cuốc của người hái thuốc. Ta chỉ từng thấy thứ đất ấy bên kia núi. Để ta sửa cho con một thanh kiếm phòng thân.";
                case "Q1_S3":
                    return "Đường xa chỉ mang đồ cần dùng, còn lại gửi kho ta. Mấy chuyến hàng từ phía đông đã trễ hẹn, con cũng phải cẩn thận.";
                case "Q6_S1":
                    return "Kiếm chỉ dài hơn cánh tay một đoạn. Muốn chạm đối phương, con phải bước vào nơi nguy hiểm nhất. Học kiếm trước hết là học lúc nào nên tiến.";
                case "Q6_S2":
                    return "Cung cho con khoảng cách. Nhưng lùi sai một bước, khoảng cách ấy cũng chẳng còn. Hãy tập nhìn cả con đường sau lưng mình.";
                case "Q11_S2":
                    return "Đúng là những nét khắc năm xưa. Mang về cho Bách Luyện đi. Mỗi hai phần đá ghép được một mảnh ấn.";
                case "Q11_S3":
                    return "Ta rèn xong rồi. Đưa ba mảnh về rừng trúc, vách mây và cốc đá đỏ. Khi ấn nhận đúng chỗ, con sẽ thấy nó sáng lên.";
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

        private static string ExpectedZoneForNpc(string npcKey)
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
                    else if (option.QuestId == "Q4" && economy != null)
                    {
                        const string food = "food_1_mach_huong_binh";
                        if (economy.FoodRemainingSeconds > 0 || economy.CountItem(food) > 0)
                            machine.OnActionTriggered("BuyFood");
                        else
                        {
                            long missing = economy.Catalog.Get(food).buyPrice - economy.Gold;
                            if (missing > 0) economy.GrantQuestReward(0, missing, null, 0, playerPos, "Yên Thảo");
                        }
                        if (economy.FoodRemainingSeconds > 0) machine.OnActionTriggered("UseFood");
                    }
                    else if (option.QuestId == "Q5" && economy != null)
                    {
                        var equippedArmor = economy.GetEquipped(EquipmentSlot.Armor);
                        if (equippedArmor != null && equippedArmor.templateId == "arm_1_hac_giap")
                            machine.OnItemEquipped("arm_1_hac_giap");
                        if (!q5AdvanceGoldGranted)
                        {
                            q5AdvanceGoldGranted = true;
                            economy.GrantQuestReward(0, QuestCatalog.Q5AdvanceGold, null, 0, playerPos, "Yên Thảo");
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
                        if (def.id == "Q1")
                            matchedStep = Array.Find(def.steps, x => x.targetId == npcKey);
                        if (matchedStep == null) return ActionResult.Fail("Hãy gặp đúng người trong thôn");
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
                        if (actionId == "CompletePvpMatch" || actionId == "BuyFood" || actionId == "UseFood")
                            return ActionResult.Fail("Hãy thực hiện mục tiêu đang theo dõi.");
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
            dropStep = null;
            dryKills = forestKills = 0;
            if (combat != null) combat.ReserveForestElite = false;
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

            dropStep = null;
            dryKills = forestKills = 0;
            if (combat != null) combat.ReserveForestElite = false;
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

            string giverKey = QuestDefinition.ResolveNpcId(def.giverNpcId, targetClass);
            string giverZone = ExpectedZoneForNpc(giverKey);
            if (zoneManager != null)
            {
                var giverZoneEntry = zoneManager.FindZone(giverZone);
                Vector2 spawnPos = giverZoneEntry != null && giverZoneEntry.defaultEntryPos != Vector2.zero
                    ? giverZoneEntry.defaultEntryPos
                    : new Vector2(16.5f, 2.30f);
                bool hasNpcPos = false;
                Vector2 giverNpcPos = Vector2.zero;
                var zoneEntry = giverZoneEntry;
                if (zoneEntry != null && zoneEntry.npcPlacements != null && TryParseNpcId(giverKey, out var giverNpcId))
                {
                    for (int i = 0; i < zoneEntry.npcPlacements.Length; i++)
                    {
                        if (zoneEntry.npcPlacements[i].npcId == giverNpcId)
                        {
                            giverNpcPos = zoneEntry.npcPlacements[i].position;
                            hasNpcPos = true;
                            spawnPos = new Vector2(giverNpcPos.x, giverNpcPos.y + 0.05f);
                            break;
                        }
                    }
                }
                zoneManager.SwitchZone(giverZone, spawnPos);
                if (hasNpcPos && motor != null)
                {
                    Physics2D.SyncTransforms();
                    float bestX = giverNpcPos.x;
                    int facing = 1;
                    float[] offsets = { -1.5f, 1.5f, -0.9f, 0.9f, 0f };
                    var probeHits = new RaycastHit2D[16];
                    var physics2D = gameObject.scene.GetPhysicsScene2D();
                    for (int k = 0; k < offsets.Length; k++)
                    {
                        float candidateX = giverNpcPos.x + offsets[k];
                        int hitCount = physics2D.Raycast(new Vector2(candidateX, giverNpcPos.y + 0.35f), Vector2.down, 0.55f, ContactFilter2D.noFilter, probeHits);
                        bool supported = false;
                        for (int h = 0; h < hitCount; h++)
                        {
                            var col = probeHits[h].collider;
                            if (col != null && !col.isTrigger && probeHits[h].normal.y > 0.5f &&
                                Mathf.Abs(probeHits[h].point.y - giverNpcPos.y) <= 0.15f)
                            {
                                supported = true;
                                break;
                            }
                        }
                        if (supported)
                        {
                            bestX = candidateX;
                            facing = offsets[k] > 0f ? -1 : 1;
                            break;
                        }
                    }
                    Vector2 safeSpot = new Vector2(bestX, giverNpcPos.y + 0.05f);
                    motor.SetSpawnPosition(safeSpot);
                    motor.PlaceOnGround(safeSpot, facing, resetCombat: true);
                    FindAnyObjectByType<BambooProbeCamera>()?.SnapAfterTeleport(motor.Position);
                }
            }

            OnQuestStateChanged?.Invoke();
            uiRouter?.ShowToast(true, $"Đã chuẩn bị hành trang Lv.{def.requiredLevel} trước <b>[{def.id}] {def.title}</b> — gặp <b>{NpcDisplayName(giverKey)}</b> để nhận!", UI.ToastCategory.Quest);
        }

        private Vector2 practiceReturn;

        public bool StartPractice()
        {
            ResolveDependencies();
            if (combat == null || combat.PlayerHP <= 0 || combat.PlayerClass == 0 ||
                zoneManager == null || economy == null || !combat.CanAttackWithWeapon) return false;
            if (!combat.InPractice)
            {
                if (zoneManager.CurrentZoneId != ArenaMockZoneManager.VanKheZoneId ||
                    !machine.IsQuestActive("Q9") || !economy.IsWithinNpcRange(NpcId.HaoVu)) return false;
                practiceReturn = motor.Position;
            }
            else if (combat.Practice < BambooProbeCombatSession.PracticePhase.Won) return false;
            if (!zoneManager.SwitchZone(ArenaMockZoneManager.LuanVoDaiZoneId)) return false;
            var court = zoneManager.FindZone(ArenaMockZoneManager.LuanVoDaiZoneId);
            combat.BeginPractice(court.defaultEntryPos + Vector2.right * 9, economy.Catalog);
            return true;
        }

        public void ExitPractice()
        {
            if (combat != null && combat.InPractice)
                zoneManager.SwitchZone(ArenaMockZoneManager.VanKheZoneId, practiceReturn);
        }

        internal void RecordPracticeResult()
        {
            if (combat.Practice >= BambooProbeCombatSession.PracticePhase.Won &&
                ResolveCurrentZoneId() == ArenaMockZoneManager.LuanVoDaiZoneId)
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
                UpdateForestReservation();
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
                uiRouter?.ShowToast(true, $"{afterFocus.title} · Về gặp {turnInName} để trả nhiệm vụ.");
            }

            OnQuestStateChanged?.Invoke();
        }

        private void HandleMobDied(BambooProbeCombatSession.MobDeathInfo info)
        {
            ResolveDependencies();
            int playerLv = combat != null ? combat.PlayerLevel : 1;
            economy?.RecordMobJourneyKill(info.IsDummy, info.IsLinhBien, info.IsBoss, info.MobLevel, playerLv);

            string map = MapForZone(info.ZoneId);
            if (map == null) return;
            var hunt = machine.CurrentStep("Q8");
            if (hunt != null && hunt.requiresLinhBien && hunt.targetMapId == map && hunt.targetId == info.MobId)
                forestKills++;
            ApplyQuestProgress(() => machine.OnMobKilled(info.MobId, info.IsLinhBien, info.IsBoss, map, info.SkillIndex));
            UpdateForestReservation();
            if (lootSession == null) return;
            foreach (var quest in QuestCatalog.All)
            {
                var step = machine.CurrentStep(quest.id);
                if (step == null || step.dropMobId == null || step.dropMobId != info.MobId || step.targetMapId != map) continue;
                int accounted = machine.GetStepProgress(quest.id);
                foreach (var drop in lootSession.Container.Entries)
                    if (drop.TemplateId == step.targetId && drop.QuestId == quest.id) accounted += drop.Quantity;
                if (accounted >= step.requiredCount) continue;
                if (dropStep != step) { dropStep = step; dryKills = 0; }
                if (dryKills < QuestStepDefinition.MaxDryKills && UnityEngine.Random.value >= step.dropChance)
                {
                    dryKills++;
                    continue;
                }
                if (lootSession.SpawnQuestDrop(info.Position, step.targetId, 1, quest.id) == null) continue;
                dryKills = 0;
                string name = economy?.Catalog?.Get(step.targetId)?.displayName;
                uiRouter?.ShowToast(true, $"Đã rơi <b>{name}</b> · Nhặt để tiến hành nhiệm vụ", UI.ToastCategory.Loot);
            }
        }

        private QuestStepDefinition dropStep;
        private int dryKills, forestKills;

        private void UpdateForestReservation()
        {
            if (combat != null)
                combat.ReserveForestElite = forestKills >= 8 && machine.CurrentStep("Q8")?.requiresLinhBien == true &&
                    ResolveCurrentZoneId() == ArenaMockZoneManager.TrucAnhLamZoneId;
        }

        public static string MapForZone(string zone) => zone switch
        {
            ArenaMockZoneManager.VanKheZoneId => "VanKheThon",
            ArenaMockZoneManager.ThanhTrucVienZoneId => "ThanhTrucVien",
            ArenaMockZoneManager.SuongHoaZoneId => "SuongHoaNguyen",
            ArenaMockZoneManager.TrucAnhLamZoneId => "TrucAnhLam",
            ArenaMockZoneManager.BachVanNhaiZoneId => "BachVanNhai",
            ArenaMockZoneManager.XichNhamCocZoneId => "XichNhamCoc",
            ArenaMockZoneManager.CoAnCamDiaZoneId => "CoAnCamDia",
            ArenaMockZoneManager.LuanVoDaiZoneId => "LuanVoDai",
            _ => null
        };

        private void HandleItemGained(string templateId, int quantity)
            => ApplyQuestProgress(() => machine.OnItemCollected(templateId, quantity, MapForZone(ResolveCurrentZoneId())));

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

        private void HandleItemPurchased(string templateId, NpcId npcId, int quantity)
        {
            var def = economy != null && economy.Catalog != null ? economy.Catalog.Get(templateId) : null;
            if (npcId != NpcId.YenThao) return;
            if (templateId == "pot_hp_1" || templateId == "pot_mp_1")
                ApplyQuestProgress(() => machine.OnPotionPurchase(templateId, quantity));
            if (def != null && def.id == "food_1_mach_huong_binh")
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
