"""ONL-04. Use disposable loopback services and a HUYENLO_SMOKE Linux player."""
import argparse
import asyncio
import os
import random
import re
import secrets
import subprocess
import time
from pathlib import Path

import check_online_zones as api


class Link(asyncio.DatagramProtocol):
    """Loopback only. One UDP socket per game client, impair both directions."""
    def __init__(self, server):
        self.server = ("127.0.0.1", server)
        self.client = None
        self.delay = self.loss = self.dropped = 0
        self.random = random.Random(4)

    def connection_made(self, transport):
        self.transport = transport

    def datagram_received(self, data, addr):
        if addr == self.server:
            target = self.client
        elif self.client in (None, addr):
            self.client = addr
            target = self.server
        else:
            return
        if self.random.random() < self.loss:
            self.dropped += 1
        elif target:
            asyncio.get_running_loop().call_later(self.delay, self.deliver, data, target)

    def deliver(self, data, target):
        if not self.transport.is_closing():
            self.transport.sendto(data, target)


class Player:
    def __init__(self, args, label, head, previous=None):
        self.log = args.logs / (label + ".log")
        self.control = args.logs / (label + ".ctl")
        self.name = previous.name if previous else label + secrets.token_hex(3)
        self.account, self.cid, _ = previous.credentials if previous else api.create(head, self.name)
        self.credentials = self.account, self.cid, None
        self.args = args
        self.link = Link(args.game_port)
        self.proc = None
        self.mark = 0
        self.send("idle")

    def send(self, action):
        self.mark = self.log.stat().st_size if self.log.exists() else 0
        tmp = self.control.with_suffix(".tmp")
        tmp.write_text(action)
        tmp.replace(self.control)

    def assert_journey(self, points, *, normal=0, linh=0, bosses=0, quests=0, chapters=0, wins=0):
        # Check the most recent admission, including after a transfer or resume.
        log = self.log.read_text()
        epoch = re.findall(r"WORLD_ENTER \w+ epoch=(\d+)", log)[-1]
        expected = (f"JOURNEY epoch={epoch} points={points} normal={normal} linh={linh} "
                    f"bosses={bosses} quests={quests} chapters={chapters} wins={wins}")
        rows = re.findall(r"^JOURNEY .*", log, re.MULTILINE)
        assert rows and rows[-1] == expected, (self.name, rows[-1:], expected)

    async def start(self, initial_zone="mock_vankhe"):
        transport, _ = await asyncio.get_running_loop().create_datagram_endpoint(
            lambda: self.link, local_addr=("127.0.0.1", 0))
        env = dict(os.environ, HL_USER=self.account["username"], HL_PASS=self.account["password"],
                   HL_CONTROLS=str(self.control), HL_PROXY=str(transport.get_extra_info("sockname")[1]))
        env.pop("HUYENLO_INTERNAL_SECRET", None)
        self.proc = subprocess.Popen([
            self.args.client, "--online", "--api-url", api.API, "--smoke", "peers",
            "-job-worker-count", "2", "-screen-width", "800", "-screen-height", "450",
            "-screen-fullscreen", "0", "-logFile", str(self.log),
            *(["-batchmode", "-nographics"] if self.args.headless else [])
        ], env=env, stdout=subprocess.DEVNULL)
        await self.expect(f"LOCAL zone={initial_zone}", 90)
        print("ENTER", self.name, self.cid, self.proc.pid, flush=True)

    def read(self):
        if not self.log.exists():
            return ""
        with self.log.open("rb") as source:
            source.seek(self.mark)
            text = source.read().decode(errors="replace")
        assert "Exception:" not in text, self.log
        return text

    async def expect(self, pattern, seconds=25):
        end = time.monotonic() + seconds
        while time.monotonic() < end and self.proc.poll() is None:
            m = re.search(pattern, self.read())
            if m:
                return m
            await asyncio.sleep(.1)
        raise AssertionError((self.log, pattern, self.read()[-400:]))

    async def quit(self):
        self.send("quit")
        assert await asyncio.to_thread(self.proc.wait, timeout=15) == 0
        self.link.transport.close()


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    clients = []

    async def launch(name, head, previous=None):
        p = Player(args, name, head, previous)
        clients.append(p)
        await p.start()
        return p

    try:
        a = await launch("An", 0)
        b = await launch("Bao", 1)
        await a.expect(f"JOIN id={b.cid} .*name={b.name} head=1")
        await b.expect(f"JOIN id={a.cid} .*name={a.name} head=0")
        a.send("left")
        b.send("right")
        # Stop on the terrace before x=30. Waiting for interpolated positions here
        # would let A run off the ledge while B is still displaying earlier ticks.
        await asyncio.sleep(.23)
        a.send("idle")
        b.send("idle")
        await a.expect(fr"REMOTE id={b.cid} .*x=3[34]\.")
        await b.expect(fr"REMOTE id={a.cid} .*x=3[01]\.")
        await asyncio.sleep(.4)
        b.send("jump")
        await a.expect(f"REMOTE id={b.cid} .*y=(9|10)\\.")
        b.send("idle")
        await asyncio.sleep(1)
        print("PASS mutual visibility, opposite movement and jump", flush=True)
        if args.network:
            for rtt, loss in [(50, 0), (100, .02), (200, .05)]:
                a.link.delay, a.link.loss = rtt / 2000, loss
                before = a.link.dropped
                for direction in ("right", "left"):
                    a.send(direction)
                    # Stop by location so drift between frames cannot send the next
                    # run over the step at x=30. The local avatar predicts before ACK.
                    await a.expect(r"LOCAL .* x=34\." if direction == "right" else r"LOCAL .* x=32\.", 5)
                    samples = [float(x) for x in re.findall(r"LOCAL .*? x=([-\d.]+)", a.read())]
                    assert len(samples) >= 3 and (samples[-1] - samples[0]) * (1 if direction == "right" else -1) > 1, samples
                    a.send("idle")
                    b.send("idle")
                    await asyncio.sleep(1.3)
                    local = re.findall(r"LOCAL .*? x=([-\d.]+)", a.read())
                    remote = re.findall(fr"REMOTE id={a.cid} .*? x=([-\d.]+)", b.read())
                    assert abs(float(local[-1]) - float(remote[-1])) < .08, (local, remote)
                assert loss == 0 or a.link.dropped > before
                print("PASS convergence", rtt, loss, "dropped", a.link.dropped - before, flush=True)
            a.link.delay = a.link.loss = 0
        # The bridge in Van Khe spans x=37.5..42 at y=6, above the stream.
        async def bridge(player):
            player.send("right")
            await player.expect(r"LOCAL .* x=39\.\d+ y=6\.")
            player.send("idle")
        await asyncio.gather(bridge(a), bridge(b))
        await asyncio.sleep(.4)
        a.send("down")
        b.send("idle")
        await a.expect(r"LOCAL .* y=3\.7")
        await b.expect(fr"REMOTE id={a.cid} .* y=3\.7")
        support = re.findall(r"LOCAL .* y=([.\d]+)", b.read())
        assert support and all(5.95 < float(y) < 6.1 for y in support), support
        a.send("jump")
        await a.expect(r"LOCAL .* y=6\.")
        await asyncio.sleep(1.3)
        a.send("idle")
        await a.expect(r"LOCAL .* y=6\.")
        print("PASS isolated bridge drop, shallow water, jump out", flush=True)
        a.send("focus")
        await a.expect(r"LOCAL .*focus=[1-9]\d*")
        a.send("inspect")
        # A new character has no equipment until the first quest weapon.
        await a.expect(fr"INSPECT id={b.cid} name={b.name} gear=0\b")
        await asyncio.sleep(1)
        b.send("east")
        await b.expect("LOCAL zone=mock_suonghoa .*peers=0")
        await a.expect("LEAVE .*count=0 focus=0 inspect=False")
        print("PASS profile and focus cleanup", flush=True)
        c = await launch("Chi", 2)
        await c.expect(f"JOIN id={a.cid} .*count=1")
        await a.expect(f"JOIN id={c.cid} .*count=1")
        assert f"JOIN id={c.cid} " not in b.read()
        assert f"JOIN id={b.cid} " not in c.read()
        a.send("east")
        await a.expect("LOCAL zone=mock_suonghoa .*peers=1")
        await b.expect(f"JOIN id={a.cid} .*count=1")
        await c.expect("LEAVE .*count=0")
        for _ in range(2):
            a.send("west")
            await a.expect(f"JOIN id={c.cid} .*map=mock_vankhe count=1")
            a.send("jump")
            await a.expect(r"LOCAL .* y=[67]\.")
            a.send("east")
            await a.expect(f"JOIN id={b.cid} .*map=mock_suonghoa count=1")
        print("PASS three clients, repeated transfers and visibility", flush=True)
        a.send("west")
        await a.expect("LOCAL zone=mock_vankhe .*peers=1")
        c.send("idle")
        await a.quit()
        await c.expect("LEAVE .*count=0")
        await asyncio.sleep(2)
        again = await launch("Relog", 0, a)
        await again.expect(f"JOIN id={c.cid} .*count=1")
        await c.expect(f"JOIN id={a.cid} .*count=1")
        # Bring all three together. Both existing players must retain each other.
        for p in (again, c):
            p.send("idle")
        b.send("west")
        await b.expect(r"LOCAL zone=mock_vankhe .*peers=2")
        await again.expect(f"JOIN id={b.cid} .*count=2")
        await c.expect(f"JOIN id={b.cid} .*count=2")
        await asyncio.sleep(1)
        for viewer in (again, b, c):
            observed = set(re.findall(r"REMOTE id=(\d+)", viewer.read()))
            assert observed == {str(p.cid) for p in (again, b, c) if p != viewer}, observed
        print("PASS three simultaneous players on one map", flush=True)
        for p in clients:
            text = p.log.read_text()
            assert "Exception:" not in text and "count=3" not in text
            visible = {}
            for line in text.splitlines():
                if line.startswith("WORLD_ENTER"):
                    visible.clear()
                elif line.startswith("JOIN id="):
                    cid = line.split()[1]
                    assert cid not in visible.values(), line
                    visible[line.split()[2]] = cid
                elif line.startswith("LEAVE "):
                    del visible[line.split()[1]]
        print("PASS disconnect and fresh login", flush=True)
    finally:
        for p in clients:
            if p.proc and p.proc.poll() is None:
                p.proc.terminate()
                await asyncio.to_thread(p.proc.wait, timeout=15)
            if hasattr(p.link, "transport"):
                p.link.transport.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("client")
    parser.add_argument("logs", type=lambda path: Path(path).resolve())
    parser.add_argument("--game-port", type=int, required=True)
    parser.add_argument("--headless", action="store_true")
    parser.add_argument("--network", action="store_true")
    asyncio.run(exercise(parser.parse_args()))
