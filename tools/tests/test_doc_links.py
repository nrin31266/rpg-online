import importlib.util
from pathlib import Path
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location("check_doc_links", Path(__file__).parents[1] / "check_doc_links.py")
checker = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(checker)


class DocumentationTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="huyenlo docs ")
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / "docs").mkdir()

    def write(self, name, content):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(content, encoding="utf-8")

    def test_new_instruction_sources_and_claude_import_are_checked(self):
        self.write("README.md", "[Docs](docs/README.md#kiểm-chứng)\n")
        self.write("docs/README.md", "# Kiểm chứng\n")
        self.write("AGENTS.md", "[Missing](docs/missing.md)\n")
        self.write("CLAUDE.md", "@AGENTS.md\n")
        self.write(".agents/skills/UPSTREAM.md", "[Wrong](../../docs/README.md#absent)\n")
        result = checker.scan(self.root)
        self.assertEqual(result["links_checked"], 4)
        self.assertEqual(result["missing_files"], 1)
        self.assertEqual(result["broken_anchors"], 1)
        self.assertEqual({item["file"] for item in result["errors"]}, {"AGENTS.md", ".agents/skills/UPSTREAM.md"})

    def test_explicit_anchor_and_duplicate_heading(self):
        self.write("README.md", "[Old result](docs/fixtures/probe.md#run-1)\n")
        self.write("docs/fixtures/probe.md", '<a id="run-1"></a>\n# Kết quả\n# Kết quả\n')
        self.write("docs/README.md", "[Duplicate](fixtures/probe.md#kết-quả-1)\n")
        result = checker.scan(self.root)
        self.assertEqual(result["errors"], [])
        self.assertEqual(result["links_checked"], 2)

    def test_broken_claude_import_is_not_silently_skipped(self):
        self.write("CLAUDE.md", "@absent.md\n")
        result = checker.scan(self.root)
        self.assertEqual(result["missing_files"], 1)
        self.assertEqual(result["errors"][0]["target"], "absent.md")


if __name__ == "__main__":
    unittest.main()
