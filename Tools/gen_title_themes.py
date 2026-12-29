#!/usr/bin/env python3
"""
Generates 4 cohesive pixel-art parallax themes for Fantasia Chronicles' Main Menu:
  - tet       (Tết / Lunar New Year)
  - christmas (Giáng Sinh / Christmas)
  - halloween (Halloween)
  - newyear   (Năm Mới / New Year)

Outputs crisp 480x270 (sky, moon, fg_frame) and seamless 1440x270 (clouds, mid_world)
assets under Assets/Resources/TitlePixel/Themes/<theme>/ with Unity .meta files
matching TitlePixel import settings (FilterMode.Point, Uncompressed, unique GUIDs).

Also writes 4 full 1280x720 menu mockups to scratch/ for visual inspection.
"""
import os
import math
import hashlib
import random
from PIL import Image, ImageDraw

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TITLE_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "TitlePixel")
OUT_BASE = os.path.join(TITLE_DIR, "Themes")
TEMPLATE_META = os.path.join(TITLE_DIR, "title_px_mid_world.png.meta")

W, H = 480, 270
PW = 1440  # 3x screen seamless parallax loop


def write_meta(png_path, repeat_u=False):
    rel = os.path.relpath(png_path, PROJECT_ROOT).replace("\\", "/")
    guid = hashlib.md5(("fantasia_title_theme:" + rel).encode("utf-8")).hexdigest()
    txt = open(TEMPLATE_META, "r", encoding="utf-8").read()
    import re
    txt = re.sub(r"^guid:\s*[0-9a-f]+", f"guid: {guid}", txt, count=1, flags=re.M)
    wrap_u = 0 if repeat_u else 1
    txt = re.sub(r"wrapU:\s*\d+", f"wrapU: {wrap_u}", txt, count=1)
    # Clamp V always
    txt = re.sub(r"wrapV:\s*\d+", "wrapV: 1", txt, count=1)
    with open(png_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(txt)


def draw_stepped_circle(d, cx, cy, r, color, step=1):
    for yy in range(-r, r + 1, step):
        dx = int(math.sqrt(max(0, r * r - yy * yy)))
        dx = (dx // step) * step
        d.rectangle([cx - dx, cy + yy, cx + dx + step - 1, cy + yy + step - 1], fill=color)


def draw_sky_bands(bands, dither_seed=7):
    im = Image.new("RGB", (W, H))
    px = im.load()
    rng = random.Random(dither_seed)
    n = len(bands) - 1
    for y in range(H):
        t = (y / (H - 1)) * n
        i = min(n - 1, int(t))
        frac = t - i
        # Stepped Bayer-like quantization for crisp retro pixel look
        q = int(frac * 6) / 6.0
        c0, c1 = bands[i], bands[i + 1]
        for x in range(W):
            use_next = frac > 0.5 and ((x + y) % 2 == 0)
            use_prev = frac < 0.25 and ((x * 3 + y) % 4 == 0)
            if use_next:
                col = tuple(int(c0[k] + (c1[k] - c0[k]) * min(1.0, q + 0.18)) for k in range(3))
            elif use_prev:
                col = c0
            else:
                col = tuple(int(c0[k] + (c1[k] - c0[k]) * q) for k in range(3))
            px[x, y] = col
    return im


def draw_clouds_layer(color_hi, color_mid, color_lo, seed=10, count=14):
    im = Image.new("RGBA", (PW, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rng = random.Random(seed)
    for _ in range(count):
        cx = rng.randint(0, PW - 1)
        cy = rng.randint(24, 152)
        cw = rng.randint(62, 130)
        ch = rng.randint(10, 18)
        for ox in (-PW, 0, PW):
            x0 = cx + ox - cw // 2
            x1 = cx + ox + cw // 2
            if x1 < -20 or x0 > PW + 20:
                continue
            d.rectangle([x0, cy, x1, cy + ch], fill=color_mid)
            d.rectangle([x0 + 8, cy - 5, x1 - 14, cy], fill=color_hi)
            d.rectangle([x0 + 18, cy - 9, x1 - 36, cy - 5], fill=color_hi)
            d.rectangle([x0 + 4, cy + ch - 4, x1 - 6, cy + ch], fill=color_lo)
    return im


def draw_blossom_tree(d, x, ground_y, h, trunk_c, leaf_dark, leaf_mid, leaf_hi, rng, sway=0):
    # Gnarled curving trunk
    tw = max(4, h // 11)
    for seg in range(h // 2):
        t = seg / max(1, h // 2)
        bx = x + int(math.sin(t * 2.5 + sway) * 6 * t)
        by = ground_y - seg * 2
        w = max(2, int(tw * (1.0 - t * 0.55)))
        d.rectangle([bx - w // 2, by - 2, bx + w // 2, by], fill=trunk_c)
    top_x = x + int(math.sin(2.5 + sway) * 6)
    top_y = ground_y - h
    # Branches
    for side in (-1, 1):
        for b in range(2):
            by0 = ground_y - int(h * (0.48 + b * 0.22))
            bx0 = x + int(math.sin((0.48 + b * 0.22) * 2.5 + sway) * 4)
            blen = int(h * (0.36 - b * 0.08))
            for s in range(blen):
                px = bx0 + side * s
                py = by0 - int(s * 0.42 + math.sin(s * 0.22) * 2)
                d.rectangle([px, py, px + 2, py + 2], fill=trunk_c)
    # Layered pixel blossom canopy
    for ox, oy, r in [
        (0, -4, h // 3),
        (-h // 3, 2, h // 4),
        (h // 3, 3, h // 4),
        (-h // 5, -h // 5, h // 4),
        (h // 5, -h // 6, h // 4),
    ]:
        draw_stepped_circle(d, top_x + ox, top_y + oy + 8, r, leaf_dark, step=2)
    for ox, oy, r in [
        (0, -6, h // 3 - 2),
        (-h // 3 + 2, 0, h // 4 - 2),
        (h // 3 - 2, 1, h // 4 - 2),
    ]:
        draw_stepped_circle(d, top_x + ox, top_y + oy + 6, r, leaf_mid, step=2)
    # Sparkling blossom dots
    for _ in range(int(h * 1.15)):
        ang = rng.uniform(0, math.pi * 2)
        rad = rng.uniform(0, h * 0.56)
        bx = int(top_x + math.cos(ang) * rad * 1.1)
        by = int(top_y + 6 + math.sin(ang) * rad * 0.65)
        d.rectangle([bx, by, bx + 1, by + 1], fill=leaf_hi)


def draw_lantern(d, cx, top_y, lw=12, lh=16, string_len=14, sway=0):
    rope_x = cx
    body_x = cx + sway
    # Hanging cord
    d.line([(rope_x, top_y), (body_x, top_y + string_len)], fill=(238, 198, 92, 255), width=1)
    by = top_y + string_len
    # Soft outer glow
    draw_stepped_circle(d, body_x, by + lh // 2, lw + 5, (255, 110, 42, 42), step=2)
    draw_stepped_circle(d, body_x, by + lh // 2, lw, (255, 145, 58, 70), step=2)
    # Gold caps
    d.rectangle([body_x - lw // 3, by, body_x + lw // 3, by + 2], fill=(242, 196, 78, 255))
    d.rectangle([body_x - lw // 3, by + lh - 2, body_x + lw // 3, by + lh], fill=(242, 196, 78, 255))
    # Lantern body
    d.rectangle([body_x - lw // 2 + 1, by + 2, body_x + lw // 2 - 1, by + lh - 2], fill=(208, 36, 40, 255))
    d.rectangle([body_x - lw // 2, by + 4, body_x + lw // 2, by + lh - 4], fill=(228, 46, 44, 255))
    # Glowing core & ribs
    d.rectangle([body_x - lw // 4, by + 4, body_x + lw // 4, by + lh - 4], fill=(255, 134, 62, 255))
    d.rectangle([body_x - 1, by + 5, body_x + 1, by + lh - 5], fill=(255, 224, 112, 255))
    d.line([(body_x - lw // 2 + 1, by + lh // 2), (body_x + lw // 2 - 1, by + lh // 2)], fill=(156, 22, 26, 255), width=1)
    # Golden tassel
    d.line([(body_x, by + lh), (body_x + sway // 2, by + lh + 9)], fill=(246, 206, 86, 255), width=2)
    d.rectangle([body_x + sway // 2 - 2, by + lh + 8, body_x + sway // 2 + 2, by + lh + 11], fill=(238, 62, 48, 255))


def draw_pagoda_roof(d, cx, y, width, height, col_dark, col_edge):
    for row in range(height):
        t = row / max(1, height - 1)
        half = int((width * 0.5) * (0.28 + 0.72 * (t ** 0.78)))
        # Upturned eaves at bottom corners
        eave_lift = 3 if row >= height - 3 else (1 if row >= height - 6 else 0)
        d.rectangle([cx - half, y + row, cx + half, y + row], fill=col_dark)
        if eave_lift:
            d.rectangle([cx - half - 4, y + row - eave_lift, cx - half, y + row - eave_lift + 1], fill=col_edge)
            d.rectangle([cx + half, y + row - eave_lift, cx + half + 4, y + row - eave_lift + 1], fill=col_edge)
    d.rectangle([cx - width // 2 - 2, y + height - 2, cx + width // 2 + 2, y + height - 1], fill=col_edge)


def draw_pine_tree(d, x, ground_y, h, c_dark, c_mid, c_snow=None, decorated=False, rng=None):
    # Trunk
    d.rectangle([x - 3, ground_y - 10, x + 3, ground_y], fill=(44, 28, 22, 255))
    tiers = max(3, h // 22)
    for t in range(tiers):
        ty = ground_y - 8 - int(t * (h * 0.80 / tiers))
        th = int(h * 0.34)
        tw = int(h * (0.44 - t * (0.28 / max(1, tiers))))
        for row in range(th):
            frac = row / max(1, th - 1)
            hw = max(1, int(tw * frac))
            col = c_mid if row < th // 2 else c_dark
            d.rectangle([x - hw, ty - th + row, x + hw, ty - th + row], fill=col)
            if c_snow is not None and row >= th - 4:
                # Snow rim on tier tips
                sw = max(2, hw // 3)
                d.rectangle([x - hw, ty - th + row, x - hw + sw, ty - th + row], fill=c_snow)
                d.rectangle([x + hw - sw, ty - th + row, x + hw, ty - th + row], fill=c_snow)
    if decorated and rng is not None:
        # Glowing star topper
        sy = ground_y - 8 - int((tiers - 1) * (h * 0.80 / tiers)) - int(h * 0.34)
        draw_stepped_circle(d, x, sy, 8, (255, 224, 96, 75), step=2)
        d.rectangle([x - 1, sy - 5, x + 1, sy + 5], fill=(255, 240, 128, 255))
        d.rectangle([x - 5, sy - 1, x + 5, sy + 1], fill=(255, 240, 128, 255))
        baubles = [(255, 68, 72, 255), (255, 222, 86, 255), (84, 218, 255, 255), (255, 134, 212, 255)]
        for i in range(max(14, h // 4)):
            frac = rng.uniform(0.18, 0.88)
            by = ground_y - 14 - int((1.0 - frac) * h * 0.78)
            max_hw = max(4, int(frac * h * 0.34))
            bx = x + rng.randint(-max_hw, max_hw)
            bc = baubles[i % len(baubles)]
            d.rectangle([bx - 1, by - 1, bx + 1, by + 1], fill=bc)
            d.point((bx, by - 1), fill=(255, 255, 255, 255))


def draw_pumpkin(d, cx, ground_y, r=9, glowing=True):
    cy = ground_y - r + 1
    if glowing:
        draw_stepped_circle(d, cx, cy, r + 6, (255, 136, 30, 48), step=2)
    # Stem
    d.rectangle([cx - 1, cy - r - 3, cx + 1, cy - r + 1], fill=(64, 98, 42, 255))
    # Ribbed oval body
    d.ellipse([cx - r - 2, cy - r + 1, cx + r + 2, cy + r], fill=(196, 86, 20, 255))
    d.ellipse([cx - r + 1, cy - r + 1, cx + r - 1, cy + r], fill=(236, 118, 26, 255))
    d.ellipse([cx - r // 2, cy - r + 1, cx + r // 2, cy + r], fill=(248, 140, 38, 255))
    if glowing:
        eye_c = (255, 238, 112, 255)
        d.polygon([(cx - 5, cy - 1), (cx - 2, cy - 4), (cx - 1, cy - 1)], fill=eye_c)
        d.polygon([(cx + 1, cy - 1), (cx + 2, cy - 4), (cx + 5, cy - 1)], fill=eye_c)
        d.rectangle([cx - 5, cy + 3, cx + 5, cy + 5], fill=eye_c)
        d.rectangle([cx - 2, cy + 3, cx - 1, cy + 4], fill=(186, 78, 16, 255))
        d.rectangle([cx + 2, cy + 3, cx + 3, cy + 4], fill=(186, 78, 16, 255))


def draw_bat(d, cx, cy, wing=10, color=(16, 10, 22, 255)):
    # Compact pixel bat silhouette
    d.rectangle([cx - 2, cy - 1, cx + 2, cy + 2], fill=color)
    d.point((cx - 1, cy - 2), fill=color)
    d.point((cx + 1, cy - 2), fill=color)
    for side in (-1, 1):
        d.polygon([
            (cx + side * 2, cy),
            (cx + side * wing, cy - wing // 2),
            (cx + side * (wing - 1), cy + 1),
            (cx + side * (wing // 2 + 1), cy + 3),
            (cx + side * 2, cy + 2),
        ], fill=color)


def draw_firework(d, cx, cy, r, core_c, ring_c, tip_c):
    # Soft glow center
    draw_stepped_circle(d, cx, cy, r // 2 + 6, (*ring_c[:3], 34), step=2)
    rays = 16
    for i in range(rays):
        ang = (i / rays) * math.pi * 2
        length = r if i % 2 == 0 else int(r * 0.68)
        for s in range(4, length, 3):
            px = int(cx + math.cos(ang) * s)
            py = int(cy + math.sin(ang) * s)
            col = core_c if s < length * 0.4 else (ring_c if s < length * 0.8 else tip_c)
            sz = 2 if s > length * 0.72 else 1
            d.rectangle([px, py, px + sz, py + sz], fill=col)
    d.rectangle([cx - 2, cy - 2, cx + 2, cy + 2], fill=(255, 255, 240, 255))


# ==============================================================================
# THEME 1: TẾT (LUNAR NEW YEAR)
# ==============================================================================
def build_tet():
    out = os.path.join(OUT_BASE, "tet")
    os.makedirs(out, exist_ok=True)
    rng = random.Random(202601)

    # Sky: deep crimson-indigo dusk fading to warm amber-red horizon
    sky = draw_sky_bands([
        (20, 10, 24),
        (46, 16, 36),
        (86, 22, 38),
        (132, 38, 36),
        (164, 68, 42),
    ], dither_seed=11)
    sky.save(os.path.join(out, "sky.png"))
    write_meta(os.path.join(out, "sky.png"), repeat_u=False)

    # Moon: huge glowing golden full moon upper-right with crimson-gold rings
    moon = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    md = ImageDraw.Draw(moon)
    mcx, mcy = 378, 86
    draw_stepped_circle(md, mcx, mcy, 104, (255, 112, 52, 26), step=2)
    draw_stepped_circle(md, mcx, mcy, 84, (255, 158, 66, 40), step=2)
    draw_stepped_circle(md, mcx, mcy, 66, (255, 200, 96, 56), step=2)
    draw_stepped_circle(md, mcx, mcy, 50, (255, 232, 148, 255), step=1)
    draw_stepped_circle(md, mcx, mcy, 44, (255, 242, 186, 255), step=1)
    # Soft stylized craters
    draw_stepped_circle(md, mcx - 14, mcy - 12, 9, (240, 206, 128, 255), step=1)
    draw_stepped_circle(md, mcx + 15, mcy + 8, 7, (240, 206, 128, 255), step=1)
    draw_stepped_circle(md, mcx + 6, mcy - 22, 5, (242, 214, 144, 255), step=1)
    moon.save(os.path.join(out, "moon.png"))
    write_meta(os.path.join(out, "moon.png"), repeat_u=False)

    # Clouds: warm dusk-crimson clouds edged with gold
    clouds = draw_clouds_layer(
        (214, 134, 88, 125),
        (114, 42, 54, 150),
        (68, 24, 38, 170),
        seed=101, count=14
    )
    clouds.save(os.path.join(out, "clouds.png"))
    write_meta(os.path.join(out, "clouds.png"), repeat_u=True)

    # Mid-world seamless 1440x270: Vietnamese pagoda, Cổng làng, Hoa Đào, Hoa Mai, Cây Nêu, lanterns
    mid = Image.new("RGBA", (PW, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(mid)
    gy = 246
    # Rolling hill silhouette base
    for x in range(PW):
        hy = gy - 8 - int(10 * math.sin(x * 2 * math.pi / 360) + 6 * math.cos(x * 2 * math.pi / 720))
        d.line([(x, hy), (x, H)], fill=(38, 14, 24, 255))
    d.rectangle([0, gy, PW, H], fill=(24, 8, 16, 255))

    # 3 repeating cultural clusters spanning 1440px (480px each)
    for base in (0, 480, 960):
        # Curved-roof Vietnamese village gate / pagoda
        px = base + 332
        d.rectangle([px - 42, gy - 44, px + 42, gy], fill=(32, 12, 20, 255))
        # Arched doorway glow
        d.rectangle([px - 14, gy - 26, px + 14, gy], fill=(255, 164, 72, 230))
        d.rectangle([px - 9, gy - 20, px + 9, gy], fill=(255, 224, 132, 255))
        # Side lantern windows
        d.rectangle([px - 32, gy - 24, px - 22, gy - 12], fill=(255, 178, 78, 220))
        d.rectangle([px + 22, gy - 24, px + 32, gy - 12], fill=(255, 178, 78, 220))
        # Multi-tier upturned pagoda roof
        draw_pagoda_roof(d, px, gy - 58, 106, 16, (58, 16, 24, 255), (222, 168, 68, 255))
        d.rectangle([px - 26, gy - 78, px + 26, gy - 56], fill=(42, 14, 22, 255))
        d.rectangle([px - 10, gy - 72, px + 10, gy - 62], fill=(255, 198, 92, 220))
        draw_pagoda_roof(d, px, gy - 92, 74, 15, (68, 18, 26, 255), (232, 182, 78, 255))
        # Small glowing finial
        d.rectangle([px - 2, gy - 102, px + 2, gy - 92], fill=(246, 204, 92, 255))

        # Cây Nêu (bamboo New Year pole)
        nx = base + 126
        d.line([(nx, gy), (nx, gy - 110)], fill=(120, 74, 34, 255), width=2)
        d.line([(nx, gy - 108), (nx + 22, gy - 100)], fill=(166, 108, 44, 255), width=1)
        d.rectangle([nx + 12, gy - 100, nx + 24, gy - 78], fill=(214, 38, 44, 255))
        d.rectangle([nx + 15, gy - 96, nx + 21, gy - 84], fill=(250, 208, 86, 255))
        draw_lantern(d, nx + 6, gy - 104, lw=8, lh=10, string_len=6)

        # Blooming Hoa Đào (pink peach) & Hoa Mai (golden apricot)
        draw_blossom_tree(d, base + 68, gy, 72, (46, 22, 26, 255), (146, 46, 82, 255), (222, 92, 134, 255), (255, 178, 204, 255), rng, sway=0.2)
        draw_blossom_tree(d, base + 424, gy, 68, (46, 28, 20, 255), (168, 112, 24, 255), (236, 182, 42, 255), (255, 232, 112, 255), rng, sway=-0.4)

        # Lantern string across the avenue
        d.line([(base + 126, gy - 44), (base + 290, gy - 44)], fill=(238, 198, 92, 220), width=1)
        for lx in (160, 202, 244):
            draw_lantern(d, base + lx, gy - 44, lw=10, lh=13, string_len=6)

        # Small festive stall roof
        sx = base + 206
        d.rectangle([sx - 24, gy - 26, sx + 24, gy], fill=(38, 14, 20, 255))
        d.rectangle([sx - 18, gy - 16, sx + 18, gy - 4], fill=(248, 152, 62, 190))
        draw_pagoda_roof(d, sx, gy - 34, 62, 10, (124, 24, 30, 255), (232, 182, 74, 255))

    # Grass/brick trim at very bottom
    for x in range(0, PW, 4):
        bh = rng.randint(2, 6)
        d.rectangle([x, gy - bh, x + 2, gy], fill=(20, 8, 14, 255))
    mid.save(os.path.join(out, "mid_world.png"))
    write_meta(os.path.join(out, "mid_world.png"), repeat_u=True)

    # Static fg_frame: Hoa Đào branch top-left, Hoa Mai branch top-right, hanging lanterns & câu đối đỏ
    fg = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(fg)
    # Top-left arching Hoa Đào branch (draw wood FIRST, then blossoms cleanly on top)
    blossoms_l = []
    for s in range(0, 145, 2):
        bx = s
        by = int(12 + math.sin(s * 0.032) * 18 + s * 0.10)
        fd.rectangle([bx, by, bx + 3, by + 3], fill=(48, 22, 24, 255))
        if s % 10 == 0 and s > 8:
            blossoms_l.append((bx + rng.randint(-4, 4), by + rng.randint(-5, 6), rng.randint(5, 8)))
    for bx, by, r in blossoms_l:
        draw_stepped_circle(fd, bx, by, r, (232, 96, 138, 255), step=1)
        fd.rectangle([bx - 1, by - 1, bx + 2, by + 2], fill=(255, 196, 214, 255))
        fd.point((bx, by), fill=(255, 228, 92, 255))
    # Top-right arching Hoa Mai branch (draw wood FIRST, then blossoms cleanly on top)
    blossoms_r = []
    for s in range(0, 150, 2):
        bx = W - 1 - s
        by = int(10 + math.sin(s * 0.028 + 0.5) * 20 + s * 0.12)
        fd.rectangle([bx - 3, by, bx, by + 3], fill=(52, 30, 18, 255))
        if s % 10 == 0 and s > 10:
            blossoms_r.append((bx + rng.randint(-4, 4), by + rng.randint(-5, 6), rng.randint(5, 8)))
    for bx, by, r in blossoms_r:
        draw_stepped_circle(fd, bx, by, r, (242, 192, 46, 255), step=1)
        fd.rectangle([bx - 2, by - 1, bx + 1, by + 2], fill=(255, 236, 132, 255))
        fd.point((bx, by), fill=(208, 62, 42, 255))

    # Hanging red lanterns left & right (kept wide so logo/buttons stay 100% open)
    draw_lantern(fd, 34, 18, lw=16, lh=22, string_len=24, sway=0)
    draw_lantern(fd, 68, 24, lw=12, lh=16, string_len=36, sway=1)
    draw_lantern(fd, W - 36, 18, lw=16, lh=22, string_len=26, sway=0)
    draw_lantern(fd, W - 70, 24, lw=12, lh=16, string_len=34, sway=-1)

    # Outer edge vertical red couplet scrolls (Câu đối đỏ)
    for sx in (10, W - 26):
        sy0, sy1 = 104, 196
        fd.rectangle([sx - 1, sy0 - 2, sx + 17, sy0 + 2], fill=(238, 192, 74, 255))
        fd.rectangle([sx, sy0 + 2, sx + 16, sy1], fill=(196, 28, 34, 245))
        fd.rectangle([sx + 2, sy0 + 4, sx + 14, sy1 - 2], outline=(244, 198, 86, 255))
        # Stylized gold calligraphy strokes
        for gy_c in range(sy0 + 12, sy1 - 12, 18):
            fd.rectangle([sx + 5, gy_c, sx + 11, gy_c + 2], fill=(255, 226, 118, 255))
            fd.rectangle([sx + 7, gy_c + 2, sx + 9, gy_c + 10], fill=(255, 226, 118, 255))
            fd.rectangle([sx + 4, gy_c + 7, sx + 12, gy_c + 9], fill=(255, 226, 118, 255))
        fd.rectangle([sx - 1, sy1, sx + 17, sy1 + 3], fill=(238, 192, 74, 255))
    fg.save(os.path.join(out, "fg_frame.png"))
    write_meta(os.path.join(out, "fg_frame.png"), repeat_u=False)


# ==============================================================================
# THEME 2: GIÁNG SINH (CHRISTMAS)
# ==============================================================================
def build_christmas():
    out = os.path.join(OUT_BASE, "christmas")
    os.makedirs(out, exist_ok=True)
    rng = random.Random(202612)

    sky = draw_sky_bands([
        (10, 22, 46),
        (18, 42, 74),
        (26, 62, 98),
        (46, 86, 122),
        (78, 118, 148),
    ], dither_seed=22)
    # Subtle pixel aurora ribbons across upper sky
    sd = ImageDraw.Draw(sky, "RGBA")
    for band_y, col in [(36, (92, 232, 188, 38)), (50, (112, 188, 255, 30)), (26, (158, 248, 212, 24))]:
        for x in range(0, W, 4):
            yy = band_y + int(math.sin(x * 0.025 + band_y) * 9)
            sd.rectangle([x, yy, x + 3, yy + 14], fill=col)
    sky.save(os.path.join(out, "sky.png"))
    write_meta(os.path.join(out, "sky.png"), repeat_u=False)

    moon = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    md = ImageDraw.Draw(moon)
    mcx, mcy = 374, 82
    draw_stepped_circle(md, mcx, mcy, 96, (168, 224, 255, 22), step=2)
    draw_stepped_circle(md, mcx, mcy, 74, (206, 238, 255, 38), step=2)
    draw_stepped_circle(md, mcx, mcy, 50, (232, 246, 255, 255), step=1)
    draw_stepped_circle(md, mcx, mcy, 45, (246, 252, 255, 255), step=1)
    draw_stepped_circle(md, mcx - 12, mcy - 10, 9, (214, 232, 246, 255), step=1)
    draw_stepped_circle(md, mcx + 16, mcy + 6, 7, (214, 232, 246, 255), step=1)
    # Distant silhouette of Santa's sleigh & 2 reindeer passing across the moon!
    sx, sy = mcx - 26, mcy - 12
    sc = (20, 34, 58, 255)
    # Sleigh
    md.rectangle([sx, sy + 2, sx + 14, sy + 7], fill=sc)
    md.rectangle([sx - 2, sy + 8, sx + 16, sy + 9], fill=sc)
    md.rectangle([sx + 2, sy - 2, sx + 7, sy + 2], fill=sc)
    # Reins
    md.line([(sx + 14, sy + 3), (sx + 42, sy - 2)], fill=sc, width=1)
    # Reindeer silhouettes
    for rx, ry in [(sx + 24, sy), (sx + 38, sy - 3)]:
        md.rectangle([rx, ry, rx + 7, ry + 4], fill=sc)
        md.rectangle([rx + 6, ry - 4, rx + 8, ry + 1], fill=sc)
        md.rectangle([rx + 7, ry - 6, rx + 10, ry - 5], fill=sc)
        md.line([(rx + 1, ry + 4), (rx, ry + 8)], fill=sc, width=1)
        md.line([(rx + 6, ry + 4), (rx + 8, ry + 8)], fill=sc, width=1)
    moon.save(os.path.join(out, "moon.png"))
    write_meta(os.path.join(out, "moon.png"), repeat_u=False)

    clouds = draw_clouds_layer(
        (214, 234, 248, 120),
        (98, 134, 168, 135),
        (54, 78, 108, 155),
        seed=202, count=12
    )
    clouds.save(os.path.join(out, "clouds.png"))
    write_meta(os.path.join(out, "clouds.png"), repeat_u=True)

    mid = Image.new("RGBA", (PW, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(mid)
    gy = 246
    # Snow hills base
    for x in range(PW):
        hy = gy - 8 - int(9 * math.sin(x * 2 * math.pi / 480) + 5 * math.cos(x * 2 * math.pi / 240))
        d.line([(x, hy), (x, H)], fill=(208, 228, 244, 255))
        d.line([(x, hy + 4), (x, H)], fill=(38, 60, 88, 255))
    d.rectangle([0, gy - 2, PW, gy + 2], fill=(224, 240, 252, 255))
    d.rectangle([0, gy + 2, PW, H], fill=(26, 42, 66, 255))

    for base in (0, 480, 960):
        # Decorated giant Christmas tree
        draw_pine_tree(d, base + 392, gy, 96, (18, 52, 44, 255), (28, 78, 58, 255), (232, 246, 255, 255), decorated=True, rng=rng)
        # Smaller snowy pines
        draw_pine_tree(d, base + 44, gy, 74, (16, 44, 46, 255), (24, 64, 58, 255), (222, 240, 252, 255))
        draw_pine_tree(d, base + 94, gy, 56, (18, 48, 52, 255), (28, 70, 66, 255), (226, 242, 254, 255))
        draw_pine_tree(d, base + 446, gy, 62, (16, 44, 46, 255), (24, 64, 58, 255), (222, 240, 252, 255))

        # Cozy snowy wooden cabin with warm glowing windows & chimney smoke
        cx = base + 292
        d.rectangle([cx - 34, gy - 34, cx + 34, gy], fill=(48, 32, 28, 255))
        # Pitched snowy roof
        for r in range(22):
            hw = 42 - int(r * 1.9)
            if hw < 1: break
            col = (232, 244, 254, 255) if r > 12 or (r % 2 == 0 and hw < 38) else (126, 42, 42, 255)
            d.rectangle([cx - hw, gy - 34 - r, cx + hw, gy - 34 - r], fill=col)
        d.rectangle([cx + 18, gy - 62, cx + 26, gy - 44], fill=(82, 46, 42, 255))
        for si in range(3):
            draw_stepped_circle(d, cx + 22 + si * 6, gy - 68 - si * 7, 3 + si, (226, 238, 248, 120 - si * 30), step=1)
        # Glowing windows & wreath door
        d.rectangle([cx - 24, gy - 22, cx - 12, gy - 10], fill=(255, 206, 98, 255))
        d.rectangle([cx + 12, gy - 22, cx + 24, gy - 10], fill=(255, 206, 98, 255))
        d.rectangle([cx - 6, gy - 20, cx + 6, gy], fill=(88, 36, 30, 255))
        draw_stepped_circle(d, cx, gy - 12, 3, (46, 134, 62, 255), step=1)
        d.point((cx, gy - 12), fill=(228, 52, 52, 255))

        # Snowman
        smx = base + 172
        draw_stepped_circle(d, smx, gy - 7, 7, (234, 246, 255, 255), step=1)
        draw_stepped_circle(d, smx, gy - 17, 5, (238, 248, 255, 255), step=1)
        draw_stepped_circle(d, smx, gy - 25, 4, (244, 252, 255, 255), step=1)
        d.rectangle([smx - 4, gy - 21, smx + 4, gy - 19], fill=(214, 48, 52, 255))
        d.rectangle([smx - 3, gy - 32, smx + 3, gy - 28], fill=(28, 32, 42, 255))
        d.rectangle([smx - 5, gy - 28, smx + 5, gy - 27], fill=(28, 32, 42, 255))
        d.rectangle([smx + 1, gy - 25, smx + 4, gy - 24], fill=(246, 134, 38, 255))

        # Gift piles around tree
        for gx_o, gw, gh, gc, rc in [(362, 10, 8, (206, 46, 48, 255), (255, 224, 96, 255)), (374, 8, 6, (56, 148, 212, 255), (242, 246, 252, 255)), (412, 10, 9, (234, 188, 48, 255), (212, 46, 48, 255))]:
            d.rectangle([base + gx_o, gy - gh, base + gx_o + gw, gy], fill=gc)
            d.rectangle([base + gx_o + gw // 2 - 1, gy - gh, base + gx_o + gw // 2 + 1, gy], fill=rc)
            d.rectangle([base + gx_o, gy - gh // 2, base + gx_o + gw, gy - gh // 2 + 1], fill=rc)

        # Warm glowing lamppost
        lx = base + 216
        d.rectangle([lx - 1, gy - 44, lx + 1, gy], fill=(42, 48, 62, 255))
        draw_stepped_circle(d, lx, gy - 46, 12, (255, 214, 112, 48), step=2)
        d.rectangle([lx - 4, gy - 50, lx + 4, gy - 42], fill=(255, 228, 132, 255))
        d.rectangle([lx - 5, gy - 52, lx + 5, gy - 50], fill=(38, 42, 54, 255))

    mid.save(os.path.join(out, "mid_world.png"))
    write_meta(os.path.join(out, "mid_world.png"), repeat_u=True)

    # Static fg_frame: pine garland + holly + red bows across top, hanging ornaments on outer edges, snowdrifts bottom corners
    fg = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(fg)
    # Pine swags left & right top edges (open around center eyebrow)
    for x in range(0, W, 6):
        if 158 < x < 322:
            sag = int(6 + math.sin((x - 158) / 164 * math.pi) * 6)
        else:
            sag = int(12 + abs(math.sin(x * 0.045)) * 12)
        if x < 140 or x > W - 140:
            draw_stepped_circle(fd, x, sag, 10, (24, 68, 44, 255), step=2)
            draw_stepped_circle(fd, x, sag - 2, 7, (38, 98, 58, 255), step=2)
        else:
            draw_stepped_circle(fd, x, sag - 4, 6, (24, 68, 44, 230), step=2)

    # Hanging shiny glass ornaments on outer edges
    orbs = [
        (30, 56, 8, (218, 46, 54, 255)),
        (60, 46, 6, (246, 206, 78, 255)),
        (W - 32, 58, 8, (64, 178, 242, 255)),
        (W - 64, 44, 6, (218, 46, 54, 255)),
    ]
    for ox, oy, r, oc in orbs:
        fd.line([(ox, 8), (ox, oy - r)], fill=(242, 212, 114, 255), width=1)
        draw_stepped_circle(fd, ox, oy, r, oc, step=1)
        fd.rectangle([ox - 2, oy - r - 2, ox + 2, oy - r], fill=(242, 206, 82, 255))
        fd.rectangle([ox - r // 2, oy - r // 2, ox - r // 2 + 2, oy - r // 2 + 2], fill=(255, 255, 255, 220))

    # Red velvet bows at upper corners
    for bx, by in [(22, 16), (W - 24, 16)]:
        fd.polygon([(bx, by), (bx - 12, by - 7), (bx - 12, by + 7)], fill=(208, 36, 44, 255))
        fd.polygon([(bx, by), (bx + 12, by - 7), (bx + 12, by + 7)], fill=(208, 36, 44, 255))
        fd.rectangle([bx - 3, by - 3, bx + 3, by + 3], fill=(248, 206, 82, 255))

    # Soft snowy corner drifts above the dark footer strip so corner hints stay 100% readable
    for x in range(0, 108):
        hh = int((1 - x / 108.0) ** 1.6 * 18)
        fd.line([(x, H - 18 - hh), (x, H - 18)], fill=(214, 234, 250, 235))
        fd.line([(W - 1 - x, H - 18 - hh), (W - 1 - x, H - 18)], fill=(214, 234, 250, 235))
    fd.rectangle([0, H - 18, W, H], fill=(14, 22, 40, 225))
    fg.save(os.path.join(out, "fg_frame.png"))
    write_meta(os.path.join(out, "fg_frame.png"), repeat_u=False)


# ==============================================================================
# THEME 3: HALLOWEEN
# ==============================================================================
def build_halloween():
    out = os.path.join(OUT_BASE, "halloween")
    os.makedirs(out, exist_ok=True)
    rng = random.Random(202631)

    sky = draw_sky_bands([
        (16, 10, 28),
        (36, 16, 52),
        (68, 24, 68),
        (114, 38, 56),
        (146, 62, 34),
    ], dither_seed=33)
    sky.save(os.path.join(out, "sky.png"))
    write_meta(os.path.join(out, "sky.png"), repeat_u=False)

    moon = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    md = ImageDraw.Draw(moon)
    mcx, mcy = 376, 88
    draw_stepped_circle(md, mcx, mcy, 108, (255, 118, 34, 24), step=2)
    draw_stepped_circle(md, mcx, mcy, 86, (255, 146, 48, 38), step=2)
    draw_stepped_circle(md, mcx, mcy, 58, (255, 184, 72, 255), step=1)
    draw_stepped_circle(md, mcx, mcy, 52, (255, 212, 108, 255), step=1)
    draw_stepped_circle(md, mcx - 16, mcy - 10, 11, (230, 152, 52, 255), step=1)
    draw_stepped_circle(md, mcx + 14, mcy + 14, 8, (230, 152, 52, 255), step=1)
    draw_stepped_circle(md, mcx + 12, mcy - 20, 6, (234, 166, 66, 255), step=1)
    # Iconic bat silhouettes flying past the harvest moon!
    draw_bat(md, mcx - 34, mcy - 24, wing=11)
    draw_bat(md, mcx + 22, mcy - 6, wing=8)
    draw_bat(md, mcx - 8, mcy + 22, wing=7)
    moon.save(os.path.join(out, "moon.png"))
    write_meta(os.path.join(out, "moon.png"), repeat_u=False)

    clouds = draw_clouds_layer(
        (146, 98, 128, 110),
        (68, 36, 78, 145),
        (34, 18, 46, 175),
        seed=303, count=14
    )
    clouds.save(os.path.join(out, "clouds.png"))
    write_meta(os.path.join(out, "clouds.png"), repeat_u=True)

    mid = Image.new("RGBA", (PW, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(mid)
    gy = 246
    for x in range(PW):
        hy = gy - 10 - int(12 * math.sin(x * 2 * math.pi / 480 + 0.6) + 6 * math.cos(x * 2 * math.pi / 160))
        d.line([(x, hy), (x, H)], fill=(22, 12, 28, 255))
    d.rectangle([0, gy, PW, H], fill=(14, 8, 20, 255))

    for base in (0, 480, 960):
        # Haunted gothic mansion silhouette
        mx = base + 340
        sc = (18, 10, 26, 255)
        d.rectangle([mx - 48, gy - 54, mx + 48, gy], fill=sc)
        d.rectangle([mx - 58, gy - 84, mx - 34, gy], fill=sc)
        d.rectangle([mx + 26, gy - 98, mx + 52, gy], fill=sc)
        d.rectangle([mx - 16, gy - 78, mx + 16, gy], fill=sc)
        # Crooked witch-hat spires
        d.polygon([(mx - 62, gy - 84), (mx - 46, gy - 120), (mx - 30, gy - 84)], fill=sc)
        d.polygon([(mx + 22, gy - 98), (mx + 42, gy - 138), (mx + 56, gy - 98)], fill=sc)
        d.polygon([(mx - 20, gy - 78), (mx, gy - 110), (mx + 20, gy - 78)], fill=sc)
        # Glowing orange/green haunted windows
        for wx, wy, wc in [
            (mx - 49, gy - 68, (255, 168, 42, 255)),
            (mx + 35, gy - 82, (255, 168, 42, 255)),
            (mx + 35, gy - 56, (142, 255, 106, 230)),
            (mx - 6, gy - 62, (255, 198, 66, 255)),
            (mx - 26, gy - 34, (255, 148, 38, 255)),
            (mx + 14, gy - 34, (255, 148, 38, 255)),
            (mx - 8, gy - 22, (255, 184, 58, 255)),
        ]:
            d.rectangle([wx, wy, wx + 8, wy + 12], fill=wc)

        # Cemetery iron fence + crooked tombstones
        for fx in range(base + 110, base + 270, 12):
            d.line([(fx, gy - 24), (fx, gy)], fill=(28, 18, 36, 255), width=2)
            d.polygon([(fx - 2, gy - 24), (fx, gy - 29), (fx + 2, gy - 24)], fill=(28, 18, 36, 255))
        d.line([(base + 106, gy - 18), (base + 274, gy - 18)], fill=(28, 18, 36, 255), width=2)
        for tx, th, tilt in [(136, 22, -2), (174, 18, 2), (218, 26, 0), (252, 16, -1)]:
            px = base + tx
            d.polygon([(px - 7, gy), (px - 6 + tilt, gy - th), (px + 6 + tilt, gy - th), (px + 7, gy)], fill=(48, 38, 62, 255))
            d.ellipse([px - 6 + tilt, gy - th - 5, px + 6 + tilt, gy - th + 5], fill=(48, 38, 62, 255))
        # Glowing pumpkins
        draw_pumpkin(d, base + 156, gy, r=8, glowing=True)
        draw_pumpkin(d, base + 236, gy, r=10, glowing=True)
        draw_pumpkin(d, base + 420, gy, r=9, glowing=True)

        # Gnarled bare dead tree
        tx = base + 64
        for seg in range(0, 86, 2):
            bx = tx + int(math.sin(seg * 0.06) * 6)
            w = max(2, 9 - seg // 11)
            d.rectangle([bx - w // 2, gy - seg - 2, bx + w // 2, gy - seg], fill=(16, 10, 22, 255))
        for side in (-1, 1):
            d.line([(tx, gy - 54), (tx + side * 26, gy - 82)], fill=(16, 10, 22, 255), width=3)
            d.line([(tx + side * 16, gy - 72), (tx + side * 32, gy - 70)], fill=(16, 10, 22, 255), width=2)
            d.line([(tx, gy - 76), (tx + side * 20, gy - 102)], fill=(16, 10, 22, 255), width=2)

    mid.save(os.path.join(out, "mid_world.png"))
    write_meta(os.path.join(out, "mid_world.png"), repeat_u=True)

    # Static fg_frame: corner spiderwebs, hanging pumpkin lanterns, bottom-left pumpkin patch & black cat
    fg = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(fg)
    web_c = (212, 200, 226, 130)
    # Spiderwebs top-left & top-right
    for corner_x, sx in [(0, 1), (W - 1, -1)]:
        for ang_deg in (8, 26, 44, 62, 80):
            ang = math.radians(ang_deg)
            fd.line([(corner_x, 0), (corner_x + sx * int(math.cos(ang) * 96), int(math.sin(ang) * 96))], fill=web_c, width=1)
        for rad in (24, 48, 72):
            pts = [(corner_x + sx * int(math.cos(math.radians(a)) * rad), int(math.sin(math.radians(a)) * rad)) for a in (0, 18, 36, 54, 72, 90)]
            fd.line(pts, fill=web_c, width=1)

    # Hanging jack-o'-lanterns from corners
    for px, py in [(42, 62), (W - 44, 62)]:
        fd.line([(px, 0), (px, py - 10)], fill=(120, 92, 132, 220), width=1)
        draw_pumpkin(fd, px, py + 10, r=10, glowing=True)

    # Bottom-left carved pumpkin trio raised clear of footer text strip
    fd.rectangle([0, H - 18, W, H], fill=(12, 8, 20, 210))
    draw_pumpkin(fd, 24, H - 18, r=11, glowing=True)
    draw_pumpkin(fd, 48, H - 18, r=8, glowing=True)
    # Cute black cat silhouette bottom-left next to pumpkins
    cx, cy = 78, H - 28
    fd.ellipse([cx - 6, cy - 4, cx + 6, cy + 10], fill=(12, 8, 18, 255))
    fd.ellipse([cx - 5, cy - 12, cx + 5, cy - 2], fill=(12, 8, 18, 255))
    fd.polygon([(cx - 5, cy - 10), (cx - 4, cy - 17), (cx - 1, cy - 12)], fill=(12, 8, 18, 255))
    fd.polygon([(cx + 1, cy - 12), (cx + 4, cy - 17), (cx + 5, cy - 10)], fill=(12, 8, 18, 255))
    fd.point((cx - 2, cy - 8), fill=(255, 224, 72, 255))
    fd.point((cx + 2, cy - 8), fill=(255, 224, 72, 255))
    fd.line([(cx + 6, cy + 6), (cx + 14, cy - 4)], fill=(12, 8, 18, 255), width=2)
    fg.save(os.path.join(out, "fg_frame.png"))
    write_meta(os.path.join(out, "fg_frame.png"), repeat_u=False)


# ==============================================================================
# THEME 4: NĂM MỚI (NEW YEAR)
# ==============================================================================
def build_newyear():
    out = os.path.join(OUT_BASE, "newyear")
    os.makedirs(out, exist_ok=True)
    rng = random.Random(202701)

    sky = draw_sky_bands([
        (6, 10, 26),
        (12, 20, 48),
        (22, 32, 72),
        (36, 46, 98),
        (56, 62, 122),
    ], dither_seed=44)
    sky.save(os.path.join(out, "sky.png"))
    write_meta(os.path.join(out, "sky.png"), repeat_u=False)

    moon = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    md = ImageDraw.Draw(moon)
    # Champagne midnight moon + static radiant pixel firework bursts framing sides
    mcx, mcy = 378, 84
    draw_stepped_circle(md, mcx, mcy, 96, (255, 222, 128, 24), step=2)
    draw_stepped_circle(md, mcx, mcy, 72, (255, 232, 152, 36), step=2)
    draw_stepped_circle(md, mcx, mcy, 44, (248, 242, 214, 255), step=1)
    draw_stepped_circle(md, mcx, mcy, 39, (255, 252, 236, 255), step=1)
    # Celebratory pixel fireworks in the night sky (clear of logo & top rule bar)
    draw_firework(md, 96, 86, 36, (255, 250, 182, 255), (255, 202, 72, 255), (255, 114, 82, 255))
    draw_firework(md, 48, 52, 22, (214, 255, 255, 255), (86, 218, 255, 255), (242, 146, 255, 255))
    draw_firework(md, 434, 128, 30, (255, 226, 248, 255), (255, 108, 206, 255), (255, 236, 116, 255))
    moon.save(os.path.join(out, "moon.png"))
    write_meta(os.path.join(out, "moon.png"), repeat_u=False)

    clouds = draw_clouds_layer(
        (162, 174, 224, 92),
        (58, 70, 118, 120),
        (28, 34, 68, 150),
        seed=404, count=10
    )
    clouds.save(os.path.join(out, "clouds.png"))
    write_meta(os.path.join(out, "clouds.png"), repeat_u=True)

    mid = Image.new("RGBA", (PW, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(mid)
    gy = 240
    # Dark harbor skyline silhouette + shimmering water reflection below
    d.rectangle([0, gy, PW, H], fill=(12, 18, 38, 255))
    for base in (0, 480, 960):
        buildings = [
            (22, 26, 52), (56, 30, 82), (92, 24, 44), (124, 34, 68),
            (172, 26, 94), (206, 38, 56), (258, 34, 108),  # Clock tower
            (304, 28, 66), (344, 32, 86), (384, 28, 60), (424, 40, 74),
        ]
        for bx_o, bw, bh in buildings:
            bx = base + bx_o
            col = (18, 24, 48, 255)
            d.rectangle([bx, gy - bh, bx + bw, gy], fill=col)
            # Rooftop gold trim
            d.rectangle([bx, gy - bh, bx + bw, gy - bh + 2], fill=(246, 206, 96, 190))
            # Clock tower special spire & glowing clock face
            if bx_o == 258:
                d.polygon([(bx - 2, gy - bh), (bx + bw // 2, gy - bh - 34), (bx + bw + 2, gy - bh)], fill=col)
                d.rectangle([bx + bw // 2 - 1, gy - bh - 44, bx + bw // 2 + 1, gy - bh - 34], fill=(255, 232, 128, 255))
                ccx, ccy = bx + bw // 2, gy - bh + 18
                draw_stepped_circle(d, ccx, ccy, 11, (255, 238, 172, 255), step=1)
                d.line([(ccx, ccy), (ccx, ccy - 8)], fill=(20, 26, 52, 255), width=2)
                d.line([(ccx, ccy), (ccx + 1, ccy - 6)], fill=(20, 26, 52, 255), width=1)
            else:
                # Lit gold/cyan window grid
                for wy in range(gy - bh + 8, gy - 8, 9):
                    for wx in range(bx + 5, bx + bw - 5, 7):
                        if rng.random() > 0.38:
                            wc = (255, 224, 118, 235) if rng.random() > 0.3 else (106, 226, 255, 215)
                            d.rectangle([wx, wy, wx + 3, wy + 4], fill=wc)
                            # Water reflection streak
                            ry = gy + (gy - wy) // 3
                            if ry < H - 2:
                                d.rectangle([wx, ry, wx + 4, ry + 1], fill=(*wc[:3], 85))
    # Subtle water ripples
    for y in range(gy + 4, H, 5):
        for _ in range(18):
            rx = rng.randint(0, PW - 30)
            rw = rng.randint(10, 28)
            d.rectangle([rx, y, rx + rw, y], fill=(154, 194, 242, 46))
    mid.save(os.path.join(out, "mid_world.png"))
    write_meta(os.path.join(out, "mid_world.png"), repeat_u=True)

    # Static fg_frame: golden pennant bunting & corner champagne sparkles
    fg = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(fg)
    # Festive bunting swooping from outer corners toward upper center edge
    bunting_colors = [(255, 214, 78, 255), (86, 224, 255, 255), (255, 116, 198, 255), (255, 244, 204, 255)]
    for side in (0, 1):
        xs = list(range(0, 170, 14)) if side == 0 else list(range(W - 170, W, 14))
        prev = None
        for idx, x in enumerate(xs):
            t = idx / max(1, len(xs) - 1)
            y = int(8 + math.sin(t * math.pi) * 24)
            if prev is not None:
                fd.line([prev, (x, y)], fill=(255, 232, 146, 230), width=1)
                mx = (prev[0] + x) // 2
                my = (prev[1] + y) // 2
                fd.polygon([(prev[0] + 1, prev[1]), (x - 1, y), (mx, my + 12)], fill=bunting_colors[idx % len(bunting_colors)])
            prev = (x, y)
    # Twinkling corner gold diamond stars
    for sx, sy, sr in [(28, 86, 7), (64, 112, 4), (44, 148, 5), (W - 32, 92, 7), (W - 72, 116, 4), (W - 42, 162, 5)]:
        fd.rectangle([sx - 1, sy - sr, sx + 1, sy + sr], fill=(255, 236, 138, 245))
        fd.rectangle([sx - sr, sy - 1, sx + sr, sy + 1], fill=(255, 236, 138, 245))
        fd.point((sx, sy), fill=(255, 255, 255, 255))
    fg.save(os.path.join(out, "fg_frame.png"))
    write_meta(os.path.join(out, "fg_frame.png"), repeat_u=False)


# ==============================================================================
# MOCKUP COMPOSITOR (1280x720) — matches GameTitleMenu25D.cs exact layout!
# ==============================================================================
def render_mockup(theme_key, label, bar_col, out_dir):
    tdir = os.path.join(OUT_BASE, theme_key)
    sky = Image.open(os.path.join(tdir, "sky.png")).convert("RGBA").resize((1280, 720), Image.NEAREST)
    moon = Image.open(os.path.join(tdir, "moon.png")).convert("RGBA").resize((1280, 720), Image.NEAREST)
    clouds = Image.open(os.path.join(tdir, "clouds.png")).convert("RGBA").crop((0, 0, 480, 270)).resize((1280, 720), Image.NEAREST)
    mid = Image.open(os.path.join(tdir, "mid_world.png")).convert("RGBA").crop((0, 0, 480, 270)).resize((1280, 720), Image.NEAREST)
    fg = Image.open(os.path.join(tdir, "fg_frame.png")).convert("RGBA").resize((1280, 720), Image.NEAREST)
    logo1 = Image.open(os.path.join(TITLE_DIR, "title_logo_fantasia.png")).convert("RGBA")
    logo2 = Image.open(os.path.join(TITLE_DIR, "title_logo_chronicles.png")).convert("RGBA")

    cv = Image.new("RGBA", (1280, 720), (0, 0, 0, 255))
    cv.alpha_composite(sky)
    cv.alpha_composite(moon)
    cv.alpha_composite(clouds)
    cv.alpha_composite(mid)
    cv.alpha_composite(fg)

    # Subtle center scrim
    scrim = Image.new("RGBA", (1280, 720), (0, 0, 0, 0))
    sd = ImageDraw.Draw(scrim)
    for r in range(280, 0, -14):
        a = int((1 - r / 280) * 14)
        sd.ellipse([640 - int(r * 1.4), 360 - r, 640 + int(r * 1.4), 360 + r], fill=(8, 10, 20, a))
    cv.alpha_composite(scrim)

    dr = ImageDraw.Draw(cv)
    cx = 640
    # Top & bottom rule bars
    dr.rectangle([cx - 293, 125, cx + 293, 133], fill=bar_col)
    dr.rectangle([cx - 293, 419, cx + 293, 427], fill=bar_col)
    # Logos
    l1 = logo1.resize((600, int(600 * logo1.height / logo1.width)), Image.NEAREST)
    l2 = logo2.resize((505, int(505 * logo2.height / logo2.width)), Image.NEAREST)
    cv.alpha_composite(l1, (cx - l1.width // 2, 185))
    cv.alpha_composite(l2, (cx - l2.width // 2, 294))
    # Menu buttons placeholder
    by = 468
    for i, name in enumerate(["TIEP TUC", "CHOI MOI", "TAI GAME", "ARCHIVE", "CAI DAT", "THOAT GAME"]):
        w = 408 if i == 0 else 384
        bcol = (255, 222, 92, 255) if i == 0 else (196, 206, 228, 210)
        fcol = (44, 36, 22, 240) if i == 0 else (16, 21, 38, 224)
        dr.rectangle([cx - w // 2, by, cx + w // 2, by + 27], fill=fcol, outline=bcol, width=2)
        dr.text((cx - 32, by + 7), name, fill=(255, 222, 92, 255) if i == 0 else (244, 246, 252, 255))
        by += 33
    # Bottom-right theme selector pill
    dr.rectangle([1072, 650, 1256, 682], fill=(16, 21, 38, 232), outline=bar_col, width=2)
    dr.rectangle([1082, 660, 1094, 672], fill=bar_col)
    dr.text((1102, 660), f"Chu de: {label} ^", fill=(255, 236, 178, 255))
    dr.text((1044, 694), "v1.0  •  © 2026 Fantasia Project", fill=(192, 200, 224, 185))
    dr.text((28, 694), "↑/↓ Chon  •  Enter Xac nhan", fill=(218, 228, 248, 185))

    out_p = os.path.join(out_dir, f"title_theme_{theme_key}.png")
    cv.save(out_p)
    return out_p


def main():
    build_tet()
    build_christmas()
    build_halloween()
    build_newyear()

    scratch = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch"
    os.makedirs(scratch, exist_ok=True)
    specs = [
        ("tet", "Tet", (255, 210, 74, 255)),
        ("christmas", "Giang Sinh", (224, 68, 76, 255)),
        ("halloween", "Halloween", (255, 146, 42, 255)),
        ("newyear", "Nam Moi", (255, 224, 96, 255)),
    ]
    outs = [render_mockup(k, lbl, c, scratch) for k, lbl, c in specs]
    print("Generated 4 themes (20 PNGs + 20 .metas) under:", OUT_BASE)
    for o in outs:
        print("Mockup:", o)


if __name__ == "__main__":
    main()
