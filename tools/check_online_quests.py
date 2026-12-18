"""ONL-07. Two fresh Linux QA players, no injected quest state. Local disposable services only."""

import argparse
import asyncio
import os
import re
import subprocess
import time
from pathlib import Path

from check_online_economy import Avatar, api

VILLAGE = "mock_vankhe"
SCHOOL = "mock_thanhtrucvien"
WRAP = "q_vai_boc_chuoi"
LOCAL = re.compile(r"LOCAL zone=(\w+) tick=\d+ x=(-?[\d.]+) y=(-?[\d.]+)")


class Traveler(Avatar):
    def latest(self, pattern):
        matches = pattern.findall(self.read())
        return matches[-1] if matches else None

    async def walk(self, zone, x, *, transfer=None, jump=True, retry=True):
        # Approach Bách Luyện from the upper path via Mộc An. The valley
        # floor is more than one full jump below its western ledge.
        if (zone, x) == (VILLAGE, 11.375) and float(self.latest(LOCAL)[1]) > 28:
            if float(self.latest(LOCAL)[1]) > 40:
                await self.walk(zone, 32.25)
            await self.walk(zone, 29.4, jump=False)
            await self.walk(zone, 23.06)
        target = transfer or zone
        self.send(f"walk:{zone}:{x}:{'jump' if jump else 'flat'}")
        deadline = time.monotonic() + 55
        while time.monotonic() < deadline:
            pos = self.latest(LOCAL)
            if pos and pos[0] == target and (transfer or abs(float(pos[1]) - x) < 0.48):
                self.send("idle")
                await asyncio.sleep(0.65)
                await self.expect(f"LOCAL zone={target} ", 5)
                # The same x can be on a lower floor below Mộc An or the supply rack.
                floor = {(VILLAGE, 23.06): 7.5, (VILLAGE, 11.375): 6.75, (SCHOOL, 12.375): 8.25}.get((zone, x))
                if floor and float(self.latest(LOCAL)[2]) < floor - 1.7:
                    if retry and zone == VILLAGE and x == 23.06:
                        await self.walk(zone, 29.4)
                        return await self.walk(zone, x, retry=False)
                    # Wait for the first jump and its release to reach the player.
                    # Fixed wall delays can miss the second press under load.
                    for _ in range(3):
                        self.send("jump")
                        await self.expect("action=jump", 3)
                        await asyncio.sleep(.20)
                        self.send("idle")
                        await self.expect("action=idle", 3)
                        self.send("jump")
                        await asyncio.sleep(1.55)
                        self.send("idle")
                        await self.expect(f"LOCAL zone={target} ", 5)
                        if float(self.latest(LOCAL)[2]) >= floor - 1.7:
                            break
                    else:
                        raise AssertionError((self.name, "wrong floor", self.latest(LOCAL), floor))
                print("AT", self.cid, self.latest(LOCAL), flush=True)
                return
            await asyncio.sleep(0.1)
        raise AssertionError((self.name, self.latest(LOCAL), target, x))

    async def quest(self, op, choice=0, item=0, quest="", *, change=True):
        return await self.do(f"Quest:{op}:{choice}:{item}:{quest}", change)

    async def screen(self, label):
        if self.args.headless:
            return
        self.send("econ:Journal")
        await asyncio.sleep(0.7)
        self.send("econ:Capture")
        await asyncio.sleep(1.2)
        Path(str(self.control) + ".png").rename(self.args.logs / (label + ".png"))
        self.send("econ:Journal")
        await asyncio.sleep(0.5)

    async def village(self):
        await self.quest("Accept", quest="Q1")
        await self.quest("Accept", quest="Q1", change=False)
        await self.quest("Talk", 2, change=False)
        for npc, x in [(1, 57.56), (2, 11.375), (3, 23.06)]:
            await self.walk(VILLAGE, x)
            await self.quest("Talk", npc)
        await self.walk(VILLAGE, 31.12)
        await self.quest("TurnIn", quest="Q1")
        await self.quest("TurnIn", quest="Q1", change=False)
        assert self.gold == 60
        assert self.log.read_text().count("event=QuestComplete") == 1
        assert self.log.read_text().count("event=LevelUp") == 1
        await self.walk(VILLAGE, 29.4, jump=False)
        await self.walk(VILLAGE, 23.06)
        await self.quest("Accept", quest="Q2")
        await self.walk(VILLAGE, -1, transfer=SCHOOL)
        await self.walk(SCHOOL, 12.375)
        self.assert_journey(150, quests=1)
        print("PASS fresh Q1, ordered dialogue, one reward and Q2 route", self.cid)

    async def private(self, other):
        await self.quest("Rack")
        drop = (await self.expect(r"DROP id=(quest-\w+) template=q_vai_boc_chuoi removed=False"))[1]
        await other.expect(f"REMOTE id={self.cid} ")
        assert drop not in other.log.read_text() and WRAP not in other.log.read_text()
        await other.do("Pickup:" + drop, False)
        assert other.count(WRAP) == 0
        await self.quest("Rack", change=False)
        await self.screen("pending")
        await self.expect("DROP id=" + drop + " .*removed=True", 70)
        await self.do("Pickup:" + drop, False)
        await self.walk(SCHOOL, 16.25, jump=False)
        assert "2 m" in await self.quest("Recover", change=False)
        assert "removed=False" not in self.read() and self.count(WRAP) == 0
        await self.walk(SCHOOL, 12.375)
        assert "Đã hiện lại" in await self.quest("Recover", change=False)
        fresh = (await self.expect(r"DROP id=(quest-\w+) template=q_vai_boc_chuoi removed=False"))[1]
        assert fresh != drop
        await self.do("Pickup:" + fresh)
        await self.do("Pickup:" + fresh, False)
        assert self.count(WRAP) == 1 and fresh not in other.log.read_text()
        print("PASS owner only, foreign pickup rejected, 60s TTL, reoffer, duplicate pickup", self.cid)
        await self.walk(SCHOOL, 74, transfer=VILLAGE)
        await self.walk(VILLAGE, 23.06)
        await self.quest("TurnIn", quest="Q2")
        await self.quest("TurnIn", quest="Q2", change=False)
        assert not self.count(WRAP) and self.gold == 150
        self.assert_journey(300, quests=2)
        events = self.log.read_text()
        assert events.count("event=QuestComplete") == events.count("event=LevelUp") == 2
        assert events.count("event=PickupLoot") == 1
        assert "event=PickupLoot" not in other.log.read_text()
        print("PASS private pickup, two turn-ins and level-ups without duplicate cues")
        print("PASS consumed delivery once, one Q2 reward", self.cid)


async def exercise(args):
    api.API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    args.logs.mkdir(parents=True)
    players = [Traveler(args, name, i) for i, name in enumerate(["An", "Bao"])]
    try:
        for p in players:
            await p.start()
            await p.snapshot()
            assert p.gold == 0 and not p.rows
        a, b = players
        await asyncio.gather(a.village(), b.village())
        await a.private(b)
        await asyncio.gather(a.quit(), b.quit())
    finally:
        await close_players(players)


async def close_players(players):
    async def close(p):
        try:
            if p.proc and p.proc.poll() is None:
                p.send("quit")
                try:
                    await asyncio.to_thread(p.proc.wait, timeout=8)
                except subprocess.TimeoutExpired:
                    # A disconnected player in the menu no longer reads QA commands.
                    p.proc.terminate()
                    await asyncio.to_thread(p.proc.wait, timeout=30)
        finally:
            if hasattr(p.link, "transport"):
                p.link.transport.close()

    # Keep the UDP proxies responsive until every client finishes its logout.
    await asyncio.gather(*(close(p) for p in players))


def parser_for_quests(description):
    parser = argparse.ArgumentParser(description=description)
    parser.add_argument("client", type=Path)
    parser.add_argument("logs", type=Path)
    parser.add_argument("--game-port", type=int, required=True)
    parser.add_argument("--headless", action="store_true")
    return parser


if __name__ == "__main__":
    asyncio.run(exercise(parser_for_quests(__doc__).parse_args()))
