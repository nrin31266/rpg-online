"""ONL-12. Two disposable clients, real Dedicated, no operator credentials."""
import argparse
import asyncio
import os
from pathlib import Path
import re

from check_online_players import Player, api


async def check(args):
    api.API = "http://127.0.0.1:" + os.environ["HL_TEST_API_PORT"]
    args.logs.mkdir(parents=True)
    a = Player(args, "Dev", 0)
    b = Player(args, "Ban", 1)
    try:
        await a.start()
        await b.start()
        await b.expect(f"JOIN id={a.cid} ")
        a.send("dev:show")
        await a.expect("action=dev:show")
        await asyncio.sleep(.6)
        a.send("dev:mock_luanvodai")
        await a.expect("LOCAL zone=mock_vankhe .*action=dev:mock_luanvodai")
        await asyncio.sleep(1)
        assert "WORLD_ENTER" not in a.read()
        a.send("dev:fast")
        await a.expect("action=dev:fast")
        a.send("right")
        await asyncio.sleep(.68)
        a.send("idle")
        await asyncio.sleep(.7)
        remote = re.findall(fr"REMOTE id={a.cid} tick=(\d+) x=([.\d-]+)", b.read())
        assert len(remote) > 3, remote
        # Even a standard sustained run cannot cover this distance at 6.75 u/s.
        assert any((float(x2) - float(x1)) * 50 > (int(t2) - int(t1)) * 8
                   for (t1, x1), (t2, x2) in zip(remote, remote[2:]) if int(t2) > int(t1)), remote
        a.send("dev:mock_thanhtrucvien")
        await a.expect("WORLD_ENTER mock_thanhtrucvien")
        await b.expect("LEAVE ")
        a.send("dev:cycle")
        await a.expect("WORLD_ENTER mock_suonghoa")
        # The Dedicated cooldown starts on the previous request, before scene admission.
        await asyncio.sleep(1.25)
        a.send("dev:mock_vankhe")
        await a.expect("WORLD_ENTER mock_vankhe")
        await b.expect(f"JOIN id={a.cid} .*map=mock_vankhe count=1")
        await a.quit()
        await b.quit()
        for client in (a, b):
            assert "Exception:" not in client.log.read_text(errors="replace"), client.log
        print("PASS DEV panel, speed seen by peer, arena guard, direct travel and map cycle")
    finally:
        for p in (a, b):
            if p.proc and p.proc.poll() is None:
                p.proc.terminate()
                await asyncio.to_thread(p.proc.wait, timeout=15)
            if hasattr(p.link, "transport"):
                p.link.transport.close()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("client")
    parser.add_argument("logs", type=lambda path: Path(path).resolve())
    parser.add_argument("--game-port", type=int, required=True)
    parser.add_argument("--headless", action="store_true")
    asyncio.run(check(parser.parse_args()))
