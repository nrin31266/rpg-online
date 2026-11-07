"""Selected roster near/far references: yellow homing shots or split target effects."""

from functools import cache
from math import atan2, degrees

from PIL import Image, ImageDraw, ImageOps

import build
import mob_study

MODELS = ("53", "178", "131", "134", "222", "203", "218", "141", "204")
WIDTH, HEIGHT = 1000, 560
PERIOD, RELEASE, CONTACT = 40, 12, 20
SOURCE = (300, 435)
FAR_X = 800


def sample(mob, binding, tick, ranged=False):
    tick %= PERIOD
    idle = mob["actions"]["idle"]["poses"]
    move = mob_study.loop_unit(mob["actions"]["move"]["poses"])
    pose = idle[(tick // 2) % len(idle)]
    dx = dy = lean = 0
    if 4 <= tick < 8:
        pose = move[(tick - 4) % len(move)]
        dx = (tick - 3) * 2
    if binding["kind"] == "projectile":
        hover = binding["hover"]
        dy = hover + ([0, -3, -5, -3][(tick // 2) % 4] if hover else 0)
        if 8 <= tick < RELEASE:
            pose = move[0]
            dx, lean = -(tick - 7) * 2, binding["lean"]
            dy += (tick - 7) * 8 if hover and not ranged else 3 if not hover else 0
        elif RELEASE <= tick < CONTACT:
            attack = mob["actions"]["attack-a"]["poses"]
            pose = attack[min(len(attack) - 1, (tick - RELEASE) // 2)]
            dx = (16 if ranged else 28) * (CONTACT - tick) // (CONTACT - RELEASE)
            lean = -binding["lean"] if tick < 15 else 0
            dy += max(0, 40 - (tick - RELEASE) * 5) if hover and not ranged else min(0, -6 + (tick - RELEASE) * 2)
        impact_tick = CONTACT if ranged else RELEASE
        end = CONTACT
    else:
        attack = binding["attack_samples"]
        end = 8 + len(attack)
        if 8 <= tick < end:
            pose = attack[tick - 8]
            dx = -3 if tick < RELEASE else 5
        elif end <= tick < 28:
            pose = binding["recovery_pose"]
        impact_tick = RELEASE
    phase = "đứng" if tick < 4 or tick >= 28 else "vào thế" if tick < 8 else "lấy đà" if tick < RELEASE else "ra đòn" if tick < end else "hồi thế"
    return {"pose": pose, "dx": dx, "dy": dy, "lean": lean, "phase": phase,
            "impact": impact_tick, "projectile": binding["kind"] == "projectile" and ranged and RELEASE <= tick < CONTACT}


@cache
def homing_path(start, end):
    """nameBM-style fixed-point steering, retimed for review; one chest anchor."""
    def sine(a):
        quadrant, offset = divmod(a % 360, 90)
        return (build.SINE[offset], build.SINE[90 - offset],
                -build.SINE[offset], -build.SINE[90 - offset])[quadrant]

    x = y = 0
    tx, ty = ((b - a) // 3 for a, b in zip(start, end))
    angle, speed = (300 if tx >= 0 else 240), 256
    points = [start]
    for _ in range(30):
        for leg in range(2):
            dx, dy = tx - x, ty - y
            if abs(dx) < 16 and abs(dy) < 16:
                return tuple(points + [end])
            desired = round(degrees(atan2(dy, dx))) % 360
            diff = desired - angle
            if abs(diff) < 90 or dx * dx + dy * dy > 4096:
                step = 15 if 0 <= diff < 180 or diff < -180 else -15
                angle = desired if abs(diff) < 15 else (angle + step) % 360
            if leg == 0:
                if speed < 8192:
                    speed += 1024
                vx, vy = speed * sine(angle + 90) >> 10, speed * sine(angle) >> 10
            x += (dx + vx) >> 10
            y += (dy + vy) >> 10
        points.append((start[0] + x * 3, start[1] + y * 3))
    raise AssertionError("Reference projectile did not reach contact band")


def flight(start, end, tick):
    if not RELEASE <= tick < CONTACT:
        return None
    path = homing_path(start, end)
    return path[(tick - RELEASE) * (len(path) - 1) // (CONTACT - RELEASE)]


@cache
def projectile(frame, scale):
    assert 0 <= frame < 4 and scale in (2, 3)
    atlas = build.asset_image("ranged", "g99")
    # shortcut: integer review scales; lock world size after the Unity camera probe.
    return atlas.crop((0, frame * 14, 14, (frame + 1) * 14)).resize((14 * scale, 14 * scale), Image.Resampling.NEAREST)


def projectile_samples(start, end, tick):
    """Old positions age in place; only the full head follows the current path point."""
    samples = []
    for born in range(max(RELEASE, tick - 6), min(tick, CONTACT)):
        age = tick - born
        frame = (age + 1) // 2
        samples.append((flight(start, end, born), frame))
    point = flight(start, end, tick)
    if point is not None:
        samples.append((point, 0))
    return samples


def boss_layers(mob, regions, images, origin):
    """Partition verified attack FX only; preserve all weapons, limbs and body aura."""
    frames = [mob.get("frame_overrides", {}).get(str(i), f) for i, f in enumerate(mob["frames"])]
    frames += list(mob.get("extra_poses", {}).values())
    bodies, fx = [], {}
    for pose, draws in enumerate(mob_study.pose_draws(mob)):
        body = Image.new("RGBA", images[pose].size)
        fx[pose] = []
        for piece, (image, position) in zip(frames[pose], draws):
            if piece["id"] in regions:
                fx[pose].append((image, position))
            else:
                body.alpha_composite(image, (origin[0] + position[0], origin[1] + position[1]))
        bodies.append(body)
    return bodies, fx


def impact(stage, samples, tick, target):
    if not 0 <= tick < len(samples):
        return
    image = build.fragment(samples[tick]["id"])
    stage.alpha_composite(image, (target[0] - image.width // 2, target[1] - 54 - image.height // 2))


def scene(mid, mob, binding, images, origin, actors, effects, tick, ranged=False, mirrored=False, layers=None):
    state = sample(mob, binding, tick, ranged)
    stage = Image.new("RGBA", (WIDTH, HEIGHT))
    ImageDraw.Draw(stage).line((35, SOURCE[1] + 1, WIDTH - 35, SOURCE[1] + 1), fill="#526174")
    target = (FAR_X if ranged else SOURCE[0] + binding["near_distance"], SOURCE[1])
    body_pose = binding.get("body_hold", {}).get(str(state["pose"]), state["pose"])
    image = (layers[0][body_pose] if ranged and layers else images[state["pose"]]).copy()
    if body_pose != state["pose"] and not ranged:
        held = images[body_pose].copy()
        held.alpha_composite(image)
        image = held
    if state["lean"]:
        image = image.rotate(state["lean"], Image.Resampling.NEAREST, center=origin)
    stage.alpha_composite(image, (SOURCE[0] - origin[0] + state["dx"], SOURCE[1] - origin[1] + state["dy"]))
    hurt = state["impact"] <= tick < state["impact"] + 3
    actor = actors[21 if hurt else 0]
    stage.alpha_composite(actor, (target[0] - 120, target[1] - 170))
    if binding["kind"] == "projectile" and ranged:
        release = sample(mob, binding, RELEASE, True)
        start = (SOURCE[0] + release["dx"] + binding["muzzle"][0], SOURCE[1] + release["dy"] + binding["muzzle"][1])
        aim = (target[0], target[1] - 54)
        for point, frame in projectile_samples(start, aim, tick):
            sprite = projectile(frame, binding["projectile_scale"])
            stage.alpha_composite(sprite, (point[0] - sprite.width // 2, point[1] - sprite.height // 2))
    if ranged and layers:
        root_x, root_y = binding["effect_root_offset"]
        for effect, (x, y) in layers[1][state["pose"]]:
            stage.alpha_composite(effect, (target[0] + root_x + x, target[1] + root_y + y))
    impact(stage, effects, tick - state["impact"], target)
    if mirrored:
        stage = ImageOps.mirror(stage)
    result = Image.new("RGB", stage.size, build.BG)
    result.paste(stage, (0, 0), stage)
    d = ImageDraw.Draw(result)
    d.text((15, 15), "ĐÁNH XA" if ranged else "ĐÁNH GẦN", font=build.FONT, fill="white")
    description = "Lấy đà → đạn vàng + dư ảnh → trúng người" if binding["kind"] == "projectile" and ranged else "Vung tại chỗ → VFX tại mục tiêu" if ranged else "Lấy đà → ra đòn → trúng người"
    d.text((15, 40), description, font=build.FONT, fill="#b8c7d9")
    d.text((15, 65), f"{state['phase']} / pose {state['pose']} / {'trái' if mirrored else 'phải'}", font=build.FONT, fill="#b8c7d9")
    footer = f"g99: đầu vàng + dư ảnh tại vị trí cũ / scale ×{binding['projectile_scale']}" if binding["kind"] == "projectile" else "Giữ thân/vũ khí; xa chỉ chuyển mảnh VFX đã kiểm"
    d.text((15, HEIGHT - 65), footer, font=build.FONT, fill="#b8c7d9")
    d.text((15, HEIGHT - 40), "Reference motion; timing/Hit/impact chưa là Unity runtime", font=build.FONT, fill="#b8c7d9")
    return result


def render(data):
    poses, parts, effects, *_ = build.load()
    build.ASSETS["mobs"].update(data["assets"])
    data["combat_probes"]["target_outfits"] = {
        mid: build.BASE_OUTFITS[i % len(build.BASE_OUTFITS)] for i, mid in enumerate(MODELS)}
    overview = Image.new("RGB", (WIDTH * 3, (HEIGHT + 40) * 3), build.BG)
    for index, mid in enumerate(MODELS):
        outfit = data["combat_probes"]["target_outfits"][mid]
        actors = {pose: ImageOps.mirror(build.compose(build.actor(pose, poses, parts, weapon=12,
                          origin=(120, 170), outfit=outfit), size=(240, 190))) for pose in (0, 21)}
        mob = data["selection"][mid]
        binding = data["combat_probes"]["bindings"][mid]
        images, origin = mob_study.canvases(mob_study.pose_draws(mob))
        layers = boss_layers(mob, binding["effect_regions"], images, origin) if binding["kind"] == "target-vfx" else None
        frames = []
        for mirrored in (False, True):
            for tick in range(PERIOD):
                frame = Image.new("RGB", (WIDTH * 2, HEIGHT + 60), build.BG)
                ImageDraw.Draw(frame).text((15, 12), f"{mid} {mob['game_name']} — gần / xa / bộ {outfit}", font=build.FONT, fill="white")
                for column, ranged in enumerate((False, True)):
                    frame.paste(scene(mid, mob, binding, images, origin, actors, effects[50], tick, ranged, mirrored, layers), (column * WIDTH, 60))
                frames.append(frame)
        frames[0].save(mob_study.FOLDER / f"{mid}-combat.gif", save_all=True, append_images=frames[1:],
                       duration=100, loop=0, disposal=2)
        peak = 17 if binding["kind"] == "projectile" else RELEASE
        cell = Image.new("RGB", (WIDTH, HEIGHT + 40), build.BG)
        ImageDraw.Draw(cell).text((15, 8), f"{mid} {mob['game_name']} / bộ {outfit}", font=build.FONT, fill="white")
        cell.paste(scene(mid, mob, binding, images, origin, actors, effects[50], peak, True, layers=layers), (0, 40))
        overview.paste(cell, (index % 3 * WIDTH, index // 3 * (HEIGHT + 40)))
    overview.save(mob_study.FOLDER / "combat-overview.png")
