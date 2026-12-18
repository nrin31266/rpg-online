from pathlib import Path
import plistlib
import sys
import tarfile
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from online_world import package_linux, package_macos
sys.path.pop(0)


class LinuxWorldPackageTests(unittest.TestCase):
    def setUp(self):
        workspace = tempfile.TemporaryDirectory()
        self.addCleanup(workspace.cleanup)
        self.root = Path(workspace.name)
        self.client = self.root / "Client"
        self.assembly = self.client / "HuyenLo_Data/Managed/HuyenLo.Gameplay.Network.dll"
        self.assembly.parent.mkdir(parents=True)
        self.assembly.write_bytes(b"release")
        for name in ("HuyenLo.x86_64", "UnityPlayer.so", "libdecor-0.so.0", "libdecor-cairo.so"):
            (self.client / name).touch(mode=0o755)
        self.config = self.root / "huyenlo-server.json"
        self.config.write_bytes(b'{"world":"selected"}')
        self.archive = self.root / "game.tar.gz"

    def package(self):
        package_linux(self.root, self.config, self.archive)

    def test_only_release_runtime_and_selected_config(self):
        for name in ("gm.json", "observer.json", "huyenlo-server.json", "Burst_DoNotShip", "FishNet.SDK.Id"):
            (self.client / name).write_text("old")
        self.package()
        with tarfile.open(self.archive) as tar:
            self.assertEqual(len(tar.getnames()), 6)
            self.assertEqual(tar.extractfile("HuyenLo/huyenlo-server.json").read(), self.config.read_bytes())
            self.assertTrue(tar.getmember("HuyenLo/HuyenLo.x86_64").mode & 0o100)
        with self.assertRaises(FileExistsError):
            self.package()

    def test_linux_launcher_is_executable_even_without_posix_metadata(self):
        get_info = tarfile.TarFile.gettarinfo

        def windows_info(archive, *args, **kwargs):
            info = get_info(archive, *args, **kwargs)
            info.mode = 0o666
            return info

        with patch.object(tarfile.TarFile, "gettarinfo", windows_info):
            self.package()
        with tarfile.open(self.archive) as tar:
            self.assertEqual(tar.getmember("HuyenLo/HuyenLo.x86_64").mode, 0o755)
            self.assertEqual([p.name for p in tar if p.mode & 0o111], ["HuyenLo/HuyenLo.x86_64"])

    def test_rejects_qa_and_private_data(self):
        self.assembly.write_bytes("HL_CONTROLS".encode("utf-16le"))
        with self.assertRaisesRegex(ValueError, "QA"):
            self.package()
        self.assembly.write_bytes(b"release")
        (self.assembly.parent / "leaf.key").touch()
        with self.assertRaisesRegex(ValueError, "private"):
            self.package()
        self.assertFalse(self.archive.exists())

    def test_rejects_links_and_partial_builds(self):
        (self.client / "UnityPlayer.so").unlink()
        with self.assertRaisesRegex(ValueError, "Missing"):
            self.package()
        (self.client / "UnityPlayer.so").symlink_to(self.config)
        with self.assertRaisesRegex(ValueError, "link"):
            self.package()
        self.assertFalse(self.archive.exists())

    def test_mac_demo_keeps_world_outside_arm64_bundle_and_excludes_operator_files(self):
        client = self.root / "ClientMac"
        contents = client / "HuyenLo.app/Contents"
        launcher = contents / "MacOS/HuyenLo"
        framework = contents / "Frameworks/UnityPlayer.dylib"
        network = contents / "Resources/Data/Managed/HuyenLo.Gameplay.Network.dll"
        for file in (launcher, framework, network):
            file.parent.mkdir(parents=True)
            file.touch()
        launcher.write_bytes(bytes.fromhex("cf fa ed fe 0c 00 00 01"))
        launcher.chmod(0o755)
        (contents / "Info.plist").write_bytes(plistlib.dumps({"CFBundleExecutable": launcher.name}))
        (client / "gm.json").touch()
        (client / "huyenlo-server.json").write_text("old")
        package_macos(self.root, self.config, self.archive)
        with tarfile.open(self.archive) as tar:
            self.assertEqual(len(tar.getnames()), 5)
            self.assertEqual(tar.extractfile("HuyenLo/huyenlo-server.json").read(), self.config.read_bytes())
            self.assertEqual(tar.extractfile("HuyenLo/HuyenLo.app/Contents/MacOS/HuyenLo").read(),
                             launcher.read_bytes())
        (contents / "Resources/observer.json").touch()
        with self.assertRaisesRegex(ValueError, "private"):
            package_macos(self.root, self.config, self.root / "bad.tar.gz")
