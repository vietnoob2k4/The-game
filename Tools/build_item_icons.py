#!/usr/bin/env python3
"""Generate cohesive 4x-supersampled painted RPG icons for all 30 items/equipment/weapons/garden icons.
Matches RoomKey_Icon.png style: bold dark warm outline, multi-tone gradients, specular highlights,
soft drop shadow, clean RGBA alpha. Preserves all Unity .meta GUIDs (overwrites PNGs in place).
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 512      # 4x supersample canvas
OUT = 128    # Final RGBA icon size (crisp in HUD, Inventory, Archive & Excel)
OUTLINE = (34, 24, 20, 255)


def new_layer():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def finalize(img, out_path, out_size=OUT, pad=26, shadow_alpha=0.40, glow_rgb=None, glow_radius=20):
    arr = np.array(img)
    ys, xs = np.where(arr[:, :, 3] > 16)
    if len(ys) == 0:
        raise RuntimeError(f"Empty icon for {out_path}")
    # Add soft shadow / optional magic glow behind subject
    base = new_layer()
    a_ch = Image.fromarray(arr[:, :, 3])
    if glow_rgb is not None:
        gl = Image.new("RGBA", (S, S), (*glow_rgb, 0))
        gl.putalpha(a_ch.filter(ImageFilter.GaussianBlur(glow_radius)).point(lambda v: int(v * 0.55)))
        base.alpha_composite(gl, (0, 0))
    sh = Image.new("RGBA", (S, S), (12, 10, 16, 0))
    sh.putalpha(a_ch.filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v * shadow_alpha)))
    base.alpha_composite(sh, (5, 11))
    base.alpha_composite(img, (0, 0))

    # Tight crop & center into out_size x out_size
    ba = np.array(base)
    bys, bxs = np.where(ba[:, :, 3] > 12)
    x0, x1 = max(0, int(bxs.min()) - pad), min(S, int(bxs.max()) + pad)
    y0, y1 = max(0, int(bys.min()) - pad), min(S, int(bys.max()) + pad)
    crop = base.crop((x0, y0, x1, y1))
    target_box = int(out_size * 0.88)
    crop.thumbnail((target_box, target_box), Image.LANCZOS)
    final = Image.new("RGBA", (out_size, out_size), (0, 0, 0, 0))
    final.paste(crop, ((out_size - crop.width) // 2, (out_size - crop.height) // 2), crop)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    final.save(out_path, "PNG", optimize=True)


def vertical_grad(w, h, top_rgb, bot_rgb):
    t = np.linspace(0.0, 1.0, h)[:, None, None]
    c0 = np.array(top_rgb, dtype=np.float32)[None, None, :]
    c1 = np.array(bot_rgb, dtype=np.float32)[None, None, :]
    rgb = np.clip(c0 * (1.0 - t) + c1 * t, 0, 255).astype(np.uint8)
    rgb = np.broadcast_to(rgb, (h, w, 3)).copy()
    return Image.fromarray(rgb, "RGB")


def paste_masked(canvas, grad_img, mask_l, box=None):
    rgba = grad_img.convert("RGBA")
    rgba.putalpha(mask_l)
    if box is None:
        canvas.alpha_composite(rgba, (0, 0))
    else:
        canvas.alpha_composite(rgba, box)


def draw_poly_shaded(canvas, pts, top_rgb, bot_rgb, outline_w=12, outline_col=OUTLINE, hi_pts=None, hi_col=None):
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    paste_masked(canvas, vertical_grad(S, S, top_rgb, bot_rgb), m)
    if hi_pts and hi_col:
        ImageDraw.Draw(canvas).polygon(hi_pts, fill=hi_col)
    if outline_w > 0:
        d = ImageDraw.Draw(canvas)
        d.line(pts + [pts[0]], fill=outline_col, width=outline_w, joint="curve")


# =========================================================================
# 1. WEAPONS (3)
# =========================================================================
def build_sword(blade_l, blade_r, blade_edge, guard_c1, guard_c2, grip_c, pommel_c, wide=1.0, angle=-42, rune_col=None, out_name="IronSword_Icon.png"):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2

    bw = int(34 * wide)
    top_y = 66
    guard_y = 336

    # Blade outer silhouette
    blade_pts = [(cx, top_y), (cx + bw, top_y + int(44 * wide)), (cx + bw - 3, guard_y), (cx - bw + 3, guard_y), (cx - bw, top_y + int(44 * wide))]
    # Left & right bevels for crisp 3D metallic blade!
    left_pts = [(cx, top_y), (cx, guard_y), (cx - bw + 3, guard_y), (cx - bw, top_y + int(44 * wide))]
    right_pts = [(cx, top_y), (cx + bw, top_y + int(44 * wide)), (cx + bw - 3, guard_y), (cx, guard_y)]
    draw_poly_shaded(im, left_pts, blade_edge, blade_l, outline_w=0)
    draw_poly_shaded(im, right_pts, blade_l, blade_r, outline_w=0)

    # Center fuller groove
    fw = max(6, int(bw * 0.28))
    d.rectangle((cx - fw // 2, top_y + 72, cx + fw // 2, guard_y - 12), fill=blade_r)
    if rune_col is not None:
        # Glowing frost/arcane runes running down the fuller
        for ry in range(top_y + 88, guard_y - 26, 30):
            d.polygon([(cx, ry - 8), (cx + 7, ry), (cx, ry + 8), (cx - 7, ry)], fill=rune_col)
    # Bright blade specular edge
    d.line([(cx - bw + 5, top_y + int(46 * wide)), (cx - bw + 7, guard_y - 14)], fill=(255, 255, 255, 220), width=4)
    d.line(blade_pts + [blade_pts[0]], fill=OUTLINE, width=12, joint="curve")

    # Grip (leather wrapped)
    d.rounded_rectangle((cx - 16, guard_y + 8, cx + 16, guard_y + 92), radius=8, fill=grip_c, outline=OUTLINE, width=11)
    for wy in range(guard_y + 24, guard_y + 86, 17):
        d.line([(cx - 13, wy), (cx + 13, wy - 7)], fill=(28, 18, 12, 180), width=5)

    # Crossguard
    gw = int(76 * (0.95 + 0.18 * wide))
    gpts = [(cx - gw, guard_y - 14), (cx, guard_y - 24), (cx + gw, guard_y - 14),
            (cx + gw - 10, guard_y + 18), (cx, guard_y + 28), (cx - gw + 10, guard_y + 18)]
    draw_poly_shaded(im, gpts, guard_c1, guard_c2, outline_w=11)
    d.line([(cx - gw + 14, guard_y - 6), (cx + gw - 14, guard_y - 6)], fill=(255, 250, 210, 170), width=4)
    # Center crossguard jewel/crest
    d.polygon([(cx, guard_y - 20), (cx + 16, guard_y + 2), (cx, guard_y + 22), (cx - 16, guard_y + 2)],
              fill=pommel_c, outline=OUTLINE, width=7)
    d.ellipse((cx - 5, guard_y - 8, cx + 3, guard_y), fill=(255, 255, 255, 220))

    # Pommel
    py = guard_y + 102
    d.ellipse((cx - 24, py - 20, cx + 24, py + 24), fill=guard_c2, outline=OUTLINE, width=10)
    d.ellipse((cx - 12, py - 9, cx + 12, py + 13), fill=pommel_c)
    d.ellipse((cx - 6, py - 6, cx + 2, py + 1), fill=(255, 255, 255, 220))

    rot = im.rotate(angle, resample=Image.BICUBIC, expand=False)
    glow = (100, 210, 255) if rune_col else None
    finalize(rot, os.path.join(REPO, "Assets/Resources/Weapons", out_name), glow_rgb=glow, glow_radius=18)


# =========================================================================
# 2. POTIONS (4)
# =========================================================================
def build_potion(shape, liq_top, liq_bot, neck_gold, out_name, glow_rgb=None):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2

    # Cork stopper
    d.rounded_rectangle((cx - 32, 68, cx + 32, 128), radius=12, fill=(184, 134, 78, 255), outline=OUTLINE, width=11)
    d.line([(cx - 16, 80), (cx - 16, 112)], fill=(228, 184, 122, 200), width=6)

    # Glass neck
    d.rounded_rectangle((cx - 42, 118, cx + 42, 188), radius=14, fill=(214, 236, 252, 220), outline=OUTLINE, width=11)
    d.rounded_rectangle((cx - 56, 114, cx + 56, 142), radius=12, fill=neck_gold, outline=OUTLINE, width=10)
    d.line([(cx - 38, 124), (cx + 38, 124)], fill=(255, 252, 224, 200), width=4)

    # Bottle body mask
    m_body = Image.new("L", (S, S), 0)
    db = ImageDraw.Draw(m_body)
    if shape == "small":
        bbox = (146, 206, 366, 426)
        db.ellipse(bbox, fill=255)
        liq_y = 296
    elif shape == "medium":
        bbox = (106, 174, 406, 446)
        db.ellipse(bbox, fill=255)
        liq_y = 244
    elif shape == "large":
        pts = [(cx - 52, 174), (cx + 52, 174), (396, 256), (416, 362), (344, 444), (168, 444), (96, 362), (116, 256)]
        db.polygon(pts, fill=255)
        liq_y = 236
    else:  # stamina sleek vial
        bbox = (140, 176, 372, 438)
        db.rounded_rectangle(bbox, radius=96, fill=255)
        liq_y = 244

    # Translucent glass fill
    paste_masked(im, vertical_grad(S, S, (220, 240, 255), (146, 184, 218)), m_body)

    # Liquid mask = body intersect lower half
    m_liq = Image.new("L", (S, S), 0)
    dl = ImageDraw.Draw(m_liq)
    dl.rectangle((0, liq_y, S, S), fill=255)
    m_liq = Image.fromarray(np.minimum(np.array(m_body), np.array(m_liq)), "L")
    paste_masked(im, vertical_grad(S, S, liq_top, liq_bot), m_liq)

    # Liquid meniscus rim highlight
    m_x0, m_x1 = (166, 346) if shape == "small" else ((130, 382) if shape == "large" else (132, 380))
    d.ellipse((m_x0, liq_y - 13, m_x1, liq_y + 18),
              fill=(min(255, liq_top[0] + 45), min(255, liq_top[1] + 55), min(255, liq_top[2] + 55), 220))

    # Crisp bubbles inside liquid
    for bx, by, br in [(cx - 48, 344, 15), (cx + 36, 374, 11), (cx - 10, 310, 9), (cx + 56, 318, 8)]:
        if by - br > liq_y + 6:
            d.ellipse((bx - br, by - br, bx + br, by + br), fill=(255, 255, 255, 165))

    # Glass outline + ornate band for Medium/Large
    if shape == "large":
        pts = [(cx - 52, 174), (cx + 52, 174), (396, 256), (416, 362), (344, 444), (168, 444), (96, 362), (116, 256)]
        d.line(pts + [pts[0]], fill=OUTLINE, width=13, joint="curve")
        # Gold shoulder collar & bottom cradle
        d.rounded_rectangle((cx - 64, 172, cx + 64, 200), radius=10, fill=(242, 192, 68, 255), outline=OUTLINE, width=9)
        d.rounded_rectangle((176, 422, 336, 452), radius=12, fill=(224, 166, 48, 255), outline=OUTLINE, width=9)
    else:
        if shape == "stamina":
            d.rounded_rectangle(bbox, radius=96, outline=OUTLINE, width=13)
        else:
            d.ellipse(bbox, outline=OUTLINE, width=13)
        if shape == "medium":
            # Gold waist band distinguishes Medium clearly from Small
            d.rounded_rectangle((cx - 58, 172, cx + 58, 198), radius=10, fill=(238, 186, 68, 255), outline=OUTLINE, width=9)
            d.rounded_rectangle((cx - 148, 294, cx + 148, 322), radius=10, fill=(238, 186, 68, 255), outline=OUTLINE, width=8)

    # Big glossy glass reflection arc
    d.arc((154 if shape == "small" else 138, 210, 290, 392), start=130, end=230, fill=(255, 255, 255, 225), width=16)
    d.ellipse((178, 232, 206, 260), fill=(255, 255, 255, 210))

    finalize(im, os.path.join(REPO, "Assets/Resources/Items", out_name), glow_rgb=glow_rgb, glow_radius=18)


# =========================================================================
# 3. ARMOR (4)
# =========================================================================
def build_armor(c_top, c_bot, trim_c, gem_c, out_name, scale_pattern=False, leather=False):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2

    # Pauldrons (shoulder pads)
    for side in (-1, 1):
        px = cx + side * 124
        pts = [(cx + side * 52, 114), (px + side * 34, 134), (px + side * 48, 214),
               (cx + side * 86, 234), (cx + side * 62, 174)]
        draw_poly_shaded(im, pts, c_top, c_bot, outline_w=12)
        d.line([(cx + side * 68, 128), (px + side * 26, 146)], fill=trim_c, width=10)

    # Main cuirass silhouette
    body_pts = [(cx - 56, 108), (cx + 56, 108), (cx + 114, 152), (cx + 96, 286),
                (cx + 116, 404), (cx, 442), (cx - 116, 404), (cx - 96, 286), (cx - 114, 152)]
    draw_poly_shaded(im, body_pts, c_top, c_bot, outline_w=13)

    # Neck collar opening
    d.ellipse((cx - 54, 88, cx + 54, 150), fill=(48, 34, 28, 255), outline=OUTLINE, width=10)
    d.arc((cx - 56, 98, cx + 56, 160), start=10, end=170, fill=trim_c, width=10)

    # Optional dragonscale texture
    if scale_pattern:
        for ry in range(180, 390, 34):
            off = 18 if ((ry // 34) % 2) else 0
            for rx in range(cx - 72 + off, cx + 76, 36):
                d.arc((rx - 18, ry - 14, rx + 18, ry + 18), start=10, end=170, fill=(255, 200, 90, 170), width=5)

    # Leather straps & belt vs steel breast ridge
    if leather:
        d.rectangle((cx - 102, 294, cx + 102, 336), fill=(92, 54, 28, 255), outline=OUTLINE, width=9)
        d.rounded_rectangle((cx - 24, 288, cx + 24, 342), radius=8, fill=trim_c, outline=OUTLINE, width=8)
        d.line([(cx - 46, 150), (cx - 46, 292)], fill=(92, 54, 28, 220), width=12)
        d.line([(cx + 46, 150), (cx + 46, 292)], fill=(92, 54, 28, 220), width=12)
    else:
        # Center steel highlight ridge + trim waist
        d.line([(cx, 154), (cx, 434)], fill=(255, 255, 255, 160), width=6)
        d.rectangle((cx - 98, 296, cx + 98, 326), fill=trim_c, outline=OUTLINE, width=8)
        if gem_c:
            d.polygon([(cx, 186), (cx + 24, 224), (cx, 264), (cx - 24, 224)], fill=gem_c, outline=OUTLINE, width=8)
            d.ellipse((cx - 7, 206, cx + 3, 218), fill=(255, 255, 255, 220))

    # Crisp specular streak on left chest
    d.line([(cx - 64, 178), (cx - 54, 264)], fill=(255, 255, 255, 140), width=10)
    finalize(im, os.path.join(REPO, "Assets/Resources/Equipment", out_name), glow_rgb=(255, 120, 40) if scale_pattern else None)


# =========================================================================
# 4. SHIELDS (4)
# =========================================================================
def build_shield(c_top, c_bot, rim_c, emblem_type, out_name, shape="heater", glow_rgb=None):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2

    if shape == "tower":
        pts = [(cx - 122, 86), (cx + 122, 86), (cx + 122, 300), (cx + 76, 402), (cx, 452), (cx - 76, 402), (cx - 122, 300)]
    elif shape == "dragon":
        pts = [(cx - 144, 114), (cx - 88, 86), (cx, 108), (cx + 88, 86), (cx + 144, 114),
               (cx + 128, 286), (cx + 80, 392), (cx, 456), (cx - 80, 392), (cx - 128, 286)]
    else:
        pts = [(cx - 134, 96), (cx + 134, 96), (cx + 128, 256), (cx + 82, 376), (cx, 446), (cx - 82, 376), (cx - 128, 256)]

    # Outer metal rim
    draw_poly_shaded(im, pts, rim_c, (max(0, rim_c[0] - 58), max(0, rim_c[1] - 58), max(0, rim_c[2] - 48)), outline_w=13)
    # Inner face scaled inward
    inner = [(int(cx + (x - cx) * 0.80), int(258 + (y - 258) * 0.80)) for x, y in pts]
    draw_poly_shaded(im, inner, c_top, c_bot, outline_w=8, outline_col=(48, 36, 24, 210))

    if emblem_type == "wood":
        for ox in (-48, 0, 48):
            d.line([(cx + ox, 134), (cx + ox, 392 - abs(ox))], fill=(92, 56, 28, 175), width=5)
        d.ellipse((cx - 32, 216, cx + 32, 280), fill=(196, 206, 218, 255), outline=OUTLINE, width=9)
        d.ellipse((cx - 12, 228, cx + 2, 242), fill=(255, 255, 255, 220))
    elif emblem_type == "cross":
        d.rectangle((cx - 18, 128, cx + 18, 384), fill=rim_c, outline=OUTLINE, width=6)
        d.rectangle((cx - 82, 216, cx + 82, 252), fill=rim_c, outline=OUTLINE, width=6)
    elif emblem_type == "iron":
        d.polygon([(cx, 126), (cx + 104, 126), (cx, 412)], fill=(255, 255, 255, 55))
        d.polygon([(cx, 196), (cx + 34, 246), (cx, 296), (cx - 34, 246)], fill=rim_c, outline=OUTLINE, width=8)
    elif emblem_type == "dragon":
        # Radiant golden crest + flame gem
        d.polygon([(cx, 152), (cx + 74, 240), (cx, 364), (cx - 74, 240)], fill=(255, 212, 74, 255), outline=OUTLINE, width=8)
        d.polygon([(cx, 186), (cx + 42, 240), (cx, 320), (cx - 42, 240)], fill=(255, 92, 34, 255), outline=OUTLINE, width=6)
        d.ellipse((cx - 14, 220, cx + 6, 240), fill=(255, 246, 188, 240))

    # Gloss highlight top-left
    d.line([(inner[0][0] + 18, inner[0][1] + 22), (inner[0][0] + 18, inner[0][1] + 118)], fill=(255, 255, 255, 130), width=10)
    finalize(im, os.path.join(REPO, "Assets/Resources/Equipment", out_name), glow_rgb=glow_rgb)


# =========================================================================
# 5. HELMS (4)
# =========================================================================
def build_helm(style, out_name):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2

    if style == "hood":
        # Mantle cape shoulders at base
        mpts = [(cx - 166, 404), (cx - 122, 318), (cx + 122, 318), (cx + 166, 404), (cx + 88, 434), (cx, 446), (cx - 88, 434)]
        draw_poly_shaded(im, mpts, (148, 98, 58), (82, 48, 26), outline_w=12)
        d.line([(cx - 134, 386), (cx, 420), (cx + 134, 386)], fill=(214, 162, 106, 170), width=6)
        # Sculpted pointed hood cowl
        pts = [(cx - 132, 356), (cx - 118, 196), (cx - 56, 108), (cx, 74), (cx + 56, 108), (cx + 118, 196), (cx + 132, 356), (cx, 386)]
        draw_poly_shaded(im, pts, (176, 124, 78), (96, 58, 32), outline_w=13)
        # Inner dark face opening
        d.ellipse((cx - 72, 174, cx + 72, 350), fill=(40, 26, 18, 255), outline=OUTLINE, width=11)
        # Highlighted hood rim fold & clasp
        d.arc((cx - 94, 146, cx + 94, 344), start=192, end=348, fill=(224, 172, 118, 210), width=11)
        d.line([(cx, 88), (cx, 166)], fill=(72, 42, 22, 170), width=6)
        d.ellipse((cx - 20, 356, cx + 20, 396), fill=(228, 182, 74, 255), outline=OUTLINE, width=8)
    elif style == "iron":
        pts = [(cx - 116, 212), (cx - 76, 112), (cx, 92), (cx + 76, 112), (cx + 116, 212),
               (cx + 118, 388), (cx + 28, 418), (cx - 28, 418), (cx - 118, 388)]
        draw_poly_shaded(im, pts, (214, 224, 238), (110, 122, 142), outline_w=13)
        # Brass brow band
        d.rectangle((cx - 114, 240, cx + 114, 272), fill=(224, 182, 74, 255), outline=OUTLINE, width=9)
        # T-visor dark slit
        d.rectangle((cx - 80, 272, cx + 80, 298), fill=(28, 30, 38, 255))
        d.rectangle((cx - 18, 272, cx + 18, 388), fill=(28, 30, 38, 255))
        d.line([(cx - 64, 132), (cx - 72, 226)], fill=(255, 255, 255, 190), width=12)
    elif style == "knight":
        # Cobalt plume crest
        d.polygon([(cx - 16, 74), (cx + 16, 74), (cx + 58, 144), (cx - 24, 154)], fill=(54, 142, 228, 255), outline=OUTLINE, width=10)
        pts = [(cx - 118, 220), (cx - 82, 118), (cx, 98), (cx + 82, 118), (cx + 118, 220),
               (cx + 114, 380), (cx, 434), (cx - 114, 380)]
        draw_poly_shaded(im, pts, (226, 236, 250), (118, 134, 160), outline_w=13)
        # Visor beak
        vpts = [(cx - 110, 252), (cx + 110, 252), (cx + 98, 344), (cx, 396), (cx - 98, 344)]
        draw_poly_shaded(im, vpts, (186, 200, 222), (96, 112, 138), outline_w=10)
        d.line([(cx - 76, 286), (cx + 76, 286)], fill=(24, 28, 36, 255), width=18)
        d.line([(cx - 62, 138), (cx - 66, 232)], fill=(255, 255, 255, 200), width=12)
        d.ellipse((cx - 14, 212, cx + 14, 240), fill=(246, 202, 82, 255), outline=OUTLINE, width=7)
    else:  # dragon crown helm
        cpts = [(cx - 134, 250), (cx - 156, 112), (cx - 68, 188), (cx, 72), (cx + 68, 188), (cx + 156, 112),
                (cx + 134, 250), (cx + 122, 368), (cx, 424), (cx - 122, 368)]
        draw_poly_shaded(im, cpts, (255, 214, 88), (186, 114, 24), outline_w=13)
        d.rectangle((cx - 124, 260, cx + 124, 346), fill=(156, 28, 38, 255), outline=OUTLINE, width=10)
        d.polygon([(cx, 198), (cx + 34, 258), (cx, 318), (cx - 34, 258)], fill=(255, 62, 84, 255), outline=OUTLINE, width=9)
        d.ellipse((cx - 10, 228, cx + 4, 244), fill=(255, 238, 238, 235))

    finalize(im, os.path.join(REPO, "Assets/Resources/Equipment", out_name), glow_rgb=(255, 190, 60) if style == "dragon" else None)


# =========================================================================
# 6. ACCESSORIES (4)
# =========================================================================
def build_ring(band_top, band_bot, gem_top, gem_bot, out_name, glow_rgb=None):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx, cy = S // 2, 290
    # Outer ring band
    d.ellipse((cx - 128, cy - 118, cx + 128, cy + 134), fill=band_bot, outline=OUTLINE, width=13)
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).ellipse((cx - 120, cy - 110, cx + 120, cy + 126), fill=255)
    paste_masked(im, vertical_grad(S, S, band_top, band_bot), m)
    # Punch inner hole cleanly
    hm = Image.new("L", (S, S), 0)
    ImageDraw.Draw(hm).ellipse((cx - 72, cy - 62, cx + 72, cy + 78), fill=255)
    d.ellipse((cx - 78, cy - 68, cx + 78, cy + 84), fill=OUTLINE)
    arr = np.array(im)
    arr[np.array(hm) > 127, 3] = 0
    im = Image.fromarray(arr, "RGBA")
    d = ImageDraw.Draw(im)
    d.arc((cx - 112, cy - 102, cx + 112, cy + 118), start=190, end=270, fill=(255, 250, 220, 175), width=10)

    # Mounted top gem setting
    gpts = [(cx, 94), (cx + 62, 148), (cx + 42, 204), (cx - 42, 204), (cx - 62, 148)]
    draw_poly_shaded(im, gpts, gem_top, gem_bot, outline_w=11)
    d.polygon([(cx, 108), (cx + 32, 148), (cx, 168), (cx - 32, 148)], fill=(255, 255, 255, 110))
    d.ellipse((cx - 22, 126, cx - 2, 146), fill=(255, 255, 255, 225))

    finalize(im, os.path.join(REPO, "Assets/Resources/Equipment", out_name), glow_rgb=glow_rgb)


def build_pendant(chain_c, gem_top, gem_bot, out_name, is_fang=False, glow_rgb=None):
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Solid thick dark-outlined necklace cord loop (V-shape around gem bail)
    cord_pts = [(cx, 184), (cx - 98, 96), (cx - 72, 70), (cx, 128), (cx + 72, 70), (cx + 98, 96)]
    d.line([(cx - 88, 86), (cx, 174), (cx + 88, 86)], fill=OUTLINE, width=30, joint="curve")
    d.line([(cx - 88, 86), (cx, 174), (cx + 88, 86)], fill=chain_c, width=12, joint="curve")
    for ex in (cx - 88, cx + 88):
        d.ellipse((ex - 14, 72, ex + 14, 100), fill=chain_c, outline=OUTLINE, width=8)
    d.ellipse((cx - 26, 150, cx + 26, 202), fill=chain_c, outline=OUTLINE, width=9)

    if is_fang:
        pts = [(cx - 46, 198), (cx + 46, 198), (cx + 62, 286), (cx, 444), (cx - 62, 286)]
    else:
        pts = [(cx, 186), (cx + 92, 306), (cx, 446), (cx - 92, 306)]
    draw_poly_shaded(im, pts, gem_top, gem_bot, outline_w=13)
    d.polygon([(cx, pts[0][1] + 28), (cx + 34, 304), (cx, 354), (cx - 34, 304)], fill=(255, 255, 255, 100))
    d.ellipse((cx - 26, 256, cx - 4, 280), fill=(255, 255, 255, 230))

    finalize(im, os.path.join(REPO, "Assets/Resources/Equipment", out_name), glow_rgb=glow_rgb)


# =========================================================================
# 7. GARDEN / FARM ITEMS (7)
# =========================================================================
def build_carrot():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Leafy green tops
    for ang, lcol in [(-32, (64, 168, 56)), (0, (92, 202, 74)), (32, (52, 148, 48))]:
        lf = new_layer()
        dl = ImageDraw.Draw(lf)
        dl.ellipse((cx - 26, 52, cx + 26, 178), fill=lcol, outline=OUTLINE, width=10)
        dl.line([(cx, 72), (cx, 168)], fill=(158, 234, 124, 190), width=5)
        im.alpha_composite(lf.rotate(ang, center=(cx, 176), resample=Image.BICUBIC))
    # Carrot body
    pts = [(cx - 68, 170), (cx + 68, 170), (cx + 42, 316), (cx, 448), (cx - 42, 316)]
    draw_poly_shaded(im, pts, (255, 158, 56), (218, 92, 24), outline_w=13)
    for ry, rw in [(216, 46), (272, 36), (332, 24), (382, 14)]:
        d.line([(cx - rw, ry), (cx + rw // 2, ry)], fill=(168, 66, 18, 190), width=7)
    d.line([(cx - 38, 194), (cx - 18, 344)], fill=(255, 224, 148, 175), width=11)
    rot = im.rotate(-34, resample=Image.BICUBIC, expand=False)
    finalize(rot, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_carrot.png"))


def build_strawberry():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Berry body
    pts = [(cx - 118, 196), (cx, 166), (cx + 118, 196), (cx + 106, 306), (cx + 52, 408), (cx, 444),
           (cx - 52, 408), (cx - 106, 306)]
    draw_poly_shaded(im, pts, (255, 76, 86), (192, 24, 42), outline_w=13)
    # Golden seeds
    for sx, sy in [(cx-52, 248), (cx, 256), (cx+52, 248), (cx-68, 308), (cx-22, 316), (cx+26, 312), (cx+68, 302), (cx-36, 370), (cx+12, 376), (cx+44, 362)]:
        d.ellipse((sx - 7, sy - 10, sx + 7, sy + 10), fill=(255, 226, 118, 255))
    # Gloss highlight
    d.arc((cx - 94, 210, cx + 10, 340), start=140, end=225, fill=(255, 206, 206, 195), width=16)
    # Green calyx crown + stem
    d.rounded_rectangle((cx - 12, 86, cx + 12, 162), radius=10, fill=(108, 166, 56, 255), outline=OUTLINE, width=9)
    for lx, ly, rx in [(cx - 88, 186, -42), (cx - 42, 206, -18), (cx + 42, 206, 18), (cx + 88, 186, 42)]:
        d.polygon([(cx, 152), (lx, ly - 16), (lx + rx // 2, ly + 18), (cx, 192)], fill=(78, 186, 64, 255), outline=OUTLINE, width=10)
    finalize(im, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_strawberry.png"))


def build_apple():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Stem & leaf
    d.line([(cx, 168), (cx + 12, 92)], fill=OUTLINE, width=24)
    d.line([(cx, 168), (cx + 12, 92)], fill=(122, 76, 38, 255), width=12)
    lpts = [(cx + 8, 128), (cx + 76, 86), (cx + 132, 112), (cx + 88, 162)]
    draw_poly_shaded(im, lpts, (124, 218, 86), (54, 148, 48), outline_w=11)
    # Apple body (two plump overlapping lobes)
    m = Image.new("L", (S, S), 0)
    dm = ImageDraw.Draw(m)
    dm.ellipse((110, 158, cx + 38, 434), fill=255)
    dm.ellipse((cx - 38, 158, 402, 434), fill=255)
    paste_masked(im, vertical_grad(S, S, (255, 86, 68), (186, 22, 28)), m)
    # Subtle inner dip shadow at stem
    d.arc((cx - 56, 154, cx + 56, 206), start=15, end=165, fill=(130, 18, 22, 180), width=10)
    # Outline lobes cleanly
    d.arc((110, 158, cx + 38, 434), start=82, end=312, fill=OUTLINE, width=13)
    d.arc((cx - 38, 158, 402, 434), start=228, end=98, fill=OUTLINE, width=13)
    # Gloss specular
    d.arc((144, 196, 286, 358), start=138, end=222, fill=(255, 220, 208, 210), width=18)
    d.ellipse((166, 222, 192, 250), fill=(255, 248, 240, 230))
    finalize(im, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_garden_apple.png"))


def build_wheat():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    for ang in (-24, 0, 24):
        st = new_layer()
        ds = ImageDraw.Draw(st)
        ds.line([(cx, 444), (cx, 178)], fill=OUTLINE, width=20)
        ds.line([(cx, 444), (cx, 178)], fill=(214, 166, 52, 255), width=10)
        for ky in range(106, 266, 34):
            for side in (-1, 1):
                ds.ellipse((cx + (side * 22) - 18, ky - 14, cx + (side * 22) + 18, ky + 14),
                           fill=(252, 208, 86, 255), outline=OUTLINE, width=8)
                ds.arc((cx + (side * 22) - 12, ky - 10, cx + (side * 22) + 12, ky + 10),
                       start=190, end=340, fill=(255, 244, 186, 200), width=4)
        ds.ellipse((cx - 16, 66, cx + 16, 114), fill=(255, 220, 96, 255), outline=OUTLINE, width=8)
        im.alpha_composite(st.rotate(ang, center=(cx, 386), resample=Image.BICUBIC))
    # Red twine bow tying sheaf
    d.rounded_rectangle((cx - 56, 336, cx + 56, 376), radius=14, fill=(198, 52, 48, 255), outline=OUTLINE, width=10)
    finalize(im, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_golden_wheat.png"))


def build_berries():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Organic curved leaves behind cluster
    for ang, lcol in [(-50, (78, 186, 68)), (50, (66, 168, 58))]:
        lf = new_layer()
        dl = ImageDraw.Draw(lf)
        dl.ellipse((cx - 44, 52, cx + 44, 196), fill=lcol, outline=OUTLINE, width=11)
        dl.line([(cx, 78), (cx, 182)], fill=(158, 234, 124, 195), width=6)
        im.alpha_composite(lf.rotate(ang, center=(cx, 188), resample=Image.BICUBIC))
    # 3 plump glossy ruby berries
    for bx, by, br in [(cx - 72, 306, 74), (cx + 72, 306, 74), (cx, 232, 76), (cx, 344, 72)]:
        m = Image.new("L", (S, S), 0)
        ImageDraw.Draw(m).ellipse((bx - br, by - br, bx + br, by + br), fill=255)
        paste_masked(im, vertical_grad(S, S, (255, 76, 104), (168, 18, 42)), m)
        d.ellipse((bx - br, by - br, bx + br, by + br), outline=OUTLINE, width=12)
        d.ellipse((bx - br // 2, by - br // 2, bx - br // 6, by - br // 6), fill=(255, 224, 232, 225))
    finalize(im, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_red_berry.png"))


def build_crystal_herb():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Luminous jade leaves framing base
    for pts in [
        [(cx, 398), (cx - 134, 294), (cx - 104, 222), (cx - 18, 308)],
        [(cx, 398), (cx + 134, 294), (cx + 104, 222), (cx + 18, 308)],
    ]:
        draw_poly_shaded(im, pts, (108, 242, 218), (28, 148, 138), outline_w=11)
    # Tall faceted cyan crystal blossom
    left_p = [(cx, 72), (cx, 412), (cx - 88, 296)]
    right_p = [(cx, 72), (cx + 88, 296), (cx, 412)]
    draw_poly_shaded(im, left_p, (218, 255, 255), (68, 206, 236), outline_w=0)
    draw_poly_shaded(im, right_p, (112, 232, 255), (34, 134, 188), outline_w=0)
    d.line([(cx, 72), (cx + 88, 296), (cx, 412), (cx - 88, 296), (cx, 72)], fill=OUTLINE, width=12, joint="curve")
    d.line([(cx, 88), (cx, 396)], fill=(255, 255, 255, 195), width=6)
    # Sparkle stars
    for sx, sy, r in [(cx - 108, 146, 24), (cx + 114, 196, 18)]:
        d.polygon([(sx, sy - r), (sx + r // 4, sy - r // 4), (sx + r, sy), (sx + r // 4, sy + r // 4),
                   (sx, sy + r), (sx - r // 4, sy + r // 4), (sx - r, sy), (sx - r // 4, sy - r // 4)],
                  fill=(232, 255, 255, 235))
    finalize(im, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_crystal_herb.png"), glow_rgb=(72, 238, 255), glow_radius=24)


def build_lotus():
    im = new_layer()
    d = ImageDraw.Draw(im)
    cx = S // 2
    # Jade lily pad base
    d.ellipse((86, 290, 426, 428), fill=(52, 168, 108, 255), outline=OUTLINE, width=12)
    d.arc((114, 304, 398, 408), start=180, end=360, fill=(116, 224, 152, 190), width=8)
    # Back layered pink petals
    for ang, hgt, wid in [(-54, 160, 56), (54, 160, 56), (-26, 190, 62), (26, 190, 62)]:
        pt = new_layer()
        dp = ImageDraw.Draw(pt)
        pts = [(cx, 326), (cx - wid, 326 - hgt // 2), (cx, 326 - hgt), (cx + wid, 326 - hgt // 2)]
        draw_poly_shaded(pt, pts, (255, 214, 232), (232, 108, 158), outline_w=10)
        im.alpha_composite(pt.rotate(ang, center=(cx, 326), resample=Image.BICUBIC))
    # Center front lotus petal
    cpts = [(cx, 336), (cx - 64, 214), (cx, 106), (cx + 64, 214)]
    draw_poly_shaded(im, cpts, (255, 234, 244), (244, 128, 174), outline_w=11)
    # Golden core
    d.ellipse((cx - 46, 286, cx + 46, 352), fill=(255, 214, 72, 255), outline=OUTLINE, width=9)
    # Morning dewdrop
    d.ellipse((cx + 76, 336, cx + 114, 374), fill=(182, 242, 255, 235), outline=OUTLINE, width=6)
    d.ellipse((cx + 84, 344, cx + 98, 358), fill=(255, 255, 255, 240))
    finalize(im, os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_lotus_dew.png"), glow_rgb=(255, 176, 214), glow_radius=20)


def main():
    # Weapons (3)
    build_sword((214, 224, 238), (118, 130, 148), (246, 250, 255), (186, 196, 212), (98, 108, 124),
                (128, 80, 44), (176, 186, 202), wide=1.0, out_name="IronSword_Icon.png")
    build_sword((234, 242, 252), (132, 150, 176), (255, 255, 255), (250, 206, 86), (176, 120, 32),
                (44, 68, 122), (76, 176, 255), wide=0.90, out_name="SteelLongsword_Icon.png")
    build_sword((206, 244, 255), (72, 136, 188), (244, 255, 255), (224, 234, 250), (116, 134, 168),
                (156, 34, 42), (96, 232, 255), wide=1.35, rune_col=(186, 252, 255, 245), out_name="WolfKingGreatsword_Icon.png")

    # Potions (4)
    build_potion("small", (255, 96, 104), (176, 20, 36), (214, 174, 78, 255), "Potion_Small_Icon.png")
    build_potion("medium", (255, 74, 92), (156, 14, 34), (234, 188, 72, 255), "Potion_Medium_Icon.png")
    build_potion("large", (255, 86, 128), (152, 12, 48), (255, 214, 86, 255), "Potion_Large_Icon.png", glow_rgb=(255, 72, 112))
    build_potion("stamina", (86, 244, 156), (22, 142, 76), (224, 198, 104, 255), "Potion_Stamina_Icon.png", glow_rgb=(72, 240, 148))

    # Armor (4)
    build_armor((172, 118, 72), (104, 62, 32), (224, 176, 78, 255), None, "leather_armor_Icon.png", leather=True)
    build_armor((214, 224, 238), (112, 124, 144), (234, 198, 92, 255), None, "iron_cuirass_Icon.png")
    build_armor((232, 242, 255), (108, 134, 174), (250, 206, 86, 255), (68, 182, 255, 255), "steel_plate_Icon.png")
    build_armor((216, 48, 48), (118, 18, 28), (252, 204, 78, 255), (255, 218, 74, 255), "dragonscale_armor_Icon.png", scale_pattern=True)

    # Shields (4)
    build_shield((176, 124, 74), (106, 66, 32), (192, 202, 218), "wood", "wood_buckler_Icon.png")
    build_shield((212, 224, 240), (112, 126, 148), (238, 196, 84), "iron", "iron_shield_Icon.png")
    build_shield((64, 208, 128), (22, 112, 72), (250, 206, 84), "cross", "emerald_tower_shield_Icon.png", shape="tower", glow_rgb=(54, 218, 134))
    build_shield((214, 38, 48), (108, 16, 28), (255, 208, 78), "dragon", "aegis_dragon_shield_Icon.png", shape="dragon", glow_rgb=(255, 138, 48))

    # Helms (4)
    build_helm("hood", "leather_hood_Icon.png")
    build_helm("iron", "iron_helm_Icon.png")
    build_helm("knight", "knight_visor_Icon.png")
    build_helm("dragon", "dragon_crown_helm_Icon.png")

    # Accessories (4)
    build_ring((236, 152, 92), (156, 78, 36), (86, 240, 148), (22, 148, 76), "copper_ring_Icon.png")
    build_pendant((214, 228, 246), (206, 248, 255), (56, 166, 232), "wolf_fang_pendant_Icon.png", is_fang=True, glow_rgb=(96, 216, 255))
    build_pendant((252, 208, 86), (96, 248, 186), (22, 152, 98), "jade_amulet_Icon.png", is_fang=False, glow_rgb=(72, 242, 176))
    build_ring((255, 218, 92), (186, 124, 26), (255, 86, 98), (178, 18, 38), "dragon_heart_ring_Icon.png", glow_rgb=(255, 86, 98))

    # Garden / Farm (7)
    build_carrot()
    build_strawberry()
    build_apple()
    build_wheat()
    build_berries()
    build_crystal_herb()
    build_lotus()

    # Contact sheet preview of ALL 31 icons (including RoomKey_Icon.png)
    import glob
    paths = sorted(set(
        glob.glob(os.path.join(REPO, "Assets/Resources/Items/*.png")) +
        glob.glob(os.path.join(REPO, "Assets/Resources/Equipment/*.png")) +
        glob.glob(os.path.join(REPO, "Assets/Resources/Weapons/*.png")) +
        glob.glob(os.path.join(REPO, "Assets/Resources/FantasiaGarden/icon_*.png"))
    ))
    cols, cell = 6, 120
    rows = (len(paths) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (22, 26, 36, 255))
    dr = ImageDraw.Draw(sheet)
    for i, p in enumerate(paths):
        x, y = (i % cols) * cell, (i // cols) * cell
        dr.rectangle((x + 6, y + 6, x + cell - 6, y + cell - 24), fill=(36, 42, 56, 255), outline=(120, 140, 175, 255), width=1)
        im = Image.open(p).convert("RGBA")
        im.thumbnail((84, 80), Image.LANCZOS)
        sheet.alpha_composite(im, (x + (cell - im.width) // 2, y + 10 + (80 - im.height) // 2))
        nm = os.path.basename(p).replace(".png", "").replace("_Icon", "").replace("icon_", "")
        dr.text((x + 7, y + cell - 20), nm[:16], fill=(235, 240, 250, 255))
    out_sheet = "/home/pc/.gemini/antigravity/brain/1faad83d-1de9-4954-a2aa-f1fea6d820cc/scratch/new_item_icons.png"
    sheet.save(out_sheet)
    print(f"Generated 30 icons + RoomKey = {len(paths)} total; saved preview: {out_sheet}")


if __name__ == "__main__":
    main()
