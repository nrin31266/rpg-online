"""ONL-07 isolated checkpoints. These tests use synthetic saves on disposable local services."""

import asyncio
import json
import os
import re
import uuid
from types import SimpleNamespace

from check_online_economy import internal, legacy_items
from check_online_quests import (
    LOCAL,
    SCHOOL,
    VILLAGE,
    WRAP,
    Traveler,
    api,
    close_players,
    parser_for_quests,
)


def seed(label, head, zone, x, y, level, done, active=None, full=False, cls=0, extras=(), skills=None, hp=100,
         *, equipment=(), attributes=None, legacy=True):
    account, cid, token = api.create(head)
    ticket = api.post(f"/api/v1/characters/{cid}/ticket", {}, bearer=token)
    actor = internal("leases/claim", serverInstanceId="fixture", characterId=cid, ticketId=ticket["ticketId"])
    ref = {"characterId": cid, "sessionGeneration": actor["sessionGeneration"]}
    items = legacy_items() if legacy else []

    def add(template, quantity=1, binding=0):
        items.append(
            {
                "id": 0,
                "location": 0,
                "slot": sum(item["location"] == 0 for item in items),
                "templateId": template,
                "rarity": 0,
                "enhancement": 0,
                "quantity": quantity,
                "binding": binding,
            }
        )

    for row in extras:
        add(*row)
    if full:
        for _ in range(sum(i["location"] == 0 for i in items), 60):
            add("arm_2_xich_diem")
    q = [
        {"questId": "Q" + str(i), "state": 4, "activeGroup": 0, "stateJson": "{}"}
        for i in range(1, done + 1)
        if i != 9
    ]
    if active:
        q.append(
            {
                "questId": active[0],
                "state": active[1],
                "activeGroup": active[2],
                "stateJson": json.dumps(active[3]),
            }
        )
    attrs = (
        {"str": 5, "vit": 5, "intl": 5, "agi": 0, "unspent": (level - 1) * 5 - 15}
        if level >= 4
        else {"str": 0, "vit": 0, "intl": 0, "agi": 0, "unspent": (level - 1) * 5}
    )
    if cls:
        next(i for i in items if i["location"] == 2).update(
            id=0, templateId="wpn_kiem_1_bach_hac" if cls == 1 else "wpn_cung_1_linh_vu", binding=0
        )
    if equipment:
        items = [item for item in items if item["location"] != 2]
        for slot, (template, enhancement, rarity) in enumerate(equipment):
            add(template)
            items[-1].update(location=2, slot=slot, enhancement=enhancement, rarity=rarity)
    internal(
        "economy/commit",
        **ref,
        commandId=str(uuid.uuid4()),
        expectedRevision=actor["character"]["revision"],
        items=items,
        gold=15000 if legacy else 0, level=level,
        quests=q,
        attributes=attributes or attrs,
        classId=cls,
        classChosenLevel=5 if cls else None,
        skillIds=skills or ([0, 1 if cls == 1 else 4] if cls else [0]),
        resetUsed=bool(cls),
    )
    cp = dict(**ref, checkpointSeq=1, mapId=zone, hp=hp, mp=50, safeX=x, safeY=y)
    assert internal("leases/release", **ref, serverInstanceId="fixture", finalCheckpoint=cp)["ok"]
    return SimpleNamespace(name=label, credentials=[account, cid, None])


async def exercise(args):
    clients = []

    async def enter(f, zone, tag=""):
        p = Traveler(args, tag + f.name, 0, f)
        clients.append(p)
        await p.start(zone)
        await p.snapshot()
        return p

    async def classes():
        ar = [seed("Thu" + str(i), i, SCHOOL, 50.4, 9.35, level, 5) for i, level in enumerate([5, 9])]
        for index, f in enumerate(ar):
            p = await enter(f, SCHOOL)
            await p.quest("Accept", quest="Q6")
            await p.quest("Choose", index + 1, change=False)
            if index == 0:
                await p.quest("Talk", 4)
            await p.walk(SCHOOL, 55.75, jump=False)
            await p.quest("Talk", 5)
            await p.walk(SCHOOL, 50.4, jump=False)
            if index:
                await p.quest("Talk", 4)
            await p.do("Unequip:" + p.find("wpn_khuyet_nhan_kiem", 2))
            if index:
                await p.walk(SCHOOL, 55.75, jump=False)
            await p.quest("Choose", index + 1)
            await p.expect("points=" + str(20 if not index else 40))
            await p.quest("Choose", index + 1, change=False)
            weapon = ["wpn_kiem_1_bach_hac", "wpn_cung_1_linh_vu"][index]
            book = p.find(["man_thanh_phong_kiem_pho", "man_linh_vu_cung_pho"][index])
            await p.do("Equip:" + p.find(weapon))
            await p.quest("Learn", item=book)
            await p.quest("Learn", item=book, change=False)
            assert book not in p.rows
            for bad in (0, -1, 2**32 + 1, 99):
                await p.quest("AllocateMany", 1, item=bad, change=False)
            await p.quest("AllocateMany", 1, item=3)
            await p.quest("Allocate", 0)
            await p.expect("QUEST id=Q6 state=2 group=6")
            await p.do("MpPotion")
            await p.screen("class" + str(index))
            print("PASS Q6", p.cid, index + 1, p.rev)
        await asyncio.gather(*(p.quit() for p in clients if p.proc.poll() is None))
        for i, f in enumerate(ar):
            p = await enter(f, SCHOOL, "return")
            await p.expect("QUEST id=Q6 state=2 group=6 .*points=" + str(16 if not i else 36))
            await p.expect("skills=" + str(2 if not i else 16))
            await p.quit()
            print("PASS class reload", p.cid)

    async def full():
        f = seed("Day", 1, SCHOOL, 12.375, 8.25, 2, 1, ("Q2", 2, 0, {}), True)
        p = await enter(f, SCHOOL)
        await p.quest("Rack")
        handle = (await p.expect(r"DROP id=(quest-\w+) template=q_vai_boc_chuoi removed=False"))[1]
        assert "Túi đầy" in await p.do("Pickup:" + handle, False)
        assert not p.count(WRAP)
        await p.quit()
        p = await enter(f, SCHOOL, "new")
        new = (await p.expect(r"DROP id=(quest-\w+) template=q_vai_boc_chuoi removed=False"))[1]
        assert new != handle
        await p.do("Pickup:" + handle, False)
        await p.do("Discard:" + p.find("arm_2_xich_diem"))
        await p.do("Pickup:" + new)
        assert p.count(WRAP) == 1
        await p.quit()
        print("PASS full-bag, relogin, retired handle, recover 1", p.cid)

    async def rare():
        # Isolated QA character. The Linh Biến spawn and its death use the normal server path.
        zone = "mock_trucanhlam"
        f = seed("Linh", 0, zone, 105, 9.75, 11, 7, cls=2, hp=800,
                 equipment=[("wpn_cung_2_pha_van", 8, 3), ("arm_2_xich_diem", 8, 3)])
        p = await enter(f, zone)
        p.assert_journey(0)
        p.send("auto:1:4:-1")
        await p.expect(r"JOURNEY .*points=100 normal=0 linh=1 ", 50)
        p.send("stop")
        p.assert_journey(100, linh=1)
        assert re.search(r"MOB .*hp=0 .*linh=True", p.log.read_text())
        await p.quit()
        print("PASS Linh Bien kill credited once, separate from normal kills", p.cid)

    async def extras():
        seven = seed("Nhan", 0, VILLAGE, 11.375, 6.75, 7, 6, cls=1)
        p = await enter(seven, VILLAGE)
        await p.quest("Accept", quest="Q7")
        ring = p.find("ring_1_thanh_phong")
        await p.do("Discard:" + ring, False)
        await p.do("Enhance:" + ring)
        await p.do("Equip:" + ring)
        await p.expect("QUEST id=Q7 state=3")
        await p.quest("TurnIn", quest="Q7")
        await p.quest("TurnIn", quest="Q7", change=False)
        assert p.find("ring_1_thanh_phong", 2) == ring
        p.assert_journey(450, quests=1, chapters=1)
        assert re.findall(r"VITALS .*journey=(\d+) ", p.log.read_text())[-1] == "450"
        await p.quit()
        print("PASS Q7 bound ring enhancement, repeat turn-in holds Journey at 450", p.cid)
        for cls in (1, 2):
            f = seed("Cap" + str(cls), cls - 1, VILLAGE, 11.375, 6.75, 15, 10,
                     ("Q11", 3, 5, {"version": 2, "seals": 7}), cls=cls)
            p = await enter(f, VILLAGE)
            before_gold = p.gold
            await p.quest("TurnIn", quest="Q11")
            await p.quest("TurnIn", quest="Q11", change=False)
            p.assert_journey(450, quests=1, chapters=1)
            assert p.gold == before_gold
            assert re.findall(r"VITALS .*journey=(\d+) ", p.log.read_text())[-1] == "450"
            assert p.count("pot_hp_3") == 6 and p.count("pot_mp_3") == 4
            await p.expect(r"VITALS .*level=15 exp=3000 ")
            await p.walk(VILLAGE, 31.12)
            await p.quest("Accept", quest="Q12", change=False)
            await p.quest("DevLevel")
            await p.expect(r"VITALS .*level=16 exp=0 ")
            await p.quest("DevLevel")
            await p.quest("DevGold")
            await p.quest("DevGold")
            before_gold += 20000
            assert p.gold == before_gold
            await p.quest("Accept", quest="Q12")
            await p.quest("Accept", quest="Q12", change=False)
            book = p.find("man_thien_cuong_kiem_quyet" if cls == 1 else "man_huyen_bang_tien_quyet")
            await p.quest("Learn", item=book)
            await p.quest("Learn", item=book, change=False)
            await p.quit()
            p = await enter(f, VILLAGE, "again")
            await p.expect("QUEST id=Q12 state=2 group=1")
            await p.expect("JOURNAL .* Q11=Completed")
            await p.expect(r"VITALS .*level=17 .*journey=450 ")
            p.assert_journey(0)
            assert p.gold == before_gold
            assert p.count("pot_hp_3") == 6 and p.count("pot_mp_3") == 4
            assert "event=QuestComplete" not in p.log.read_text()
            await p.expect("skills=" + str(10 if cls == 1 else 80))
            assert p.count("wpn_kiem_3_huyen_diem" if cls == 1 else "wpn_cung_3_tru_ta") == 1
            await p.quit()
            print("PASS Q11 -> Q12 kit once, S3 without S2, Journey 450 and DEV gold retained after relogin", p.cid, cls)
        f = seed("TuyChon", 1, VILLAGE, 44.3125, 5.25, 13, 8, cls=2)
        p = await enter(f, VILLAGE)
        await p.quest("Accept", quest="Q9")
        await p.quest("Accept", quest="Q10")
        await p.quest("TurnIn", quest="Q9", change=False)
        await p.quest("TurnIn", quest="Q10", change=False)
        await p.quit()
        print("PASS Q9 optional alongside Q10", p.cid)

    async def seals():
        f = seed("Gate", 0, VILLAGE, 31.125, 6.75, 17, 10, cls=1)
        p = await enter(f, VILLAGE)
        await p.quest("Accept", quest="Q12", change=False)
        await p.walk(VILLAGE, 11.375)
        await p.quest("Accept", quest="Q11")
        await p.quest("PlaceSeal", quest="Q11", change=False)
        await p.quit()
        material = "q_nguyen_lieu_co_an"
        shards = [f"q_manh_tran_an_{i}" for i in range(1, 4)]
        f = seed("Forge", 1, VILLAGE, 31.125, 6.75, 15, 10, ("Q11", 2, 1, {"version": 2}),
                 cls=2, extras=[(material, 6, 1)])
        p = await enter(f, VILLAGE)
        await p.quest("Talk", 0)
        assert p.count(material) == 6
        await p.walk(VILLAGE, 11.375)
        await p.quest("Talk", 2)
        await p.quest("Talk", 2, change=False)
        assert not p.count(material) and all(p.count(s) == 1 for s in shards)
        await p.quit()
        await placements()

    async def placements():
        from check_online_demo import GEAR
        shards = [f"q_manh_tran_an_{i}" for i in range(1, 4)]
        for slot, zone, x, y, mask, group in [
            (2, "mock_xichnhamcoc", 181.5, 11.25, 0, 3),
            (0, "mock_trucanhlam", 105, 9.75, 4, 4),
            (1, "mock_bachvannhai", 89.25, 22.5, 5, 5),
        ]:
            f = seed("Seal" + str(slot), 1, zone, x, y, 20, 10,
                     ("Q11", 2, group, {"version": 2, "seals": mask}), cls=2,
                     hp=4000, equipment=[(name, 8, 3) for name in GEAR],
                     attributes=dict(str=15, vit=75, intl=5, agi=0, unspent=0),
                     extras=[(s, 1, 1) for i, s in enumerate(shards) if not mask & (1 << i)])
            p = await enter(f, zone)
            # Combat zones always resume at the safe entrance.
            await p.quest("PlaceSeal", quest="Q11", change=False)
            # Climb one-way platforms instead of walking underneath the prop.
            for index, (waypoint, top) in enumerate({
                0: [(87.4, 4.5), (89.6, 6), (91.9, 7.5), (94.5, 9), (x, y)],
                1: [(51.75 + i * 4.5, 10.5 + i * 1.5) for i in range(8)] + [(x, y)],
                2: [(x, y)],
            }[slot]):
                if index:
                    p.send("jump")
                    await p.expect("action=jump")
                    await asyncio.sleep(.22)
                await p.walk(zone, waypoint)
                if float(p.latest(LOCAL)[2]) < top - .3:
                    p.send("jump")
                    await p.expect("action=jump")
                    await asyncio.sleep(1.15)
                    p.send("idle")
                    await p.expect("action=idle")
                assert float(p.latest(LOCAL)[2]) >= top - .3, (top, p.latest(LOCAL))
            await p.quest("PlaceSeal", quest="Q11")
            await p.quest("PlaceSeal", quest="Q11", change=False)
            assert p.count(shards[slot]) == 0
            await p.quit()
            p = await enter(f, zone, "again")
            await p.expect(f"QUEST id=Q11 state={3 if group == 5 else 2} group={min(5, group + 1)}")
            await p.expect("JOURNAL .* Q11=" + ("ReadyToTurnIn" if group == 5 else "InProgress"))
            await p.quest("PlaceSeal", quest="Q11", change=False)
            assert sum(p.count(s) for s in shards) == 5 - group
            await p.quit()
            print("PASS Q11 seal, relogin and replay", slot, p.cid)

    async def mushroom():
        zone = "mock_suonghoa"
        a = seed("Nam", 0, zone, 3, 4.5, 3, 3, ("Q4", 2, 2, {"count": 4}))
        b = seed("QuanSat", 1, zone, 3, 4.5, 3, 3)
        p = await enter(a, zone)
        other = await enter(b, zone)
        p.send("auto:0:0:-1")
        result = await p.expect(r"DROP id=(quest-\w+) template=arm_1_hac_giap removed=False", 25)
        second = await p.expect(r"DROP id=(quest-\w+) template=mat_nam_suong removed=False")
        p.send("stop")
        await asyncio.sleep(0.65)
        assert result[1] not in other.log.read_text() and second[1] not in other.log.read_text()
        await other.do("Pickup:" + second[1], False)
        # A kill delivers an unsolicited inventory revision before the next player request.
        p.mark = p.log.read_bytes().rfind(b"INVENTORY revision=")
        await p.snapshot()
        for key in [second[1], result[1]]:
            await p.do("Pickup:" + key)
            await p.do("Pickup:" + key, False)
        await p.do("Equip:" + p.find("arm_1_hac_giap"))
        await p.expect("QUEST id=Q4 state=2 group=4")
        print("PASS fifth kill private pair owner only", p.cid)
        await other.quit()
        await p.walk(zone, -1, transfer=VILLAGE)
        await p.walk(VILLAGE, 11.375)
        await p.do("Sell:" + p.find("mat_nam_suong") + ":1:0::2")
        await p.walk(VILLAGE, 57.56)
        await p.quest("TurnIn", quest="Q4")
        assert p.count("arm_1_hac_giap") + p.count("arm_1_hac_giap", 2) == 1
        await p.quit()
        print("PASS Q4 sold to smith, no extra armor", p.cid)

    async def progression():
        # Synthetic checkpoints isolate each quest. No legacy starter grant.
        sword = "wpn_khuyet_nhan_kiem"
        p = await enter(seed("KiemMoi", 0, VILLAGE, 11.375, 6.75, 3, 2, legacy=False), VILLAGE)
        assert not p.rows and not p.gold
        await p.quest("Accept", quest="Q3")
        await p.quest("Accept", quest="Q3", change=False)
        assert p.count(sword) == 1 and not p.gold
        await p.do("Equip:" + p.find(sword))
        assert p.count(sword, 2) == 1
        await p.quit()
        print("PASS only Q3 grants the novice sword", p.cid)

        herb, armor = "q_nam_suong", "arm_1_hac_giap"
        save = seed("NamMoi", 1, VILLAGE, 57.56, 6.75, 3, 3,
                    ("Q4", 3, 2, {"version": 2, "count": 5}), legacy=False, extras=[(herb, 5, 1)])
        p = await enter(save, VILLAGE)
        await p.quest("TurnIn", quest="Q4")
        await p.quest("TurnIn", quest="Q4", change=False)
        assert not p.count(herb) and p.count(armor) == 1 and p.gold == 50
        await p.quest("Accept", quest="Q5")
        await p.quest("Accept", quest="Q5", change=False)
        assert p.count(armor) == 1 and p.gold == 370
        expected = p.rows, p.gold, p.rev
        await p.quit()
        p = await enter(save, VILLAGE, "again")
        await p.quest("Accept", quest="Q5", change=False)
        assert (p.rows, p.gold, p.rev) == expected
        await p.do("Equip:" + p.find(armor))
        for template in ("pot_hp_1", "pot_mp_1"):
            await p.do(f"Buy:0:2:0:{template}:1")
            assert p.count(template) == 2
        await p.expect("QUEST id=Q5 state=2 group=3")
        assert p.gold == 50, p.gold
        await p.quit()
        print("PASS Q4 five materials → one armor + 50 gold, Q5 one 320 advance across relogin", p.cid)

        p = await enter(seed("LangMoi", 0, VILLAGE, 57.56, 6.75, 4, 4,
                            ("Q5", 3, 3, {"version": 2, "count": 8}), legacy=False), VILLAGE)
        await p.quest("TurnIn", quest="Q5")
        await p.quest("TurnIn", quest="Q5", change=False)
        assert p.gold == 80
        await p.quit()
        print("PASS Q5 one 80 gold reward", p.cid)

    async def village_checks():
        p = await enter(seed("Mua", 0, VILLAGE, 57.56, 6.75, 4, 4), VILLAGE)
        initial = p.gold
        await p.quest("Accept", quest="Q5")
        await p.quest("Accept", quest="Q5", change=False)
        assert p.gold == initial + 320
        await p.do("Equip:" + p.find("arm_1_hac_giap"))
        await p.do("Buy:0:2:0:pot_mp_1:1")
        await p.expect("MP 2/2")
        await p.do("Buy:0:2:0:pot_hp_1:1")
        await p.expect("QUEST id=Q5 state=2 group=3")
        await p.quit()
        print("PASS Q5 MP before HP", p.cid)
        p = await enter(seed("BuaAn", 1, VILLAGE, 57.56, 6.75, 3, 3), VILLAGE)
        await p.quest("Accept", quest="Q4")
        await p.expect("QUEST id=Q4 state=2 group=1")
        await p.do("Food")
        await p.expect("QUEST id=Q4 state=2 group=2")
        await p.quit()
        print("PASS Q4 food after buy", p.cid)
        p = await enter(seed("NhiemVu", 0, VILLAGE, 11.375, 6.75, 3, 2), VILLAGE)
        await p.quest("Accept", quest="Q3")
        await p.expect("QUEST id=Q3 state=2 group=1")
        assert p.count("wpn_khuyet_nhan_kiem") == 0 and p.count("wpn_khuyet_nhan_kiem", 2) == 1
        await p.quit()
        print("PASS Q3 retains only starter sword", p.cid)

    async def turn_in():
        for q, zone, x, y, level, prior, group, items in [
            ("Q10", VILLAGE, 44.3125, 5.25, 13, 8, 0, [("q_vat_chung_doat_mach", 3, 1)]),
            ("Q8", SCHOOL, 50.4, 9.35, 9, 7, 1, [("q_dau_troc_khi", 2, 1)]),
            ("Q12", VILLAGE, 31.125, 6.75, 17, 10, 2, []),
        ]:
            f = seed("TurnIn" + q, 0, zone, x, y, level, prior, (q, 3, group, {}), cls=1, extras=items)
            p = await enter(f, zone)
            await p.quest("TurnIn", quest=q)
            await p.quest("TurnIn", quest=q, change=False)
            if items:
                assert p.count(items[0][0]) == 0
            if q == "Q8":
                await p.expect("level=9 exp=1000 ")
                assert p.count("wpn_kiem_2_tran_ma") == p.count("man_phan_viem_kiem_pho") == 1
            if q == "Q10":
                await p.expect("level=13 exp=2000 ")
                await p.quest("Accept", quest="Q12", change=False)
            if q == "Q12":
                await p.expect("Đã hoàn tất chính tuyến")
                await p.quest("Allocate", 0)
            await p.quit()
            print("PASS turn-in and repeated turn-in", q, p.cid)

    try:
        for case in ([placements] if args.case == "placements" else [full, progression, village_checks, classes, extras, rare, seals, turn_in, mushroom]):
            if args.case in ("all", case.__name__):
                await case()
    finally:
        await close_players(clients)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    parser.add_argument(
        "--case",
        choices=["full", "progression", "village_checks", "classes", "extras", "rare", "placements", "seals", "turn_in", "mushroom", "all"],
        default="all",
    )
    args = parser.parse_args()
    api.API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    args.logs.mkdir(parents=True)
    asyncio.run(exercise(args))
