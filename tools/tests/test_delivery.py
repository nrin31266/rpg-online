from pathlib import Path
import sys
import tempfile
import unittest
import zipfile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from deliver import changes, CLIENTS, select
from online_world import package_windows
sys.path.pop(0)


class DeliveryTests(unittest.TestCase):
    def test_only_affected_components(self):
        net = "apps/game-unity/Assets/Gameplay/Runtime/Network/"
        self.assertEqual(changes(["README.md", "docs/README.md"]), set())
        self.assertEqual(changes([net+"Client/Chat.cs"]), set(CLIENTS))
        self.assertEqual(changes([net+"Server/Sim.cs"]), {"server"})
        self.assertEqual(changes([net+"Shared/Move.cs"]), {"server", "backend", *CLIENTS})
        self.assertEqual(changes(["apps/backend/HuyenLo.Backend/Data/V006.sql"]), {"backend"})
        self.assertEqual(changes(["infra/docker/docker-compose.yml"]), {"compose"})
        tunnel = ["infra/release/images.yml", "infra/release/deploy.sh", "tools/deliver.py",
                  ".github/workflows/delivery.yml", "docs/00-development/deploy-and-release.md"]
        self.assertEqual(changes(tunnel), {"compose"})
        self.assertEqual(changes(tunnel + [net+"Client/Chat.cs"]), {"compose", *CLIENTS})
        self.assertEqual(select("compose", None), {"compose"})
        self.assertEqual(select("auto", None), {"server", "backend", *CLIENTS})
        self.assertEqual(select("clients", None), set(CLIENTS))
        self.assertEqual(select("linux", None), {"linux"})

    def test_windows_release_only_contains_runtime_and_selected_config(self):
        with tempfile.TemporaryDirectory() as folder:
            build = Path(folder)
            root = build / "ClientWindows"
            data = root / "HuyenLo_Data"
            assembly = data / "Managed/HuyenLo.Gameplay.Network.dll"
            assembly.parent.mkdir(parents=True)
            assembly.write_bytes(b"release")
            dll = root / "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"
            dll.parent.mkdir(parents=True)
            dll.touch()
            for name in ("HuyenLo.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe", "secret.key"):
                (root / name).touch()
            config = build / "public.json"
            config.write_bytes(b"{}")
            path = build / "out.zip"
            package_windows(build, config, path)
            with zipfile.ZipFile(path) as z:
                self.assertEqual(len(z.namelist()), 6)
                self.assertNotIn("HuyenLo/secret.key", z.namelist())
                self.assertEqual(z.read("HuyenLo/huyenlo-server.json"), b"{}")
            assembly.write_bytes("HL_CONTROLS".encode("utf-16le"))
            with self.assertRaisesRegex(ValueError, "QA"):
                package_windows(build, config, build / "debug.zip")
