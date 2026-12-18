using FishNet.Broadcast;
using HuyenLo.Gameplay.Domain;

namespace HuyenLo.Probes.Network
{
    public enum QuestOp : byte { Accept, Talk, Rack, Choose, TurnIn, Allocate, Learn, Recover, PlaceSeal }

    public struct QuestIntent : IBroadcast
    {
        public int epoch;
        public uint request;
        public QuestOp action;
        public string questId;
        public int choice;
        public long item;
    }

    // Private snapshot. A peer can inspect gear, never another player's objectives or ground rights.
    public struct QuestView : IBroadcast
    {
        public int epoch, group, count, seals, state, npc, mentor, chosenLevel, points, str, vit, intl, agi;
        public string questId, objective, recovery;
        public bool optional, optionalAvailable, optionalReady, armed, pending, legacyArmor, tierThreeGranted;

        // Four bits per canonical quest order, independent of the currently tracked quest.
        // Q9 can run alongside Q10–12. Older saves may have Q12 without Q11.
        public ulong journal;

        internal void SetJournal(QuestStateMachine machine, int level)
        {
            journal = 0;
            foreach (var def in QuestCatalog.All)
                journal |= (ulong)machine.GetQuestState(def.id, level) << (4 * (def.order - 1));
        }

        internal QuestState StateOf(QuestDefinition def) =>
            (QuestState)((journal >> (4 * (def.order - 1))) & 15);

        internal bool SkippedSealQuest => StateOf(QuestCatalog.Get("Q11")) == QuestState.Locked &&
            StateOf(QuestCatalog.Get("Q12")) is QuestState.InProgress or QuestState.ReadyToTurnIn or QuestState.Completed;
    }
}
