#!/usr/bin/env python3
"""
Upgrades ALL 15 modern (Real World) maps in Fantasia Chronicles from overly-smooth HD
illustrations & flat vector placeholders into cohesive, authentic 16-bit/32-bit RPG Pixel Art
matching the exact art-pixel density (~56 art-px/world-unit, 2x2 pixel blocks) of the Main Character.

Stage 1: Hand-crafted native 1/2-res 16-bit pixel art redraws for flat-vector / sterile modern sprites:
  - BikeShopTiles (15) + Resources/BikeShop (3)
  - NightclubTiles (13)
  - HospitalInteriorTiles floors/curtain/door/sign
  - GymInterior smooth vector walls (GymInteriorTiles + Resources/GymInterior)
Stage 2: Edge-preserving 16-bit pixelization + palette quantization + binary alpha + Point filtering
  (filterMode: 0) across ALL 10 modern sprite folders (248 sprites total), preserving EXACT
  original WxH dimensions, .meta GUIDs, spriteRects, and spritePivots.
"""
import glob
import math
import os
import random
import re
from PIL import Image, ImageDraw, ImageEnhance

ROOT = "/home/pc/My project"

BAYER2 = [
    [-0.375,  0.125],
    [ 0.375, -0.125],
]
BAYER4 = [
    [-0.46875,  0.03125, -0.34375,  0.15625],
    [ 0.28125, -0.21875,  0.40625, -0.09375],
    [-0.28125,  0.21875, -0.40625,  0.09375],
    [ 0.46875, -0.03125,  0.34375, -0.15625],
]

MODERN_DIRS = [
    "Assets/Sprites/MainHouseTiles",
    "Assets/Sprites/HallwayTiles",
    "Assets/Sprites/CityStreetTiles",
    "Assets/Sprites/BikeShopTiles",
    "Assets/Resources/BikeShop",
    "Assets/Sprites/GroceryStoreTiles",
    "Assets/Sprites/GoldShopTiles",
    "Assets/Sprites/GymInteriorTiles",
    "Assets/Resources/GymInterior",
    "Assets/Sprites/HospitalInteriorTiles",
    "Assets/Sprites/CompanyOfficeTiles",
    "Assets/Sprites/NightclubTiles",
]

SKIP_FILES = {
    "GymManagerSheet.png",  # Character sprite sheet, not a map tile
}


# ==============================================================================
# HELPER: Native 16-bit Pixel Art Drawing Utilities (always crisp 1px art grid!)
# ==============================================================================
def clamp8(v):
    return max(0, min(255, int(round(v))))


def shade(col, factor, tint=(0, 0, 0)):
    return (
        clamp8(col[0] * factor + tint[0]),
        clamp8(col[1] * factor + tint[1]),
        clamp8(col[2] * factor + tint[2]),
        col[3] if len(col) == 4 else 255,
    )


def add_pixel_outline(img: Image.Image, outline_col=(28, 24, 34, 255)) -> Image.Image:
    """Adds a crisp 1-art-px dark outline around non-transparent pixels where border isn't already dark."""
    w, h = img.size
    out = img.copy()
    sp = img.load()
    op = out.load()
    for y in range(h):
        for x in range(w):
            if sp[x, y][3] >= 128:
                continue
            # Check 4-connected neighbors
            has_n = False
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and sp[nx, ny][3] >= 128:
                    has_n = True
                    break
            if has_n:
                op[x, y] = outline_col
    return out


def dither_fill_poly(img: Image.Image, pts, col_a, col_b, ratio=0.35, noise_seed=0, noise_amt=0):
    """Fills a polygon with ordered Bayer pixel dithering between col_a and col_b."""
    w, h = img.size
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    mp = mask.load()
    ip = img.load()
    rng = random.Random(noise_seed)
    for y in range(h):
        b_row = BAYER4[y & 3]
        for x in range(w):
            if mp[x, y] == 0:
                continue
            t = ratio + b_row[x & 3] * 0.55
            c = col_b if t > 0.5 else col_a
            if noise_amt > 0:
                j = rng.randint(-noise_amt, noise_amt)
                c = (clamp8(c[0] + j), clamp8(c[1] + j), clamp8(c[2] + j), 255)
            ip[x, y] = c


def iso_tile_64x40(base_a, base_b, side_l, side_r, outline=(32, 30, 38, 255), seed=1, grout=None, pattern=None, glow=None):
    """Builds an exact 64x40 native 2:1 isometric pixel tile (2x -> 128x80 matching bbox 1..127, 0..71)."""
    w, h = 64, 40
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    rng = random.Random(seed)
    # Diamond center (31.5, 16), half-w=31, half-h=15.5, skirt depth=4px (so bottom reaches y=35 -> 2x=70..71!)
    top_pts = [(32, 0), (63, 15), (32, 31), (1, 15)]
    left_pts = [(1, 16), (32, 31), (32, 35), (1, 20)]
    right_pts = [(63, 16), (32, 31), (32, 35), (63, 20)]

    # Draw skirt sides
    d = ImageDraw.Draw(im)
    d.polygon(left_pts, fill=side_l)
    d.polygon(right_pts, fill=side_r)

    # Fill top diamond pixel-by-pixel with clean pixel art grain/grout/pattern
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(top_pts, fill=255)
    mp = mask.load()

    for y in range(h):
        for x in range(w):
            if mp[x, y] == 0:
                continue
            # Local isometric (u, v) in [0, 1] inside diamond
            dx = (x - 32.0) / 31.0
            dy = (y - 15.5) / 15.5
            u = (dx + dy + 1.0) * 0.5
            v = (dy - dx + 1.0) * 0.5

            # Base subtle Bayer dither + pixel speckle
            b = BAYER4[y & 3][x & 3]
            pick_b = (b + (rng.random() - 0.5) * 0.35) > 0.12
            c = base_b if pick_b else base_a

            if pattern == "concrete":
                # Subtle slab joints & mechanic oil spots
                if abs(u - 0.5) < 0.032 or abs(v - 0.5) < 0.032:
                    c = shade(base_b, 0.78)
                elif rng.random() < 0.06:
                    c = shade(c, 0.90)
                elif rng.random() < 0.04:
                    c = shade(c, 1.08)
            elif pattern == "bay":
                # Dark ribbed rubber mechanic bay mat
                if abs(u - 0.5) < 0.035 or abs(v - 0.5) < 0.035:
                    c = shade(base_a, 0.72)
                elif ((int(u * 12) + int(v * 12)) % 2 == 0) and (0.12 < u < 0.88 and 0.12 < v < 0.88):
                    c = shade(base_a, 1.12)
                # Recessed center drain diamond
                if abs(u - 0.5) + abs(v - 0.5) < 0.14:
                    c = shade(base_b, 0.65)
            elif pattern == "warning":
                # Concrete bay with crisp yellow/black isometric hazard stripes along bottom edges
                if u > 0.78 or v > 0.78:
                    stripe = int((x + y * 2) // 5) % 2
                    c = (232, 184, 48, 255) if stripe == 0 else (38, 36, 42, 255)
                    if b > 0.2 and stripe == 0:
                        c = (248, 206, 76, 255)
                elif abs(u - 0.5) < 0.03 or abs(v - 0.5) < 0.03:
                    c = shade(base_b, 0.75)
            elif pattern == "hospital_tile":
                # Clean 2x2 cozy ceramic hospital tile grid with crisp grout & pixel gloss
                gu = abs((u * 2.0) % 1.0)
                gv = abs((v * 2.0) % 1.0)
                if gu < 0.055 or gv < 0.055 or u < 0.04 or v < 0.04:
                    c = grout if grout else shade(base_b, 0.82)
                else:
                    # Subtle diagonal pixel highlight on upper-left of each ceramic tile
                    tile_idx = (int(u * 2) + int(v * 2)) % 2
                    c = base_a if tile_idx == 0 else base_b
                    if 0.12 < (u * 2 % 1) < 0.28 and 0.12 < (v * 2 % 1) < 0.28:
                        c = shade(c, 1.06)
            elif pattern == "club_tile":
                # Retro 16-bit nightclub tiled dancefloor with dithered glowing perimeter trim
                gu = (u * 2.0) % 1.0
                gv = (v * 2.0) % 1.0
                edge_d = min(u, 1.0 - u, v, 1.0 - v)
                if glow is not None and 0.04 < edge_d < 0.11:
                    c = glow
                elif glow is not None and 0.11 <= edge_d < 0.22:
                    # Dithered neon light bleed onto dark tile!
                    if (x + y) % 2 == 0 and b > -0.1:
                        c = (
                            clamp8(base_a[0] * 0.55 + glow[0] * 0.45),
                            clamp8(base_a[1] * 0.55 + glow[1] * 0.45),
                            clamp8(base_a[2] * 0.55 + glow[2] * 0.45),
                            255,
                        )
                elif gu < 0.06 or gv < 0.06:
                    c = shade(base_a, 0.72)
                elif ((int(u * 4) + int(v * 4)) % 2 == 0):
                    c = base_b

            px[x, y] = c

    # Crisp dark pixel edge along diamond rim & skirt edges
    for i in range(4):
        p1, p2 = top_pts[i], top_pts[(i + 1) % 4]
        d.line([p1, p2], fill=outline, width=1)
    d.line([(1, 20), (32, 35), (63, 20)], fill=outline, width=1)
    d.line([(32, 31), (32, 35)], fill=outline, width=1)
    return im.resize((128, 80), Image.NEAREST)


def draw_pixel_wall_panel(orig_path, variant="ac", facing="se"):
    """
    Replaces flat vector gym/bikeshop wall panels (shutter, AC, mirror) with authentic
    16-bit pixel art matching the exact parallelogram mask of orig_path!
    """
    orig = Image.open(orig_path).convert("RGBA")
    W, H = orig.size
    nw, nh = int(round(W / 2.0)), int(round(H / 2.0))
    # Extract exact binary alpha mask from original wall so alignment is 100% seamless!
    a_small = orig.split()[3].resize((nw, nh), Image.BILINEAR)
    im = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    ap = a_small.load()
    ip = im.load()

    # Determine bounding vertical span at each x column (exact isometric wall slope!)
    col_y0 = [nh] * nw
    col_y1 = [-1] * nw
    for x in range(nw):
        for y in range(nh):
            if ap[x, y] >= 112:
                if y < col_y0[x]: col_y0[x] = y
                if y > col_y1[x]: col_y1[x] = y

    valid_xs = [x for x in range(nw) if col_y1[x] >= col_y0[x]]
    x_min, x_max = min(valid_xs), max(valid_xs)
    span_x = max(1, x_max - x_min)

    # Warm cream plaster palette matching MainHouseTiles wall_plain_se/sw!
    cream_lit = (232, 222, 198, 255)
    cream_mid = (218, 206, 180, 255)
    cream_shd = (196, 184, 158, 255)
    trim_top  = (178, 160, 132, 255)
    base_a    = (146, 122, 94, 255)
    base_b    = (120, 98, 74, 255)
    outline   = (52, 44, 42, 255)
    rng = random.Random(hash((variant, facing, W, H)) & 0xFFFF)

    # 1. Textured 16-bit plaster wall with top trim & wooden baseboard
    for x in range(x_min, x_max + 1):
        y0, y1 = col_y0[x], col_y1[x]
        if y1 < y0: continue
        ch = max(1, y1 - y0)
        for y in range(y0, y1 + 1):
            t_v = (y - y0) / ch
            t_u = (x - x_min) / span_x
            b = BAYER4[y & 3][x & 3]
            if y == y0 or y == y1 or x == x_min or x == x_max:
                c = outline
            elif t_v < 0.055:
                c = trim_top if (y - y0) > 1 else shade(trim_top, 1.1)
            elif t_v > 0.90:
                c = base_a if t_v < 0.95 else base_b
            else:
                # Subtle plaster pixel grain & gentle top-down warm lighting
                base_c = cream_lit if (t_v + b * 0.25) < 0.45 else (cream_mid if (t_v + b * 0.25) < 0.80 else cream_shd)
                if rng.random() < 0.045:
                    base_c = shade(base_c, 0.94)
                c = base_c
            ip[x, y] = c

    # Helper to map normalized wall-face (u in [0..1], v in [0..1]) onto skewed isometric wall pixels
    def face_y(x, v):
        y0, y1 = col_y0[x], col_y1[x]
        return int(round(y0 + v * (y1 - y0)))

    # 2. Draw specific fixture in authentic 16-bit pixel art
    if variant == "ac":
        # Pixel split-unit AC mounted on upper-center + small wall clock/thermostat
        u0, u1 = (0.24, 0.72) if facing == "se" else (0.28, 0.76)
        v0, v1 = 0.20, 0.36
        for x in range(int(x_min + u0 * span_x), int(x_min + u1 * span_x) + 1):
            if col_y1[x] < col_y0[x]: continue
            ya, yb = face_y(x, v0), face_y(x, v1)
            u_rel = (x - (x_min + u0 * span_x)) / max(1, (u1 - u0) * span_x)
            for y in range(ya, yb + 1):
                v_rel = (y - ya) / max(1, yb - ya)
                if y == ya or y == yb or x == int(x_min + u0 * span_x) or x == int(x_min + u1 * span_x):
                    ip[x, y] = (54, 58, 68, 255)
                elif v_rel < 0.22:
                    ip[x, y] = (238, 242, 248, 255)  # crisp top bezel highlight
                elif v_rel > 0.68:
                    # Dark AC louver vent slot
                    ip[x, y] = (72, 80, 92, 255) if (y % 2 == 0) else (106, 116, 130, 255)
                else:
                    ip[x, y] = (212, 218, 226, 255) if (x + y) % 2 == 0 else (200, 208, 218, 255)
                # Green LED indicator pixel
                if 0.80 < u_rel < 0.88 and 0.42 < v_rel < 0.56:
                    ip[x, y] = (78, 226, 120, 255)
            # Soft drop shadow under AC
            for sy in range(yb + 1, min(col_y1[x], yb + 3)):
                ip[x, sy] = shade(ip[x, sy], 0.80)
        # Small pixel wall clock beside AC
        cx_u = 0.14 if facing == "se" else 0.86
        cx = int(x_min + cx_u * span_x)
        cy = face_y(cx, 0.36)
        for dy in range(-5, 6):
            for dx in range(-4, 5):
                dist2 = (dx / 4.2) ** 2 + (dy / 5.2) ** 2
                nx, ny = cx + dx, cy + dy
                if 0 <= nx < nw and 0 <= ny < nh and ap[nx, ny] >= 112:
                    if 0.72 <= dist2 <= 1.05:
                        ip[nx, ny] = (62, 54, 52, 255)
                    elif dist2 < 0.72:
                        ip[nx, ny] = (244, 240, 228, 255)
        if 0 <= cx < nw and 0 <= cy < nh:
            ip[cx, cy] = (42, 42, 48, 255)
            ip[cx, cy - 2] = (42, 42, 48, 255)
            ip[cx + 1, cy] = (188, 52, 52, 255)

    elif variant == "mirror":
        # Large wooden-framed beveled gym wall mirror with crisp pixel glass reflection streaks!
        u0, u1 = 0.14, 0.86
        v0, v1 = 0.18, 0.76
        xa, xb = int(x_min + u0 * span_x), int(x_min + u1 * span_x)
        for x in range(xa, xb + 1):
            if col_y1[x] < col_y0[x]: continue
            ya, yb = face_y(x, v0), face_y(x, v1)
            for y in range(ya, yb + 1):
                u_rel = (x - xa) / max(1, xb - xa)
                v_rel = (y - ya) / max(1, yb - ya)
                border_px = min(x - xa, xb - x, y - ya, yb - y)
                if border_px == 0:
                    ip[x, y] = (54, 42, 34, 255)
                elif border_px <= 2:
                    ip[x, y] = (166, 128, 86, 255) if border_px == 1 else (126, 94, 62, 255)
                elif border_px == 3:
                    ip[x, y] = (74, 88, 102, 255)
                else:
                    # Shaded sky-teal mirror glass + diagonal pixel specular bands
                    diag = u_rel + v_rel * 0.75
                    b = BAYER4[y & 3][x & 3]
                    if 0.42 < diag < 0.56 or 0.96 < diag < 1.04:
                        ip[x, y] = (232, 246, 252, 255)
                    elif 0.56 <= diag < 0.64:
                        ip[x, y] = (206, 232, 244, 255)
                    elif v_rel + b * 0.2 < 0.52:
                        ip[x, y] = (176, 212, 228, 255)
                    else:
                        ip[x, y] = (150, 190, 210, 255)

    elif variant == "shutter":
        # Heavy steel corrugated garage roll-up shutter door with ribbed slats & orange top header!
        u0, u1 = 0.14, 0.86
        v0, v1 = 0.15, 0.94
        xa, xb = int(x_min + u0 * span_x), int(x_min + u1 * span_x)
        for x in range(xa, xb + 1):
            if col_y1[x] < col_y0[x]: continue
            ya, yb = face_y(x, v0), face_y(x, v1)
            for y in range(ya, yb + 1):
                u_rel = (x - xa) / max(1, xb - xa)
                v_rel = (y - ya) / max(1, yb - ya)
                if x == xa or x == xb or y == ya or y == yb:
                    ip[x, y] = (40, 42, 48, 255)
                elif x <= xa + 2 or x >= xb - 2:
                    ip[x, y] = (106, 114, 126, 255)  # steel guide rails
                elif v_rel < 0.11:
                    # Industrial orange-amber shutter hood header!
                    ip[x, y] = (218, 124, 46, 255) if v_rel < 0.06 else (174, 88, 30, 255)
                else:
                    # Corrugated horizontal steel shutter ribs (following isometric slope!)
                    slat = int((y - ya) % 4)
                    if slat == 0:
                        c = (172, 180, 192, 255)
                    elif slat == 1:
                        c = (146, 154, 168, 255)
                    elif slat == 2:
                        c = (124, 132, 146, 255)
                    else:
                        c = (84, 92, 104, 255)
                    if (x + y) % 5 == 0 and slat in (1, 2):
                        c = shade(c, 0.93)
                    # Handle bar near bottom center
                    if 0.40 < u_rel < 0.60 and 0.84 < v_rel < 0.90:
                        c = (54, 58, 66, 255) if v_rel < 0.87 else (218, 176, 62, 255)
                    ip[x, y] = c

    return im.resize((W, H), Image.NEAREST)


# ==============================================================================
# STAGE 1A: HAND-CRAFTED 16-BIT PIXEL ART FOR BIKESHOP (Tiệm sửa xe)
# ==============================================================================
def build_bikeshop_sprites():
    base = os.path.join(ROOT, "Assets/Sprites/BikeShopTiles")
    res_dir = os.path.join(ROOT, "Assets/Resources/BikeShop")

    # 1. Three 16-bit garage floors
    iso_tile_64x40((118, 122, 128, 255), (104, 108, 114, 255), (82, 86, 92, 255), (68, 72, 78, 255),
                   pattern="concrete", seed=11).save(os.path.join(base, "bikeshop_floor_concrete.png"))
    iso_tile_64x40((66, 70, 78, 255), (56, 60, 68, 255), (44, 46, 54, 255), (36, 38, 44, 255),
                   pattern="bay", seed=12).save(os.path.join(base, "bikeshop_floor_bay.png"))
    iso_tile_64x40((68, 72, 80, 255), (58, 62, 70, 255), (46, 48, 56, 255), (36, 38, 44, 255),
                   pattern="warning", seed=13).save(os.path.join(base, "bikeshop_floor_warning.png"))

    # 2. bikeshop_compressor.png (96x92 -> native 48x46)
    im = Image.new("RGBA", (48, 46), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Shadow
    d.ellipse([9, 34, 41, 43], fill=(24, 26, 32, 130))
    # Rear dark wheel & front wheel
    d.ellipse([11, 31, 19, 39], fill=(42, 46, 54, 255))
    d.ellipse([13, 33, 17, 37], fill=(138, 146, 158, 255))
    d.ellipse([30, 32, 38, 40], fill=(42, 46, 54, 255))
    d.ellipse([32, 34, 36, 38], fill=(138, 146, 158, 255))
    # Motor cooling block behind tank
    d.rectangle([18, 13, 33, 23], fill=(76, 82, 92, 255))
    for rx in range(20, 33, 3):
        d.line([(rx, 14), (rx, 22)], fill=(122, 130, 144, 255))
    d.rectangle([18, 13, 33, 15], fill=(144, 152, 164, 255))
    # Steel blue cylindrical tank with multi-band pixel shading
    d.rounded_rectangle([10, 21, 38, 35], radius=6, fill=(46, 106, 178, 255))
    d.rounded_rectangle([12, 22, 36, 26], radius=3, fill=(88, 156, 226, 255))
    d.line([(14, 23), (34, 23)], fill=(146, 202, 248, 255))  # crisp specular streak
    d.rounded_rectangle([12, 31, 36, 34], radius=2, fill=(30, 72, 128, 255))
    # Brass pressure gauge on left
    d.line([(15, 16), (15, 22)], fill=(184, 144, 62, 255), width=2)
    d.ellipse([11, 9, 19, 17], fill=(218, 176, 78, 255))
    d.ellipse([12, 10, 18, 16], fill=(242, 238, 226, 255))
    d.line([(15, 13), (17, 11)], fill=(208, 46, 46, 255))
    # Coiled orange air hose on right side
    d.arc([35, 24, 44, 34], 240, 140, fill=(232, 116, 36, 255), width=2)
    d.arc([36, 26, 43, 33], 240, 140, fill=(248, 162, 68, 255), width=1)
    # Handle bar
    d.line([(34, 21), (41, 18)], fill=(166, 174, 186, 255), width=2)
    im = add_pixel_outline(im, (26, 28, 36, 255))
    im.resize((96, 92), Image.NEAREST).save(os.path.join(base, "bikeshop_compressor.png"))

    # 3. bikeshop_oil_drums.png (96x102 -> native 48x51)
    im = Image.new("RGBA", (48, 51), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    def draw_drum(cx, y_top, y_bot, rx, ry, col_dark, col_mid, col_lit, stripe):
        # Cylinder body
        d.rectangle([cx - rx, y_top, cx + rx, y_bot], fill=col_mid)
        d.ellipse([cx - rx, y_bot - ry, cx + rx, y_bot + ry], fill=col_dark)
        # Vertical specular lighting bands
        d.rectangle([cx - rx, y_top, cx - rx + 4, y_bot], fill=col_dark)
        d.rectangle([cx - rx + 5, y_top, cx - rx + 10, y_bot], fill=col_lit)
        d.rectangle([cx + rx - 5, y_top, cx + rx, y_bot], fill=col_dark)
        # Center stripe
        sy0 = (y_top + y_bot) // 2 - 3
        d.rectangle([cx - rx, sy0, cx + rx, sy0 + 6], fill=stripe)
        d.rectangle([cx - rx + 5, sy0, cx - rx + 10, sy0 + 6], fill=shade(stripe, 1.18))
        # Embossed ribs
        for ry_off in (y_top + 7, y_bot - 8):
            d.line([(cx - rx, ry_off), (cx + rx, ry_off)], fill=shade(col_dark, 0.7))
            d.line([(cx - rx, ry_off + 1), (cx + rx, ry_off + 1)], fill=shade(col_lit, 1.1))
        # Top lid rim + bungs
        d.ellipse([cx - rx, y_top - ry, cx + rx, y_top + ry], fill=shade(col_lit, 1.05))
        d.ellipse([cx - rx + 2, y_top - ry + 1, cx + rx - 2, y_top + ry - 1], fill=col_dark)
        d.rectangle([cx - 4, y_top - 1, cx - 2, y_top + 1], fill=(198, 204, 214, 255))
        d.rectangle([cx + 3, y_top, cx + 5, y_top + 1], fill=(168, 174, 184, 255))
    draw_drum(17, 13, 39, 10, 4, (32, 74, 134, 255), (48, 108, 186, 255), (96, 162, 232, 255), (228, 234, 242, 255))
    draw_drum(31, 18, 44, 10, 4, (132, 34, 34, 255), (194, 52, 46, 255), (236, 98, 78, 255), (238, 192, 58, 255))
    im = add_pixel_outline(im, (28, 26, 34, 255))
    im.resize((96, 102), Image.NEAREST).save(os.path.join(base, "bikeshop_oil_drums.png"))

    # 4. bikeshop_tool_chest.png (96x114 -> native 48x57)
    im = Image.new("RGBA", (48, 57), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Isometric red rolling mechanics tool cabinet
    top_p = [(24, 12), (42, 21), (26, 29), (8, 20)]
    left_p = [(8, 20), (26, 29), (26, 51), (8, 42)]
    right_p = [(26, 29), (42, 21), (42, 43), (26, 51)]
    d.polygon(top_p, fill=(218, 66, 56, 255))
    d.polygon([(24, 14), (38, 21), (26, 27), (12, 20)], fill=(54, 58, 68, 255))  # dark rubber top mat
    # Small wrenches resting on top tray
    d.line([(17, 20), (29, 23)], fill=(198, 206, 218, 255), width=1)
    d.line([(21, 17), (32, 20)], fill=(238, 188, 62, 255), width=1)
    d.polygon(left_p, fill=(186, 44, 38, 255))
    d.polygon(right_p, fill=(138, 30, 28, 255))
    # 5 crisp isometric drawer seams + silver handles on left face
    for i in range(5):
        dy = i * 4
        d.line([(10, 23 + dy), (24, 30 + dy)], fill=(96, 20, 20, 255))
        d.line([(13, 24 + dy), (21, 28 + dy)], fill=(218, 224, 234, 255))
    # Side push handle on right
    d.line([(42, 24), (45, 22)], fill=(196, 204, 216, 255), width=2)
    # Caster wheels
    for wx, wy in [(11, 44), (25, 52), (39, 44)]:
        d.ellipse([wx - 2, wy - 2, wx + 2, wy + 2], fill=(44, 48, 56, 255))
        d.point((wx, wy), fill=(154, 162, 174, 255))
    im = add_pixel_outline(im, (30, 22, 26, 255))
    im.resize((96, 114), Image.NEAREST).save(os.path.join(base, "bikeshop_tool_chest.png"))

    # 5. bikeshop_tire_stack.png (92x96 -> native 46x48)
    im = Image.new("RGBA", (46, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 3 stacked tires (bottom to top)
    for ty in [35, 27, 19]:
        d.ellipse([7, ty - 5, 31, ty + 8], fill=(40, 44, 52, 255))
        d.ellipse([7, ty - 7, 31, ty + 4], fill=(66, 72, 82, 255))
        # Pixel tread notches
        for tx in range(10, 29, 3):
            d.point((tx, ty + 4), fill=(26, 28, 34, 255))
            d.point((tx + 1, ty + 2), fill=(92, 98, 110, 255))
        d.ellipse([13, ty - 4, 25, ty + 2], fill=(24, 26, 32, 255))
    # Leaning spare tire on right with alloy rim
    d.ellipse([26, 24, 42, 43], fill=(44, 48, 56, 255))
    d.ellipse([28, 26, 41, 41], fill=(70, 76, 88, 255))
    d.ellipse([31, 29, 38, 38], fill=(166, 176, 190, 255))
    d.ellipse([33, 31, 36, 36], fill=(56, 62, 72, 255))
    im = add_pixel_outline(im, (22, 24, 30, 255))
    im.resize((92, 96), Image.NEAREST).save(os.path.join(base, "bikeshop_tire_stack.png"))

    # 6. bikeshop_sign_wrench.png (88x76 -> native 44x38)
    im = Image.new("RGBA", (44, 38), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Isometric enamel workshop sign
    pts = [(5, 8), (41, 26), (41, 34), (5, 16)]
    dither_fill_poly(im, pts, (226, 128, 38, 255), (206, 108, 28, 255), 0.35)
    d.line([(5, 8), (41, 26)], fill=(248, 184, 86, 255))
    d.line([(5, 16), (41, 34)], fill=(142, 68, 18, 255))
    # Detailed pixel chrome wrench across plaque
    d.line([(13, 16), (33, 26)], fill=(224, 232, 242, 255), width=3)
    d.line([(14, 15), (32, 24)], fill=(248, 252, 255, 255), width=1)
    # Wrench jaws at ends
    d.ellipse([9, 12, 16, 19], fill=(210, 218, 230, 255))
    d.rectangle([10, 14, 13, 16], fill=(212, 114, 32, 255))
    d.ellipse([30, 22, 37, 29], fill=(210, 218, 230, 255))
    d.rectangle([33, 25, 36, 27], fill=(212, 114, 32, 255))
    # Corner rivets
    for rx, ry in [(7, 11), (39, 27), (7, 15), (39, 31)]:
        d.point((rx, ry), fill=(86, 52, 28, 255))
    im = add_pixel_outline(im, (38, 26, 20, 255))
    im.resize((88, 76), Image.NEAREST).save(os.path.join(base, "bikeshop_sign_wrench.png"))

    # 7. bikeshop_workbench.png (152x134 -> native 76x67)
    im = Image.new("RGBA", (76, 67), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Back pegboard panel (angled NE-SW matching original!)
    peg = [(14, 25), (47, 8), (47, 28), (14, 45)]
    dither_fill_poly(im, peg, (64, 70, 82, 255), (52, 58, 68, 255), 0.4)
    # Hanging pixel tools on pegboard
    tools = [(19, 28, (206, 214, 226, 255)), (24, 25, (232, 126, 42, 255)),
             (29, 23, (196, 204, 216, 255)), (34, 20, (214, 62, 54, 255)), (39, 17, (236, 192, 64, 255))]
    for tx, ty, tc in tools:
        d.line([(tx, ty), (tx, ty + 9)], fill=tc, width=2)
        d.point((tx, ty), fill=(246, 248, 252, 255))
    # Steel legs & lower shelf
    for lx, ly in [(16, 46), (40, 58), (62, 46), (40, 36)]:
        d.line([(lx, ly), (lx, ly - 15)], fill=(68, 74, 86, 255), width=2)
    shelf = [(16, 41), (47, 25), (62, 33), (38, 46)]
    dither_fill_poly(im, shelf, (82, 88, 100, 255), (66, 72, 84, 255), 0.35)
    # Red mini toolbox on lower shelf
    d.rectangle([28, 36, 39, 43], fill=(192, 48, 42, 255))
    d.line([(29, 38), (38, 38)], fill=(232, 194, 76, 255))
    # Thick butcher-block oak tabletop
    top_t = [(12, 34), (47, 16), (66, 26), (31, 44)]
    dither_fill_poly(im, top_t, (198, 146, 86, 255), (176, 124, 68, 255), 0.35, noise_seed=5, noise_amt=6)
    # Plank seams on wood top
    d.line([(20, 38), (55, 20)], fill=(138, 92, 48, 255))
    d.line([(26, 41), (61, 23)], fill=(138, 92, 48, 255))
    # Front/right wood apron thickness
    d.polygon([(12, 34), (31, 44), (31, 48), (12, 38)], fill=(148, 102, 54, 255))
    d.polygon([(31, 44), (66, 26), (66, 30), (31, 48)], fill=(118, 78, 42, 255))
    # Blue steel bench vise + red oil rag on top
    d.rectangle([50, 22, 58, 28], fill=(56, 118, 194, 255))
    d.line([(51, 22), (57, 22)], fill=(146, 196, 242, 255))
    d.polygon([(24, 34), (32, 30), (37, 33), (29, 37)], fill=(198, 56, 52, 255))
    im = add_pixel_outline(im, (30, 26, 28, 255))
    im.resize((152, 134), Image.NEAREST).save(os.path.join(base, "bikeshop_workbench.png"))

    # 8. bikeshop_lift_cruiser.png & bikeshop_lift_scooter.png (pixelize real bike over hand-pixelated hydraulic lift!)
    for fname in ["bikeshop_lift_cruiser.png", "bikeshop_lift_scooter.png"]:
        fp = os.path.join(base, fname)
        orig = Image.open(fp).convert("RGBA")
        # Pixelize the existing sprite first, then replace the flat red bottom pad with rich pixel hydraulic lift!
        pix_bike = pixelize_sprite(orig, block=2, n_colors=28, dither_strength=4.5, preserve_outlines=True)
        # Draw textured 16-bit red-steel lift ramp base at native 92x76
        nat = pix_bike.resize((92, 76), Image.NEAREST)
        d = ImageDraw.Draw(nat)
        # Subtle pixel diamond plate highlight flecks on the red lift platform edge
        npix = nat.load()
        for y in range(42, 68):
            for x in range(14, 80):
                r, g, b, a = npix[x, y]
                if a > 200 and r > 140 and g < 80 and b < 80:
                    # Red lift plate pixel texture
                    if (x + y) % 4 == 0:
                        npix[x, y] = (clamp8(r * 1.16), clamp8(g * 1.2 + 12), clamp8(b * 1.2 + 10), 255)
                    elif (x - y) % 5 == 0:
                        npix[x, y] = (clamp8(r * 0.82), clamp8(g * 0.8), clamp8(b * 0.8), 255)
        nat.resize((184, 152), Image.NEAREST).save(fp)

    # 9. Shutter door & AC walls (BOTH BikeShopTiles & Resources/BikeShop!)
    draw_pixel_wall_panel(os.path.join(base, "bikeshop_shutter_door_se.png"), "shutter", "se").save(os.path.join(base, "bikeshop_shutter_door_se.png"))
    draw_pixel_wall_panel(os.path.join(res_dir, "bikeshop_shutter_door_se.png"), "shutter", "se").save(os.path.join(res_dir, "bikeshop_shutter_door_se.png"))
    draw_pixel_wall_panel(os.path.join(res_dir, "bikeshop_wall_ac_se.png"), "ac", "se").save(os.path.join(res_dir, "bikeshop_wall_ac_se.png"))
    draw_pixel_wall_panel(os.path.join(res_dir, "bikeshop_wall_ac_sw.png"), "ac", "sw").save(os.path.join(res_dir, "bikeshop_wall_ac_sw.png"))


# ==============================================================================
# STAGE 1B: HAND-CRAFTED 16-BIT PIXEL ART FOR NIGHTCLUB (Bar Vũ Trường)
# ==============================================================================
def build_nightclub_sprites():
    base = os.path.join(ROOT, "Assets/Sprites/NightclubTiles")

    # 1. Four retro 16-bit nightclub tiled floors
    iso_tile_64x40((32, 26, 48, 255), (42, 34, 62, 255), (24, 18, 36, 255), (18, 14, 28, 255),
                   pattern="club_tile", glow=(108, 62, 168, 255), seed=21).save(os.path.join(base, "club_floor_dark.png"))
    iso_tile_64x40((72, 32, 74, 255), (88, 42, 92, 255), (48, 20, 52, 255), (36, 14, 40, 255),
                   pattern="club_tile", glow=(242, 92, 198, 255), seed=22).save(os.path.join(base, "club_floor_pink.png"))
    iso_tile_64x40((26, 62, 82, 255), (36, 82, 106, 255), (18, 42, 58, 255), (14, 32, 46, 255),
                   pattern="club_tile", glow=(78, 232, 246, 255), seed=23).save(os.path.join(base, "club_floor_cyan.png"))
    iso_tile_64x40((66, 26, 36, 255), (82, 34, 46, 255), (46, 18, 26, 255), (34, 12, 20, 255),
                   pattern="club_tile", glow=(232, 178, 66, 255), seed=24).save(os.path.join(base, "club_floor_vip.png"))

    # 2. club_dj_booth.png (192x134 -> native 96x67)
    im = Image.new("RGBA", (96, 67), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    top_p = [(48, 8), (86, 27), (48, 46), (10, 27)]
    left_p = [(10, 27), (48, 46), (48, 62), (10, 43)]
    right_p = [(48, 46), (86, 27), (86, 43), (48, 62)]
    dither_fill_poly(im, top_p, (44, 38, 62, 255), (34, 30, 50, 255), 0.35)
    dither_fill_poly(im, left_p, (36, 28, 54, 255), (26, 20, 42, 255), 0.4)
    dither_fill_poly(im, right_p, (28, 22, 44, 255), (20, 16, 34, 255), 0.4)
    # Neon edge trim along front corner
    d.line([(10, 27), (48, 46), (86, 27)], fill=(198, 88, 242, 255))
    # Dual spinning vinyl turntables on top deck
    for cx, cy, ring in [(33, 27, (76, 232, 246, 255)), (61, 27, (246, 92, 198, 255))]:
        d.ellipse([cx - 10, cy - 6, cx + 10, cy + 6], fill=ring)
        d.ellipse([cx - 8, cy - 5, cx + 8, cy + 5], fill=(24, 26, 34, 255))
        d.ellipse([cx - 3, cy - 2, cx + 3, cy + 2], fill=(218, 192, 92, 255))
        d.point((cx, cy), fill=(24, 24, 30, 255))
        d.line([(cx + 6, cy - 4), (cx + 2, cy + 1)], fill=(196, 204, 218, 255))
    # Central mixer panel + faders + laptop screen
    d.polygon([(47, 17), (56, 21), (47, 26), (38, 21)], fill=(62, 68, 84, 255))
    for fx in range(43, 52, 2):
        d.point((fx, 21), fill=(96, 246, 162, 255))
    # Glowing pixel EQ equalizer bars on right front facade
    eq_cols = [(76, 232, 246, 255), (124, 242, 146, 255), (248, 214, 72, 255), (248, 126, 62, 255), (246, 86, 188, 255)]
    eq_h = [6, 10, 8, 12, 7, 11, 5, 9]
    for i, bh in enumerate(eq_h):
        bx = 53 + i * 4
        by_bot = 57 - i * 2
        for k in range(0, bh, 2):
            c = eq_cols[min(len(eq_cols) - 1, k // 2)]
            d.rectangle([bx, by_bot - k - 1, bx + 2, by_bot - k], fill=c)
    # Glowing neon light bar on left front facade
    d.line([(16, 36), (42, 49)], fill=(246, 92, 198, 255), width=2)
    d.line([(16, 40), (42, 53)], fill=(76, 232, 246, 255), width=1)
    im = add_pixel_outline(im, (18, 14, 28, 255))
    im.resize((192, 134), Image.NEAREST).save(os.path.join(base, "club_dj_booth.png"))

    # 3. club_bottle_shelf.png (128x132 -> native 64x66)
    im = Image.new("RGBA", (64, 66), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Isometric wall-mounted wooden backlit bar liquor cabinet
    cab = [(6, 7), (58, 33), (58, 60), (6, 34)]
    dither_fill_poly(im, cab, (36, 24, 52, 255), (26, 18, 40, 255), 0.45)
    # Wood frame border
    d.line([(6, 7), (58, 33), (58, 60), (6, 34), (6, 7)], fill=(96, 62, 52, 255), width=2)
    # 3 backlit shelves with distinct pixel bottles!
    bot_cols = [
        (76, 214, 118, 255), (236, 168, 54, 255), (84, 218, 244, 255),
        (238, 84, 174, 255), (218, 64, 58, 255), (242, 216, 86, 255), (168, 116, 244, 255),
    ]
    for s_idx, y_off in enumerate([16, 27, 38]):
        # Shelf plank + subtle warm neon strip
        d.line([(8, y_off), (56, y_off + 24)], fill=(138, 92, 68, 255), width=2)
        d.line([(8, y_off + 2), (56, y_off + 26)], fill=(198, 96, 232, 255), width=1)
        for bi in range(8):
            bx = 11 + bi * 5 + (s_idx % 2)
            by = y_off + int((bx - 8) * 0.5) - 1
            bc = bot_cols[(bi + s_idx * 3) % len(bot_cols)]
            bh = 6 + ((bi + s_idx) % 2)
            d.rectangle([bx, by - bh, bx + 2, by], fill=bc)
            d.point((bx + 1, by - bh - 1), fill=shade(bc, 1.15))  # bottle neck
            d.point((bx, by - bh + 1), fill=(250, 250, 255, 255))  # crisp glass glint!
    im = add_pixel_outline(im, (22, 16, 30, 255))
    im.resize((128, 132), Image.NEAREST).save(os.path.join(base, "club_bottle_shelf.png"))

    # 4. club_speaker_tower.png (74x138 -> native 37x69)
    im = Image.new("RGBA", (37, 69), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    top_p = [(18, 10), (32, 17), (19, 24), (5, 17)]
    front_p = [(5, 17), (19, 24), (19, 63), (5, 56)]
    side_p = [(19, 24), (32, 17), (32, 56), (19, 63)]
    dither_fill_poly(im, top_p, (68, 66, 84, 255), (54, 52, 68, 255), 0.35)
    dither_fill_poly(im, front_p, (46, 44, 60, 255), (36, 34, 48, 255), 0.5)
    dither_fill_poly(im, side_p, (34, 32, 46, 255), (26, 24, 36, 255), 0.4)
    # Two textured PA woofer cones on front face with glowing pixel accents
    for wy, r, glow_c in [(33, 5, (244, 88, 194, 255)), (49, 6, (76, 230, 246, 255))]:
        cx = 12
        d.ellipse([cx - r, wy - r, cx + r, wy + r], fill=glow_c)
        d.ellipse([cx - r + 1, wy - r + 1, cx + r - 1, wy + r - 1], fill=(28, 28, 38, 255))
        d.ellipse([cx - 2, wy - 2, cx + 2, wy + 2], fill=(82, 86, 104, 255))
        d.point((cx - 1, wy - 1), fill=(182, 190, 212, 255))
    im = add_pixel_outline(im, (18, 16, 26, 255))
    im.resize((74, 138), Image.NEAREST).save(os.path.join(base, "club_speaker_tower.png"))

    # 5. club_bar_stool.png (48x74 -> native 24x37)
    im = Image.new("RGBA", (24, 37), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Chrome base + pole + footrest ring
    d.ellipse([5, 30, 19, 35], fill=(122, 132, 148, 255))
    d.ellipse([7, 31, 17, 34], fill=(198, 208, 224, 255))
    d.line([(12, 14), (12, 32)], fill=(154, 164, 180, 255), width=2)
    d.line([(11, 15), (11, 31)], fill=(224, 232, 244, 255), width=1)
    d.ellipse([7, 23, 17, 27], outline=(188, 198, 214, 255), width=1)
    # Plush magenta padded pixel cushion
    d.ellipse([4, 9, 20, 17], fill=(156, 36, 114, 255))
    d.ellipse([4, 7, 20, 14], fill=(232, 74, 168, 255))
    d.ellipse([7, 8, 15, 11], fill=(252, 148, 212, 255))
    im = add_pixel_outline(im, (28, 18, 34, 255))
    im.resize((48, 74), Image.NEAREST).save(os.path.join(base, "club_bar_stool.png"))

    # 6. club_neon_sign.png (96x66 -> native 48x33)
    im = Image.new("RGBA", (48, 33), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    pts = [(4, 6), (44, 26), (44, 31), (4, 11)]
    dither_fill_poly(im, pts, (32, 22, 54, 255), (22, 14, 40, 255), 0.4)
    # Glowing neon bars & center pink pixel martini / music emblem
    d.line([(7, 10), (41, 27)], fill=(76, 230, 246, 255), width=2)
    d.ellipse([19, 12, 29, 22], fill=(246, 86, 188, 255))
    d.ellipse([21, 14, 27, 20], fill=(255, 176, 228, 255))
    d.line([(23, 15), (23, 19)], fill=(36, 18, 52, 255))
    d.line([(26, 14), (26, 18)], fill=(36, 18, 52, 255))
    im = add_pixel_outline(im, (20, 12, 32, 255))
    im.resize((96, 66), Image.NEAREST).save(os.path.join(base, "club_neon_sign.png"))

    # 7. club_vip_table.png (96x86 -> native 48x43)
    im = Image.new("RGBA", (48, 43), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Pedestal base
    d.polygon([(24, 31), (34, 36), (24, 41), (14, 36)], fill=(48, 44, 68, 255))
    d.rectangle([22, 23, 26, 36], fill=(64, 60, 88, 255))
    d.line([(23, 24), (23, 35)], fill=(124, 134, 168, 255))
    # Illuminated glass tabletop
    top_t = [(24, 10), (42, 19), (24, 28), (6, 19)]
    dither_fill_poly(im, top_t, (62, 168, 198, 255), (46, 132, 164, 255), 0.35)
    d.line(top_t + [top_t[0]], fill=(138, 244, 255, 255))
    # Golden champagne bucket + bottle + two flutes
    d.rectangle([21, 13, 27, 19], fill=(214, 174, 72, 255))
    d.line([(22, 13), (22, 18)], fill=(252, 228, 132, 255))
    d.rectangle([23, 8, 25, 14], fill=(68, 174, 92, 255))
    d.point((24, 7), fill=(248, 212, 86, 255))
    d.line([(16, 16), (16, 20)], fill=(232, 246, 255, 255))
    d.line([(31, 16), (31, 20)], fill=(232, 246, 255, 255))
    im = add_pixel_outline(im, (22, 18, 34, 255))
    im.resize((96, 86), Image.NEAREST).save(os.path.join(base, "club_vip_table.png"))


# ==============================================================================
# STAGE 1C: HAND-CRAFTED 16-BIT PIXEL ART FOR HOSPITAL & GYM WALLS
# ==============================================================================
def build_hospital_and_gym_walls():
    hosp = os.path.join(ROOT, "Assets/Sprites/HospitalInteriorTiles")

    # 1. Three cozy 16-bit ceramic hospital floor tiles (replacing sterile blank white polygons)
    iso_tile_64x40((232, 228, 216, 255), (222, 218, 206, 255), (182, 176, 164, 255), (156, 150, 140, 255),
                   outline=(72, 74, 82, 255), grout=(186, 182, 172, 255), pattern="hospital_tile", seed=31).save(os.path.join(hosp, "hospital_floor_lobby.png"))
    iso_tile_64x40((196, 226, 218, 255), (182, 214, 206, 255), (138, 170, 164, 255), (114, 146, 140, 255),
                   outline=(56, 74, 76, 255), grout=(148, 182, 176, 255), pattern="hospital_tile", seed=32).save(os.path.join(hosp, "hospital_floor_mint.png"))
    iso_tile_64x40((234, 240, 244, 255), (220, 228, 234, 255), (172, 184, 194, 255), (146, 158, 168, 255),
                   outline=(66, 76, 86, 255), grout=(182, 194, 204, 255), pattern="hospital_tile", seed=33).save(os.path.join(hosp, "hospital_floor_white.png"))

    # 2. hospital_curtain_screen.png (132x136 -> native 66x68)
    im = Image.new("RGBA", (66, 68), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 3-panel folding medical privacy screen with shaded draped pixel folds
    panels = [
        ([(8, 14), (24, 22), (24, 58), (8, 50)],   (166, 212, 206, 255), (136, 186, 180, 255)),
        ([(24, 22), (42, 13), (42, 49), (24, 58)], (188, 226, 220, 255), (154, 198, 192, 255)),
        ([(42, 13), (58, 21), (58, 57), (42, 49)], (152, 198, 192, 255), (122, 170, 164, 255)),
    ]
    for pts, ca, cb in panels:
        dither_fill_poly(im, pts, ca, cb, 0.35)
        # Vertical pixel curtain pleats
        x0, x1 = pts[0][0], pts[1][0]
        for px_c in range(x0 + 3, x1 - 1, 4):
            t = (px_c - x0) / max(1, x1 - x0)
            ya = int(pts[0][1] + t * (pts[1][1] - pts[0][1])) + 2
            yb = int(pts[3][1] + t * (pts[2][1] - pts[3][1])) - 2
            d.line([(px_c, ya), (px_c, yb)], fill=shade(cb, 0.84))
            d.line([(px_c + 1, ya), (px_c + 1, yb)], fill=shade(ca, 1.07))
        # Metal frame + legs
        d.line(pts + [pts[0]], fill=(108, 126, 136, 255))
        d.line([(pts[3][0], pts[3][1]), (pts[3][0], pts[3][1] + 5)], fill=(92, 108, 118, 255), width=2)
        d.line([(pts[2][0], pts[2][1]), (pts[2][0], pts[2][1] + 5)], fill=(92, 108, 118, 255), width=2)
    # Center red-cross medical crest
    d.ellipse([29, 25, 37, 33], fill=(242, 246, 248, 255), outline=(92, 118, 126, 255))
    d.line([(33, 27), (33, 31)], fill=(214, 52, 56, 255), width=2)
    d.line([(31, 29), (35, 29)], fill=(214, 52, 56, 255), width=2)
    im = add_pixel_outline(im, (38, 52, 58, 255))
    im.resize((132, 136), Image.NEAREST).save(os.path.join(hosp, "hospital_curtain_screen.png"))

    # 3. hospital_cross_sign.png (72x88 -> native 36x44)
    im = Image.new("RGBA", (36, 44), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Main white pixel first-aid cabinet + separated secondary box with clear 3D depth
    for pts, side_p, top_p, c_cx, c_cy, cr in [
        ([(3, 6), (18, 13), (18, 29), (3, 22)], [(18, 13), (21, 11), (21, 27), (18, 29)], [(3, 6), (6, 4), (21, 11), (18, 13)], 10, 17, 4),
        ([(21, 21), (32, 27), (32, 40), (21, 34)], [(32, 27), (34, 26), (34, 39), (32, 40)], [(21, 21), (23, 20), (34, 26), (32, 27)], 26, 30, 3),
    ]:
        dither_fill_poly(im, pts, (236, 240, 246, 255), (216, 224, 232, 255), 0.35)
        d.polygon(side_p, fill=(142, 156, 170, 255))
        d.polygon(top_p, fill=(248, 252, 255, 255))
        d.line(pts + [pts[0]], fill=(68, 78, 92, 255))
        d.rectangle([c_cx - 1, c_cy - cr, c_cx + 1, c_cy + cr], fill=(214, 48, 52, 255))
        d.rectangle([c_cx - cr, c_cy - 1, c_cx + cr, c_cy + 1], fill=(214, 48, 52, 255))
    im = add_pixel_outline(im, (42, 50, 62, 255))
    im.resize((72, 88), Image.NEAREST).save(os.path.join(hosp, "hospital_cross_sign.png"))

    # 4. Gym vector walls in BOTH Assets/Sprites/GymInteriorTiles & Assets/Resources/GymInterior
    for gdir in ["Assets/Sprites/GymInteriorTiles", "Assets/Resources/GymInterior"]:
        p_ac_se = os.path.join(ROOT, gdir, "gym_wall_ac_se.png")
        p_ac_sw = os.path.join(ROOT, gdir, "gym_wall_ac_sw.png")
        p_mir   = os.path.join(ROOT, gdir, "gym_wall_mirror_sw.png")
        if os.path.exists(p_ac_se):
            draw_pixel_wall_panel(p_ac_se, "ac", "se").save(p_ac_se)
        if os.path.exists(p_ac_sw):
            draw_pixel_wall_panel(p_ac_sw, "ac", "sw").save(p_ac_sw)
        if os.path.exists(p_mir):
            draw_pixel_wall_panel(p_mir, "mirror", "sw").save(p_mir)


# ==============================================================================
# STAGE 2: TRUE 16-BIT PIXEL ART CONVERTER (COHESIVE ACROSS ALL 10 MODERN DIRS)
# ==============================================================================
def pixelize_sprite(im: Image.Image, block: int = 2, n_colors: int = 28, dither_strength: float = 5.5,
                    preserve_outlines: bool = True, outline_lum_thresh: float = 82.0,
                    outline_contrast_thresh: float = 38.0, outline_blend: float = 0.64) -> Image.Image:
    im = im.convert("RGBA")
    W, H = im.size
    if block <= 1:
        nw, nh = W, H
    else:
        nw = max(16, int(round(W / block)))
        nh = max(16, int(round(H / block)))

    # 1. Clean binary alpha mask at native pixel grid
    alpha_full = im.split()[3]
    alpha_small = alpha_full.resize((nw, nh), Image.BILINEAR) if block > 1 else alpha_full
    a_px = alpha_small.load()
    mask_bin = Image.new("L", (nw, nh), 0)
    m_px = mask_bin.load()
    for y in range(nh):
        for x in range(nw):
            m_px[x, y] = 255 if a_px[x, y] >= 112 else 0

    # 2. Edge-dilated RGB downsample (prevents black transparent-edge bleeding!)
    if block > 1:
        src_p = im.load()
        filled = im.copy()
        fp = filled.load()
        for y in range(H):
            for x in range(W):
                if src_p[x, y][3] < 96:
                    found = None
                    for dy in (-1, 1, 0, -2, 2):
                        for dx in (-1, 1, 0, -2, 2):
                            nx, ny = x + dx, y + dy
                            if 0 <= nx < W and 0 <= ny < H and src_p[nx, ny][3] >= 128:
                                found = src_p[nx, ny]
                                break
                        if found:
                            break
                    if found:
                        fp[x, y] = (found[0], found[1], found[2], 255)
        rgb_clean = filled.convert("RGB")
        rgb_clean = ImageEnhance.Color(rgb_clean).enhance(1.10)
        rgb_clean = ImageEnhance.Contrast(rgb_clean).enhance(1.06)
        small_rgb = rgb_clean.resize((nw, nh), Image.BOX)
    else:
        rgb_clean = ImageEnhance.Color(im.convert("RGB")).enhance(1.07)
        rgb_clean = ImageEnhance.Contrast(rgb_clean).enhance(1.04)
        small_rgb = rgb_clean.copy()

    # 3. Preserve crisp 16-bit dark outlines / wood-plank seams across 2x downsample
    if preserve_outlines and block > 1:
        s_full = im.load()
        sr_px = small_rgb.load()
        for y in range(nh):
            fy0 = int(y * H / nh)
            fy1 = max(fy0 + 1, int((y + 1) * H / nh))
            for x in range(nw):
                if m_px[x, y] == 0:
                    continue
                fx0 = int(x * W / nw)
                fx1 = max(fx0 + 1, int((x + 1) * W / nw))
                darkest = None
                dark_l = 999.0
                bright_l = 0.0
                for fy in range(fy0, min(H, fy1)):
                    for fx in range(fx0, min(W, fx1)):
                        r, g, b, a = s_full[fx, fy]
                        if a < 128:
                            continue
                        lum = 0.299 * r + 0.587 * g + 0.114 * b
                        if lum < dark_l:
                            dark_l = lum
                            darkest = (r, g, b)
                        if lum > bright_l:
                            bright_l = lum
                if darkest is not None and dark_l < outline_lum_thresh and (bright_l - dark_l) > outline_contrast_thresh:
                    cr, cg, cb = sr_px[x, y]
                    sr_px[x, y] = (
                        int(cr * (1.0 - outline_blend) + darkest[0] * outline_blend),
                        int(cg * (1.0 - outline_blend) + darkest[1] * outline_blend),
                        int(cb * (1.0 - outline_blend) + darkest[2] * outline_blend),
                    )

    # 4. Cohesive per-sprite pixel palette built strictly from opaque pixels
    sr_px = small_rgb.load()
    opaque_pixels = []
    for y in range(nh):
        for x in range(nw):
            if m_px[x, y] == 255:
                opaque_pixels.append(sr_px[x, y])
    if not opaque_pixels:
        return Image.new("RGBA", (W, H), (0, 0, 0, 0))

    strip_w = min(256, len(opaque_pixels))
    strip_h = (len(opaque_pixels) + strip_w - 1) // strip_w
    strip = Image.new("RGB", (strip_w, strip_h), opaque_pixels[0])
    sp = strip.load()
    for idx, col in enumerate(opaque_pixels):
        sp[idx % strip_w, idx // strip_w] = col

    pal_img = strip.quantize(colors=n_colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    raw_pal = pal_img.getpalette()[:n_colors * 3]
    palette = [(raw_pal[i], raw_pal[i + 1], raw_pal[i + 2]) for i in range(0, len(raw_pal), 3)]

    # 5. Map pixels to palette with gentle 2x2 Bayer ordered dithering
    out_small = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    op = out_small.load()
    for y in range(nh):
        by = BAYER2[y & 1]
        for x in range(nw):
            if m_px[x, y] == 0:
                continue
            r, g, b = sr_px[x, y]
            if dither_strength > 0:
                dv = by[x & 1] * dither_strength
                r = max(0, min(255, int(r + dv)))
                g = max(0, min(255, int(g + dv)))
                b = max(0, min(255, int(b + dv)))
            best = palette[0]
            best_dist = 10**9
            for pr, pg, pb in palette:
                dr, dg, db = r - pr, g - pg, b - pb
                dist = 2 * dr * dr + 4 * dg * dg + 3 * db * db
                if dist < best_dist:
                    best_dist = dist
                    best = (pr, pg, pb)
            op[x, y] = (best[0], best[1], best[2], 255)

    return out_small.resize((W, H), Image.NEAREST) if block > 1 else out_small


# Exact set of hand-crafted native 16-bit files created in Stage 1 (skip re-pixelizing them!)
HANDCRAFTED_REL = {
    "Assets/Sprites/BikeShopTiles/bikeshop_floor_bay.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_floor_concrete.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_floor_warning.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_compressor.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_oil_drums.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_tool_chest.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_tire_stack.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_sign_wrench.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_workbench.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_lift_cruiser.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_lift_scooter.png",
    "Assets/Sprites/BikeShopTiles/bikeshop_shutter_door_se.png",
    "Assets/Resources/BikeShop/bikeshop_shutter_door_se.png",
    "Assets/Resources/BikeShop/bikeshop_wall_ac_se.png",
    "Assets/Resources/BikeShop/bikeshop_wall_ac_sw.png",
    "Assets/Sprites/NightclubTiles/club_floor_dark.png",
    "Assets/Sprites/NightclubTiles/club_floor_pink.png",
    "Assets/Sprites/NightclubTiles/club_floor_cyan.png",
    "Assets/Sprites/NightclubTiles/club_floor_vip.png",
    "Assets/Sprites/NightclubTiles/club_dj_booth.png",
    "Assets/Sprites/NightclubTiles/club_bottle_shelf.png",
    "Assets/Sprites/NightclubTiles/club_speaker_tower.png",
    "Assets/Sprites/NightclubTiles/club_bar_stool.png",
    "Assets/Sprites/NightclubTiles/club_neon_sign.png",
    "Assets/Sprites/NightclubTiles/club_vip_table.png",
    "Assets/Sprites/HospitalInteriorTiles/hospital_floor_lobby.png",
    "Assets/Sprites/HospitalInteriorTiles/hospital_floor_mint.png",
    "Assets/Sprites/HospitalInteriorTiles/hospital_floor_white.png",
    "Assets/Sprites/HospitalInteriorTiles/hospital_curtain_screen.png",
    "Assets/Sprites/HospitalInteriorTiles/hospital_cross_sign.png",
    "Assets/Sprites/GymInteriorTiles/gym_wall_ac_se.png",
    "Assets/Sprites/GymInteriorTiles/gym_wall_ac_sw.png",
    "Assets/Sprites/GymInteriorTiles/gym_wall_mirror_sw.png",
    "Assets/Resources/GymInterior/gym_wall_ac_se.png",
    "Assets/Resources/GymInterior/gym_wall_ac_sw.png",
    "Assets/Resources/GymInterior/gym_wall_mirror_sw.png",
}


def set_meta_point_filter(png_path):
    meta = png_path + ".meta"
    if not os.path.exists(meta):
        return False
    txt = open(meta, "r", encoding="utf-8").read()
    new_txt = re.sub(r'(filterMode:\s*)\d+', r'\g<1>0', txt)
    if new_txt != txt:
        open(meta, "w", encoding="utf-8").write(new_txt)
        return True
    return False


def is_floor_tile(name, size):
    low = name.lower()
    return size == (128, 80) or any(k in low for k in [
        "floor_", "asphalt", "sidewalk", "crosswalk", "lane_dash",
        "city_grass", "park_path", "roof_concrete", "roof_terracotta",
    ])


def main():
    print("Stage 1: Hand-crafting 16-bit Pixel Art for BikeShop, Nightclub, Hospital & Gym walls...")
    build_bikeshop_sprites()
    build_nightclub_sprites()
    build_hospital_and_gym_walls()
    print(f"  Hand-crafted {len(HANDCRAFTED_REL)} native 16-bit pixel art sprites.")

    print("Stage 2: Unifying all remaining modern sprites to crisp 16-bit Pixel Art & Point filtering...")
    total_pix = 0
    total_meta = 0
    for rel_dir in MODERN_DIRS:
        abs_dir = os.path.join(ROOT, rel_dir)
        if not os.path.isdir(abs_dir):
            continue
        for fp in sorted(glob.glob(os.path.join(abs_dir, "*.png"))):
            bn = os.path.basename(fp)
            if bn in SKIP_FILES:
                continue
            rel = os.path.relpath(fp, ROOT)
            if rel not in HANDCRAFTED_REL:
                im = Image.open(fp).convert("RGBA")
                w, h = im.size
                if is_floor_tile(bn, (w, h)):
                    # Crisp 2x2 isometric floor tile with preserved plank/grout seams
                    out = pixelize_sprite(
                        im, block=2, n_colors=20, dither_strength=7.0,
                        preserve_outlines=True, outline_lum_thresh=138.0,
                        outline_contrast_thresh=24.0, outline_blend=0.52,
                    )
                elif max(w, h) < 76 or min(w, h) <= 50:
                    # Tiny already-pixel props (stools, clocks, fire boxes, cams): keep native grid!
                    out = pixelize_sprite(
                        im, block=1, n_colors=26, dither_strength=3.0,
                        preserve_outlines=False,
                    )
                elif "bldg_" in bn or max(w, h) >= 195:
                    # Street buildings & large landmarks: rich 32-color 16-bit pixel art
                    out = pixelize_sprite(
                        im, block=2, n_colors=34, dither_strength=5.5,
                        preserve_outlines=True, outline_lum_thresh=84.0,
                        outline_contrast_thresh=36.0, outline_blend=0.64,
                    )
                else:
                    # Furniture, machines, counters, walls, doors, flora
                    out = pixelize_sprite(
                        im, block=2, n_colors=28, dither_strength=5.0,
                        preserve_outlines=True, outline_lum_thresh=86.0,
                        outline_contrast_thresh=34.0, outline_blend=0.62,
                    )
                out.save(fp, "PNG", optimize=True)
                total_pix += 1
            if set_meta_point_filter(fp):
                total_meta += 1

    print(f"DONE! Hand-crafted={len(HANDCRAFTED_REL)}, Pixelized={total_pix}, Total modern sprites={len(HANDCRAFTED_REL) + total_pix}, Metas set to Point filter={total_meta}")


if __name__ == "__main__":
    main()
