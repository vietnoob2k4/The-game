#!/usr/bin/env python3
"""
Generates crisp, authentic 16-bit Pixel Art sprites (native 1/2-res scaled 2x NEAREST)
plus exact Unity Sprite .meta files (textureType: 8, filterMode: 0 Point) for:
  1. Assets/Resources/FantasiaAmazonPyramid/  (15 sprites — Mayan/Aztec mossy jungle pyramid interior)
  2. Assets/Resources/PyramidTraps/           (8 sprites — Spike, Fire-Jet & Pressure-Plate traps)
"""
import hashlib
import os
import random
from PIL import Image, ImageDraw

ROOT = "/home/pc/My project"
AMZ_DIR = os.path.join(ROOT, "Assets/Resources/FantasiaAmazonPyramid")
TRAP_DIR = os.path.join(ROOT, "Assets/Resources/PyramidTraps")
TEMPLATE_META = os.path.join(ROOT, "Assets/Resources/FantasiaPrison/prison_wall_se.png.meta")

BAYER4 = [
    [-0.46875,  0.03125, -0.34375,  0.15625],
    [ 0.28125, -0.21875,  0.40625, -0.09375],
    [-0.28125,  0.21875, -0.40625,  0.09375],
    [ 0.46875, -0.03125,  0.34375, -0.15625],
]


def c8(v):
    return max(0, min(255, int(round(v))))


def add_outline(im, col=(26, 28, 22, 255)):
    w, h = im.size
    out = im.copy()
    sp = im.load()
    op = out.load()
    for y in range(h):
        for x in range(w):
            if sp[x, y][3] >= 128:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and sp[nx, ny][3] >= 128:
                    op[x, y] = col
                    break
    return out


def dither_poly(im, pts, ca, cb, ratio=0.38, seed=1, noise=0):
    w, h = im.size
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    mp, ip = mask.load(), im.load()
    rng = random.Random(seed)
    for y in range(h):
        br = BAYER4[y & 3]
        for x in range(w):
            if mp[x, y] == 0:
                continue
            c = cb if (ratio + br[x & 3] * 0.55) > 0.5 else ca
            if noise:
                j = rng.randint(-noise, noise)
                c = (c8(c[0] + j), c8(c[1] + j), c8(c[2] + j), 255)
            ip[x, y] = c


def iso_tile_amz(base_a, base_b, side_l, side_r, outline=(28, 32, 24, 255), seed=1, moss=True, gold_trim=False):
    w, h = 64, 40
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    rng = random.Random(seed)
    top_pts = [(32, 0), (63, 15), (32, 31), (1, 15)]
    d = ImageDraw.Draw(im)
    d.polygon([(1, 16), (32, 31), (32, 35), (1, 20)], fill=side_l)
    d.polygon([(63, 16), (32, 31), (32, 35), (63, 20)], fill=side_r)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(top_pts, fill=255)
    mp = mask.load()

    for y in range(h):
        for x in range(w):
            if mp[x, y] == 0:
                continue
            dx = (x - 32.0) / 31.0
            dy = (y - 15.5) / 15.5
            u = (dx + dy + 1.0) * 0.5
            v = (dy - dx + 1.0) * 0.5
            b = BAYER4[y & 3][x & 3]
            c = base_b if (b + (rng.random() - 0.5) * 0.35) > 0.1 else base_a
            # Carved stone cross seam
            if abs(u - 0.5) < 0.036 or abs(v - 0.5) < 0.036:
                c = (c8(c[0] * 0.72), c8(c[1] * 0.74), c8(c[2] * 0.70), 255)
            # Optional jade/gold stepped temple border trim
            if gold_trim:
                edge = min(u, 1 - u, v, 1 - v)
                if 0.08 < edge < 0.16:
                    c = (232, 186, 56, 255) if (x + y) % 3 != 0 else (46, 178, 128, 255)
                elif 0.22 < edge < 0.28:
                    c = (46, 154, 112, 255)
            # Lush jungle moss speckles creeping along stone seams
            if moss and (min(u, 1 - u, v, 1 - v) < 0.15 or abs(u - 0.5) < 0.09) and rng.random() < 0.22:
                c = (66, 122, 54, 255) if rng.random() < 0.6 else (88, 148, 66, 255)
            px[x, y] = c

    for i in range(4):
        d.line([top_pts[i], top_pts[(i + 1) % 4]], fill=outline, width=1)
    d.line([(1, 20), (32, 35), (63, 20)], fill=outline, width=1)
    d.line([(32, 31), (32, 35)], fill=outline, width=1)
    return im.resize((128, 80), Image.NEAREST)


def build_wall(facing="se", variant="plain"):
    # Native 68x106 -> 2x = 136x212 (exact template match!)
    nw, nh = 68, 106
    im = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    px = im.load()
    rng = random.Random(hash((facing, variant)) & 0xFFFF)
    # Isometric parallelogram matching FantasiaCastle / FantasiaSkeletonCastle wall slopes
    for x in range(1, nw - 1):
        t = (x - 1) / (nw - 3)
        if facing == "se":
            y0 = int(round(36 - t * 32))
            y1 = int(round(101 - t * 32))
        else:
            y0 = int(round(4 + t * 32))
            y1 = int(round(69 + t * 32))
        for y in range(y0, y1 + 1):
            tv = (y - y0) / max(1, y1 - y0)
            b = BAYER4[y & 3][x & 3]
            if x in (1, nw - 2) or y in (y0, y1):
                c = (32, 34, 24, 255)
            elif tv < 0.08:
                c = (212, 174, 72, 255) if (x % 4 < 2) else (44, 146, 104, 255)  # Mayan frieze
            elif tv > 0.88:
                c = (86, 82, 62, 255) if tv < 0.94 else (64, 62, 46, 255)  # Stone plinth
            else:
                # Weathered mossy limestone brick courses
                course = ((y - y0) // 9) % 2
                bx = (x + course * 7) % 14
                by = (y - y0) % 9
                if bx == 0 or by == 0:
                    c = (78, 76, 56, 255)
                else:
                    c = (146, 138, 106, 255) if (tv + b * 0.25) < 0.55 else (126, 118, 90, 255)
                    if rng.random() < 0.07:
                        c = (68, 118, 54, 255)  # Moss patch
            px[x, y] = c

    # Carved Sun/Jaguar relief panel
    if variant == "relief":
        d = ImageDraw.Draw(im)
        cx, cy = 34, 52
        pts = [(cx - 16, cy - 12 if facing == "sw" else cy - 4),
               (cx + 16, cy + 4 if facing == "sw" else cy - 20),
               (cx + 16, cy + 24 if facing == "sw" else cy + 8),
               (cx - 16, cy + 8 if facing == "sw" else cy + 24)]
        dither_poly(im, pts, (34, 88, 72, 255), (26, 68, 56, 255), 0.4)
        d.line(pts + [pts[0]], fill=(224, 182, 62, 255), width=2)
        # Golden sun disc medallion
        d.ellipse([cx - 6, cy - 4, cx + 6, cy + 8], fill=(242, 198, 66, 255), outline=(142, 94, 24, 255))
        d.ellipse([cx - 3, cy - 1, cx + 3, cy + 5], fill=(66, 218, 146, 255))

    return im.resize((136, 212), Image.NEAREST)


def build_door():
    # Native 64x99 -> 128x198 -> exact 128x199
    nw, nh = 64, 100
    im = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    px = im.load()
    for x in range(1, nw - 1):
        t = (x - 1) / (nw - 3)
        y0 = int(round(34 - t * 30))
        y1 = int(round(96 - t * 30))
        for y in range(y0, y1 + 1):
            tv = (y - y0) / max(1, y1 - y0)
            in_door = 0.16 <= t <= 0.84 and tv >= 0.22
            if x in (1, nw - 2) or y in (y0, y1):
                c = (28, 30, 22, 255)
            elif in_door:
                # Heavy carved mahogany + jade sun-seal double door
                if abs(t - 0.5) < 0.025:
                    c = (242, 204, 72, 255)
                elif tv < 0.28 or tv > 0.94 or abs(t - 0.18) < 0.03 or abs(t - 0.82) < 0.03:
                    c = (46, 152, 112, 255)
                else:
                    c = (104, 62, 36, 255) if ((x + y) % 5 != 0) else (86, 48, 28, 255)
                    # Gold door ring
                    if (abs(t - 0.40) < 0.04 or abs(t - 0.60) < 0.04) and 0.58 < tv < 0.66:
                        c = (242, 198, 66, 255)
            elif tv < 0.10:
                c = (224, 182, 62, 255) if (x % 4 < 2) else (46, 152, 112, 255)
            else:
                c = (138, 130, 98, 255) if (y % 9 != 0) else (78, 74, 54, 255)
            px[x, y] = c
    d = ImageDraw.Draw(im)
    d.ellipse([27, 25, 37, 35], fill=(242, 198, 66, 255), outline=(92, 62, 18, 255))
    d.ellipse([30, 28, 34, 32], fill=(64, 222, 148, 255))
    return im.resize((128, 199), Image.NEAREST)


def build_amazon_sprites():
    os.makedirs(AMZ_DIR, exist_ok=True)

    # Floors & Carpet
    iso_tile_amz((142, 132, 98, 255), (126, 118, 86, 255), (96, 88, 64, 255), (76, 70, 50, 255), seed=101, moss=True).save(os.path.join(AMZ_DIR, "amz_floor_moss.png"))
    iso_tile_amz((112, 108, 82, 255), (96, 94, 70, 255), (72, 70, 52, 255), (56, 54, 40, 255), seed=102, moss=True).save(os.path.join(AMZ_DIR, "amz_floor_border.png"))
    iso_tile_amz((172, 142, 78, 255), (154, 126, 66, 255), (118, 92, 46, 255), (94, 72, 34, 255), seed=103, moss=False, gold_trim=True).save(os.path.join(AMZ_DIR, "amz_floor_sun_dais.png"))

    # Jade & crimson royal carpet (128x66 -> native 64x33)
    cp = Image.new("RGBA", (64, 33), (0, 0, 0, 0))
    dither_poly(cp, [(32, 0), (63, 16), (32, 32), (1, 16)], (34, 118, 88, 255), (26, 96, 72, 255), 0.35, seed=104)
    dc = ImageDraw.Draw(cp)
    dc.line([(32, 2), (60, 16), (32, 30), (4, 16), (32, 2)], fill=(238, 194, 66, 255), width=2)
    dc.polygon([(32, 9), (46, 16), (32, 23), (18, 16)], fill=(156, 46, 46, 255), outline=(238, 194, 66, 255))
    cp.resize((128, 66), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_carpet_jade.png"))

    # Walls & Door
    build_wall("se", "plain").save(os.path.join(AMZ_DIR, "amz_wall_se.png"))
    build_wall("sw", "plain").save(os.path.join(AMZ_DIR, "amz_wall_sw.png"))
    build_wall("se", "relief").save(os.path.join(AMZ_DIR, "amz_relief_se.png"))
    build_wall("sw", "relief").save(os.path.join(AMZ_DIR, "amz_relief_sw.png"))
    build_door().save(os.path.join(AMZ_DIR, "amz_door_se.png"))

    # Sun Altar / Jade Sarcophagus (240x256 -> native 120x128)
    im = Image.new("RGBA", (120, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Stepped Mayan pedestal
    d.polygon([(60, 74), (108, 98), (60, 122), (12, 98)], fill=(116, 108, 82, 255))
    d.polygon([(12, 98), (60, 122), (60, 126), (12, 102)], fill=(78, 72, 54, 255))
    d.polygon([(108, 98), (60, 122), (60, 126), (108, 102)], fill=(62, 58, 42, 255))
    d.polygon([(60, 64), (96, 82), (60, 100), (24, 82)], fill=(42, 126, 94, 255))
    # Giant golden Sun God Disc monolith rising behind altar
    d.ellipse([30, 14, 90, 74], fill=(214, 168, 48, 255), outline=(92, 62, 18, 255), width=2)
    d.ellipse([36, 20, 84, 68], fill=(246, 208, 76, 255))
    d.ellipse([44, 28, 76, 60], fill=(46, 178, 124, 255))
    d.ellipse([52, 36, 68, 52], fill=(252, 232, 118, 255))
    # Sun rays
    for ang_i in range(12):
        import math
        a = ang_i * math.pi / 6
        x1, y1 = 60 + math.cos(a) * 28, 44 + math.sin(a) * 28
        x2, y2 = 60 + math.cos(a) * 38, 44 + math.sin(a) * 38
        d.line([(x1, y1), (x2, y2)], fill=(252, 222, 96, 255), width=3)
    # Jade crystal skull / offering slab in front
    d.polygon([(60, 68), (82, 79), (60, 90), (38, 79)], fill=(58, 198, 142, 255), outline=(28, 76, 56, 255))
    d.ellipse([54, 66, 66, 78], fill=(116, 246, 188, 255), outline=(28, 76, 56, 255))
    add_outline(im, (30, 28, 20, 255)).resize((240, 256), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_sun_altar.png"))

    # Mossy Aztec Pillar (120x258 -> native 60x129)
    im = Image.new("RGBA", (60, 129), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(30, 102), (50, 112), (30, 122), (10, 112)], fill=(124, 116, 88, 255))
    d.polygon([(10, 112), (30, 122), (30, 127), (10, 117)], fill=(86, 80, 58, 255))
    d.polygon([(50, 112), (30, 122), (30, 127), (50, 117)], fill=(68, 62, 46, 255))
    d.rectangle([18, 22, 42, 112], fill=(142, 134, 102, 255))
    d.rectangle([22, 22, 32, 112], fill=(166, 156, 122, 255))
    d.rectangle([36, 22, 42, 112], fill=(104, 98, 74, 255))
    for by, bc in [(36, (44, 154, 112, 255)), (52, (226, 182, 58, 255)), (84, (44, 154, 112, 255)), (96, (168, 52, 48, 255))]:
        d.rectangle([16, by, 44, by + 6], fill=bc)
    d.polygon([(30, 6), (52, 17), (30, 28), (8, 17)], fill=(214, 174, 58, 255))
    add_outline(im, (30, 30, 22, 255)).resize((120, 258), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_pillar.png"))

    # Stone Jaguar Statue (152x214 -> native 76x107)
    im = Image.new("RGBA", (76, 107), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(38, 74), (66, 88), (38, 102), (10, 88)], fill=(122, 114, 86, 255))
    d.polygon([(10, 88), (38, 102), (38, 105), (10, 91)], fill=(78, 72, 54, 255))
    d.polygon([(66, 88), (38, 102), (38, 105), (66, 91)], fill=(62, 58, 42, 255))
    # Seated obsidian-jade jaguar body
    d.polygon([(26, 84), (48, 84), (50, 48), (34, 42), (22, 52)], fill=(54, 72, 62, 255))
    d.ellipse([18, 26, 46, 52], fill=(64, 86, 74, 255))
    d.polygon([(12, 38), (28, 34), (28, 46), (14, 46)], fill=(54, 72, 62, 255))  # snout
    d.polygon([(28, 20), (34, 28), (24, 28)], fill=(64, 86, 74, 255))  # ear
    d.polygon([(38, 18), (44, 28), (34, 28)], fill=(64, 86, 74, 255))  # ear
    d.rectangle([22, 34, 26, 37], fill=(92, 248, 168, 255))  # glowing jade eye
    d.polygon([(22, 48), (46, 48), (44, 56), (24, 56)], fill=(238, 194, 62, 255))  # gold collar
    add_outline(im, (24, 28, 22, 255)).resize((152, 214), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_jaguar_statue.png"))

    # Emerald Fire Brazier (116x176 -> native 58x88)
    im = Image.new("RGBA", (58, 88), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(29, 66), (48, 76), (29, 85), (10, 76)], fill=(122, 114, 86, 255))
    d.rectangle([22, 44, 36, 74], fill=(142, 134, 102, 255))
    d.rectangle([20, 56, 38, 61], fill=(46, 164, 116, 255))
    d.polygon([(12, 38), (46, 38), (39, 50), (19, 50)], fill=(186, 142, 46, 255))
    # Glowing emerald sacred flame
    d.polygon([(29, 10), (42, 34), (29, 44), (16, 34)], fill=(42, 196, 128, 255))
    d.polygon([(29, 18), (37, 34), (29, 42), (21, 34)], fill=(116, 248, 178, 255))
    d.polygon([(29, 25), (33, 35), (29, 40), (25, 35)], fill=(224, 255, 228, 255))
    add_outline(im, (24, 30, 22, 255)).resize((116, 176), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_brazier.png"))

    # Golden Idol Chest (136x128 -> native 68x64)
    im = Image.new("RGBA", (68, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(34, 18), (58, 30), (34, 42), (10, 30)], fill=(214, 168, 48, 255))
    d.polygon([(10, 30), (34, 42), (34, 58), (10, 46)], fill=(168, 118, 32, 255))
    d.polygon([(58, 30), (34, 42), (34, 58), (58, 46)], fill=(128, 86, 22, 255))
    d.ellipse([29, 36, 39, 46], fill=(56, 224, 152, 255), outline=(42, 30, 12, 255))
    add_outline(im, (36, 24, 12, 255)).resize((136, 128), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_chest.png"))

    # Sacred Offering Urns (132x122 -> native 66x61)
    im = Image.new("RGBA", (66, 61), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(33, 36), (58, 48), (33, 59), (8, 48)], fill=(122, 114, 86, 255))
    for ux, uy, uc in [(23, 24, (176, 94, 52, 255)), (39, 28, (46, 152, 112, 255))]:
        d.ellipse([ux - 7, uy, ux + 7, uy + 18], fill=uc)
        d.rectangle([ux - 4, uy - 5, ux + 4, uy + 2], fill=(224, 182, 62, 255))
    add_outline(im, (30, 26, 20, 255)).resize((132, 122), Image.NEAREST).save(os.path.join(AMZ_DIR, "amz_urns.png"))


def build_trap_sprites():
    os.makedirs(TRAP_DIR, exist_ok=True)
    # 1. Floor Spike Trap (idle, warn, active)
    for mode, fname, h_out in [("idle", "trap_spikes_idle.png", 80), ("warn", "trap_spikes_warn.png", 80), ("active", "trap_spikes_active.png", 112)]:
        nh = h_out // 2
        im = Image.new("RGBA", (64, nh), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        oy = nh - 40
        pts = [(32, oy + 2), (60, oy + 16), (32, oy + 30), (4, oy + 16)]
        base_c = (72, 68, 62, 255) if mode == "idle" else ((142, 64, 42, 255) if mode == "warn" else (88, 48, 42, 255))
        dither_poly(im, pts, base_c, (c8(base_c[0] * 0.8), c8(base_c[1] * 0.8), c8(base_c[2] * 0.8), 255), 0.35)
        d.line(pts + [pts[0]], fill=(242, 198, 72, 255) if mode == "warn" else (42, 38, 36, 255), width=2 if mode == "warn" else 1)

        spike_pts = [(32, oy + 10), (22, oy + 16), (42, oy + 16), (32, oy + 22), (26, oy + 12), (38, oy + 12), (26, oy + 20), (38, oy + 20)]
        for sx, sy in spike_pts:
            d.ellipse([sx - 2, sy - 1, sx + 2, sy + 2], fill=(22, 20, 22, 255))
            if mode == "warn":
                d.ellipse([sx - 1, sy - 1, sx + 1, sy + 1], fill=(252, 92, 52, 255))
            elif mode == "active":
                d.polygon([(sx - 3, sy + 1), (sx, sy - 16), (sx + 3, sy + 1)], fill=(208, 216, 228, 255))
                d.line([(sx - 1, sy), (sx, sy - 15)], fill=(248, 252, 255, 255))
                d.polygon([(sx - 1, sy - 11), (sx, sy - 16), (sx + 1, sy - 11)], fill=(214, 48, 48, 255))
        im.resize((128, h_out), Image.NEAREST).save(os.path.join(TRAP_DIR, fname))

    # 2. Fire Jet Trap (idle, warn, active)
    for mode, fname, h_out in [("idle", "trap_fire_idle.png", 80), ("warn", "trap_fire_warn.png", 96), ("active", "trap_fire_active.png", 136)]:
        nh = h_out // 2
        im = Image.new("RGBA", (64, nh), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        oy = nh - 40
        pts = [(32, oy + 3), (56, oy + 15), (32, oy + 27), (8, oy + 15)]
        dither_poly(im, pts, (84, 62, 46, 255), (62, 46, 36, 255), 0.35)
        d.ellipse([20, oy + 9, 44, oy + 21], fill=(32, 24, 22, 255), outline=(218, 162, 54, 255))
        if mode == "warn":
            d.ellipse([24, oy + 11, 40, oy + 19], fill=(242, 118, 32, 255))
            d.ellipse([27, oy + 13, 37, oy + 18], fill=(252, 212, 72, 255))
        elif mode == "active":
            # Tall roaring pixel flame column!
            d.polygon([(18, oy + 16), (26, oy - 18), (32, oy - 26), (38, oy - 16), (46, oy + 16)], fill=(232, 72, 24, 255))
            d.polygon([(22, oy + 16), (28, oy - 10), (32, oy - 18), (36, oy - 8), (42, oy + 16)], fill=(252, 168, 38, 255))
            d.polygon([(26, oy + 16), (32, oy - 6), (38, oy + 16)], fill=(255, 244, 152, 255))
        im.resize((128, h_out), Image.NEAREST).save(os.path.join(TRAP_DIR, fname))

    # 3. Skull Pressure Plate (idle, pressed)
    for pressed, fname in [(False, "trap_plate_idle.png"), (True, "trap_plate_pressed.png")]:
        im = Image.new("RGBA", (64, 40), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        dy = 2 if pressed else 0
        pts = [(32, 6 + dy), (56, 18 + dy), (32, 30 + dy), (8, 18 + dy)]
        dither_poly(im, pts, (132, 82, 54, 255) if pressed else (152, 134, 96, 255),
                    (96, 56, 38, 255) if pressed else (126, 110, 78, 255), 0.35)
        d.line(pts + [pts[0]], fill=(252, 92, 52, 255) if pressed else (48, 42, 34, 255), width=2)
        d.ellipse([27, 13 + dy, 37, 23 + dy], fill=(238, 226, 198, 255))
        d.rectangle([29, 16 + dy, 31, 18 + dy], fill=(252, 52, 42, 255) if pressed else (36, 32, 28, 255))
        d.rectangle([33, 16 + dy, 35, 18 + dy], fill=(252, 52, 42, 255) if pressed else (36, 32, 28, 255))
        im.resize((128, 80), Image.NEAREST).save(os.path.join(TRAP_DIR, fname))


def make_meta(template, rel_path, stem, w, h, px, py):
    guid = hashlib.md5(("fantasia_amz_trap:" + rel_path).encode("utf-8")).hexdigest()
    sid_main = hashlib.md5(("sprite_main:" + rel_path).encode("utf-8")).hexdigest()
    sid_sub = hashlib.md5(("sprite_sub:" + rel_path).encode("utf-8")).hexdigest()[:16] + "0800000000000000"
    int_id = int(hashlib.md5(("int_id:" + rel_path).encode("utf-8")).hexdigest()[:15], 16)
    out = template
    out = out.replace("guid: 8ba82befb293b7df6c122e79409e8f69", f"guid: {guid}")
    out = out.replace("728958854740786045", str(int_id))
    out = out.replace("prison_wall_se_0", f"{stem}_0")
    out = out.replace("spritePivot: {x: 0.5, y: 0.1816}", f"spritePivot: {{x: {px}, y: {py}}}")
    out = out.replace("width: 136\n        height: 212", f"width: {w}\n        height: {h}")
    out = out.replace("b293b7df6c122e790800000000000000", sid_sub)
    out = out.replace("8ba82befb293b7df6c122e79409e8f69", sid_main)
    out = out.replace("filterMode: 1", "filterMode: 0")
    return out


def make_folder_meta(rel_path):
    guid = hashlib.md5(("fantasia_folder:" + rel_path).encode("utf-8")).hexdigest()
    return f"""fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


PIVOTS = {
    "amz_floor_moss": (0.5, 0.6), "amz_floor_border": (0.5, 0.6), "amz_floor_sun_dais": (0.5, 0.6),
    "amz_carpet_jade": (0.5, 0.5),
    "amz_wall_se": (0.5, 0.1816), "amz_wall_sw": (0.5, 0.1816),
    "amz_relief_se": (0.5, 0.1816), "amz_relief_sw": (0.5, 0.1816),
    "amz_door_se": (0.5, 0.1809),
    "amz_sun_altar": (0.5, 0.18), "amz_pillar": (0.5, 0.10),
    "amz_jaguar_statue": (0.5, 0.18), "amz_brazier": (0.5, 0.14),
    "amz_chest": (0.5, 0.22), "amz_urns": (0.5, 0.22),
    "trap_spikes_idle": (0.5, 0.55), "trap_spikes_warn": (0.5, 0.55), "trap_spikes_active": (0.5, 0.40),
    "trap_fire_idle": (0.5, 0.55), "trap_fire_warn": (0.5, 0.46), "trap_fire_active": (0.5, 0.32),
    "trap_plate_idle": (0.5, 0.55), "trap_plate_pressed": (0.5, 0.55),
}


def main():
    build_amazon_sprites()
    build_trap_sprites()
    template = open(TEMPLATE_META, "r", encoding="utf-8").read()
    count = 0
    for rel_dir in ["Assets/Resources/FantasiaAmazonPyramid", "Assets/Resources/PyramidTraps"]:
        fm = os.path.join(ROOT, rel_dir + ".meta")
        if not os.path.exists(fm):
            open(fm, "w", encoding="utf-8").write(make_folder_meta(rel_dir))
        abs_dir = os.path.join(ROOT, rel_dir)
        for fn in sorted(os.listdir(abs_dir)):
            if not fn.endswith(".png"):
                continue
            stem = fn[:-4]
            full = os.path.join(abs_dir, fn)
            w, h = Image.open(full).size
            px, py = PIVOTS[stem]
            open(full + ".meta", "w", encoding="utf-8").write(make_meta(template, f"{rel_dir}/{fn}", stem, w, h, px, py))
            count += 1
    print(f"DONE! Created {count} crisp 16-bit Pixel Art sprites + Unity Point-filter .meta files.")


if __name__ == "__main__":
    main()
