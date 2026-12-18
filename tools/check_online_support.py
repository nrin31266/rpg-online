"""End-to-end demo test using a dedicated QA installation and an isolated loopback deployment."""
import argparse
import asyncio
import json
import os
from pathlib import Path
import re
import secrets
import ssl
import subprocess
import tempfile
import time
import uuid
from urllib.error import HTTPError
from urllib.request import Request, urlopen

from check_demo_access import denied
from check_online_quests import SCHOOL, WRAP, Traveler
from online_demo import Panel, motion_events, request, show_reports


async def earn_delivery(player):
    await player.snapshot()
    await player.village()
    await player.quest("Rack")
    drop = (await player.expect(r"DROP id=(quest-\w+) template=q_vai_boc_chuoi removed=False"))[1]
    await player.do("Pickup:" + drop)
    assert player.gold == 60 and player.count(WRAP) == 1 and len(player.rows) == 1
    return player.find(WRAP)


def run(args):
    gm = Panel(args.world / "gm.json")
    observer = Panel(args.world / "observer.json")
    config = json.loads((args.world / "huyenlo-server.json").read_text())
    assert config["apiUrl"].startswith("https://127.0.0.1:")
    assert config == json.loads((args.client.parent / "huyenlo-server.json").read_text())
    ctx = ssl.create_default_context(cafile=str(args.world / "tls/leaf.pem"))

    def send(route, data=None, jwt=None):
        req = Request(config["apiUrl"] + route, json.dumps(data).encode() if data else None,
                      {"Content-Type": "application/json"})
        if jwt:
            req.add_header("Authorization", "Bearer " + jwt)
        with urlopen(req, context=ctx, timeout=12) as response:
            return json.load(response)

    health = send("/health")
    assert health["worldReady"] and health["world"] == config["world"] and health["protocol"] == 12
    account = dict(username="qa" + secrets.token_hex(5), password=secrets.token_hex(8))
    auth = send("/api/v1/auth/register", account)
    profile = dict(name="Thu" + secrets.token_hex(4), headIndex=0)
    actor = send("/api/v1/characters", profile, auth["accessToken"])
    cid = actor["characterId"]
    other = send("/api/v1/auth/register", dict(username="qa" + secrets.token_hex(5), password=secrets.token_hex(8)))
    try:
        send("/api/v1/characters", profile, other["accessToken"])
    except HTTPError as error:
        assert error.code == 409 and b"NAME_TAKEN" in error.read()
    else:
        raise AssertionError("Duplicate name accepted")
    print("PASS duplicate name rejected before operator selection")
    args.logs = args.logs.resolve()
    args.logs.mkdir(parents=True)
    args.game_port = config["gamePort"]
    previous = argparse.Namespace(name=profile["name"], credentials=(account, cid, None))
    player = Traveler(args, "client", 0, previous)
    control, log = player.control, player.log
    env = {k: v for k, v in os.environ.items() if not k.startswith(("HUYENLO_", "HL_"))}
    with tempfile.TemporaryDirectory() as home:
        env.update(HOME=home, XDG_CONFIG_HOME=home, HL_USER=account["username"],
                   HL_PASS=account["password"], HL_CONTROLS=str(control))
        proc = subprocess.Popen([args.client, "--online", "--smoke", "peers", "-batchmode", "-nographics",
                                 "-job-worker-count", "2", "-logFile", log], env=env, stdout=subprocess.DEVNULL)
        player.proc = proc

        def wait(condition, seconds=35):
            until = time.monotonic() + seconds
            while time.monotonic() < until and proc.poll() is None:
                status = observer.call(f"world?characterId={cid}")
                p = next((x for x in (status.get("live") or {}).get("players", []) if x["characterId"] == cid), None)
                if p and not p["busy"] and condition(p, status):
                    return p
                time.sleep(.6)
            raise AssertionError(f"Expected character #{cid} state not reached. Check {log}")

        try:
            p = wait(lambda p, _: p["map"] == "mock_vankhe", 110)
            gold = p["gold"]
            assert gold == 0 and p["level"] == 1 and p["classId"] == 0
            assert p["leaseSeconds"] > 0 and not p["dueling"]
            assert "INVENTORY revision=1 gold=0 pending=False request=0 slots= notice=" in log.read_text(errors="replace")
            village = "mock_vankhe"
            field = "mock_suonghoa"

            def travel():
                # The westbound arrival is beside a raised ledge. Keep jumping until admission.
                control.write_text("walk:mock_vankhe:70:jump")
                current = wait(lambda player, _: player["map"] == field)
                control.write_text("idle")
                return current

            for action in ("gold", "supplies", "stones", "sword", "bow", "restore"):
                denied(gm, 400, dict(request(p, "safe", "prohibited action"), action=action))
            denied(gm, 409, request(p, "safe", "already in village"))
            print("PASS all six grants refused for a real character, no village shortcut")

            # Fill the bounded buffer. A real second jump must be visible to the
            # server before the report, without collecting client notes or text.
            time.sleep(10.2)
            control.write_text("doublejump")
            time.sleep(1.5)
            marker = uuid.uuid4().hex
            control.write_text("report:" + marker)
            wait(lambda _, status: any(r["id"] == marker and not r.get("trace") for r in status["reports"]))
            control.write_text("idle")
            reports = observer.call("reports/" + marker)["reports"]
            assert len(reports) == 1
            hit = reports[0]
            assert (hit["characterId"], hit["generation"], hit["epoch"]) == (cid, p["generation"], p["epoch"])
            trace = hit["trace"]
            assert len(trace) == 100 and 0 <= hit["serverTick"] - trace[-1]["tick"] < 5
            assert all(b["tick"] - a["tick"] == 5 for a, b in zip(trace, trace[1:]))
            assert any(not m["grounded"] and m["vy"] > 0 and m["airJumps"] > 0 for m in trace)
            assert trace[-1]["grounded"] and trace[0]["grounded"]
            assert max(m["y"] for m in trace) - trace[0]["y"] > 1
            labels = [label for _, label in motion_events(trace) if label]
            assert labels == ["Rời mặt đất", "Nhảy trên không", "Tiếp đất"], labels
            show_reports(reports)
            print("PASS bounded server trace, double jump and landing", len(trace), flush=True)
            if args.transfer:
                before = travel()
                stale = request(before, "safe", "old map during transfer")
                control.write_text("west")
                until = time.monotonic() + 30
                while log.read_text(errors="replace").count("WORLD_ENTER mock_vankhe ") < 2:
                    assert proc.poll() is None and time.monotonic() < until, "No map admission"
                    time.sleep(.05)
                control.write_text("idle")
                try:
                    assert not gm.call("support", stale)["replay"]
                except RuntimeError as error:
                    assert str(error).startswith("HTTP 409 ")
                    result = "HTTP 409"
                else:
                    wait(lambda _, status: any(x["id"] == stale["id"] and x["status"] == "changed"
                                               for x in status["requests"]))
                    assert gm.call("support", stale)["replay"]
                    result = "changed"
                moved = wait(lambda player, _: player["map"] == village)
                assert moved["epoch"] != before["epoch"] and moved["gold"] == gold
                print("PASS old map request refused during transfer", result)

            if args.quest:
                uid = asyncio.run(earn_delivery(player))
                outside = wait(lambda p, _: p["map"] == SCHOOL and p["revision"] == player.rev)
                assert outside["gold"] == 60 and outside["quest"] == "Q2"
            else:
                outside = travel()
            cmd = request(outside, "safe", "stuck character")
            denied(gm, 409, dict(cmd, epoch=outside["epoch"] + 1))
            denied(gm, 409, dict(cmd, map=village))
            denied(observer, 403, cmd)
            assert not gm.call("support", cmd)["replay"]
            assert gm.call("support", cmd)["replay"]
            denied(gm, 409, dict(cmd, reason="conflicting replay"))
            saved = wait(lambda player, status: player["map"] == village and
                         player["revision"] == outside["revision"] + 1 and
                         any(x["id"] == cmd["id"] and x["status"] == "committed" for x in status["requests"]))
            assert saved["hp"] <= outside["hp"] and saved["mp"] == outside["mp"]
            for key in ("level", "classId", "gold", "quest", "step"):
                assert saved[key] == outside[key], key
            print("PASS rescue once, no gold, items, heals, class or quest skips", flush=True)
            control.write_text("cut")
            time.sleep(1)
            control.write_text("idle")
            after = wait(lambda player, _: player["generation"] > saved["generation"])
            assert after["gold"] == saved["gold"] and after["revision"] == saved["revision"] and after["map"] == village
            assert after["hp"] == saved["hp"] and after["mp"] == saved["mp"]
            denied(gm, 409, request(outside, "safe", "stale writer"))
            assert gm.call("support", cmd)["replay"]
            # Reusing the same client-generated ID cannot merge the two sessions.
            time.sleep(1)
            control.write_text("report:" + marker)
            wait(lambda _, status: any(r["id"] == marker and r["generation"] == after["generation"]
                                       for r in status["reports"]))
            matches = observer.call("reports/" + marker)["reports"]
            assert len(matches) == 2 and matches[1] == hit
            latest = matches[0]
            assert latest["epoch"] == after["epoch"] and latest["generation"] == after["generation"]
            assert latest["map"] == village and latest["trace"]
            if args.quest:
                player.assert_journey(150, quests=1)
            else:
                player.assert_journey(0)
            assert all(m["grounded"] and m["airJumps"] == 0 for m in latest["trace"][1:])
            assert max(m["x"] for m in latest["trace"]) - min(m["x"] for m in latest["trace"]) < .1
            print("PASS marker collision resolved by generation, movement history starts at re-entry")
            control.write_text("quit")
            assert proc.wait(timeout=30) == 0
            lines = log.read_text(errors="replace")
            assert "Exception:" not in lines and "RECONNECT" in lines
            items = re.findall("INVENTORY .*slots=(.*) notice=", lines)
            assert len(items) >= 3
            if args.quest:
                assert items[-3:] == [items[-1]] * 3 and f":{uid}:{WRAP}:1:" in items[-1]
                print("PASS Q1 earned 60 gold, same single Q2 delivery before rescue, after rescue and reconnect")
            else:
                assert not any(items), items
            print("PASS reconnect, stale writer and durable replay")
        finally:
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=30)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("world", type=Path)
    parser.add_argument("client", type=Path)
    parser.add_argument("logs", type=Path)
    scenarios = parser.add_mutually_exclusive_group()
    scenarios.add_argument("--transfer", action="store_true", help="Race a stale GM request against a real map transfer.")
    scenarios.add_argument("--quest", action="store_true", help="Earn Q1 gold and carry the Q2 delivery during rescue.")
    run(parser.parse_args())
