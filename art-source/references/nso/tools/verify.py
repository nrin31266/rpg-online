"""Check shared previews and Aseprite round trips without the local research folder."""

import json
from pathlib import Path
import re
import subprocess
import tempfile

from PIL import Image

import build
import mob_study
from build import HERE, pixel_hash, sha


def main():
    data = json.loads((HERE / "manifest.json").read_text())
    build.load()
    assert set(data["assets"]) == {"fragments", "mobs"}
    assert len(data["assets"]["fragments"]) == 191 and len(data["assets"]["mobs"]) == 10
    asset_paths = set()
    for group, entries in data["assets"].items():
        for key, entry in entries.items():
            build.asset_image(group, key)
            assert data["sources_sha256"][entry["source"]] == entry["source_sha256"]
            asset_paths.add(entry["file"])
    study = mob_study.load()
    mob_study.verify(study)
    asset_paths.update(entry["file"] for entry in study["assets"].values())
    asset_paths.update(entry["file"] for entry in study["ranged_assets"].values())
    assert asset_paths == {str(p.relative_to(HERE)) for p in (HERE / "assets").rglob("*.png")}
    print(f"PASS {len(asset_paths)} selected source PNGs: hashes, dimensions, provenance, no extra/missing files")
    assert data["density"] == data["coordinate_scale"] == 3
    assert len(data["poses"]) == 30 and data["head_parts"] == [2, 23, 24, 25]
    assert set(map(int, data["actions"])) == {0, 1, 2, 3, 4, 5, 16, 17, 18, 19, 20, 35, 37, 38, 40, 45, 46, 50, 52, 55, 58, 61, 64, 67}
    assert sum(a["weapon"] == 12 for a in data["actions"].values()) == 12
    assert sum(a["weapon"] == 14 for a in data["actions"].values()) == 12
    assert data["skill_scope"]["max_unlock_level"] == 100
    assert all(a["unlock_level"] <= 100 for a in data["actions"].values())
    assert data["skill_scope"]["excluded_paints"] == [70, 73]
    assert data["actions"]["52"]["preview"] == data["actions"]["55"]["preview"]
    assert data["actions"]["58"]["target_feet"] == [[759, 600]]
    assert data["actions"]["64"]["target_feet"] == [[831, 600]]
    assert data["actions"]["67"]["target_feet"] == [[885, 600]]
    assert set(data["skill_scope"]["unpainted_templates"]) == {"2", "8", "29", "35", "55"}
    assert len(data["encounters"]) == 6 and set(data["mob_selection"]) == {"0", "53", "178", "134"}
    assert data["mob_selection"]["178"]["review_cycle"] == [0, 1, 2, 3]
    assert set(data["alpha_exceptions"]) == {"222", "247", "248", "250", "301", "878", "1038"}
    assert {pid for pid, a in data["actions"].items() if not a["fly"]} == {"52", "55", "58", "61", "64", "67"}
    for action in data["actions"].values():
        master = data["masters"]["sword" if action["weapon"] == 12 else "bow"]
        fly_tag = action["tag"] + "-fly"
        assert (fly_tag in {t["name"] for t in master["tags"]}) == bool(action["fly"])
        if action["fly"]:
            fly = action["fly_preview"]
            assert fly["branch"] == "fly" and fly["source_origin"] == [480, 528] and fly["ground_y"] == 600
            if action["type"] == 1:
                assert action["source_origin"] == [480, 600]
                lift = 72 if action["weapon"] == 12 else 0
                assert fly["target_feet"] == [[x, y - lift] for x, y in action["target_feet"]]
                assert fly["target_context"] == ("Raised platform guide; no auto-lift mechanic" if lift else "World-position fixture")
                assert fly["release_steps"] == [n for n, s in enumerate(action["fly"]) if s["arrowId"]]
                assert fly["impact_steps"][0] == fly["contact_step"]
                if fly["release_steps"]:
                    assert fly["target_aim"] == action["target_aim"] == [750, 555]
            else:
                assert fly["targets"] == 0 and fly["contact_step"] is None
        else:
            assert action["fly_preview"]["available"] is False
        if action["type"] != 1:
            assert action["targets"] == 0 and action["contact_step"] is None
    for name, expected in data["outputs"].items():
        path = HERE / name
        assert path.is_file() and sha(path.read_bytes()) == expected["sha256"], name
        if path.suffix == ".gif":
            with Image.open(path) as gif:
                assert gif.n_frames == expected["frames"], name
                duration = 0
                for n in range(gif.n_frames):
                    gif.seek(n)
                    gif.load()
                    duration += gif.info["duration"]
                assert duration == expected["duration_ms"] and gif.info["loop"] == 0, name
    media = {str(p.relative_to(HERE)) for folder in ("character", "combat", "mobs", "editable")
             for p in (HERE / folder).iterdir() if p.is_file()}
    assert media == set(data["outputs"]), ("Unselected/missing outputs", media ^ set(data["outputs"]))
    assert len(media) == 45 and sum(name.endswith(".gif") for name in media) == 33
    assert "combat/kage-bunshin-55.gif" not in media
    for path in (HERE / "README.md", HERE / "SOURCE.md"):
        for target in re.findall(r"\[[^\]\n]*\]\(([^)\s]+)\)", path.read_text()):
            if "://" not in target:
                assert (path.parent / target.split("#")[0]).exists(), (path, target)
    with tempfile.TemporaryDirectory(prefix="nso-roundtrip-") as temp:
        for name, expected in data["masters"].items():
            sheet, metadata = Path(temp) / "sheet.png", Path(temp) / "sheet.json"
            # Export bounded chunks: a full skill sheet can exceed Pillow's image safety limit.
            subprocess.run(["aseprite", "--batch", "--frame-range", "0,0", str(HERE / expected["file"]),
                "--data", str(metadata), "--list-tags", "--list-layers",
                "--sheet", str(sheet), "--sheet-columns", "8"],
                check=True, capture_output=True)
            meta = json.loads(metadata.read_text())
            assert [x["name"] for x in meta["meta"]["layers"]] == expected["layers"]
            assert [{k: t[k] for k in ("name", "from", "to")} for t in meta["meta"]["frameTags"]] == expected["tags"]
            count = len(expected["durations"])
            for start in range(0, count, 16):
                end = min(start + 15, count - 1)
                subprocess.run(["aseprite", "--batch", "--frame-range", f"{start},{end}", str(HERE / expected["file"]),
                    "--sheet", str(sheet), "--sheet-columns", "4",
                    "--data", str(metadata)], check=True, capture_output=True)
                records = list(json.loads(metadata.read_text())["frames"].values())
                assert [f["duration"] for f in records] == expected["durations"][start:end + 1]
                with Image.open(sheet) as image:
                    for n, f in enumerate(records, start):
                        r = f["frame"]
                        im = image.crop((r["x"], r["y"], r["x"] + r["w"], r["y"] + r["h"]))
                        assert list(im.size) == expected["canvas"]
                        assert pixel_hash(im) == expected["frame_rgba_sha256"][n], (name, n, "alpha/visible RGB round trip")
            print(f"PASS {name}: {count} frames, layers, tags, timing, exact alpha/visible RGB")
    print(f"PASS {len(data['outputs'])} shared files, all GIF frames decoded, coverage and documentation links")


if __name__ == "__main__":
    main()
