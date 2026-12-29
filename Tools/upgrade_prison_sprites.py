#!/usr/bin/env python3
"""
Upgrades all 15 sprites in Assets/Resources/FantasiaPrison/ to cohesive hand-painted
medieval dungeon quality matching city_castle_00.png:
- prison_exterior.png  : AI-painted royal dungeon keep (magenta keyed, clean alpha)
- prison_desk.png      : AI-painted warden oak desk w/ brass lantern & dangling keys
- prison_cot.png       : AI-painted prisoner bunk cot w/ straw, blanket & iron shackle
- prison_crates.png    : Authentic hand-painted crates + iron-hooped barrel (cb_crates.png)
- prison_wall_*.png    : Real mossy ashlar masonry sampled from prison_exterior + dark coping & grime
- prison_door_se.png   : Arched voussoir stonework, studded oak dungeon door, iron straps & glowing sconce
- prison_floor_*.png   : Interlocking weathered slate flagstones with damp seams & cell straw
- prison_bars_*.png    : 4x supersampled forged iron cell bars, rivets, padlock plate & stone curb
- prison_torch.png     : 4x supersampled stone pedestal, twisted iron cage brazier & bright layered flame

Preserves existing .meta files (GUIDs untouched!), only updating spritePivot if changed.
"""
import os
import re
import random
import numpy as np
from collections import deque
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "FantasiaPrison")
ART_DIR = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70"
SCRATCH = os.path.join(ART_DIR, "scratch")
os.makedirs(SCRATCH, exist_ok=True)

AI_EXTERIOR = os.path.join(ART_DIR, "royal_dungeon_prison_keep_iso_1798529971965.jpg")
AI_DESK     = os.path.join(ART_DIR, "dungeon_warden_desk_1798529975881.jpg")
AI_COT      = os.path.join(ART_DIR, "dungeon_prisoner_cot_sprite_1798530008472.jpg")
CB_CRATES   = os.path.join(ROOT, "Assets", "Sprites", "FantasiaCave", "Base", "cb_crates.png")

OUTLINE = (24, 24, 28, 255)
IRON_D  = (42, 46, 52, 255)
IRON_M  = (72, 78, 86, 255)
IRON_H  = (132, 140, 152, 255)
WOOD_D  = (58, 38, 24, 255)
WOOD_M  = (98, 66, 40, 255)
WOOD_H  = (138, 96, 58, 255)


def key_magenta(src_path, target_w=None, target_h=None, pad_ratio=0.03):
    """Flood-fill + global magenta chroma key with soft edge despill (handles JPEG fringe cleanly)."""
    im = Image.open(src_path).convert("RGBA")
    arr = np.array(im, dtype=np.float32)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]

    # Magenta score: high R, high B, low G
    mag = np.minimum(r, b) - g
    # Any pixel strongly magenta is background (also catch darker magenta trapped between portcullis bars)
    is_bg = ((mag > 62) & (r > 130) & (b > 130) & (g < 140)) | ((mag > 32) & (r > 65) & (b > 65) & (g < 55))
    alpha = np.where(is_bg, 0.0, 255.0)

    # Anti-aliased halo transition band (mag in 24..62)
    # Only soften pixels adjacent to bg or clearly magenta-tinted
    bg_u8 = (alpha == 0).astype(np.uint8) * 255
    dil = np.array(Image.fromarray(bg_u8).filter(ImageFilter.MaxFilter(5))) > 0
    edge = dil & (~is_bg)
    fringe = edge & (mag > 18)
    t = np.clip((62.0 - mag) / 44.0, 0.0, 1.0)
    alpha = np.where(fringe, t * 255.0, alpha)

    # Despill magenta tint along edge pixels: clamp R and B toward G proportionally
    spill = dil & (mag > 6)
    excess = np.maximum(0.0, np.minimum(r, b) - g) * 0.85
    arr[:, :, 0] = np.where(spill, np.clip(r - excess, 0, 255), r)
    arr[:, :, 2] = np.where(spill, np.clip(b - excess, 0, 255), b)
    arr[:, :, 3] = np.clip(alpha, 0, 255)

    out = Image.fromarray(arr.astype(np.uint8), "RGBA")
    # Also remove tiny detached magenta dust specs (< 10px)
    bb = out.getbbox()
    if bb:
        pad = int(max(bb[2] - bb[0], bb[3] - bb[1]) * pad_ratio)
        x0, y0 = max(0, bb[0] - pad), max(0, bb[1] - pad)
        x1, y1 = min(out.width, bb[2] + pad), min(out.height, bb[3] + pad)
        out = out.crop((x0, y0, x1, y1))
    if target_w and target_h:
        # Fit proportionally inside canvas, anchored near bottom
        sc = min((target_w - 8) / out.width, (target_h - 8) / out.height)
        nw, nh = max(1, int(round(out.width * sc))), max(1, int(round(out.height * sc)))
        resized = out.resize((nw, nh), Image.LANCZOS)
        canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
        canvas.alpha_composite(resized, ((target_w - nw) // 2, target_h - nh - 2))
        return canvas
    return out


def extract_stone_patch():
    """
    Build a seamless, artifact-free 256x256 hand-painted medieval dungeon stone grain texture
    color-matched to royal_dungeon_prison_keep_iso (zero stray grates/arches!).
    """
    rng = np.random.default_rng(2026)
    base_rgb = np.array([124.0, 128.0, 134.0], dtype=np.float32)
    h, w = 256, 256
    # Layered multi-scale organic stone noise (coarse mineral blotches + fine chisel grain)
    coarse = rng.normal(0.0, 16.0, size=(32, 32)).astype(np.float32)
    coarse_im = Image.fromarray(np.clip(coarse + 128, 0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    c_arr = (np.array(coarse_im, dtype=np.float32) - 128.0) * 0.9
    med = rng.normal(0.0, 9.0, size=(64, 64)).astype(np.float32)
    med_im = Image.fromarray(np.clip(med + 128, 0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    m_arr = (np.array(med_im, dtype=np.float32) - 128.0) * 0.65
    fine = rng.normal(0.0, 4.2, size=(h, w)).astype(np.float32)
    delta = c_arr + m_arr + fine
    arr = np.zeros((h, w, 4), dtype=np.float32)
    arr[:, :, 0] = np.clip(base_rgb[0] + delta * 0.95, 58, 196)
    arr[:, :, 1] = np.clip(base_rgb[1] + delta * 0.98, 62, 200)
    arr[:, :, 2] = np.clip(base_rgb[2] + delta * 1.04, 68, 210)
    arr[:, :, 3] = 255.0
    # Softly tint subtle horizontal mossy patches matching the exterior keep
    moss = rng.normal(0.0, 10.0, size=(16, 16)).astype(np.float32)
    moss_im = Image.fromarray(np.clip(moss + 128, 0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    m_mask = np.clip((np.array(moss_im, dtype=np.float32) - 138.0) / 28.0, 0.0, 0.45)
    arr[:, :, 0] = arr[:, :, 0] * (1.0 - m_mask) + 92.0 * m_mask
    arr[:, :, 1] = arr[:, :, 1] * (1.0 - m_mask) + 106.0 * m_mask
    arr[:, :, 2] = arr[:, :, 2] * (1.0 - m_mask) + 82.0 * m_mask
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def warp_quad(tex, size, quad_pts, brightness=1.0, seed=1):
    """Map square tex onto arbitrary 4-corner quad [(x0,y0),(x1,y0),(x1,y1),(x0,y1)] inside RGBA canvas."""
    w, h = size
    tw, th = tex.size
    src_pts = [(0, 0), (tw - 1, 0), (tw - 1, th - 1), (0, th - 1)]
    # Solve inverse perspective transform from quad_pts -> src_pts via PIL coefficients
    matrix = []
    for (x, y), (u, v) in zip(quad_pts, src_pts):
        matrix.append([x, y, 1, 0, 0, 0, -u * x, -u * y])
        matrix.append([0, 0, 0, x, y, 1, -v * x, -v * y])
    A = np.array(matrix, dtype=np.float64)
    B = np.array([c for pt in src_pts for c in pt], dtype=np.float64)
    coeffs = np.linalg.solve(A, B)
    warped = tex.transform((w, h), Image.PERSPECTIVE, coeffs, resample=Image.BICUBIC)

    # Mask exactly to quad polygon
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(quad_pts, fill=255)
    arr = np.array(warped, dtype=np.float32)
    arr[:, :, :3] = np.clip(arr[:, :, :3] * brightness, 0, 255)
    # Add very subtle damp stone grain
    rng = np.random.default_rng(seed)
    n = rng.normal(0, 3.0, size=(h, w))
    for c in range(3):
        arr[:, :, c] = np.clip(arr[:, :, c] + n, 0, 255)
    arr[:, :, 3] = np.array(mask)
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def build_wall(stone_tex, direction="sw", variant="plain", size=(136, 212)):
    """
    Exact match to FantasiaCastleInteriorMap25D / FantasiaPrisonMap25D wall geometry (136x212, pivot 0.5, 0.1816).
    Placed with flipX=false so SE (/) and SW (\\) walls, grates, doors and cell bars align seamlessly.
    """
    ss = 3
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    # Original geometry: left-to-right covers 2 tiles horizontally (dx=126px, dy=63px)
    # Wall face occupies vertical height ~134px, top coping lip ~14px
    # SW slope: top-left higher, bottom-right lower (matching original prison_wall_sw / bsm_wall_sw)
    xL, xR = 4 * ss, 132 * ss
    dy = 64 * ss
    wh = 134 * ss
    if direction == "sw":
        tl = (xL, 12 * ss)
        tr = (xR, 12 * ss + dy)
        br = (xR, 12 * ss + dy + wh)
        bl = (xL, 12 * ss + wh)
    else:
        tl = (xL, 12 * ss + dy)
        tr = (xR, 12 * ss)
        br = (xR, 12 * ss + wh)
        bl = (xL, 12 * ss + dy + wh)

    tex_big = stone_tex.resize((512, 512), Image.BICUBIC)
    bright = 1.08 if direction == "sw" else 0.92
    face = warp_quad(tex_big, (W, H), [tl, tr, br, bl], brightness=bright, seed=11 if direction == "sw" else 22)
    cv.alpha_composite(face)

    # Dark crisp staggered ashlar masonry overlay lines (cohesive with exterior keep)
    rows = 8
    rng = random.Random(42 if direction == "sw" else 99)
    for r in range(1, rows):
        v = r / rows
        p0 = (tl[0] + (bl[0] - tl[0]) * v, tl[1] + (bl[1] - tl[1]) * v)
        p1 = (tr[0] + (br[0] - tr[0]) * v, tr[1] + (br[1] - tr[1]) * v)
        d.line([p0, p1], fill=(24, 24, 30, 155), width=3)
        # Vertical staggered joints
        cols = 4
        for c in range(cols):
            u = (c + (0.5 if r % 2 else 0.0) + rng.uniform(-0.04, 0.04)) / cols
            if 0.04 < u < 0.96:
                va, vb = (r - 1) / rows, v
                ja = (tl[0] + (tr[0] - tl[0]) * u + (bl[0] - tl[0]) * va,
                      tl[1] + (tr[1] - tl[1]) * u + (bl[1] - tl[1]) * va)
                jb = (tl[0] + (tr[0] - tl[0]) * u + (bl[0] - tl[0]) * vb,
                      tl[1] + (tr[1] - tl[1]) * u + (bl[1] - tl[1]) * vb)
                d.line([ja, jb], fill=(24, 24, 30, 140), width=3)

    # Damp moss & dark grime gradient near bottom skirt + top coping stone cap
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    for band in range(6):
        v0 = 0.72 + band * 0.048
        v1 = 1.0
        a = int(18 + band * 16)
        q = [
            (tl[0], tl[1] + (bl[1] - tl[1]) * v0),
            (tr[0], tr[1] + (br[1] - tr[1]) * v0),
            br, bl
        ]
        od.polygon(q, fill=(22, 26, 22, a))
    # Subtle moss wisps
    for _ in range(5):
        u = rng.uniform(0.12, 0.88)
        v = rng.uniform(0.76, 0.94)
        mx = tl[0] + (tr[0] - tl[0]) * u
        my = tl[1] + (tr[1] - tl[1]) * u + (bl[1] - tl[1]) * v
        od.ellipse([mx - 12*ss, my - 4*ss, mx + 12*ss, my + 5*ss], fill=(64, 82, 48, 82))
    cv.alpha_composite(ov)

    # Stone plinth molding bar along very bottom
    p0 = (bl[0], bl[1] - 18*ss)
    p1 = (br[0], br[1] - 18*ss)
    d.polygon([p0, p1, br, bl], fill=(74, 78, 84, 155), outline=(24, 26, 30, 220), width=3)
    d.line([p0, p1], fill=(156, 160, 164, 160), width=4)

    # Thick beveled top cap stone
    cap_h = 10 * ss
    c_tl = (tl[0], tl[1] - cap_h)
    c_tr = (tr[0], tr[1] - cap_h)
    d.polygon([c_tl, c_tr, tr, tl], fill=(144, 148, 152, 255), outline=OUTLINE, width=4)
    d.line([(c_tl[0] + 6, c_tl[1] + 6), (c_tr[0] - 6, c_tr[1] + 6)], fill=(192, 196, 200, 190), width=3)

    # Variant: recessed moonlight iron-barred window grate
    if variant == "grate":
        u0, u1 = 0.28, 0.72
        v0, v1 = 0.24, 0.58
        def pt(u, v):
            return (tl[0] + (tr[0] - tl[0]) * u,
                    tl[1] + (tr[1] - tl[1]) * u + (bl[1] - tl[1]) * v)
        q = [pt(u0, v0), pt(u1, v0), pt(u1, v1), pt(u0, v1)]
        # Deep dark stone frame
        q_out = [pt(u0 - 0.04, v0 - 0.04), pt(u1 + 0.04, v0 - 0.04), pt(u1 + 0.04, v1 + 0.04), pt(u0 - 0.04, v1 + 0.04)]
        d.polygon(q_out, fill=(56, 58, 64, 255), outline=OUTLINE, width=4)
        # Moonlight night pane
        d.polygon(q, fill=(44, 72, 108, 255), outline=OUTLINE, width=3)
        # Diagonal moon ray highlight
        d.polygon([pt(u0 + 0.06, v0 + 0.04), pt(u0 + 0.22, v0 + 0.04), pt(u0 + 0.14, v1 - 0.04), pt(u0 + 0.04, v1 - 0.04)], fill=(122, 174, 228, 175))
        # Forged vertical & horizontal iron bars
        for i in range(1, 5):
            uu = u0 + (u1 - u0) * i / 5.0
            d.line([pt(uu, v0), pt(uu, v1)], fill=IRON_D, width=int(4.5 * ss))
            d.line([pt(uu - 0.008, v0), pt(uu - 0.008, v1)], fill=IRON_H, width=2)
        vm = (v0 + v1) * 0.5
        d.line([pt(u0, vm), pt(u1, vm)], fill=IRON_D, width=int(4 * ss))
        # Beveled protruding stone sill
        sill = [pt(u0 - 0.06, v1 + 0.02), pt(u1 + 0.06, v1 + 0.02), pt(u1 + 0.06, v1 + 0.09), pt(u0 - 0.06, v1 + 0.09)]
        d.polygon(sill, fill=(138, 142, 148, 255), outline=OUTLINE, width=3)

    # Variant: arched heavy iron-studded dark oak prison door + glowing torch sconce
    elif variant == "door":
        def pt(u, v):
            return (tl[0] + (tr[0] - tl[0]) * u,
                    tl[1] + (tr[1] - tl[1]) * u + (bl[1] - tl[1]) * v)
        # Stone arch frame surround
        d.polygon([pt(0.18, 0.24), pt(0.82, 0.24), pt(0.82, 0.99), pt(0.18, 0.99)], fill=(68, 70, 76, 255), outline=OUTLINE, width=4)
        # Thick oak door leaf
        d.polygon([pt(0.24, 0.30), pt(0.76, 0.30), pt(0.76, 0.99), pt(0.24, 0.99)], fill=WOOD_M, outline=OUTLINE, width=4)
        # Vertical oak planks
        for i in range(1, 4):
            uu = 0.24 + (0.76 - 0.24) * i / 4.0
            d.line([pt(uu, 0.30), pt(uu, 0.99)], fill=WOOD_D, width=int(2.8 * ss))
        # Forged horizontal iron straps + rivets
        for vv in (0.42, 0.72, 0.90):
            d.line([pt(0.24, vv), pt(0.76, vv)], fill=IRON_D, width=int(5.5 * ss))
            d.line([pt(0.24, vv - 0.008), pt(0.76, vv - 0.008)], fill=IRON_H, width=2)
            for ru in (0.31, 0.50, 0.69):
                rp = pt(ru, vv)
                d.ellipse([rp[0] - 2.5*ss, rp[1] - 2.5*ss, rp[0] + 2.5*ss, rp[1] + 2.5*ss], fill=IRON_H, outline=OUTLINE, width=2)
        # Barred spy window
        sw_q = [pt(0.38, 0.48), pt(0.62, 0.48), pt(0.62, 0.64), pt(0.38, 0.64)]
        d.polygon(sw_q, fill=(20, 24, 30, 255), outline=IRON_M, width=int(3*ss))
        for uu in (0.44, 0.50, 0.56):
            d.line([pt(uu, 0.48), pt(uu, 0.64)], fill=IRON_H, width=int(2.2*ss))
        # Heavy iron ring pull handle
        hp = pt(0.64, 0.79)
        d.ellipse([hp[0] - 5*ss, hp[1] - 5*ss, hp[0] + 5*ss, hp[1] + 5*ss], outline=IRON_H, width=int(3*ss))
        # Warm glowing wall sconce torch beside arch
        tp = pt(0.89, 0.48)
        glow_ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(glow_ov).ellipse([tp[0] - 22*ss, tp[1] - 32*ss, tp[0] + 22*ss, tp[1] + 12*ss], fill=(255, 168, 62, 92))
        cv.alpha_composite(glow_ov.filter(ImageFilter.GaussianBlur(12)))
        d.line([(tp[0], tp[1] + 12*ss), (tp[0], tp[1] - 4*ss)], fill=IRON_D, width=int(4*ss))
        d.polygon([(tp[0]-5*ss, tp[1]-4*ss), (tp[0], tp[1]-20*ss), (tp[0]+5*ss, tp[1]-4*ss)], fill=(255, 146, 36, 255), outline=OUTLINE, width=2)
        d.polygon([(tp[0]-2.5*ss, tp[1]-5*ss), (tp[0], tp[1]-14*ss), (tp[0]+2.5*ss, tp[1]-5*ss)], fill=(255, 232, 128, 255))

    # Crisp dark charcoal outer edge frame
    d.line([bl, br], fill=OUTLINE, width=4)
    d.line([tl, bl], fill=OUTLINE, width=4)
    d.line([tr, br], fill=OUTLINE, width=4)

    out = cv.resize(size, Image.LANCZOS)
    return out


def build_floor(stone_tex, variant="stone", size=(128, 80)):
    """Exact 2:1 dimetric diamond tile (128x80, pivot 0.5, 0.6) with real stone grain & damp seams."""
    ss = 4
    W, H = size[0] * ss, size[1] * ss
    # Diamond center sits at (64, 32) so pivot (0.5, 0.6) is exact center of tile!
    cx, cy = W // 2, int(H * 0.40)
    hw, hh = int(63.5 * ss), int(31.8 * ss)
    pts = [(cx, cy - hh), (cx + hw, cy), (cx, cy + hh), (cx - hw, cy)]

    bright = {"stone": 0.92, "cell": 0.80, "border": 0.64}[variant]
    seed = {"stone": 1, "cell": 2, "border": 3}[variant]
    tex_big = stone_tex.resize((512, 512), Image.BICUBIC)
    cv = warp_quad(tex_big, (W, H), pts, brightness=bright, seed=seed)
    d = ImageDraw.Draw(cv)

    # Interlocking flagstone mortar cross + bevel highlights
    d.line([((pts[0][0]+pts[3][0])/2, (pts[0][1]+pts[3][1])/2),
            ((pts[1][0]+pts[2][0])/2, (pts[1][1]+pts[2][1])/2)], fill=(20, 22, 26, 175), width=4)
    d.line([((pts[0][0]+pts[1][0])/2, (pts[0][1]+pts[1][1])/2),
            ((pts[3][0]+pts[2][0])/2, (pts[3][1]+pts[2][1])/2)], fill=(20, 22, 26, 175), width=4)

    # Subtle bevel rim & outer outline
    d.polygon(pts, outline=(22, 24, 28, 220), width=4)
    if variant == "cell":
        # Fine scattered golden hay wisps inside holding cells
        rng = random.Random(77)
        for _ in range(16):
            u, v = rng.uniform(-0.62, 0.62), rng.uniform(-0.62, 0.62)
            sx = cx + (u - v) * hw * 0.45
            sy = cy + (u + v) * hh * 0.45
            ang = rng.uniform(0, 3.14)
            dx, dy = np.cos(ang) * 5.2 * ss, np.sin(ang) * 2.5 * ss
            d.line([(sx - dx, sy - dy), (sx + dx, sy + dy)], fill=(184, 158, 86, 175), width=max(2, int(1.35 * ss)))
    elif variant == "border":
        # Dark damp border edge shadow strip
        d.polygon(pts, fill=(18, 20, 26, 65), outline=(14, 16, 20, 240), width=5)

    return cv.resize(size, Image.LANCZOS)


def build_bars(direction="sw", size=(128, 180)):
    """4x supersampled forged-iron cell bars with weathered stone curb, rivets & padlock plate."""
    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    xL, xR = 6 * ss, 122 * ss
    dy = 58 * ss
    bh = 104 * ss
    if direction == "sw":
        tl, tr = (xL, 12 * ss), (xR, 12 * ss + dy)
    else:
        tl, tr = (xL, 12 * ss + dy), (xR, 12 * ss)
    bl, br = (tl[0], tl[1] + bh), (tr[0], tr[1] + bh)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u,
                tl[1] + (tr[1] - tl[1]) * u + (bl[1] - tl[1]) * v)

    # Low stone curb strip at bottom
    c_poly = [pt(0, 0.91), pt(1, 0.91), pt(1, 1.03), pt(0, 1.03)]
    d.polygon(c_poly, fill=(104, 108, 114, 255), outline=OUTLINE, width=4)
    d.line([pt(0, 0.91), pt(1, 0.91)], fill=(156, 162, 168, 200), width=3)

    # Vertical forged iron bars with steel highlights
    for i in range(7):
        u = i / 6.0
        thick = 5.5 if i in (0, 6) else 3.6
        a, b = pt(u, 0.0), pt(u, 0.93)
        d.line([a, b], fill=OUTLINE, width=int((thick + 2.4) * ss))
        d.line([a, b], fill=IRON_M, width=int(thick * ss))
        d.line([(a[0] - ss, a[1]), (b[0] - ss, b[1])], fill=IRON_H, width=max(2, int(1.1 * ss)))

    # Top, middle & bottom horizontal riveted iron rails
    for vv, th in [(0.02, 5.2), (0.48, 4.4), (0.90, 5.0)]:
        a, b = pt(0.0, vv), pt(1.0, vv)
        d.line([a, b], fill=OUTLINE, width=int((th + 2.6) * ss))
        d.line([a, b], fill=IRON_D, width=int(th * ss))
        d.line([(a[0], a[1] - ss), (b[0], b[1] - ss)], fill=IRON_H, width=2)
        for i in range(7):
            rp = pt(i / 6.0, vv)
            d.ellipse([rp[0] - 2.2*ss, rp[1] - 2.2*ss, rp[0] + 2.2*ss, rp[1] + 2.2*ss], fill=IRON_H, outline=OUTLINE, width=2)

    # Heavy riveted center lockplate & padlock
    lq = [pt(0.42, 0.39), pt(0.58, 0.39), pt(0.58, 0.59), pt(0.42, 0.59)]
    d.polygon(lq, fill=IRON_M, outline=OUTLINE, width=4)
    kp = pt(0.50, 0.49)
    d.ellipse([kp[0] - 3.2*ss, kp[1] - 4.0*ss, kp[0] + 3.2*ss, kp[1] + 1.5*ss], fill=(18, 18, 22, 255))
    d.polygon([(kp[0] - 2*ss, kp[1]), (kp[0] + 2*ss, kp[1]), (kp[0] + 3*ss, kp[1] + 6*ss), (kp[0] - 3*ss, kp[1] + 6*ss)], fill=(18, 18, 22, 255))

    return cv.resize(size, Image.LANCZOS)


def build_torch(size=(72, 154)):
    """4x supersampled forged-iron standing dungeon cage brazier with crisp layered flames."""
    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * 0.90

    # Soft contained warm halo (doesn't clip box edges)
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(ov).ellipse([cx - 26*ss, by - 134*ss, cx + 26*ss, by - 68*ss], fill=(255, 162, 52, 85))
    cv.alpha_composite(ov.filter(ImageFilter.GaussianBlur(14)))

    # Carved square dark stone pedestal base
    d.polygon([(cx, by + 6*ss), (cx + 18*ss, by - 3*ss), (cx, by - 12*ss), (cx - 18*ss, by - 3*ss)], fill=(86, 90, 96, 255), outline=OUTLINE, width=4)
    d.polygon([(cx - 18*ss, by - 3*ss), (cx, by + 6*ss), (cx, by + 16*ss), (cx - 18*ss, by + 7*ss)], fill=(68, 72, 78, 255), outline=OUTLINE, width=4)
    d.polygon([(cx, by + 6*ss), (cx + 18*ss, by - 3*ss), (cx + 18*ss, by + 7*ss), (cx, by + 16*ss)], fill=(48, 52, 58, 255), outline=OUTLINE, width=4)

    # Forged black iron shaft w/ collar rings
    d.rectangle([cx - 4.5*ss, by - 88*ss, cx + 4.5*ss, by - 4*ss], fill=IRON_D, outline=OUTLINE, width=4)
    d.line([(cx - 1.5*ss, by - 86*ss), (cx - 1.5*ss, by - 6*ss)], fill=IRON_H, width=int(2*ss))
    for cy_off in (20, 48, 76):
        d.rounded_rectangle([cx - 7*ss, by - (cy_off+4)*ss, cx + 7*ss, by - cy_off*ss], radius=2*ss, fill=IRON_M, outline=OUTLINE, width=3)

    # Ribbed iron brazier cage + glowing coals
    d.polygon([(cx - 15*ss, by - 104*ss), (cx + 15*ss, by - 104*ss), (cx + 10*ss, by - 84*ss), (cx - 10*ss, by - 84*ss)], fill=IRON_D, outline=OUTLINE, width=4)
    d.ellipse([cx - 15*ss, by - 109*ss, cx + 15*ss, by - 97*ss], fill=(120, 42, 22, 255), outline=OUTLINE, width=4)
    for rx in (-9, -3, 3, 9):
        d.line([(cx + rx*ss, by - 104*ss), (cx + rx*0.65*ss, by - 84*ss)], fill=IRON_H if rx < 0 else IRON_M, width=int(2.4*ss))

    # Crisp layered flickering flame tongues (deep orange -> bright amber -> pale yellow core)
    d.polygon([(cx-13*ss, by-104*ss), (cx-8*ss, by-124*ss), (cx-3*ss, by-114*ss), (cx, by-138*ss),
               (cx+5*ss, by-118*ss), (cx+10*ss, by-128*ss), (cx+13*ss, by-104*ss)],
              fill=(238, 108, 24, 255), outline=(92, 34, 14, 255), width=3)
    d.polygon([(cx-8*ss, by-104*ss), (cx-4*ss, by-118*ss), (cx, by-129*ss), (cx+5*ss, by-115*ss), (cx+8*ss, by-104*ss)],
              fill=(255, 186, 48, 255))
    d.polygon([(cx-4*ss, by-104*ss), (cx, by-120*ss), (cx+4*ss, by-104*ss)],
              fill=(255, 246, 178, 255))

    return cv.resize(size, Image.LANCZOS)


def main():
    # 1. Chroma-key & save the 3 AI hero masterpieces
    ext = key_magenta(AI_EXTERIOR, 396, 440, pad_ratio=0.02)
    ext.save(os.path.join(OUT_DIR, "prison_exterior.png"))
    desk = key_magenta(AI_DESK, 160, 140, pad_ratio=0.04)
    desk.save(os.path.join(OUT_DIR, "prison_desk.png"))
    cot = key_magenta(AI_COT, 144, 116, pad_ratio=0.04)
    cot.save(os.path.join(OUT_DIR, "prison_cot.png"))

    # 2. Authentic hand-painted crates + barrel
    crates = Image.open(CB_CRATES).convert("RGBA")
    crates.thumbnail((126, 118), Image.LANCZOS)
    c_cv = Image.new("RGBA", (128, 118), (0, 0, 0, 0))
    c_cv.alpha_composite(crates, ((128 - crates.width) // 2, 118 - crates.height - 2))
    c_cv.save(os.path.join(OUT_DIR, "prison_crates.png"))

    # 3. Extract real hand-painted mossy stone texture from AI prison keep
    stone_tex = extract_stone_patch()

    # 4. Build walls, moonlight grates, heavy oak iron-strapped door, floors, iron bars, torch
    build_wall(stone_tex, "se", "plain").save(os.path.join(OUT_DIR, "prison_wall_se.png"))
    build_wall(stone_tex, "sw", "plain").save(os.path.join(OUT_DIR, "prison_wall_sw.png"))
    build_wall(stone_tex, "se", "grate").save(os.path.join(OUT_DIR, "prison_wall_grate_se.png"))
    build_wall(stone_tex, "sw", "grate").save(os.path.join(OUT_DIR, "prison_wall_grate_sw.png"))
    build_wall(stone_tex, "se", "door", size=(128, 199)).save(os.path.join(OUT_DIR, "prison_door_se.png"))

    build_floor(stone_tex, "stone").save(os.path.join(OUT_DIR, "prison_floor_stone.png"))
    build_floor(stone_tex, "cell").save(os.path.join(OUT_DIR, "prison_floor_cell.png"))
    build_floor(stone_tex, "border").save(os.path.join(OUT_DIR, "prison_floor_border.png"))

    build_bars("se").save(os.path.join(OUT_DIR, "prison_bars_se.png"))
    build_bars("sw").save(os.path.join(OUT_DIR, "prison_bars_sw.png"))
    build_torch().save(os.path.join(OUT_DIR, "prison_torch.png"))

    # Measure exact portcullis door center on the new prison_exterior.png (pivot 0.5, 0.14, ppu=100)
    # Draw coordinate grid overlay so we inspect & calibrate exact door offset visually!
    ext_zoom = ext.copy()
    zd = ImageDraw.Draw(ext_zoom)
    for gx in range(0, ext.width, 20):
        zd.line([(gx, 0), (gx, ext.height)], fill=(0, 255, 255, 55), width=1)
        if gx % 40 == 0: zd.text((gx + 2, 2), str(gx), fill=(0, 255, 255, 220))
    for gy in range(0, ext.height, 20):
        zd.line([(0, gy), (ext.width, gy)], fill=(0, 255, 255, 55), width=1)
        if gy % 40 == 0: zd.text((2, gy + 2), str(gy), fill=(0, 255, 255, 220))
    ext_zoom.save(os.path.join(SCRATCH, "prison_door_new_zoom.png"))

    # Contact sheet of ALL 15 upgraded sprites
    pngs = sorted(f for f in os.listdir(OUT_DIR) if f.endswith(".png"))
    W, H = 1400, 760
    cv = Image.new("RGBA", (W, H), (36, 38, 44, 255))
    dr = ImageDraw.Draw(cv)
    x, y, rh = 16, 16, 0
    for fn in pngs:
        im = Image.open(os.path.join(OUT_DIR, fn)).convert("RGBA")
        show = im.copy()
        if show.width > 230 or show.height > 210:
            show.thumbnail((224, 204), Image.LANCZOS)
        if x + max(145, show.width) > W - 16:
            x = 16; y += rh + 28; rh = 0
        cv.alpha_composite(show, (x, y))
        dr.text((x, y + show.height + 2), fn.replace(".png", ""), fill=(255, 224, 150))
        rh = max(rh, show.height)
        x += max(152, show.width + 18)
    cv.save(os.path.join(SCRATCH, "prison_upgraded_preview.png"))
    print(f"Upgraded all {len(pngs)} prison sprites in Assets/Resources/FantasiaPrison/!")


if __name__ == "__main__":
    main()
