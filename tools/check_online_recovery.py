"""ONL-09/11. Unity QA players, disposable local database and Dedicated only."""
import asyncio
import copy
import json
import os
import re
import time
from datetime import datetime, timedelta, timezone
from uuid import uuid4

from check_online_chat import capture
from check_online_economy import HP, internal
from check_online_load import FARM, meter
from check_online_players import Player
from check_online_pvp import accept, active, cast, home, invite, mark
from check_online_quest_saves import seed
from check_online_quests import LOCAL, VILLAGE, Traveler, api, close_players, parser_for_quests

SCROLL = "util_hoi_sinh_phu"


def rebindable(link):
    # A restarted Tugboat client has a new ephemeral port. This private proxy
    # belongs to exactly one local QA process.
    receive = link.datagram_received

    link.mute_replies = False
    link.mute_uplink = False

    def forward(data, addr):
        muted = link.mute_replies if addr == link.server else link.mute_uplink
        if muted:
            link.dropped += 1
            return
        if addr != link.server and addr[0] == "127.0.0.1":
            link.client = addr
        receive(data, addr)

    link.datagram_received = forward


async def cut(p, seconds=5):
    mark(p)
    start = time.monotonic()
    p.link.loss = 1
    await asyncio.sleep(seconds)
    p.link.loss = 0
    print("UDP restored", p.cid, round(time.monotonic() - start, 2), "dropped", p.link.dropped)


async def short_outages(args):
    """Fresh movement between interruptions must prevent a false reconnect."""
    args.logs.mkdir(parents=True)
    players = []
    try:
        for label in ("Mai", "Lan"):
            p = Player(args, label, len(players))
            rebindable(p.link)
            players.append(p)
        a, b = players
        await asyncio.gather(a.start(), b.start())
        await a.expect(f"JOIN id={b.cid} ")
        await b.expect(f"JOIN id={a.cid} ")
        await asyncio.sleep(.85)
        for i in range(4):
            # Longer than the input history, shorter than the silence deadline.
            # The brief good interval can fall between two 400 ms pulses.
            await cut(a, 2.72)
            await asyncio.sleep(.18 if i % 2 == 0 else 1.25)
            samples = [int(t) for t in re.findall(r"LOCAL zone=\w+ tick=(\d+)", a.read())]
            print("Gap", i + 1, "server ticks", samples[:1], samples[-1:])
            assert samples and samples[-1] > samples[0], "No fresh snapshot after the gap"
            assert "RECONNECT" not in a.read(), f"Short outage forced recovery at gap {i + 1}"
        mark(b)
        a.send("doublejump")
        await b.expect(fr"REMOTE id={a.cid} .*y=(9|10)\.", 3)
        await asyncio.sleep(1.1)
        samples = re.findall(r"JUMP .*snaps=(\d+) air=(\d+)", a.read())
        assert samples and all(s == "0" for s, _ in samples) and any(j == "1" for _, j in samples)
        for p in players:
            text = p.log.read_text()
            assert "RECONNECT" not in text and text.count("WORLD_ENTER ") == 1
            assert "LEAVE " not in text and "Exception:" not in text
        print("PASS double jump after short outages, no reconnect, no duplicate actor")

        # A real one-way failure must still time out despite incoming server ticks.
        a.send("idle")
        await asyncio.sleep(.5)
        mark(a, b)
        a.link.mute_uplink = True
        try:
            reason = await a.expect(r"RECONNECT started reason=(\w+) .*silent=([\d.]+)s", 4)
        finally:
            a.link.mute_uplink = False
        await a.expect(f"WORLD_ENTER {VILLAGE} epoch=2", 12)
        await a.expect(f"LOCAL zone={VILLAGE} .*peers=1")
        assert "LEAVE " not in b.read() and "JOIN " not in b.read()
        print("PASS uplink timeout and resume", *reason.groups())
    finally:
        await close_players(players)


async def exercise(args):
    args.logs.mkdir(parents=True)
    team = []

    def make(label, i, zone=VILLAGE, hp=100, previous=None):
        actor = previous or seed(label, i % 2, zone, 44.31, 5.25, 17, 8, cls=1, skills=[0, 1, 2, 3],
                                 extras=[(SCROLL, 2)], hp=hp)
        view = copy.copy(args)
        if args.render_one:
            view.headless = i != 0
        p = Traveler(view, label, i % 2, actor)
        rebindable(p.link)
        meter(p.link)
        team.append(p)
        return p

    async def start(p, zone=VILLAGE):
        await p.start(zone)
        await p.snapshot()

    async def reconnect(p, zone, epoch, seconds=5):
        await cut(p, seconds)
        p.link.traffic[:] = [0] * 4
        restored = time.monotonic()
        await p.expect("RECONNECT started", 3)
        await p.expect(f"WORLD_ENTER {zone} epoch={epoch}", 12)
        await p.expect(f"LOCAL zone={zone}", 5)
        print("Recovery seconds", round(time.monotonic() - restored, 2), "down bytes/packets up bytes/packets", *p.link.traffic)
        print("PASS rejoined", p.cid, zone, epoch, p.latest(LOCAL))

    try:
        a, b = make("An", 0), make("Bao", 1)
        c, d = make("Chi", 2), make("Dao", 3)
        await asyncio.gather(*(start(p) for p in team))
        await a.expect("peers=3")
        x = float(a.latest(LOCAL)[1])
        a.send("invalidMove")
        await a.expect("action=invalidMove")
        await asyncio.sleep(.65)
        assert abs(float(a.latest(LOCAL)[1]) - x) < .15
        print("PASS bounded input burst")
        await invite(c, d)
        await accept(c, d)
        mark(c, d)
        await active(c, d)
        await a.expect("peers=1")
        x = float(a.latest(LOCAL)[1])
        mark(b)
        old = a.count(HP)
        previous = a.rev, a.gold
        # Hide the server answer but deliver the use itself. The next baseline
        # must include one debit even if the original UI never saw the ACK.
        a.link.mute_replies = True
        a.send("econ:HpPotion")
        await asyncio.sleep(5)
        a.link.mute_replies = False
        await a.expect("RECONNECT started", 3)
        await a.expect(f"WORLD_ENTER {VILLAGE} epoch=2", 12)
        await a.expect(f"LOCAL zone={VILLAGE}", 5)
        await a.snapshot(1)
        assert a.count(HP) == old - 1 and (a.rev, a.gold) == (previous[0] + 1, previous[1])
        assert abs(float(a.latest(LOCAL)[1]) - x) < .2
        assert "LEAVE " not in b.read() and "JOIN " not in b.read()
        assert "peers=1" in b.read()
        print("PASS no duplicate actor, HP potion, inventory or gold")
        if args.render_one:
            a.send("econ:Bag")
            await asyncio.sleep(2)
            a.send("idle")
            await asyncio.sleep(.3)
            a.send("econ:Bag")
            await asyncio.sleep(.4)
        await a.do("MpPotion")
        await a.quest("Accept", quest="Q9")
        expected = a.rev, a.gold, a.rows
        a.send("cut")
        await a.expect(f"WORLD_ENTER {VILLAGE} epoch=3", 13)
        await a.snapshot(3)
        assert (a.rev, a.gold, a.rows) == expected
        await a.quest("Accept", quest="Q9", change=False)
        print("PASS second rotation, potion sequence, Q9 replay")
        await reconnect(a, VILLAGE, 4)
        await a.snapshot(4)
        assert (a.rev, a.gold, a.rows) == expected
        await reconnect(a, VILLAGE, 5, seconds=13.5)
        await a.snapshot(4)
        assert (a.rev, a.gold, a.rows) == expected
        await cut(d)
        await c.expect("DUEL phase=Result .*outcome=FORFEIT won=True payout=1800 fee=200", 12)
        await home(c, 15800, 200)
        await c.snapshot()
        assert c.gold == 15800
        await close_players([d])
        other = make("Lost", 3, previous=d)
        await start(other)
        assert other.gold == 14000
        print("PASS active duel forfeit, no grace, total gold", c.gold + other.gold)
        await close_players([a])
        dead = await asyncio.to_thread(make, "Dead", 0, FARM, 0)
        await start(dead, FARM)
        await dead.expect("DEAD .*scrolls=2")
        await capture(dead, "down")
        await reconnect(dead, FARM, 2)
        await dead.expect("DEAD .*scrolls=2")
        await dead.expect("VITALS hp=0 ")
        await dead.do("HpPotion", False)
        dead.send("revive")
        await dead.expect("VITALS hp=181 mp=80 ")
        await dead.snapshot(1)
        assert dead.count(SCROLL) == 1
        dead.send("idle")
        await asyncio.sleep(.5)
        dead.send("revive")
        await asyncio.sleep(.5)
        await reconnect(dead, FARM, 3)
        await dead.snapshot(1)
        assert dead.count(SCROLL) == 1
        print("PASS dead resume, blocked potion, one scroll and 50% HP/MP")
        await close_players([dead])
        weak = await asyncio.to_thread(make, "Weak", 0, FARM, 1)
        await start(weak, FARM)
        # A single hit is lethal. Interrupt in the aggro lane while still alive,
        # before either side has to complete an attack.
        weak.send("right")
        await weak.expect(r"LOCAL zone=mock_suonghoa .* x=(8|9)\.", 8)
        assert "VITALS hp=0 " not in weak.read()
        await cut(weak, 21)
        assert "WORLD_ENTER" not in weak.read()
        await close_players([weak])
        again = make("Again", 0, previous=weak)
        await start(again, FARM)
        await again.expect("DEAD .*scrolls=2", 6)
        await again.expect("VITALS hp=0 ")
        assert abs(float(again.latest(LOCAL)[1]) - 3) < .3
        again.send("village")
        await again.expect("WORLD_ENTER " + VILLAGE)
        await again.expect("VITALS hp=361 mp=159 ")
        await again.snapshot()
        assert again.count(SCROLL) == 2
        print("PASS grace expiry, persisted death at SafeAnchor, free village return")
    finally:
        await close_players(team)


def prepare_drop(args):
    # Dedicated loads unclaimed piles on boot. Use only a disposable world.
    now = datetime.now(timezone.utc)
    uid = str(uuid4())
    row = dict(itemInstanceId=uid, deathId=str(uuid4()), mapId=VILLAGE, ownerCharacterId=None,
               payloadJson=json.dumps(dict(templateId=HP, quantity=2, position=dict(x=44.31, y=5.25),
                                           rarity=0, binding=0)),
               protectUntilUtc=now.isoformat(), expiresAtUtc=(now + timedelta(minutes=30)).isoformat())
    assert internal("loot/spawn-batch", drops=[row])["inserted"] == 1
    args.logs.mkdir(parents=True)
    (args.logs / "drop.txt").write_text(uid)


async def lost_replies(args):
    uid = (args.logs / "drop.txt").read_text().strip()
    team = []
    try:
        for i in range(4):
            label = "Money" + str(i)
            actor = seed(label, i % 2, VILLAGE, 44.31, 5.25, 17, 8, cls=1, skills=[0, 1, 2, 3])
            p = Traveler(args, label, i % 2, actor)
            rebindable(p.link)
            team.append(p)
        a, b, c, d = team
        await asyncio.gather(*(p.start() for p in team))
        await asyncio.gather(*(p.snapshot() for p in team))
        await a.expect("DROP id=" + uid)
        await a.quest("Accept", quest="Q9")
        await b.quest("Accept", quest="Q9")
        await invite(a, b)
        await accept(a, b)
        mark(a, b)
        await a.walk("mock_luanvodai", 9.5, jump=False)
        await active(a, b)
        for i in range(60):
            await cast(a, 1, i)
            await asyncio.sleep(.77)
            if "phase=Result" in a.read():
                break
        await a.expect("phase=Result .*outcome=WIN won=True payout=1800")
        await asyncio.gather(home(a, 15800, 200), home(b, 14000, 0))
        await b.snapshot(1)
        await a.walk(VILLAGE, 44.31)
        hp = c.count(HP) + d.count(HP)
        before = c.rev + d.rev
        for p in (a, c, d):
            p.link.mute_replies = True
        a.send("econ:Quest:TurnIn:0:0:Q9")
        for p in (c, d):
            p.send("econ:Pickup:" + uid)
        await asyncio.sleep(5)
        for p in (a, c, d):
            p.link.mute_replies = False
        for p in (a, c, d):
            await p.expect("RECONNECT started", 5)
            await p.expect("WORLD_ENTER " + VILLAGE, 10)
            await p.snapshot(2 if p == a else 1)
        assert [p.gold for p in team] == [16000, 14000, 15000, 15000]
        assert c.count(HP) + d.count(HP) == hp + 2 and c.rev + d.rev == before + 1
        persisted = [(p.gold, p.rev, p.rows) for p in team]
        await a.quest("TurnIn", quest="Q9", change=False)
        for p in (c, d):
            await p.do("Pickup:" + uid, False)
        assert persisted == [(p.gold, p.rev, p.rows) for p in team]
        for p in team:
            print("PASS recovered", p.cid, p.gold, p.rev)
        print("PASS Q9 and contested pickup after losing all three replies and resubmitting")
    finally:
        await close_players(team)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    parser.add_argument("--render-one", action="store_true")
    parser.add_argument("--case", choices=["recovery", "prepare", "transactions", "short"], default="recovery")
    args = parser.parse_args()
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    if args.case == "prepare":
        prepare_drop(args)
    elif args.case == "transactions":
        asyncio.run(lost_replies(args))
    elif args.case == "short":
        asyncio.run(short_outages(args))
    else:
        asyncio.run(exercise(args))
