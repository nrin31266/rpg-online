using FishNet.Broadcast;
using UnityEngine;

namespace HuyenLo.Probes.Network
{
    public struct TicketProof : IBroadcast { public string ticketId; public long characterId; }
    public struct ZoneTransferIntent : IBroadcast { public string exitId; public int epoch; }
    public struct MovementIntent : IBroadcast
    {
        public int epoch;
        public sbyte horizontal;
        public bool jump, down;
    }
    public struct WorldAdmission : IBroadcast
    {
        public int epoch, headIndex;
        public string map;
        public Vector2 position;
    }
    public struct ActorSnapshot : IBroadcast
    {
        public int epoch;
        public uint tick;
        public Vector2 position, velocity;
        public bool grounded;
        public int facing;
    }
}
