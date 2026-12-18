"""GameCI runner helpers. No Unity account data or complete HOME/Library snapshots."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tarfile
import tempfile

from deliver import ROOT, UNITY, matrix, select

PROJECT = ROOT / UNITY
LIBRARY = PROJECT / "Library"
BEE = Path.home() / ".cache/unity3d/bee"
# Keep the artifact index and its objects together. The package manager resolves packages afresh.
GROUPS = {"build": ("ShaderCache", "Bee", "BurstCache", "PlayerDataCache"),
          "imports": ("Artifacts", "ArtifactDB", "SourceAssetDB", "ScriptAssemblies")}
REPO_CAP = 9_000_000_000
TARGET_CAP = 2_100_000_000
MAX_RAW = 16 * 1024**3


def digest(value):
    return hashlib.sha256(value.encode()).hexdigest()[:24]


def keys(job, version, system, arch, epoch, dependencies, content, image):
    if not re.fullmatch(r"[a-zA-Z0-9_.-]{1,24}", epoch):
        raise ValueError("Invalid HL_CACHE_VERSION")
    # Never fall back across editors, architectures, toolchains, packages or project settings.
    prefix = "-".join(("hl-unity", job["name"], "v1", epoch, system, arch, version,
                       job["platform"], job["subtarget"], job["backend"],
                       digest(image + dependencies))) + "-"
    return prefix + digest(content), prefix


def out(name, value):
    with open(os.environ["GITHUB_OUTPUT"], "a") as f:
        print(f"{name}={value}", file=f)


def note(text):
    print(text)
    with open(os.environ["GITHUB_STEP_SUMMARY"], "a") as f:
        print(text, file=f)
        print(file=f)


def tree(*paths):
    return subprocess.check_output(["git", "ls-tree", "-z", "HEAD", "--", *paths], cwd=ROOT).decode()


def identity(job):
    version = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[1]
    if version != "6000.5.9f1":
        raise ValueError("Review GameCI images before changing Editor")
    image = f"unityci/editor:ubuntu-{version}-{job['image']}-3"
    config = tree(UNITY + "Packages", UNITY + "ProjectSettings", "tools/build_unity.py",
                  "tools/ci_unity.py", "tools/deliver.py", ".github/workflows/delivery.yml")
    # Git tree IDs include deletions, moves, .meta files and LFS pointers. Do not hash a restored Library.
    key, prefix = keys(job, version, os.environ["RUNNER_OS"], os.environ["RUNNER_ARCH"],
                       os.getenv("HL_CACHE_VERSION") or "1", config, tree(UNITY + "Assets"),
                       image + os.environ["IMAGE_ID"])
    out("key", key)
    out("prefix", prefix)
    note(f"### {job['name']} · {os.environ['GITHUB_SHA']} · Unity {version} · {job['backend']}")


def size(path):
    if not path.exists():
        return 0
    return int(subprocess.check_output(["du", "-sb", path]).split()[0])


def allowance(name, entries, used):
    own = sum(x["size_in_bytes"] for x in entries if x["key"].startswith(f"hl-unity-{name}-"))
    total = max(used, sum(x["size_in_bytes"] for x in entries))
    # Reserve space for tar headers and the Actions cache transport.
    return max(0, min(TARGET_CAP - own, REPO_CAP - total) - 32_000_000)


def remaining(name):
    endpoint = f"repos/{os.environ['GITHUB_REPOSITORY']}/actions"
    usage = subprocess.check_output(["gh", "api", endpoint + "/cache/usage"])
    pages = subprocess.check_output(["gh", "api", "--paginate", "--slurp", endpoint + "/caches?per_page=100"])
    entries = [entry for page in json.loads(pages) for entry in page["actions_caches"]]
    return allowance(name, entries, json.loads(usage)["active_caches_size_in_bytes"])


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def safe_member(info, destination):
    path = Path(info.name)
    if path.is_absolute() or ".." in path.parts or not (info.isdir() or info.isfile()):
        raise ValueError("Unsafe archive path or member type")
    if path.suffix.lower() in {".pem", ".key", ".pfx", ".ulf", ".env"} or path.name in {
        "UnityEntitlementLicense.xml", "credentials", "secrets.json", ".git-credentials"}:
        raise ValueError("Private file in archive")
    return tarfile.data_filter(info, destination)


def groups(name):
    # The global Bee CAS is distinct from the project's Library/Bee build graph.
    if name == "server":
        yield "bee", BEE, (".",)
    for group, items in GROUPS.items():
        yield group, LIBRARY, items


def pack_cache(name, bundle, budget):
    bundle.mkdir(parents=True, exist_ok=True)
    manifest = {}
    raw_budget = MAX_RAW
    for group, root, items in groups(name):
        items = [item for item in items if (root / item).exists()]
        if not items or (group == "bee" and not any(root.iterdir())):
            continue
        if group == "imports" and not {"Artifacts", "ArtifactDB", "SourceAssetDB"}.issubset(items):
            continue
        raw = sum(size(root / item) for item in items)
        if raw > raw_budget or raw + 2 * 1024**3 > shutil.disk_usage(bundle).free:
            note(f"Cache {group} · bỏ qua {raw:,} bytes do giới hạn đĩa")
            continue
        path = bundle / (group + ".tar.zst")
        # Limit input to known generated directories. Never collect package source, logs or licensing state.
        with path.open("wb") as dest:
            subprocess.run(["tar", "--hard-dereference", "--exclude=*.ulf", "--exclude=*.pem",
                            "--exclude=*.key", "--exclude=*.env", "--exclude=*.pfx",
                            "--exclude=UnityEntitlementLicense.xml", "--exclude=.git-credentials",
                            "--exclude=credentials", "--exclude=secrets.json", "-C", root,
                            "-I", "zstd -1 -T2", "-cf", "-", *items], stdout=dest, check=True)
        amount = path.stat().st_size
        keep = amount <= budget
        note(f"Cache {group} · {amount:,} bytes zstd · " + ("giữ" if keep else "bỏ qua do hạn mức"))
        if keep:
            manifest[group] = sha(path)
            budget -= amount
            raw_budget -= raw
        else:
            path.unlink()
    (bundle / "manifest.json").write_text(json.dumps(manifest))
    return bool(manifest)


def unpack_cache(name, bundle):
    manifest = json.loads((bundle / "manifest.json").read_text())
    allowed = {group: (root, items) for group, root, items in groups(name)}
    if not isinstance(manifest, dict) or not manifest or not manifest.keys() <= allowed.keys():
        raise ValueError("Unexpected manifest")
    total = 0
    with tempfile.TemporaryDirectory(dir=bundle.parent) as temp:
        for group, checksum in manifest.items():
            path = bundle / (group + ".tar.zst")
            if path.is_symlink() or sha(path) != checksum:
                raise ValueError("Cache digest mismatch")
            dest = Path(temp) / group
            dest.mkdir()
            with subprocess.Popen(["zstd", "-dc", path], stdout=subprocess.PIPE) as proc:
                with proc.stdout, tarfile.open(fileobj=proc.stdout, mode="r|") as archive:
                    for member in archive:
                        total += member.size
                        if total > MAX_RAW:
                            raise ValueError("Cache exceeds disk reservation")
                        if group != "bee" and Path(member.name).parts[0] not in allowed[group][1]:
                            raise ValueError("Unexpected Library directory")
                        archive.extract(member, dest, filter=safe_member)
                if proc.wait():
                    raise ValueError("Corrupt zstd cache")
        # Only install after verifying every archive. A failed restore must leave a clean project.
        installed = []
        try:
            for group in manifest:
                root = allowed[group][0]
                root.mkdir(parents=True, exist_ok=True)
                for child in (Path(temp) / group).iterdir():
                    target = root / child.name
                    if target.exists() or target.is_symlink():
                        raise FileExistsError(target)
                    child.rename(target)
                    installed.append((child, target))
        except OSError:
            for child, target in reversed(installed):
                target.rename(child)
            raise


def cache_state(clean, primary, matched):
    if clean:
        return "clean"
    if not matched:
        return "miss"
    return "exact" if matched == primary else "fallback"


def restore(name, bundle):
    state = cache_state(os.environ["CLEAN"] == "true", os.environ["PRIMARY"], os.environ["MATCHED"])
    if state in ("exact", "fallback"):
        try:
            unpack_cache(name, bundle)
        except (ValueError, OSError, tarfile.TarError, IndexError, EOFError):
            state = "corrupt"
    out("state", state)
    note(f"Cache **{state}** · tải {size(bundle):,} bytes · Library {size(LIBRARY):,} · Bee {size(BEE):,}")
    if bundle.exists():
        shutil.rmtree(bundle)


def save(name, bundle):
    note(f"Sau build · Library {size(LIBRARY):,} bytes · Bee ngoài {size(BEE):,} bytes")
    if os.environ["CACHE_STATE"] not in ("miss", "fallback"):
        return
    try:
        budget = remaining(name)
        if budget and pack_cache(name, bundle, budget):
            out("save", "true")
            note(f"Đề nghị lưu {size(bundle):,} bytes · ngân sách còn trước khi lưu {budget:,}")
        else:
            note("Không ghi cache mới vì ngân sách hoặc thiếu dữ liệu.")
    except (OSError, KeyError, ValueError, subprocess.SubprocessError):
        note("Không xác minh được ngân sách hoặc không đóng gói được cache. Bỏ qua lưu.")


def validate_player(folder, name):
    if name == "server":
        if not os.access(folder / "HuyenLoServer.x86_64", os.X_OK):
            raise ValueError("Missing server executable")
        if not (folder / "GameAssembly.so").is_file() or not (folder / "HuyenLoServer_Data/il2cpp_data/Metadata/global-metadata.dat").is_file():
            raise ValueError("Expected Linux IL2CPP output")
    else:
        # Validate without compressing an archive that the publish job would have to recreate.
        from deliver import CLIENTS
        CLIENTS[name][2](folder.parent, None, None)


def unpack_players(incoming, dest, jobs, revision):
    expected = {j["folder"] for j in jobs}
    if {p.stem for p in incoming.glob("*.tar")} != expected:
        raise ValueError("Missing or unexpected artifact")
    for job in jobs:
        folder = job["folder"]
        path = incoming / (folder + ".tar")
        if (incoming / (folder + ".sha256")).read_text().strip() != revision + " " + sha(path):
            raise ValueError("Artifact does not match revision or digest")
        with tarfile.open(path, mode="r:") as archive:
            for item in archive:
                if not item.name.startswith(folder + "/") and item.name != folder:
                    raise ValueError("Wrong player directory")
                archive.extract(item, dest, filter=safe_member)
        validate_player(dest / folder, job["name"])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("operation", choices=("identity", "restore", "save", "archive", "unpack"))
    args = parser.parse_args()
    if os.environ.get("RUNNER_ENVIRONMENT") != "github-hosted" or os.environ.get("RUNNER_OS") != "Linux":
        sys.exit("Only supported on GitHub-hosted Linux")
    if args.operation == "unpack":
        jobs = matrix(select(os.environ["TARGET"], os.environ["PREVIOUS"]))
        unpack_players(ROOT / "incoming", PROJECT / "Builds", jobs, os.environ["GITHUB_SHA"])
        return
    name = os.environ["PLAYER"]
    job = matrix({name})[0]
    bundle = Path(os.environ["RUNNER_TEMP"]) / "hl-cache"
    if args.operation == "identity":
        identity(job)
    elif args.operation == "restore":
        restore(name, bundle)
    elif args.operation == "save":
        save(name, bundle)
    else:
        folder = job["folder"]
        validate_player(PROJECT / "Builds" / folder, name)
        path = ROOT / (folder + ".tar")
        subprocess.run(["tar", "-C", PROJECT / "Builds", "--exclude=*DoNotShip*", "-cf", path, folder], check=True)
        (ROOT / (folder + ".sha256")).write_text(os.environ["GITHUB_SHA"] + " " + sha(path))
        note(f"Artifact {folder} · {path.stat().st_size:,} bytes trước khi upload")


if __name__ == "__main__":
    main()
