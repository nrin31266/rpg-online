using UnityEngine;

namespace HuyenLo.Probes.Network
{
    // Sample the current trajectory once per fresh tick. A correction can move
    // the second beat into the replayed past, or back before the same beat.
    internal struct JumpCues
    {
        bool airborne;
        int heard;

        internal void Sample(in BambooProbeMotor.MotorState pose, out bool jumped, out bool landed)
        {
            landed = airborne && pose.grounded;
            airborne = !pose.grounded;
            if (pose.grounded) heard = 0;
            int beat = pose.jumping && airborne ? 1 + pose.airJumps : 0;
            jumped = beat > heard;
            if (jumped) heard = beat;
        }
    }

    // The server keeps simulating during a gap, even though it cannot ACK
    // missing input. Don't add those same held steps to its pose a second time.
    internal struct HeldInputReplay
    {
        uint lastServerTick, covered;

        internal uint Start(uint tick, uint previousAck, uint ack, uint sent, MoveInputPayload[] history)
        {
            uint elapsed = tick - lastServerTick;
            bool tracking = lastServerTick != 0 && previousAck != 0;
            lastServerTick = tick;
            uint pending = sent - ack;
            if (!tracking || pending <= InputQueue.TargetDepth || pending > InputQueue.MaxDepth)
            {
                covered = 0;
                return ack;
            }

            // Catch-up ACKs retire the overlap. Leave the normal input queue
            // intact and stop at the first edge or change in direction.
            long overlap = (long)covered + elapsed - (ack - previousAck);
            var held = history[ack % history.Length];
            covered = 0;
            while (covered < overlap && covered < pending - InputQueue.TargetDepth)
            {
                var next = history[(ack + covered + 1) % history.Length];
                if (next.pressed || next.released || next.drop || next.horizontal != held.horizontal ||
                    next.jump != held.jump || next.down != held.down) break;
                covered++;
            }
            return ack + covered;
        }
    }

    internal sealed class OwnerPrediction
    {
        readonly MoveInputPayload[] history = new MoveInputPayload[128];
        readonly BambooProbeMotor motor, visible;
        readonly OnlineZone zone;
        bool alive;
        uint sent, acknowledged;
        float accumulator;
        Vector2 correction;
        MoveInputPayload buffered;
#if HUYENLO_SMOKE
        internal uint Sent => sent;
#endif
        internal Vector2 Position => motor.Position;
        internal void SetSpeed(float value) => motor.EquipmentMoveSpeedMultiplier = value;

        internal OwnerPrediction(OnlineZone zone, WorldAdmission entry)
        {
            this.zone = zone;
            alive = entry.owner.hp > 0;
            visible = zone.avatar.GetComponent<BambooProbeMotor>();
            motor = OnlineZone.Spawn(zone, entry.position, true);
            motor.EquipmentMoveSpeedMultiplier = entry.owner.speed;
            motor.GetComponent<Rigidbody2D>().simulated = alive;
        }

        internal void Resume()
        {
            buffered = default;
            accumulator = 0;
            correction = default;
            // Preserve sequence numbers, but never replay movement from before death.
            for (uint i = acknowledged + 1; i <= sent; i++)
                history[i % history.Length] = new MoveInputPayload { tick = i };
            alive = true;
            motor.GetComponent<Rigidbody2D>().simulated = true;
        }

        internal void Stop()
        {
            alive = false;
            motor.GetComponent<Rigidbody2D>().simulated = false;
        }

        internal void Collect(MoveInputPayload input, float elapsed)
        {
            input.pressed |= buffered.pressed;
            input.released |= buffered.released;
            input.drop |= buffered.drop;
            buffered = input;
            accumulator = Mathf.Min(accumulator + elapsed, .1f);
        }

        internal bool Step(int epoch, out MovementIntent packet)
        {
            packet = default;
            if (!alive || accumulator < .02f) return false;
            if (sent - acknowledged >= history.Length)
            {
                // Do not overwrite unacknowledged input. Retry the tail after a long outage.
                accumulator = 0;
                packet = new MovementIntent { epoch = epoch, current = history[sent % history.Length] };
                return true;
            }
            accumulator -= .02f;
            buffered.tick = ++sent;
            packet = new MovementIntent {
                epoch = epoch, current = buffered,
                previous = sent > 1 ? history[(sent - 1) % history.Length] : default,
                older = sent > 2 ? history[(sent - 2) % history.Length] : default
            };
            history[sent % history.Length] = buffered;
            Simulate(buffered);
            buffered.pressed = buffered.released = buffered.drop = false;
            return true;
        }

        void Simulate(MoveInputPayload input)
        {
            input.Apply(motor);
            zone.World.Simulate(.02f);
        }

        internal void Correct(AuthoritativeMotorState packet)
        {
            if (!alive || packet.acknowledged < acknowledged || packet.acknowledged > sent) return;
            var before = motor.Position + correction;
            acknowledged = packet.acknowledged;
            motor.RestoreMotor(packet.state);
            for (uint i = acknowledged + 1; i <= sent; i++) Simulate(history[i % history.Length]);
            var delta = before - motor.Position;
            correction = delta.sqrMagnitude < .64f ? delta : Vector2.zero;
        }

        internal void Present(float dt)
        {
            correction *= Mathf.Exp(-24 * dt);
            visible.ShowSnapshot(motor.Position + correction, motor.Velocity, motor.Grounded, motor.Facing);
        }
    }
}
