"""Pack the selected mob poses for the local combat arena; never regenerate upstream art."""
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
import mob_ranged


def main():
    verify = "--verify" in sys.argv
    data = mob_study.load()
    if not verify:
        HERE.mkdir(parents=True, exist_ok=True)
    entries = []
    scale_by_id={m["id"]:m["visualScale"] for m in json.loads((HERE/"status/bounds.json").read_text())["mobs"] if "visualScale" in m}

    def sheet(name, images):
        w, h = images[0].size
        result = Image.new("RGBA", (w * 5, h * math.ceil(len(images) / 5)))
        for i, image in enumerate(images):
            assert image.size == (w, h)
            result.paste(image, (i % 5 * w, i // 5 * h))
        path = HERE / name
        if not verify:
            result.save(path)
        assert Image.open(path).convert("RGBA").tobytes() == result.tobytes(), name
        return dict(file=name, width=w, height=h, count=len(images),
                    sha256=hashlib.sha256(path.read_bytes()).hexdigest())

    for mid in (0, 53, 131, 134, 178, 222, 203, 218, 141):
        if mid in (0, 53, 131, 134, 178):
            source = ROOT / f"art/mods/{mid}"
            meta = json.loads((source / "manifest.json").read_text())
            mob = meta.get("mob", {})
            actions = mob.get("actions", meta.get("actions"))
            images = [Image.open(p).convert("RGBA") for p in sorted((source / "sprites").glob("*.png"))]
            w, h = max(im.width for im in images), max(im.height for im in images)
            padded = []
            for image in images:
                canvas = Image.new("RGBA", (w, h))
                canvas.paste(image, ((w-image.width)//2, h-image.height))
                padded.append(canvas)
            images = padded
            origin = [images[0].width / 2, images[0].height]
            if mid == 0:
                origin = meta["post_anchor_px"]
            name = meta.get("game_name", mob.get("game_name", mob.get("name")))
            level = mob.get("game_level", 1)
        else:
            mob = data["selection"][str(mid)]
            images, origin = mob_study.canvases(mob_study.pose_draws(mob))
            actions, name, level = mob["actions"], mob["reference_for"], mob["game_level"]
        entry = dict(id=str(mid), name=name, level=level, boss=mid == 141, dummy=mid == 0,
                     projectile=mid in (53, 131, 134, 178), origin=origin,
                     idle=actions["idle"]["poses"] or [0], move=actions["move"]["poses"] or [0],
                     attack=(actions["attack-a"]["poses"] or [0]) if "attack-a" in actions else [0],
                     reaction=actions["hit"].get("reaction_pose", 1),
                     scale=scale_by_id.get(str(mid),1.15 if mid == 141 else .8 if mid == 203 else 1),
                     effectOffsetX=-75 / 96 if mid == 141 else -1.5)
        if mid == 222:
            existing = json.loads((ROOT / "art-source/mobs/nso-probe/manifest.json").read_text())["mobs"][1]
            entry["main"] = dict(file="nso-222-poses.png", width=existing["cellWidth"], height=existing["cellHeight"], count=existing["poseCount"])
            entry["existing"] = True
        else:
            entry["main"] = sheet(f"mob-{mid}.png", images)
        if mid in (222, 203, 218, 141):
            binding = data["combat_probes"]["bindings"][str(mid)]
            bodies, pieces = mob_ranged.boss_layers(mob, binding["effect_regions"], images, origin)
            effects = []
            for i in range(len(images)):
                effect = Image.new("RGBA", images[i].size)
                for image, position in pieces[i]:
                    effect.alpha_composite(image, (origin[0] + position[0], origin[1] + position[1]))
                effects.append(effect)
            entry["attack"] = binding["attack_samples"]
            if mid == 222:
                entry["bodies"] = dict(entry["main"], file="nso-222-ranged-body.png")
                entry["effects"] = dict(entry["main"], file="nso-222-target-fx.png")
            else:
                entry["bodies"] = sheet(f"mob-{mid}-body.png", bodies)
                entry["effects"] = sheet(f"mob-{mid}-target-fx.png", effects)
        entries.append(entry)
    npcs = json.loads((ROOT / "art/non-map/npc/idle/manifest.json").read_text())
    manifest = dict(ppu=96, mobs=entries, npcs=[dict(id=n["slug"], name=n["name"], frames=n["frames"]) for n in npcs["npcs"]])
    serialized = json.dumps(manifest, ensure_ascii=False, indent=2) + "\n"
    if verify:
        assert (HERE / "manifest.json").read_text() == serialized
    else:
        (HERE / "manifest.json").write_text(serialized)
    assert len(entries) == 9 and sum(e["boss"] for e in entries) == 1 and len(manifest["npcs"]) == 7
    statuses = json.loads((HERE / "status/manifest.json").read_text())
    for entry in statuses["assets"]:
        original = ROOT / entry["source"]
        exported = HERE / "status" / entry["file"]
        imported = ROOT / "apps/client-unity/Assets/GameArt/Probes/CombatArena/Status" / entry["file"]
        assert hashlib.sha256(original.read_bytes()).hexdigest() == entry.get("source_sha256", entry["sha256"]), original
        for path in (exported, imported):
            assert hashlib.sha256(path.read_bytes()).hexdigest() == entry["sha256"], path
        if "crop_xywh" in entry or entry.get("scale"):
            frame=Image.open(original).convert("RGBA")
            if "crop_xywh" in entry:
                x,y,width,height=entry["crop_xywh"]
                frame=frame.crop((x,y,x+width,y+height))
            if entry.get("scale"):
                frame=frame.resize(tuple(n*entry["scale"] for n in frame.size),Image.Resampling.NEAREST)
            assert frame.tobytes()==Image.open(exported).convert("RGBA").tobytes(), exported
    print("PASS: nine selected mobs, only 141 is Boss; seven NPCs; source hashes, exact scaled transparent burn frames and selected status/aura sprites")


if __name__ == "__main__":
    main()
