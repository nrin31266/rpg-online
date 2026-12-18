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
        public int epoch, group, count, state, npc, mentor, points, str, vit, intl, agi;
        public string questId, objective, recovery;
        public bool optional, optionalAvailable, optionalReady, armed, pending;
    }
}
