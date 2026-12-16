"""ONL-08. Chat delivery to real Linux QA players on disposable loopback services."""

import asyncio
import os
import re
import unicodedata
from pathlib import Path

from check_online_quests import Traveler, api, close_players, parser_for_quests


async def capture(player, name):
    if player.args.headless:
        return
    player.send("idle")
    await asyncio.sleep(.25)
    player.send("econ:Capture")
    source = Path(str(player.control) + ".png")
    await asyncio.sleep(1)
    for _ in range(40):
        if source.exists():
            source.rename(player.args.logs / (name + ".png"))
            return
        await asyncio.sleep(.1)
    raise AssertionError(name)


async def line(sender, recipient, text, others=()):
    for p in (*others, recipient):
        p.mark = p.log.stat().st_size
    sender.send("chat:" + text)
    expected = "MAP_LINE spawn=[0-9]+ text=" + re.escape(unicodedata.normalize("NFC", text)) + "$"
    await asyncio.gather(*(p.expect("(?m)" + expected, 6) for p in (sender, recipient)))
    await asyncio.sleep(.38)
    for p in others:
        assert "MAP_LINE " not in p.read(), p.log


async def exercise(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    clients = [Traveler(args, label, i % 2) for i, label in enumerate(["An", "Bao", "Dao"])]
    a, b, c = clients
    try:
        await asyncio.gather(*(p.start() for p in clients))
        await a.expect("peers=2")
        await line(a, b, "Vân Khê <b>xin chào</b>!")
        await c.expect("MAP_LINE .*xin chào")
        a.send("chat:quá nhanh")
        await asyncio.sleep(.8)
        assert "MAP_LINE " not in a.read()
        await capture(a, "bubble")
        c.send("east")
        await c.expect("LOCAL zone=mock_suonghoa .*peers=0")
        c.send("idle")
        a.send("idle")
        await a.expect("peers=1")
        for value in ["ở" * 81, "hai\ndòng"]:
            a.send("chat:" + value)
            await asyncio.sleep(.48)
            assert "MAP_LINE " not in a.read()
        await line(a, b, unicodedata.normalize("NFD", "ở" * 80), [c])
        b.send("history")
        await asyncio.sleep(.5)
        await capture(b, "history")
        await asyncio.sleep(2)
        await line(a, b, "Có ai đi tỷ thí cùng mình không?", [c])
        print("PASS three fresh clients, NFC, literal markup, 80/81, flood, controls, map isolation")
    finally:
        await close_players(clients)


if __name__ == "__main__":
    asyncio.run(exercise(parser_for_quests(__doc__).parse_args()))
