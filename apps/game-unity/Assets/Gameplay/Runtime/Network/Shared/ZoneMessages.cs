using FishNet.Broadcast;
using UnityEngine;

namespace HuyenLo.Probes.Network
{
    public struct TicketProof : IBroadcast { public string ticketId; public long characterId; }
    public struct ZoneTransferIntent : IBroadcast { public string exitId; public int epoch; }

    // Public DEV travel accepts only authored non-arena destinations, never coordinates.
    public struct DevTravelIntent : IBroadcast { public string map; public int epoch; }

    // Repeat two previous frames over UDP to preserve short input edges after packet loss.
    public struct MoveInputPayload
    {
        public uint tick;
        public sbyte horizontal;
        public byte runMode;
        public readonly float RunSpeed => runMode switch { 1 => 2f, 2 => 3f, _ => 1.5f };
        public bool jump, pressed, released, down, drop;
        public void Apply(BambooProbeMotor motor)
        {
            motor.DebugRunSpeed = RunSpeed;
            motor.SubmitIntent(horizontal, pressed, jump, released, down);
            // Legacy drop bit is ignored, including input from older clients.
            motor.Step(.02f);
        }
    }
    public struct MovementIntent : IBroadcast
    {
        public int epoch;
        public MoveInputPayload current, previous, older;
    }

    public struct PublicPlayer
    {
        public long id;
        public uint spawn;
        public string name;
        public int head, outfit, playerClass, level, hp, maxHp;
        public bool bow, armed;
        public float speed;
    }
    public struct WorldAdmission : IBroadcast
    {
        public byte huntSequence;
        public int epoch;
        public PublicPlayer owner;
        public string map;
        public Vector2 position;
    }
    public struct AuthoritativeMotorState : IBroadcast
    {
        public int epoch;
        public uint tick, acknowledged;
        // Repeat the sequence across unreliable snapshots, including after auto-hunt stops.
        public byte huntSequence;
        public BambooProbeMotor.MotorState state;
    }
    // Position in hundredths of a world unit. FishNet packs signed integers;
    // large zones must not wrap at the 327.67-unit boundary of a short.
    public struct NetworkPoint
    {
        public int x, y;
        public NetworkPoint(Vector2 v)
        {
            x = Mathf.RoundToInt(v.x * 100);
            y = Mathf.RoundToInt(v.y * 100);
        }
        public Vector2 Read() => new Vector2(x * .01f, y * .01f);
    }

    public struct NetworkPlayerSnapshot : IBroadcast
    {
        public int epoch;
        public uint spawn, tick;
        public NetworkPoint point, speed;
        public byte huntSequence;
        [FishNet.CodeGenerating.ExcludeSerialization]
        public Vector2 position { get => point.Read(); set => point = new NetworkPoint(value); }
        [FishNet.CodeGenerating.ExcludeSerialization]
        public Vector2 velocity { get => speed.Read(); set => speed = new NetworkPoint(value); }
        public bool SamePose(NetworkPlayerSnapshot other) =>
            spawn == other.spawn && huntSequence == other.huntSequence &&
            hp == other.hp && facing == other.facing && grounded == other.grounded &&
            submerged == other.submerged && onWater == other.onWater && point.x == other.point.x &&
            point.y == other.point.y && speed.x == other.speed.x && speed.y == other.speed.y;
        public bool grounded, submerged, onWater;
        public int facing, hp;
    }
    public struct PlayerPresence : IBroadcast
    {
        public int epoch;
        public uint spawn;
        public bool joined;
        public PublicPlayer player;
        public NetworkPlayerSnapshot initial;
    }
    public struct InspectQueryRpc : IBroadcast { public int epoch; public uint spawn, request; }
    public struct VisibleEquipment
    {
        public int slot, rarity, enhancement;
        public string templateId;
    }
    public struct InspectResult : IBroadcast
    {
        public int epoch;
        public uint request;
        public PublicPlayer player;
        public int mp, chosenLevel, str, vit, intel, agi;
        public VisibleEquipment[] equipped;
    }
}
