"""ONL-08. Four independent QA processes with synthetic progression on disposable local services."""

import asyncio
import copy
import json
import os
from pathlib import Path
import re
import time

from check_online_chat import capture, line
from check_online_economy import HP, MP
from check_online_quest_saves import seed
from check_online_quests import VILLAGE, Traveler, api, close_players, parser_for_quests

ARENA = "mock_luanvodai"
POSE = re.compile(
    r"DUEL_POSE ack=(\d+) x=([\d.]+) y=([\d.]+) facing=(-?\d+) peerX=([\d.]+) "
    r"peerY=([\d.]+) peerFacing=(-?\d+) cameraX=([\d.]+) action=(\S+)"
)


def court():
    source = Path(__file__).resolve().parents[1] / "art-source/map-integration/exports/luan-vo-dai/spatial.json"
    a, b = json.loads(source.read_text(encoding="utf-8"))["matchSpawns"]
    assert (a["id"], a["facing"], b["id"], b["facing"]) == ("A", "right", "B", "left")
    left, floor = a["local"]
    right, other_floor = b["local"]
    assert left < right and floor == other_floor
    return left, right, floor


async def check_countdown(a, b, c, d):
    left, right, floor = court()
    # Try regular movement and jump, then bypass prediction in one QA client
    # to exercise the Dedicated guard on fresh, valid motor inputs.
    attempts = [(a, "right"), (b, "left"), (c, "doublejump"), (d, "duelMotionProbe")]
    mark(a, b, c, d)
    for p, command in attempts:
        p.send(command)
    await asyncio.gather(*(p.expect("DUEL_POSE .*action=" + command, 3) for p, command in attempts))
    await asyncio.sleep(1)
    for p, command in attempts:
        samples = [row for row in POSE.findall(p.read()) if row[-1] == command]
        p.send("idle")  # Sending a command advances the log cursor.
        assert len(samples) >= 3 and int(samples[-1][0]) > int(samples[0][0]), (p.name, samples)
        expected, opponent, direction = (left, right, 1) if p in (a, c) else (right, left, -1)
        for _, x, y, facing, px, py, pf, camera, _ in samples:
            assert abs(float(x) - expected) < .02 and abs(float(px) - opponent) < .02, (p.name, x, px)
            assert abs(float(y) - floor) < .04 and abs(float(py) - floor) < .04, (p.name, y, py)
            assert int(facing) == direction and int(pf) == -direction, (p.name, facing, pf)
            assert abs(float(camera) - (left + right) / 2) < .02, (p.name, camera)
    print("PASS mirrored spawns, opposing directions, centered cameras and locked countdown in both worlds")


async def approach(a):
    # Only walk after the ACTIVE acknowledgement. The invitee starts at B.
    await a.walk(ARENA, court()[1] - .85, jump=False)


def mark(*players):
    for p in players:
        p.mark = p.log.stat().st_size


async def invite(a, b, stake=1000, npc=False):
    mark(b)
    op = "ViaHaoVu" if npc else "Invite"
    a.send(f"duel:{op}:{b.cid}:{stake}")
    await b.expect(f"DUEL phase=Received .*stake={stake}", 6)
    await a.expect("DUEL phase=Sent", 6)


async def accept(a, b):
    mark(a, b)
    b.send("duel:Accept")
    await asyncio.gather(*(p.expect("DUEL phase=Prepare", 38) for p in [a, b]))
    for p in (a, b):
        await p.expect("WORLD_ENTER " + ARENA)
        await p.expect(f"SHARED_HUD {ARENA} tracker=False")
        await p.expect("LOCAL zone=" + ARENA + " .*peers=1")
    print("PASS prepare", a.cid, b.cid)


async def active(*players):
    await asyncio.gather(*(p.expect("DUEL phase=Active ", 14) for p in players))
    for p in players:
        assert "DAMAGE " not in p.read()
    print("PASS no damage during preparation")


async def home(player, gold, journey, auto=False):
    if not auto:
        player.send("duel:Return")
    await player.expect("WORLD_ENTER " + VILLAGE, 72 if auto else 20)
    await player.expect(f"SHARED_HUD {VILLAGE} tracker=True")
    await player.expect(f"VITALS hp=100 mp=50 .*gold={gold} journey={journey}")
    player.rev = int(re.findall(r"INVENTORY revision=(\d+)", player.read())[-1])
    # Repeated phase snapshots must not replay audio. A pre-fight refund is silent.
    visit = player.log.read_text().rsplit("WORLD_ENTER " + ARENA + " ", 1)[1]
    heard = re.findall(r"CUE epoch=\d+ event=(DuelStart|DuelEnd)", visit)
    expected = [] if "outcome=SYSTEM_ABORT" in visit else ["DuelStart", "DuelEnd"]
    assert heard == expected, (player.name, heard, expected)
    print("PASS restored", player.cid, gold, journey)


async def cast(p, skill, serial):
    p.send(f"duel:Cast:{skill}:{serial}")


async def quotas(a, b):
    # Enable automatic supplies on both fighters. During the duel only
    # deliberate manual presses may reach the consumable validator.
    for player in (a, b):
        player.send("econ:Supplies:80:80:1")
        await player.expect("LOCAL .*action=econ:Supplies:80:80:1")
    for i in range(3):
        for j in range(3):
            await cast(a, 3, 3 * i + j)
            await a.expect("CAST .*skill=3 slot=-1", 2)
            await asyncio.sleep(1.1)
        for p, item in [(a, "MpPotion"), (b, "HpPotion")]:
            p.send(f"econ:{item}:0:{i}")
            p.request += 1
        await a.expect(f"DUEL .*mp={i+1} ")
        await b.expect(f"DUEL .*hp={i+1} ")
        await asyncio.sleep(1)
    for p, item in [(a, "MpPotion"), (b, "HpPotion")]:
        p.send(f"econ:{item}:0:4")
        p.request += 1
        await p.expect("Đã dùng đủ 3 bình")
        latest = re.findall(r"INVENTORY .*? request=(\d+)", p.read())
        assert latest and int(latest[-1]) == p.request, (p.cid, latest, p.request)
        p.send("econ:Supplies:0:0:0")
        await p.expect("LOCAL .*action=econ:Supplies:0:0:0")
    for p, expected in [(a, "Mp fx=fx_mp_aura"), (b, "Hp fx=fx_heal_aura")]:
        cues = re.findall(r"POTION_CUE epoch=\d+ kind=(.*)", p.log.read_text())
        assert cues == [expected] * 3, (p.name, cues)
    print("PASS manual HP and MP effects once per accepted use, no fourth effect")
    print("PASS no automatic consumable requests during active duel")
    print("PASS fourth HP/MP blocked")


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    clients = []

    def create(label, i, previous=None):
        cls = 1 + i % 2
        actor = previous or seed(label, i % 2, VILLAGE, 44.3125, 5.25, 17, 8, cls=cls,
                                 skills=[0, 1, 2, 3] if cls == 1 else [0, 4, 5, 6],
                                 extras=[(HP, 10), (MP, 10)])
        view = copy.copy(args)
        if args.render_one:
            view.headless = i != 1
        p = Traveler(view, label, i % 2, actor)
        clients.append(p)
        return p

    async def start(p):
        await p.start()
        await p.snapshot()

    try:
        a, b, c, d = group = [create(name, i) for i, name in enumerate(["Kiem", "Cung", "Lam", "Van"])]
        await asyncio.gather(*(start(p) for p in group))
        for peer in (b, c, d):
            await a.expect(f"REMOTE id={peer.cid} ")
        for p in (a, b, c):
            await p.quest("Accept", quest="Q9")
            await p.quest("Accept", quest="Q10")
            await p.expect(r"JOURNAL .* Q9=InProgress ")
        if args.expiry:
            await invite(a, b, 10000)
            await b.expect("DUEL phase=None", 23)
            await asyncio.sleep(.4)
            print("PASS expired invitation")
        await invite(a, b, 2000)
        await capture(b, "invite")
        b.send("duel:Decline")
        await a.expect("DUEL phase=None")
        await asyncio.sleep(1.1)
        d.link.delay, d.link.loss = .055, .03
        await asyncio.gather(invite(a, b, npc=True), invite(c, d))
        await asyncio.gather(accept(a, b), accept(c, d))
        await check_countdown(*group)
        await cast(a, 3, "early")
        await line(b, a, "Trận thứ nhất", [c, d])
        await line(c, d, "Trận thứ hai", [a, b])
        for p, peer in [(a, b), (b, a), (c, d), (d, c)]:
            await p.expect("REMOTE id=" + str(peer.cid))
            assert set(re.findall("REMOTE id=(\\d+)", p.read())) == {str(peer.cid)}
            await p.expect("VITALS .*gold=14000 journey=0")
        print("PASS four processes, simultaneous private arenas, gold held once, chat and movement isolated")
        await capture(b, "prepare")
        await active(*group)
        began = time.monotonic()
        await asyncio.gather(approach(a), approach(c))
        for i in range(5):
            mark(c)
            await cast(d, 6, i)
            hit = await c.expect(r"DAMAGE slot=-1 .*amount=(\d+)")
            if int(hit[1]) > 0:
                break
            await asyncio.sleep(1)
        await c.expect("DUEL .*slow=True", 3)
        print("PASS bow slow on a landed hit")
        await capture(b, "combat")
        assert "DAMAGE " not in a.read() + b.read()
        if not args.draw:
            d.send("duel:Surrender")
            await c.expect("DUEL phase=Result .*outcome=FORFEIT won=True payout=1800 fee=200 .*q9=False")
            await d.expect("DUEL phase=Result .*outcome=FORFEIT won=False payout=0 fee=200")
            await asyncio.gather(home(c, 15800, 200), home(d, 14000, 0))
            print("PASS surrender with no Q9")
        if args.potions:
            initial = a.count(MP), b.count(HP)
            await quotas(a, b)
        winner, loser = (b, a) if args.draw else (a, b)
        for i in range(135):
            await cast(winner, 4 if args.draw else 1, i)
            await asyncio.sleep(.75)
            if "DUEL phase=Result" in winner.read():
                break
        await winner.expect("DUEL phase=Result .*outcome=WIN won=True payout=1800 fee=200 .*q9=True", 8)
        await loser.expect("DUEL phase=Result .*outcome=WIN won=False payout=0 fee=200 .*q9=True", 8)
        await capture(b, "result")
        await asyncio.gather(home(winner, 15800, 200), home(loser, 14000, 0))
        winner.assert_journey(200, wins=1)
        loser.assert_journey(0)
        if args.potions:
            await asyncio.gather(a.snapshot(a.request), b.snapshot(b.request))
            assert (a.count(MP), b.count(HP)) == (initial[0] - 3, initial[1] - 3)
            print("PASS exact inventory deltas after return")
        for p in (a, b):
            await p.walk(VILLAGE, 44.31)
            await p.quest("TurnIn", quest="Q9")
            await p.quest("TurnIn", quest="Q9", change=False)
            await p.expect("QUEST id=Q10 state=2")
            await p.expect(r"JOURNAL .* Q9=Completed ")
            assert p.log.read_text().count("event=QuestComplete") == 1
        print("PASS KO, payout, independent Q9 once for both, Q10 preserved")
        if args.blackout:
            # Disconnect both UDP relays before either client can send a graceful quit.
            # FishNet may expire their connections on different ticks.
            before = a.gold, b.gold
            await invite(a, b)
            await accept(a, b)
            await active(a, b)
            a.link.loss = b.link.loss = 1
            print("BLACKOUT", a.cid, b.cid, before)
        if args.draw:
            await c.expect("DUEL phase=Result .*outcome=DRAW .*payout=900 fee=200 .*q9=True", 127)
            await d.expect("DUEL phase=Result .*outcome=DRAW .*q9=False")
            health = [int(re.findall(r"DUEL phase=Active .*peerHp=(\d+)", p.read())[-1]) for p in (c, d)]
            assert min(health) > 0 and health[0] != health[1], health
            elapsed = time.monotonic() - began
            assert 117 <= elapsed <= 128, elapsed
            await asyncio.gather(home(c, 14900, 0), home(d, 14900, 0, auto=True))
            assert 176 <= time.monotonic() - began <= 192
            print("PASS 120s draw, unequal HP, optional Q9 and 60s auto-return")
        if args.blackout:
            assert a.link.dropped > 0 and b.link.dropped > 0
            await close_players([a, b])
            e, f = create("BackA", 0, a), create("BackB", 1, b)
            await asyncio.gather(start(e), start(f))
            assert (e.gold, f.gold) == before
            print("PASS both UDP links lost, no fee, restored balances on relogin", before)
        if args.disconnect:
            await asyncio.gather(a.quit(), b.quit())
            d.link.loss = d.link.delay = 0
            await invite(c, d)
            await accept(c, d)
            await d.quit()
            await c.expect("DUEL phase=Result .*outcome=SYSTEM_ABORT .*payout=1000 fee=0")
            await home(c, 15800, 200)
            c.assert_journey(200, wins=1)
            e = create("Relog", 1, d)
            await start(e)
            assert e.gold == 14000
            await invite(c, e)
            await accept(c, e)
            await active(c, e)
            await e.quit()
            await c.expect("DUEL phase=Result .*outcome=FORFEIT won=True payout=1800")
            await home(c, 16600, 400)
            c.assert_journey(400, wins=2)
            f = create("Again", 1, d)
            await start(f)
            assert f.gold == 13000
            print("PASS disconnect pre/post ACTIVE and reconnect balances")
    finally:
        await close_players(clients)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    for opt in ["draw", "potions", "disconnect", "expiry", "blackout"]:
        parser.add_argument("--" + opt, action="store_true")
    parser.add_argument("--render-one", action="store_true", help="Render only the bow client on low-memory machines")
    options = parser.parse_args()
    if options.blackout and not options.draw:
        parser.error("run blackout in parallel with the draw scenario")
    if options.draw and options.disconnect:
        parser.error("disconnect checks depend on the surrender scenario")
    asyncio.run(exercise(options))
