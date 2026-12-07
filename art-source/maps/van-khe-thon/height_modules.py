"""Exact native crops approved with Height V1; no redraw, scaling or filtering."""
import draw_terrain


def assets():
    source=draw_terrain.assets()
    return {
        'wall_roots_right_preview_72':source['wall_roots_right'].crop((0,0,72,72)),
        'wall_roots_left_preview_72':source['wall_roots_left'].crop((0,0,72,72)),
        'wall_roots_right_preview_144':source['wall_roots_right'].crop((0,0,72,144)),
    }
