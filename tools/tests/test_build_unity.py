import os
from pathlib import Path
import plistlib
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import build_unity
sys.path.pop(0)


class UnityBuildTests(unittest.TestCase):
    @staticmethod
    def write_mac_player(bundle, header):
        folder = bundle / "Contents/MacOS"
        folder.mkdir(parents=True)
        (folder.parent / "Info.plist").write_bytes(plistlib.dumps({"CFBundleExecutable": "HuyenLo"}))
        player = folder / "HuyenLo"
        player.write_bytes(bytes.fromhex(header))
        player.chmod(0o755)

    def test_mac_demo_rejects_intel_player(self):
        with tempfile.TemporaryDirectory() as folder:
            bundle = Path(folder) / "HuyenLo.app"
            self.write_mac_player(bundle, "cf fa ed fe 07 00 00 01")
            with self.assertRaisesRegex(ValueError, "ARM64"):
                build_unity.verify_mac_player(bundle)

    def test_player_variants_use_separate_outputs_and_only_qa_enables_smoke(self):
        with tempfile.TemporaryDirectory(prefix="Unity builds ") as folder:
            root = Path(folder)
            editor = root / "Unity Editor"
            editor.touch()
            project = root / "game-unity"
            settings = project / "ProjectSettings"
            settings.mkdir(parents=True)
            (settings / "ProjectVersion.txt").write_text("m_EditorVersion: 6000.5.9f1\n")
            for target, subtarget, method, relative in [
                ("client", "Player", "Client", "Client/HuyenLo.x86_64"),
                ("client-qa", "Player", "Client", "QA/Client/HuyenLo.x86_64"),
                ("client-windows", "Player", "Client", "ClientWindows/HuyenLo.exe"),
                ("client-macos", "Player", "Client", "ClientMac/HuyenLo.app"),
                ("server", "Server", "Server", "Server/HuyenLoServer.x86_64"),
            ]:
                with self.subTest(target=target), patch.dict(os.environ, {
                    "UNITY_EDITOR_PATH": str(editor),
                    "HUYENLO_INTERNAL_SECRET": "fixture",
                    "HUYENLO_JWT_SECRET": "fixture",
                    "HUYENLO_PG_PASSWORD": "fixture",
                    "HUYENLO_SMOKE": "1",
                    "HUYENLO_BUILD_DIR": str(root / "build"),
                }), patch.object(build_unity.subprocess, "run") as run:
                    binary = root / "build" / relative
                    binary.parent.mkdir(parents=True, exist_ok=True)
                    if target == "client-macos":
                        self.write_mac_player(binary, "cf fa ed fe 0c 00 00 01")
                    else:
                        binary.touch()
                    build_unity.build(project, target)
                    argv = run.call_args.args[0]
                    env = run.call_args.kwargs["env"]
                    self.assertTrue(run.call_args.kwargs["check"])
                    self.assertEqual(argv[0], str(editor))
                    self.assertEqual(argv[argv.index("-projectPath") + 1], str(project))
                    self.assertEqual(argv[argv.index("-buildTarget") + 1],
                                     {"client-windows": "Win64", "client-macos": "OSXUniversal"}.get(target, "Linux64"))
                    self.assertEqual(argv[argv.index("-standaloneBuildSubtarget") + 1], subtarget)
                    self.assertEqual(argv[argv.index("-executeMethod") + 1],
                                     f"HuyenLo.Probes.Editor.OnlineBuild.{method}")
                    self.assertEqual(Path(env["HUYENLO_BUILD_DIR"]), binary.parents[1].resolve())
                    for key in ("HUYENLO_INTERNAL_SECRET", "HUYENLO_JWT_SECRET", "HUYENLO_PG_PASSWORD"):
                        self.assertNotIn(key, env)
                    self.assertEqual(env.get("HUYENLO_SMOKE"), "1" if target == "client-qa" else None)
