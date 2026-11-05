import importlib.util
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location("setup_dev", Path(__file__).parents[1] / "setup_dev.py")
setup_dev = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(setup_dev)


@unittest.skipUnless(shutil.which("git") and shutil.which("git-lfs"), "Git and Git LFS are required")
class SetupTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="huyenlo setup ")
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        subprocess.run(["git", "init", "-q", str(self.root)], check=True)
        for name, content in {
            ".githooks/pre-commit": "#!/bin/sh\nexit 0\n",
            ".githooks/pre-push": "#!/bin/sh\nexec git lfs pre-push \"$@\"\n",
            ".agents/skills/sample/SKILL.md": "---\nname: sample\ndescription: fixture\n---\n",
            "apps/client-unity/ProjectSettings/ProjectVersion.txt": "m_EditorVersion: 6000.5.9f1\n",
            "apps/client-unity/ProjectSettings/EditorSettings.asset": "  m_SerializationMode: 2\n",
            "apps/client-unity/ProjectSettings/VersionControlSettings.asset": "  m_Mode: Visible Meta Files\n",
            "Unity custom path/Unity.exe": "fixture executable; no runtime assertion\n",
        }.items():
            path = self.root / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding="utf-8")
        self.editor = self.root / "Unity custom path/Unity.exe"

    def test_setup_twice_and_check_does_not_change_config_or_hooks(self):
        commit_hook = (self.root / ".githooks/pre-commit").read_bytes()
        push_hook = (self.root / ".githooks/pre-push").read_bytes()
        setup_dev.setup(self.root)
        setup_dev.setup(self.root)
        config = (self.root / ".git/config").read_bytes()
        self.assertEqual(setup_dev.check(self.root, self.editor), [])
        self.assertEqual((self.root / ".git/config").read_bytes(), config)
        self.assertEqual((self.root / ".githooks/pre-commit").read_bytes(), commit_hook)
        self.assertEqual((self.root / ".githooks/pre-push").read_bytes(), push_hook)
        self.assertEqual((self.root / ".claude/skills").resolve(), (self.root / ".agents/skills").resolve())
        self.assertEqual(setup_dev.git(self.root, "config", "--local", "--get", "core.hooksPath"), ".githooks")

    def test_preserves_existing_claude_content(self):
        path = self.root / ".claude/skills/personal.txt"
        path.parent.mkdir(parents=True)
        path.write_text("keep", encoding="utf-8")
        config = (self.root / ".git/config").read_bytes()
        with self.assertRaisesRegex(RuntimeError, "another target"):
            setup_dev.setup(self.root)
        self.assertEqual(path.read_text(encoding="utf-8"), "keep")
        self.assertEqual((self.root / ".git/config").read_bytes(), config)

    def test_preserves_custom_hooks(self):
        setup_dev.git(self.root, "config", "--local", "core.hooksPath", "my-hooks")
        with self.assertRaisesRegex(RuntimeError, "refusing to overwrite"):
            setup_dev.setup(self.root)
        self.assertEqual(setup_dev.git(self.root, "config", "--local", "--get", "core.hooksPath"), "my-hooks")

    def test_check_reports_missing_editor_and_settings_without_writing(self):
        setup_dev.setup(self.root)
        settings = self.root / "apps/client-unity/ProjectSettings/EditorSettings.asset"
        settings.write_text("  m_SerializationMode: 0\n", encoding="utf-8")
        config = (self.root / ".git/config").read_bytes()
        errors = setup_dev.check(self.root, self.root / "absent Unity")
        self.assertTrue(any("not found" in error for error in errors), errors)
        self.assertTrue(any("m_SerializationMode: 2" in error for error in errors), errors)
        self.assertEqual((self.root / ".git/config").read_bytes(), config)
        self.assertEqual(settings.read_text(encoding="utf-8"), "  m_SerializationMode: 0\n")


if __name__ == "__main__":
    unittest.main()
