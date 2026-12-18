"""Test automatic pickup in a disposable loopback world. Prepare before Dedicated starts."""

import asyncio
import json
import os
import re
import uuid
from datetime import datetime, timedelta, timezone
from types import SimpleNamespace

from check_online_economy import ARMOR, internal
from check_online_quest_saves import seed
from check_online_quests import Traveler, api, close_players, parser_for_quests

ZONE = "mock_suonghoa"
HERB = "q_nam_suong"
# The mushrooms can roll tier-I potions. Use a distinct item to measure exactly
# one pickup across the subsequent kill without depending on that random roll.
POTION = "pot_hp_3"


def prepare(path):
    path.mkdir(mode=0o700, parents=True)
    owner = seed("Owner", 0, ZONE, 3.375, 4.5, 3, 3,
                 ("Q4", 2, 2, {"version": 2, "dryKills": 4}))
    other = seed("Other", 1, ZONE, 3.375, 4.5, 3, 3, full=True)
    now = datetime.now(timezone.utc)
    drops = []
    # Publicly available, but each Client may only automate its own items.
    for actor, template, x in [(owner, POTION, 3.375), (other, ARMOR[1], 3.375),
                               (owner, POTION, 6.45), (owner, POTION, 24)]:
        data = dict(templateId=template, quantity=1, position=dict(x=x, y=4.5), rarity=0, binding=0)
        drops.append(dict(itemInstanceId=str(uuid.uuid4()), deathId=str(uuid.uuid4()), mapId=ZONE,
                          ownerCharacterId=actor.credentials[1], payloadJson=json.dumps(data),
                          protectUntilUtc=(now - timedelta(seconds=1)).isoformat(),
                          expiresAtUtc=(now + timedelta(minutes=30)).isoformat()))
    assert internal("loot/spawn-batch", drops=drops)["inserted"] == len(drops)
    (path / "fixture.json").write_text(json.dumps(
        [vars(owner), vars(other), [d["itemInstanceId"] for d in drops]]))
    print("Prepared hunt drops at the safe entrance")


async def exercise(args):
    owner, other, (potion, armor, nearby, far) = json.loads((args.logs / "fixture.json").read_text())
    clients = []

    async def enter(label, profile):
        p = Traveler(args, label, 0, SimpleNamespace(**profile))
        clients.append(p)
        await p.start(ZONE)
        await p.snapshot()
        return p

    try:
        a, b = await asyncio.gather(enter("Owner", owner), enter("Other", other))
        for p in (a, b):
            await p.expect(r"LOCAL .* x=3\.000 y=4\.51\d peers=1")
            for key, recipient in [(potion, a), (armor, b), (nearby, a), (far, a)]:
                await p.expect(f"DROP id={key} .*removed=False .*owned={p is recipient}")
            assert "HUNT_PICKUP" not in p.read()
        potions, full = a.count(POTION), b.rows
        b.send("auto:0:0:-1")
        await b.expect(f"HUNT_PICKUP id={armor} request=1")
        assert "đầy" in await b.snapshot(1)
        await b.expect("HUNT_MOVE ")
        for window in ("Gear", "Quest"):
            b.send("econ:Window:" + window)
            await b.expect(f"HUNT_WINDOW tab={window} open=True hunting=True")
            await b.expect("HUNT_MOVE ")
        b.send("stop")
        print("PASS hunt continues with the inventory and quest journal open")
        assert b.rows == full
        assert re.findall(r"HUNT_PICKUP id=(\S+)", b.log.read_text()) == [armor]
        print("PASS full bag rejected once, hunt continued, public potion left alone")
        a.link.delay, a.link.loss = .05, .02
        a.send("auto:0:0:-1")
        await a.expect(f"HUNT_PICKUP id={potion} request=1")
        await a.snapshot(1)
        assert a.count(POTION) == potions + 1
        await a.expect(f"HUNT_APPROACH id={nearby} ")
        a.send("jump")
        await a.expect(r"LOCAL .* y=[678]\.\d+ .*action=jump")
        await b.expect(f"DROP id={potion} .*removed=True")
        await asyncio.sleep(1.3)
        assert "HUNT_PICKUP" not in a.read() and "HUNT_MOVE" not in a.read()
        print("PASS manual jump cancelled the loot walk")
        a.send("auto:0:0:-1")
        claim = await a.expect(rf"HUNT_PICKUP id={nearby} request=2 distance=([.\d]+)")
        assert float(claim[1]) <= 1.5
        await a.snapshot(2)
        assert a.count(POTION) == potions + 2
        await a.expect("HUNT_MOVE ")
        assert re.findall(r"HUNT_PICKUP id=(\S+)", a.read().split("HUNT_MOVE ")[0]) == [nearby]
        print("PASS owner walked into confirmed pickup range, no distant or foreign claim")
        await a.expect(rf"HUNT_PICKUP id=quest-\w+ request=\d+", 35)
        await a.expect("QUEST id=Q4 state=2 group=2 count=1")
        a.send("stop")
        await asyncio.sleep(.5)
        log = a.log.read_text()
        keys = re.findall(r"HUNT_PICKUP id=(\S+)", log)
        assert len(keys) == len(set(keys)) and armor not in keys and far not in keys
        assert "template=" + HERB not in b.log.read_text()
        await asyncio.gather(a.quit(), b.quit())
        again = await enter("Return", owner)
        assert again.count(HERB) == 1 and again.count(POTION) == potions + 2
        await again.expect("QUEST id=Q4 state=2 group=2 count=1")
        print("PASS private quest item, exact progress and inventory after relogin")
    finally:
        await close_players(clients)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    parser.add_argument("phase", choices=["prepare", "run"])
    options = parser.parse_args()
    api.API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    if options.phase == "prepare":
        prepare(options.logs)
    else:
        asyncio.run(exercise(options))
