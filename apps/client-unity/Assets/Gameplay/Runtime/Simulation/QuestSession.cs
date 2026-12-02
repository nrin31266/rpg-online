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

        private BambooProbeCombatSession combat;
        private ArenaEconomySession economy;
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
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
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
