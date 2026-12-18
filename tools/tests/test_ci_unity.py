"""Pure regressions and tiny archive fixtures. No account, Editor or Azure needed."""
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import ci_report
import ci_unity as ci
import deliver
sys.path.pop(0)


class SelectionTests(unittest.TestCase):
    def test_manual_targets_and_subtargets(self):
        self.assertEqual(set(deliver.CLIENTS), {"linux", "macos"})
        self.assertNotIn("windows", deliver.TARGETS)
        with self.assertRaises(ValueError):
            deliver.select("windows", None)
        for target in deliver.TARGETS:
            wanted = {"auto": deliver.ALL, "all": deliver.ALL, "clients": set(deliver.CLIENTS)}
            selection = deliver.select(target, None)
            self.assertEqual(selection, wanted.get(target, {target}))
            self.assertEqual({j["name"] for j in deliver.matrix(selection)}, selection & deliver.JOBS.keys())
        server, linux = deliver.matrix({"server", "linux"})
        self.assertEqual(server["platform"], linux["platform"])
        self.assertEqual((server["backend"], server["subtarget"]), ("il2cpp", "Server"))
        self.assertEqual((linux["backend"], linux["subtarget"]), ("mono", "Player"))
        self.assertEqual(deliver.matrix({"backend", "compose"}), [])

    def test_shared_protocol_and_isolated_edits(self):
        base = deliver.UNITY + "Assets/Gameplay/Runtime/"
        for path in ("Network/Shared/Move.cs", "Online/OnlineConfig.cs"):
            self.assertEqual(deliver.changes([base + path]), deliver.ALL)
        self.assertEqual(deliver.changes([deliver.UNITY + "Assets/GameArt/UI/theme.asset"]), set(deliver.CLIENTS))
        self.assertEqual(deliver.changes([base + "UI/Login.cs"]), set(deliver.CLIENTS))
        self.assertEqual(deliver.changes(["infra/docker/online.compose.yml"]), {"compose"})
        self.assertEqual(deliver.changes(["docs/demo.md", ".github/workflows/delivery.yml"]), set())

    def test_auto_accumulates_commits_and_both_sides_of_rename(self):
        with tempfile.TemporaryDirectory() as folder, patch.object(deliver, "ROOT", Path(folder)):
            def git(*args):
                return subprocess.check_output(["git", *args], cwd=folder, text=True).strip()

            git("init", "-q")
            git("config", "user.email", "unit@example.invalid")
            git("config", "user.name", "Test")
            git("config", "commit.gpgsign", "false")
            root = Path(folder) / deliver.UNITY / "Assets/Gameplay/Runtime/Network"
            before, after = root / "Client/Mở.cs", root / "Server/Moved.cs"
            for f in (before, after):
                f.parent.mkdir(parents=True)
            before.write_bytes(b"move")
            old = Path(folder) / "apps/backend/Dockerfile"
            old.parent.mkdir()
            old.write_bytes(b"delete")
            git("add", ".")
            git("commit", "-qm", "baseline")
            git("tag", "hl-delivered")
            readiness = Path(folder) / deliver.READINESS
            readiness.parent.mkdir(parents=True)
            readiness.write_text("// log")
            git("add", ".")
            git("commit", "-qm", "logging")
            self.assertEqual(deliver.select("auto", "hl-delivered"), {"backend"})
            readiness.write_text("public const int Protocol = 13;")
            git("commit", "-qam", "protocol")
            self.assertEqual(deliver.select("auto", "hl-delivered"), deliver.ALL)
            git("tag", "before-move")
            old.unlink()
            git("commit", "-qam", "delete")
            before.rename(after)
            git("add", "-A")
            git("commit", "-qm", "move")
            self.assertEqual(deliver.select("auto", "hl-delivered"), deliver.ALL)
            self.assertEqual(deliver.select("auto", "before-move"), deliver.ALL)
            self.assertEqual(deliver.select("auto", "HEAD"), set())
            self.assertEqual(deliver.select("linux", "hl-delivered"), {"linux"})

    def test_no_publish_or_tag_on_skips_and_single_targets(self):
        with patch.dict(os.environ, {"HL_REQUIRE_MAIN": "1"}), patch.object(deliver, "require_current"), \
                patch.object(deliver, "output", return_value="abc"), patch.object(deliver, "deploy") as deploy, \
                patch.object(deliver, "advance_tag") as tag, patch.object(deliver, "gh") as release, \
                patch.object(deliver, "package", return_value=[]):
            for target in ["backend", "compose", "server", "linux", "clients"]:
                with patch.object(sys, "argv", ["deliver", target, "--publish"]):
                    deliver.main()
            self.assertEqual(deploy.call_count, 3)
            self.assertEqual(release.call_count, 2)
            tag.assert_not_called()
            with patch.object(sys, "argv", ["deliver", "all", "--publish"]):
                release.side_effect = RuntimeError("upload failed")
                with self.assertRaises(RuntimeError):
                    deliver.main()
                tag.assert_not_called()
                release.side_effect = None
                deliver.main()
                tag.assert_called_once_with("abc", None)

    def test_no_stale_or_non_manual_publish(self):
        env = dict(HL_REQUIRE_MAIN="1", GITHUB_EVENT_NAME="workflow_dispatch",
                   GITHUB_REF="refs/heads/main", GITHUB_SHA="now", HL_MODE="publish")
        with patch.dict(os.environ, env), patch.object(deliver, "output", return_value="now") as output:
            deliver.require_current("now")
            for key, value in (("GITHUB_EVENT_NAME", "push"), ("GITHUB_REF", "refs/heads/other"),
                               ("GITHUB_SHA", "old"), ("HL_MODE", "benchmark")):
                with patch.dict(os.environ, {key: value}), self.assertRaises(SystemExit):
                    deliver.require_current("now")
            output.return_value = "changed"
            with self.assertRaises(SystemExit):
                deliver.require_current("now")
            output.side_effect = ["now", "changed"]
            with self.assertRaises(SystemExit):
                deliver.advance_tag("now", "old")


class UnityCacheTests(unittest.TestCase):
    def test_key_and_fallback_boundaries(self):
        jobs = deliver.matrix(deliver.ALL)
        def key(job=jobs[0], **updates):
            params = dict(version="6000.5.9f1", system="Linux", arch="X64", epoch="1",
                          dependencies="packages+settings", content="asset tree", image="digest")
            return ci.keys(job, **{**params, **updates})

        primary, fallback = key()
        self.assertEqual(len({key(j)[1] for j in jobs}), 3)
        for field in ("version", "system", "arch", "epoch", "dependencies", "image"):
            self.assertNotEqual(key(**{field: "changed"})[1], fallback)
        for field in ("backend", "subtarget", "platform"):
            self.assertNotEqual(key({**jobs[0], field: "other"})[1], fallback)
        for change in ("script", "texture", "meta", "delete"):
            updated, prefix = key(content=change)
            self.assertEqual(prefix, fallback)
            self.assertNotEqual(primary, updated)
            self.assertEqual(ci.cache_state(False, primary, updated), "fallback")
        self.assertEqual(ci.cache_state(False, primary, primary), "exact")
        self.assertEqual(ci.cache_state(False, primary, ""), "miss")
        self.assertEqual(ci.cache_state(True, primary, primary), "clean")
        with self.assertRaises(ValueError):
            key(epoch="evil\nKEY=bad")

    def test_budget_counts_unrelated_and_other_generations(self):
        records = [{"key": "unrelated", "size_in_bytes": 7_000_000_000},
                   {"key": "hl-unity-linux-v0", "size_in_bytes": 1_200_000_000}]
        self.assertEqual(ci.allowance("linux", records, 0), 768_000_000)
        self.assertEqual(ci.allowance("linux", records[1:], 0), 868_000_000)
        self.assertEqual(ci.allowance("server", records, ci.REPO_CAP), 0)

    @unittest.skipUnless(sys.platform == "linux" and shutil.which("zstd"), "GNU tar + zstd")
    def test_cache_round_trip_and_corruption(self):
        with tempfile.TemporaryDirectory() as d, patch.object(ci, "note"):
            library, bee, bundle = (Path(d) / part for part in ("Library", "bee", "bundle"))
            with patch.object(ci, "LIBRARY", library), patch.object(ci, "BEE", bee):
                for f in (library/"ShaderCache/one", library/"Bee/two", library/"ShaderCache/login.ulf",
                          library/"PackageCache/missing", bee/"cas/three", library/"private.key"):
                    f.parent.mkdir(parents=True, exist_ok=True)
                    f.write_bytes(b"one")
                self.assertTrue(ci.pack_cache("server", bundle, 1000000))
                shutil.rmtree(library)
                shutil.rmtree(bee)
                ci.unpack_cache("server", bundle)
                self.assertEqual((library/"ShaderCache/one").read_bytes(), b"one")
                self.assertEqual((bee/"cas/three").read_bytes(), b"one")
                self.assertFalse((library/"ShaderCache/login.ulf").exists())
                self.assertFalse((library/"PackageCache").exists())
                with self.assertRaises(ValueError):
                    ci.unpack_cache("linux", bundle)
                shutil.rmtree(library)
                shutil.rmtree(bee)
                (bundle/"build.tar.zst").write_bytes(b"broken")
                with patch.dict(os.environ, CLEAN="false", PRIMARY="k", MATCHED="k"), patch.object(ci, "out") as out:
                    ci.restore("server", bundle)
                    out.assert_called_with("state", "corrupt")
                self.assertFalse((library/"ShaderCache/one").exists())
                self.assertFalse(bee.exists())

    def test_no_save_for_clean_or_exact_or_broken_cache(self):
        with patch.object(ci, "remaining") as quota, patch.object(ci, "note"), patch.object(ci, "size", return_value=0):
            for state in ("clean", "exact", "corrupt"):
                with patch.dict(os.environ, CACHE_STATE=state):
                    ci.save("linux", Path("unused"))
            quota.assert_not_called()


class ArtifactTests(unittest.TestCase):
    def test_reject_mismatched_and_unsafe_artifacts(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            jobs = deliver.matrix({"server"})
            path, check = root/"Server.tar", root/"Server.sha256"
            with self.assertRaises(ValueError):
                ci.unpack_players(root, root/"out", jobs, "sha")
            with tarfile.open(path, "w") as t:
                member = tarfile.TarInfo("Server/../other")
                t.addfile(member)
            check.write_text("old " + ci.sha(path))
            with self.assertRaisesRegex(ValueError, "revision"):
                ci.unpack_players(root, root/"out", jobs, "sha")
            check.write_text("sha " + ci.sha(path))
            with self.assertRaisesRegex(ValueError, "Unsafe"):
                ci.unpack_players(root, root/"out", jobs, "sha")
            self.assertFalse((root/"out/other").exists())

    def test_reject_mono_server(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d)
            (root/"HuyenLoServer.x86_64").touch(mode=0o755)
            with self.assertRaisesRegex(ValueError, "IL2CPP"):
                ci.validate_player(root, "server")

    def test_summary_uses_numeric_fields_only(self):
        event = {"type":"PlayerBuildInfo", "duration":10000,
                 "steps":[{"description":"Writing asset files", "duration":3000}]}
        report = ci_report.phases("##utp:" + json.dumps(event) + "\nHL_ZONE_EXPORT_MS=1250\n" +
                                  "Pass A (vp, vulkan) finished in 2.50 seconds. Local cache hits 0")
        self.assertEqual(report, {"BuildPlayer":10, "Writing asset files":3, "zone export":1.25,
                                  "shader passes":2.5, "vulkan":2.5})

    def test_only_manual_delivery_has_authority(self):
        workflows = ci.ROOT / ".github/workflows"
        delivery = (workflows/"delivery.yml").read_text()
        self.assertEqual(delivery.split("\non:\n")[1].split("concurrency:")[0].splitlines()[0], "  workflow_dispatch:")
        self.assertNotRegex(delivery, r"(?m)^  (push|pull_request|workflow_run|schedule|workflow_call):")
        self.assertNotIn("HL_UNITY_AUTO", delivery)
        self.assertNotIn("windows", delivery)
        publish = delivery.split("\n  publish:\n", 1)[1]
        for term in ("inputs.mode == 'publish'", "github.event_name == 'workflow_dispatch'",
                     "github.ref == 'refs/heads/main'", "environment: azure", 'HL_REQUIRE_MAIN: "1"'):
            self.assertIn(term, publish)
        self.assertIn("max-parallel: 1", delivery)
        self.assertIn("if: success() && !inputs.clean", delivery)
        self.assertIn("environment: unity-build", delivery)
        self.assertIn("digest-mismatch: error", delivery)
        for action in re.findall(r"uses: ([^ ]+)", delivery):
            self.assertRegex(action.splitlines()[0], r"@[a-f0-9]{40}$")
        ci_text = (workflows/"validate.yml").read_text()
        for event in ("push", "pull_request"):
            self.assertIn(f"  {event}:", ci_text)
        for workflow in workflows.glob("*.y*ml"):
            if workflow.name != "delivery.yml":
                self.assertNotRegex(workflow.read_text(), r"HL_DEPLOY_KEY|environment: azure|--publish|gh release create")
