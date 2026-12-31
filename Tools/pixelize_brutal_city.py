#!/usr/bin/env python3
"""
Upgrades ALL 22 sprites in Assets/Resources/FantasiaBrutalCity/ into crisp,
authentic 16-bit/32-bit RPG Pixel Art (binary alpha, bold dark outlines, cohesive
concrete + warm sodium-amber palette, Bayer 2x2 dithering, FilterMode.Point).
Strips all blurry alpha halos (lamp glow, antenna halo, soft drop shadows) and
redraws trees cleanly as layered pixel-art foliage clusters.
Preserves exact WxH dimensions, .meta GUIDs, and pivots.
"""
import glob
import os
import re
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixelize_modern_maps import pixelize_sprite, set_meta_point_filter, BAYER2

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(ROOT, "Assets", "Resources", "FantasiaBrutalCity")

OUTLINE = (24, 24, 30, 255)


def hard_alpha_cleanup(im: Image.Image, thresh: int = 180) -> Image.Image:
    """Kill soft translucent glow halos/drop shadows so pixel sprites have razor edges."""
    arr = np.array(im.convert("RGBA"))
    a = arr[:, :, 3]
    arr[:, :, 3] = np.where(a >= thresh, 255, 0)
    return Image.fromarray(arr, "RGBA")


def draw_pixel_tree_canopy(im: Image.Image, variant: int) -> Image.Image:
    """Redraw brutal_tree_00 / brutal_tree_01 as crisp layered 16-bit pixel-art trees
    standing inside their concrete planter pit (replacing smooth flat circles)."""
    W, H = im.size
    bw = 2
    nw, nh = W // bw, H // bw
    small = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    d = ImageDraw.Draw(small)

    # Colors: crisp brutalist concrete pit + olive-sage layered foliage + warm dark bark
    c_pit_hi = (176, 180, 188, 255)
    c_pit_l = (132, 136, 146, 255)
    c_pit_r = (92, 96, 106, 255)
    c_soil_a = (84, 62, 46, 255)
    c_soil_b = (68, 48, 36, 255)
    c_bark_l = (118, 86, 62, 255)
    c_bark_d = (78, 54, 38, 255)
    c_leaf_dk = (44, 64, 48, 255)
    c_leaf_md = (72, 98, 68, 255)
    c_leaf_hi = (114, 142, 96, 255)
    c_leaf_sp = (146, 174, 118, 255)

    cx = nw // 2
    # Isometric concrete square tree pit at bottom
    py_bot = nh - 4
    pit_top = [(cx, py_bot - 22), (cx + 26, py_bot - 10), (cx, py_bot + 2), (cx - 26, py_bot - 10)]
    pit_left = [(cx - 26, py_bot - 10), (cx, py_bot + 2), (cx, py_bot + 5), (cx - 26, py_bot - 7)]
    pit_right = [(cx + 26, py_bot - 10), (cx, py_bot + 2), (cx, py_bot + 5), (cx + 26, py_bot - 7)]
    d.polygon(pit_top, fill=c_pit_hi, outline=OUTLINE)
    d.polygon(pit_left, fill=c_pit_l, outline=OUTLINE)
    d.polygon(pit_right, fill=c_pit_r, outline=OUTLINE)
    soil = [(cx, py_bot - 19), (cx + 20, py_bot - 10), (cx, py_bot - 1), (cx - 20, py_bot - 10)]
    d.polygon(soil, fill=c_soil_a, outline=OUTLINE)
    # Subtle pixel soil stipple
    for sx in range(cx - 14, cx + 15, 3):
        for sy in range(py_bot - 16, py_bot - 3, 2):
            if abs(sx - cx) / 18.0 + abs(sy - (py_bot - 10)) / 8.0 < 0.85 and (sx + sy) % 2 == 0:
                d.point((sx, sy), fill=c_soil_b)

    if variant == 0:
        # Broad architectural oak/plane tree
        d.rectangle((cx - 5, py_bot - 56, cx + 5, py_bot - 9), fill=c_bark_l, outline=OUTLINE)
        d.rectangle((cx + 1, py_bot - 55, cx + 4, py_bot - 10), fill=c_bark_d)
        # Pixelated organic clusters (dark shadow -> mid -> lit crown)
        blobs_dk = [
            (cx - 20, py_bot - 70, 12), (cx + 18, py_bot - 68, 12), (cx - 2, py_bot - 62, 15),
            (cx - 18, py_bot - 84, 11), (cx + 16, py_bot - 82, 11), (cx, py_bot - 90, 14),
        ]
        blobs_md = [
            (cx - 18, py_bot - 73, 10), (cx + 15, py_bot - 72, 10), (cx - 3, py_bot - 68, 12),
            (cx - 15, py_bot - 86, 10), (cx + 12, py_bot - 85, 10), (cx - 2, py_bot - 92, 12),
        ]
        blobs_hi = [
            (cx - 16, py_bot - 89, 7), (cx - 4, py_bot - 95, 8), (cx + 10, py_bot - 87, 6),
            (cx - 17, py_bot - 76, 6), (cx + 6, py_bot - 74, 6),
        ]
        blobs_sp = [(cx - 5, py_bot - 98, 4), (cx - 16, py_bot - 91, 3)]
    else:
        # Tall slender architectural cypress/conifer
        d.rectangle((cx - 4, py_bot - 42, cx + 4, py_bot - 9), fill=c_bark_l, outline=OUTLINE)
        d.rectangle((cx + 1, py_bot - 41, cx + 3, py_bot - 10), fill=c_bark_d)
        blobs_dk = [
            (cx, py_bot - 38, 15), (cx, py_bot - 52, 13), (cx, py_bot - 66, 11),
            (cx, py_bot - 80, 9), (cx, py_bot - 92, 6),
        ]
        blobs_md = [
            (cx - 2, py_bot - 41, 13), (cx - 2, py_bot - 55, 11), (cx - 2, py_bot - 69, 9),
            (cx - 1, py_bot - 83, 7), (cx - 1, py_bot - 94, 5),
        ]
        blobs_hi = [
            (cx - 5, py_bot - 44, 7), (cx - 4, py_bot - 58, 6), (cx - 3, py_bot - 72, 5),
            (cx - 2, py_bot - 85, 4),
        ]
        blobs_sp = [(cx - 4, py_bot - 74, 3), (cx - 2, py_bot - 95, 2)]

    for bx, by, r in blobs_dk:
        d.ellipse((bx - r, by - r, bx + r, by + r), fill=c_leaf_dk)
    for bx, by, r in blobs_md:
        d.ellipse((bx - r, by - r, bx + r, by + r), fill=c_leaf_md)
    for bx, by, r in blobs_hi:
        d.ellipse((bx - r, by - r, bx + r, by + r), fill=c_leaf_hi)
    for bx, by, r in blobs_sp:
        d.ellipse((bx - r, by - r, bx + r, by + r), fill=c_leaf_sp)

    # Crisp 1-pixel dark outline strictly around foliage canopy edges + Bayer texture
    px = small.load()
    leaf_set = {c_leaf_dk, c_leaf_md, c_leaf_hi, c_leaf_sp}
    to_outline = []
    for y in range(1, nh - 1):
        for x in range(1, nw - 1):
            if px[x, y][3] == 0:
                if any(px[x + dx, y + dy] in leaf_set for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    to_outline.append((x, y))
    for x, y in to_outline:
        px[x, y] = OUTLINE
    # Add subtle pixel leaf dithering for hand-pixeled look
    for y in range(2, nh - 12):
        for x in range(2, nw - 2):
            c = px[x, y]
            if c == c_leaf_md and (x + y * 3) % 5 == 0:
                px[x, y] = c_leaf_dk
            elif c == c_leaf_hi and (x * 2 + y) % 7 == 0:
                px[x, y] = c_leaf_md

    return small.resize((W, H), Image.NEAREST)


def clean_brutalist_tile(fp: str) -> Image.Image:
    im = Image.open(fp).convert("RGBA")
    im = hard_alpha_cleanup(im, thresh=140)
    im = ImageEnhance.Contrast(im).enhance(1.12)
    return pixelize_sprite(
        im,
        block=2,
        n_colors=14,
        dither_strength=4.5,
        preserve_outlines=True,
        outline_lum_thresh=115.0,
        outline_contrast_thresh=24.0,
        outline_blend=0.65,
    )


def boost_brutalist_building(im: Image.Image, block: int, n_colors: int) -> Image.Image:
    """Clean glow/shadow halos, deepen concrete contrast & amber window pop, then pixelize."""
    im = hard_alpha_cleanup(im, thresh=190)
    rgb = Image.new("RGB", im.size, (0, 0, 0))
    rgb.paste(im.convert("RGB"), mask=im.split()[3])
    rgb = ImageEnhance.Contrast(rgb).enhance(1.16)
    rgb = ImageEnhance.Color(rgb).enhance(1.22)
    out_in = Image.merge("RGBA", (*rgb.split(), im.split()[3]))
    return pixelize_sprite(
        out_in,
        block=block,
        n_colors=n_colors,
        dither_strength=5.0,
        preserve_outlines=True,
        outline_lum_thresh=125.0,
        outline_contrast_thresh=22.0,
        outline_blend=0.78,
    )


def main():
    files = sorted(glob.glob(os.path.join(DIR, "*.png")))
    previews = []
    for fp in files:
        bn = os.path.basename(fp)
        im = Image.open(fp).convert("RGBA")

        if bn == "brutal_tree_00.png":
            out = draw_pixel_tree_canopy(im, variant=0)
        elif bn == "brutal_tree_01.png":
            out = draw_pixel_tree_canopy(im, variant=1)
        elif any(bn.startswith(p) for p in ("brutal_ground_", "brutal_plaza_", "brutal_path_", "brutal_water_")):
            out = clean_brutalist_tile(fp)
        elif bn in ("brutal_citadel.png", "brutal_tower_a.png", "brutal_tower_b.png", "brutal_gate.png"):
            # Monumental buildings use crisp block=3 pixel art for chunky cohesive RPG aesthetic
            out = boost_brutalist_building(im, block=3, n_colors=20)
        elif bn in ("brutal_monument.png", "brutal_bridge.png", "brutal_wall_tower.png"):
            out = boost_brutalist_building(im, block=3, n_colors=18)
        else:
            # Smaller props (lamp, bench, planter, walls) use block=2 so fine slats/windows stay legible
            out = boost_brutalist_building(im, block=2, n_colors=16)

        out.save(fp, "PNG", optimize=True)
        set_meta_point_filter(fp)
        previews.append((bn, out))
        print(f"OK {bn:28s} {out.size}")

    # Build contact preview sheet
    cols, tw, th = 6, 170, 170
    rows = (len(previews) + cols - 1) // cols
    board = Image.new("RGBA", (cols * tw, rows * th), (54, 58, 68, 255))
    dr = ImageDraw.Draw(board)
    for i, (bn, im) in enumerate(previews):
        x, y = (i % cols) * tw, (i // cols) * th
        dr.rectangle((x + 2, y + 2, x + tw - 2, y + th - 2), fill=(68, 72, 82, 255), outline=(98, 104, 118, 255))
        sc = min((tw - 14) / im.width, (th - 28) / im.height)
        nw, nh = max(1, int(im.width * sc)), max(1, int(im.height * sc))
        thumb = im.resize((nw, nh), Image.NEAREST)
        board.alpha_composite(thumb, (x + (tw - nw) // 2, y + 6 + (th - 28 - nh) // 2))
        dr.text((x + 8, y + th - 18), bn[:-4], fill=(235, 240, 248, 255))

    out_prev = "/home/pc/.gemini/antigravity/brain/0c3d11f4-d350-43b8-98a3-5a7f24d7105a/scratch/verify_brutal_sprites.png"
    board.save(out_prev)
    print(f"Updated {len(previews)} sprites + Point filter! Preview -> {out_prev}")


if __name__ == "__main__":
    main()
