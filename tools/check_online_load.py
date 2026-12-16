"""ONL-09 Linux load probe. Run only with a disposable backend and a local Dedicated."""
import asyncio
import os
import re
import time
from pathlib import Path

from check_online_quest_saves import seed
from check_online_quests import Traveler, api, close_players, parser_for_quests

FARM = "mock_suonghoa"


def meter(link):
    receive = link.datagram_received
    link.traffic = [0, 0, 0, 0]

    def count(data, addr):
        i = 0 if addr == link.server else 2
        link.traffic[i] += len(data)
        link.traffic[i + 1] += 1
        receive(data, addr)

    link.datagram_received = count


def cpu(pid):
    fields = Path(f"/proc/{pid}/stat").read_text().rsplit(")", 1)[1].split()
    return (int(fields[11]) + int(fields[12])) / os.sysconf("SC_CLK_TCK"), int(fields[21]) * os.sysconf("SC_PAGE_SIZE") / (1024 * 1024)


async def measure(players, args, phase):
    await asyncio.sleep(2)
    for p in players:
        p.link.traffic[:] = [0] * 4
        p.mark = p.log.stat().st_size
    start = time.monotonic()
    before, _ = cpu(args.pid)
    await asyncio.sleep(args.seconds)
    after, rss = cpu(args.pid)
    elapsed = time.monotonic() - start
    print(phase, "core %", round(100 * (after - before) / elapsed, 2), "RSS MiB", round(rss))
    for p in players:
        assert p.proc.poll() is None
        print(p.cid, "UDP down B/s pps up B/s pps", *[round(n / elapsed) for n in p.link.traffic])
    if phase == "combat":
        casts = re.findall(r"CAST spawn=(\d+) skill=2 ", players[0].read())
        print("AoE casts", len(casts), "casters", len(set(casts)))
        assert len(set(casts)) == 4


async def run(args):
    args.logs.mkdir(parents=True)
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    group = []
    try:
        for i in range(4):
            name = "Farm" + str(i)
            actor = seed(name, i % 2, FARM, 0, 0, 17, 8, cls=1, skills=[0, 1, 2, 3], hp=361)
            p = Traveler(args, name, i % 2, actor)
            meter(p.link)
            group.append(p)
        await asyncio.gather(*(p.start(FARM) for p in group))
        await measure(group, args, "idle")
        for p in group:
            p.send("auto:0:2:-1")
        await measure(group, args, "combat")
        await close_players(group[:2])
        del group[:2]
        for i in range(2):
            p = Traveler(args, "Town" + str(i), i)
            meter(p.link)
            group.append(p)
        await asyncio.gather(*(p.start() for p in group[2:]))
        for p in group[:2]:
            p.send("stop")
        await measure(group, args, "split")
    finally:
        await close_players(group)


if __name__ == "__main__":
    parser = parser_for_quests(__doc__)
    parser.add_argument("--pid", type=int, required=True)
    parser.add_argument("--seconds", type=int, default=15)
    asyncio.run(run(parser.parse_args()))
