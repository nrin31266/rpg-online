"""ONL-07 isolated checkpoints. These tests use synthetic saves on disposable local services."""

import asyncio
import json
import os
import uuid
from types import SimpleNamespace

from check_online_economy import internal
from check_online_quests import (
    SCHOOL,
    VILLAGE,
    WRAP,
    Traveler,
    api,
    close_players,
    parser_for_quests,
)


def seed(label, head, zone, x, y, level, done, active=None, full=False, cls=0, extras=(), skills=None, hp=100,
         *, equipment=(), attributes=None):
    account, cid, token = api.create(head)
    ticket = api.post(f"/api/v1/characters/{cid}/ticket", {}, bearer=token)
    actor = internal("leases/claim", serverInstanceId="fixture", characterId=cid, ticketId=ticket["ticketId"])
    ref = {"characterId": cid, "sessionGeneration": actor["sessionGeneration"]}
    items = actor["items"]

    def add(template, quantity=1, binding=0):
        items.append(
            {
                "id": 0,
                "location": 0,
                "slot": len(items) - 1,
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
        level=level,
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
            for point in range(4):
                await p.quest("Allocate", point)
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
        await p.quit()
        print("PASS Q7 bound ring enhancement and turn-in", p.cid)
        for cls in (1, 2):
            f = seed("Cap" + str(cls), cls - 1, VILLAGE, 31.125, 6.75, 17, 10, cls=cls)
            p = await enter(f, VILLAGE)
            await p.quest("Accept", quest="Q11", change=False)
            await p.quest("Accept", quest="Q12")
            await p.quest("Accept", quest="Q12", change=False)
            book = p.find("man_thien_cuong_kiem_quyet" if cls == 1 else "man_huyen_bang_tien_quyet")
            await p.quest("Learn", item=book)
            await p.quest("Learn", item=book, change=False)
            await p.quit()
            p = await enter(f, VILLAGE, "again")
            await p.expect("QUEST id=Q12 state=2 group=1")
            await p.expect("skills=" + str(10 if cls == 1 else 80))
            assert p.count("wpn_kiem_3_huyen_diem" if cls == 1 else "wpn_cung_3_tru_ta") == 1
            await p.quit()
            print("PASS Q10 -> Q12 kit once, S3 without S2", p.cid, cls)
        f = seed("TuyChon", 1, VILLAGE, 44.3125, 5.25, 13, 8, cls=2)
        p = await enter(f, VILLAGE)
        await p.quest("Accept", quest="Q9")
        await p.quest("Accept", quest="Q10")
        await p.quest("TurnIn", quest="Q9", change=False)
        await p.quest("TurnIn", quest="Q10", change=False)
        await p.quit()
        print("PASS Q9 optional alongside Q10", p.cid)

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

    async def village_checks():
        p = await enter(seed("Mua", 0, VILLAGE, 57.56, 6.75, 4, 4), VILLAGE)
        await p.quest("Accept", quest="Q5")
        await p.do("Buy:0:2:0:pot_mp_1:1")
        await p.expect("MP 2/2")
        await p.do("Buy:0:2:0:pot_hp_1:1")
        await p.expect("QUEST id=Q5 state=2 group=3")
        await p.quit()
        print("PASS Q5 MP before HP", p.cid)
        p = await enter(seed("BuaAn", 1, VILLAGE, 57.56, 6.75, 3, 3), VILLAGE)
        await p.quest("Accept", quest="Q4")
        await p.do("Buy:0:1:0:food_1_mach_huong_binh:1")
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
                assert p.count("wpn_kiem_2_tran_ma") == p.count("man_phan_viem_kiem_pho") == 1
            if q == "Q10":
                await p.expect("level=15 ")
                await p.quest("Accept", quest="Q12", change=False)
            if q == "Q12":
                await p.expect("Đã hoàn tất chính tuyến")
                await p.quest("Allocate", 0)
            await p.quit()
            print("PASS turn-in and repeated turn-in", q, p.cid)

    try:
        for case in [full, village_checks, classes, extras, turn_in, mushroom]:
            if args.case in ("all", case.__name__):
                await case()
    finally:
        await close_players(clients)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    parser.add_argument(
        "--case",
        choices=["full", "village_checks", "classes", "extras", "turn_in", "mushroom", "all"],
        default="all",
    )
    args = parser.parse_args()
    api.API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    args.logs.mkdir(parents=True)
    asyncio.run(exercise(args))
