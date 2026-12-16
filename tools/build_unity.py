"""Build one Linux x86_64 player or Windows x64 client with the shared Unity project's Editor methods."""

import argparse
import os
from pathlib import Path
import subprocess
import sys

from setup_dev import ROOT, editor_path, project_version


def build(project, target):
    editor = editor_path(project_version(project))
    if not editor.is_file():
        raise FileNotFoundError(f"Unity not found at {editor}. Set UNITY_EDITOR_PATH")
    server = target == "server"
    windows = target == "client-windows"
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
    executable = output / {
        "client": "Client/HuyenLo.x86_64",
        "client-qa": "Client/HuyenLo.x86_64",
        "client-windows": "ClientWindows/HuyenLo.exe",
        "server": "Server/HuyenLoServer.x86_64",
    }[target]
    print(f"Building {target} with {editor}. Log: {log}", flush=True)
    subprocess.run([
        str(editor), "-batchmode", "-nographics", "-quit",
        "-projectPath", str(project), "-buildTarget", "Win64" if windows else "Linux64",
        "-standaloneBuildSubtarget", "Server" if server else "Player",
        "-executeMethod", f"HuyenLo.Probes.Editor.OnlineBuild.{method}",
        "-logFile", str(log),
    ], env=env, check=True)
    if not executable.is_file():
        raise FileNotFoundError(f"Missing build output {executable}")
    print(executable)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("target", choices=["client", "client-qa", "client-windows", "server"])
    try:
        build(ROOT / "apps/game-unity", parser.parse_args().target)
    except (OSError, subprocess.CalledProcessError, ValueError) as error:
        sys.exit(str(error))
