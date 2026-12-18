"""Hold outgoing movement packets across takeoff, then deliver the burst in order."""
import argparse
import asyncio
import os
from pathlib import Path
import re
import time

from check_online_players import Link, Player, api


class BurstLink(Link):
    def __init__(self, server):
        super().__init__(server)
        self.pending = []
        self.hold = False

    def datagram_received(self, data, addr):
        if self.hold and addr == self.client:
            self.pending.append((data, addr))
        else:
            super().datagram_received(data, addr)

    def release(self):
        self.hold = False
        for data, addr in self.pending:
            super().datagram_received(data, addr)
        count = len(self.pending)
        self.pending.clear()
        return count


def terrace_jump(heights):
    """The second beat stays airborne. A ground sample between beats is a regression."""
    ground, tolerance = 6.765, .08
    if not heights or max(heights) < 8.8 or abs(heights[-1] - ground) > tolerance:
        return False
    airborne = [i for i, y in enumerate(heights) if y > ground + tolerance]
    return min(heights) >= ground - tolerance and airborne[-1] - airborne[0] + 1 == len(airborne)


def bridge_landing(path):
    # Depending on the last horizontal input, the feet can stop immediately
    # before the raised step or on top of it. Require a stable, known surface.
    if len(path) < 3:
        return False
    x, y = map(float, path[-1])
    on_bank = 48 <= x <= 49.3 and abs(y - 5.265) <= .08
    on_step = 49.1 <= x <= 51.5 and abs(y - 6.015) <= .08
    return (on_bank or on_step) and all(abs(float(u)-x) < .08 and abs(float(v)-y) < .08
                                        for u, v in path[-3:])


async def cross_bridge(a, b, network=False, stalls=False):
    """Run east, jump off the terrace, then tap twice around the lower landing."""
    failures = []
    profiles = [(50, 0), (100, .02), (200, .05)]
    pauses = ((.28, .16), (.54, .16), (.76, .20), (1.20, .22), (1.38, .16), (1.62, .20))
    offsets = range(51, 51 + len(pauses)) if stalls else (51, 52, 50, 53, 54, 55, 56, 57, 58)
    for index, offset in enumerate(offsets):
        rtt, loss = profiles[index % len(profiles)] if network else (0, 0)
        if stalls:
            rtt = 100
        a.link.delay, a.link.loss = rtt / 2000, loss
        a.send("walk:mock_vankhe:32.25:jump")
        await a.expect(r"LOCAL .* x=32\.\d+ y=6\.76\d .*action=walk:")
        await asyncio.sleep(.66 if stalls else .55)
        before = a.link.dropped
        b.send("idle")
        a.send(f"bridge:{offset}")
        await a.expect(fr"LOCAL .*action=bridge:{offset}")
        if stalls:
            start, duration = pauses[index]
            await asyncio.sleep(start)
            # Freeze only this disposable UDP relay. Both Unity processes and
            # Dedicated keep running. Both directions then arrive in one burst.
            time.sleep(duration)
            print(f"Relay stalled at {start}s for {duration}s")
            await asyncio.sleep(3.65 - start - duration)
        else:
            await asyncio.sleep(3.6)
        owner = a.read()
        local = re.findall(r"LOCAL .*? x=([-\d.]+) y=([-\d.]+).*action=bridge:", owner)
        remote = re.findall(fr"REMOTE id={a.cid} .*? x=([-\d.]+) y=([-\d.]+)", b.read())
        snaps = [int(v) for v in re.findall(r"JUMP .*?snaps=(\d+)", owner)]
        counts = re.findall(r"JUMP .*?matched=(\d+) replayed=(\d+)", owner)
        print(f"bridge offset={offset} rtt={rtt} loss={loss} dropped={a.link.dropped-before} "
              f"local={local[-1:]} peer={remote[-1:]} "
              f"snaps={snaps[:1]}->{snaps[-1:]} matched/replayed={counts[-1:]}", flush=True)
        if ((loss and a.link.dropped == before) or len(snaps) < 10 or snaps[0] != snaps[-1] or
                any(not bridge_landing(path) or max(float(y) for _, y in path) < 8.8 or
                    not any(float(x) > 44 and float(y) > 7 for x, y in path)
                    for path in (local, remote)) or
                any(abs(float(x) - float(y)) > .08 for x, y in zip(local[-1], remote[-1]))):
            failures.append(offset)
    a.link.delay = a.link.loss = 0
    assert not failures, f"Bridge corrections or divergence at offsets {failures}"
    print("PASS movement and double presses around landing")


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    a = Player(args, "Beat", 0)
    b = Player(args, "Look", 1)
    a.link = BurstLink(args.game_port)
    try:
        await a.start()
        await b.start()
        await b.expect(f"JOIN id={a.cid} ")
        failed = []
        cases = [("jump", d) for d in (0, .24, .30, .21)]
        if args.double:
            cases += [("doublejump", d) for d in (0, .30, .36)]
        # A pause after the first datagrams is different from a delayed press.
        # Hold only after takeoff, before the automatic airborne beat.
        trials = [(action, delay, 0) for action, delay in cases]
        if args.midair:
            trials += [("jump", .22, .07), ("jump", .24, .09)]
        for action, delay, after in trials:
            await asyncio.sleep(.6)
            b.send("idle")
            a.link.hold = bool(delay) and not after
            a.send(action)
            await a.expect(fr"LOCAL .*action={action}")
            if after:
                await asyncio.sleep(after)
                a.link.hold = True
            await asyncio.sleep(delay)
            count = a.link.release()
            # A late takeoff also delays the interpolated landing. Require both
            # clients to settle back on the terrace within a bounded window.
            for _ in range(35):
                await asyncio.sleep(.1)
                ys = re.findall(fr"REMOTE id={a.cid} .*? y=([-\d.]+)", b.read())
                if len(ys) >= 3 and any(float(y) >= 8.8 for y in ys) and all(
                        abs(float(y) - 6.76) < .08 for y in ys[-2:]):
                    break
            owner = a.read()
            local = [float(y) for y in re.findall(r"LOCAL .*? y=([-\d.]+)", owner)]
            displayed = [float(y) for y in re.findall(r"JUMP .*?displayY=([-\d.]+)", owner)]
            remote = [float(y) for y in re.findall(fr"REMOTE id={a.cid} .*? y=([-\d.]+)", b.read())]
            snaps = [int(v) for v in re.findall(r"JUMP .*?snaps=(\d+)", owner)]
            air = " air=1 " in owner
            # Holding jump and a second manual press both produce two real beats.
            # Reconciliation must not play them again on the owner or on the peer.
            if args.double:
                cues = re.findall(r"CUE epoch=\d+ event=(Jump|Land)\b", owner)
                assert cues == ["Jump", "Jump", "Land"], (action, delay, after, cues)
                assert "event=Jump" not in b.read()

            print(f"{action} air={air} delay={delay} after={after} queued={count} local={local} "
                  f"display={displayed} peer={remote} snaps={snaps}", flush=True)
            # Authoritative peer must see the jump. Reject a prediction falling straight
            # back onto the terrace while the jump should still be ascending.
            if (not terrace_jump(remote) or not terrace_jump(local) or
                    (args.double and not terrace_jump(displayed)) or
                    abs(local[-1]-remote[-1]) > .08 or (delay and count < 6) or
                    (args.double and (not air or not snaps or snaps[-1] != snaps[0]))):
                failed.append((action, delay, after))
            a.send("idle")
        if args.bridge:
            await cross_bridge(a, b)
        if args.bridge_network:
            await cross_bridge(a, b, network=True)
        if args.bridge_stalls:
            await cross_bridge(a, b, stalls=True)
        await asyncio.gather(a.quit(), b.quit())
        for player in (a, b):
            log = player.log.read_text()
            assert "HUNT_MOVE " not in log, "Manual jump tagged as hunt"
            assert "RECONNECT" not in log and log.count("WORLD_ENTER ") == 1, "Unexpected session reset"
        if args.double or args.bridge or args.bridge_network or args.bridge_stalls:
            # The first sample of each crossing includes any snaps during the walk
            # back to the terrace. Comparing only within one crossing misses those.
            totals = [int(v) for v in re.findall(r"JUMP .*?snaps=(\d+)", a.log.read_text())]
            assert totals and max(totals) == 0, f"Hard corrections including return walks: {max(totals, default=0)}"
            print("PASS no hard corrections including return walks", len(totals), "samples")
        assert not failed, f"Lost jumps at {failed}"
        print("PASS takeoff through burst delivery and convergence")
    finally:
        for player in (a, b):
            if player.proc and player.proc.poll() is None:
                player.proc.terminate()
                await asyncio.to_thread(player.proc.wait, timeout=15)
            if hasattr(player.link, "transport"):
                player.link.transport.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("client")
    parser.add_argument("logs", type=lambda path: Path(path).resolve())
    parser.add_argument("--game-port", type=int, required=True)
    parser.add_argument("--headless", action="store_true")
    parser.add_argument("--bridge", action="store_true", help="Test moving jumps around bridge landings.")
    parser.add_argument("--bridge-network", action="store_true", help="Cross with 50–200 ms RTT and 0–5%% UDP loss.")
    parser.add_argument("--bridge-stalls", action="store_true", help="Pause the QA relay for 160–220 ms on both paths.")
    parser.add_argument("--midair", action="store_true", help="Also hold movement packets just after takeoff.")
    parser.add_argument("--double", action="store_true", help="Include two distinct presses and check snap counters (ONL-11 QA).")
    asyncio.run(exercise(parser.parse_args()))
