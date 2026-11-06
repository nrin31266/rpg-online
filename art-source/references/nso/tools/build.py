"""Rebuild the selected NSO study. Local research is required; Unity is untouched."""

from functools import cache
import hashlib
from io import BytesIO
import json
from pathlib import Path
import re
import subprocess
import platform
import unicodedata
from zipfile import ZipFile

from PIL import Image, ImageDraw, ImageFont, ImageOps, __version__ as PIL_VERSION

HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
RESEARCH = ROOT / "research"
DATA = RESEARCH / "SRC NSOACE FIX"
SQL = DATA / "nsoz.sql"
JAR = RESEARCH / "NSO_Local_148_TB2.jar"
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
# nameDK.f / _cinitclone: wolf 178 uses its five-frame table, not the old two-frame rule.
MOB_CYCLES = {0: (0, 0, 0, 0), 53: (1, 1, 0, 0), 178: (0, 1, 2, 3, 4), 134: (1, 1, 0, 0)}
BG = "#202633"
FONT = ImageFont.truetype("/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf", 15)
SOURCES, EXCEPTIONS, OUTPUTS, MASTERS = {}, {}, {}, {}
TEMPLATES = {}
UNPAINTED = {}
# nameDN sine lookup and nameCS direction bins, not a floating-point approximation.
SINE = [0,18,36,54,71,89,107,125,143,160,178,195,213,230,248,265,282,299,316,333,350,367,384,400,416,433,449,465,481,496,512,527,543,558,573,587,602,616,630,644,658,672,685,698,711,724,737,749,761,773,784,796,807,818,828,839,849,859,868,878,887,896,904,912,920,928,935,943,949,956,962,968,974,979,984,989,994,998,1002,1005,1008,1011,1014,1016,1018,1020,1022,1023,1023,1024,1024]
ANGLE_BINS = [0,15,37,52,75,105,127,142,165,195,217,232,255,285,307,322,345,370]
TRANSFORMS = [0,0,0,7,6,6,6,2,2,3,3,4,5,5,5,1]


def sha(data):
    return hashlib.sha256(data).hexdigest()


def remember(path):
    SOURCES[str(path.relative_to(ROOT))] = sha(path.read_bytes())
    return path


def table(sql, name):
    # A table may have several INSERT statements, so stop at its next table header.
    start = sql.index("INSERT INTO `" + name + "`")
    end = sql.find("CREATE TABLE", start)
    return sql[start:end if end >= 0 else len(sql)]


def decode(value):
    return json.loads(value.replace('\\"', '"'))


def load():
    sql = remember(SQL).read_text()
    parts = {int(i): (int(t), decode(p)) for i, t, p in re.findall(
        r"\((\d+),\s*(\d+),\s*'([^']*)'\)", table(sql, "nj_part"))}
    pairs = r"\((\d+),\s*'([^']*)'\)"
    effects = {int(i): decode(p) for i, p in re.findall(pairs, table(sql, "nj_effect"))}
    arrows = {int(i): decode(p) for i, p in re.findall(pairs, table(sql, "nj_arrow"))}
    skills = {int(i): {"skill_id": int(s), "impact": int(e), "num_eff": int(n),
                       "stand": decode(st), "fly": decode(fl)}
              for i, s, e, n, st, fl in re.findall(
                  r"\((\d+),\s*(-?\d+),\s*(-?\d+),\s*(-?\d+),\s*'([^']*)',\s*'([^']*)'\)",
                  table(sql, "nj_skill"))}
    templates = {int(i): {"class": int(c), "name": name.strip(), "type": int(t)}
        for i, c, name, _, t, _, _ in re.findall(
            r"\((\d+),\s*(\d+),\s*'([^']*)',\s*(\d+),\s*(\d+),\s*(\d+),\s*'([^']*)'\)",
            table(sql, "skill_template"))}
    levels = {}
    for _, template, _, level in re.findall(r"\((\d+),\s*(\d+),\s*(\d+),\s*(\d+),", table(sql, "skill")):
        tid = int(template)
        levels[tid] = min(levels.get(tid, int(level)), int(level))
    for tid, template in templates.items():
        template["unlock_level"] = levels[tid]
    for pid, skill in skills.items():
        template = templates[skill["skill_id"]]
        if template["unlock_level"] <= 100 and (pid == 0 or template["class"] in (1, 4)):
            TEMPLATES[pid] = dict(template, weapon=12 if pid == 0 or template["class"] == 1 else 14)
            if pid not in PAINTS:
                label = re.sub(r"^(Chiêu |Nhẫn thuật )", "", template["name"])
                label = unicodedata.normalize("NFKD", label.lower().replace("đ", "d")).encode("ascii", "ignore").decode()
                PAINTS[pid] = re.sub(r"[^a-z0-9]+", "-", label).strip("-") + f"-{pid}"
    assert set(PAINTS) == {0, 1, 2, 3, 4, 5, 16, 17, 18, 19, 20, 35, 37, 38, 40, 45, 46, 50, 52, 55, 58, 61, 64, 67}
    assert len(TEMPLATES) == len(PAINTS) == 24
    painted = {skills[pid]["skill_id"] for pid in PAINTS}
    UNPAINTED.update({str(tid): template for tid, template in templates.items()
                     if template["class"] in (1, 4) and template["unlock_level"] <= 100 and tid not in painted})
    mobs = {}
    for line in table(sql, "monster").splitlines():
        match = re.match(r"\((\d+), '([^']+)', ([^']+), '\[", line)
        if match and int(match[1]) in MOBS:
            values = [int(v.strip()) for v in match[3].rstrip(", ").split(",")]
            mobs[int(match[1])] = {"name": match[2], "type": values[2],
                                   "type_fly": values[6], "image_count": values[7]}
    poses = json.loads((HERE / "tools/pose-table.json").read_text())
    remember(JAR)
    assert len(poses) == 30 and set(mobs) == set(MOBS)
    assert [x["status"] for x in skills[0]["stand"]] == [13, 14, 15, 16, 16, 13]
    assert [i for i, x in enumerate(skills[16]["stand"]) if x["arrowId"]] == [4]
    return poses, parts, effects, arrows, skills, mobs


@cache
def fragment(image_id):
    path = DATA / f"Data/Img/Small/3/Small{image_id}.png"
    im = Image.open(remember(path)).convert("RGBA")
    # All seven were independently rechecked at density 3 against the actual atlas.
    if image_id in (222, 247, 248, 250, 301, 878, 1038):
        sql = SQL.read_text()
        meta = {int(i): decode(p) for i, p in re.findall(
            r"\((\d+),\s*'([^']*)'\)", table(sql, "nj_image"))}[image_id]
        with ZipFile(JAR) as archive:
            atlas = Image.open(BytesIO(archive.read(f'x1/img/Big{meta["id"]}.png'))).convert("RGBA")
        crop = atlas.crop((meta["x"], meta["y"], meta["x"] + meta["w"], meta["y"] + meta["h"]))
        source = DATA / f"Data/Img/Small/1/Small{image_id}.png"
        corrected = Image.open(remember(source)).convert("RGBA")
        assert pixel_hash(crop) == pixel_hash(corrected), image_id
        assert im.getchannel("A").tobytes() != corrected.resize(im.size, Image.Resampling.NEAREST).getchannel("A").tobytes()
        EXCEPTIONS[str(image_id)] = {"source": str(source.relative_to(ROOT)), "scale": SCALE,
            "reason": "Density-3 alpha/shape differs from the actual Big atlas region; density-1 matches exactly",
            "atlas": meta, "atlas_crop_rgba_sha256": pixel_hash(crop)}
        im = corrected.resize((corrected.width * SCALE, corrected.height * SCALE), Image.Resampling.NEAREST)
    return im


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


def actor(pose, poses, parts, head=23, weapon=12, origin=ORIGIN):
    frame = {"pose": pose, "head": head, "weapon": weapon, "duration": 100, "draws": []}
    for role, ch, part_id in (("weapon-back", 3, weapon), ("lower", 1, 0),
                              ("upper", 2, 1), ("head", 0, head)):
        index, dx, dy = poses[pose][ch]
        p = parts[part_id][1][index]
        add(frame, role, p["id"], origin[0] + (dx + p["dx"]) * SCALE,
            origin[1] + (-dy + p["dy"]) * SCALE)
    return frame


def action(pid, poses, parts, effects, skills, branch="stand"):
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
        frame = actor(pose, poses, parts, weapon=TEMPLATES[pid]["weapon"], origin=origin)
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
    return Image.open(remember(DATA / f"Data/Img/Mob/3/{mid}_{index}.png")).convert("RGBA")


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


def encounter(pid, mid, count, poses, parts, effects, arrows, skills, branch="stand"):
    raw = action(pid, poses, parts, effects, skills, branch)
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
                                                   weapon=TEMPLATES[pid]["weapon"], origin=origin)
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
    return miss, landed, {"paint": pid, "mob": mid, "targets": count,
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
        d.text((12, 7), title, font=FONT, fill="#f5e8d2")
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
    character = {}
    crop = (ORIGIN[0] - 96, ORIGIN[1] - 164)
    def pose_image(f):
        for d in f["draws"]:
            im = image_for(d)
            assert crop[0] <= d["x"] and d["x"] + im.width <= crop[0] + 192
            assert crop[1] <= d["y"] and d["y"] + im.height <= crop[1] + 192
        return compose(f, (192, 192), crop)
    all_poses = [actor(i, poses, parts) for i in range(30)]
    character["pose-ids-00-29"] = all_poses
    character["left-pose-ids-00-29"] = [mirror(f) for f in all_poses]
    for h in (2, 23, 24, 25):
        for p in range(30):
            f = actor(p, poses, parts, h)
            assert pose_image(mirror(f)).tobytes() == ImageOps.mirror(pose_image(f)).tobytes()
    board(HERE / "character/poses.png", [(f"Pose {i:02d}", pose_image(f)) for i, f in enumerate(all_poses)], 6)
    path = HERE / "character/idle.png"
    pose_image(all_poses[0]).save(path)
    record(path)
    heads = [(f"Head {h} / pose {p}", actor(p, poses, parts, h)) for p in (0, 4, 18) for h in (2, 23, 24, 25)]
    board(HERE / "character/heads.png", [(s, pose_image(f)) for s, f in heads], 4)
    character["head-comparison"] = [f for _, f in heads]
    for name, ids in {"idle": [0] * 5 + [1] * 10, "run": list(range(2, 7)),
                      "jump-fall": [7, 8, 9, 10, 11, 12], "reaction-21": [0, 21, 21, 0]}.items():
        frames = [actor(i, poses, parts) for i in ids]
        gif(HERE / f"character/{name}.gif", frames, name)
        character[name] = frames
    carry = [actor(p, poses, parts, weapon=w) for w in (12, 14) for p in (0, 4)]
    board(HERE / "character/carry.png", [(f"Part {f['weapon']} / pose {f['pose']}", pose_image(f)) for f in carry], 4)
    character["sword-bow-carry"] = carry
    facing = []
    for p in (0, 4, 7, 18):
        im = pose_image(all_poses[p])
        facing.extend([(f"Pose {p} / right", im), (f"Pose {p} / left", ImageOps.mirror(im))])
    board(HERE / "character/facing.png", facing, 4)
    board(HERE / "character/layers.png", [(role, compose(all_poses[0], (192, 192), crop, role))
                                         for role in ("weapon-back", "lower", "upper", "head")], 4)
    master("character", character, True)
    mob_cases, mob_cells = {}, []
    for mid, label in MOBS.items():
        assert mobs[mid]["type"] == {0: 0, 53: 3, 178: 1, 134: 4}[mid]
        assert max(MOB_CYCLES[mid]) < mobs[mid]["image_count"]
        frames = [{"draws": [mob_draw(mid, t, *ORIGIN)], "duration": 100} for t in range(len(MOB_CYCLES[mid]))]
        mob_cases[f"mob-{mid}"] = frames
        gif(HERE / f"mobs/mob-{mid}.gif", frames, f"{label} / {mid} • source sequence")
        mob_cells.append((f"{label} / {mid}", compose(frames[0], (256, 192), (ORIGIN[0] - 128, crop[1]))))
    board(HERE / "mobs/overview.png", mob_cells, 4, (256, 224))
    master("mobs", mob_cases)
    sword, bow, encounters, action_data = {}, {}, {}, {}
    for pid, name in sorted(PAINTS.items()):
        if TEMPLATES[pid]["type"] == 1:
            miss, hit, timing = encounter(pid, 0, 1, poses, parts, effects, arrows, skills)
            if skills[pid]["fly"]:
                _, fly, fly_timing = encounter(pid, 0, 1, poses, parts, effects, arrows, skills, "fly")
        else:
            hit = action(pid, poses, parts, effects, skills)
            hit += [actor(0, poses, parts, weapon=TEMPLATES[pid]["weapon"])] * 4
            if skills[pid]["fly"]:
                fly = action(pid, poses, parts, effects, skills, "fly")
                fly += [actor(12, poses, parts, weapon=TEMPLATES[pid]["weapon"], origin=FLY_ORIGIN)] * 4
            timing = {"contact_step": None, "release_steps": [], "targets": 0,
                      "timing": "Support/passive source paint only; no hostile target or impact inferred"}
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
            bow_clone = action(55, poses, parts, effects, skills) + [actor(0, poses, parts, weapon=14)] * 4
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
    for pid, mid, count in ((0, 0, 1), (16, 0, 1), (0, 178, 1), (16, 134, 1), (58, 53, 1), (20, 53, 3)):
        miss, hit, timing = encounter(pid, mid, count, poses, parts, effects, arrows, skills)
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
            representatives.append((tag, im))
        cell = (max(im.width for _, im in representatives) + 12, max(im.height for _, im in representatives) + 32)
        board(HERE / f"combat/{name}-overview.png", representatives, 2, cell)
    manifest = {"purpose": "Third-party NSO visual reference; not Huyen Lo production/combat evidence",
        "density": SCALE, "coordinate_scale": SCALE, "character_canvas": [192, 192],
        "default_head": 23, "head_parts": [2, 23, 24, 25], "poses": poses,
        "skill_scope": {"max_unlock_level": 100, "unpainted_templates": UNPAINTED,
                        "excluded_paints": [70, 73], "shared_preview": {"55": "52"}},
        "review_overrides": {"body_order": "weapon-back/lower/upper/head; user requested face above arms",
            "aim_offsets_px": AIM_OFFSETS, "arrow_contact": "Added terminal sample at silhouette aim; resolve one review tick later",
            "fly_target": "Sword dummy on platform at foot528; bow aims diagonally at ground dummy foot600; platform GIF guide only",
            "long_range_targets": "Dragon58 at279px and64 at351px: VFX centers at source dispatch; arrows get at least150px after forward launch; fixture only",
            "effect_tail_pose": "Hold last source pose until tail ends; paint2 Fly maps omitted Stand tail poses17..20 to air26..29, then holds29",
            "branch_differences": {"4": "Fly starts effect33 at caster, Stand starts3; Fly14 vs Stand23 source entries, not missing artwork",
                                   "46": "Local Fly starts94 with offset0,0 vs Stand25,-2; review corrects Fly to25,-2, retaining caster-relative source VFX"}},
        "source_issues": {"original_data": "Local server paint data is not verified Teamobi original data; JAR supplies painter logic, not bundled nj_skill",
            "46": "Forward ring zeroed in local Fly: visual inconsistency corrected in review; official intent unverified",
            "4": "Fly opener33 differs from Stand3; retained with source discrepancy reported, official intent unverified",
            "2": "Fly11 poses vs15-sample weapon effect6; review completes omitted swing tail",
            "64_67": "User explicitly added these source-level100 attacks; both have empty Fly",
            "70_73": "Custom level120 paints reuse64/67 Stand/Fly but change impact IDs; excluded, not claimed pixel-identical"},
        "tools": {"python": platform.python_version(), "pillow": PIL_VERSION,
                  "aseprite": subprocess.check_output(["aseprite", "--version"], text=True).strip()},
        "parts": {str(i): parts[i] for i in (0, 1, 2, 12, 14, 23, 24, 25)},
        "client_evidence": {"jar": str(JAR.relative_to(ROOT)), "pose_table": "nameBK.a",
            "character": "nameBK.d(nameGE): weapon/lower/head/upper, then effect channels 0→1→2",
            "movement": "nameBK update: idle e%15<5:0 else1; run2..6; ascent7 then conditional8..11; fall12; e>0:21",
            "unknown_pose_semantics": [20, 22, 24, 25, 26, 27, 28, 29],
            "mob": "nameDK.f: type0 holds0; selected IDs53/134 tick%4>1?0:1; ID178 uses _cinitclone table a[10]=0..4; a(nameGE) bottom-center anchor nameDP.d=33; no Hit/Death inference",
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
    (HERE / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n")
    print(f"Built {len(OUTPUTS)} outputs, 30 poses, 4 heads, {len(action_data)} actions through level 100, 6 encounters, 4 masters")


if __name__ == "__main__":
    main()
