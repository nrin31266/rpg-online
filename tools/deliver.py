"""Plan changes, deploy prebuilt artifacts and publish a reviewed revision."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tarfile
import tempfile
import time

from online_world import package_linux, package_windows, package_macos, ROOT

CLIENTS = {"linux": ("client", "Linux-x64.tar.gz", package_linux),
           "windows": ("client-windows", "Windows-x64.zip", package_windows),
           "macos": ("client-macos", "macOS-arm64.tar.gz", package_macos)}
TARGETS = ("auto", "all", "backend", "server", "compose", "clients", *CLIENTS)
REPO = "nrin31266/rpg-online"


UNITY = "apps/game-unity/"
JOBS = {
    "server": ("StandaloneLinux64", "linux-il2cpp", "ServerIL2CPP", "Server", "Server", "il2cpp"),
    "linux": ("StandaloneLinux64", "base", "Client", "Client", "Player", "mono"),
    "windows": ("StandaloneWindows64", "windows-mono", "Client", "ClientWindows", "Player", "mono"),
    "macos": ("StandaloneOSX", "mac-mono", "Client", "ClientMac", "Player", "mono"),
}
ALL = {"backend", *JOBS}
READINESS = "apps/backend/HuyenLo.Backend/Endpoints/WorldReadiness.cs"


def matrix(targets):
    return [dict(name=k, platform=platform, image=image, method=method, folder=folder,
                 subtarget=subtarget, backend=backend)
            for k, (platform, image, method, folder, subtarget, backend) in JOBS.items() if k in targets]


def changes(paths):
    result = set()
    for path in paths:
        if path.startswith("apps/backend/HuyenLo.Backend/") or path in ("apps/backend/Dockerfile", "apps/backend/.dockerignore"):
            result.add("backend")
        if path.startswith("infra/docker/dedicated/"):
            result.add("server")
        elif path in ("infra/docker/docker-compose.yml", "infra/docker/online.compose.yml",
                      "infra/release/images.yml", "infra/release/deploy.sh"):
            result.add("compose")
        if path.startswith(UNITY) and "/Tests/" not in path:
            if "/Runtime/Network/Server/" not in path:
                result.update(CLIENTS)
            if not any(part in path for part in ("/Runtime/Network/Client/", "/Runtime/UI/", "/GameArt/UI/")):
                result.add("server")
            if "/Runtime/Network/Shared/" in path or path.endswith("/Runtime/Online/OnlineConfig.cs"):
                result.add("backend")
        if path == "tools/online_world.py":
            result.update(CLIENTS)
        if path in ("tools/build_unity.py", "tools/ci_unity.py"):
            result.update(JOBS)
    return result


def select(target, previous):
    if target not in TARGETS:
        raise ValueError("Unknown delivery target")
    if target == "auto" and previous:
        # -z preserves Unicode paths. Treat moves as deletion + addition across component boundaries.
        paths = subprocess.check_output(
            ["git", "diff", "--name-only", "--no-renames", "-z", previous, "HEAD", "--"], cwd=ROOT)
        names = os.fsdecode(paths).split("\0")
        targets = changes(names)
        if READINESS in names:
            # A heartbeat/logging edit is backend-only. A new wire version affects every peer.
            diff = output("git", "diff", "--no-renames", "-U0", previous, "HEAD", "--", READINESS)
            if re.search(r"(?m)^[+-].*\bconst\s+int\s+Protocol\b", diff):
                targets.update(JOBS)
        return targets
    if target in ("auto", "all"):
        return ALL.copy()
    return set(CLIENTS) if target == "clients" else {target}


def output(*args):
    return subprocess.check_output(args, cwd=ROOT, text=True).strip()


def gh(*args):
    return output("gh", *args, "--repo", REPO)


def remote():
    host = os.environ["HL_SSH_HOST"]
    if not re.fullmatch(r"[a-zA-Z0-9.-]+", host):
        raise ValueError("Invalid SSH host")
    return ["ssh", "-oBatchMode=yes", "-oStrictHostKeyChecking=yes", "-oConnectTimeout=15",
            "-oIdentitiesOnly=yes", "-i", os.environ["HL_SSH_KEY"], "azureuser@" + host]


def deploy(rev, targets, folder):
    hostname = os.environ["HL_WORLD_HOST"]
    if not re.fullmatch(r"[a-z0-9.-]+", hostname):
        raise ValueError("Invalid public DNS name")
    with tempfile.TemporaryFile() as stream:
        with tarfile.open(fileobj=stream, mode="w:gz", compresslevel=2) as tar:
            for name in output("git", "ls-files", "apps/backend", "infra/docker", "infra/release").splitlines():
                tar.add(ROOT / name, name, recursive=False)
            if "server" in targets:
                for item in (folder / "Server").rglob("*"):
                    if item.is_file() and not any("DoNotShip" in p for p in item.parts):
                        tar.add(item, item.relative_to(folder), recursive=False)
        stream.seek(0)
        cmd = f"deploy {rev} {hostname} {int('backend' in targets)} {int('server' in targets)}"
        require_current(rev.split("-")[0])
        subprocess.run([*remote(), cmd], stdin=stream, check=True)


def package(folder, targets, out):
    out.mkdir(parents=True, exist_ok=True)
    cfg = json.loads(output(*remote(), "sudo cat /opt/huyenlo/huyenlo-server.json"))
    if (set(cfg) != {"world", "gamePort", "apiUrl", "certificateSha256"} or
            cfg["apiUrl"] != f"https://{os.environ['HL_WORLD_HOST']}:{os.environ['HL_API_PORT']}" or
            cfg["gamePort"] != int(os.environ["HL_GAME_PORT"]) or cfg["world"] != "vankhe" or
            not re.fullmatch("[0-9a-f]{64}", cfg["certificateSha256"])):
        raise ValueError("Unexpected public endpoint")
    config = out / "huyenlo-server.json"
    config.write_text(json.dumps(cfg, indent=2) + "\n")
    assets = []
    for key, (_, suffix, create) in CLIENTS.items():
        if key in targets:
            archive = out / ("HuyenLo-" + suffix)
            create(folder, config, archive)
            assets.append(archive)
    manifest = out / "SHA256SUMS"
    with manifest.open("w") as f:
        for path in assets:
            with path.open("rb") as source:
                digest = hashlib.file_digest(source, "sha256").hexdigest()
            f.write(f"{digest}  {path.name}\n")
    return [*assets, manifest]


def require_current(sha):
    if os.getenv("HL_REQUIRE_MAIN"):
        if (os.environ.get("GITHUB_EVENT_NAME") != "workflow_dispatch" or
                os.environ.get("GITHUB_REF") != "refs/heads/main" or os.environ.get("HL_MODE") != "publish"):
            sys.exit("Only a manual main dispatch can publish")
        if os.environ.get("GITHUB_SHA") != sha or output("gh", "api", f"repos/{REPO}/commits/main", "--jq", ".sha") != sha:
            sys.exit("Newer main revision available. Run auto again.")


def advance_tag(sha, previous):
    require_current(sha)
    endpoint = f"repos/{REPO}/git/refs"
    if previous:
        if output("gh", "api", f"{endpoint}/tags/hl-delivered", "--jq", ".object.sha") != previous:
            sys.exit("Delivery marker moved, refusing to overwrite it")
        if previous != sha:
            output("gh", "api", "-X", "PATCH", f"{endpoint}/tags/hl-delivered", "-f", f"sha={sha}")
    else:
        output("gh", "api", "-X", "POST", endpoint, "-f", "ref=refs/tags/hl-delivered", "-f", f"sha={sha}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("target", choices=TARGETS)
    parser.add_argument("--previous")
    parser.add_argument("--publish", action="store_true", help="Deploy to Azure and publish client releases")
    parser.add_argument("--plan", action="store_true")
    parser.add_argument("--matrix", action="store_true", help="Plan GitHub-hosted Unity jobs")
    args = parser.parse_args()
    sha = output("git", "rev-parse", "HEAD")
    targets = select(args.target, args.previous)
    if args.matrix:
        print("matrix=" + json.dumps(matrix(targets)))
        print("active=" + str(bool(targets)).lower())
        return
    print(sha, sorted(targets), flush=True)
    if args.plan or not targets:
        return
    if not args.publish:
        sys.exit("Use --plan to inspect or --publish with a clean set of prebuilt artifacts")
    folder = ROOT / "apps/game-unity/Builds"
    require_current(sha)
    rev = f"{sha}-{int(time.time())}"
    if targets.intersection({"server", "backend", "compose"}):
        deploy(rev, targets, folder)
    if targets.intersection(CLIENTS):
        assets = package(folder, targets, ROOT / "artifacts" / rev)
        tag = "game-" + sha[:9] + "-" + rev.split("-")[1]
        latest = "true" if targets.issuperset(CLIENTS) else "false"
        require_current(sha)
        gh("release", "create", tag, *map(str, assets), "--target", sha, "--latest=" + latest,
           "--title", "Huyền Lộ · " + sha[:9], "--notes",
           "Giải nén cả thư mục, giữ huyenlo-server.json cạnh game. Xem README để cài và đối chiếu SHA256SUMS.")
    if args.target in ("auto", "all") and os.getenv("HL_REQUIRE_MAIN"):
        advance_tag(sha, args.previous)


if __name__ == "__main__":
    main()
