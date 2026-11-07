"""Source painter and explicit review overrides; no local research needed."""

import unittest
import tempfile
from pathlib import Path
from unittest.mock import patch

from PIL import Image

import build


class PainterChecks(unittest.TestCase):
    def test_shared_asset_rejects_path_escape_and_changed_payload(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            folder = root / "assets/fragments"
            folder.mkdir(parents=True)
            path = folder / "1.png"
            Image.new("RGBA", (2, 3), (10, 20, 30, 128)).save(path)
            entry = {"file": "assets/fragments/1.png", "size": [2, 3],
                     "sha256": build.sha(path.read_bytes())}
            with patch.object(build, "HERE", root), patch.dict(build.ASSETS, {"fragments": {"1": entry}}):
                self.assertEqual(build.asset_image("fragments", 1).getpixel((0, 0)), (10, 20, 30, 128))
                entry["file"] = "../../outside.png"
                with self.assertRaises(AssertionError):
                    build.asset_image("fragments", 1)
                entry["file"] = "assets/fragments/1.png"
                Image.new("RGBA", (2, 3), "red").save(path)
                with self.assertRaises(AssertionError):
                    build.asset_image("fragments", 1)

    def fixture(self, pid, entries, projectile=False):
        entries = [dict(e, adx=e.get("adx", 0)) for e in entries]
        draws = [{"role": "weapon-action", "image": 1,
                  "x": build.ORIGIN[0] + 50, "y": build.ORIGIN[1] - 50}]
        frames = [{"draws": draws, "duration": 100} for _ in entries]
        effects = {9: [{"id": 2, "dx": 99, "dy": 99}]}
        skills = {pid: {"stand": entries, "impact": 9}}
        arrow = {"role": "projectile", "image": 1, "x": 600, "y": 550}
        with patch.object(build, "action", return_value=frames), \
             patch.object(build, "actor", return_value={"draws": [], "duration": 100}), \
             patch.object(build, "fragment", return_value=Image.new("RGBA", (60, 60), "white")), \
             patch.object(build, "mob_image", return_value=Image.new("RGBA", (78, 93))), \
             patch.object(build, "arrow_path", return_value=[arrow] * 5), \
             patch.dict(build.TEMPLATES, {pid: {"weapon": 14 if projectile else 12}}):
            return build.encounter(pid, 0, 1, [], {}, effects, {1: [1, 2, 3]}, skills)

    def test_aseprite_signed_truncation(self):
        dest = Image.new("RGBA", (1, 1), (10, 30, 50, 255))
        build.composite(dest, Image.new("RGBA", (1, 1), (0, 40, 60, 128)), (0, 0))
        self.assertEqual(dest.getpixel((0, 0)), (5, 35, 55, 255))

    def test_arrow_cardinal_sprite_transform(self):
        self.assertEqual([build.arrow_direction(*v) for v in ((1, 0), (0, 1), (-1, 0), (0, -1))],
                         [(0, 0), (0, 6), (0, 2), (0, 5)])

    def test_namecs_integer_accumulator_and_target_bounds(self):
        # Hand-traced nameCS: rx/ry retain &15 even when the shift changes from 4 to 3.
        with patch.object(build, "mob_image", return_value=Image.new("RGBA", (78, 93))), \
             patch.object(build, "target_aim", return_value=(750, 579)), \
             patch.object(build, "image_for", return_value=Image.new("RGBA", (12, 6))):
            path = build.arrow_path({"adx": 9, "ady": -16}, [1, 2, 3], 0,
                                    build.ORIGIN[0] + 270, build.ORIGIN[1])
        centers = [((d["x"] + 6) // 3, (d["y"] + 3) // 3) for d in path]
        self.assertEqual(centers, [(169, 184), (189, 186), (204, 188), (228, 190), (239, 193), (250, 193)])

    def test_review_arrow_reaches_each_selected_aim(self):
        with patch.object(build, "mob_image", return_value=Image.new("RGBA", (78, 93))), \
             patch.object(build, "image_for", return_value=Image.new("RGBA", (12, 6))):
            for mid in build.MOBS:
                path = build.arrow_path({"adx": 9, "ady": -16}, [1, 2, 3], mid, 750, 600)
                self.assertEqual((path[-1]["x"] + 6, path[-1]["y"] + 3), build.target_aim(mid, 750, 600))

    def test_namecs_left_target_keeps_signed_accumulator_behavior(self):
        with patch.object(build, "mob_image", return_value=Image.new("RGBA", (78, 93))), \
             patch.object(build, "target_aim", return_value=(210, 579)), \
             patch.object(build, "image_for", return_value=Image.new("RGBA", (12, 6))):
            path = build.arrow_path({"adx": 9, "ady": -16}, [1, 2, 3], 0, 210, 600)
        # nameCS uses signed dx+dy, so left flight is not a mirrored right-flight timing.
        self.assertEqual([((d["x"] + 6) // 3, (d["y"] + 3) // 3) for d in path],
                         [(169, 184), (119, 188), (95, 191), (82, 193), (77, 193), (70, 193)])

    def test_fly_moves_actor_and_source_vfx_together(self):
        poses = [[[0, 0, 0]] * 4 for _ in range(30)]
        parts = {i: (0, [{"id": 1, "dx": 0, "dy": 0}]) for i in (0, 1, 12, 23)}
        entry = {"status": 22, **{f"effS{c}Id": 16 if c == 0 else 0 for c in range(3)},
                 **{f"e{c}{axis}": 0 for c in range(3) for axis in ("dx", "dy")}}
        with patch.object(build, "fragment", return_value=Image.new("RGBA", (12, 12), "white")), \
             patch.dict(build.TEMPLATES, {0: {"weapon": 12}}):
            frames = build.action(0, poses, parts, {16: [{"id": 1, "dx": 0, "dy": 0}]},
                                  {0: {"fly": [entry]}}, "fly")
        draws = {d["role"]: d for d in frames[0]["draws"]}
        self.assertEqual(draws["head"]["y"], build.ORIGIN[1] - 72)
        self.assertEqual(draws["weapon-action"]["y"], build.ORIGIN[1] - 72 - 6)

    def test_airborne_projectile_launch_keeps_target_on_ground(self):
        origin = (480, 528)
        with patch.object(build, "mob_image", return_value=Image.new("RGBA", (78, 93))), \
             patch.object(build, "image_for", return_value=Image.new("RGBA", (12, 6))):
            path = build.arrow_path({"adx": 9, "ady": -16}, [1, 2, 3], 0, 750, 600, origin)
        self.assertEqual((path[0]["x"] + 6, path[0]["y"] + 3), (507, 480))
        self.assertGreater(path[-1]["y"], path[0]["y"])
        self.assertLessEqual(path[-1]["y"] + 3, 600)

    def test_empty_fly_does_not_fall_back_to_stand(self):
        with patch.object(build, "actor", side_effect=AssertionError("Unexpected fallback")):
            self.assertEqual(build.action(58, [], {}, {}, {58: {"stand": [{"status": 13}], "fly": []}}, "fly"), [])

    def test_jizokuzan_weapon_tail_does_not_restore_back_carry(self):
        entry = {"status": 13, **{f"effS{c}Id": 6 if c == 0 else 0 for c in range(3)},
                 **{f"e{c}{axis}": 0 for c in range(3) for axis in ("dx", "dy")}}
        with patch.object(build, "actor", return_value={"draws": [{"role": "weapon-back", "image": 1, "x": 0, "y": 0}], "duration": 100}), \
             patch.object(build, "fragment", return_value=Image.new("RGBA", (12, 12), "white")), \
             patch.dict(build.TEMPLATES, {2: {"weapon": 12}}):
            frames = build.action(2, [], {}, {6: [{"id": 1, "dx": 0, "dy": 0}] * 2}, {2: {"stand": [entry]}})
        self.assertEqual(len(frames), 2)
        self.assertTrue(all("weapon-back" not in {d["role"] for d in f["draws"]} for f in frames))

    def test_stage_depth_keeps_channels_and_impact_in_order(self):
        self.assertLess(build.ROLES.index("upper"), build.ROLES.index("head"))
        self.assertLess(build.ROLES.index("mob"), build.ROLES.index("source-vfx-0"))
        self.assertLess(build.ROLES.index("source-vfx-0"), build.ROLES.index("source-vfx-1"))
        self.assertLess(build.ROLES.index("source-vfx-1"), build.ROLES.index("source-vfx-2"))
        self.assertEqual(build.ROLES[-1], "target-impact")

    def test_jizokuzan_fly_tail_finishes_the_second_swing(self):
        def entry(pose, effect=0):
            return {"status": pose, **{f"effS{c}Id": effect if c == 0 else 0 for c in range(3)},
                    **{f"e{c}{axis}": 0 for c in range(3) for axis in ("dx", "dy")}}
        stand = [entry(p) for p in (13, 14, 15, 16, 16, 13, 17, 18, 19, 20, 15, 17, 18, 19, 20)]
        fly = [entry(p, 6 if i == 1 else 0) for i, p in enumerate((22,23,24,25,25,22,26,27,28,29,24))]
        with patch.object(build, "actor", side_effect=lambda p, *a, **k: {"pose": p, "draws": [], "duration": 100}), \
             patch.object(build, "fragment", return_value=Image.new("RGBA", (12, 12), "white")), \
             patch.dict(build.TEMPLATES, {2: {"weapon": 12}}):
            frames = build.action(2, [], {}, {6: [{"id": 1, "dx": 0, "dy": 0}] * 15},
                                  {2: {"stand": stand, "fly": fly}}, "fly")
        self.assertEqual([f["pose"] for f in frames[11:]], [26, 27, 28, 29, 29])
        self.assertTrue(all(f["source_step"] is None for f in frames[11:]))

    def test_review_aim_tracks_each_selected_silhouette(self):
        self.assertEqual([build.target_aim(mid, 750, 600) for mid in (0, 53, 178, 134)],
                         [(750, 555), (738, 579), (714, 564), (741, 564)])

    def test_bow_fly_keeps_target_and_impact_on_ground(self):
        entry = {"arrowId": 1, "adx": 0}
        with patch.object(build, "action", return_value=[{"draws": [], "duration": 100}]), \
             patch.object(build, "actor", return_value={"draws": [], "duration": 100}), \
             patch.object(build, "fragment", return_value=Image.new("RGBA", (60, 60), "white")), \
             patch.object(build, "mob_image", return_value=Image.new("RGBA", (78, 93))), \
             patch.object(build, "arrow_path", return_value=[{"role": "projectile", "image": 1, "x": 600, "y": 480}]), \
             patch.dict(build.TEMPLATES, {16: {"weapon": 14}}):
            _, hit, timing = build.encounter(16, 0, 1, [], {}, {9: [{"id": 2}]},
                {1: [1, 2, 3]}, {16: {"fly": [entry], "impact": 9}}, "fly")
        self.assertEqual(timing["target_feet"], [(750, 600)])
        self.assertEqual(timing["target_aim"], [750, 555])
        impact = next(d for d in hit[1]["draws"] if d["role"] == "target-impact")
        self.assertEqual(impact["y"] + 60, 600)
        self.assertNotIn("target_platform", hit[1])

    def test_maajizangeki_fly_ring_uses_forward_stand_anchor_without_mutating_source(self):
        entry = {"status": 23, **{f"effS{c}Id": 94 if c == 0 else 0 for c in range(3)},
                 **{f"e{c}{axis}": 0 for c in range(3) for axis in ("dx", "dy")}}
        with patch.object(build, "actor", return_value={"draws": [], "duration": 100}), \
             patch.object(build, "fragment", return_value=Image.new("RGBA", (12, 12), "white")), \
             patch.dict(build.TEMPLATES, {46: {"weapon": 12}}):
            frames = build.action(46, [], {}, {94: [{"id": 1, "dx": 0, "dy": -16}]},
                                  {46: {"fly": [entry]}}, "fly")
        ring = frames[0]["draws"][0]
        self.assertEqual((ring["x"] + 6, ring["y"] + 6), (555, 474))
        self.assertEqual((entry["e0dx"], entry["e0dy"]), (0, 0))

    def test_wolf_178_review_excludes_source_death_pose(self):
        with patch.object(build, "mob_image", return_value=Image.new("RGBA", (150, 120))):
            self.assertEqual([build.mob_draw(178, t, 0, 0)["mob"][1] for t in range(8)],
                             [0, 1, 2, 3] * 2)
            self.assertEqual([build.mob_draw(134, t, 0, 0)["mob"][1] for t in range(4)], [1, 1, 0, 0])

    def test_melee_dispatch_and_target_anchor(self):
        _, hit, timing = self.fixture(0, [{"arrowId": 0} for _ in range(6)])
        self.assertEqual(timing["impact_steps"], [4])
        impact = next(d for d in hit[4]["draws"] if d["role"] == "target-impact")
        self.assertEqual((impact["x"], impact["y"]), (build.ORIGIN[0] + 80 - 30, build.ORIGIN[1] - 60))

    def test_new_release_replaces_inflight_arrow(self):
        entries = [{"arrowId": int(n in (1, 4))} for n in range(8)]
        _, hit, timing = self.fixture(16, entries, True)
        self.assertEqual(timing["release_steps"], [1, 4])
        self.assertEqual(timing["impact_steps"], [9])
        self.assertFalse(any(d["role"] == "target-impact" for f in hit[:9] for d in f["draws"]))

    def test_large_arrow_gets_flight_room_after_its_forward_launch(self):
        _, _, timing = self.fixture(67, [{"arrowId": 1, "adx": 85}], True)
        self.assertEqual(timing["target_feet"], [(885, 600)])

    def test_selected_outfits_replace_both_channels_and_never_reuse_orange_tumble(self):
        poses, parts, *_ = build.load()
        for outfit, binding in build.OUTFITS.items():
            for pose in range(30):
                frame = build.actor(pose, poses, parts, outfit=outfit)
                rendered = 7 if outfit != "default" and pose in (8, 9, 10, 11) else pose
                self.assertEqual((frame["outfit"], frame["render_pose"]), (outfit, rendered))
                draws = {d["role"]: d for d in frame["draws"]}
                for role, channel in (("upper", 2), ("lower", 1)):
                    expected = parts[binding[role]][1][poses[rendered][channel][0]]["id"]
                    if build.fragment(expected).getbbox():
                        self.assertEqual(draws[role]["image"], expected)
                    else:
                        self.assertNotIn(role, draws)
                if outfit != "default":
                    self.assertNotIn(draws["head"]["image"], (1, 2, 3, 4))

    def test_original_default_pixels_and_spin_are_preserved(self):
        poses, parts, *_ = build.load()
        expected = {0: "b577e4c73d3f04a2c8c28ecf946d9beeaa712e47d96e639998be318443ee8620",
                    8: "740fcabc1454071d1cbcc3cbd02e9403b553bb1659b4af862066b1c82dae7287",
                    11: "b253ee0a8eb2127f69e561fae8977404f598df4df3d67e15e391a6984c1d8109"}
        for pose, digest in expected.items():
            frame = build.actor(pose, poses, parts)
            self.assertEqual(frame["render_pose"], pose)
            self.assertEqual(build.pixel_hash(build.compose(frame, (192, 192), (384, 436))), digest)

    def test_outfit_is_stable_through_stand_fly_impact_and_recovery(self):
        poses, parts, effects, arrows, skills, _ = build.load()
        for outfit in build.OUTFITS:
            for pid in (0, 16):
                for branch in ("stand", "fly"):
                    miss, hit, timing = build.encounter(pid, 0, 1, poses, parts, effects, arrows, skills,
                                                        branch, outfit=outfit)
                    self.assertEqual(timing["outfit"], outfit)
                    for frame in miss + hit:
                        self.assertEqual(frame["outfit"], outfit)
                        for role, channel in (("upper", 2), ("lower", 1)):
                            draw = next(d for d in frame["draws"] if d["role"] == role)
                            index = poses[frame["render_pose"]][channel][0]
                            self.assertEqual(draw["image"], parts[build.OUTFITS[outfit][role]][1][index]["id"])


if __name__ == "__main__":
    unittest.main()
