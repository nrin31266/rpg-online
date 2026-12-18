"""ONL-10. Four Unity QA windows on Linux/X11. Use a fresh disposable local world only."""

import asyncio
import os
import re
import subprocess
import time

from check_online_chat import line
from check_online_economy import ARMOR, HP, STONE
from check_online_load import FARM
from check_online_pvp import accept, active, approach, cast, home, invite, mark
from check_online_quest_saves import seed
from check_online_quests import LOCAL, SCHOOL, VILLAGE, Traveler, api, close_players, parser_for_quests
from check_online_recovery import prepare_drop, rebindable

BOSS = "mock_coancamdia"
GEAR = ("wpn_cung_3_tru_ta", ARMOR[2], "ring_3_huyen_an", "neck_3_huyen_an",
        "jade_3_huyen_an", "seal_3_huyen_nguyen")


def place_window(pid, index):
    # Xvfb has no window manager to grant keyboard focus during startup.
    search = subprocess.run(["xdotool", "search", "--all", "--onlyvisible", "--pid", str(pid), "--name", "."],
                            capture_output=True, text=True)
    if not search.stdout.strip():
        return False
    window = search.stdout.splitlines()[-1]
    subprocess.run(["xdotool", "windowmove", window, str(800 * (index % 2)), str(450 * (index // 2)),
                    "windowfocus", window], check=True)
    return True


async def open_window(p, index, zone):
    if p.args.headless:
        await p.start(zone)
    else:
        task = asyncio.create_task(p.start(zone))
        placed = False
        try:
            while not task.done():
                if p.proc:
                    placed = await asyncio.to_thread(place_window, p.proc.pid, index)
                await asyncio.sleep(.5)
            await task
            assert placed, f"missing window for {p.cid}"
        finally:
            if not task.done():
                task.cancel()
                await asyncio.gather(task, return_exceptions=True)
    await p.snapshot()


async def meet(team, pause):
    a, b, c, d = team
    for p in team:
        await p.expect("peers=3")
        p.send("inspect")
    await asyncio.gather(*(p.expect("INSPECT id=") for p in team))
    await pause(12)
    for p in team:
        p.send("close")
    await asyncio.sleep(.6)
    await line(a, b, "Hẹn gặp ở cầu Vân Khê!")
    await asyncio.gather(*(p.expect("MAP_LINE .*Vân Khê") for p in (c, d)))
    b.send("history")
    await pause(26)
    b.send("history")
    await asyncio.gather(*(p.walk(VILLAGE, x, jump=False) for p, x in zip(team, (39, 40, 38, 41))))
    mark(a, b)
    a.send("down")
    await a.expect(r"LOCAL .* y=6\..*action=down")
    await asyncio.sleep(.6)
    await b.expect(fr"REMOTE id={a.cid} .* y=6\.")
    assert all(5.9 < float(p.latest(LOCAL)[2]) < 6.1 for p in (a, b))
    await pause(45)
    for p in team:
        p.send("idle")
    await asyncio.gather(a.walk(VILLAGE, 31), b.walk(VILLAGE, 33))
    await pause(68)
    for p in (c, d):
        p.send("east")
    await asyncio.gather(*(p.expect(f"LOCAL zone={FARM} .*peers=1") for p in (c, d)))
    await line(a, b, "Chỉ thấy người cùng vùng", (c, d))
    for p in (c, d):
        p.send("auto:1:0:-1")
    await pause(100)
    for p in (c, d):
        p.send("stop")
    print("PASS four new characters, inspect, chat, one-way bridge and split 2+2")


async def boss(team, pause):
    await asyncio.gather(*(p.walk(BOSS, 165) for p in team))
    seen = await asyncio.gather(*(p.expect(r"MOB slot=(\d+) life=(\d+) hp=18000 .*mob=arena-141") for p in team))
    slot, life = seen[0].groups()
    assert all(m.groups() == (slot, life) for m in seen)
    mark(*team)
    for n in range(25):
        for p in team:
            # The last field changes the QA control file, not the network payload.
            p.send(f"cast:{slot}:4:{life}:0:{n}")
        await asyncio.sleep(.86)
        if "journey=500 " in team[0].read():
            break
    await asyncio.gather(*(p.expect("journey=500 ", 10) for p in team))
    for p in team:
        await p.expect(f"MOB slot={slot} life={life} hp=0 ")
        p.assert_journey(500, bosses=1)
    # Cuồng Mạch can coexist with other statuses, the HP bar color and the last skill.
    flags = re.findall(fr"MOB slot={slot} life={life} .*effects=(\d+) ", team[0].read())
    assert any(int(value) & 8 for value in flags), "missing Cuồng Mạch"
    print("PASS four boss contributors, +500 Journey each", [p.cid for p in team])
    await pause(66)
    for p in team:
        p.send("auto:1:4:-1")
    await pause(82)
    for p in team:
        p.send("auto:0:4:-1")
    await pause(96)
    for p in team:
        p.send("stop")


async def economy(team, pause):
    a, b, c, d = team
    uid = (a.args.logs / "drop.txt").read_text().strip()
    await a.expect("DROP id=" + uid)
    before = a.count(HP) + b.count(HP), a.rev + b.rev
    for p in (a, b):
        p.send("econ:Pickup:" + uid)
    await asyncio.gather(a.snapshot(1), b.snapshot(1))
    assert (a.count(HP) + b.count(HP), a.rev + b.rev) == (before[0] + 2, before[1] + 1)
    await pause(20)
    # Cross the upper platform first. A direct run can leave both players
    # jumping against the vertical face below the smith.
    await asyncio.gather(a.walk(VILLAGE, 23.06), b.walk(VILLAGE, 23.06), c.walk(VILLAGE, 57.56))
    await asyncio.gather(a.walk(VILLAGE, 11.375), b.walk(VILLAGE, 11.375))
    gold = c.gold
    await c.do("Buy:0:2:0:" + HP + ":1")
    assert c.gold == gold - 160
    await pause(45)
    mark(b)
    await a.do("Equip:" + a.find(ARMOR[0]))
    await b.expect(f"GEAR id={a.cid} outfit=1")
    weapon = a.find("wpn_kiem_1_bach_hac", 2)
    await a.do("Unequip:" + weapon)
    for _ in range(16):
        await a.do("Enhance:" + weapon)
        if a.rows[weapon][2] == 4:
            break
    assert a.rows[weapon][2] == 4
    await a.do("Equip:" + weapon)
    assert a.find("wpn_kiem_1_bach_hac", 2) == weapon
    a.send("econ:Bag")
    await line(d, b, "Đã rèn xong, hẹn ở võ đài!")
    print("PASS FFA, shop, outfit and weapon +4", a.cid, weapon)


async def school(team, pause):
    p, b, c, d = team
    await p.quest("Accept", quest="Q6")
    await p.quest("Talk", 4)
    await p.walk(SCHOOL, 55.75, jump=False)
    await p.quest("Talk", 5)
    await p.walk(SCHOOL, 50.4, jump=False)
    await p.do("Unequip:" + p.find("wpn_khuyet_nhan_kiem", 2))
    await p.quest("Choose", 1)
    await p.do("Equip:" + p.find("wpn_kiem_1_bach_hac"))
    await p.quest("Learn", item=p.find("man_thanh_phong_kiem_pho"))
    await pause(42)
    expected = p.rev, p.gold, p.rows
    await p.quit()
    again = Traveler(p.args, "Return", 0, p)
    team[0] = again
    await open_window(again, 0, SCHOOL)
    assert (again.rev, again.gold, again.rows) == expected
    await again.expect("skills=2")
    await pause(78)
    # Other clients may already have recovered while the desktop reloads textures.
    entry = re.compile(fr"WORLD_ENTER {SCHOOL} epoch=(\d+) ")
    previous_epoch = int(b.latest(entry))
    mark(b)
    expected = b.rev, b.gold, b.rows
    b.link.mute_replies = True
    await asyncio.sleep(5)
    b.link.mute_replies = False
    await b.expect("RECONNECT started")
    resumed = await b.expect(entry)
    assert int(resumed[1]) > previous_epoch
    await b.snapshot()
    assert (b.rev, b.gold, b.rows) == expected
    print("PASS Q6 relogin and 5s outage", again.cid, b.cid)


async def duel(team, pause):
    a, b, c, d = team
    for p in (c, d):
        p.send("auto:1:2:-1")
    await pause(10)
    await invite(a, b)
    await accept(a, b)
    mark(*team)
    await active(a, b)
    await approach(a)
    for i in range(60):
        await cast(a, 1, i)
        await asyncio.sleep(.77)
        if "phase=Result" in a.read():
            break
    await a.expect("phase=Result .*outcome=WIN won=True payout=1800 fee=200")
    for p in (c, d):
        await p.expect("CAST spawn=")
        await p.expect("LOCAL zone=" + FARM)
    await asyncio.gather(home(a, 15800, 200, auto=True), home(b, 14000, 0, auto=True))
    print("PASS duel alongside two farmers, 90% payout, auto-return and vitals")


def fixture(case, i):
    if case == "meet":
        return VILLAGE, None
    if case == "boss":
        return BOSS, seed("Boss", i % 2, BOSS, 4, 18, 20, 11, cls=2, skills=[0, 4, 5, 6], hp=4000,
                          equipment=[(name, 8, 3) for name in GEAR],
                          attributes=dict(str=15, vit=75, intl=5, agi=0, unspent=0))
    if case == "school":
        return SCHOOL, seed("Hoc", i % 2, SCHOOL, 50.4, 9.35, 5, 5)
    if case == "duel" and i >= 2:
        return FARM, seed("Farm", i % 2, FARM, 0, 0, 17, 8, cls=1, skills=[0, 1, 2, 3], hp=361)
    return VILLAGE, seed("Lang", i % 2, VILLAGE, 44.31, 5.25, 17, 8, cls=1,
                         skills=[0, 1, 2, 3], extras=[(STONE, 80), (ARMOR[0], 1)])


async def run(args):
    for stage in (meet, boss, economy, school, duel):
        case = stage.__name__
        if args.case not in (case, "all"):
            continue
        start = time.monotonic()

        async def pause(seconds):
            await asyncio.sleep(max(.6, start + seconds - time.monotonic()) if args.paced else .6)

        team = []
        zones = []
        try:
            for i in range(4):
                zone, actor = fixture(case, i)
                p = Traveler(args, case + str(i), i % 2, actor)
                rebindable(p.link)
                team.append(p)
                zones.append(zone)
            if args.headless:
                await asyncio.gather(*(open_window(p, i, zones[i]) for i, p in enumerate(team)))
            else:
                # Stagger graphics initialization to avoid four simultaneous texture uploads.
                for i, p in enumerate(team):
                    await open_window(p, i, zones[i])
            await stage(team, pause)
            await pause(120)
            for p in team:
                assert p.proc.poll() is None
                p.mark = 0
                assert "Exception:" not in p.read()
        finally:
            await close_players(team)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    parser.add_argument("--case", choices=["prepare", "meet", "boss", "economy", "school", "duel", "all"], default="all")
    parser.add_argument("--paced", action="store_true", help="Reserve at least two minutes per stage")
    args = parser.parse_args()
    api.API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    if args.case == "prepare":
        prepare_drop(args)
    else:
        args.logs.mkdir(parents=True, exist_ok=True)
        if any(args.logs.glob("*.log")):
            parser.error("use a fresh log directory")
        asyncio.run(run(args))
