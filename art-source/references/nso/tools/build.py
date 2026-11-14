"""Rebuild the selected NSO study from its shared fragments and manifest; Unity is untouched."""

from functools import cache
import hashlib
import json
from pathlib import Path
import subprocess
import platform

from PIL import Image, ImageDraw, ImageFont, ImageOps, __version__ as PIL_VERSION

HERE = Path(__file__).resolve().parents[1]
WORK = HERE / ".work"
SCALE = 3
ORIGIN = (480, 600)
FLY_ORIGIN = (ORIGIN[0], ORIGIN[1] - 24 * SCALE)  # Fixed review height, not simulated jump physics.
STAGE = (1536, 1024)
ROLES = ["mob", "weapon-back", "lower", "upper", "head", "weapon-action",
         "source-vfx-0", "source-vfx-1", "source-vfx-2", "projectile", "target-impact"]
PAINTS = {0: "sword-basic", 1: "hiyoko", 4: "hihebun", 58: "ikkakujuu",
          16: "bow-basic", 20: "chousoukinkinsa", 50: "furoozunkyuusen"}
MOBS = {0: "Bù nhìn", 53: "Nấm độc", 178: "Sói xanh", 134: "Huyền nhãn phong"}
# User-directed review aim in mirrored encounter sprites: chest/face, not the client's lower quarter.
AIM_OFFSETS = {0: (0, -45), 53: (-12, -21), 178: (-36, -36), 134: (-9, -36)}
# Review correction: source wolf cycle 0..4 mixes reaction/death 4 into locomotion.
MOB_CYCLES = {0: (0, 0, 0, 0), 53: (1, 1, 0, 0), 178: (0, 1, 2, 3), 134: (1, 1, 0, 0)}
BG = "#202633"
try:
    FONT = ImageFont.truetype("/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf", 15)
except OSError:
    FONT = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 15)
SOURCES, EXCEPTIONS, OUTPUTS, MASTERS, ASSETS = {}, {}, {}, {}, {}
TEMPLATES = {}
UNPAINTED = {}
OUTFITS = {"default": {"upper": 1, "lower": 0, "name": "Bộ trắng gốc"},
           "A1": {"upper": 7, "lower": 8, "name": "Lam võ phục"},
           "A7": {"upper": 197, "lower": 198, "name": "Thái Dương Cốt Ngọc"}}
BASE_OUTFITS = tuple(OUTFITS)
for upper in BASE_OUTFITS:
    for lower in BASE_OUTFITS:
        if upper != lower:
            OUTFITS[f"{upper}-{lower}"] = {"upper": OUTFITS[upper]["upper"], "lower": OUTFITS[lower]["lower"],
                                         "name": f"Upper {upper} + Lower {lower}"}
# nameDN sine lookup and nameCS direction bins, not a floating-point approximation.
SINE = [0,18,36,54,71,89,107,125,143,160,178,195,213,230,248,265,282,299,316,333,350,367,384,400,416,433,449,465,481,496,512,527,543,558,573,587,602,616,630,644,658,672,685,698,711,724,737,749,761,773,784,796,807,818,828,839,849,859,868,878,887,896,904,912,920,928,935,943,949,956,962,968,974,979,984,989,994,998,1002,1005,1008,1011,1014,1016,1018,1020,1022,1023,1023,1024,1024]
ANGLE_BINS = [0,15,37,52,75,105,127,142,165,195,217,232,255,285,307,322,345,370]
TRANSFORMS = [0,0,0,7,6,6,6,2,2,3,3,4,5,5,5,1]


def sha(data):
    return hashlib.sha256(data).hexdigest()


def load():
    data = json.loads((HERE / "manifest.json").read_text())
    ASSETS.update(data["assets"])
    SOURCES.update(data["sources_sha256"])
    EXCEPTIONS.update(data["alpha_exceptions"])
    UNPAINTED.update(data["skill_scope"]["unpainted_templates"])
    PAINTS.clear()
    PAINTS.update({int(pid): action["tag"] for pid, action in data["actions"].items()})
    TEMPLATES.update({int(pid): {k: action[k] for k in ("class", "name", "type", "unlock_level", "weapon")}
                      for pid, action in data["actions"].items()})
    skills = {int(pid): {k: action[k] for k in ("skill_id", "impact", "num_eff", "stand", "fly")}
              for pid, action in data["actions"].items()}
    mobs = {int(mid): {k: mob[k] for k in ("name", "type", "type_fly", "image_count")}
            for mid, mob in data["mob_selection"].items()}
    poses = json.loads((HERE / "tools/pose-table.json").read_text())
    assert poses == data["poses"] and len(poses) == 30
    assert set(PAINTS) == {0, 1, 2, 3, 4, 5, 16, 17, 18, 19, 20, 35, 37, 38, 40, 45, 46, 50, 52, 55, 58, 61, 64, 67}
    assert set(mobs) == set(MOBS)
    return (poses, {int(k): v for k, v in data["parts"].items()},
            {int(k): v for k, v in data["effects"].items()},
            {int(k): v for k, v in data["arrows"].items()}, skills, mobs)


def asset_image(group, key):
    entry = ASSETS[group][str(key)]
    path = (HERE / entry["file"]).resolve()
    assert path.is_relative_to((HERE / "assets" / group).resolve()), entry["file"]
    assert sha(path.read_bytes()) == entry["sha256"], ("Asset hash mismatch", entry["file"])
    with Image.open(path) as image:
        assert list(image.size) == entry["size"], entry["file"]
        return image.convert("RGBA")


@cache
def fragment(image_id):
    return asset_image("fragments", image_id)


def pixel_hash(im):
    rgba = im.convert("RGBA")
    rgba.paste((0, 0, 0, 0), (0, 0), rgba.getchannel("A").point(lambda a: 255 if a == 0 else 0))
    return sha(rgba.tobytes())


def add(frame, role, image_id, x, y, center=False):
    im = fragment(image_id)
    if not im.getbbox():
        return
    if center:
        x, y = x - im.width // 2, y - im.height // 2
    frame["draws"].append({"role": role, "image": image_id, "x": x, "y": y})


def actor(pose, poses, parts, head=23, weapon=12, origin=ORIGIN, outfit="default"):
    # Source 8..11 bakes the orange body into Head; hold the selected outfit's ascent pose instead.
    render_pose = 7 if outfit != "default" and pose in (8, 9, 10, 11) else pose
    frame = {"pose": pose, "render_pose": render_pose, "head": head, "weapon": weapon,
             "outfit": outfit, "duration": 100, "draws": []}
    for role, ch, part_id in (("weapon-back", 3, weapon), ("lower", 1, OUTFITS[outfit]["lower"]),
                              ("upper", 2, OUTFITS[outfit]["upper"]), ("head", 0, head)):
        index, dx, dy = poses[render_pose][ch]
        p = parts[part_id][1][index]
        add(frame, role, p["id"], origin[0] + (dx + p["dx"]) * SCALE,
            origin[1] + (-dy + p["dy"]) * SCALE)
    return frame


def action(pid, poses, parts, effects, skills, branch="stand", outfit="default"):
    active, frames = {}, []
    origin = FLY_ORIGIN if branch == "fly" else ORIGIN
    entries = skills[pid][branch]
    step = 0
    while step < len(entries) or active:
        entry = entries[step] if step < len(entries) else None
        pose = entry["status"] if entry else entries[-1]["status"]
        if not entry and pid == 2 and branch == "fly":
            # shortcut: Fly omits the final swing poses; map its Stand tail 17..20 to air 26..29 for art review.
            pose = skills[pid]["stand"][min(step, len(skills[pid]["stand"]) - 1)]["status"] + 9
        frame = actor(pose, poses, parts, weapon=TEMPLATES[pid]["weapon"], origin=origin, outfit=outfit)
        frame["source_step"] = step if entry else None
        if entry:
            for ch in range(3):
                if entry[f"effS{ch}Id"]:
                    active[ch] = {"id": entry[f"effS{ch}Id"], "index": 0, "dx": 0, "dy": 0}
                    if pid == 46 and branch == "fly" and entry[f"effS{ch}Id"] == 94:
                        # Review correction: local Fly zeroes the ring offset; use Stand's forward anchor.
                        active[ch]["dx"], active[ch]["dy"] = 25, -2
        for ch, state in sorted(active.items()):
            if entry:
                for axis in ("dx", "dy"):
                    if state[axis] == 0:
                        state[axis] = entry[f"e{ch}{axis}"]
            sample = effects[state["id"]][state["index"]]
            role = "weapon-action" if ch == 0 and state["id"] in (6, 10, 16, 32) else f"source-vfx-{ch}"
            add(frame, role, sample["id"],
                origin[0] + (state["dx"] + sample["dx"]) * SCALE,
                origin[1] + (state["dy"] + sample["dy"]) * SCALE, True)
            state["index"] += 1
            if state["index"] == len(effects[state["id"]]):
                del active[ch]
        if any(d["role"] == "weapon-action" for d in frame["draws"]):
            frame["draws"] = [d for d in frame["draws"] if d["role"] != "weapon-back"]
        assert not ({d["role"] for d in frame["draws"]} >= {"weapon-action", "weapon-back"})
        frames.append(frame)
        step += 1
        assert step < 200, "Effect lifecycle did not finish"
    return frames


@cache
def mob_image(mid, index):
    return asset_image("mobs", f"{mid}_{index}")


def image_for(draw):
    im = mob_image(*draw["mob"]) if "mob" in draw else fragment(draw["image"])
    if draw.get("transform"):
        im = im.transpose({1: Image.Transpose.FLIP_TOP_BOTTOM, 2: Image.Transpose.FLIP_LEFT_RIGHT,
            3: Image.Transpose.ROTATE_180, 4: Image.Transpose.TRANSPOSE, 5: Image.Transpose.ROTATE_270,
            6: Image.Transpose.ROTATE_90, 7: Image.Transpose.TRANSVERSE}[draw["transform"]])
    return ImageOps.mirror(im) if draw.get("mirror") else im


def mirror(frame):
    draws = []
    for d in frame["draws"]:
        draws.append({**d, "mirror": not d.get("mirror", False),
                      "x": 2 * ORIGIN[0] - d["x"] - image_for(d).width})
    return dict(frame, draws=draws)


def composite(destination, source, xy):
    """Aseprite normal blend: nearest alpha multiply, signed RGB division truncates to zero."""
    x, y = xy
    original = destination.crop((x, y, x + source.width, y + source.height))
    blended = Image.alpha_composite(original, source)
    # Pillow and Aseprite differ at partially transparent overlaps; keep the editor's exact math.
    if source.getchannel("A").histogram()[1:255] != [0] * 254:
        old, new, result = original.load(), source.load(), blended.load()
        for sy in range(source.height):
            for sx in range(source.width):
                sr, sg, sb, sa = new[sx, sy]
                br, bg, bb, ba = old[sx, sy]
                if 0 < sa < 255 and ba:
                    product = ba * sa + 128
                    ra = sa + ba - ((product + (product >> 8)) >> 8)
                    rgb = [b + (1 if s >= b else -1) * (abs(s - b) * sa // ra)
                           for b, s in zip((br, bg, bb), (sr, sg, sb))]
                    result[sx, sy] = (*rgb, ra)
    destination.paste(blended, xy)


def compose(frame, size=STAGE, offset=(0, 0), role=None):
    result = Image.new("RGBA", size)
    for layer in ([role] if role else ROLES):
        for d in frame["draws"]:
            if d["role"] == layer:
                composite(result, image_for(d), (d["x"] - offset[0], d["y"] - offset[1]))
    return result


def bounds(frames):
    boxes = [(d["x"], d["y"], d["x"] + image_for(d).width, d["y"] + image_for(d).height)
             for f in frames for d in f["draws"]]
    return (min(b[0] for b in boxes) - 18, min(b[1] for b in boxes) - 18,
            max(b[2] for b in boxes) + 18, max(b[3] for b in boxes) + 18)


def mob_draw(mid, tick, x, foot):
    cycle = MOB_CYCLES[mid]
    index = cycle[tick % len(cycle)]
    im = mob_image(mid, index)
    return {"role": "mob", "mob": [mid, index], "x": x - im.width // 2, "y": foot - im.height}


def arrow_direction(dx, dy):
    if dx == 0:
        angle = 90 if dy > 0 else 270
    else:
        tangent = abs(dy << 10) // abs(dx)
        angle = next(i for i in range(91) if (2147483647 if SINE[90 - i] == 0 else
                     (SINE[i] << 10) // SINE[90 - i]) >= tangent)
        if dy >= 0 and dx < 0:
            angle = 180 - angle
        if dy < 0 and dx < 0:
            angle += 180
        if dy < 0 and dx >= 0:
            angle = 360 - angle
    index = next(i for i in range(17) if ANGLE_BINS[i] <= angle <= ANGLE_BINS[i + 1])
    index = index if index < 16 else 0
    return [0, 1, 2, 1][index % 4], TRANSFORMS[index]


def target_aim(mid, x, foot):
    dx, dy = AIM_OFFSETS[mid]
    return x + dx, foot + dy


def arrow_path(entry, arrow_ids, mid, x, foot, origin=ORIGIN):
    """nameCS integer motion with a silhouette aim and terminal contact sample for review."""
    px, py = origin[0] // SCALE + entry["adx"], origin[1] // SCALE + entry["ady"]
    tx, ty = (v // SCALE for v in target_aim(mid, x, foot))
    quarter_w, quarter_h = mob_image(mid, 0).width // SCALE // 4, mob_image(mid, 0).height // SCALE // 4
    rx = ry = 0
    path = []
    for age in range(11):
        variant, transform = arrow_direction(tx - px, -(ty - py))
        im = image_for({"image": arrow_ids[variant], "transform": transform})
        path.append({"role": "projectile", "image": arrow_ids[variant], "transform": transform,
                     "x": px * SCALE - im.width // 2, "y": py * SCALE - im.height // 2})
        dx, dy = tx - px, ty - py
        shift = 3 if dx + dy < 60 else 4
        if px != tx:
            if 0 < abs(dx) < 5:
                px = tx
            else:
                rx += dx << 2
                px += rx >> shift
                rx &= 15
        if py != ty:
            if 0 < abs(dy) < 5:
                py = ty
            else:
                ry += dy << 2
                py += ry >> shift
                ry &= 15
        if age + 1 >= 10 or (tx - quarter_w <= px <= tx + quarter_w and ty - quarter_h <= py <= ty + quarter_h):
            path.append(dict(path[-1], x=tx * SCALE - im.width // 2, y=ty * SCALE - im.height // 2))
            return path
    raise AssertionError("Arrow timeout did not resolve")


def encounter(pid, mid, count, poses, parts, effects, arrows, skills, branch="stand", outfit="default"):
    raw = action(pid, poses, parts, effects, skills, branch, outfit=outfit)
    origin = FLY_ORIGIN if branch == "fly" else ORIGIN
    entries = skills[pid][branch]
    releases = [i for i, s in enumerate(entries) if s["arrowId"]]
    ranged = bool(releases)
    # Dragon sample centers at the client's dispatch tick; stage geometry, not a hit rule.
    distance = {58: 279, 64: 351}.get(pid, max(80, mob_image(mid, 0).width // 2 + 36))
    if ranged:
        distance = max(270, max(entries[r]["adx"] for r in releases) * SCALE + 150)
    target_x = ORIGIN[0] + distance
    raised_target = branch == "fly" and TEMPLATES[pid]["weapon"] == 12 and mid != 134
    foot = (origin[1] if raised_target else ORIGIN[1]) - (45 if mid == 134 else 0)
    spacing = max(105, mob_image(mid, 0).width + 12)
    target_xs = [target_x + i * spacing for i in range(count)]
    if ranged:
        flights = {r: arrow_path(entries[r], arrows[entries[r]["arrowId"]], mid, target_x, foot, origin) for r in releases}
        # A new arrowId replaces the previous nameCS instance, including its timeout/accumulators.
        impact_steps = [r + len(flights[r]) for i, r in enumerate(releases)
                        if i == len(releases) - 1 or r + len(flights[r]) <= releases[i + 1]]
        hit = impact_steps[0]
    else:
        contact_steps = []
        target_left = target_x - mob_image(mid, 0).width // 2
        for n, f in enumerate(raw):
            if any((d["role"] == "weapon-action" or d["role"].startswith("source-vfx")) and d["x"] <= target_x
                   and d["x"] + image_for(d).width >= target_left
                   and d["y"] < foot and d["y"] + image_for(d).height > foot - mob_image(mid, 0).height
                   for d in f["draws"]):
                contact_steps.append(n)
        assert contact_steps, (pid, "No artwork reaches target")
        # nameBK.r calls k at aK == length-length/3 when no projectile is active.
        hit = len(entries) - len(entries) // 3
        if pid in (58, 64):
            assert hit in contact_steps, (pid, "Dragon does not reach fixture at source dispatch")
        impact_steps = [hit]
    samples = effects[skills[pid]["impact"]]
    assert samples and all(fragment(s["id"]).getbbox() for s in samples)
    length = max(len(raw), impact_steps[-1] + len(samples)) + 4
    miss, landed = [], []
    for tick in range(length):
        f = raw[tick] if tick < len(raw) else actor(12 if branch == "fly" else 0, poses, parts,
                                                   weapon=TEMPLATES[pid]["weapon"], origin=origin, outfit=outfit)
        empty, target = dict(f, draws=list(f["draws"])), dict(f, draws=list(f["draws"]))
        if raised_target:
            target["target_platform"] = [target_x - mob_image(mid, 0).width // 2 - 12,
                                         target_xs[-1] + mob_image(mid, 0).width // 2 + 12, foot]
        if ranged and tick >= releases[0]:
            release = max(r for r in releases if r <= tick)
            flight = flights[release]
            age = tick - release
            if age < len(flight):
                empty["draws"].append(flight[age])
                target["draws"].append(flight[age])
            else:
                # shortcut: absent-target panel continues the last flight direction for visual comparison.
                empty["draws"].append(dict(flight[-1], x=flight[-1]["x"] + (age - len(flight) + 1) * 36))
        for x in target_xs:
            target["draws"].append(dict(mob_draw(mid, tick, x, foot), mirror=True))
            active_impacts = [at for at in impact_steps if at <= tick]
            impact_at = active_impacts[-1] if active_impacts else None
            if impact_at is not None and tick < impact_at + len(samples):
                sample = samples[tick - impact_at]
                # nameAH/nameBK target painter uses bottom-center at the target foot, no sample offsets.
                impact = fragment(sample["id"])
                add(target, "target-impact", sample["id"], x - impact.width // 2, foot - impact.height)
        # Keep the missed projectile within a fixed review stage after it exits view.
        empty["draws"] = [d for d in empty["draws"] if d["role"] != "projectile" or d["x"] < target_x + count * 105 + 100]
        miss.append(empty)
        landed.append(target)
    assert all(not any(d["role"] == "target-impact" for d in f["draws"]) for f in landed[:hit])
    assert any(d["role"] == "target-impact" for d in landed[hit]["draws"])
    if ranged:
        assert all(not any(d["role"] == "projectile" for d in f["draws"]) for f in landed[impact_steps[-1]:])
    return miss, landed, {"paint": pid, "mob": mid, "targets": count, "outfit": outfit,
        "release_steps": releases, "contact_step": hit, "impact_steps": impact_steps,
        "source_origin": origin, "ground_y": ORIGIN[1],
        "target_aim": list(target_aim(mid, target_x, foot)) if ranged else None,
        "target_feet": [(x, foot) for x in target_xs],
        "impact_anchor": "bottom-center at target feet; no effect sample offset",
        "branch": branch, "projectile_samples": flights if ranged else {},
        "target_context": "Raised platform guide; no auto-lift mechanic" if raised_target else "World-position fixture",
        "timing": "nameBK dispatch / nameCS motion with review aim + terminal contact sample; 100ms ticks; no combat validation",
        "multi_target": "One primary projectile, simultaneous target impacts; nameCT random connecting lines omitted"}


def record(path, **data):
    OUTPUTS[str(path.relative_to(HERE))] = {"sha256": sha(path.read_bytes()), **data}


def board(path, cells, columns, cell=(192, 224)):
    result = Image.new("RGB", (columns * cell[0], ((len(cells) + columns - 1) // columns) * cell[1]), BG)
    d = ImageDraw.Draw(result)
    for n, (label, im) in enumerate(cells):
        assert im.width <= cell[0] and im.height <= cell[1] - 28
        x, y = n % columns * cell[0], n // columns * cell[1]
        result.paste(im, (x + (cell[0] - im.width) // 2, y + 26), im)
        d.text((x + 8, y + 5), label, font=FONT, fill="white")
    result.save(path)
    record(path)


def gif(path, frames, title, counterpart=None, labels=("Không mục tiêu", "Trúng mục tiêu"), ground=False):
    lengths = [len(frames), len(counterpart or [])]
    if counterpart:
        count = max(len(frames), len(counterpart))
        frames = frames + [frames[-1]] * (count - len(frames))
        counterpart = counterpart + [counterpart[-1]] * (count - len(counterpart))
    box = bounds(frames + (counterpart or []))
    size = (box[2] - box[0], box[3] - box[1])
    width, height = max(360, size[0]), size[1]
    pictures = []
    for n, f in enumerate(frames):
        canvas = Image.new("RGB", (width * (2 if counterpart else 1), height + 84), BG)
        d = ImageDraw.Draw(canvas)
        d.text((12, 7), title + (f" / bộ {f['outfit']}" if f.get("outfit") else ""),
               font=FONT, fill="#f5e8d2")
        if not counterpart and len(labels) == 1:
            d.text((12, 28), labels[0], font=FONT, fill="white")
        for column, frame in enumerate((f, counterpart[n]) if counterpart else (f,)):
            im = compose(frame, size, box[:2])
            x = column * width + (width - size[0]) // 2
            if ground:
                d.line((column * width + 12, ORIGIN[1] - box[1] + 48,
                        (column + 1) * width - 12, ORIGIN[1] - box[1] + 48), fill="#546172")
                if "target_platform" in frame:
                    left, right, foot = frame["target_platform"]
                    d.line((x + left - box[0], foot - box[1] + 48,
                            x + right - box[0], foot - box[1] + 48), fill="#8393a6", width=3)
                    d.line((x + left - box[0], foot - box[1] + 48,
                            x + left - box[0], ORIGIN[1] - box[1] + 48), fill="#546172")
            canvas.paste(im, (x, 48), im)
            if counterpart:
                d.text((column * width + 12, 28), labels[column], font=FONT, fill="white")
                d.text((column * width + 12, height + 57),
                       f"{min(n + 1, lengths[column]):02d}/{lengths[column]:02d} • nhịp minh hoạ", font=FONT, fill="#b7c5d6")
        if not counterpart:
            d.text((12, height + 57), f"NSO / 3 • nhịp minh hoạ • {n:02d}", font=FONT, fill="#b7c5d6")
        pictures.append(canvas)
    pictures[0].save(path, save_all=True, append_images=pictures[1:],
                     duration=[f["duration"] for f in frames], loop=0, disposal=2)
    record(path, frames=len(frames), duration_ms=sum(f["duration"] for f in frames),
           stage_bounds=box, display_scale=1)


def master(name, cases, character=False):
    frames, tags = [], []
    for tag, sequence in cases.items():
        start = len(frames)
        frames.extend(sequence)
        tags.append({"name": tag, "from": start, "to": len(frames) - 1})
    box = (ORIGIN[0] - 96, ORIGIN[1] - 164, ORIGIN[0] + 96, ORIGIN[1] + 28) if character else bounds(frames)
    size = (box[2] - box[0], box[3] - box[1])
    path = HERE / f"editable/{name}.aseprite"
    lua = [f"local sprite=Sprite({size[0]},{size[1]},ColorMode.RGB)",
           f"for i=2,{len(frames)} do sprite:newEmptyFrame() end"]
    for layer_no, role in enumerate(ROLES):
        lua += [f'local layer={"sprite.layers[1]" if layer_no == 0 else "sprite:newLayer()"}',
                f"layer.name={json.dumps(role)}"]
        for n, f in enumerate(frames, 1):
            if not any(d["role"] == role for d in f["draws"]):
                continue
            im = compose(f, size, box[:2], role)
            cel = WORK / f"{name}-{layer_no}-{n}.png"
            im.save(cel)
            lua.append(f'sprite:newCel(layer,{n},Image{{fromFile={json.dumps(str(cel))}}},Point(0,0))')
    for n, f in enumerate(frames, 1):
        lua.append(f'sprite.frames[{n}].duration={f["duration"] / 1000}')
    for tag in tags:
        lua.append(f'sprite:newTag({tag["from"] + 1},{tag["to"] + 1}).name={json.dumps(tag["name"])}')
    lua.append(f'sprite:saveAs({json.dumps(str(path))})')
    script = WORK / f"{name}.lua"
    script.write_text("\n".join(lua) + "\n")
    subprocess.run(["aseprite", "--batch", "--script", str(script)], check=True, capture_output=True)
    MASTERS[name] = {"file": str(path.relative_to(HERE)), "canvas": size, "bounds": box,
        "layers": ROLES, "tags": tags, "durations": [f["duration"] for f in frames],
        "frame_rgba_sha256": [pixel_hash(compose(f, size, box[:2])) for f in frames]}
    record(path)


def main():
    WORK.mkdir(exist_ok=True)
    poses, parts, effects, arrows, skills, mobs = load()
    crop = (ORIGIN[0] - 96, ORIGIN[1] - 164)
    def pose_image(f):
        for d in f["draws"]:
            im = image_for(d)
            assert crop[0] <= d["x"] and d["x"] + im.width <= crop[0] + 192
            assert crop[1] <= d["y"] and d["y"] + im.height <= crop[1] + 192
        return compose(f, (192, 192), crop)
    all_poses = {outfit: [actor(i, poses, parts, outfit=outfit) for i in range(30)] for outfit in BASE_OUTFITS}
    movement = {"idle": [0] * 5 + [1] * 10, "run": list(range(2, 7)),
                "jump-fall": [7, 8, 9, 10, 11, 12], "reaction-21": [0, 21, 21, 0]}
    movement_frames = {name: [] for name in movement}
    for outfit, outfit_poses in all_poses.items():
        character = {}
        pose_cells, facing, layer_cells, heads = [], [], [], []
        character[outfit + "-pose-ids-00-29"] = outfit_poses
        character[outfit + "-left-pose-ids-00-29"] = [mirror(f) for f in outfit_poses]
        for h in (2, 23, 24, 25):
            for pose in range(30):
                f = actor(pose, poses, parts, h, outfit=outfit)
                assert pose_image(mirror(f)).tobytes() == ImageOps.mirror(pose_image(f)).tobytes()
        pose_cells.extend((f"P{i:02d}" + (" → P07 (thiếu)" if outfit != "default" and 8 <= i <= 11 else ""),
                           pose_image(f)) for i, f in enumerate(outfit_poses))
        heads.extend((f"{outfit} Head {h} / pose {pose}", actor(pose, poses, parts, h, outfit=outfit))
                     for pose in (0, 4, 18) for h in (2, 23, 24, 25))
        for name, ids in movement.items():
            frames = [actor(i, poses, parts, outfit=outfit) for i in ids]
            character[outfit + "-" + name] = frames
            movement_frames[name].extend(frames)
        outfit_carry = [actor(pose, poses, parts, weapon=w, outfit=outfit) for w in (12, 14) for pose in (0, 4)]
        character[outfit + "-sword-bow-carry"] = outfit_carry
        for pose in (0, 4, 7, 18):
            im = pose_image(outfit_poses[pose])
            facing.extend([(f"{outfit} P{pose} / right", im), (f"{outfit} P{pose} / left", ImageOps.mirror(im))])
        layer_cells.extend((f"{outfit} / {role}", compose(outfit_poses[0], (192, 192), crop, role))
                           for role in ("weapon-back", "lower", "upper", "head"))
        board(HERE / f"character/{outfit}-poses.png", pose_cells, 6)
        board(HERE / f"character/{outfit}-heads.png", [(f"Head {f['head']} / P{f['pose']:02d}", pose_image(f)) for _, f in heads], 4)
        board(HERE / f"character/{outfit}-carry.png", [(f"Part {f['weapon']} / P{f['pose']:02d}", pose_image(f)) for f in outfit_carry], 4)
        board(HERE / f"character/{outfit}-facing.png", facing, 4)
        board(HERE / f"character/{outfit}-layers.png", layer_cells, 4)
        character[outfit + "-head-comparison"] = [f for _, f in heads]
        master("character-" + outfit, character, True)
    path = HERE / "character/idle.png"
    pose_image(all_poses["default"][0]).save(path)
    record(path)
    for name, frames in movement_frames.items():
        gif(HERE / f"character/{name}.gif", frames, name)
    mix_cells, character = [], {}
    for outfit, binding in OUTFITS.items():
        if outfit in BASE_OUTFITS:
            continue
        character[outfit + "-mix-poses"] = [actor(pose, poses, parts, outfit=outfit) for pose in (0, 4, 7, 15, 18)]
        samples = [actor(0, poses, parts, outfit=outfit),
                   action(0, poses, parts, effects, skills, outfit=outfit)[2],
                   action(16, poses, parts, effects, skills, outfit=outfit)[2]]
        strip = Image.new("RGBA", (720, 240))
        for column, f in enumerate(samples):
            strip.alpha_composite(compose(f, (240, 240), (ORIGIN[0] - 110, ORIGIN[1] - 210)), (column * 240, 0))
        mix_cells.append((binding["name"] + " / đứng · kiếm · cung", strip))
    board(HERE / "character/mix.png", mix_cells, 2, (720, 268))
    master("character-mix", character, True)
    mob_cases = {}
    for mid, label in MOBS.items():
        assert mobs[mid]["type"] == {0: 0, 53: 3, 178: 1, 134: 4}[mid]
        assert max(MOB_CYCLES[mid]) < mobs[mid]["image_count"]
        frames = [{"draws": [mob_draw(mid, t, *ORIGIN)], "duration": 100} for t in range(len(MOB_CYCLES[mid]))]
        mob_cases[f"mob-{mid}"] = frames
    master("mobs", mob_cases)
    sword, bow, encounters, action_data = {}, {}, {}, {}
    outfit_by_paint = {}
    for weapon in (12, 14):
        ordered = sorted((pid for pid in PAINTS if TEMPLATES[pid]["weapon"] == weapon),
                         key=lambda pid: (TEMPLATES[pid]["unlock_level"], pid))
        outfit_by_paint.update((pid, BASE_OUTFITS[i % len(BASE_OUTFITS)]) for i, pid in enumerate(ordered))
    for pid, name in sorted(PAINTS.items()):
        outfit = outfit_by_paint[pid]
        if TEMPLATES[pid]["type"] == 1:
            miss, hit, timing = encounter(pid, 0, 1, poses, parts, effects, arrows, skills, outfit=outfit)
            if skills[pid]["fly"]:
                _, fly, fly_timing = encounter(pid, 0, 1, poses, parts, effects, arrows, skills, "fly", outfit=outfit)
        else:
            hit = action(pid, poses, parts, effects, skills, outfit=outfit)
            hit += [actor(0, poses, parts, weapon=TEMPLATES[pid]["weapon"], outfit=outfit)] * 4
            if skills[pid]["fly"]:
                fly = action(pid, poses, parts, effects, skills, "fly", outfit=outfit)
                fly += [actor(12, poses, parts, weapon=TEMPLATES[pid]["weapon"], origin=FLY_ORIGIN, outfit=outfit)] * 4
            timing = {"contact_step": None, "release_steps": [], "targets": 0,
                      "outfit": outfit, "timing": "Support/passive source paint only; no hostile target or impact inferred"}
            if skills[pid]["fly"]:
                fly_timing = dict(timing, branch="fly", source_origin=FLY_ORIGIN, ground_y=ORIGIN[1])
        if not skills[pid]["fly"]:
            fly = [{"draws": [], "duration": 100}]
            fly_timing = {"available": False, "reason": "Source skillFly is empty; no fabricated fallback"}
        cases = sword if TEMPLATES[pid]["weapon"] == 12 else bow
        cases[name] = hit
        if skills[pid]["fly"]:
            cases[name + "-fly"] = fly
        if pid == 52:
            bow_clone = action(55, poses, parts, effects, skills, outfit=outfit_by_paint[55]) + [actor(0, poses, parts, weapon=14, outfit=outfit_by_paint[55])] * 4
            gif(HERE / f"combat/{name}.gif", hit, "Kage Bunshin / paint 52 + 55", bow_clone,
                ("Kiếm • nguồn không có Fly", "Cung • nguồn không có Fly"), ground=True)
        elif pid != 55:
            fly_label = "Fly • cao 72 px" + (" / bục mục tiêu" if TEMPLATES[pid]["weapon"] == 12 and TEMPLATES[pid]["type"] == 1 else "")
            gif(HERE / f"combat/{name}.gif", hit, f"{name} / paint {pid}", fly if skills[pid]["fly"] else None,
                ("Stand paint", fly_label) if skills[pid]["fly"] else ("Stand • Fly rỗng trong nguồn",), ground=True)
        action_data[str(pid)] = {**skills[pid], **TEMPLATES[pid], **timing,
                               "fly_preview": fly_timing, "preview": f"combat/{PAINTS[52] if pid == 55 else name}.gif", "tag": name}
        # Check independent fragment anchors against a reflected complete canvas for every sample.
        for f in hit + (fly if skills[pid]["fly"] else []):
            box = bounds([f, mirror(f)])
            radius = max(ORIGIN[0] - box[0], box[2] - ORIGIN[0])
            area, offset = (2 * radius, box[3] - box[1]), (ORIGIN[0] - radius, box[1])
            assert compose(mirror(f), area, offset).tobytes() == ImageOps.mirror(compose(f, area, offset)).tobytes()
    mix_outfits = [outfit for outfit in OUTFITS if outfit not in BASE_OUTFITS]
    for index, (pid, mid, count) in enumerate(((0, 0, 1), (16, 0, 1), (0, 178, 1), (16, 134, 1), (58, 53, 1), (20, 53, 3))):
        outfit = mix_outfits[index]
        miss, hit, timing = encounter(pid, mid, count, poses, parts, effects, arrows, skills, outfit=outfit)
        name = f"compare-{pid}-mob-{mid}-x{count}"
        gif(HERE / f"combat/{name}.gif", miss, f"Paint {pid} → {MOBS[mid]} ×{count}", hit, ground=True)
        (sword if pid in (0, 58) else bow)[name + "-miss"] = miss
        (sword if pid in (0, 58) else bow)[name + "-hit"] = hit
        encounters[name] = timing
    for name, cases in (("sword", sword), ("bow", bow)):
        master(name, cases)
        representatives = []
        for tag, frames in [(t, f) for t, f in cases.items() if not t.endswith("-fly") and not t.startswith("compare-") and t != PAINTS[55]]:
            f = max(frames, key=lambda f: sum(image_for(d).width * image_for(d).height for d in f["draws"] if d["role"].startswith("source-vfx")))
            box = bounds(frames)
            im = compose(f, (box[2] - box[0], box[3] - box[1]), box[:2])
            representatives.append((f"{f['outfit']} / {tag}", im))
        cell = (max(im.width for _, im in representatives) + 12, max(im.height for _, im in representatives) + 32)
        for page, start in enumerate(range(0, len(representatives), 6), 1):
            board(HERE / f"combat/{name}-overview-{page}.png", representatives[start:start + 6], 2, cell)
    manifest = {"purpose": "Third-party NSO visual reference; not Huyen Lo production/combat evidence",
        "density": SCALE, "coordinate_scale": SCALE, "character_canvas": [192, 192],
        "default_head": 23, "head_parts": [2, 23, 24, 25], "poses": poses,
        "outfits": OUTFITS, "base_outfits": BASE_OUTFITS, "default_outfit": "default",
        "outfit_review": {"approved_date": "2026-11-07", "status": "approved-reference",
            "skill_assignment": "Cycle original default/A1/A7 by unlock level within each class; Stand/Fly/recovery share the same outfit",
            "character": "Original default retained, plus A1/A7: each covers30 requested poses, four heads, both facings, movement, reaction and carry; six cross-channel mixes add five representative poses each",
            "encounters": "Each of the six miss/hit comparisons uses a different upper/lower mix for its complete action and recovery",
            "tumble_override": "Default preserves source8..11; A1/A7/mixes render pose7 because source Head bakes an orange full body"},
        "skill_scope": {"max_unlock_level": 100, "unpainted_templates": UNPAINTED,
                        "excluded_paints": [70, 73], "shared_preview": {"55": "52"}},
        "review_overrides": {"body_order": "weapon-back/lower/upper/head; user requested face above arms",
            "wolf_move": "178 source0..4 conflicts with reaction/death4; all review movement uses0..3",
            "aim_offsets_px": AIM_OFFSETS, "arrow_contact": "Added terminal sample at silhouette aim; resolve one review tick later",
            "fly_target": "Sword dummy on platform at foot528; bow aims diagonally at ground dummy foot600; platform GIF guide only",
            "long_range_targets": "Dragon58 at279px and64 at351px: VFX centers at source dispatch; arrows get at least150px after forward launch; fixture only",
            "effect_tail_pose": "Hold last source pose until tail ends; paint2 Fly maps omitted Stand tail poses17..20 to air26..29, then holds29",
            "branch_differences": {"4": "Fly starts effect33 at caster, Stand starts3; Fly14 vs Stand23 source entries, not missing artwork",
                                   "46": "Local Fly starts94 with offset0,0 vs Stand25,-2; review corrects Fly to25,-2, retaining caster-relative source VFX"}},
        "source_issues": {"tumble8_11": "Head slots4..7 are orange full-body spin images1..4; upper/lower index0 usually blank; original default preserved, additional outfits/mixes hold pose7", "wolf178": "Source move0..4 includes reaction/death4; review excludes4, not an official source fix",
            "original_data": "Local server paint data is not verified Teamobi original data; JAR supplies painter logic, not bundled nj_skill",
            "46": "Forward ring zeroed in local Fly: visual inconsistency corrected in review; official intent unverified",
            "4": "Fly opener33 differs from Stand3; retained with source discrepancy reported, official intent unverified",
            "2": "Fly11 poses vs15-sample weapon effect6; review completes omitted swing tail",
            "64_67": "User explicitly added these source-level100 attacks; both have empty Fly",
            "70_73": "Custom level120 paints reuse64/67 Stand/Fly but change impact IDs; excluded, not claimed pixel-identical"},
        "tools": {"python": platform.python_version(), "pillow": PIL_VERSION,
                  "aseprite": subprocess.check_output(["aseprite", "--version"], text=True).strip()},
        "parts": {str(i): parts[i] for i in sorted(parts)},
        "client_evidence": {"jar": "research/NSO_Local_148_TB2.jar", "pose_table": "nameBK.a",
            "character": "nameBK.d(nameGE): weapon/lower/head/upper, then effect channels 0→1→2",
            "movement": "nameBK update: idle e%15<5:0 else1; run2..6; ascent7 then conditional8..11; fall12; e>0:21",
            "unknown_pose_semantics": [20, 22, 24, 25, 26, 27, 28, 29],
            "mob": "nameDK.f: type0 holds0; selected IDs53/134 tick%4>1?0:1; ID178 uses _cinitclone table a[10]=0..4; review excludes4 (reaction/death); a(nameGE) bottom-center anchor nameDP.d=33",
            "world_order": "nameBS.a paints mobs before local nameBK player; source VFX and impact overlay the target",
            "projectile": "nameCS.a update and paint, nameDN.a angle lookup; quarter-height aim; &15 accumulator; ten-tick timeout",
            "bow_aim": "nameDK.j=nameGE.b(image0)=pixelHeight/density; nameCS aims at footY-j/4 (lower quarter, not body center); dummy93px at density3 aims21px above foot; impact anchor is separate",
            "fly": "nameBK.a(): aU==0 selects skillStand, otherwise skillFly; Char.attackAllType checks target x/y bounds, no automatic lift observed; same-height platform is a review fixture; no physics or empty-Fly fallback",
            "impact": "nameBK.r no-arrow dispatch length-length/3; nameAH returns image ID, target painter anchor33 ignores sample offsets",
            "num_eff": "nameBS skill loader reads and discards numEff byte; do not repeat impact by this value"},
        "mob_selection": {str(i): {**mobs[i], "review_cycle": MOB_CYCLES[i], "rationale": {0: "stationary training target", 53: "user-selected mushroom; Nam Linh reference", 178: "user-selected blue wolf; Soi reference", 134: "user-selected winged insect; Ong Giap reference"}[i]} for i in MOBS},
        "actions": action_data, "encounters": encounters, "alpha_exceptions": EXCEPTIONS,
        "effects": {str(i): effects[i] for i in sorted({s["impact"] for s in action_data.values()} |
            {step[f"effS{ch}Id"] for s in action_data.values() for branch in ("stand", "fly")
             for step in s[branch] for ch in range(3)}) if i in effects},
        "arrows": {str(i): arrows[i] for i in sorted({step["arrowId"] for s in action_data.values()
            for branch in ("stand", "fly") for step in s[branch] if step["arrowId"]})},
        "sources_sha256": SOURCES, "masters": MASTERS, "outputs": OUTPUTS,
        "timing": "100ms illustrative samples; idle holds preserve client phase ratio; no measured simulation cadence",
        "limitations": ["PC 2.1.9 parity and Teamobi original paint data unverified", "No Unity camera, gameplay or combat validation", "Artwork redistribution rights unverified; no project artwork license applies", "No artificial damage numbers or Hit/Death animation; target reactions omitted", "Multi-target membership is a fixture; nameCT random connecting lines omitted", "Effect tails and paint2 Fly swing completion are review additions beyond the source pose list", "Fly held72px above ground; only sword target raised on platform guide; bow shoots toward ground; fall12 after source effects; no jump physics", "Head order, silhouette aim and paint46 Fly ring offset are review corrections, not original client parity", "Miss column continues a projectile for comparison; a real NSO cast requires a target"]}
    manifest["assets"] = ASSETS
    (HERE / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n")
    print(f"Built {len(OUTPUTS)} outputs, 30 poses × 3 outfits + 6 mixes, 4 heads, {len(action_data)} actions through level 100, 6 encounters, {len(MASTERS)} masters")


if __name__ == "__main__":
    main()
