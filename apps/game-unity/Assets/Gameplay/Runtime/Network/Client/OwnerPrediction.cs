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
                    next.runMode != held.runMode || next.jump != held.jump || next.down != held.down) break;
                covered++;
            }
            return ack + covered;
        }
    }

    internal struct OwnerPresentation
    {
        internal Vector2 Offset { get; private set; }

        internal bool Correct(Vector2 delta, bool warp)
        {
            if (!warp && delta.sqrMagnitude < .64f)
            {
                Offset = delta;
                return false;
            }
            this = default;
            return true;
        }

        internal Vector2 Render(Vector2 current, Vector2 step, float remainder, float dt)
        {
            // Interpolate between completed 50 Hz steps. Never extrapolate a step into terrain.
            float alpha = Mathf.Clamp01(remainder / .02f);
            var decay = Offset * (1f - Mathf.Exp(-12f * dt));
            // Removing a forward offset must not pull a running avatar backwards on an
            // intermediate render frame. At rest the residual decays without this cap.
            if (step.sqrMagnitude > .000001f)
            {
                float along = Vector2.Dot(decay, step) / step.sqrMagnitude;
                decay -= step * Mathf.Max(0, along - .75f * dt / .02f);
            }
            Offset -= decay;
            return current - step * (1 - alpha) + Offset;
        }
    }

    internal sealed class OwnerPrediction
    {
        readonly MoveInputPayload[] history = new MoveInputPayload[128];
        readonly BambooProbeMotor.MotorState[] predictedStates = new BambooProbeMotor.MotorState[128];
        readonly BambooProbeMotor motor, visible;
        readonly OnlineZone zone;
        readonly Presentation.ArenaAudioPresenter cues;
        JumpCues jumpCues;
        HeldInputReplay replay;
        bool alive;
        uint sent, acknowledged, invalidThrough;
        float accumulator;
        OwnerPresentation presentation;
        Vector2 lastStep;
        MoveInputPayload buffered;
        internal uint Sent => sent;
        internal uint Acknowledged => acknowledged;
        internal uint Pending => sent - acknowledged;
        internal Vector2 ConfirmedPosition { get; private set; }
        internal float LastCorrection { get; private set; }
        internal float PeakCorrection { get; private set; }
#if HUYENLO_SMOKE
        internal int ConfirmedAirJumps { get; private set; }
        internal int Matched { get; private set; }
        internal int Replayed { get; private set; }
#endif
        byte huntSequence;
        internal int HardCorrections { get; private set; }
        internal int HuntCorrections { get; private set; }
        internal Vector2 Position => motor.Position;
        internal bool CanStepHunt => motor.Grounded && !buffered.pressed && !buffered.drop;

        float checkedAt = -1, checkedEnd;
        Vector2 checkedFrom;

        internal bool CanWalkTo(Vector2 point, float range, float maxVertical = 1.15f)
        {
            if (!alive || !BambooProbeCombatSession.TryApproachDestination(motor, point, range, out float end, maxVerticalDelta: maxVertical) ||
                !zone.ClearPath(Position + Vector2.up * .7f, point + Vector2.up * .5f)) return false;
            foreach (var exit in zone.exits)
            {
                float x = Mathf.Clamp(exit.feet.x, Mathf.Min(Position.x, end), Mathf.Max(Position.x, end));
                if (Simulation.WorldInteractableSession.InsideExit(new Vector2(x, Position.y), exit.feet)) return false;
            }
            // Reuse a checked section of this static map as we walk along it.
            if (Time.unscaledTime - checkedAt < .12f && Mathf.Abs(checkedFrom.y - Position.y) < .02f &&
                Position.x >= Mathf.Min(checkedFrom.x, checkedEnd) && Position.x <= Mathf.Max(checkedFrom.x, checkedEnd) &&
                Mathf.Abs(checkedEnd - end) < .01f) return true;
            if (!BambooProbeCombatSession.HasContinuousGroundSupport(zone.World, motor.OnWaterSurface,
                Position.x, end, Position.y)) return false;
            checkedFrom = Position;
            checkedAt = Time.unscaledTime;
            checkedEnd = end;
            return true;
        }
        internal void SetSpeed(float value)
        {
            if (motor.EquipmentMoveSpeedMultiplier != value)
            {
                invalidThrough = sent;
                replay = default;
            }
            motor.EquipmentMoveSpeedMultiplier = value;
        }

        internal OwnerPrediction(OnlineZone zone, WorldAdmission entry, Presentation.ArenaAudioPresenter cues)
        {
            this.cues = cues;
            cues.ResetSteps();
            this.zone = zone;
            huntSequence = entry.huntSequence;
            ConfirmedPosition = entry.position;
            alive = entry.owner.hp > 0;
            visible = zone.avatar.GetComponent<BambooProbeMotor>();
            motor = OnlineZone.Spawn(zone, entry.position, true);
            motor.EquipmentMoveSpeedMultiplier = entry.owner.speed;
            motor.GetComponent<Rigidbody2D>().simulated = alive;
        }

        internal void Resume()
        {
            invalidThrough = sent;
            replay = default;
            jumpCues = default;
            cues.ResetSteps();
            buffered = default;
            accumulator = 0;
            presentation = default;
            lastStep = default;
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
            // Correct() simulates the same ticks again. Emit only on new input.
            var prior = motor.Position;
            Simulate(buffered);
            lastStep = motor.Position - prior;
            jumpCues.Sample(predictedStates[sent % history.Length], out bool jumped, out bool landed);
            cues.ObserveStep(motor, jumped, landed, .02f);
            buffered.pressed = buffered.released = buffered.drop = false;
            return true;
        }

        void Simulate(MoveInputPayload input)
        {
            input.Apply(motor);
            zone.World.Simulate(.02f);
            predictedStates[input.tick % history.Length] = motor.CaptureMotor();
        }

        // Never compare just the pose. A pending press, landing or platform
        // change can affect the next tick even with identical position/velocity.
        static bool Matches(in BambooProbeMotor.MotorState a, in BambooProbeMotor.MotorState b) =>
            a.position.Equals(b.position) && a.velocity.Equals(b.velocity) &&
            a.facing == b.facing && a.airJumps == b.airJumps && a.grounded == b.grounded &&
            a.support == b.support && a.contact == b.contact && a.sunk == b.sunk &&
            a.ignored == b.ignored && a.dropping == b.dropping && a.water == b.water &&
            a.submerged == b.submerged && a.jumping == b.jumping && a.heldFromStart == b.heldFromStart &&
            a.coyoteAge == b.coyoteAge && a.bufferRemaining == b.bufferRemaining &&
            a.idle == b.idle && a.dropRemaining == b.dropRemaining;

        // Return true only on a newly acknowledged hunt placement, even if a snapshot was lost.
        internal bool Correct(AuthoritativeMotorState packet)
        {
            if (!alive || packet.acknowledged < acknowledged || packet.acknowledged > sent) return false;
            uint previous = acknowledged;
            var predicted = motor.Position;
            var before = predicted + presentation.Offset;
            acknowledged = packet.acknowledged;
            bool huntMoved = packet.huntSequence != huntSequence;
            huntSequence = packet.huntSequence;
            ConfirmedPosition = packet.state.position;
#if HUYENLO_SMOKE
            ConfirmedAirJumps = packet.state.airJumps;
#endif
            if (huntMoved) replay = default;
            uint start = replay.Start(packet.tick, previous, acknowledged, sent, history);
            if (start > previous && start > invalidThrough &&
                Matches(predictedStates[start % history.Length], packet.state))
            {
                LastCorrection = 0;
#if HUYENLO_SMOKE
                Matched++;
#endif
                return huntMoved;
            }
#if HUYENLO_SMOKE
            Replayed++;
#endif
            motor.RestoreMotor(packet.state);
            // Skipping identical holds for replay never advances the real ACK,
            // frees a history slot or validates a cached pose from the old path.
            if (start > acknowledged && start > invalidThrough) invalidThrough = start;
            for (uint i = start + 1; i <= sent; i++) Simulate(history[i % history.Length]);
            // Compare poses at the same input tick, after replay. Network travel
            // distance and presentation smoothing are not prediction errors.
            LastCorrection = Vector2.Distance(predicted, motor.Position);
#if HUYENLO_SMOKE
            if (LastCorrection > .12f)
            {
                var s = packet.state;
                Debug.Log($"REPLAY ack={acknowledged} sent={sent} from={predicted:F3} server={s.position:F3} vy={s.velocity.y:F3} ground={s.grounded} air={s.airJumps} buffer={s.bufferRemaining:F4} after={motor.Position:F3} vy={motor.Velocity.y:F3}");
            }
#endif
            PeakCorrection = Mathf.Max(PeakCorrection, LastCorrection);
            var delta = before - motor.Position;
            if (presentation.Correct(delta, huntMoved))
            {
                HardCorrections++;
                // Keep the total and peak intact. This is a correlation, not an exemption.
                if (huntMoved)
                {
                    HuntCorrections++;
                    jumpCues = default;
                    cues.ResetSteps();
#if HUYENLO_SMOKE
                    Debug.Log($"HUNT_MOVE tick={packet.tick} snaps={HardCorrections} huntSnaps={HuntCorrections} correction={LastCorrection:F3}");
#endif
                }
                lastStep = default;
            }
            return huntMoved;
        }

        internal void Present(float dt)
        {
            var rendered = presentation.Render(motor.Position, lastStep, accumulator, dt);
            visible.ShowSnapshot(rendered, motor.Velocity, motor.Grounded, motor.Facing);
        }
    }
}
