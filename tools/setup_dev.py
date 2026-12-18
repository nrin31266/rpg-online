#!/usr/bin/env python3
"""Set up repo-local Git/LFS and shared Claude skills; --check never writes."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]


def git(root, *args, optional=False):
    result = subprocess.run(
        ["git", "-C", str(root), *args], capture_output=True, text=True, encoding="utf-8"
    )
    if result.returncode and not (optional and result.returncode == 1):
        raise RuntimeError(result.stderr.strip() or "Git command failed")
    return result.stdout.strip()


def claude_link(root):
    link = root / ".claude/skills"
    target = root / ".agents/skills"
    if (root / ".claude").resolve().parent != root.resolve():
        raise RuntimeError(".claude must be inside this checkout; refusing to write elsewhere")
    if os.path.lexists(link) and link.resolve() != target.resolve():
        raise RuntimeError(".claude/skills already exists with another target; move it yourself first")
    return link, target


def setup(root):
    if not shutil.which("git") or not shutil.which("git-lfs"):
        raise RuntimeError("Install Git and Git LFS, then run setup again")
    if Path(git(root, "rev-parse", "--show-toplevel")).resolve() != root.resolve():
        raise RuntimeError("Run setup against the repository root")
    for relative in [".githooks/pre-commit", ".githooks/pre-push", ".agents/skills"]:
        if not (root / relative).exists():
            raise RuntimeError(f"Missing {relative}; restore the checkout first")
    link, target = claude_link(root)
    hooks = git(root, "config", "--local", "--get", "core.hooksPath", optional=True)
    if hooks and hooks != ".githooks":
        raise RuntimeError(f"Local core.hooksPath is {hooks!r}; refusing to overwrite it")
    # Hooks are versioned in .githooks; LFS must only install local filters.
    git(root, "lfs", "install", "--local", "--skip-repo")
    git(root, "config", "--local", "core.hooksPath", ".githooks")
    if not os.path.lexists(link):
        link.parent.mkdir(exist_ok=True)
        if os.name == "nt":
            subprocess.run(
                ["cmd", "/d", "/c", "mklink", "/J", str(link), str(target)],
                check=True, capture_output=True, text=True,
            )
        else:
            link.symlink_to("../.agents/skills", target_is_directory=True)


def editor_path(version, override=None):
    explicit = override or os.environ.get("UNITY_EDITOR_PATH")
    if explicit:
        return Path(explicit).expanduser()
    if os.name == "nt":
        return Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor" / version / "Editor/Unity.exe"
    if sys.platform == "darwin":
        return Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
    return Path.home() / "Unity/Hub/Editor" / version / "Editor/Unity"


def project_version(project):
    for line in (project / "ProjectSettings/ProjectVersion.txt").read_text().splitlines():
        if line.startswith("m_EditorVersion:"):
            return line.split(":", 1)[1].strip()
    raise ValueError("Missing m_EditorVersion in ProjectVersion.txt")


def check(root, unity_editor=None):
    errors = []
    if sys.version_info < (3, 10):
        errors.append("Python 3.10+ is required")
    for tool in ["git", "git-lfs"]:
        if not shutil.which(tool):
            errors.append(f"Missing {tool}; see docs/00-development/setup.md")
    if errors:
        return errors
    try:
        link, target = claude_link(root)
        if not link.is_dir() or link.resolve() != target.resolve():
            errors.append("Claude skills link missing; run python tools/setup_dev.py")
        if not target.is_dir() or not any(target.glob("*/SKILL.md")):
            errors.append("Repository skills missing; restore .agents/skills from Git")
        if git(root, "config", "--local", "--get", "core.hooksPath", optional=True) != ".githooks":
            errors.append("Repository hooks not set; run python tools/setup_dev.py")
        if git(root, "config", "--local", "--get", "filter.lfs.process", optional=True) != "git-lfs filter-process":
            errors.append("Local LFS filters not set; run python tools/setup_dev.py")
        project = root / "apps/game-unity"
        version = project_version(project)
        editor = editor_path(version, unity_editor)
        if not editor.is_file():
            errors.append(f"Unity {version} not found at {editor}; use --unity-editor or UNITY_EDITOR_PATH")
        for relative, expected in [
            ("EditorSettings.asset", "m_SerializationMode: 2"),
            ("VersionControlSettings.asset", "m_Mode: Visible Meta Files"),
        ]:
            if expected not in (project / "ProjectSettings" / relative).read_text():
                errors.append(f"Unity {relative} must retain {expected}")
    except (OSError, RuntimeError, ValueError) as error:
        errors.append(str(error) or "Unity project metadata is incomplete")
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="read-only environment and setup checks")
    parser.add_argument("--unity-editor", help="Unity executable at a custom installation path")
    args = parser.parse_args()
    if not args.check:
        try:
            setup(ROOT)
        except (OSError, RuntimeError, subprocess.CalledProcessError) as error:
            print(f"Setup failed: {error}", file=sys.stderr)
            return 1
        print("Repo-local Git/LFS and shared Claude skills are ready. Run again with --check.")
        return 0
    errors = check(ROOT, args.unity_editor)
    for error in errors:
        print(f"ERROR: {error}", file=sys.stderr)
    if not errors:
        print("Setup checks passed. Unity import/compile, MCP authentication and gameplay were not tested.")
    return bool(errors)


if __name__ == "__main__":
    sys.exit(main())
