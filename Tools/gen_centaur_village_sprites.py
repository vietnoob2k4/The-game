"""Generate cohesive 2:1 isometric sprites for Fantasia Centaur Village ("Làng Nhân Mã")
and copy the existing Centaur walk/attack sheets into Assets/Resources/FantasiaCentaur/.
"""
import math
import os
import random
import shutil
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "FantasiaCentaur")
AMAZON = os.path.join(ROOT, "Assets", "Sprites", "FantasiaAmazon")
SCRATCH = "/home/pc/.gemini/antigravity/brain/18374658-a815-477c-8b8d-9c8d8e902821/scratch"
os.makedirs(OUT, exist_ok=True)
os.makedirs(SCRATCH, exist_ok=True)


def iso_diamond(draw, cx, cy, hw, hh, fill, outline=None):
    pts = [(cx, cy - hh), (cx + hw, cy), (cx, cy + hh), (cx - hw, cy)]
    draw.polygon(pts, fill=fill, outline=outline)


def make_grass_tile(filename, base_rgb, tuft_rgb, flower_rgb, seed):
    rng = random.Random(seed)
    w, h = 128, 64
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    iso_diamond(d, 64, 32, 64, 32, (*base_rgb, 255))
    # Subtle sunlit grass speckles inside diamond
    px = im.load()
    for y in range(h):
        for x in range(w):
            if px[x, y][3] == 0:
                continue
            dx = abs(x - 64) / 64.0
            dy = abs(y - 32) / 32.0
            edge = dx + dy
            n = rng.randint(-7, 7)
            if edge > 0.90:
                n -= 8
            r = max(0, min(255, base_rgb[0] + n))
            g = max(0, min(255, base_rgb[1] + n))
            b = max(0, min(255, base_rgb[2] + n))
            px[x, y] = (r, g, b, 255)
    # Grass tufts
    for _ in range(16):
        gx = rng.randint(24, 104)
        gy = rng.randint(14, 50)
        if abs(gx - 64) / 64.0 + abs(gy - 32) / 32.0 < 0.78:
            d.line((gx, gy, gx - 2, gy - 4), fill=(*tuft_rgb, 220), width=1)
            d.line((gx, gy, gx + 2, gy - 3), fill=(*tuft_rgb, 220), width=1)
    if flower_rgb:
        for _ in range(3):
            fx = rng.randint(30, 98)
            fy = rng.randint(18, 46)
            if abs(fx - 64) / 64.0 + abs(fy - 32) / 32.0 < 0.72:
                d.ellipse((fx - 1, fy - 1, fx + 1, fy + 1), fill=(*flower_rgb, 240))
    im.save(os.path.join(OUT, filename))


def make_path_tile(filename, base_rgb, pebble_rgb, seed):
    rng = random.Random(seed)
    w, h = 128, 64
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    iso_diamond(d, 64, 32, 64, 32, (*base_rgb, 255))
    px = im.load()
    for y in range(h):
        for x in range(w):
            if px[x, y][3] == 0:
                continue
            n = rng.randint(-9, 9)
            px[x, y] = (
                max(0, min(255, base_rgb[0] + n)),
                max(0, min(255, base_rgb[1] + n)),
                max(0, min(255, base_rgb[2] + n)),
                255,
            )
    for _ in range(20):
        tx = rng.randint(24, 104)
        ty = rng.randint(14, 50)
        if abs(tx - 64) / 64.0 + abs(ty - 32) / 32.0 < 0.78:
            d.ellipse((tx - 2, ty - 1, tx + 2, ty + 1), fill=(*pebble_rgb, 220))
    im.save(os.path.join(OUT, filename))


def make_plaza_tile(filename):
    w, h = 128, 64
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    iso_diamond(d, 64, 32, 64, 32, (206, 178, 134, 255), outline=(142, 114, 78, 255))
    iso_diamond(d, 64, 32, 54, 27, (218, 192, 148, 255), outline=(168, 138, 96, 255))
    # Subtle warm sun-tile inner cross
    d.line((64, 8, 64, 56), fill=(176, 146, 102, 120), width=1)
    d.line((16, 32, 112, 32), fill=(176, 146, 102, 120), width=1)
    iso_diamond(d, 64, 32, 16, 8, (186, 122, 68, 140), outline=(142, 92, 48, 180))
    im.save(os.path.join(OUT, filename))


def make_yurt(filename, is_chief=False):
    w, h = (320, 296) if is_chief else (256, 240)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w // 2
    base_y = h - (62 if is_chief else 48)
    rx = int(w * 0.35)
    ry = int(rx * 0.40)
    wall_h = 68 if is_chief else 54

    # Ground soft shadow
    d.ellipse((cx - rx - 14, base_y - ry - 4, cx + rx + 14, base_y + ry + 14), fill=(26, 28, 20, 95))

    # Stone foundation skirt
    d.ellipse((cx - rx - 3, base_y - ry + 6, cx + rx + 3, base_y + ry + 6), fill=(138, 122, 96, 255), outline=(72, 58, 42, 255), width=2)

    # Timber & warm cream wall cylinder
    wall_col = (224, 198, 152, 255) if not is_chief else (238, 212, 162, 255)
    wall_sh = (186, 158, 114, 255) if not is_chief else (196, 168, 122, 255)
    trim_col = (158, 52, 42, 255) if not is_chief else (178, 42, 36, 255)
    gold_col = (232, 186, 78, 255)
    d.ellipse((cx - rx, base_y - ry, cx + rx, base_y + ry), fill=wall_col, outline=(86, 62, 38, 255), width=2)
    d.rectangle((cx - rx, base_y - wall_h, cx + rx, base_y), fill=wall_col)
    # Soft left-side shading along wall curve
    d.rectangle((cx - rx, base_y - wall_h, cx - rx + 24, base_y), fill=wall_sh)
    # Outline left/right wall sides cleanly
    d.line((cx - rx, base_y - wall_h, cx - rx, base_y), fill=(86, 62, 38, 255), width=2)
    d.line((cx + rx, base_y - wall_h, cx + rx, base_y), fill=(86, 62, 38, 255), width=2)
    # Painted crimson tribal band around mid-wall
    d.rectangle((cx - rx + 2, base_y - wall_h + 10, cx + rx - 2, base_y - wall_h + 22), fill=trim_col)
    step = 18
    for x in range(cx - rx + 6, cx + rx - step, step):
        y0 = base_y - wall_h + 20
        d.line((x, y0, x + step // 2, y0 - 8, x + step, y0), fill=gold_col, width=2)

    # Vertical cedar wall poles
    for frac in (-0.95, -0.60, -0.25, 0.25, 0.60, 0.95):
        px = int(cx + frac * rx)
        d.line((px, base_y - wall_h, px, base_y + int(math.sqrt(max(0, 1 - frac * frac)) * ry * 0.92)), fill=(108, 70, 38, 255), width=4)

    # Carved arched doorway with warm interior glow
    dw = 38 if is_chief else 28
    dh = 48 if is_chief else 38
    dy = base_y + ry - 8
    d.rectangle((cx - dw // 2 - 5, dy - dh - 4, cx + dw // 2 + 5, dy), fill=(96, 58, 30, 255), outline=(56, 34, 18, 255), width=2)
    d.rounded_rectangle((cx - dw // 2, dy - dh, cx + dw // 2, dy), radius=10, fill=(46, 26, 16, 255))
    d.rounded_rectangle((cx - dw // 2 + 4, dy - dh + 6, cx + dw // 2 - 4, dy - 2), radius=8, fill=(214, 134, 58, 190))
    for side in (-1, 1):
        bx = cx + side * (dw // 2 + 18)
        d.polygon([(bx - 6, base_y - wall_h + 22), (bx + 6, base_y - wall_h + 22), (bx + 6, base_y + 4), (bx, base_y + 12), (bx - 6, base_y + 4)], fill=trim_col, outline=gold_col)

    # Conical thatched / woven steppe roof with clean clipped shading wedges
    roof_top_y = base_y - wall_h - (88 if is_chief else 74)
    roof_bot_y = base_y - wall_h + 8
    roof_rx = rx + 20
    roof_ry = ry + 8
    roof_base = (146, 98, 48, 255) if not is_chief else (164, 72, 42, 255)
    roof_hi = (192, 138, 68, 255) if not is_chief else (202, 108, 56, 255)
    roof_sh = (104, 66, 34, 255) if not is_chief else (112, 42, 28, 255)

    # Build crisp cone mask on separate layer so shading wedges never poke out of the rim ellipse
    rim = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rim)
    rd.ellipse((cx - roof_rx, roof_bot_y - roof_ry, cx + roof_rx, roof_bot_y + roof_ry), fill=roof_base, outline=(58, 34, 18, 255), width=2)
    rd.polygon([(cx - roof_rx, roof_bot_y), (cx, roof_top_y), (cx + roof_rx, roof_bot_y)], fill=roof_base)
    # Right sunlit wedge & left shadow wedge clipped neatly to exact rim angles
    rd.polygon([(cx, roof_top_y), (cx + int(roof_rx * 0.22), roof_bot_y + int(roof_ry * 0.94)), (cx + int(roof_rx * 0.86), roof_bot_y + int(roof_ry * 0.42))], fill=roof_hi)
    rd.polygon([(cx, roof_top_y), (cx - int(roof_rx * 0.86), roof_bot_y + int(roof_ry * 0.42)), (cx - int(roof_rx * 0.30), roof_bot_y + int(roof_ry * 0.92))], fill=roof_sh)
    # Radial thatch ribs
    for frac in (-0.82, -0.56, -0.28, 0.0, 0.28, 0.56, 0.82):
        ex = int(cx + frac * roof_rx)
        ey = int(roof_bot_y + math.sqrt(max(0, 1 - frac * frac)) * roof_ry * 0.94)
        rd.line((cx, roof_top_y + 4, ex, ey), fill=(76, 48, 24, 185), width=2)
    # Outer rim border arc
    rd.arc((cx - roof_rx, roof_bot_y - roof_ry, cx + roof_rx, roof_bot_y + roof_ry), 0, 180, fill=(58, 34, 18, 255), width=3)
    # Decorative crimson-gold ring near apex
    rd.ellipse((cx - 28, roof_top_y + 20, cx + 28, roof_top_y + 34), fill=trim_col, outline=gold_col, width=2)
    im.alpha_composite(rim)

    # Smoke ring & gilded horse-mane finial at peak
    d.ellipse((cx - 14, roof_top_y - 4, cx + 14, roof_top_y + 10), fill=(92, 62, 34, 255), outline=gold_col, width=2)
    d.line((cx, roof_top_y - 2, cx, roof_top_y - (32 if is_chief else 22)), fill=gold_col, width=4)
    if is_chief:
        d.arc((cx - 18, roof_top_y - 40, cx + 18, roof_top_y - 8), 130, 50, fill=gold_col, width=5)
        d.ellipse((cx - 6, roof_top_y - 36, cx + 6, roof_top_y - 24), fill=(248, 214, 108, 255), outline=(120, 74, 24, 255), width=2)
    else:
        d.ellipse((cx - 6, roof_top_y - 26, cx + 6, roof_top_y - 14), fill=gold_col, outline=(112, 70, 26, 255), width=2)

    if is_chief:
        for side in (-1, 1):
            fx = cx + side * (roof_rx - 14)
            fy = roof_bot_y + 2
            d.polygon([(fx - 5, fy), (fx + 5, fy), (fx + 2, fy + 24), (fx - 2, fy + 24)], fill=(62, 186, 178, 255), outline=(36, 98, 96, 255))

    im.save(os.path.join(OUT, filename))


def make_tribal_gate(filename):
    w, h = 256, 224
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Shadow
    d.ellipse((24, h - 46, w - 24, h - 8), fill=(24, 26, 18, 90))
    wood = (128, 82, 44, 255)
    wood_d = (86, 52, 26, 255)
    wood_l = (164, 112, 62, 255)
    stone = (146, 134, 114, 255)
    crimson = (172, 44, 38, 255)
    gold = (232, 188, 78, 255)
    turq = (64, 192, 180, 255)

    # Isometric slight tilt: left pillar slightly higher than right pillar (matches SW-facing gate)
    lx, ly = 56, h - 38
    rx, ry = 200, h - 22

    # Stone plinth bases
    for px, py in ((lx, ly), (rx, ry)):
        d.rounded_rectangle((px - 26, py - 24, px + 26, py + 12), radius=6, fill=stone, outline=(68, 58, 46, 255), width=2)
        # Main carved log pillar
        d.rectangle((px - 14, py - 150, px + 14, py - 14), fill=wood, outline=wood_d, width=2)
        d.rectangle((px + 2, py - 148, px + 12, py - 16), fill=wood_l)
        # Leather lashings & turquoise bands
        for by in (py - 46, py - 96, py - 134):
            d.rectangle((px - 16, by, px + 16, by + 8), fill=crimson, outline=gold, width=1)
        # Bronze spearhead finial on pillar top
        d.polygon([(px, py - 178), (px - 10, py - 150), (px + 10, py - 150)], fill=gold, outline=(112, 74, 26, 255))
        # Hanging vertical banners
        d.polygon([(px - 10, py - 122), (px + 10, py - 122), (px + 10, py - 68), (px, py - 56), (px - 10, py - 68)], fill=crimson, outline=gold, width=2)
        d.ellipse((px - 5, py - 104, px + 5, py - 94), fill=turq)

    # Double heavy timber crossbeams arching across the wide central opening
    d.polygon([(lx - 26, ly - 128), (rx + 26, ry - 128), (rx + 26, ry - 108), (lx - 26, ly - 108)], fill=wood, outline=wood_d, width=2)
    d.polygon([(lx - 34, ly - 152), (rx + 34, ry - 152), (rx + 34, ry - 134), (lx - 34, ly - 134)], fill=wood_l, outline=wood_d, width=2)

    # Center golden horseshoe & sun crest plaque
    mx = (lx + rx) // 2
    my = (ly + ry) // 2 - 132
    d.ellipse((mx - 28, my - 26, mx + 28, my + 24), fill=crimson, outline=gold, width=4)
    d.arc((mx - 15, my - 14, mx + 15, my + 16), 130, 50, fill=gold, width=6)
    d.ellipse((mx - 5, my - 6, mx + 5, my + 4), fill=turq)
    # Feather pennants hanging under crossbeam
    for i in range(-2, 3):
        fx = mx + i * 24
        if i == 0:
            continue
        fy = my + 18 + int((i + 2) * 2)
        col = turq if i % 2 == 0 else gold
        d.polygon([(fx - 5, fy), (fx + 5, fy), (fx, fy + 22)], fill=col, outline=(52, 36, 20, 255))

    im.save(os.path.join(OUT, filename))


def make_totem(filename):
    w, h = 128, 220
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w // 2
    d.ellipse((cx - 24, h - 32, cx + 24, h - 10), fill=(26, 28, 20, 90))
    d.rounded_rectangle((cx - 16, 48, cx + 16, h - 18), radius=6, fill=(134, 88, 48, 255), outline=(66, 40, 20, 255), width=2)
    # Painted tribal rings
    for y, col in ((74, (176, 48, 40, 255)), (106, (62, 186, 178, 255)), (138, (232, 184, 72, 255)), (170, (176, 48, 40, 255))):
        d.rectangle((cx - 16, y, cx + 16, y + 12), fill=col)
    # Carved wing/antler arms
    d.polygon([(cx - 16, 86), (cx - 46, 66), (cx - 40, 96), (cx - 16, 102)], fill=(154, 102, 54, 255), outline=(66, 40, 20, 255))
    d.polygon([(cx + 16, 86), (cx + 46, 66), (cx + 40, 96), (cx + 16, 102)], fill=(154, 102, 54, 255), outline=(66, 40, 20, 255))
    # Sun-horse crest on top
    d.ellipse((cx - 20, 22, cx + 20, 58), fill=(232, 184, 72, 255), outline=(92, 58, 24, 255), width=2)
    d.ellipse((cx - 10, 32, cx + 10, 48), fill=(62, 186, 178, 255))
    # Hanging feathers
    for x in (cx - 42, cx + 42):
        d.polygon([(x - 4, 92), (x + 4, 92), (x, 126)], fill=(62, 186, 178, 255), outline=(32, 88, 84, 255))
    im.save(os.path.join(OUT, filename))


def make_campfire(filename):
    w, h = 128, 110
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = 64, 78
    # Warm glow halo
    for r, a in ((46, 42), (34, 65), (24, 88)):
        d.ellipse((cx - r, cy - int(r * 0.52), cx + r, cy + int(r * 0.52)), fill=(255, 168, 52, a))
    # Ring of stones
    for i in range(10):
        ang = i * math.pi * 2 / 10
        sx = int(cx + math.cos(ang) * 32)
        sy = int(cy + math.sin(ang) * 16)
        d.ellipse((sx - 8, sy - 6, sx + 8, sy + 6), fill=(128, 122, 114, 255), outline=(58, 54, 48, 255))
    # Crossed logs
    d.line((cx - 22, cy - 6, cx + 22, cy + 8), fill=(96, 58, 28, 255), width=8)
    d.line((cx - 22, cy + 8, cx + 22, cy - 6), fill=(116, 72, 34, 255), width=8)
    # Roaring layered flame
    d.polygon([(cx - 18, cy), (cx - 10, cy - 34), (cx, cy - 52), (cx + 12, cy - 30), (cx + 18, cy)], fill=(238, 92, 26, 255))
    d.polygon([(cx - 11, cy), (cx - 5, cy - 26), (cx + 2, cy - 38), (cx + 10, cy - 18), (cx + 11, cy)], fill=(255, 186, 44, 255))
    d.polygon([(cx - 6, cy), (cx, cy - 22), (cx + 6, cy)], fill=(255, 246, 178, 255))
    im.save(os.path.join(OUT, filename))


def make_trough(filename):
    w, h = 140, 90
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((18, 52, 122, 82), fill=(24, 26, 18, 85))
    # Wooden trough box
    d.polygon([(22, 54), (70, 74), (118, 54), (118, 36), (70, 56), (22, 36)], fill=(122, 78, 42, 255), outline=(62, 38, 18, 255))
    d.polygon([(22, 36), (70, 16), (118, 36), (70, 56)], fill=(154, 102, 54, 255), outline=(62, 38, 18, 255))
    # Clear blue drinking water inside
    d.polygon([(34, 36), (70, 22), (106, 36), (70, 50)], fill=(72, 168, 206, 255))
    d.line((48, 36, 86, 32), fill=(184, 236, 252, 220), width=2)
    im.save(os.path.join(OUT, filename))


def make_palisade(filename):
    w, h = 140, 112
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((12, h - 30, w - 12, h - 6), fill=(24, 26, 18, 70))
    for i in range(6):
        px = 20 + i * 19
        py = h - 18 - i * 2
        top_y = 26 + (i % 2) * 6
        d.polygon([(px - 7, py), (px - 7, top_y + 12), (px, top_y), (px + 7, top_y + 12), (px + 7, py)],
                  fill=(132 - (i % 2) * 14, 86 - (i % 2) * 8, 46, 255), outline=(62, 38, 20, 255))
    # Horizontal binding rail & leather ties
    d.line((14, 62, 126, 52), fill=(102, 64, 32, 255), width=8)
    d.line((14, 84, 126, 74), fill=(102, 64, 32, 255), width=8)
    im.save(os.path.join(OUT, filename))


def make_brazier(filename):
    w, h = 96, 128
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = 48
    d.ellipse((cx - 22, h - 28, cx + 22, h - 8), fill=(26, 28, 20, 90))
    # Tripod legs
    d.line((cx, 66, cx - 18, h - 16), fill=(92, 62, 34, 255), width=5)
    d.line((cx, 66, cx + 18, h - 16), fill=(92, 62, 34, 255), width=5)
    d.line((cx, 66, cx, h - 14), fill=(72, 48, 26, 255), width=5)
    # Bronze bowl
    d.ellipse((cx - 20, 50, cx + 20, 74), fill=(168, 118, 48, 255), outline=(76, 48, 22, 255), width=2)
    # Flame
    d.ellipse((cx - 28, 22, cx + 28, 66), fill=(255, 160, 42, 72))
    d.polygon([(cx - 12, 58), (cx - 6, 30), (cx, 18), (cx + 8, 32), (cx + 12, 58)], fill=(238, 92, 26, 255))
    d.polygon([(cx - 7, 58), (cx, 28), (cx + 7, 58)], fill=(255, 220, 96, 255))
    im.save(os.path.join(OUT, filename))


def make_stall(filename):
    w, h = 180, 152
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((16, h - 42, w - 16, h - 10), fill=(24, 26, 18, 85))
    # Counter base
    d.rectangle((34, 86, 146, 128), fill=(138, 90, 48, 255), outline=(66, 40, 20, 255), width=2)
    d.rectangle((30, 82, 150, 92), fill=(168, 116, 62, 255), outline=(66, 40, 20, 255), width=2)
    # Goods on counter: grain sack, apples, potions
    d.ellipse((46, 68, 72, 86), fill=(214, 184, 124, 255), outline=(104, 82, 46, 255))
    for ax, ay in ((86, 76), (96, 78), (91, 70)):
        d.ellipse((ax - 5, ay - 5, ax + 5, ay + 5), fill=(218, 62, 52, 255))
    for px, col in ((116, (226, 64, 72, 255)), (128, (64, 186, 220, 255))):
        d.ellipse((px - 5, 70, px + 5, 84), fill=col, outline=(40, 32, 36, 255))
    # Support poles
    d.rectangle((32, 40, 40, 128), fill=(96, 62, 32, 255))
    d.rectangle((140, 40, 148, 128), fill=(96, 62, 32, 255))
    # Striped terracotta & cream canopy awning
    for i in range(6):
        x0 = 20 + i * 24
        col = (176, 56, 42, 255) if i % 2 == 0 else (238, 218, 178, 255)
        d.polygon([(x0, 56), (x0 + 24, 56), (x0 + 22, 28), (x0 + 2, 28)], fill=col, outline=(88, 52, 30, 255))
    im.save(os.path.join(OUT, filename))


def main():
    make_grass_tile("centaur_grass_00.png", (102, 162, 78), (74, 124, 54), (248, 228, 128), 101)
    make_grass_tile("centaur_grass_01.png", (118, 172, 82), (86, 134, 58), (246, 198, 146), 202)
    make_path_tile("centaur_path_00.png", (184, 144, 96), (146, 110, 70), 303)
    make_plaza_tile("centaur_plaza_00.png")
    make_yurt("centaur_yurt_00.png", is_chief=False)
    make_yurt("centaur_chief_hall.png", is_chief=True)
    make_tribal_gate("centaur_gate_ne.png")
    make_totem("centaur_totem_00.png")
    make_campfire("centaur_campfire_00.png")
    make_trough("centaur_trough_00.png")
    make_palisade("centaur_palisade_00.png")
    make_brazier("centaur_brazier_00.png")
    make_stall("centaur_stall_00.png")

    # Copy verified Centaur RGBA 8x4 sprite sheets (row order: SW, SE, NE, NW) into Resources
    for src_name, dst_name in (
        ("AmazonCentaurGuardWalkSheet.png", "CentaurWalkSheet.png"),
        ("AmazonCentaurGuardAttackSheet.png", "CentaurAttackSheet.png"),
    ):
        src = os.path.join(AMAZON, src_name)
        dst = os.path.join(OUT, dst_name)
        if os.path.exists(src):
            shutil.copy2(src, dst)
            print("Copied", dst_name)

    # Preview contact sheet of generated props
    names = [
        "centaur_grass_00.png", "centaur_grass_01.png", "centaur_path_00.png", "centaur_plaza_00.png",
        "centaur_gate_ne.png", "centaur_yurt_00.png", "centaur_chief_hall.png", "centaur_totem_00.png",
        "centaur_campfire_00.png", "centaur_trough_00.png", "centaur_palisade_00.png", "centaur_brazier_00.png",
        "centaur_stall_00.png",
    ]
    sheet = Image.new("RGBA", (1100, 620), (52, 76, 56, 255))
    x, y, row_h = 16, 16, 0
    for nm in names:
        im = Image.open(os.path.join(OUT, nm)).convert("RGBA")
        if x + im.width > 1084:
            x = 16; y += row_h + 16; row_h = 0
        sheet.alpha_composite(im, (x, y))
        x += im.width + 16
        row_h = max(row_h, im.height)
    prev = os.path.join(SCRATCH, "centaur_sprites_preview.png")
    sheet.save(prev)
    print("Saved sprites to", OUT, "& preview", prev)


if __name__ == "__main__":
    main()
