[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("HuyenLo.Gameplay.Domain.Tests")]

namespace HuyenLo.Probes.Network
{
    // Accept one ordered command per simulation step, regardless of packet arrival rate.
    internal sealed class InputQueue
    {
        internal const uint TargetDepth = 5;  // 100 ms at 50 Hz.
        // At 50 Hz the motor reaches its held-jump beat on step 14. A short
        // datagram gap during ascent must not invent a release before that beat.
        const int JumpHoldGrace = 14;
        internal const uint MaxDepth = 25;    // Never replay a stale action after a prolonged outage.
        readonly MoveInputPayload[] pending = new MoveInputPayload[128];
        MoveInputPayload last;
        uint newest;
        int misses;
        public uint Acknowledged => last.tick;

        // Filling a gap helps simulation but only a new high tick proves fresh activity.
        public bool Push(MoveInputPayload input)
        {
            if (input.tick <= last.tick || input.tick - last.tick > pending.Length ||
                input.runMode > 2 || input.horizontal < -1 || input.horizontal > 1) return false;
            ref var slot = ref pending[input.tick % pending.Length];
            if (slot.tick == input.tick) return false;
            slot = input;
            if (input.tick <= newest) return false;
            newest = input.tick;
            return true;
        }

        public void DiscardPending()
        {
            last = new MoveInputPayload { tick = newest };
            misses = 0;
        }

        public MoveInputPayload Next()
        {
            if (newest == last.tick)
            {
                var repeat = last;
                repeat.drop = repeat.pressed = repeat.released = false;
                if (++misses <= TargetDepth) return repeat;
                // Continue only the previously held jump, never movement, drop,
                // a new jump press, or the acknowledgement of an unseen tick.
                if (misses <= JumpHoldGrace && last.jump && !last.released)
                    return new MoveInputPayload { tick = last.tick, jump = true };
                return default;
            }
            // UDP can deliver a whole jump in one burst. Jumping straight to the
            // newest five ticks used to acknowledge a takeoff we never simulated.
            uint depth = newest - last.tick;
            uint start = depth > MaxDepth ? newest - MaxDepth + 1 : last.tick + 1;
            for (uint i = start; i <= newest; i++)
            {
                var cmd = pending[i % pending.Length];
                if (cmd.tick != i) continue;
                // Only a gap in the redundant input stream can hide a rising edge.
                // A held key, a repeated tick, or a large outage must not auto-jump.
                if (i > last.tick + 1 && depth <= MaxDepth && cmd.jump && !last.jump)
                    cmd.pressed = true;

                // Drain at most one redundant sample per tick. Never collapse a
                // press, release, drop or direction change into a different command.
                if (newest - i >= TargetDepth && !cmd.pressed && !cmd.released && !cmd.drop)
                {
                    var next = pending[(i + 1) % pending.Length];
                    if (next.tick == i + 1 && next.jump == cmd.jump && next.down == cmd.down &&
                        next.runMode == cmd.runMode && next.horizontal == cmd.horizontal && !next.pressed && !next.released && !next.drop)
                        cmd = next;
                }
                misses = 0;
                return last = cmd;
            }
            return default;
        }
    }
}
