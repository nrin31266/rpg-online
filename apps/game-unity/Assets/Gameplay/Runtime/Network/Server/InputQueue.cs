namespace HuyenLo.Probes.Network
{
    // Accept one ordered command per simulation step, regardless of packet arrival rate.
    internal sealed class InputQueue
    {
        readonly MoveInputPayload[] pending = new MoveInputPayload[128];
        MoveInputPayload last;
        uint newest;
        int misses;
        public uint Acknowledged => last.tick;

        public void Push(MoveInputPayload input)
        {
            if (input.tick <= last.tick || input.tick - last.tick > pending.Length ||
                input.horizontal < -1 || input.horizontal > 1) return;
            pending[input.tick % pending.Length] = input;
            if (input.tick > newest) newest = input.tick;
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
                return ++misses <= 5 ? repeat : default;
            }
            // Bound latency after a stalled frame. Skip missing or superseded samples.
            uint start = newest - last.tick > 5 ? newest - 4 : last.tick + 1;
            for (uint i = start; i <= newest; i++)
            {
                var cmd = pending[i % pending.Length];
                if (cmd.tick != i) continue;
                misses = 0;
                return last = cmd;
            }
            return default;
        }
    }
}
