"""ONL-06. Use disposable loopback services only. Prepare before Dedicated boots."""
import argparse
import asyncio
from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import re
import uuid
from types import SimpleNamespace

from check_online_players import Player, api

HP = "pot_hp_1"
MP = "pot_mp_1"
ARMOR = ("arm_1_hac_giap", "arm_2_xich_diem", "arm_3_kim_long")
STONE = "mat_huyen_tinh_thach"
FOOD = "food_1_mach_huong_binh"


def internal(route, **data):
    result = api.post("/internal/v1/" + route, data, internal=True)
    assert "code" not in result, result.get("code")
    return result


def legacy_items():
    # Explicit disposable ONL-10 save. New player registration always starts empty.
    return [dict(id=0, location=location, slot=slot, templateId=template, rarity=0,
                 enhancement=0, quantity=quantity, binding=binding)
            for location, slot, template, quantity, binding in (
                (2, 0, "wpn_khuyet_nhan_kiem", 1, 1), (0, 0, HP, 5, 0),
                (0, 1, MP, 5, 0), (0, 2, "food_1_mach_huong_binh", 5, 0))]


def provision(label, head, x, y):
    account, cid, token = api.create(head)
    ticket = api.post(f"/api/v1/characters/{cid}/ticket", {}, bearer=token)
    actor = internal("leases/claim", serverInstanceId="fixture", characterId=cid, ticketId=ticket["ticketId"])
    ref = dict(characterId=cid, sessionGeneration=actor["sessionGeneration"])
    items = legacy_items()
    for slot, (template, level, quantity) in enumerate(zip((*ARMOR, STONE), [3, 0, 7, 0], [1, 1, 1, 10000]), 3):
        items.append(dict(id=0, location=0, slot=slot, templateId=template, rarity=0,
                          enhancement=level, quantity=quantity, binding=0))
    if label == "Full":
        for location, first, stop in [(0, 7, 60), (1, 0, 40)]:
            for slot in range(first, stop):
                items.append(dict(id=0, location=location, slot=slot, templateId=ARMOR[0],
                                  rarity=0, enhancement=0, quantity=1, binding=0))
    internal("economy/commit", **ref, commandId=str(uuid.uuid4()), expectedRevision=actor["character"]["revision"],
             gold=1000000, level=20, items=items, mpTutorialArmed=True)
    cp = dict(**ref, checkpointSeq=1, mapId="mock_vankhe", hp=12, mp=5, safeX=x, safeY=y)
    assert internal("leases/release", **ref, serverInstanceId="fixture", finalCheckpoint=cp)["ok"]
    return dict(name=label, credentials=[account, cid, None])


def prepare(path):
    path.mkdir(mode=0o700, parents=True)
    accounts = [provision(name, i % 2, x, y) for i, (name, x, y) in enumerate([
        ("An", 32.25, 6.75), ("Bao", 32.25, 6.75), ("Kho", 23.0625, 7.5),
        ("Ren", 11.375, 6.75), ("Shop", 57.5625, 6.75), ("Full", 23.0625, 7.5)])]
    now = datetime.now(timezone.utc)
    drops = []
    for x, lock in [(32.25, -5), (32.25, -5), (32.25, 1200), (55, -5), (23.0625, -5), (23.0625, -5)]:
        data = dict(templateId=HP, quantity=2, position=dict(x=x, y=7.5 if x == 23.0625 else 6.75),
                    rarity=0, binding=0)
        if len(drops) == 4:
            data.update(templateId=ARMOR[2], quantity=1)
        drops.append(dict(itemInstanceId=str(uuid.uuid4()), deathId=str(uuid.uuid4()), mapId="mock_vankhe",
                          ownerCharacterId=accounts[0]["credentials"][1], payloadJson=json.dumps(data),
                          protectUntilUtc=(now + timedelta(seconds=lock)).isoformat(),
                          expiresAtUtc=(now + timedelta(minutes=30)).isoformat()))
    assert internal("loot/spawn-batch", drops=drops)["inserted"] == len(drops)
    (path / "fixture.json").write_text(json.dumps([accounts, [d["itemInstanceId"] for d in drops]]))
    print("Prepared fresh characters", [a["credentials"][1] for a in accounts])


class Avatar(Player):
    async def snapshot(self, request=0):
        match = await self.expect(r"INVENTORY revision=(\d+) gold=(\d+) pending=False request=" +
                                  str(request) + r" slots=(\S*) notice=([^\n]*)")
        self.rev, self.gold = map(int, match.group(1, 2))
        self.rows = {}
        for row in filter(None, match[3].split(",")):
            place, slot, uid, name, count, level, binding = row.split(":")
            assert uid not in self.rows and int(uid) > 0
            self.rows[uid] = (name, int(count), int(level), int(place), int(slot), int(binding))
        self.request = request
        return match[4].strip()

    def find(self, name, place=0):
        return next(k for k, r in self.rows.items() if r[0] == name and r[3] == place)

    def count(self, name, place=0):
        return sum(r[1] for r in self.rows.values() if r[0] == name and r[3] == place)

    async def do(self, action, change=True):
        before = self.rev
        self.send(f"econ:{action}:{':' * 6}{self.request}")
        msg = await self.snapshot(self.request + 1)
        assert self.rev == before + int(change), (self.name, action, msg, self.rev, before)
        return msg


async def race(a, b, drops):
    assert "lượt" in await b.do("Pickup:" + drops[2], False)
    assert "gần" in await a.do("Pickup:" + drops[3], False)
    for i, drop in enumerate(drops[:2]):
        if i:
            for p in (a, b):
                p.link.delay, p.link.loss = .075, .05
        total = a.count(HP) + b.count(HP)
        rev = a.rev + b.rev
        for p in (a, b):
            p.send("econ:Pickup:" + drop)
        await asyncio.gather(*(p.snapshot(p.request + 1) for p in (a, b)))
        await asyncio.gather(*(p.expect(f"DROP id={drop} .*removed=True") for p in (a, b)))
        if i:
            assert a.link.dropped + b.link.dropped > 0
        assert a.count(HP) + b.count(HP) == total + 2 and a.rev + b.rev == rev + 1
        print("PASS contested drop", drop, "combined HP", total + 2, "packets lost", a.link.dropped + b.link.dropped)
    for p in (a, b):
        p.link.delay = p.link.loss = 0
    b.send("inspect")
    await b.expect(f"INSPECT id={a.cid} .*gear=1")
    await asyncio.sleep(.2)
    armor = a.find(ARMOR[0])
    await a.do("Equip:" + armor)
    await b.expect(f"GEAR id={a.cid} outfit=1")
    await b.expect(f"INSPECT id={a.cid} .*gear=2")
    await a.do("Unequip:" + armor)
    await b.expect(f"GEAR id={a.cid} outfit=0")
    await a.do("Equip:" + armor)
    assert a.find(ARMOR[0], 2) == armor
    print("PASS equipment identity, live appearance and inspect")
    old = a.count(HP)
    await a.do("Split:" + a.find(HP) + ":2")
    assert a.count(HP) == old and sum(r[0] == HP for r in a.rows.values()) == 2
    await a.do("Sort")
    assert a.count(HP) == old and sum(r[0] == HP for r in a.rows.values()) == 1
    await a.do("Deposit:" + a.find(HP), False)
    await a.do("HpPotion")
    await a.do("HpPotion", False)
    await a.do("MpPotion")
    await a.do("Food")
    assert a.count(HP) == old - 1 and a.count(FOOD) == a.count(MP) == 4
    if not a.args.headless:
        b.send("econ:Capture")
        await asyncio.sleep(.6)
    a.send("econ:Bag")
    await asyncio.sleep(.6)
    if not a.args.headless:
        a.send("econ:Capture")
    await asyncio.sleep(1)
    assert "Exception:" not in a.read()
    print("PASS split/merge, NPC distance, HP/MP, cooldown, food and inventory panel")


async def expect_restored(p):
    match = await p.expect(r"VITALS hp=(\d+) mp=(\d+) .*maxHp=\1 maxMp=\2\b")
    assert int(match[1]) > 12 and int(match[2]) > 5


async def shops(p, index):
    if index == 2:
        await p.expect(r"VITALS hp=12 mp=5 ")
        before = p.gold, p.rows
        for _ in range(2):
            assert "Mộc An" in await p.do("Rest", change=False)
            await expect_restored(p)
            assert (p.gold, p.rows) == before
        print("PASS rest at Mộc An twice, full vitals, unchanged inventory and gold")
        await p.do("Deposit:" + p.find(HP) + ":2")
        assert p.count(HP, 1) == 2 and p.count(HP) == 3
        await p.do("Withdraw:" + p.find(HP, 1) + ":2")
        assert p.count(HP, 1) == 0 and p.count(HP) == 5
        print("PASS storage, partial deposit and withdraw")
    elif index == 3:
        # Standing by the forge cannot substitute Bách Luyện for Mộc An.
        before = p.gold, p.rows
        assert "2 m" in await p.do("Rest:0:1:0::2", change=False)
        await p.expect(r"VITALS hp=12 mp=5 ")
        assert (p.gold, p.rows) == before
        print("PASS rest rejected out of range")
        src, dst, high = [p.find(x) for x in ARMOR]
        await p.do(f"Transfer:{src}:1:{high}", False)
        for item, level, cost, stones in [(src, 4, 550, 3), (high, 8, 3200, 14)]:
            for n in range(100):
                gold, qty = p.gold, p.count(STONE)
                await p.do("Enhance:" + item)
                assert p.gold == gold - cost and p.count(STONE) == qty - stones
                if p.rows[item][2] == level:
                    break
            assert p.rows[item][2] == level
            await p.do("Enhance:" + item, False)
            print("PASS enhancement and cap", level, "attempts", n + 1)
        gold, qty = p.gold, p.count(STONE)
        await p.do(f"Transfer:{src}:1:{dst}")
        assert src not in p.rows and p.rows[dst][2] == 4 and p.gold == gold - 500 and p.count(STONE) == qty - 2
        await p.do("Equip:" + high)
        assert p.find(ARMOR[2], 2) == high
        print("PASS transfer consumes only source, equipped +8")
    else:
        gold = p.gold
        await p.do(f"Buy:0:2:0:{HP}:1")
        assert p.count(HP) == 7 and p.gold == gold - 160
        await p.do(f"Sell:{p.find(HP)}:1:0::1")
        assert p.count(HP) == 6 and p.gold > gold - 160
        await p.do("Discard:" + p.find(ARMOR[1]))
        assert p.count(ARMOR[1]) == 0
        print("PASS buy, sell, discard")


async def exercise(args):
    fixtures, drops = json.loads((args.logs / "fixture.json").read_text())
    clients = []
    saved = args.logs / "expected.json"
    if (args.logs / (args.phase + "0.log")).exists():
        raise FileExistsError("Use a fresh fixture directory for each run")
    expect = json.loads(saved.read_text()) if args.phase == "verify" else {}
    try:
        for i, fixture in enumerate(fixtures):
            p = Avatar(args, args.phase + str(i), 0, SimpleNamespace(**fixture))
            clients.append(p)
            await p.start()
            await p.snapshot()
            if args.phase == "verify":
                assert [p.rev, p.gold, {k: list(r) for k, r in p.rows.items()}] == expect[str(p.cid)]
                assert not any(d in p.read() for d in drops[:2])
                if i == 2:
                    await expect_restored(p)
                    print("PASS full HP/MP after logout and restart")
                print("PASS persisted state", p.cid, p.rev)
            elif i == 1:
                await race(*clients, drops)
            elif i == 5:
                assert len(p.rows) == 101
                before = p.rows
                await p.do("Split:" + p.find(HP), False)
                await p.do("Deposit:" + p.find(HP), False)
                await p.do("Pickup:" + drops[4], False)
                assert p.rows == before
                await p.do("Pickup:" + drops[5])
                assert p.count(HP) == 7 and len(p.rows) == 101
                print("PASS full bag, full storage, compatible merge with no free slots")
            elif i > 1:
                await shops(p, i)
            if i == 0:
                continue
            for player in clients:
                expect[str(player.cid)] = [player.rev, player.gold, player.rows]
                await player.quit()
            clients.clear()
        if args.phase != "verify":
            saved.write_text(json.dumps(expect))
    finally:
        for p in clients:
            if p.proc and p.proc.poll() is None:
                p.proc.terminate()
                p.proc.wait(timeout=15)
            if hasattr(p.link, "transport"):
                p.link.transport.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("phase", choices=["prepare", "run", "verify"])
    parser.add_argument("client", type=Path)
    parser.add_argument("logs", type=Path)
    parser.add_argument("--game-port", type=int, required=True)
    parser.add_argument("--headless", action="store_true")
    options = parser.parse_args()
    api.API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    if options.phase == "prepare":
        prepare(options.logs)
    else:
        asyncio.run(exercise(options))
