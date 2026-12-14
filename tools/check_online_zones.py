"""Exercise two Linux players against an isolated local API and Dedicated Server."""
import json
import os
import re
import secrets
import subprocess
import sys
import time
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.error import HTTPError


def post(route, payload, *, bearer=None, internal=False):
    headers = {"Content-Type": "application/json"}
    if bearer:
        headers["Authorization"] = "Bearer " + bearer
    if internal:
        headers["X-Server-Secret"] = os.environ["HUYENLO_INTERNAL_SECRET"]
    req = Request(API + route, json.dumps(payload).encode(), headers)
    try:
        with urlopen(req, timeout=10) as response:
            return json.load(response)
    except HTTPError as error:
        if error.code == 409:
            return json.load(error)
        raise


def create(head=1, name=None):
    account = {"username": "hl" + secrets.token_hex(5), "password": secrets.token_hex(8)}
    auth = post("/api/v1/auth/register", account)
    actor = post("/api/v1/characters", {"name": name or "NV" + secrets.token_hex(5), "headIndex": head},
                 bearer=auth["accessToken"])
    return account, actor["characterId"], auth["accessToken"]


def claim_check():
    _, cid, token = create()

    def ticket():
        return post(f"/api/v1/characters/{cid}/ticket", {}, bearer=token)["ticketId"]

    def claim(key):
        return post("/internal/v1/leases/claim", {"serverInstanceId": "qa", "ticketId": key,
                    "characterId": cid}, internal=True)

    old = ticket()
    once = ticket()
    other = ticket()
    state = claim(once)
    assert state["character"]["id"] == cid
    assert claim(once)["code"] == "TICKET_INVALID"
    assert claim(other)["code"] == "LEASE_ACTIVE"
    generation = state["sessionGeneration"]
    ref = {"characterId": cid, "sessionGeneration": generation}
    assert post("/internal/v1/leases/heartbeat", {"serverInstanceId": "qa", "leases": [ref]},
                internal=True)["renewed"] == 1
    assert post("/internal/v1/leases/release", dict(ref, serverInstanceId="qa"), internal=True)["ok"]
    assert post("/internal/v1/leases/heartbeat", {"serverInstanceId": "qa", "leases": [ref]}, internal=True)["renewed"] == 0
    print("PASS claim, replay rejection, duplicate lease rejection, heartbeat, release", flush=True)
    time.sleep(62)
    assert claim(old)["code"] == "TICKET_INVALID"
    print("PASS expired ticket rejected")


def run():
    directory = Path(sys.argv[2]).resolve()
    directory.mkdir(exist_ok=True, parents=True)
    clients = []
    env = os.environ.copy()
    env.pop("HUYENLO_INTERNAL_SECRET", None)

    def launch(role, account, cid):
        log = directory / (role + ".log")
        if log.exists():
            raise FileExistsError(f"Use a fresh log directory: {directory}")
        client = subprocess.Popen([
            sys.argv[1], "--smoke", role, "--online", "--api-url", API,
            "-job-worker-count", "2",
            *(["-batchmode", "-nographics"] if "--headless" in sys.argv[3:] else []),
            "-screen-width", "800", "-screen-height", "450", "-screen-fullscreen", "0",
            "-logFile", str(log)
        ], env=dict(env, HL_USER=account["username"], HL_PASS=account["password"]))
        clients.append((role, client, log, account, cid))
        print(role, cid, client.pid, flush=True)

    try:
        for role in ("stay", "walk"):
            account, cid, _ = create()
            launch(role, account, cid)
            if role == "stay":
                # Finish establishing the first connection before the window manager
                # gives focus to the second player. FishNet enables background ticks.
                _, first, log, *_ = clients[0]
                deadline = time.monotonic() + 60
                while time.monotonic() < deadline:
                    assert first.poll() is None
                    if log.exists() and "OBSERVE stay zone=mock_vankhe" in log.read_text():
                        break
                    time.sleep(.25)
                else:
                    raise AssertionError("First client did not enter the village")
        # Both players must be online when the east gate commits. A second login alone
        # would only verify the stored map, not simultaneous scene ownership.
        deadline = time.monotonic() + 90
        while time.monotonic() < deadline:
            assert all(c.poll() is None for _, c, *_ in clients), "Client stopped before transfer"
            if all(log.exists() and f"OBSERVE {role} zone={zone}" in log.read_text()
                   for (role, _, log, *_), zone in zip(clients, ("mock_vankhe", "mock_suonghoa"))):
                break
            time.sleep(.5)
        else:
            raise AssertionError("No simultaneous snapshots in two different maps")
        for role, client, log, account, cid in clients:
            assert client.wait(timeout=160) == 0
            text = log.read_text()
            expected = "mock_vankhe" if role == "stay" else "mock_suonghoa"
            assert "WORLD_ENTER mock_vankhe epoch=1" in text
            assert "Exception:" not in text
            assert f"SMOKE_END {role} zone={expected}" in text
            samples = re.findall(r"OBSERVE (\w+) zone=(\w+) tick=(\d+) pos=\(([-.\d]+), ([-.\d]+)", text)
            assert len(samples) >= 5, "No sustained stream of server snapshots"
            assert int(samples[-1][2]) > int(samples[0][2])
            if role == "stay":
                assert all(zone == expected and abs(float(x)-32.25) < .1 and abs(float(y)-6.75) < .1
                           for _, zone, _, x, y in samples), "Idle actor displaced or fell below the map"
                assert "WORLD_ENTER mock_suonghoa" not in text
            else:
                assert "WORLD_ENTER mock_suonghoa epoch=2" in text
                assert any(zone == expected and abs(float(y)-4.5) < .1 for _, zone, _, x, y in samples)
                assert all(float(y) > 0 for _, _, _, _, y in samples)
            saved = post("/api/v1/auth/login", account)["characters"][0]
            assert saved["characterId"] == cid and saved["lastMapId"] == expected
            print("PASS", role, cid, expected, flush=True)

        _, _, _, account, cid = clients[1]
        launch("return", account, cid)
        _, client, log, *_ = clients[-1]
        assert client.wait(timeout=120) == 0
        text = log.read_text()
        assert "Exception:" not in text
        spawn = re.search(r"WORLD_ENTER mock_suonghoa epoch=1 position=\(([-.\d]+), ([-.\d]+)", text)
        assert spawn and abs(float(spawn[1]) - 3) < .1 and abs(float(spawn[2]) - 4.5) < .1
        assert "SMOKE_END return zone=mock_suonghoa" in text
        print("PASS fresh login restored farm SafeAnchor", cid)
    finally:
        for _, client, *_ in clients:
            if client.poll() is None:
                client.terminate()


if __name__ == "__main__":
    API = "http://127.0.0.1:" + str(int(os.environ["HL_TEST_API_PORT"]))
    if sys.argv[1] == "--leases":
        claim_check()
    else:
        run()
