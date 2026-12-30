#!/usr/bin/env python3
"""
Generate cohesive 16/32-bit isometric pixel-art sprites for Fantasia Centaur Village
("Làng Nhân Mã") in Assets/Resources/FantasiaCentaur/.

Replaces the old flat PIL vector drawings with authentic, project-consistent pixel art:
- 95x65 3D-beveled isometric ground/path/plaza/bank/water tiles matching FantasiaForest & FantasiaAmazon
- True 2:1 NW-SE isometric Tribal Gate (post-processed from high-craft pixel-art master)
- True 2:1 NW-SE Fortified Timber Palisade built from real gate cedar logs, ropes & stonework
- 3D texture-mapped pixel-art Steppe Yurts (2 variants) & Grand Chieftain Pavilion using real
  hand-crafted pixel straw thatch, carved sandstone, cedar logs, tribal banners & bronze horse crest
- Carved Horse-Spirit Totem, Isometric Wooden Watering Trough, Clean Bronze Brazier,
  Tribal Market Stall, Expanded Stone-Hearth Bonfire, Golden Steppe Trees, Haystack & Training Dummy
"""

import collections
import math
import os
import random
import shutil
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "FantasiaCentaur")
FOREST = os.path.join(ROOT, "Assets", "Sprites", "FantasiaForest")
AMAZON = os.path.join(ROOT, "Assets", "Sprites", "FantasiaAmazon")
ARENA = os.path.join(ROOT, "Assets", "Sprites", "FantasiaArena")
NINJA = os.path.join(ROOT, "Assets", "Sprites", "FantasiaNinja")

# Master high-res pixel-art gate generated via Nano Banana
GATE_RAW_CANDIDATES = [
    os.path.join(ROOT, "Tools", "centaur_gate_master.png"),
    "/home/pc/.gemini/antigravity/brain/9b03e955-6b9b-4325-87ac-b58cb6e5615c/raw_gate_ne_1798594424295.jpg",
]
SCRATCH = "/home/pc/.gemini/antigravity/brain/9b03e955-6b9b-4325-87ac-b58cb6e5615c/scratch"
os.makedirs(OUT, exist_ok=True)
os.makedirs(SCRATCH, exist_ok=True)


def clamp(v, lo=0, hi=255):
    return lo if v < lo else (hi if v > hi else int(v))


# =============================================================================
# 1. CHROMA-KEY CLEANUP FOR MASTER GATE (ZERO MAGENTA FRINGE!)
# =============================================================================
def extract_clean_gate_master():
    src = None
    for cand in GATE_RAW_CANDIDATES:
        if os.path.exists(cand):
            src = cand
            break
    if src is None:
        raise FileNotFoundError("Missing centaur gate master image!")

    im = Image.open(src).convert("RGBA")
    w, h = im.size
    px = im.load()

    def is_bg_magenta(r, g, b):
        # Pure magenta background or JPEG-compressed magenta / pink halo
        if r > 165 and b > 145 and g < 115 and (r - g) > 75 and (b - g) > 55:
            return True
        if r > 195 and b > 165 and g < 140 and (r + b) > 2 * g + 170:
            return True
        return False

    # Flood-fill from borders + center archway bottom (x=512, y=800) to avoid ever touching interior details
    visited = [[False] * w for _ in range(h)]
    q = collections.deque()
    seeds = []
    for x in range(w):
        seeds.append((x, 0))
        seeds.append((x, h - 1))
    for y in range(h):
        seeds.append((0, y))
        seeds.append((w - 1, y))
    # Interior archway & railing gaps
    for sx, sy in [(500, 720), (450, 560), (560, 620), (150, 220), (245, 220), (745, 480), (845, 480),
                   (125, 240), (170, 240), (225, 200), (260, 175), (720, 460), (775, 455), (845, 450),
                   (720, 515), (765, 520), (840, 505), (880, 470), (355, 290), (610, 425), (675, 360)]:
        if 0 <= sx < w and 0 <= sy < h:
            seeds.append((sx, sy))

    for sx, sy in seeds:
        if not visited[sy][sx]:
            r, g, b, _ = px[sx, sy]
            if is_bg_magenta(r, g, b):
                visited[sy][sx] = True
                q.append((sx, sy))

    while q:
        x, y = q.popleft()
        px[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx]:
                r, g, b, _ = px[nx, ny]
                if is_bg_magenta(r, g, b):
                    visited[ny][nx] = True
                    q.append((nx, ny))

    # Also catch any enclosed bright-magenta railing gaps (strict threshold)
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 0 and r > 185 and b > 170 and g < 85 and (r - g) > 120 and (b - g) > 105:
                px[x, y] = (0, 0, 0, 0)

    # 3-pass border de-fringe: remove any pink/purple-tinted edge pixels adjacent to transparency
    # and clean the faint orange-magenta glow halo around the right lantern (x=555..635, y=645..745)
    for _pass in range(3):
        to_clear = []
        to_despill = []
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                r, g, b, a = px[x, y]
                if a == 0:
                    continue
                adj_trans = (
                    px[x - 1, y][3] == 0 or px[x + 1, y][3] == 0 or
                    px[x, y - 1][3] == 0 or px[x, y + 1][3] == 0
                )
                if not adj_trans:
                    continue
                # Purple/magenta fringe pixel
                if b > g + 16 and r > g + 22:
                    to_clear.append((x, y))
                elif r > 140 and b > 110 and g < 115 and b > g + 8:
                    to_clear.append((x, y))
                # Lantern soft pinkish-orange glow bleeding into magenta
                elif 550 <= x <= 645 and 635 <= y <= 750 and (b > 95 and r > 180 and (r - g) > 45):
                    to_clear.append((x, y))
                elif b > g + 10 and r > g + 12:
                    # Despill blue/magenta tint toward warm dark outline
                    nb = min(b, g)
                    nr = min(r, max(g + 15, int(r * 0.78)))
                    to_despill.append((x, y, (nr, int(g * 0.85), nb, 255)))
        for x, y in to_clear:
            px[x, y] = (0, 0, 0, 0)
        for x, y, col in to_despill:
            px[x, y] = col

    # Final tiny alpha edge crisp pass: remove isolated 1px speckles
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if px[x, y][3] > 0:
                nb_op = sum(
                    1 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1))
                    if px[x + dx, y + dy][3] > 0
                )
                if nb_op <= 1:
                    px[x, y] = (0, 0, 0, 0)

    return im


def add_pixel_outline(im, outline_rgba=(44, 28, 18, 255)):
    """Add crisp 1px dark-umber pixel-art outline around opaque silhouette."""
    w, h = im.size
    out = im.copy()
    src = im.load()
    dst = out.load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if src[x, y][3] < 80:
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    if src[x + dx, y + dy][3] >= 180:
                        dst[x, y] = outline_rgba
                        break
    return out


def crisp_alpha(im, thresh=140):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < thresh:
                px[x, y] = (0, 0, 0, 0)
            else:
                px[x, y] = (r, g, b, 255)
    return im


def build_gate_sprite(gate_master):
    bbox = gate_master.split()[3].getbbox()
    cropped = gate_master.crop(bbox)
    # Resize cleanly to ~316x310 matching amazon_gate/vn_village_gate pixel density
    tw = 328
    th = int(round(cropped.height * (tw / cropped.width)))
    resized = cropped.resize((tw, th), Image.LANCZOS)
    resized = ImageEnhance.Sharpness(resized).enhance(1.35)
    resized = crisp_alpha(resized, 128)

    # Add subtle grounded isometric shadows strictly under the two stone plinth footprints
    canvas = Image.new("RGBA", (tw + 12, th + 12), (0, 0, 0, 0))
    sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    # Left plinth footprint (lower-left ~x=15..38%, y=62..76%) & right plinth (~x=64..95%, y=80..98%)
    sd.ellipse((14, int(th * 0.62), int(tw * 0.42), int(th * 0.77)), fill=(22, 18, 12, 72))
    sd.ellipse((int(tw * 0.60), int(th * 0.80), tw + 2, th + 6), fill=(22, 18, 12, 78))
    canvas.alpha_composite(sh)
    canvas.alpha_composite(resized, (6, 4))
    out_p = os.path.join(OUT, "centaur_gate_ne.png")
    canvas.save(out_p)
    print("Built centaur_gate_ne.png", canvas.size)
    return canvas


# =============================================================================
# 2. EXTRACT REAL PIXEL TEXTURE SWATCHES FROM MASTER GATE & PROJECT ASSETS
# =============================================================================
def extract_swatches(gate_master):
    sw = {}
    # 1. Carved Horse-Head Sun Crest (tight cutout)
    crest_raw = gate_master.crop((392, 276, 538, 456)).copy()
    # Keep only the golden-bronze crest medallion (mask out surrounding timber/thatch with oval + spike mask)
    cw, ch = crest_raw.size
    cpx = crest_raw.load()
    cx, cy = cw * 0.50, ch * 0.50
    for y in range(ch):
        for x in range(cw):
            dx = (x - cx) / (cw * 0.50)
            dy = (y - cy) / (ch * 0.50)
            r2 = dx * dx + dy * dy
            r, g, b, a = cpx[x, y]
            # Keep bright bronze/terracotta spikes inside outer ellipse; trim corners outside
            if r2 > 0.92:
                cpx[x, y] = (0, 0, 0, 0)
            elif r2 > 0.52:
                # Only keep warm golden/bronze/crimson sun rays (high r-b contrast, not gray-brown wood/straw)
                if not ((r > 125 and (r - b) > 48) or (r < 68 and g < 46 and b < 32)):
                    cpx[x, y] = (0, 0, 0, 0)
    sw["horse_crest"] = crest_raw

    # 2. Tribal Hanging Banner (right tower front face — ultra crisp crimson/turquoise diamond weave + feathers!)
    banner = gate_master.crop((718, 616, 775, 782)).copy()
    sw["banner"] = banner

    # 3. Single Vertical Cedar Log Pillar with rope lashings & iron band
    log_post = gate_master.crop((782, 608, 830, 840)).copy()
    sw["cedar_log"] = log_post

    # 4. Spearhead finial atop cedar stake
    spear_post = gate_master.crop((182, 20, 232, 215)).copy()
    sw["spear_post"] = spear_post

    # 5. Glowing Iron Lantern
    lantern = gate_master.crop((242, 464, 294, 574)).copy()
    sw["lantern"] = lantern

    # 6. Golden Woven Straw Thatch texture tile (from gate roof — seamless vertical straw strands!)
    # Extract clean thatch patch rotated slightly so straw runs straight vertically
    thatch_rot = gate_master.crop((270, 125, 455, 310)).rotate(-27, resample=Image.BICUBIC, expand=False)
    sw["thatch"] = thatch_rot.crop((36, 48, 152, 144))

    # 7. Carved Sandstone Stonework swatch (from right plinth)
    stone_rot = gate_master.crop((680, 625, 785, 810))
    sw["stone"] = stone_rot.crop((8, 10, 96, 170))

    # 8. Warm mud-plaster wall & thatch from vn_village_house_thatch_00;
    #    pure-alpha clay pots & firewood bundle cleanly from vn_village_haystack_00!
    vn_house = Image.open(os.path.join(FOREST, "vn_village_house_thatch_00.png")).convert("RGBA")
    hay_src = Image.open(os.path.join(FOREST, "vn_village_haystack_00.png")).convert("RGBA")
    sw["vn_thatch"] = vn_house.crop((75, 38, 185, 118))
    sw["plaster"] = vn_house.crop((92, 162, 162, 215))
    # Clean transparent clay pots (bottom-left of vn_haystack) & firewood bundle (bottom-right of vn_haystack)
    pots_crop = hay_src.crop((8, 116, 74, 182)).copy()
    # Mask off upper-right straw pixels touching the pots
    ppx = pots_crop.load()
    for yy in range(pots_crop.height):
        for xx in range(pots_crop.width):
            if xx + yy < 36 or (xx > 48 and yy < 30):
                r, g, b, a = ppx[xx, yy]
                if r > 185 and g > 145 and b < 110:  # bright straw
                    ppx[xx, yy] = (0, 0, 0, 0)
    sw["pots_cluster"] = pots_crop

    wood_crop = hay_src.crop((106, 134, 168, 182)).copy()
    wpx = wood_crop.load()
    for yy in range(wood_crop.height):
        for xx in range(wood_crop.width):
            if xx < 20 and yy < 18:
                r, g, b, a = wpx[xx, yy]
                if r > 185 and g > 145 and b < 110:
                    wpx[xx, yy] = (0, 0, 0, 0)
    sw["firewood"] = wood_crop

    # 9. Water ripple texture & full haystack
    sw["water_tile"] = Image.open(os.path.join(FOREST, "water_00.png")).convert("RGBA")
    sw["haystack"] = hay_src

    return sw


def sample_tiled(tex, u, v):
    tw, th = tex.size
    tx = int(u) % tw
    ty = int(v) % th
    return tex.getpixel((tx, ty))


# =============================================================================
# 3. 95x65 3D-BEVELED ISOMETRIC TERRAIN TILES (PROJECT-AUTHENTIC STYLE!)
# =============================================================================
def shift_tile(src_path, out_name, mul_rgb=(1.0, 1.0, 1.0), add_rgb=(0, 0, 0), sat=1.0, specks=None, seed=1):
    im = Image.open(src_path).convert("RGBA")
    w, h = im.size
    px = im.load()
    rng = random.Random(seed)
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 10:
                continue
            # Keep soil/stone bevel edges natural (bottom ~22px skirt)
            is_top = (abs(x - w * 0.5) / (w * 0.5) + abs(y - 24.0) / 24.0) <= 1.02
            if is_top:
                nr = r * mul_rgb[0] + add_rgb[0]
                ng = g * mul_rgb[1] + add_rgb[1]
                nb = b * mul_rgb[2] + add_rgb[2]
                if sat != 1.0:
                    lum = 0.299 * nr + 0.587 * ng + 0.114 * nb
                    nr = lum + (nr - lum) * sat
                    ng = lum + (ng - lum) * sat
                    nb = lum + (nb - lum) * sat
                px[x, y] = (clamp(nr), clamp(ng), clamp(nb), a)
            else:
                # Subtle warm harmonizing on soil side bevel
                px[x, y] = (clamp(r * 1.03 + 2), clamp(g * 1.00), clamp(b * 0.94), a)

    if specks:
        for col, count in specks:
            for _ in range(count):
                sx = rng.randint(14, w - 15)
                sy = rng.randint(6, 40)
                if abs(sx - w * 0.5) / (w * 0.48) + abs(sy - 24.0) / 23.0 < 0.86:
                    if px[sx, sy][3] > 200:
                        px[sx, sy] = (*col, 255)
                        if rng.random() < 0.45 and sx + 1 < w:
                            px[sx + 1, sy] = (clamp(col[0] * 0.85), clamp(col[1] * 0.85), clamp(col[2] * 0.85), 255)

    out_p = os.path.join(OUT, out_name)
    im.save(out_p)
    return out_p


def build_terrain_tiles():
    # Sunlit steppe prairie grass (3 natural variants, 95x65 with 3D earth bevel!)
    shift_tile(
        os.path.join(FOREST, "ground_00.png"), "centaur_grass_00.png",
        mul_rgb=(1.04, 1.06, 0.88), add_rgb=(4, 5, -2), sat=1.08,
        specks=[((176, 198, 92), 14), ((92, 134, 54), 10)], seed=101
    )
    shift_tile(
        os.path.join(FOREST, "ground_01.png"), "centaur_grass_01.png",
        mul_rgb=(1.08, 1.07, 0.86), add_rgb=(6, 4, -3), sat=1.10,
        specks=[((246, 218, 108), 6), ((242, 186, 118), 4), ((166, 190, 86), 12)], seed=202
    )
    shift_tile(
        os.path.join(FOREST, "ground_00.png"), "centaur_grass_02.png",
        mul_rgb=(1.08, 1.03, 0.80), add_rgb=(8, 2, -5), sat=1.06,
        specks=[((216, 198, 92), 18), ((136, 152, 64), 12), ((244, 214, 108), 5)], seed=303
    )

    # Packed sunlit ochre-terracotta steppe earth road (from amazon_mud_path 95x65!)
    shift_tile(
        os.path.join(AMAZON, "amazon_mud_path.png"), "centaur_path_00.png",
        mul_rgb=(1.22, 1.15, 0.96), add_rgb=(12, 6, -4), sat=1.08,
        specks=[((146, 112, 74), 12), ((214, 182, 132), 8)], seed=404
    )

    # Carved warm prairie sandstone tribal plaza flagstone (from amazon_stone_path 95x65!)
    plaza_p = shift_tile(
        os.path.join(AMAZON, "amazon_stone_path.png"), "centaur_plaza_00.png",
        mul_rgb=(1.36, 1.21, 0.94), add_rgb=(22, 10, -4), sat=1.10,
        specks=[((178, 146, 100), 10), ((234, 212, 166), 8)], seed=505
    )
    # Soften cool greenish stone mortar joints toward warm sun-baked sandstone & subtle tribal center motif
    plz = Image.open(plaza_p).convert("RGBA")
    ppx = plz.load()
    cx, cy = 47, 24
    for y in range(plz.height):
        for x in range(plz.width):
            r, g, b, a = ppx[x, y]
            if a < 10:
                continue
            is_top = (abs(x - 47.5) / 47.5 + abs(y - 24.0) / 24.0) <= 1.02
            if is_top and g > r - 8 and r < 170:
                # Warm up dark greenish mortar joints into warm sandstone brown
                ppx[x, y] = (clamp(r * 1.18 + 26), clamp(g * 0.98 + 16), clamp(b * 0.86 + 6), a)
    for y in range(16, 33):
        for x in range(34, 61):
            d = abs(x - cx) / 11.0 + abs(y - cy) / 5.5
            if 0.74 <= d <= 1.00 and ppx[x, y][3] > 200:
                r, g, b, a = ppx[x, y]
                ppx[x, y] = (clamp(r * 0.90 + 8), clamp(g * 0.82), clamp(b * 0.74), a)
    plz.save(plaza_p)

    # Natural prairie oasis riverbank edge & clear shimmering oasis water
    shift_tile(
        os.path.join(AMAZON, "amazon_riverbank.png"), "centaur_bank_00.png",
        mul_rgb=(1.12, 1.08, 0.92), add_rgb=(6, 4, -2), sat=1.06, seed=606
    )
    shutil.copy2(os.path.join(FOREST, "water_00.png"), os.path.join(OUT, "centaur_water_00.png"))
    print("Built 7 authentic 95x65 3D-beveled isometric terrain tiles.")


# =============================================================================
# 4. TRUE 2:1 NW-SE FORTIFIED TIMBER PALISADE (FROM REAL GATE LOGS!)
# =============================================================================
def build_palisade(sw):
    # Strict 2:1 NW-SE diagonal: left base higher, right base lower (dy = +0.5 * dx)
    w, h = 180, 146
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Extract crisp cedar log strip & sharpened wood tone
    log_tex = sw["cedar_log"].resize((18, 86), Image.LANCZOS)
    stone_tex = sw["stone"].resize((28, 36), Image.LANCZOS)
    banner_sm = sw["banner"].resize((20, 54), Image.LANCZOS)

    # Subtle ground shadow along the 2:1 diagonal
    d.polygon([(14, 72), (166, 142), (174, 134), (24, 64)], fill=(22, 18, 12, 76))

    # 8 sharpened vertical cedar stakes stepping along exact 2:1 diagonal (dx=18, dy=9)
    n_stakes = 8
    stakes_pos = []
    rng = random.Random(77)
    for i in range(n_stakes):
        sx = 20 + i * 19
        sy_bot = 68 + i * 9
        stake_h = 62 + rng.choice([-4, 0, 3, -2, 5, 1, -3, 2])
        sy_top = sy_bot - stake_h
        stakes_pos.append((sx, sy_top, sy_bot))

    # Draw back horizontal bracing log beam (2:1 slope)
    p0 = (stakes_pos[0][0] - 8, stakes_pos[0][2] - 22)
    p1 = (stakes_pos[-1][0] + 10, stakes_pos[-1][2] - 22)
    d.polygon([
        (p0[0], p0[1] - 5), (p1[0], p1[1] - 5),
        (p1[0], p1[1] + 5), (p0[0], p0[1] + 5)
    ], fill=(104, 68, 38, 255), outline=(42, 26, 15, 255))

    # Render each stake using real cedar log texture + sharpened pixel cone top
    px = im.load()
    lpx = log_tex.load()
    lw, lh = log_tex.size
    for idx, (sx, sy_top, sy_bot) in enumerate(stakes_pos):
        half_w = 8
        for y in range(sy_top, sy_bot + 1):
            frac_tip = (y - sy_top) / 14.0
            cur_hw = half_w if frac_tip >= 1.0 else max(1, int(round(half_w * frac_tip)))
            ty = int((y - sy_top) * (lh - 1) / max(1, sy_bot - sy_top))
            for dx in range(-cur_hw, cur_hw + 1):
                xx = sx + dx
                if not (0 <= xx < w and 0 <= y < h):
                    continue
                tx = int((dx + half_w) * (lw - 1) / (2 * half_w))
                r, g, b, a = lpx[tx, ty]
                if a < 100:
                    r, g, b = 132, 88, 52
                # Slightly lighter cut-wood tip at top
                if frac_tip < 0.85:
                    r = clamp(r * 1.25 + 22)
                    g = clamp(g * 1.20 + 18)
                    b = clamp(b * 1.12 + 12)
                # Subtle cylindrical depth shading
                shade = 1.08 if dx < 0 else 0.86
                if abs(dx) == cur_hw or y == sy_top or y == sy_bot:
                    px[xx, y] = (46, 29, 17, 255)
                else:
                    px[xx, y] = (clamp(r * shade), clamp(g * shade), clamp(b * shade), 255)

        # Small mossy stone footing tucked at base of every 2nd stake
        if idx % 2 == 0:
            st = stone_tex.crop((0, 0, 20, 14))
            spx = st.load()
            for yy in range(14):
                for xx in range(20):
                    # Rounded stone mask
                    if ((xx - 10) / 10.0) ** 2 + ((yy - 7) / 7.0) ** 2 <= 1.0:
                        gx, gy = sx - 9 + xx, sy_bot - 6 + yy
                        if 0 <= gx < w and 0 <= gy < h:
                            edge = ((xx - 10) / 10.0) ** 2 + ((yy - 7) / 7.0) ** 2 > 0.78
                            px[gx, gy] = (52, 42, 30, 255) if edge else spx[xx, yy]

    # Front upper & lower lashed horizontal timber rails (strict 2:1 diagonal!)
    for offset_y in (42, 18):
        x0, y0 = stakes_pos[0][0] - 8, stakes_pos[0][2] - offset_y
        x1, y1 = stakes_pos[-1][0] + 9, stakes_pos[-1][2] - offset_y
        for step in range(x1 - x0 + 1):
            xx = x0 + step
            yy_mid = y0 + (y1 - y0) * (step / max(1, x1 - x0))
            for dy in range(-5, 6):
                yy = int(round(yy_mid + dy))
                if 0 <= xx < w and 0 <= yy < h:
                    if dy in (-5, 5) or step in (0, x1 - x0):
                        px[xx, yy] = (42, 26, 15, 255)
                    else:
                        # Textured sunlit top to shaded bottom
                        r, g, b, _ = lpx[(step * 2) % lw, (dy + 5) * 4 % lh]
                        sh = 1.18 if dy < -1 else (0.98 if dy <= 1 else 0.74)
                        px[xx, yy] = (clamp(r * sh), clamp(g * sh), clamp(b * sh), 255)

        # Hemp rope X-lashings at each post intersection
        for sx, _, sy_bot in stakes_pos:
            ry = sy_bot - offset_y
            for k in range(-6, 7):
                for rr in ((sx + k, ry + k // 2), (sx + k, ry - k // 2)):
                    if 0 <= rr[0] < w and 0 <= rr[1] < h:
                        px[rr[0], rr[1]] = (196, 158, 98, 255)
                        if rr[1] + 1 < h:
                            px[rr[0], rr[1] + 1] = (92, 66, 36, 255)

    # Hang a mini tribal feathered banner from center stake (#3)
    bx, _, by_bot = stakes_pos[3]
    im.alpha_composite(banner_sm, (bx - 4, by_bot - 48))

    out_p = os.path.join(OUT, "centaur_palisade_00.png")
    im.save(out_p)
    print("Built centaur_palisade_00.png", im.size)
    return im


# =============================================================================
# 5. 3D PIXEL-ART TEXTURE-MAPPED STEPPE YURTS & GRAND CHIEFTAIN PAVILION
# =============================================================================
def build_tribal_lodge(sw, out_name, variant="yurt_crimson"):
    """
    True 3D isometric pixel-art renderer mapping REAL hand-crafted pixel textures
    (straw thatch, mud plaster, carved stonework, cedar logs, tribal banners,
    iron lanterns, bronze horse crest, clay pots & firewood) onto cylindrical/conical
    steppe architecture with directional sunlight, hue-shifted shading & crisp outlines.
    """
    is_chief = (variant == "chief")
    is_turq = (variant == "yurt_turq")
    w, h = (400, 366) if is_chief else (308, 276)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()

    cx = w // 2
    base_y = h - (62 if is_chief else 48)
    rx = 136 if is_chief else 104
    ry = int(rx * 0.44)
    wall_h = 84 if is_chief else 60
    stone_h = 26 if is_chief else 18

    # Textures
    thatch_im = sw["thatch"]
    vn_thatch_im = sw["vn_thatch"]
    plaster_im = sw["plaster"]
    stone_im = sw["stone"]
    log_im = sw["cedar_log"]
    tw_th, th_th = thatch_im.size
    tw_pl, th_pl = plaster_im.size
    tw_st, th_st = stone_im.size
    tw_lg, th_lg = log_im.size
    tpx_th = thatch_im.load()
    tpx_vn = vn_thatch_im.load()
    tpx_pl = plaster_im.load()
    tpx_st = stone_im.load()
    tpx_lg = log_im.load()

    # 1. Soft isometric ground shadow
    sh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    sd.ellipse((cx - rx - 18, base_y - ry - 4, cx + rx + 18, base_y + ry + 16), fill=(22, 20, 14, 86))
    im.alpha_composite(sh)

    # Color palette for woven tribal wall band
    if is_chief:
        band_main, band_acc, band_gold = (158, 42, 34), (58, 152, 142), (226, 178, 76)
    elif is_turq:
        band_main, band_acc, band_gold = (48, 132, 128), (186, 102, 46), (232, 194, 104)
    else:
        band_main, band_acc, band_gold = (148, 48, 38), (64, 146, 134), (222, 174, 82)

    # Helper: directional cylindrical sunlight from top-left (-0.75 rad)
    def cyl_light(ang):
        # ang in [0, pi]: 0=right, pi/2=front, pi=left
        # Sunlight comes from upper-left (ang ~ 2.35 rad)
        l = 0.78 + 0.30 * math.cos(ang - 2.25)
        # Subtle warm/cool hue shift
        rm = l * (1.03 if l > 0.85 else 0.96)
        gm = l * (1.00 if l > 0.85 else 0.94)
        bm = l * (0.94 if l > 0.85 else 1.00)
        return rm, gm, bm

    # 2. Carved sandstone foundation ring + cylindrical plaster & woven tribal wall
    # Front half of cylinder: x in [cx - rx, cx + rx], bottom curve y_bot(x) = base_y + ry * sin(ang)
    # Chief hall has an extra wider stone terrace step!
    if is_chief:
        step_rx, step_ry = rx + 14, ry + 7
        for x in range(cx - step_rx, cx + step_rx + 1):
            nx = (x - cx) / float(step_rx)
            ang = math.acos(max(-1.0, min(1.0, nx)))
            y_bot = int(round(base_y + 10 + step_ry * math.sin(ang)))
            y_top = y_bot - 16
            rm, gm, bm = cyl_light(ang)
            u = int(ang * step_rx * 0.85)
            for y in range(y_top, y_bot + 1):
                if not (0 <= x < w and 0 <= y < h):
                    continue
                if y == y_bot or abs(x - cx) == step_rx:
                    px[x, y] = (46, 34, 22, 255)
                elif y <= y_top + 2:
                    # Lit stone top lip
                    sr, sg, sb, _ = tpx_st[u % tw_st, (y - y_top) % th_st]
                    px[x, y] = (clamp(sr * rm * 1.15), clamp(sg * gm * 1.12), clamp(sb * bm * 1.06), 255)
                else:
                    sr, sg, sb, _ = tpx_st[u % tw_st, ((y - y_top) * 2) % th_st]
                    px[x, y] = (clamp(sr * rm), clamp(sg * gm), clamp(sb * bm), 255)

    for x in range(cx - rx, cx + rx + 1):
        nx = (x - cx) / float(rx)
        ang = math.acos(max(-1.0, min(1.0, nx)))  # 0=right .. pi=left
        y_bot = int(round(base_y + ry * math.sin(ang)))
        y_top = y_bot - wall_h
        rm, gm, bm = cyl_light(ang)
        u = int(ang * rx * 0.92)

        for y in range(y_top, y_bot + 1):
            if not (0 <= x < w and 0 <= y < h):
                continue
            h_from_bot = y_bot - y
            h_from_top = y - y_top
            # Dark crisp silhouette sides & bottom
            if y == y_bot or abs(x - cx) >= rx - 1:
                px[x, y] = (44, 28, 18, 255)
                continue

            if h_from_bot < stone_h:
                # Stone foundation wall
                sr, sg, sb, _ = tpx_st[u % tw_st, (h_from_bot * 2) % th_st]
                # Dark mortar seam at top of stone skirt
                if h_from_bot == stone_h - 1:
                    px[x, y] = (54, 38, 24, 255)
                else:
                    px[x, y] = (clamp(sr * rm), clamp(sg * gm), clamp(sb * bm), 255)
            else:
                # Warm weathered mud-plaster / steppe felt wall
                pr, pg, pb, _ = tpx_pl[u % tw_pl, (h_from_top * 2) % th_pl]
                # Gently brighten & warm toward cream steppe felt
                r = pr * 1.12 + 16
                g = pg * 1.09 + 12
                b = pb * 1.02 + 6

                # Woven geometric tribal band around upper-mid wall
                band_lo = 12 if not is_chief else 16
                band_hi = 28 if not is_chief else 36
                if band_lo <= h_from_top <= band_hi:
                    by = h_from_top - band_lo
                    bh = band_hi - band_lo
                    if by in (0, bh):
                        r, g, b = 56, 34, 20
                    elif by in (1, bh - 1):
                        r, g, b = band_gold
                    else:
                        # Crisp woven diamond lattice pattern
                        period = 14
                        px_m = (u % period) - period // 2
                        py_m = by - bh // 2
                        d_dia = abs(px_m) + abs(py_m)
                        if d_dia == 4:
                            r, g, b = band_gold
                        elif d_dia < 4:
                            r, g, b = band_acc
                        else:
                            r, g, b = band_main

                # Deep ambient occlusion shadow cast by roof overhang
                if h_from_top < 11:
                    ao = 0.56 + 0.04 * h_from_top
                    r *= ao; g *= ao; b *= ao

                px[x, y] = (clamp(r * rm), clamp(g * gm), clamp(b * bm), 255)

    # 3. Real vertical cedar timber wall posts around the cylinder
    post_angles = [0.22, 0.72, 1.24, 1.90, 2.42, 2.92] if not is_chief else [0.18, 0.62, 1.06, 1.50, 2.08, 2.52, 2.96]
    post_hw = 5 if is_chief else 4
    for pang in post_angles:
        px_c = int(round(cx + rx * math.cos(pang)))
        y_b = int(round(base_y + ry * math.sin(pang)))
        y_t = y_b - wall_h
        rm, gm, bm = cyl_light(pang)
        for y in range(y_t, y_b + 1):
            ty = int((y - y_t) * (th_lg - 1) / max(1, y_b - y_t))
            for dx in range(-post_hw, post_hw + 1):
                xx = px_c + dx
                if 0 <= xx < w and 0 <= y < h:
                    if abs(dx) == post_hw:
                        px[xx, y] = (46, 28, 16, 255)
                    else:
                        tx = int((dx + post_hw) * (tw_lg - 1) / (2 * post_hw))
                        lr, lg, lb, la = tpx_lg[tx, ty]
                        if la < 100:
                            lr, lg, lb = 128, 84, 48
                        sh_p = 1.06 if dx < 0 else 0.88
                        px[xx, y] = (clamp(lr * rm * sh_p), clamp(lg * gm * sh_p), clamp(lb * bm * sh_p), 255)

    # 4. Arched timber doorway facing SE (slightly right-of-center for natural isometric look!)
    door_ang = 1.38 if is_chief else 1.36
    door_cx = int(round(cx + rx * math.cos(door_ang)))
    door_bot = int(round(base_y + ry * math.sin(door_ang)))
    dw = 46 if is_chief else 34
    dh = 56 if is_chief else 42
    # Carved stone threshold step + heavy timber arch frame + glowing hearth interior
    for y in range(door_bot - dh - 6, door_bot + 4):
        for x in range(door_cx - dw // 2 - 6, door_cx + dw // 2 + 7):
            if not (0 <= x < w and 0 <= y < h):
                continue
            dx = x - door_cx
            dy = y - (door_bot - dh)
            # Rounded arch top condition
            in_outer = (abs(dx) <= dw // 2 + 6 and dy >= 0) or (dy < 0 and (dx / (dw / 2 + 6)) ** 2 + (dy / 14.0) ** 2 <= 1.0)
            in_inner = (abs(dx) <= dw // 2 and dy >= 4) or (dy < 4 and (dx / (dw / 2)) ** 2 + ((dy - 4) / 11.0) ** 2 <= 1.0)
            if not in_outer:
                continue
            if y >= door_bot - 1:
                # Stone step threshold
                px[x, y] = (176, 152, 114, 255) if y < door_bot + 2 else (56, 40, 24, 255)
            elif in_inner:
                # Warm inviting hearth glow inside dark timber doorway + rolled curtain at top
                if dy < 10:
                    # Draped tribal cloth valance
                    px[x, y] = (*band_main, 255) if (abs(dx) + dy) % 5 != 0 else (*band_gold, 255)
                else:
                    # Warm vertical hearth glow gradient
                    glow = max(0.0, 1.0 - math.hypot(dx / (dw * 0.55), (y - (door_bot - dh * 0.35)) / (dh * 0.65)))
                    r = clamp(44 + glow * 195)
                    g = clamp(24 + glow * 124)
                    b = clamp(16 + glow * 44)
                    # Subtle wooden plank door jamb lines
                    if abs(dx) > dw // 2 - 3:
                        r = int(r * 0.6); g = int(g * 0.6); b = int(b * 0.6)
                    px[x, y] = (r, g, b, 255)
            else:
                # Heavy cedar doorframe with dark pixel outline
                is_edge = (abs(dx) >= dw // 2 + 5) or (dy < 0 and (dx / (dw / 2 + 6)) ** 2 + (dy / 14.0) ** 2 > 0.80)
                if is_edge:
                    px[x, y] = (42, 26, 15, 255)
                else:
                    lr, lg, lb, _ = tpx_lg[abs(x) % tw_lg, abs(y) % th_lg]
                    px[x, y] = (clamp(lr * 0.95), clamp(lg * 0.90), clamp(lb * 0.85), 255)

    # Hang real tribal banners & glowing iron lanterns cleanly below the roof eaves!
    if is_chief:
        bn_sm = sw["banner"].resize((20, 52), Image.LANCZOS)
        im.alpha_composite(bn_sm, (door_cx - dw // 2 - 34, door_bot - wall_h + 26))
        im.alpha_composite(bn_sm, (door_cx + dw // 2 + 16, door_bot - wall_h + 22))
        lan_sm = sw["lantern"].resize((19, 40), Image.LANCZOS)
        im.alpha_composite(lan_sm, (door_cx - dw // 2 - 14, door_bot - dh + 10))
        im.alpha_composite(lan_sm, (door_cx + dw // 2 - 3, door_bot - dh + 10))
    elif is_turq:
        bn_sm = sw["banner"].resize((16, 42), Image.LANCZOS)
        im.alpha_composite(bn_sm, (cx - rx + 26, base_y - wall_h + 22))

    # 5. MULTI-LAYERED CONICAL WOVEN STRAW-THATCH ROOF (TRUE 3D FRONT-FACING CONE PROJECTION!)
    def draw_thatch_cone(cone_cx, cone_bot_y, cone_top_y, c_rx, c_ry, tier_count=3, warm_shift=(1.0, 1.0, 1.0), crimson_trim=False):
        cone_h = cone_bot_y - cone_top_y
        rng = random.Random(1000 + cone_bot_y)
        # Organic ragged straw-tuft eave overhang profile around the circumference
        eave_jag = [rng.randint(-1, 5) + int(2.2 * math.sin(i * 0.42)) for i in range(360)]

        # Front-facing cone equation: (H^2/Ry^2 - 1)*t^2 - (2*H*dy0/Ry^2)*t + (dx^2/R^2 + dy0^2/Ry^2) = 0
        # Since H > Ry, qa > 0 and the SMALLER positive root t_front gives the front-facing surface (sin_a >= 0)!
        qa = (cone_h / float(c_ry)) ** 2 - 1.0
        inv_rx2 = 1.0 / float(c_rx * c_rx)
        inv_ry2 = 1.0 / float(c_ry * c_ry)

        for y in range(max(0, cone_top_y - 4), min(h, cone_bot_y + c_ry + 12)):
            dy0 = y - cone_top_y
            if dy0 < 0:
                continue
            qb = -2.0 * cone_h * dy0 * inv_ry2
            for x in range(max(0, cone_cx - c_rx - 8), min(w, cone_cx + c_rx + 9)):
                dx = x - cone_cx
                qc = dx * dx * inv_rx2 + dy0 * dy0 * inv_ry2
                disc = qb * qb - 4.0 * qa * qc
                if disc < 0.0:
                    continue
                sq = math.sqrt(disc)
                # Evaluate both roots and pick the front-facing visible one (largest sin_a) inside [0, t_max]
                t_a = (-qb - sq) / (2.0 * qa)
                t_b = (-qb + sq) / (2.0 * qa)
                chosen = None
                for cand_t in (t_a, t_b):
                    if cand_t <= 0.02:
                        continue
                    cos_a = max(-1.0, min(1.0, dx / (c_rx * cand_t)))
                    sin_a = (dy0 - cone_h * cand_t) / (c_ry * cand_t)
                    ang = math.atan2(sin_a, cos_a)
                    deg = int(math.degrees(ang)) % 360
                    t_max = 1.0 + eave_jag[deg] / float(max(1, cone_h))
                    if cand_t <= t_max:
                        if chosen is None or sin_a > chosen[1]:
                            chosen = (cand_t, sin_a, ang, t_max)
                if chosen is None:
                    continue
                t, sin_a, ang, t_max = chosen

                # Polar UV into REAL hand-painted straw-thatch pixel textures!
                u_tex = (ang + math.pi) * c_rx * 0.56
                v_tex = t * cone_h * 1.45
                r1, g1, b1, _ = tpx_th[int(u_tex) % tw_th, int(v_tex) % th_th]
                r2, g2, b2, _ = tpx_vn[int(u_tex * 0.78 + 19) % vn_thatch_im.width, int(v_tex * 0.90) % vn_thatch_im.height]
                r = 0.58 * r1 + 0.42 * r2
                g = 0.58 * g1 + 0.42 * g2
                b = 0.58 * b1 + 0.42 * b2

                # Warmth / terracotta shift for Chieftain Hall vs golden steppe Yurts
                r *= warm_shift[0]; g *= warm_shift[1]; b *= warm_shift[2]

                # Layered thatch tier overlap shadow bands (rich hand-layered straw roof!)
                tier_pos = (t * tier_count) % 1.0
                if tier_pos > 0.86 and t < 0.93:
                    r *= 0.64; g *= 0.59; b *= 0.55
                elif tier_pos < 0.10 and t > 0.22:
                    r *= 1.10; g *= 1.07; b *= 1.01

                # Radial weathered cedar rafters peeking through the thatch seams
                rib_dist = abs(((ang + math.pi) * 6.0 / math.pi) % 1.0 - 0.5)
                if rib_dist < 0.036 and t > 0.14:
                    r = r * 0.55 + 42
                    g = g * 0.50 + 24
                    b = b * 0.45 + 12

                # Decorative woven crimson/turquoise tribal band near eave or apex
                if crimson_trim and 0.83 <= t <= 0.91:
                    pat = (int(u_tex) // 5 + int(t * 44)) % 2
                    if 0.845 <= t <= 0.895:
                        r, g, b = band_main if pat == 0 else band_gold
                    else:
                        r, g, b = (52, 30, 18)
                elif 0.14 <= t <= 0.22:
                    if 0.155 <= t <= 0.205:
                        r, g, b = band_main if (int(u_tex) // 5) % 2 == 0 else band_gold
                    else:
                        r, g, b = (52, 30, 18)

                # Directional 3D conical sunlight (warm sunlit top-left -> deep rich umber bottom-right)
                light = 0.82 + 0.30 * math.cos(ang - 2.30) + 0.08 * (1.0 - t)
                rm = light * (1.04 if light > 0.88 else 0.95)
                gm = light * (1.00 if light > 0.88 else 0.91)
                bm = light * (0.90 if light > 0.88 else 0.98)

                # Crisp dark-umber pixel outline right along outer silhouette & ragged bottom straw eaves
                is_sil = (disc < qb * qb * 0.012)
                if t > t_max - 0.030 or is_sil:
                    px[x, y] = (46, 30, 18, 255)
                else:
                    px[x, y] = (clamp(r * rm), clamp(g * gm), clamp(b * bm), 255)

    if is_chief:
        # Lower broad overhanging thatched skirt
        lower_bot = base_y - wall_h + 10
        lower_top = lower_bot - 102
        draw_thatch_cone(cx, lower_bot, lower_top, rx + 24, ry + 11, tier_count=3, warm_shift=(1.04, 0.91, 0.82), crimson_trim=True)

        # Elevated upper clerestory drum with cedar posts & textured crimson/gold tribal panels
        u_rx, u_ry = 66, 28
        u_bot = lower_top + 46
        u_h = 34
        for x in range(cx - u_rx, cx + u_rx + 1):
            nx = (x - cx) / float(u_rx)
            ang = math.acos(max(-1.0, min(1.0, nx)))
            yb = int(round(u_bot + u_ry * math.sin(ang)))
            yt = yb - u_h
            rm, gm, bm = cyl_light(ang)
            u = int(ang * u_rx)
            for y in range(yt, yb + 1):
                if 0 <= x < w and 0 <= y < h:
                    if y == yb or abs(x - cx) >= u_rx - 1:
                        px[x, y] = (44, 26, 16, 255)
                    elif u % 18 < 4:
                        lr, lg, lb, _ = tpx_lg[u % tw_lg, (y - yt) % th_lg]
                        px[x, y] = (clamp(lr * rm), clamp(lg * gm), clamp(lb * bm), 255)
                    else:
                        pr, pg, pb, _ = tpx_pl[u % tw_pl, (y - yt) % th_pl]
                        if 8 <= (y - yt) <= 22:
                            px[x, y] = (clamp((154 if (u // 6) % 2 == 0 else 214) * rm),
                                        clamp((44 if (u // 6) % 2 == 0 else 172) * gm),
                                        clamp((34 if (u // 6) % 2 == 0 else 74) * bm), 255)
                        else:
                            px[x, y] = (clamp(pr * 1.05 * rm), clamp(pg * 1.02 * gm), clamp(pb * 0.96 * bm), 255)

        # Upper grand conical thatched roof crown
        draw_thatch_cone(cx, u_bot - u_h + 10, u_bot - u_h - 68, u_rx + 20, u_ry + 9, tier_count=2, warm_shift=(1.08, 0.95, 0.84), crimson_trim=False)

        # Mount the AUTHENTIC CARVED BRONZE HORSE-HEAD SUN CREST proudly on the main gable!
        crest_big = sw["horse_crest"].resize((62, 74), Image.LANCZOS)
        im.alpha_composite(crest_big, (cx - 31, lower_bot - 60))
        # Spearhead pole finial at top of grand roof
        sp_fin = sw["spear_post"].crop((10, 0, 40, 105)).resize((18, 52), Image.LANCZOS)
        im.alpha_composite(sp_fin, (cx - 9, u_bot - u_h - 108))
    else:
        roof_bot = base_y - wall_h + 10
        roof_top = roof_bot - 92
        wshift = (1.02, 1.00, 0.95) if not is_turq else (1.06, 1.04, 0.90)
        draw_thatch_cone(cx, roof_bot, roof_top, rx + 20, ry + 9, tier_count=3, warm_shift=wshift, crimson_trim=False)
        # Carved wooden smoke-crown ring + spearhead finial
        d = ImageDraw.Draw(im)
        d.ellipse((cx - 18, roof_top - 4, cx + 18, roof_top + 12), fill=(116, 78, 44, 255), outline=(44, 28, 16, 255), width=2)
        d.ellipse((cx - 11, roof_top - 1, cx + 11, roof_top + 8), fill=(48, 30, 18, 255))
        sp_fin = sw["spear_post"].crop((10, 0, 40, 90)).resize((14, 38), Image.LANCZOS)
        im.alpha_composite(sp_fin, (cx - 7, roof_top - 34))

    # 6. Authentic pure-alpha pixel-art clay pots & firewood bundle tucked beside the base!
    pots = sw["pots_cluster"].resize((48, 48), Image.LANCZOS)
    wood = sw["firewood"].resize((46, 36), Image.LANCZOS)
    if is_chief:
        im.alpha_composite(pots, (cx - rx + 12, base_y + 16))
        im.alpha_composite(wood, (cx + rx - 56, base_y + 20))
    elif not is_turq:
        im.alpha_composite(pots, (cx - rx + 6, base_y + 8))
        im.alpha_composite(wood, (cx + rx - 50, base_y + 12))
    else:
        hay_mini = sw["haystack"].resize((54, 58), Image.LANCZOS)
        im.alpha_composite(hay_mini, (cx - rx + 4, base_y - 4))

    # Final subtle sharpening so pixel grain pops crisply in Unity Point mode
    im = ImageEnhance.Sharpness(im).enhance(1.18)
    out_p = os.path.join(OUT, out_name)
    im.save(out_p)
    print(f"Built {out_name} {im.size}")
    return im


# =============================================================================
# 6. CARVED HORSE-SPIRIT TOTEM, WATERING TROUGH, BRAZIER, STALL, BONFIRE & TREES
# =============================================================================
def build_totem(sw):
    w, h = 132, 236
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w // 2

    # Ground shadow
    d.ellipse((cx - 32, h - 32, cx + 32, h - 8), fill=(22, 18, 12, 82))

    # Carved sandstone stepped base (sampled from gate stone)
    st = sw["stone"].resize((58, 42), Image.LANCZOS)
    px = im.load()
    spx = st.load()
    for y in range(h - 46, h - 14):
        frac = (y - (h - 46)) / 32.0
        hw = int(20 + 8 * frac)
        for dx in range(-hw, hw + 1):
            xx = cx + dx
            if abs(dx) == hw or y in (h - 46, h - 15):
                px[xx, y] = (46, 34, 22, 255)
            else:
                r, g, b, _ = spx[(dx + 28) % 58, (y - (h - 46)) % 42]
                sh = 1.08 if dx < 0 else 0.85
                px[xx, y] = (clamp(r * sh), clamp(g * sh), clamp(b * sh), 255)

    # Tall weathered cedar totem column (sampled from gate cedar log!)
    shaft = sw["cedar_log"].resize((34, 152), Image.LANCZOS)
    im.alpha_composite(shaft, (cx - 17, 44))

    # Weathered carved tribal bands blended into the cedar wood grain!
    lpx = sw["cedar_log"].load()
    lw, lh = sw["cedar_log"].size
    for by, col1, col2 in ((152, (148, 44, 36), (218, 174, 78)), (120, (52, 146, 138), (218, 174, 78)), (88, (148, 44, 36), (52, 146, 138))):
        for y in range(by, by + 16):
            for dx in range(-16, 17):
                xx = cx + dx
                if y in (by, by + 15) or abs(dx) == 16:
                    px[xx, y] = (44, 28, 16, 255)
                else:
                    sh = 1.08 if dx < 0 else 0.82
                    wr, wg, wb, _ = lpx[(dx + 16) % lw, (y * 2) % lh]
                    grain = (0.3 * wr + 0.59 * wg + 0.11 * wb) / 135.0
                    grain = max(0.78, min(1.18, grain))
                    c = col2 if (abs(dx) + (y - by)) % 6 < 2 else col1
                    px[xx, y] = (clamp(c[0] * sh * grain), clamp(c[1] * sh * grain), clamp(c[2] * sh * grain), 255)

    # Carved wooden eagle-wing arms extending symmetrically from upper trunk
    for side in (-1, 1):
        pts = [
            (cx + side * 15, 76),
            (cx + side * 56, 56),
            (cx + side * 50, 88),
            (cx + side * 15, 98),
        ]
        mask = Image.new("L", (w, h), 0)
        ImageDraw.Draw(mask).polygon(pts, fill=255)
        mpx = mask.load()
        for y in range(52, 102):
            for x in range(max(0, cx - 60), min(w, cx + 60)):
                if mpx[x, y] > 128:
                    # Outline check
                    edge = any(mpx[x + dx, y + dy] < 128 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)) if 0 <= x + dx < w and 0 <= y + dy < h)
                    if edge:
                        px[x, y] = (44, 28, 16, 255)
                    else:
                        lr, lg, lb, _ = lpx[(x * 2) % lw, (y * 2) % lh]
                        sh = 1.12 if side < 0 else 0.88
                        # Carved turquoise feather groove stripe
                        if abs((y - 74) - (abs(x - cx) - 16) * -0.35) < 3.0:
                            px[x, y] = (clamp(58 * sh), clamp(162 * sh), clamp(152 * sh), 255)
                        else:
                            px[x, y] = (clamp(lr * sh), clamp(lg * sh), clamp(lb * sh), 255)

        # Hanging woven feathers from wingtips
        fx = cx + side * 48
        for fdx, fy0, fcol in ((0, 86, (62, 172, 162)), (-side * 10, 90, (214, 168, 72))):
            d.polygon([(fx + fdx - 4, fy0), (fx + fdx + 4, fy0), (fx + fdx, fy0 + 28)], fill=(*fcol, 255), outline=(44, 28, 16, 255))

    # Crowned with the AUTHENTIC CARVED BRONZE HORSE-HEAD SUN CREST!
    crest = sw["horse_crest"].resize((68, 80), Image.LANCZOS)
    im.alpha_composite(crest, (cx - 34, 6))

    out_p = os.path.join(OUT, "centaur_totem_00.png")
    im.save(out_p)
    print("Built centaur_totem_00.png", im.size)
    return im


def build_trough(sw):
    # Strict 2:1 isometric rustic oak plank watering trough + shimmering pixel water + golden hay tuft
    w, h = 156, 108
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    px = im.load()

    # Ground shadow
    d.polygon([(14, 64), (78, 98), (144, 66), (80, 34)], fill=(22, 18, 12, 82))

    # Isometric trough corners (aligned 2:1 NW-SE elongated!)
    # Top outer rim diamond: N=(64,22), E=(132,56), S=(92,76), W=(24,42)
    N, E, S, W = (64, 22), (132, 56), (92, 76), (24, 42)
    depth = 22
    Sb, Eb, Wb = (S[0], S[1] + depth), (E[0], E[1] + depth), (W[0], W[1] + depth)

    lpx = sw["cedar_log"].load()
    lw, lh = sw["cedar_log"].size
    wpx = sw["water_tile"].load()
    ww, wh = sw["water_tile"].size

    def fill_wood_poly(pts, shade):
        mask = Image.new("L", (w, h), 0)
        ImageDraw.Draw(mask).polygon(pts, fill=255)
        mpx = mask.load()
        for y in range(h):
            for x in range(w):
                if mpx[x, y] > 128:
                    edge = any(mpx[x + dx, y + dy] < 128 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)) if 0 <= x + dx < w and 0 <= y + dy < h)
                    if edge:
                        px[x, y] = (42, 26, 16, 255)
                    else:
                        r, g, b, _ = lpx[(x * 2) % lw, (y * 2) % lh]
                        # Horizontal plank seam line mid-height
                        seam = 0.72 if (y % 9 == 0) else 1.0
                        px[x, y] = (clamp(r * shade * seam), clamp(g * shade * seam), clamp(b * shade * seam), 255)

    # Left-front (SW) wall (lit) & Right-front (SE) wall (shaded) & top wooden rim
    fill_wood_poly([W, S, Sb, Wb], 1.06)
    fill_wood_poly([S, E, Eb, Sb], 0.76)
    fill_wood_poly([N, E, S, W], 1.16)

    # Iron corner straps
    for sx, sy in (W, S, E):
        d.line((sx, sy + 2, sx, sy + depth - 1), fill=(58, 56, 60, 255), width=4)
        d.line((sx, sy + 2, sx, sy + depth - 1), fill=(116, 114, 122, 255), width=1)

    # Recessed water basin filled with REAL pixel water from FantasiaForest/water_00.png!
    inner_pts = [(64, 28), (120, 56), (92, 70), (36, 42)]
    wmask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(wmask).polygon(inner_pts, fill=255)
    wmpx = wmask.load()
    for y in range(24, 74):
        for x in range(32, 124):
            if wmpx[x, y] > 128:
                edge = any(wmpx[x + dx, y + dy] < 128 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)))
                if edge:
                    px[x, y] = (54, 36, 22, 255)
                else:
                    # Sample shimmering center of water_00.png
                    tx = 24 + ((x - 32) % 44)
                    ty = 12 + ((y - 24) % 24)
                    wr, wg, wb, wa = wpx[tx, ty]
                    if wa > 100:
                        px[x, y] = (wr, wg, wb, 255)
                    else:
                        px[x, y] = (72, 168, 202, 255)

    # Small golden hay tuft & rustic clay bucket tucked beside left corner
    hay_sm = sw["haystack"].resize((40, 42), Image.LANCZOS)
    im.alpha_composite(hay_sm, (4, 48))

    out_p = os.path.join(OUT, "centaur_trough_00.png")
    im.save(out_p)
    print("Built centaur_trough_00.png", im.size)
    return im


def build_brazier(sw):
    # Upgrade from authentic pixel-art arena_prop_brazier.png + remove enclosed white gap inside tripod!
    src = Image.open(os.path.join(ARENA, "arena_prop_brazier.png")).convert("RGBA")
    w, h = src.size
    px = src.load()
    # Clear pure/near-white enclosed background inside tripod legs (y=75..125)
    for y in range(72, h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 0 and r > 228 and g > 228 and b > 228 and abs(r - g) < 12 and abs(g - b) < 12:
                px[x, y] = (0, 0, 0, 0)
            elif a > 0 and r > 195 and g > 195 and b > 195 and abs(r - b) < 15:
                # De-fringe pale gray border next to removed white
                px[x, y] = (clamp(r * 0.52), clamp(g * 0.45), clamp(b * 0.38), a)

    # Warm the iron bowl slightly toward hammered bronze to harmonize with Centaur Village
    for y in range(52, h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 120:
                px[x, y] = (clamp(r * 1.08 + 6), clamp(g * 1.01 + 2), clamp(b * 0.88), a)

    # Center cleanly onto 96x144 canvas with subtle shadow & tiny crimson tribal tassel
    canvas = Image.new("RGBA", (96, 144), (0, 0, 0, 0))
    ImageDraw.Draw(canvas).ellipse((20, 118, 76, 138), fill=(22, 18, 12, 76))
    canvas.alpha_composite(src, ((96 - w) // 2, 2))
    tassel = sw["banner"].resize((12, 30), Image.LANCZOS)
    canvas.alpha_composite(tassel, (42, 76))

    out_p = os.path.join(OUT, "centaur_brazier_00.png")
    canvas.save(out_p)
    print("Built centaur_brazier_00.png", canvas.size)
    return canvas


def build_stall(sw):
    # Full-resolution authentic pixel-art village_stall_00.png (220x220) + tribal pennant accent!
    stall = Image.open(os.path.join(FOREST, "village_stall_00.png")).convert("RGBA")
    bn = sw["banner"].resize((18, 46), Image.LANCZOS)
    stall.alpha_composite(bn, (148, 84))
    out_p = os.path.join(OUT, "centaur_stall_00.png")
    stall.save(out_p)
    print("Built centaur_stall_00.png", stall.size)
    return stall


def build_campfire():
    # Idempotent: keep existing crisp pixel-art flames at stable 144x124 with grounded stone-hearth shadow
    orig_bak = os.path.join(SCRATCH, "orig_centaur_campfire_00.png")
    cur_p = os.path.join(OUT, "centaur_campfire_00.png")
    src_p = orig_bak if os.path.exists(orig_bak) else cur_p
    cf = Image.open(src_p).convert("RGBA")
    if cf.size == (144, 124):
        return cf
    canvas = Image.new("RGBA", (144, 124), (0, 0, 0, 0))
    ImageDraw.Draw(canvas).ellipse((12, 68, 132, 118), fill=(32, 24, 16, 62))
    canvas.alpha_composite(cf, ((144 - cf.width) // 2, (124 - cf.height) // 2 - 2))
    canvas.save(cur_p)
    print("Refined centaur_campfire_00.png", canvas.size)
    return canvas


def build_steppe_flora_and_props():
    # 1. Golden-olive Steppe Acacia Tree (from authentic amazon_kapok_tree.png pixel art!)
    kapok = Image.open(os.path.join(AMAZON, "amazon_kapok_tree.png")).convert("RGBA")
    kpx = kapok.load()
    kw, kh = kapok.size
    for y in range(kh):
        for x in range(kw):
            r, g, b, a = kpx[x, y]
            if a < 10:
                continue
            # Shift emerald jungle foliage toward sunlit warm golden-olive steppe acacia
            if g > r and g > b:
                nr = clamp(r * 1.24 + 14)
                ng = clamp(g * 1.07 + 4)
                nb = clamp(b * 0.78)
                kpx[x, y] = (nr, ng, nb, a)
            else:
                # Warm sun-baked acacia bark
                kpx[x, y] = (clamp(r * 1.08 + 4), clamp(g * 1.02), clamp(b * 0.90), a)
    kapok.save(os.path.join(OUT, "centaur_tree_acacia.png"))

    # 2. Sun-kissed Prairie Oak Tree (from authentic FantasiaForest/tree_00.png!)
    oak = Image.open(os.path.join(FOREST, "tree_00.png")).convert("RGBA")
    opx = oak.load()
    ow, oh = oak.size
    for y in range(oh):
        for x in range(ow):
            r, g, b, a = opx[x, y]
            if a < 10:
                continue
            if g > b + 8:
                opx[x, y] = (clamp(r * 1.15 + 8), clamp(g * 1.04 + 2), clamp(b * 0.84), a)
    oak.save(os.path.join(OUT, "centaur_tree_oak.png"))

    # 3. Copy authentic pixel-art Haystack & Cavalry Training Dummy into Resources/FantasiaCentaur
    shutil.copy2(os.path.join(FOREST, "vn_village_haystack_00.png"), os.path.join(OUT, "centaur_haystack_00.png"))
    shutil.copy2(os.path.join(NINJA, "ninja_dummy.png"), os.path.join(OUT, "centaur_dummy_00.png"))
    print("Built centaur_tree_acacia.png, centaur_tree_oak.png, centaur_haystack_00.png, centaur_dummy_00.png")


def main():
    gate_master = extract_clean_gate_master()
    # Save clean cutout master inside scratch for debugging if needed
    gate_master.save(os.path.join(SCRATCH, "gate_master_clean.png"))

    sw = extract_swatches(gate_master)
    build_terrain_tiles()
    build_gate_sprite(gate_master)
    build_palisade(sw)
    build_tribal_lodge(sw, "centaur_yurt_00.png", variant="yurt_crimson")
    build_tribal_lodge(sw, "centaur_yurt_01.png", variant="yurt_turq")
    build_tribal_lodge(sw, "centaur_chief_hall.png", variant="chief")
    build_totem(sw)
    build_trough(sw)
    build_brazier(sw)
    build_stall(sw)
    build_campfire()
    build_steppe_flora_and_props()

    # Build side-by-side preview sheet comparing ALL new Centaur Village sprites!
    names = [
        "centaur_gate_ne.png", "centaur_chief_hall.png", "centaur_yurt_00.png", "centaur_yurt_01.png",
        "centaur_palisade_00.png", "centaur_totem_00.png", "centaur_stall_00.png", "centaur_campfire_00.png",
        "centaur_brazier_00.png", "centaur_trough_00.png", "centaur_tree_acacia.png", "centaur_tree_oak.png",
        "centaur_haystack_00.png", "centaur_dummy_00.png",
        "centaur_grass_00.png", "centaur_grass_01.png", "centaur_grass_02.png",
        "centaur_path_00.png", "centaur_plaza_00.png", "centaur_bank_00.png", "centaur_water_00.png",
    ]
    COLS, CW, CH = 7, 220, 230
    ROWS = (len(names) + COLS - 1) // COLS
    prev = Image.new("RGBA", (COLS * CW, ROWS * CH), (38, 46, 56, 255))
    dr = ImageDraw.Draw(prev)
    for i, nm in enumerate(names):
        c, r = i % COLS, i // COLS
        x0, y0 = c * CW, r * CH
        dr.rectangle([x0 + 2, y0 + 2, x0 + CW - 3, y0 + CH - 3], fill=(48, 58, 70, 255), outline=(88, 102, 124, 255))
        im = Image.open(os.path.join(OUT, nm)).convert("RGBA")
        raw_sz = im.size
        if raw_sz[0] <= 100 and raw_sz[1] <= 75:
            im = im.resize((raw_sz[0] * 2, raw_sz[1] * 2), Image.NEAREST)
        sc = min((CW - 14) / max(1, im.width), (CH - 30) / max(1, im.height))
        if sc < 1.0:
            im = im.resize((int(im.width * sc), int(im.height * sc)), Image.LANCZOS)
        prev.alpha_composite(im, (x0 + (CW - im.width) // 2, y0 + 24 + (CH - 28 - im.height) // 2))
        dr.text((x0 + 6, y0 + 5), f"{nm.replace('.png','')} ({raw_sz[0]}x{raw_sz[1]})", fill=(235, 240, 250, 255))
    prev_path = os.path.join(SCRATCH, "centaur_new_sprites_preview.png")
    prev.convert("RGB").save(prev_path, quality=95)
    print("Saved preview:", prev_path)


if __name__ == "__main__":
    main()
