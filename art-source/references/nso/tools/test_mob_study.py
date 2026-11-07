"""Regression for native atlas composition, anchors and malformed metadata."""

import unittest
from unittest.mock import patch

from PIL import Image, ImageOps

import mob_study
import mob_ranged


class MobStudyChecks(unittest.TestCase):
    def test_bottom_center_odd_width_and_shared_origin_without_clipping(self):
        small = Image.new("RGBA", (3, 2), "red")
        wide = Image.new("RGBA", (31, 17), "blue")
        images, (x, y) = mob_study.canvases([[(small, None)], [(wide, (-30, -16))]])
        self.assertEqual(images[0].size, images[1].size)
        self.assertEqual(images[0].getbbox(), (x - 1, y - 2, x + 2, y))
        self.assertEqual(images[1].getbbox(), (x - 30, y - 16, x + 1, y + 1))
        self.assertEqual(sum(images[1].getchannel("A").histogram()[1:]), 31 * 17)

    def test_atlas_crop_density_draw_order_and_old_painter_y_offset(self):
        atlas = Image.new("RGBA", (6, 3), "red")
        atlas.paste("blue", (3, 0, 6, 3))
        mob = {"boss": 1, "assets": ["999_0"],
               "sprites": [{"id": i, "x": i, "y": 0, "w": 1, "h": 1} for i in range(2)],
               "frames": [[{"id": i, "dx": 2, "dy": -1, "onTop": 0, "flip": 0} for i in range(2)]]}
        with patch.object(mob_study.build, "asset_image", return_value=atlas):
            draws = mob_study.pose_draws(mob)
            self.assertEqual(draws[0][0][1], (6, -6))
            images, (x, y) = mob_study.canvases(draws)
            self.assertEqual(images[0].getpixel((x + 6, y - 6)), (0, 0, 255, 255))
            mob["sprites"][1]["x"] = 2
            with self.assertRaises(AssertionError):
                mob_study.pose_draws(mob)

class SelectedReviewChecks(unittest.TestCase):
    def test_218_release_face_stays_on_body_when_attack_fx_moves_to_target(self):
        data = mob_study.load()
        mob = data["selection"]["218"]
        binding = data["combat_probes"]["bindings"]["218"]
        images, origin = mob_study.canvases(mob_study.pose_draws(mob))
        bodies, effects = mob_ranged.boss_layers(mob, binding["effect_regions"], images, origin)
        for pose in (6, 7, 8):
            frame = mob.get("frame_overrides", {}).get(str(pose), mob["frames"][pose])
            head_index = next((i for i, piece in enumerate(frame) if piece["id"] == 10), None)
            self.assertIsNotNone(head_index, f"release pose {pose} has no visible face")
            head, (x, y) = mob_study.pose_draws(mob)[pose][head_index]
            checked = 0
            for py in range(30, 70):
                for px in range(40, 80):
                    rgba = head.getpixel((px, py))
                    if rgba[3] == 255:
                        self.assertEqual(bodies[pose].getpixel((origin[0] + x + px, origin[1] + y + py)), rgba)
                        checked += 1
            self.assertGreater(checked, 100)
            self.assertEqual(len(effects[pose]), 1)

    def test_selected_roster_uses_only_yellow_asset_and_excludes_dummy(self):
        data = mob_study.load()
        self.assertEqual(set(mob_ranged.MODELS), set(data["selection"]) - {"0"})
        self.assertEqual(data["combat_probes"]["models"], list(mob_ranged.MODELS))
        self.assertEqual(set(data["combat_probes"]["bindings"]), set(mob_ranged.MODELS))
        self.assertEqual(set(data["ranged_assets"]), {"g99"})
        self.assertFalse((mob_study.build.HERE / "assets/ranged/g132.png").exists())

    def test_every_attack_uses_valid_non_death_poses_and_readable_gesture(self):
        data = mob_study.load()
        for mid, binding in data["combat_probes"]["bindings"].items():
            mob = data["selection"][mid]
            for ranged in (False, True):
                states = [mob_ranged.sample(mob, binding, t, ranged) for t in range(40)]
                self.assertTrue(all(s["pose"] in mob_study.pose_keys(mob) for s in states), mid)
                self.assertTrue(set(s["pose"] for s in states).isdisjoint(mob["actions"]["death"]["poses"]), mid)
                self.assertNotEqual(states[8]["dx"], states[12]["dx"], mid)
                shot_ticks = [t for t, s in enumerate(states) if s["projectile"]]
                self.assertEqual(shot_ticks, list(range(12, 20)) if ranged and binding["kind"] == "projectile" else [], mid)
                self.assertEqual(states[12]["impact"], 20 if shot_ticks else 12, mid)
        self.assertEqual(data["combat_probes"]["bindings"]["178"]["projectile_scale"], 3)
        self.assertEqual(data["combat_probes"]["bindings"]["53"]["projectile_scale"], 2)

    def test_boss_motion_preserves_approved_attack_and_never_spawns_projectile(self):
        data = mob_study.load()
        for mid in ("222", "203", "218", "141", "204"):
            mob, binding = data["selection"][mid], data["combat_probes"]["bindings"][mid]
            poses = [mob_ranged.sample(mob, binding, t, True)["pose"] for t in range(8, 8 + len(binding["attack_samples"]))]
            self.assertEqual(list(dict.fromkeys(poses)), list(dict.fromkeys(mob["actions"]["attack-a"]["poses"])), mid)
        binding = data["combat_probes"]["bindings"]["203"]
        self.assertEqual([mob_ranged.sample(data["selection"]["203"], binding, t)["pose"] for t in (8, 10, 12, 16)], [4, 5, 6, 7])

    def test_projectile_curves_and_head_exists_only_during_flight(self):
        mob_study.load()
        start, end = (348, 396), (800, 381)
        path = mob_ranged.homing_path(start, end)
        self.assertEqual((path[0], path[-1]), (start, end))
        linear_y = start[1] + (end[1] - start[1]) * (path[1][0] - start[0]) / (end[0] - start[0])
        self.assertLess(path[1][1], linear_y - 3)
        self.assertTrue(all(a[0] <= b[0] for a, b in zip(path, path[1:])))
        self.assertIsNone(mob_ranged.flight(start, end, 11))
        self.assertEqual(mob_ranged.flight(start, end, 12), start)
        self.assertIsNone(mob_ranged.flight(start, end, 20))
        for tick in range(40):
            samples = mob_ranged.projectile_samples(start, end, tick)
            self.assertEqual(sum(frame == 0 for point, frame in samples), int(12 <= tick < 20))
        self.assertEqual(mob_ranged.projectile(0, 2).size, (28, 28))
        self.assertEqual(mob_ranged.projectile(0, 3).size, (42, 42))

    def test_afterimages_stay_at_old_positions_age_and_clear(self):
        start, end = (348, 396), (800, 381)
        old = mob_ranged.flight(start, end, 12)
        self.assertIn((old, 1), mob_ranged.projectile_samples(start, end, 13))
        self.assertIn((old, 2), mob_ranged.projectile_samples(start, end, 15))
        self.assertIn((old, 3), mob_ranged.projectile_samples(start, end, 17))
        self.assertTrue(mob_ranged.projectile_samples(start, end, 20))
        self.assertEqual(mob_ranged.projectile_samples(start, end, 26), [])
        mob_study.load()
        alpha = [sum(mob_ranged.projectile(frame, 2).getchannel("A").histogram()[1:]) for frame in range(4)]
        self.assertGreater(alpha[0], alpha[-1])

    def test_verified_regions_keep_body_weapons_and_source_partition(self):
        data = mob_study.load()
        for mid in ("222", "203", "218", "141", "204"):
            mob, binding = data["selection"][mid], data["combat_probes"]["bindings"][mid]
            images, origin = mob_study.canvases(mob_study.pose_draws(mob))
            bodies, effects = mob_ranged.boss_layers(mob, binding["effect_regions"], images, origin)
            for pose in set(binding["attack_samples"]):
                if mid == "204" and pose == 6:
                    self.assertIsNone(bodies[pose].getbbox())
                    self.assertEqual(binding["body_hold"]["6"], 5)
                    self.assertIsNotNone(bodies[5].getbbox())
                else:
                    self.assertIsNotNone(bodies[pose].getbbox(), (mid, pose))
                combined = bodies[pose].copy()
                for image, (x, y) in effects[pose]:
                    combined.alpha_composite(image, (origin[0] + x, origin[1] + y))
                # Kylin flames interleave with a limb; near uses the untouched original ordering.
                if not (mid == "141" and pose == 7):
                    self.assertEqual(combined.tobytes(), images[pose].tobytes(), (mid, pose))
            if mid == "218":
                self.assertTrue(set(binding["effect_regions"]).isdisjoint({21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31}))

    def test_far_effect_is_at_target_while_fx_only_pose_holds_body(self):
        data = mob_study.load()
        mob, binding = data["selection"]["204"], data["combat_probes"]["bindings"]["204"]
        body = Image.new("RGBA", (2, 2), "blue")
        bodies = [body] * 10
        bodies[6] = Image.new("RGBA", (2, 2))
        actors = {0: Image.new("RGBA", (1, 1)), 21: Image.new("RGBA", (1, 1))}
        fx = {6: [(Image.new("RGBA", (4, 4), "red"), (168, -105))]}
        for mirrored in (False, True):
            scene = mob_ranged.scene("204", mob, binding, bodies, (0, 0), actors, [], 12,
                                     True, mirrored, layers=(bodies, fx))
            reflect = (lambda x: mob_ranged.WIDTH - 1 - x) if mirrored else (lambda x: x)
            self.assertEqual(scene.getpixel((reflect(305), 435)), (0, 0, 255))
            self.assertEqual(scene.getpixel((reflect(800), 381)), (255, 0, 0))
            self.assertNotEqual(scene.getpixel((reflect(300), 381)), (255, 0, 0))

    def test_ong_hovers_and_descends_for_near_sting_without_using_crying_pose(self):
        data = mob_study.load()
        mob, binding = data["selection"]["134"], data["combat_probes"]["bindings"]["134"]
        near = mob_ranged.sample(mob, binding, 12)
        far = mob_ranged.sample(mob, binding, 12, True)
        self.assertEqual((near["pose"], far["pose"]), (2, 2))
        self.assertLess(far["dy"], near["dy"])
        self.assertLess(near["dy"], 0)

    def test_roster_has_no_clipped_swing_or_fx_and_mirrors_whole_scene(self):
        data = mob_study.load()
        actors = {0: Image.new("RGBA", (1, 1)), 21: Image.new("RGBA", (1, 1))}
        for mid, binding in data["combat_probes"]["bindings"].items():
            mob = data["selection"][mid]
            images, origin = mob_study.canvases(mob_study.pose_draws(mob))
            layers = mob_ranged.boss_layers(mob, binding["effect_regions"], images, origin) if mob["boss"] else None
            for ranged in (False, True):
                for tick in range(40):
                    state = mob_ranged.sample(mob, binding, tick, ranged)
                    pose = state["pose"]
                    held = binding.get("body_hold", {}).get(str(pose), pose)
                    image = layers[0][held] if ranged and layers else images[pose]
                    if state["lean"]:
                        image = image.rotate(state["lean"], Image.Resampling.NEAREST, center=origin)
                    parts = [(image, (mob_ranged.SOURCE[0] - origin[0] + state["dx"],
                                      mob_ranged.SOURCE[1] - origin[1] + state["dy"]))]
                    if ranged and layers:
                        rx, ry = binding["effect_root_offset"]
                        parts += [(im, (mob_ranged.FAR_X + rx + x, mob_ranged.SOURCE[1] + ry + y)) for im, (x, y) in layers[1][pose]]
                    for image, (x, y) in parts:
                        box = image.getbbox()
                        if box:
                            self.assertTrue(0 <= x + box[0] < x + box[2] <= mob_ranged.WIDTH, (mid, tick, ranged))
                            self.assertTrue(100 <= y + box[1] < y + box[3] < mob_ranged.HEIGHT - 65, (mid, tick, ranged))
                right = mob_ranged.scene(mid, mob, binding, images, origin, actors, [], 12, ranged, layers=layers)
                left = mob_ranged.scene(mid, mob, binding, images, origin, actors, [], 12, ranged, True, layers)
                crop = (0, 100, mob_ranged.WIDTH, mob_ranged.HEIGHT - 80)
                self.assertEqual(ImageOps.mirror(right).crop(crop).tobytes(), left.crop(crop).tobytes(), (mid, ranged))

    def test_impact_appears_at_target_chest_only_at_impact_time(self):
        stage = Image.new("RGBA", (1000, 560))
        with patch.object(mob_study.build, "fragment", return_value=Image.new("RGBA", (6, 6), "red")):
            mob_ranged.impact(stage, [{"id": 1}], -1, (800, 435))
            self.assertIsNone(stage.getbbox())
            mob_ranged.impact(stage, [{"id": 1}], 0, (800, 435))
            self.assertEqual(stage.getbbox(), (797, 378, 803, 384))

    def test_explicit_alpha_cleanup_changes_only_recorded_rectangle(self):
        im = Image.new("RGBA", (4, 4), "red")
        expected = im.copy()
        expected.paste((0, 0, 0, 0), (0, 0, 2, 1))
        entry = {"rectangles_density3": [[0, 0, 2, 1]],
                 "before_rgba_sha256": mob_study.build.pixel_hash(im),
                 "after_rgba_sha256": mob_study.build.pixel_hash(expected)}
        self.assertEqual(mob_study.clean_region(im, entry).tobytes(), expected.tobytes())
        self.assertEqual(im.getpixel((0, 0)), (255, 0, 0, 255))
        with self.assertRaises(AssertionError):
            mob_study.clean_region(expected, entry)

    def test_hit_reaction_returns_to_current_move_phase_and_keeps_attack_clock(self):
        move = {"mode": "loop", "poses": [1, 1, 2, 2, 3, 3]}
        attack = {"mode": "once", "poses": [4, 4, 5, 6, 7]}
        hit = dict(move, mode="reaction", reaction_pose=9, attack_poses=attack["poses"])
        for tick in range(24):
            expected = 9 if tick in (5, 6) else mob_study.sample(move, tick, [0])[0]
            self.assertEqual(expected, mob_study.sample(hit, tick, [0])[0])
        for tick in range(24, 48):
            self.assertEqual(mob_study.sample(attack, tick, [0])[:2], mob_study.sample(hit, tick, [0])[:2])
        self.assertTrue(mob_study.sample(hit, 5, [0])[2])
        self.assertFalse(mob_study.sample(hit, 7, [0])[2])

    def test_death_rises_bounces_and_exits_without_alpha_fade_in_both_facings(self):
        action = {"mode": "ballistic", "poses": [2]}
        for airborne, landing, floor in ((False, 8, 0), (True, 12, 96)):
            path = [mob_study.death_offset(t, airborne) for t in range(24)]
            self.assertLess(min(y for x, y in path), 0)
            self.assertEqual(path[landing + 2][1], floor)
            self.assertLess(path[landing + 3][1], floor)
            self.assertGreater(path[-1][1], 400)
            for tick, (x, y) in enumerate(path):
                self.assertEqual(mob_study.death_offset(tick, airborne, True), (-x, y))
                self.assertEqual(mob_study.sample(action, tick, [0])[1], 255)

    def test_selected_roster_has_distinct_lv8_and_corrected_bee_actions(self):
        data = mob_study.load()
        self.assertEqual(data["selection"]["131"]["game_name"], "Trúc Giáp Thú")
        self.assertEqual(data["selection"]["178"]["reference_for"], "Sương Lang")
        bee = data["selection"]["134"]["actions"]
        self.assertEqual(bee["attack-a"]["poses"], [2])
        self.assertEqual(bee["hit"]["reaction_pose"], 3)
        self.assertEqual(bee["death"]["poses"], [3])
        self.assertEqual(data["selection"]["0"]["actions"]["death"]["mode"], "break")
        self.assertTrue(all(data["selection"][k]["actions"]["death"]["mode"] == "candidate" for k in ("141", "204")))

    def test_shared_action_is_not_a_second_animation_and_holds_survive_dedup(self):
        self.assertEqual(mob_study.loop_unit([2, 2, 3, 3] * 3), [2, 2, 3, 3])
        self.assertEqual(mob_study.sample({"mode": "shared", "poses": []}, 0, [0]), (None, 0, False))

    def test_204_corpse_separation_and_missing_pose_stays_missing(self):
        data = mob_study.load()
        mob = data["selection"]["204"]
        self.assertNotIn(9, mob_study.pose_keys(mob))
        self.assertIn("death-fragment", mob_study.pose_keys(mob))
        self.assertEqual(mob["frame_overrides"]["8"], mob["frames"][8][:-1])
        self.assertEqual(mob["extra_poses"]["death-fragment"], mob["frames"][8][-1:])
        self.assertEqual(mob["actions"]["attack-b"]["missing_source_poses"], [9])
        images, origin = mob_study.canvases(mob_study.pose_draws(mob))
        for image in images:
            self.assertEqual(image.width // 2, origin[0])

    def test_grid_mirror_keeps_anchor_and_reflects_the_assembly(self):
        body = Image.new("RGBA", (21, 10))
        body.paste("red", (2, 2, 5, 7))
        body.paste("blue", (12, 1, 19, 9))
        actions = {name: {"mode": "loop", "poses": [0], "label": name, "basis": "source"}
                   for name in mob_study.ACTIONS}
        mob = {"boss": 0, "assets": ["999_0"], "actions": actions}
        normal = mob_study.action_grid(mob, [body], (10, 9), 0)
        mirrored = mob_study.action_grid(mob, [body], (10, 9), 0, True)
        box = (195, 124, 216, 134)
        self.assertEqual(mirrored.crop(box).tobytes(), ImageOps.mirror(normal.crop(box)).tobytes())
        self.assertEqual(normal.getpixel((197, 127)), (255, 0, 0))
        self.assertEqual(mirrored.getpixel((213, 127)), (255, 0, 0))


if __name__ == "__main__":
    unittest.main()
