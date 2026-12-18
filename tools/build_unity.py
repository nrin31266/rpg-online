"""Build one desktop client or Linux Dedicated from the shared Unity project."""

import argparse
import os
from pathlib import Path
import plistlib
import subprocess
import sys

from setup_dev import ROOT, editor_path, project_version

TARGETS = {
    "client": ("Linux64", "Client/HuyenLo.x86_64"),
    "client-qa": ("Linux64", "Client/HuyenLo.x86_64"),
    "client-windows": ("Win64", "ClientWindows/HuyenLo.exe"),
    "client-macos": ("OSXUniversal", "ClientMac/HuyenLo.app"),
    "server": ("Linux64", "Server/HuyenLoServer.x86_64"),
}


def verify_mac_player(bundle):
    contents = bundle / "Contents"
    with (contents / "Info.plist").open("rb") as stream:
        name = plistlib.load(stream).get("CFBundleExecutable")
    if not name or Path(name).name != name:
        raise ValueError("Missing macOS player name in Info.plist")
    binary = contents / "MacOS" / name
    with binary.open("rb") as stream:
        # 64-bit little-endian Mach-O, CPU_TYPE_ARM64. This demo targets Apple silicon only.
        if stream.read(8) != bytes.fromhex("cf fa ed fe 0c 00 00 01"):
            raise ValueError("Expected an Apple silicon ARM64 player")
    if os.name != "nt" and not os.access(binary, os.X_OK):
        raise ValueError("macOS player is missing execute permission")


def build(project, target):
    editor = editor_path(project_version(project))
    if not editor.is_file():
        raise FileNotFoundError(f"Unity not found at {editor}. Set UNITY_EDITOR_PATH")
    server = target == "server"
    platform, relative = TARGETS[target]
    env = os.environ.copy()
    for key in ("HUYENLO_INTERNAL_SECRET", "HUYENLO_JWT_SECRET", "HUYENLO_PG_PASSWORD"):
        env.pop(key, None)
    env.pop("HUYENLO_SMOKE", None)
    output = Path(env.get("HUYENLO_BUILD_DIR") or project / "Builds").resolve()
    if target == "client-qa":
        env["HUYENLO_SMOKE"] = "1"
        output /= "QA"
    output.mkdir(parents=True, exist_ok=True)
    env["HUYENLO_BUILD_DIR"] = str(output)
    log = output / f"build-{target}.log"
    method = "Server" if server else "Client"
    executable = output / relative
    print(f"Building {target} with {editor}. Log: {log}", flush=True)
    subprocess.run([
        str(editor), "-batchmode", "-nographics", "-quit",
        "-projectPath", str(project), "-buildTarget", platform,
        "-standaloneBuildSubtarget", "Server" if server else "Player",
        "-executeMethod", f"HuyenLo.Probes.Editor.OnlineBuild.{method}",
        "-logFile", str(log),
    ], env=env, check=True)
    if target == "client-macos":
        verify_mac_player(executable)
    elif not executable.is_file():
        raise FileNotFoundError(f"Missing build output {executable}")
    print(executable)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("target", choices=TARGETS)
    try:
        build(ROOT / "apps/game-unity", parser.parse_args().target)
    except (OSError, subprocess.CalledProcessError, ValueError) as error:
        sys.exit(str(error))
