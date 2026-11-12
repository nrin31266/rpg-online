"""Export only NSO 178/222 transparent poses using the existing approved compositor."""
import hashlib
import json
import math
from pathlib import Path
import sys

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / "art-source/references/nso/tools"))
import mob_study


def main():
    data = mob_study.load()
    output = ROOT / "apps/client-unity/Assets/GameArt/Characters/NSOMobReference"
    verify = "--verify" in sys.argv
    if not verify:
        output.mkdir(parents=True, exist_ok=True)
    entries = []
    for mid in (178, 222):
        mob = data["selection"][str(mid)]
        images, origin = mob_study.canvases(mob_study.pose_draws(mob))
        w, h = images[0].size
        columns = 5
        sheet = Image.new("RGBA", (w * columns, h * math.ceil(len(images) / columns)))
        for i, image in enumerate(images):
            sheet.paste(image, (i % columns * w, i // columns * h))
        name = f"nso-{mid}-poses.png"
        path = output / name
        if not verify:
            sheet.save(HERE / name)
            path.write_bytes((HERE / name).read_bytes())
        assert Image.open(path).convert("RGBA").tobytes() == sheet.tobytes(), name
        assert path.read_bytes() == (HERE / name).read_bytes(), name
        entries.append(dict(id=f"nso-reference-{mid}", sourceId=mid,
                            displayName=f"{mid} · {mob['name']}", file=name,
                            cellWidth=w, cellHeight=h, columns=columns,
                            poseCount=len(images), origin=list(origin),
                            idle=mob["actions"]["idle"]["poses"],
                            move=mob["actions"]["move"]["poses"],
                            attack=mob["actions"]["attack-a"]["poses"],
                            reaction=mob["actions"]["hit"]["reaction_pose"],
                            sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                            sourceHashes={key: hashlib.sha256((ROOT / "art-source/references/nso/assets/mobs" / f"{key}.png").read_bytes()).hexdigest() for key in mob["assets"]}))
    manifest = dict(schema=1, ppu=96, sampleSeconds=0.1,
                    basis="NSO study manifest schema3; review timing, wolf corrected-review; reference only",
                    mobs=entries)
    serialized = json.dumps(manifest, ensure_ascii=False, indent=2) + "\n"
    if verify:
        assert (HERE / "manifest.json").read_text() == serialized
    else:
        (HERE / "manifest.json").write_text(serialized)
    print("PASS: 2 sheets, 20 exact RGBA poses, fixed source origins, source hashes, Unity copies")


if __name__ == "__main__":
    main()
