"""ONL-05 loopback co-farm check. Requires isolated services and a HUYENLO_SMOKE Linux client."""
import argparse
import asyncio
import os
import re
from pathlib import Path

from check_online_players import Player, api
from check_online_quest_saves import seed, VILLAGE
from check_online_recovery import cut, rebindable


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    clients = []

    async def launch(label, head):
        player = Player(args, label, head, seed(label, head, VILLAGE, 32.25, 6.75, 1, 0))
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
        match = await player.expect(r"HUNT_MOVE tick=\d+ snaps=(\d+) huntSnaps=(\d+) correction=([.\d]+)")
        total, hunt = map(int, match.group(1, 2))
        assert 1 <= hunt <= total, match.group()
        print("PASS authoritative hunt placement", player.name, match.group())
        player.send("stop")

    async def hunt_during_jump(owner, observer):
        await owner.expect("LOCAL zone=mock_suonghoa .*peers=1")
        await observer.expect(f"REMOTE id={owner.cid} ")
        owner.send("doublejump")
        await owner.expect(r"JUMP .* air=1 ")
        owner.send("auto:0:0:-1")
        await owner.expect("HUNT_MOVE ", 5)
        log = owner.read()
        owner.send("stop")
        before = log.split("HUNT_MOVE ", 1)[0]
        assert re.search(r"LOCAL .* y=[67]\.\d+ .*action=auto:", before), before[-700:]
        assert before.count("event=Land") == 1, "Hunt placement interrupted the jump before landing"
        await observer.expect("HUNT_FX owner=False .*fx=fx_mist_step")
        await asyncio.sleep(.8)
        for player, local in ((owner, True), (observer, False)):
            moves = re.findall(r"HUNT_FX owner=(\w+) .*fx=fx_mist_step", player.log.read_text())
            assert moves == [str(local)], (player.name, moves)
        xs = [float(x) for x in re.findall(fr"REMOTE id={owner.cid} .* x=([.\d]+)", observer.read())]
        assert xs and xs[-1] - xs[0] > 4 and all(min(abs(x - xs[0]), abs(x - xs[-1])) < .1 for x in xs), xs
        print("PASS double jump landed before auto-hunt, one mist step each and no sliding between lanes",
              xs[0], xs[-1])
        await cut(owner)
        await owner.expect("RECONNECT started", 3)
        await owner.expect("WORLD_ENTER mock_suonghoa epoch=3", 12)
        await owner.expect("LOCAL zone=mock_suonghoa .*peers=1")
        await asyncio.sleep(1)
        assert "HUNT_MOVE " not in owner.read()
        for player in (owner, observer):
            assert player.log.read_text().count("HUNT_FX ") == 1
        print("PASS no replay of the last hunt step on either Client after reconnect")

    try:
        a, b = await asyncio.gather(launch("Mai", 0), launch("Lan", 1))
        await asyncio.gather(enter(a), enter(b))
        m = await a.expect(r"MOB slot=0 life=(\d+) hp=(\d+) ")
        life, maximum = map(int, m.groups())
        assert maximum == 43, m.group()  # Current Lv2 Nấm Yêu, Sương Hoa Nguyên.
        first = await asyncio.gather(*(p.expect(fr"MOB slot=0 life={life} hp={maximum} .*effects=(\d+) .*mob=arena-53")
                                       for p in (a, b)))
        ice_bar = int(first[0][1]) & 16
        assert int(first[1][1]) & 16 == ice_bar
        for command in [f"cast:0:0:{life}:0", f"cast:0:6:{life}:0", f"cast:0:0:{life}:-1"]:
            a.send(command)
            await a.expect("action=" + command)
            await asyncio.sleep(.25)
            assert "CAST " not in a.read()
        print("PASS range, unlearned skill and stale epoch rejected")
        if args.network:
            a.link.delay, b.link.delay = .025, .05
            a.link.loss, b.link.loss = .02, .05
        if args.jump_hunt:
            rebindable(a.link)
            await hunt_during_jump(a, b)
            await asyncio.gather(a.quit(), b.quit())
            return
        await asyncio.gather(farm(a), farm(b))
        for p in [a, b]:
            hits = [int(n) for n in re.findall(fr"DAMAGE slot=0 life={life} player=0 amount=(\d+)", p.log.read_text())]
            assert sum(hits) == maximum, hits
            flags = [int(value) for value in re.findall(fr"MOB slot=0 life={life} .*effects=(\d+) ", p.log.read_text())]
            assert flags and all(value & 16 == ice_bar for value in flags), flags
            assert any(value >> 5 == 1 for value in flags), "missing skill 0 impact"
        print("PASS consistent per-life bar color and shared impact on both clients")
        await asyncio.sleep(1)
        # Both clients see both casts. Each hears only its own cast and hit.
        logs = [p.log.read_text() for p in (a, b)]
        assert sum(log.count("event=SwordSwing1") for log in logs) == logs[0].count("CAST spawn=")
        assert sum(log.count("event=HitImpact") for log in logs) == sum(
            int(amount) > 0 for amount in re.findall(r"DAMAGE .*player=0 amount=(\d+)", logs[0]))
        print("PASS one local cue per shared cast and damaging hit")
        pattern = r"VITALS hp=\d+ mp=\d+ level=1 exp=(\d+) gold=(\d+) journey=(\d+)"
        totals = [tuple(map(int, re.findall(pattern, p.read())[-1])) for p in [a, b]]
        assert sum(t[0] for t in totals) in (14, 15), totals
        assert sum(t[1] - 15000 for t in totals) in (5, 6), totals
        assert all((j == 5) == (xp >= 3) for xp, _, j in totals), totals
        for player, (_, _, points) in zip((a, b), totals):
            player.assert_journey(points, normal=int(points == 5))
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
    parser.add_argument("--jump-hunt", action="store_true", help="Toggle auto-hunt during the second jump beat")
    asyncio.run(exercise(parser.parse_args()))
