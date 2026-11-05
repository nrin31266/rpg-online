#!/usr/bin/env python3
"""Check first-party Markdown links/anchors and CLAUDE.md imports, without writing."""

import argparse
import json
from pathlib import Path
import re
import sys
import unicodedata
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[1]


def anchors(text):
    ids = set(re.findall(r'<(?:a|[^>]+)\s+[^>]*id=["\']([^"\']+)', text))
    seen = {}
    for heading in re.findall(r"^#{1,6}\s+(.+)$", text, re.M):
        heading = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", heading)
        heading = re.sub(r"<[^>]*>", "", heading)
        slug = "".join(
            c for c in heading.lower()
            if c in "-_ " or unicodedata.category(c)[0] in "LN"
        ).strip().replace(" ", "-")
        n = seen.get(slug, 0)
        seen[slug] = n + 1
        ids.add(slug + ("-" + str(n) if n else ""))
    return ids


def scan(root=ROOT):
    broken = []
    links = 0
    sources = set((root / "docs").rglob("*.md"))
    sources.update(root / name for name in [
        "README.md", "AGENTS.md", "CLAUDE.md", ".agents/skills/UPSTREAM.md",
        ".github/pull_request_template.md", "research/README.md",
    ] if (root / name).is_file())
    for source in sorted(sources):
        text = source.read_text(encoding="utf-8")
        for match in re.finditer(r"\[[^\]\n]*\]\(([^)\s]+)\)", text):
            dest = unquote(match.group(1))
            if re.match(r"^[a-zA-Z][a-zA-Z0-9+.-]*:", dest):
                continue
            links += 1
            path, sep, anchor = dest.partition("#")
            target = source.parent / path if path else source
            kind = None
            if not target.exists():
                kind = "missing_file"
            elif sep and target.suffix == ".md" and anchor not in anchors(target.read_text(encoding="utf-8")):
                kind = "missing_anchor"
            if kind:
                broken.append({"file": source.relative_to(root).as_posix(), "line": text.count("\n", 0, match.start()) + 1, "target": dest, "kind": kind})
        if source.name == "CLAUDE.md":
            for match in re.finditer(r"^@(\S+)\s*$", text, re.M):
                links += 1
                if not (source.parent / match.group(1)).is_file():
                    broken.append({"file": source.relative_to(root).as_posix(), "line": text.count("\n", 0, match.start()) + 1, "target": match.group(1), "kind": "missing_file"})
    return {
        "links_checked": links,
        "broken_anchors": sum(item["kind"] == "missing_anchor" for item in broken),
        "missing_files": sum(item["kind"] == "missing_file" for item in broken),
        "errors": broken,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--json", action="store_true", help="write report JSON to stdout")
    args = parser.parse_args()
    result = scan()
    if args.json:
        print(json.dumps(result, ensure_ascii=False, indent=2))
    else:
        print(f"{result['links_checked']} local links; broken anchors={result['broken_anchors']}; missing files={result['missing_files']}")
        for error in result["errors"]:
            print(f"{error['file']}:{error['line']}: {error['kind']}: {error['target']}")
    return bool(result["errors"])


if __name__ == "__main__":
    sys.exit(main())
