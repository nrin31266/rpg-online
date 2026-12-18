"""Exercise the operator boundary on a disposable demo deployment, without a write."""
import argparse
from pathlib import Path
import uuid
from online_demo import Panel


def denied(panel, code, command=None):
    try:
        panel.call("support" if command else "world", command)
    except RuntimeError as error:
        assert str(error).startswith(f"HTTP {code} "), error
        return
    raise AssertionError(f"Access allowed instead of HTTP {code}")


def check(root, public):
    gm = Panel(root / "gm.json")
    viewer = Panel(root / "observer.json")
    assert viewer.call("world")["world"] == gm.call("world")["world"]
    command = dict(id=str(uuid.uuid4()), characterId=0, generation=1, revision=0,
                   map="mock_vankhe", epoch=1, action="safe", reason="Invalid target")
    denied(viewer, 403, command)
    denied(gm, 409, command)
    for action in ("gold", "supplies", "stones", "restore", "sword", "bow", "other"):
        denied(gm, 400, dict(command, action=action))
    report_path = "reports/" + command["id"]
    assert not viewer.call(report_path)["reports"]
    viewer.config["key"] = ""
    denied(viewer, 401)
    gm.config["port"] = public
    denied(gm, 404)
    denied(gm, 404, command)
    try:
        gm.call(report_path)
    except RuntimeError as error:
        assert str(error).startswith("HTTP 404 "), error
    else:
        raise AssertionError("Player endpoint exposes demo history")
    print("PASS operator authentication, observer read only, invalid target/action and player listener isolation")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("--public", type=int, required=True, help="Player HTTPS port on loopback")
    args = parser.parse_args()
    check(args.root, args.public)
