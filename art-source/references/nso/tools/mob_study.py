"""Portable selected-mob sheets and simultaneous action grids; review timing only."""

import json
import math
import sys

from PIL import Image, ImageDraw, ImageOps

import build

FOLDER = build.HERE / "mobs/study"
ACTIONS = ("idle", "move", "attack-a", "attack-b", "hit", "death")


def load():
    build.load()
    data = json.loads((FOLDER / "manifest.json").read_text())
    assert data["schema"] == 3 and data["density"] == 3
    assert not (data["assets"].keys() & build.ASSETS["mobs"].keys())
    build.ASSETS["mobs"].update(data["assets"])
    for key in data["assets"]:
        build.asset_image("mobs", key)
    build.ASSETS["ranged"] = data["ranged_assets"]
    for key in data["ranged_assets"]:
        build.asset_image("ranged", key)
    return data


def clean_region(image, entry):
    assert build.pixel_hash(image) == entry["before_rgba_sha256"]
    image = image.copy()
    for x0, y0, x1, y1 in entry["rectangles_density3"]:
        assert 0 <= x0 < x1 <= image.width and 0 <= y0 < y1 <= image.height
        image.paste((0, 0, 0, 0), (x0, y0, x1, y1))
    assert build.pixel_hash(image) == entry["after_rgba_sha256"]
    return image


def pose_draws(mob):
    if not mob["boss"]:
        return [[(build.asset_image("mobs", key), None)] for key in mob["assets"]]
    assert len(mob["assets"]) == 1
    atlas = build.asset_image("mobs", mob["assets"][0])
    pieces = {}
    for region in mob["sprites"]:
        x, y, w, h = [region[k] * 3 for k in ("x", "y", "w", "h")]
        assert w > 0 and h > 0 and 0 <= x < x + w <= atlas.width
        assert 0 <= y < y + h <= atlas.height
        assert region["id"] not in pieces
        image = atlas.crop((x, y, x + w, y + h))
        cleanup = mob.get("region_alpha_cleanup", {}).get(str(region["id"]))
        pieces[region["id"]] = clean_region(image, cleanup) if cleanup else image
    frames = [mob.get("frame_overrides", {}).get(str(i), frame)
              for i, frame in enumerate(mob["frames"])] + list(mob.get("extra_poses", {}).values())
    # Old-format omits flip/onTop; preserve ordered pieces, including interleaved flames.
    assert all(p["flip"] == p["onTop"] == 0 for f in frames for p in f)
    return [[(pieces[p["id"]], (p["dx"] * 3, (p["dy"] - 1) * 3)) for p in frame]
            for frame in frames]


def pose_keys(mob):
    return list(range(len(mob["frames"]) if mob["boss"] else len(mob["assets"]))) + list(mob.get("extra_poses", {}))


def canvases(draws):
    positioned = [[(im, (-(im.width // 2), -im.height) if pos is None else pos)
                   for im, pos in frame] for frame in draws]
    radius = max([0] + [max(-pos[0], pos[0] + im.width)
                        for frame in positioned for im, pos in frame]) + 12
    top = min([0] + [pos[1] for frame in positioned for im, pos in frame]) - 12
    bottom = max([0] + [pos[1] + im.height for frame in positioned for im, pos in frame]) + 12
    images = []
    for frame in positioned:
        image = Image.new("RGBA", (2 * radius + 1, bottom - top))
        for im, (x, y) in frame:
            image.alpha_composite(im, (x + radius, y - top))
        assert image.getbbox(), "Empty composed pose"
        images.append(image)
    return images, (radius, -top)


def panel(image, label, origin, subtitle="", footer=""):
    result = Image.new("RGB", (max(410, image.width + 24), image.height + 100), build.BG)
    draw = ImageDraw.Draw(result)
    draw.text((12, 8), label, font=build.FONT, fill="white")
    draw.text((12, 30), subtitle, font=build.FONT, fill="#b8c7d9")
    result.paste(image, (result.width // 2 - origin[0], 60), image)
    x, y = result.width // 2, origin[1] + 60
    draw.line((x - 7, y, x + 7, y), fill="#718096")
    draw.line((x, y - 3, x, y + 3), fill="#718096")
    draw.text((12, result.height - 25), footer, font=build.FONT, fill="#b8c7d9")
    return result


def loop_unit(sequence):
    """Remove only whole repeated cycles, retaining every hold within a cycle."""
    for n in range(1, len(sequence) + 1):
        if len(sequence) % n == 0 and sequence == sequence[:n] * (len(sequence) // n):
            return sequence[:n]
    raise AssertionError("Empty loop")


def sample(action, tick, idle):
    mode, poses = action["mode"], action["poses"]
    phase = tick % 24
    if mode in ("none", "shared"):
        return None, 0, False
    if mode == "loop":
        return poses[tick % len(poses)], 255, False
    if mode == "reaction":
        if tick % 48 < 24:
            key = action.get("reaction_pose") if phase in (5, 6) else None
            return (poses[tick % len(poses)] if key is None else key), 255, phase in (5, 6)
        attack = action["attack_poses"]
        key = attack[phase - 2] if 2 <= phase < len(attack) + 2 else idle[tick % len(idle)]
        return key, 255, phase == 2 + min(2, len(attack) - 1)
    if mode == "once":
        return (poses[phase - 2] if 2 <= phase < len(poses) + 2 else idle[tick % len(idle)]), 255, False
    assert mode in ("ballistic", "candidate", "break") and len(poses) == 1
    return (idle[tick % len(idle)] if phase < 2 else poses[0]), 255, False


def death_offset(tick, airborne=False, mirrored=False):
    """Review arcs only: pop, one ledge bounce, then fall out; no gameplay physics."""
    t = max(0, tick % 24 - 2)
    landing, floor = (12, 96) if airborne else (8, 0)
    if t <= landing:
        y = floor * t // landing + 3 * t * (t - landing)
    elif t <= landing + 6:
        k = t - landing
        y = floor + 2 * k * (k - 6)
    else:
        y = floor + 36 * (t - landing - 6) ** 2
    return (-9 if mirrored else 9) * t, y


def action_grid(mob, images, origin, tick, mirrored=False):
    poses = dict(zip(pose_keys(mob), images))
    # A common stage preserves pose pivots and gives death room above/below the source sheet.
    stage_size = (max(386, images[0].width), images[0].height + 176)
    stage_origin = (stage_size[0] // 2, origin[1] + 64)
    cells = []
    for name in ACTIONS:
        action = mob["actions"][name]
        key, alpha, flash = sample(action, tick, mob["actions"]["idle"]["poses"])
        image = poses[key].copy() if key is not None else Image.new("RGBA", images[0].size)
        if flash:
            white = Image.new("RGBA", image.size, "white")
            white.putalpha(image.getchannel("A"))
            image = Image.blend(image, white, .65)
        if alpha != 255:
            image.putalpha(image.getchannel("A").point(lambda a: a * alpha // 255))
        if mirrored:
            image = ImageOps.mirror(image)
        stage = Image.new("RGBA", stage_size)
        dx, dy = death_offset(tick, mob.get("type") == 4, mirrored) if action["mode"] == "ballistic" else (0, 0)
        if action["mode"] == "ballistic":
            floor = stage_origin[1] + (96 if mob.get("type") == 4 else 0)
            guide = ImageDraw.Draw(stage)
            a, b = (-160, 36) if mirrored else (-36, 160)
            guide.line((stage_origin[0] + a, floor, stage_origin[0] + b, floor), fill="#526174")
        stage.alpha_composite(image, (stage_origin[0] - origin[0] + dx, 64 + dy))
        detail = f"pose {key} / {'lật' if mirrored else 'gốc'}" if key is not None else (
            "Dùng chung Đánh A" if action["mode"] == "shared" else "Không có động tác riêng")
        if action["mode"] == "reaction":
            detail += " / " + ("Hit khi đi/đứng" if tick % 48 < 24 else "Hit trong đòn, giữ clock")
        cells.append(panel(stage, action["label"], stage_origin, action["basis"], detail))
    w, h = cells[0].size
    grid = Image.new("RGB", (w * 2, h * 3), build.BG)
    for i, cell in enumerate(cells):
        grid.paste(cell, (i % 2 * w, i // 2 * h))
    return grid


def sheet_cells(mid, mob, images, origin):
    return [panel(im, f"{mid} {mob['name']} / pose {key}", origin,
                  "review correction" if str(key) in mob.get("frame_overrides", {}) else
                  "death candidate" if isinstance(key, str) else "source pose / density 3")
            for key, im in zip(pose_keys(mob), images)]


def render(data):
    overview = []
    for mid, mob in data["selection"].items():
        images, origin = canvases(pose_draws(mob))
        cells = sheet_cells(mid, mob, images, origin)
        w, h = cells[0].size
        columns = min(4, len(cells))
        sheet = Image.new("RGB", (w * columns, h * math.ceil(len(cells) / columns)), build.BG)
        for i, cell in enumerate(cells):
            sheet.paste(cell, (i % columns * w, i // columns * h))
        sheet.save(FOLDER / f"{mid}-frames.png")
        period = math.lcm(48, *(len(loop_unit(a["poses"])) for a in mob["actions"].values()
                                if a["mode"] == "loop"))
        frames = [action_grid(mob, images, origin, tick, mirrored)
                  for mirrored in (False, True) for tick in range(period)]
        frames[0].save(FOLDER / f"{mid}-actions.gif", save_all=True, append_images=frames[1:],
                       duration=100, loop=0, disposal=2)
        first = images[0].crop(images[0].getbbox())
        cell = Image.new("RGB", (500, 360), build.BG)
        d = ImageDraw.Draw(cell)
        d.text((12, 8), f"{mid} {mob['name']}", font=build.FONT, fill="white")
        d.text((12, 33), mob["game_name"] + (f" / Lv{mob['game_level']}" if mob["game_level"] else ""), font=build.FONT, fill="#b8c7d9")
        d.text((12, 58), f"{len(mob['assets'])} slots / {len(images)} pose / {len(set(map(build.pixel_hash, images)))} unique", font=build.FONT, fill="#b8c7d9")
        assert first.width <= 476 and first.height <= 250
        cell.paste(first, (250 - first.width // 2, 90), first)
        overview.append(cell)
        mob["rendered_pose_count"] = len(images)
        mob["unique_composed_pixels"] = len(set(map(build.pixel_hash, images)))
        mob["review_sample_count"] = len(frames)
        mob["review_period_samples"] = period
    board = Image.new("RGB", (1500, 360 * math.ceil(len(overview) / 3)), build.BG)
    for i, cell in enumerate(overview):
        board.paste(cell, (i % 3 * 500, i // 3 * 360))
    board.save(FOLDER / "overview.png")
    import mob_ranged
    mob_ranged.render(data)
    record_outputs(data)
    if "53-hl" in data.get("artwork_variants", {}):
        import mob_53_hl
        mob_53_hl.render(mob_53_hl.load())
    if "131-hl" in data.get("artwork_variants", {}):
        import mob_131_hl
        mob_131_hl.render(mob_131_hl.load())
    if "134-hl" in data.get("artwork_variants", {}):
        import mob_134_hl
        mob_134_hl.render(mob_134_hl.load())
    if "178-hl" in data.get("artwork_variants", {}):
        import mob_178_hl
        mob_178_hl.render(mob_178_hl.load())


def reference_outputs(data):
    """NSO reference media only; remake assets have their own provenance manifest."""
    import mob_ranged
    return {"overview.png", "combat-overview.png"} | {
        f"{mid}-{kind}.{ext}" for mid in data["selection"]
        for kind, ext in (("frames", "png"), ("actions", "gif"))
    } | {f"{mid}-combat.gif" for mid in mob_ranged.MODELS}


def record_outputs(data):
    outputs = {}
    for name in sorted(reference_outputs(data)):
        path = FOLDER / name
        with Image.open(path) as im:
            frames, duration = im.n_frames, 0
            for i in range(frames):
                im.seek(i)
                duration += im.info.get("duration", 0)
        outputs[path.name] = {"sha256": build.sha(path.read_bytes()), "frames": frames, "duration_ms": duration}
    data["outputs"] = outputs
    (FOLDER / "manifest.json").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n")


def verify(data):
    used = set()
    assert set(data["selection"]) == {"0", "53", "178", "131", "134", "222", "203", "218", "141", "204"}
    for mid, mob in data["selection"].items():
        images, origin = canvases(pose_draws(mob))
        keys = pose_keys(mob)
        assert len(images) == mob["rendered_pose_count"]
        assert len(set(map(build.pixel_hash, images))) == mob["unique_composed_pixels"]
        used.update(mob["assets"])
        assert set(mob["actions"]) == set(ACTIONS)
        for action in mob["actions"].values():
            assert all(i in keys for i in action["poses"])
            assert all(i in keys for i in action.get("attack_poses", []))
            assert action.get("reaction_pose") is None or action["reaction_pose"] in keys
            assert all(i not in keys for i in action.get("missing_source_poses", []))
        with Image.open(FOLDER / f"{mid}-frames.png") as sheet:
            cells = sheet_cells(mid, mob, images, origin)
            w, h = cells[0].size
            columns = min(4, len(cells))
            for i, cell in enumerate(cells):
                assert sheet.crop((i % columns * w, i // columns * h,
                                   (i % columns + 1) * w, (i // columns + 1) * h)).tobytes() == cell.tobytes()
        with Image.open(FOLDER / f"{mid}-actions.gif") as im:
            assert im.info["loop"] == 0
            duration = 0
            for i in range(im.n_frames):
                im.seek(i)
                im.load()
                duration += im.info["duration"]
            assert duration == mob["review_sample_count"] * 100
    assert set(data["assets"]) <= used
    assert data["source_image_aliases"]["0_1"]["use_asset"] == "0_0"
    for alias in data["source_image_aliases"].values():
        image = build.asset_image("mobs", alias["use_asset"])
        assert list(image.size) == alias["size"] and build.pixel_hash(image) == alias["visible_rgba_sha256"]
    for key, asset in data["assets"].items():
        assert asset["source_sha256"] == asset["sha256"]
        assert asset["source"].endswith(f"/{key}.png")
    import mob_ranged
    assert set(data["outputs"]) == reference_outputs(data)
    assert data["combat_probes"]["models"] == list(mob_ranged.MODELS)
    assert data["combat_probes"]["target_outfits"] == {
        mid: build.BASE_OUTFITS[i % len(build.BASE_OUTFITS)] for i, mid in enumerate(mob_ranged.MODELS)}
    assert set(data["combat_probes"]["bindings"]) == set(mob_ranged.MODELS)
    assert {f"{mid}-combat.gif" for mid in mob_ranged.MODELS} <= data["outputs"].keys()
    assert not any(name.endswith("-ranged.gif") for name in data["outputs"])
    for name, entry in data["outputs"].items():
        assert build.sha((FOLDER / name).read_bytes()) == entry["sha256"], name
        if name.endswith("-combat.gif"):
            with Image.open(FOLDER / name) as im:
                assert im.size == (mob_ranged.WIDTH * 2, mob_ranged.HEIGHT + 60)
                assert im.info["loop"] == 0 and im.n_frames == entry["frames"]
                duration = 0
                for i in range(im.n_frames):
                    im.seek(i)
                    im.load()
                    duration += im.info["duration"]
                assert duration == entry["duration_ms"] == mob_ranged.PERIOD * 2 * 100
    variant_outputs = set()
    variants = data.get("artwork_variants", {})
    assert set(variants) <= {"53-hl", "131-hl", "134-hl", "178-hl"}
    if "53-hl" in variants:
        import mob_53_hl
        assert (build.HERE / variants["53-hl"]["manifest"]).resolve() == mob_53_hl.META
        variant_outputs.update(mob_53_hl.verify()["outputs"])
    if "131-hl" in variants:
        import mob_131_hl
        assert (build.HERE / variants["131-hl"]["manifest"]).resolve() == mob_131_hl.META
        remake = mob_131_hl.verify()
        assert not (variant_outputs & remake["outputs"].keys())
        variant_outputs.update(remake["outputs"])
    if "134-hl" in variants:
        import mob_134_hl
        assert (build.HERE / variants["134-hl"]["manifest"]).resolve() == mob_134_hl.META
        remake = mob_134_hl.verify()
        assert not (variant_outputs & remake["outputs"].keys())
        variant_outputs.update(remake["outputs"])
    if "178-hl" in variants:
        import mob_178_hl
        assert (build.HERE / variants["178-hl"]["manifest"]).resolve() == mob_178_hl.META
        remake = mob_178_hl.verify()
        assert not (variant_outputs & remake["outputs"].keys())
        variant_outputs.update(remake["outputs"])
    assert not (variant_outputs & data["outputs"].keys())
    assert {p.name for p in FOLDER.iterdir() if p.suffix in (".gif", ".png")} == set(data["outputs"]) | variant_outputs
    print(f"PASS selected mobs: {len(data['selection'])} rigs, {sum(v['rendered_pose_count'] for v in data['selection'].values())} poses, "
          f"{len(data['outputs'])} previews; pixels, alpha cleanup, bounds, indices, hashes, timing")


if __name__ == "__main__":
    data = load()
    if "--verify" not in sys.argv:
        render(data)
    verify(data)
