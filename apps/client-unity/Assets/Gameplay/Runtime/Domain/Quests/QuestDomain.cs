using System;

namespace HuyenLo.Gameplay.Domain
{
    public enum QuestState
    {
        Locked = 0,
        Available = 1,
        InProgress = 2,
        ReadyToTurnIn = 3,
        Completed = 4
    }

    public enum QuestObjectiveKind
    {
        Talk = 0,
        Deliver = 1,
        Kill = 2,
        Collect = 3,
        Interact = 4,
        Equip = 5,
        EnterArea = 6,
        TriggerAction = 7
    }

    public enum NpcQuestMarker
    {
        None = 0,
        AvailableExclamation = 1,
        TurnInQuestion = 2,
        ActiveStepExclamation = 3
    }

    public enum QuestNpcMenuOptionKind
    {
        AcceptQuest = 0,
        TurnInQuest = 1,
        QuestAction = 2
    }

    public readonly struct QuestNpcMenuOption
    {
        public QuestNpcMenuOptionKind Kind { get; }
        public string QuestId { get; }
        public string Label { get; }
        public string ActionId { get; }

        public QuestNpcMenuOption(QuestNpcMenuOptionKind kind, string questId, string label, string actionId = null)
        {
            Kind = kind;
            QuestId = questId;
            Label = label;
            ActionId = actionId;
        }
    }

    public sealed class QuestStepDefinition
    {
        public string stepId;
        public string summary;
        public QuestObjectiveKind objectiveKind;
        public string targetId;
        public string secondaryTargetId;
        public bool requiresLinhBien;
        public bool requiresIntroSkill;
        public string dropMobId;
        public float dropChance;
        public const int MaxDryKills = 4;
        public int requiredCount = 1;
        public string targetMapId;
        public string grantsItemId;
        public int grantsItemQuantity;
        public string consumesItemId;
        public int consumesItemQuantity;
    }

    public sealed class QuestRewardDefinition
    {
        public int exp;
        public int catchUpTargetLevel;
        public int gold;
        public string[] itemIds = Array.Empty<string>();
        public int[] itemQuantities = Array.Empty<int>();
        public string classRewardSwordItemId;
        public string classRewardBowItemId;
        public string classRewardManualSwordItemId;
        public string classRewardManualBowItemId;
        public string[] unlocksAreaIds = Array.Empty<string>();
    }

    public sealed class QuestDefinition
    {
        /// <summary>
        /// Sentinel NPC ID modeled on NSO TaskTemplate (-1 = resolve to player's chosen class mentor).
        /// </summary>
        public const string ClassMentorNpcId = "-1";

        public string id;
        public int order;
        public string title;
        public string description;
        public string giverNpcId;
        public string turnInNpcId;
        public int requiredLevel = 1;
        public string[] prerequisiteQuestIds = Array.Empty<string>();
        public bool isOptional;
        public QuestStepDefinition[] steps = Array.Empty<QuestStepDefinition>();
        public QuestRewardDefinition reward = new QuestRewardDefinition();

        /// <summary>
        /// Resolves NSO-style mentor sentinel "-1" to PhongDu (Sword) or DiepLam (Bow).
        /// </summary>
        public static string ResolveNpcId(string rawNpcId, int playerClass)
        {
            if (rawNpcId != ClassMentorNpcId)
                return rawNpcId;

            return playerClass == 1 ? "PhongDu"
                : playerClass == 2 ? "DiepLam"
                : null;
        }
    }
}
