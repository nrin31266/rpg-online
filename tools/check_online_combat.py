"""ONL-05 loopback co-farm check. Requires isolated services and a HUYENLO_SMOKE Linux client."""
import argparse
import asyncio
import os
import re
from pathlib import Path

from check_online_players import Player, api


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    clients = []

    async def launch(label, head):
        player = Player(args, label, head)
        clients.append(player)
        await player.start()
        return player

    async def enter(player):
        player.send("east")
        await player.expect("LOCAL zone=mock_suonghoa", 55)
        player.send("idle")
        await player.expect("MOB slot=0 life=")

    async def farm(player):
        player.send("auto:0:0:-1")
        await player.expect("MOB slot=0 life=\\d+ hp=0 ", 12)
        player.send("stop")

    try:
        a, b = await asyncio.gather(launch("Mai", 0), launch("Lan", 1))
        await asyncio.gather(enter(a), enter(b))
        m = await a.expect(r"MOB slot=0 life=(\d+) hp=(\d+) ")
        life, maximum = map(int, m.groups())
        assert maximum == 49, m.group()
        for command in [f"cast:0:0:{life}:0", f"cast:0:6:{life}:0", f"cast:0:0:{life}:-1"]:
            a.send(command)
            await a.expect("action=" + command)
            await asyncio.sleep(.25)
            assert "CAST " not in a.read()
        print("PASS range, unlearned skill and stale epoch rejected")
        if args.network:
            a.link.delay, b.link.delay = .025, .05
            a.link.loss, b.link.loss = .02, .05
        await asyncio.gather(farm(a), farm(b))
        for p in [a, b]:
            hits = [int(n) for n in re.findall(fr"DAMAGE slot=0 life={life} player=0 amount=(\d+)", p.log.read_text())]
            assert sum(hits) == maximum, hits
        await asyncio.sleep(1)
        pattern = r"VITALS hp=\d+ mp=\d+ level=1 exp=(\d+) gold=(\d+) journey=(\d+)"
        totals = [tuple(map(int, re.findall(pattern, p.read())[-1])) for p in [a, b]]
        assert sum(t[0] for t in totals) in (14, 15), totals
        assert sum(t[1] - 15000 for t in totals) in (5, 6), totals
        assert all((j == 5) == (xp >= 3) for xp, _, j in totals), totals
        print("PASS shared death, actual damage and no duplicate rewards", totals)
        c = await launch("Hoa", 2)
        if args.network:
            c.link.delay, c.link.loss = .1, .05
        await enter(c)
        await c.expect(fr"MOB slot=0 life={life} hp=0 ")
        for p in clients:
            await p.expect(fr"MOB slot=0 life={life+1} hp={maximum} ", 35)
        a.send(f"cast:0:0:{life}:0")
        await asyncio.sleep(.8)
        assert "CAST " not in a.read()
        print("PASS late join, respawn and stale life", [p.link.dropped for p in clients])
        await asyncio.gather(*(p.quit() for p in clients))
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
