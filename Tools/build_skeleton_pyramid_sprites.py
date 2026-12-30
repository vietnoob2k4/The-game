#!/usr/bin/env python3
"""
High-detail 2x-supersampled 2.5D isometric RPG sprite generator for:
1. Remade monumental Great Golden Pyramid (Assets/Sprites/FantasiaDesert/desert_pyramid.png)
2. Skeleton Bone Citadel Interior (Assets/Resources/FantasiaSkeletonCastle/)
3. Great Pyramid Interior (Assets/Resources/FantasiaPyramidInterior/)

All isometric floor tiles (128x80, pivot 0.5, 0.6), carpets (128x66, pivot 0.5, 0.5),
walls (136x212, pivot 0.5, 0.1816), and doors (128x199, pivot 0.5, 0.1809) lock
pixel-perfectly edge-to-edge with FantasiaCastleInteriorMap25D / FantasiaPrisonMap25D.
"""
import math
import os
import random
import shutil
from PIL import Image, ImageDraw, ImageFilter

REPO = "/home/pc/My project"
DESERT_PYRAMID_OUT = os.path.join(REPO, "Assets/Sprites/FantasiaDesert/desert_pyramid.png")
SKEL_DIR = os.path.join(REPO, "Assets/Resources/FantasiaSkeletonCastle")
PYR_DIR = os.path.join(REPO, "Assets/Resources/FantasiaPyramidInterior")
os.makedirs(SKEL_DIR, exist_ok=True)
os.makedirs(PYR_DIR, exist_ok=True)

# ----------------------------------------------------------------------
# SHARED RENDER HELPERS (2x supersampling + procedural stone grain)
# ----------------------------------------------------------------------
def clamp(v, lo=0, hi=255):
    return max(lo, min(hi, int(round(v))))

def shade(rgb, f):
    return (clamp(rgb[0] * f), clamp(rgb[1] * f), clamp(rgb[2] * f))

def blend(c1, c2, t):
    return (
        clamp(c1[0] * (1 - t) + c2[0] * t),
        clamp(c1[1] * (1 - t) + c2[1] * t),
        clamp(c1[2] * (1 - t) + c2[2] * t),
    )

def rgba(rgb, a=255):
    return (rgb[0], rgb[1], rgb[2], a)

def add_grain(im, seed=1, strength=10, mask_alpha_min=200):
    rng = random.Random(seed)
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a >= mask_alpha_min:
                d = rng.randint(-strength, strength)
                px[x, y] = (clamp(r + d), clamp(g + d), clamp(b + d), a)
    return im

def finish(im_2x, out_w, out_h):
    return im_2x.resize((out_w, out_h), Image.LANCZOS)

def draw_iso_box(dr, cx, by, rx, ry, h, top_c, left_c, right_c, outline=(36, 28, 22, 255), lw=2):
    """Draws a crisp 2:1 isometric prism anchored at bottom-front corner (cx, by)."""
    # Bottom diamond corners: B=(cx, by), L=(cx-rx, by-ry), T=(cx, by-2*ry), R=(cx+rx, by-ry)
    b = (cx, by)
    l = (cx - rx, by - ry)
    r = (cx + rx, by - ry)
    # Top diamond shifted up by h
    bt = (cx, by - h)
    lt = (cx - rx, by - ry - h)
    tt = (cx, by - 2 * ry - h)
    rt = (cx + rx, by - ry - h)
    dr.polygon([l, b, bt, lt], fill=left_c, outline=outline)
    dr.polygon([b, r, rt, bt], fill=right_c, outline=outline)
    dr.polygon([lt, bt, rt, tt], fill=top_c, outline=outline)
    # Crisp edge lines
    for p1, p2 in [(l, b), (b, r), (l, lt), (b, bt), (r, rt), (lt, bt), (bt, rt), (rt, tt), (tt, lt)]:
        dr.line([p1, p2], fill=outline, width=lw)

def draw_flame(im, cx, by, w_r, h_r, outer_c, mid_c, core_c, glow_c):
    """Layered luminous multi-tongue flame with soft halo."""
    glow = Image.new("RGBA", im.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([cx - w_r * 1.65, by - h_r * 1.25, cx + w_r * 1.65, by + h_r * 0.35], fill=rgba(glow_c, 95))
    glow = glow.filter(ImageFilter.GaussianBlur(max(2, int(w_r * 0.45))))
    im.alpha_composite(glow)

    dr = ImageDraw.Draw(im)
    # Outer tongues
    pts_outer = [
        (cx - w_r * 0.95, by),
        (cx - w_r * 1.05, by - h_r * 0.42),
        (cx - w_r * 0.55, by - h_r * 0.72),
        (cx - w_r * 0.65, by - h_r * 0.92),
        (cx - w_r * 0.15, by - h_r * 0.78),
        (cx + w_r * 0.05, by - h_r * 1.25),
        (cx + w_r * 0.32, by - h_r * 0.78),
        (cx + w_r * 0.72, by - h_r * 0.98),
        (cx + w_r * 0.62, by - h_r * 0.58),
        (cx + w_r * 1.02, by - h_r * 0.38),
        (cx + w_r * 0.90, by),
        (cx, by + h_r * 0.12),
    ]
    dr.polygon(pts_outer, fill=rgba(outer_c, 245))
    pts_mid = [
        (cx - w_r * 0.62, by - h_r * 0.04),
        (cx - w_r * 0.68, by - h_r * 0.42),
        (cx - w_r * 0.28, by - h_r * 0.68),
        (cx + w_r * 0.02, by - h_r * 0.98),
        (cx + w_r * 0.35, by - h_r * 0.62),
        (cx + w_r * 0.66, by - h_r * 0.36),
        (cx + w_r * 0.58, by - h_r * 0.04),
        (cx, by + h_r * 0.06),
    ]
    dr.polygon(pts_mid, fill=rgba(mid_c, 250))
    pts_core = [
        (cx - w_r * 0.32, by - h_r * 0.08),
        (cx - w_r * 0.28, by - h_r * 0.38),
        (cx, by - h_r * 0.68),
        (cx + w_r * 0.28, by - h_r * 0.36),
        (cx + w_r * 0.30, by - h_r * 0.08),
    ]
    dr.polygon(pts_core, fill=rgba(core_c, 255))

def draw_iso_floor_tile(base_rgb, accent_rgb, mortar_rgb, edge_l_rgb, edge_r_rgb,
                        outline_rgb, pattern="stone", seed=1, glow_rgb=None):
    """Exact 128x80 isometric floor tile (rendered 256x160 -> 128x80), pivot (0.5, 0.6)."""
    W, H = 256, 160
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    # Diamond vertices at 2x: top(128, 2), right(254, 65), bot(128, 128), left(2, 65)
    top, right, bot, left = (128, 2), (254, 65), (128, 128), (2, 65)
    slab_d = 14
    bot2 = (128, 128 + slab_d)
    left2 = (2, 65 + slab_d)
    right2 = (254, 65 + slab_d)

    # Slab thickness sides
    dr.polygon([left, bot, bot2, left2], fill=rgba(edge_l_rgb))
    dr.polygon([bot, right, right2, bot2], fill=rgba(edge_r_rgb))
    # Top face
    dr.polygon([top, right, bot, left], fill=rgba(base_rgb))

    # Pattern mask clipped to top diamond
    pat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pdr = ImageDraw.Draw(pat)
    rng = random.Random(seed)

    def iso_pt(u, v):
        # u,v in [0..1] across diamond
        x = top[0] + (u - v) * 126
        y = top[1] + (u + v) * 63
        return (x, y)

    if pattern == "stone":
        # 2x2 subtle ashlar stone paving with slight per-block tone variation
        for iu in range(2):
            for iv in range(2):
                u0, u1 = iu * 0.5, (iu + 1) * 0.5
                v0, v1 = iv * 0.5, (iv + 1) * 0.5
                f = 0.94 + rng.random() * 0.12
                c = shade(base_rgb, f)
                poly = [iso_pt(u0, v0), iso_pt(u1, v0), iso_pt(u1, v1), iso_pt(u0, v1)]
                pdr.polygon(poly, fill=rgba(c), outline=rgba(mortar_rgb, 180))
                # Inner highlight edge
                pdr.line([iso_pt(u0 + 0.04, v0 + 0.04), iso_pt(u1 - 0.04, v0 + 0.04)], fill=rgba(shade(c, 1.15), 160), width=2)
                pdr.line([iso_pt(u0 + 0.04, v0 + 0.04), iso_pt(u0 + 0.04, v1 - 0.04)], fill=rgba(shade(c, 1.10), 140), width=2)
        # Subtle cracks
        for _ in range(3):
            u, v = rng.uniform(0.15, 0.85), rng.uniform(0.15, 0.85)
            p1 = iso_pt(u, v)
            p2 = iso_pt(u + rng.uniform(-0.12, 0.12), v + rng.uniform(-0.12, 0.12))
            pdr.line([p1, p2], fill=rgba(mortar_rgb, 140), width=2)
    elif pattern == "border":
        # Outer dark frame + ornate inlaid inner trim band
        pdr.polygon([iso_pt(0.06, 0.06), iso_pt(0.94, 0.06), iso_pt(0.94, 0.94), iso_pt(0.06, 0.94)],
                    fill=rgba(shade(base_rgb, 0.88)), outline=rgba(accent_rgb, 240))
        pdr.polygon([iso_pt(0.15, 0.15), iso_pt(0.85, 0.15), iso_pt(0.85, 0.85), iso_pt(0.15, 0.85)],
                    fill=rgba(base_rgb), outline=rgba(mortar_rgb, 220))
        # Corner rivets / inlaid squares
        for cu, cv in [(0.18, 0.18), (0.82, 0.18), (0.18, 0.82), (0.82, 0.82)]:
            pdr.polygon([iso_pt(cu - 0.05, cv), iso_pt(cu, cv - 0.05), iso_pt(cu + 0.05, cv), iso_pt(cu, cv + 0.05)],
                        fill=rgba(accent_rgb))
    elif pattern == "dais":
        # Grand diamond medallion dais tile with inlaid filigree
        pdr.polygon([iso_pt(0.05, 0.05), iso_pt(0.95, 0.05), iso_pt(0.95, 0.95), iso_pt(0.05, 0.95)],
                    fill=rgba(shade(base_rgb, 0.92)), outline=rgba(accent_rgb, 245))
        pdr.polygon([iso_pt(0.5, 0.12), iso_pt(0.88, 0.5), iso_pt(0.5, 0.88), iso_pt(0.12, 0.5)],
                    fill=rgba(accent_rgb, 210), outline=rgba(mortar_rgb, 230))
        pdr.polygon([iso_pt(0.5, 0.24), iso_pt(0.76, 0.5), iso_pt(0.5, 0.76), iso_pt(0.24, 0.5)],
                    fill=rgba(shade(base_rgb, 1.12)), outline=rgba(accent_rgb, 255))
        if glow_rgb:
            pdr.polygon([iso_pt(0.5, 0.36), iso_pt(0.64, 0.5), iso_pt(0.5, 0.64), iso_pt(0.36, 0.5)],
                        fill=rgba(glow_rgb, 235))

    # Clip pattern to top diamond
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).polygon([top, right, bot, left], fill=255)
    im.paste(pat, (0, 0), mask)

    add_grain(im, seed=seed + 99, strength=6)

    # Crisp bevels & outline
    dr = ImageDraw.Draw(im)
    dr.line([top, left], fill=rgba(shade(base_rgb, 1.22), 200), width=2)
    dr.line([top, right], fill=rgba(shade(base_rgb, 1.16), 190), width=2)
    for a, b in [(top, right), (right, bot), (bot, left), (left, top),
                 (left, left2), (bot, bot2), (right, right2), (left2, bot2), (bot2, right2)]:
        dr.line([a, b], fill=rgba(outline_rgb, 235), width=2)

    return finish(im, 128, 80)

def draw_iso_carpet_tile(main_rgb, border_rgb, trim_rgb, motif_rgb, seed=1):
    """Exact 128x66 seamless isometric royal carpet tile (256x132 -> 128x66), pivot (0.5, 0.5)."""
    W, H = 256, 132
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    top, right, bot, left = (128, 3), (254, 66), (128, 129), (2, 66)

    def iso_pt(u, v):
        return (top[0] + (u - v) * 126, top[1] + (u + v) * 63)

    dr.polygon([top, right, bot, left], fill=rgba(main_rgb))
    # Outer ornate border band
    dr.polygon([iso_pt(0.06, 0.06), iso_pt(0.94, 0.06), iso_pt(0.94, 0.94), iso_pt(0.06, 0.94)],
               fill=rgba(border_rgb))
    dr.polygon([iso_pt(0.13, 0.13), iso_pt(0.87, 0.13), iso_pt(0.87, 0.87), iso_pt(0.13, 0.87)],
               fill=rgba(trim_rgb))
    dr.polygon([iso_pt(0.19, 0.19), iso_pt(0.81, 0.19), iso_pt(0.81, 0.81), iso_pt(0.19, 0.81)],
               fill=rgba(main_rgb))
    # Center royal diamond emblem
    dr.polygon([iso_pt(0.5, 0.28), iso_pt(0.72, 0.5), iso_pt(0.5, 0.72), iso_pt(0.28, 0.5)],
               fill=rgba(trim_rgb))
    dr.polygon([iso_pt(0.5, 0.36), iso_pt(0.64, 0.5), iso_pt(0.5, 0.64), iso_pt(0.36, 0.5)],
               fill=rgba(motif_rgb))
    add_grain(im, seed=seed, strength=5)
    dr = ImageDraw.Draw(im)
    for a, b in [(top, right), (right, bot), (bot, left), (left, top)]:
        dr.line([a, b], fill=rgba(shade(main_rgb, 0.45), 230), width=2)
    return finish(im, 128, 66)

def draw_iso_wall_se(stone_rgb, mortar_rgb, trim_rgb, accent_rgb, outline_rgb,
                     variant="banner", theme="skeleton", seed=1):
    """
    Exact 136x212 (2x: 272x424) isometric wall along SW->NE (SE-facing left wall),
    matching castle_wall_se.png geometry:
      bottom-left (10, 412) -> bottom-right (262, 286)
      top-left    (10, 138) -> top-right    (262, 12)
    Mirror horizontally for wall_sw!
    """
    W, H = 272, 424
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)

    # Coordinate mapper: u in [0..1] along wall (left->right), v in [0..1] (top->bottom)
    def wp(u, v):
        x = 10 + u * 252
        y_top = 138 - u * 126
        y = y_top + v * 274
        return (x, y)

    # Top beveled coping cap (thickness 12px along NW edge)
    cap_pts = [wp(0, 0), wp(1, 0), (wp(1, 0)[0], wp(1, 0)[1] + 18), (wp(0, 0)[0], wp(0, 0)[1] + 18)]
    # Main stone wall body
    body_pts = [wp(0, 0), wp(1, 0), wp(1, 1), wp(0, 1)]
    dr.polygon(body_pts, fill=rgba(stone_rgb))

    # Draw weathered ashlar masonry courses (8 rows x 4 bricks staggered)
    rng = random.Random(seed)
    rows = 8
    for r in range(rows):
        v0 = 0.06 + r * (0.82 / rows)
        v1 = 0.06 + (r + 1) * (0.82 / rows)
        cols = 4
        offset = 0.12 if r % 2 == 1 else 0.0
        for c in range(-1, cols + 1):
            u0 = max(0.0, c / cols + offset)
            u1 = min(1.0, (c + 1) / cols + offset)
            if u1 <= u0 + 0.01:
                continue
            f = 0.90 + rng.random() * 0.20
            # Slightly darker toward bottom for ambient occlusion
            ao = 1.0 - (r / rows) * 0.14
            bc = shade(stone_rgb, f * ao)
            dr.polygon([wp(u0, v0), wp(u1, v0), wp(u1, v1), wp(u0, v1)],
                       fill=rgba(bc), outline=rgba(mortar_rgb, 210))
            # Top-edge bevel highlight on brick
            dr.line([wp(u0 + 0.01, v0 + 0.008), wp(u1 - 0.01, v0 + 0.008)],
                    fill=rgba(shade(bc, 1.18), 150), width=2)

    # Top stone cornice + plinth base molding
    dr.polygon(cap_pts, fill=rgba(shade(stone_rgb, 1.24)), outline=rgba(outline_rgb))
    dr.polygon([wp(0, 0.87), wp(1, 0.87), wp(1, 1.0), wp(0, 1.0)],
               fill=rgba(shade(stone_rgb, 0.72)), outline=rgba(outline_rgb))
    # Decorative frieze band near top & lower dado
    dr.polygon([wp(0, 0.08), wp(1, 0.08), wp(1, 0.14), wp(0, 0.14)],
               fill=rgba(trim_rgb), outline=rgba(outline_rgb))
    dr.polygon([wp(0, 0.82), wp(1, 0.82), wp(1, 0.87), wp(0, 0.87)],
               fill=rgba(trim_rgb), outline=rgba(outline_rgb))

    # Theme-specific decorative frieze details
    if theme == "pyramid":
        # Turquoise & gold repeating Egyptian dentil pattern along upper & lower frieze
        for k in range(10):
            u0 = 0.03 + k * 0.095
            u1 = u0 + 0.06
            col = accent_rgb if k % 2 == 0 else (238, 194, 78)
            dr.polygon([wp(u0, 0.09), wp(u1, 0.09), wp(u1, 0.13), wp(u0, 0.13)], fill=rgba(col))
            dr.polygon([wp(u0, 0.83), wp(u1, 0.83), wp(u1, 0.86), wp(u0, 0.86)], fill=rgba(col))

    # Variant artwork
    if variant == "banner" and theme == "skeleton":
        # Gothic vertical bone rib pilaster + tattered crimson skull banner
        dr.polygon([wp(0.46, 0.14), wp(0.54, 0.14), wp(0.54, 0.82), wp(0.46, 0.82)],
                   fill=rgba((188, 178, 156)), outline=rgba(outline_rgb))
        # Banner crossbar
        dr.line([wp(0.28, 0.21), wp(0.72, 0.21)], fill=rgba((212, 170, 74)), width=6)
        # Tattered crimson banner
        bpts = [wp(0.32, 0.22), wp(0.68, 0.22), wp(0.68, 0.62), wp(0.58, 0.68),
                wp(0.50, 0.74), wp(0.42, 0.67), wp(0.32, 0.63)]
        dr.polygon(bpts, fill=rgba(accent_rgb), outline=rgba(outline_rgb))
        # Gold inner trim
        dr.line([wp(0.36, 0.26), wp(0.64, 0.26)], fill=rgba((214, 174, 82)), width=3)
        # Ivory skull emblem on banner
        sc = wp(0.50, 0.44)
        dr.ellipse([sc[0] - 18, sc[1] - 18, sc[0] + 18, sc[1] + 12], fill=(224, 214, 192, 255), outline=rgba(outline_rgb), width=2)
        dr.rectangle([sc[0] - 9, sc[1] + 7, sc[0] + 9, sc[1] + 18], fill=(214, 204, 182, 255), outline=rgba(outline_rgb), width=2)
        dr.ellipse([sc[0] - 11, sc[1] - 6, sc[0] - 3, sc[1] + 3], fill=(42, 18, 24, 255))
        dr.ellipse([sc[0] + 3, sc[1] - 6, sc[0] + 11, sc[1] + 3], fill=(42, 18, 24, 255))

    elif variant == "window" and theme == "skeleton":
        # Pointed gothic lancet window glowing with icy-cyan moonlight!
        # Frame
        arch_outer = [wp(0.24, 0.74), wp(0.24, 0.36), wp(0.35, 0.23), wp(0.50, 0.17),
                      wp(0.65, 0.23), wp(0.76, 0.36), wp(0.76, 0.74)]
        arch_inner = [wp(0.30, 0.70), wp(0.30, 0.38), wp(0.39, 0.27), wp(0.50, 0.22),
                      wp(0.61, 0.27), wp(0.70, 0.38), wp(0.70, 0.70)]
        dr.polygon(arch_outer, fill=rgba(shade(stone_rgb, 0.58)), outline=rgba(outline_rgb))
        # Luminous icy-blue gradient stained glass
        dr.polygon(arch_inner, fill=(46, 148, 194, 255), outline=rgba(outline_rgb))
        core_gl = [wp(0.36, 0.64), wp(0.36, 0.40), wp(0.50, 0.27), wp(0.64, 0.40), wp(0.64, 0.64)]
        dr.polygon(core_gl, fill=(138, 232, 255, 235))
        # Gothic iron mullions & rose tracery
        dr.line([wp(0.50, 0.22), wp(0.50, 0.70)], fill=rgba(outline_rgb), width=5)
        dr.line([wp(0.30, 0.46), wp(0.70, 0.46)], fill=rgba(outline_rgb), width=4)
        dr.line([wp(0.30, 0.58), wp(0.70, 0.58)], fill=rgba(outline_rgb), width=4)
        # Soft cyan light glow
        gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(gl).polygon(arch_inner, fill=(110, 235, 255, 75))
        gl = gl.filter(ImageFilter.GaussianBlur(10))
        im.alpha_composite(gl)

    elif variant == "banner" and theme == "pyramid":
        # Recessed golden hieroglyphic tablet cartouche on sandstone wall
        dr.polygon([wp(0.24, 0.20), wp(0.76, 0.20), wp(0.76, 0.76), wp(0.24, 0.76)],
                   fill=rgba(shade(stone_rgb, 0.90)), outline=rgba((146, 102, 42)))
        # Lapis & gold vertical cartouche frame
        dr.polygon([wp(0.32, 0.24), wp(0.68, 0.24), wp(0.68, 0.72), wp(0.32, 0.72)],
                   fill=rgba((34, 78, 128)), outline=rgba((232, 188, 68)))
        dr.polygon([wp(0.36, 0.28), wp(0.64, 0.28), wp(0.64, 0.68), wp(0.36, 0.68)],
                   fill=rgba(shade(stone_rgb, 1.06)), outline=rgba((172, 126, 46)))
        # Stylized carved Egyptian glyphs (Ankh, Sun disc, Scarab bars)
        cx, cy = wp(0.50, 0.40)
        dr.ellipse([cx - 10, cy - 12, cx + 10, cy + 6], fill=(238, 192, 62, 255), outline=rgba(outline_rgb), width=2)
        dr.line([(cx, cy + 6), (cx, cy + 32)], fill=(214, 162, 44, 255), width=6)
        dr.line([(cx - 14, cy + 14), (cx + 14, cy + 14)], fill=(214, 162, 44, 255), width=5)
        # Wavy Nile lines below
        for wy in (0.58, 0.63):
            dr.line([wp(0.40, wy), wp(0.60, wy)], fill=rgba(accent_rgb), width=4)

    elif variant == "window" and theme == "pyramid":
        # Sacred Golden Winged Sun Disc & Eye of Horus shrine mural with glowing gold aura!
        dr.polygon([wp(0.14, 0.20), wp(0.86, 0.20), wp(0.86, 0.76), wp(0.14, 0.76)],
                   fill=rgba((28, 68, 114)), outline=rgba((236, 190, 62)))
        dr.polygon([wp(0.18, 0.24), wp(0.82, 0.24), wp(0.82, 0.72), wp(0.18, 0.72)],
                   fill=rgba((20, 48, 86)), outline=rgba((52, 174, 168)))
        # Golden wings sweeping left & right
        dr.polygon([wp(0.50, 0.38), wp(0.22, 0.32), wp(0.26, 0.46), wp(0.50, 0.46)], fill=(242, 198, 72, 255), outline=rgba(outline_rgb))
        dr.polygon([wp(0.50, 0.38), wp(0.78, 0.32), wp(0.74, 0.46), wp(0.50, 0.46)], fill=(242, 198, 72, 255), outline=rgba(outline_rgb))
        # Turquoise secondary feathers
        dr.polygon([wp(0.46, 0.44), wp(0.26, 0.44), wp(0.32, 0.52), wp(0.48, 0.48)], fill=(48, 186, 178, 255))
        dr.polygon([wp(0.54, 0.44), wp(0.74, 0.44), wp(0.68, 0.52), wp(0.52, 0.48)], fill=(48, 186, 178, 255))
        # Radiant Sun Disc center
        sc = wp(0.50, 0.42)
        dr.ellipse([sc[0] - 20, sc[1] - 20, sc[0] + 20, sc[1] + 20], fill=(255, 224, 96, 255), outline=rgba(outline_rgb), width=3)
        dr.ellipse([sc[0] - 10, sc[1] - 10, sc[0] + 10, sc[1] + 10], fill=(255, 248, 188, 255))
        # Golden Eye of Horus / solar rays below
        dr.polygon([wp(0.34, 0.62), wp(0.50, 0.55), wp(0.66, 0.62), wp(0.50, 0.68)], fill=(246, 206, 86, 255), outline=rgba(outline_rgb))
        ec = wp(0.50, 0.61)
        dr.ellipse([ec[0] - 8, ec[1] - 8, ec[0] + 8, ec[1] + 8], fill=(26, 62, 108, 255))
        # Subtle warm golden shimmer
        gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(gl).ellipse([sc[0] - 32, sc[1] - 32, sc[0] + 32, sc[1] + 32], fill=(255, 214, 92, 65))
        gl = gl.filter(ImageFilter.GaussianBlur(10))
        im.alpha_composite(gl)

    add_grain(im, seed=seed + 17, strength=6)
    dr = ImageDraw.Draw(im)
    for a, b in [(wp(0, 0), wp(1, 0)), (wp(1, 0), wp(1, 1)), (wp(1, 1), wp(0, 1)), (wp(0, 1), wp(0, 0))]:
        dr.line([a, b], fill=rgba(outline_rgb), width=3)

    return finish(im, 136, 212)

def draw_iso_door_se(frame_rgb, door_rgb, trim_rgb, glow_rgb, outline_rgb, theme="skeleton"):
    """Exact 128x199 (2x: 256x398) isometric exit door matching castle_door_se.png."""
    W, H = 256, 398
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)

    def dp(u, v):
        x = 16 + u * 224
        y_top = 128 - u * 112
        y = y_top + v * 252
        return (x, y)

    # Outer monumental stone/gold frame
    dr.polygon([dp(0, 0), dp(1, 0), dp(1, 1), dp(0, 1)], fill=rgba(frame_rgb), outline=rgba(outline_rgb))
    # Inner recessed heavy double door
    dr.polygon([dp(0.08, 0.14), dp(0.92, 0.14), dp(0.92, 0.98), dp(0.08, 0.98)],
               fill=rgba(door_rgb), outline=rgba(outline_rgb))
    # Subtle exterior light glow along center seam so player sees exit immediately!
    dr.line([dp(0.50, 0.16), dp(0.50, 0.97)], fill=rgba(glow_rgb, 235), width=6)

    # Two paneled leaves
    for u0, u1 in [(0.12, 0.47), (0.53, 0.88)]:
        dr.polygon([dp(u0, 0.18), dp(u1, 0.18), dp(u1, 0.93), dp(u0, 0.93)],
                   fill=rgba(shade(door_rgb, 1.12)), outline=rgba(trim_rgb))
        dr.polygon([dp(u0 + 0.04, 0.24), dp(u1 - 0.04, 0.24), dp(u1 - 0.04, 0.86), dp(u0 + 0.04, 0.86)],
                   fill=rgba(shade(door_rgb, 0.92)), outline=rgba(outline_rgb))

    # Iron/Gold ring handles
    for hu in (0.41, 0.59):
        hc = dp(hu, 0.56)
        dr.ellipse([hc[0] - 11, hc[1] - 11, hc[0] + 11, hc[1] + 11], outline=rgba(trim_rgb), width=5)

    # Top lintel emblem
    if theme == "skeleton":
        # Skull keystone
        sc = dp(0.50, 0.08)
        dr.ellipse([sc[0] - 16, sc[1] - 14, sc[0] + 16, sc[1] + 12], fill=(220, 212, 192, 255), outline=rgba(outline_rgb), width=2)
        dr.ellipse([sc[0] - 9, sc[1] - 4, sc[0] - 2, sc[1] + 3], fill=(40, 220, 255, 255))
        dr.ellipse([sc[0] + 2, sc[1] - 4, sc[0] + 9, sc[1] + 3], fill=(40, 220, 255, 255))
    else:
        # Winged golden sun disc on lintel
        dr.polygon([dp(0.14, 0.07), dp(0.86, 0.07), dp(0.80, 0.12), dp(0.20, 0.12)], fill=(242, 198, 72, 255), outline=rgba(outline_rgb))
        sc = dp(0.50, 0.08)
        dr.ellipse([sc[0] - 13, sc[1] - 13, sc[0] + 13, sc[1] + 13], fill=(255, 228, 108, 255), outline=rgba(outline_rgb), width=2)

    add_grain(im, seed=31, strength=5)
    dr = ImageDraw.Draw(im)
    for a, b in [(dp(0, 0), dp(1, 0)), (dp(1, 0), dp(1, 1)), (dp(1, 1), dp(0, 1)), (dp(0, 1), dp(0, 0))]:
        dr.line([a, b], fill=rgba(outline_rgb), width=3)
    return finish(im, 128, 199)


# ======================================================================
# 1. REMAKE MONUMENTAL GREAT GOLDEN PYRAMID (660x520, pivot 0.5, 0.14)
# ======================================================================
def build_great_pyramid():
    W, H = 1320, 1040  # 2x supersampled -> 660x520
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    out = (44, 32, 22, 255)

    cx = W // 2
    base_y = 955  # bottom corner near y=0.14 from bottom (955/1040 ~ 0.082 bottom margin)

    # Grand Stepped Great Pyramid: 8 massive sandstone tiers with rich stone courses,
    # turquoise/lapis inlaid friezes, and a gleaming solid-gold pyramidion capstone!
    sand_top = (242, 206, 134)
    sand_l = (218, 174, 98)     # sunlit SW face
    sand_r = (176, 134, 68)     # shaded SE face
    turq_l = (46, 166, 160)
    turq_r = (30, 118, 118)
    gold_t = (255, 232, 128)
    gold_l = (242, 192, 62)
    gold_r = (188, 134, 34)
    lapis_l = (38, 88, 152)
    lapis_r = (24, 58, 108)

    tiers = [
        # (rx, ry, h, has_frieze)
        (580, 290, 56, True),
        (505, 252, 54, False),
        (432, 216, 54, True),
        (362, 181, 52, False),
        (294, 147, 50, True),
        (228, 114, 48, False),
        (164, 82,  46, True),
        (106, 53,  42, False),
    ]
    rng = random.Random(2026)
    cur_y = base_y
    for ti, (rx, ry, th, frieze) in enumerate(tiers):
        # Slight warming brighten as tiers rise toward the sun
        lift = 1.0 + ti * 0.015
        tc = shade(sand_top, lift)
        lc = shade(sand_l, lift)
        rc = shade(sand_r, lift)

        b = (cx, cur_y)
        l = (cx - rx, cur_y - ry)
        r = (cx + rx, cur_y - ry)
        bt = (cx, cur_y - th)
        lt = (cx - rx, cur_y - ry - th)
        tt = (cx, cur_y - 2 * ry - th)
        rt = (cx + rx, cur_y - ry - th)

        # Draw tier faces
        dr.polygon([l, b, bt, lt], fill=rgba(lc))
        dr.polygon([b, r, rt, bt], fill=rgba(rc))
        dr.polygon([lt, bt, rt, tt], fill=rgba(tc))

        # Individual weathered sandstone masonry block courses on BOTH visible faces!
        n_blocks = max(4, rx // 42)
        for bi in range(n_blocks):
            u0 = bi / n_blocks
            u1 = (bi + 1) / n_blocks
            for row_i in range(2):
                v0 = row_i * 0.5
                v1 = (row_i + 1) * 0.5
                # Left (SW) face brick
                def lp(u, v):
                    return (l[0] + (b[0] - l[0]) * u, l[1] + (b[1] - l[1]) * u - th * (1 - v))
                f_b = 0.92 + rng.random() * 0.16
                dr.polygon([lp(u0, v0), lp(u1, v0), lp(u1, v1), lp(u0, v1)],
                           fill=rgba(shade(lc, f_b)), outline=rgba((136, 98, 52), 185))
                # Right (SE) face brick
                def rp(u, v):
                    return (b[0] + (r[0] - b[0]) * u, b[1] + (r[1] - b[1]) * u - th * (1 - v))
                f_r = 0.91 + rng.random() * 0.16
                dr.polygon([rp(u0, v0), rp(u1, v0), rp(u1, v1), rp(u0, v1)],
                           fill=rgba(shade(rc, f_r)), outline=rgba((102, 72, 36), 190))

        # Ornamental turquoise + antique gold inlaid frieze band on alternating grand tiers!
        if frieze:
            fh = 14
            dr.polygon([(l[0], l[1] - th + 6), (b[0], b[1] - th + 6),
                        (b[0], b[1] - th + 6 + fh), (l[0], l[1] - th + 6 + fh)],
                       fill=rgba(turq_l), outline=rgba(out))
            dr.polygon([(b[0], b[1] - th + 6), (r[0], r[1] - th + 6),
                        (r[0], r[1] - th + 6 + fh), (b[0], b[1] - th + 6 + fh)],
                       fill=rgba(turq_r), outline=rgba(out))
            # Gold stud notches along frieze
            n_studs = max(6, rx // 26)
            for si in range(n_studs):
                su = (si + 0.5) / n_studs
                sx_l = l[0] + (b[0] - l[0]) * su
                sy_l = l[1] + (b[1] - l[1]) * su - th + 13
                dr.rectangle([sx_l - 4, sy_l - 4, sx_l + 4, sy_l + 4], fill=rgba(gold_l))
                sx_r = b[0] + (r[0] - b[0]) * su
                sy_r = b[1] + (r[1] - b[1]) * su - th + 13
                dr.rectangle([sx_r - 4, sy_r - 4, sx_r + 4, sy_r + 4], fill=rgba(gold_r))

        # Top terrace stone paving lines & subtle cast shadow from next tier
        dr.line([lt, bt], fill=rgba((255, 232, 174), 210), width=3)
        dr.line([bt, rt], fill=rgba((246, 218, 152), 180), width=3)
        for p1, p2 in [(l, b), (b, r), (l, lt), (b, bt), (r, rt), (lt, bt), (bt, rt), (rt, tt), (tt, lt)]:
            dr.line([p1, p2], fill=out, width=3)

        # Next tier sits centered on top terrace
        cur_y = (cur_y - th) - (ry - (tiers[ti + 1][1] if ti + 1 < len(tiers) else 53))

    # Radiant Solid-Gold Pyramidion Capstone!
    cap_rx, cap_ry = 96, 48
    cap_by = cur_y + 4
    apex = (cx, cap_by - 156)
    cl = (cx - cap_rx, cap_by - cap_ry)
    cb = (cx, cap_by)
    cr = (cx + cap_rx, cap_by - cap_ry)
    # Left sunlit golden facet (with bright specular highlight)
    dr.polygon([cl, cb, apex], fill=rgba(gold_l), outline=out)
    dr.polygon([(cl[0] + 18, cl[1] - 6), (cb[0] - 12, cb[1] - 12), (apex[0] - 4, apex[1] + 24)],
               fill=rgba(gold_t, 210))
    # Right deeper gold facet
    dr.polygon([cb, cr, apex], fill=rgba(gold_r), outline=out)
    dr.polygon([(cb[0] + 8, cb[1] - 16), (cr[0] - 28, cr[1] - 12), (apex[0] + 3, apex[1] + 32)],
               fill=rgba((224, 172, 50), 170))
    for p1, p2 in [(cl, cb), (cb, cr), (cl, apex), (cb, apex), (cr, apex)]:
        dr.line([p1, p2], fill=out, width=3)

    # Radiant solar sunburst gleam on apex!
    gleam = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gdr = ImageDraw.Draw(gleam)
    gdr.ellipse([apex[0] - 46, apex[1] - 46, apex[0] + 46, apex[1] + 46], fill=(255, 244, 168, 120))
    gleam = gleam.filter(ImageFilter.GaussianBlur(14))
    im.alpha_composite(gleam)
    dr = ImageDraw.Draw(im)
    for ang_deg in range(0, 360, 45):
        ang = math.radians(ang_deg)
        ln = 44 if ang_deg % 90 == 0 else 26
        dr.line([apex, (apex[0] + math.cos(ang) * ln, apex[1] + math.sin(ang) * ln)],
                fill=(255, 250, 205, 235), width=4 if ang_deg % 90 == 0 else 2)
    dr.ellipse([apex[0] - 9, apex[1] - 9, apex[0] + 9, apex[1] + 9], fill=(255, 255, 235, 255))

    # ==================================================================
    # MONUMENTAL EGYPTIAN TEMPLE GATEWAY PORCH on front-left (SW) face!
    # Clean painter's order: (1) flanking pylons + recessed dark archway
    # -> (2) lintel cornice & winged sun disc -> (3) stepped sandstone stairs
    # -> (4) twin blazing golden temple braziers on pedestals!
    # ==================================================================
    px, py = cx - 255, base_y - 95  # porch base front-center on SW slope

    # Soft dark ambient-occlusion shadow cast onto pyramid slope behind porch
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([
        (px - 155, py - 58), (px + 110, py + 72),
        (px + 155, py + 45), (px - 100, py - 90)
    ], fill=(32, 22, 14, 95))
    sh = sh.filter(ImageFilter.GaussianBlur(10))
    im.alpha_composite(sh)
    dr = ImageDraw.Draw(im)

    # 1. Main Temple Portal Block (clean unified sandstone portico embedded into SW face)
    draw_iso_box(dr, px + 18, py + 12, 146, 73, 186,
                 rgba(sand_top), rgba(sand_l), rgba(sand_r), out, 3)

    # Masonry lines on SW & SE faces of portal block
    p_l = (px + 18 - 146, py + 12 - 73)
    p_b = (px + 18, py + 12)
    p_r = (px + 18 + 146, py + 12 - 73)
    for row in range(1, 5):
        dy = row * 36
        dr.line([(p_l[0], p_l[1] - dy), (p_b[0], p_b[1] - dy)], fill=rgba((146, 108, 58), 160), width=2)
        dr.line([(p_b[0], p_b[1] - dy), (p_r[0], p_r[1] - dy)], fill=rgba((112, 80, 40), 160), width=2)

    # 2. Turquoise & Gold Egyptian Cavetto Cornice Band wrapping top of portico!
    for f_top, f_bot, col_l, col_r in [
        (178, 160, turq_l, turq_r),
        (160, 150, gold_l, gold_r),
    ]:
        dr.polygon([(p_l[0], p_l[1] - f_top), (p_b[0], p_b[1] - f_top),
                    (p_b[0], p_b[1] - f_bot), (p_l[0], p_l[1] - f_bot)],
                   fill=rgba(col_l), outline=out)
        dr.polygon([(p_b[0], p_b[1] - f_top), (p_r[0], p_r[1] - f_top),
                    (p_r[0], p_r[1] - f_bot), (p_b[0], p_b[1] - f_bot)],
                   fill=rgba(col_r), outline=out)

    # 3. Recessed Dark Monumental Temple Doorway Archway centered on front-left (SW) face!
    # Interpolate u along SW face p_l -> p_b (u=0.26..0.74)
    def sw_pt(u, h_up):
        return (p_l[0] + (p_b[0] - p_l[0]) * u, p_l[1] + (p_b[1] - p_l[1]) * u - h_up)

    # Flanking carved lapis-and-gold doorframe jambs
    dr.polygon([sw_pt(0.22, 0), sw_pt(0.78, 0), sw_pt(0.78, 140), sw_pt(0.22, 140)],
               fill=rgba(lapis_l), outline=out)
    # Dark mysterious vaulted interior passage
    dr.polygon([sw_pt(0.29, 0), sw_pt(0.71, 0), sw_pt(0.71, 126), sw_pt(0.29, 126)],
               fill=(20, 14, 12, 255), outline=rgba(gold_l))
    # Subtle warm torchlit sanctuary glow deep inside doorway
    dglow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dc = sw_pt(0.50, 56)
    ImageDraw.Draw(dglow).ellipse([dc[0] - 28, dc[1] - 42, dc[0] + 28, dc[1] + 42], fill=(255, 168, 52, 95))
    dglow = dglow.filter(ImageFilter.GaussianBlur(12))
    im.alpha_composite(dglow)
    dr = ImageDraw.Draw(im)

    # Carved Golden Winged Sun Disc right above doorway on SW portico face!
    w_l, w_c, w_r = sw_pt(0.20, 140), sw_pt(0.50, 140), sw_pt(0.80, 140)
    dr.polygon([sw_pt(0.18, 146), sw_pt(0.82, 146), sw_pt(0.76, 134), sw_pt(0.24, 134)],
               fill=rgba(gold_l), outline=out)
    dr.ellipse([w_c[0] - 15, w_c[1] - 15, w_c[0] + 15, w_c[1] + 15],
               fill=rgba(gold_t), outline=out, width=3)

    # 4. Wide Grand Sandstone Staircase descending SW straight out of doorway!
    for si in range(4):
        sx = (p_l[0] + p_b[0]) * 0.5 - 24 - si * 18
        sy = (p_l[1] + p_b[1]) * 0.5 + 32 + si * 9
        step_h = 16 - si * 2
        draw_iso_box(dr, sx, sy, 52, 26, step_h,
                     rgba(shade(sand_top, 0.98 - si * 0.02)),
                     rgba(shade(sand_l, 0.95 - si * 0.02)),
                     rgba(shade(sand_r, 0.92 - si * 0.02)), out, 2)

    # 5. Twin Blazing Golden Temple Fire Braziers on carved pedestals flanking the stairs!
    braz_l = sw_pt(0.10, -28)
    braz_r = sw_pt(0.90, -28)
    for bx, by in [(braz_l[0] - 46, braz_l[1] + 22), (braz_r[0] - 46, braz_r[1] + 22)]:
        draw_iso_box(dr, bx, by + 16, 30, 15, 38,
                     rgba(sand_top), rgba(sand_l), rgba(sand_r), out, 3)
        dr.polygon([(bx - 24, by - 42), (bx + 24, by - 42), (bx + 15, by - 20), (bx - 15, by - 20)],
                   fill=rgba(gold_l), outline=out)
        dr.ellipse([bx - 26, by - 50, bx + 26, by - 36], fill=rgba((96, 48, 20)), outline=out, width=3)
        draw_flame(im, bx, by - 44, 24, 52, (242, 98, 22), (255, 182, 42), (255, 246, 178), (255, 164, 48))
        dr = ImageDraw.Draw(im)

    add_grain(im, seed=77, strength=6)
    out_im = finish(im, 660, 520)
    out_im.save(DESERT_PYRAMID_OUT, "PNG", optimize=True)
    print(f"Saved remade Great Pyramid: {DESERT_PYRAMID_OUT} {out_im.size}")


# ======================================================================
# 2. SKELETON BONE CITADEL INTERIOR SPRITES (Assets/Resources/FantasiaSkeletonCastle/)
# ======================================================================
def build_skeleton_castle_sprites():
    out_col = (24, 28, 36)
    stone = (92, 98, 110)
    mortar = (48, 52, 62)
    crimson = (132, 34, 46)
    gold = (206, 166, 78)
    bone = (224, 214, 190)
    cyan = (92, 238, 255)

    # Floors & Carpet
    draw_iso_floor_tile((84, 90, 102), (168, 160, 144), (44, 48, 58), (54, 58, 68), (40, 44, 52), out_col, "stone", 11)\
        .save(os.path.join(SKEL_DIR, "skel_floor_stone.png"))
    draw_iso_floor_tile((68, 74, 86), (186, 176, 152), (38, 42, 50), (46, 50, 58), (34, 38, 46), out_col, "border", 12)\
        .save(os.path.join(SKEL_DIR, "skel_floor_border.png"))
    draw_iso_floor_tile((72, 78, 92), (182, 172, 150), (36, 40, 48), (48, 52, 62), (36, 40, 48), out_col, "dais", 13, glow_rgb=cyan)\
        .save(os.path.join(SKEL_DIR, "skel_floor_dais.png"))
    draw_iso_carpet_tile((128, 30, 42), (92, 20, 30), (206, 166, 78), (222, 214, 194), 14)\
        .save(os.path.join(SKEL_DIR, "skel_carpet_crimson.png"))

    # Walls, Windows & Door
    w_se = draw_iso_wall_se(stone, mortar, (62, 68, 80), crimson, out_col, "banner", "skeleton", 21)
    w_se.save(os.path.join(SKEL_DIR, "skel_wall_se.png"))
    w_se.transpose(Image.FLIP_LEFT_RIGHT).save(os.path.join(SKEL_DIR, "skel_wall_sw.png"))

    win_se = draw_iso_wall_se(stone, mortar, (62, 68, 80), crimson, out_col, "window", "skeleton", 22)
    win_se.save(os.path.join(SKEL_DIR, "skel_window_se.png"))
    win_se.transpose(Image.FLIP_LEFT_RIGHT).save(os.path.join(SKEL_DIR, "skel_window_sw.png"))

    draw_iso_door_se((76, 82, 94), (68, 52, 46), (176, 182, 192), (120, 236, 255), out_col, "skeleton")\
        .save(os.path.join(SKEL_DIR, "skel_door_se.png"))

    # Reuse the gorgeous existing skeleton_brazier.png!
    shutil.copy2(os.path.join(REPO, "Assets/Sprites/FantasiaSkeleton/skeleton_brazier.png"),
                 os.path.join(SKEL_DIR, "skel_brazier.png"))

    # HERO PROP 1: Monumental Bone King Throne (220x270, 2x: 440x540, piv 0.5, 0.14)
    im = Image.new("RGBA", (440, 540), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_col)
    cx, by = 220, 488
    # 2-tier obsidian stepped dais
    draw_iso_box(dr, cx, by, 186, 93, 30, rgba((84, 90, 102)), rgba((64, 70, 82)), rgba((46, 50, 60)), o, 3)
    draw_iso_box(dr, cx, by - 46, 134, 67, 26, rgba((96, 102, 116)), rgba((72, 78, 90)), rgba((52, 58, 68)), o, 3)
    # Crimson runner carpet down the dais front
    dr.polygon([(cx - 42, by - 88), (cx + 42, by - 88), (cx + 56, by - 4), (cx - 56, by - 4)],
               fill=rgba(crimson), outline=o)
    dr.line([(cx - 38, by - 82), (cx - 48, by - 10)], fill=rgba(gold), width=4)
    dr.line([(cx + 38, by - 82), (cx + 48, by - 10)], fill=rgba(gold), width=4)

    # Towering gothic dark-iron & bone throne backrest
    dr.polygon([(cx - 86, by - 130), (cx - 94, by - 360), (cx - 44, by - 422), (cx, by - 452),
                (cx + 44, by - 422), (cx + 94, by - 360), (cx + 86, by - 130)],
               fill=rgba((58, 64, 76)), outline=o)
    # Crimson quilted velvet backrest panel with diamond tufting & gold studs!
    dr.polygon([(cx - 58, by - 150), (cx - 64, by - 342), (cx, by - 394), (cx + 64, by - 342), (cx + 58, by - 150)],
               fill=rgba(crimson), outline=o)
    dr.polygon([(cx - 48, by - 156), (cx - 54, by - 336), (cx, by - 382), (cx + 54, by - 336), (cx + 48, by - 156)],
               fill=rgba((148, 36, 50)), outline=rgba(gold))
    # Subtle quilted diamond lines + gold studs
    for ty in range(by - 340, by - 170, 36):
        dr.line([(cx - 46, ty), (cx, ty + 24), (cx + 46, ty)], fill=rgba((96, 20, 30), 190), width=3)
        dr.line([(cx - 46, ty + 24), (cx, ty), (cx + 46, ty + 24)], fill=rgba((96, 20, 30), 190), width=3)
        dr.ellipse([cx - 5, ty + 8, cx + 5, ty + 18], fill=rgba(gold))
    # Dramatic curved giant ivory rib-bones fanning outward on both sides!
    for side in (-1, 1):
        for ri, y_off in enumerate([348, 296, 244]):
            p0 = (cx + side * 56, by - y_off)
            p1 = (cx + side * (112 - ri * 6), by - y_off - 28)
            p2 = (cx + side * (132 - ri * 8), by - y_off - 74)
            p3 = (cx + side * (106 - ri * 6), by - y_off - 54)
            p4 = (cx + side * 54, by - y_off - 20)
            dr.polygon([p0, p1, p2, p3, p4], fill=rgba(bone), outline=o)
            # Rib bone specular ridge
            dr.line([p0, p1, p2], fill=rgba((246, 240, 224), 190), width=3)

    # Crowned Sculpted Skull Crest crowning the throne top!
    sy = by - 418
    dr.ellipse([cx - 38, sy - 34, cx + 38, sy + 22], fill=rgba(bone), outline=o, width=3)
    dr.ellipse([cx - 28, sy - 26, cx + 18, sy + 4], fill=rgba((242, 234, 214), 160))  # cranium highlight
    dr.polygon([(cx - 24, sy + 12), (cx + 24, sy + 12), (cx + 18, sy + 36), (cx - 18, sy + 36)],
               fill=rgba(shade(bone, 0.90)), outline=o)
    # Sculpted teeth slits & nasal cavity
    dr.polygon([(cx, sy + 4), (cx - 6, sy + 16), (cx + 6, sy + 16)], fill=(28, 30, 38, 255))
    for tx in (-12, -4, 4, 12):
        dr.line([(cx + tx, sy + 22), (cx + tx, sy + 35)], fill=o, width=2)
    # Glowing icy-cyan eyes inside skull crest
    dr.ellipse([cx - 23, sy - 10, cx - 7, sy + 8], fill=(22, 28, 36, 255))
    dr.ellipse([cx + 7, sy - 10, cx + 23, sy + 8], fill=(22, 28, 36, 255))
    dr.ellipse([cx - 18, sy - 5, cx - 11, sy + 3], fill=rgba(cyan))
    dr.ellipse([cx + 11, sy - 5, cx + 18, sy + 3], fill=rgba(cyan))
    # Jagged antique gold crown atop skull
    dr.polygon([(cx - 34, sy - 26), (cx - 42, sy - 62), (cx - 18, sy - 44), (cx, sy - 74),
                (cx + 18, sy - 44), (cx + 42, sy - 62), (cx + 34, sy - 26)],
               fill=rgba(gold), outline=o)

    # Throne seat & heavy stone armrests with twin glowing soul-flame orbs!
    dr.polygon([(cx - 78, by - 122), (cx + 78, by - 122), (cx + 66, by - 166), (cx - 66, by - 166)],
               fill=rgba((146, 36, 50)), outline=o)
    for side in (-1, 1):
        ax = cx + side * 86
        dr.rectangle([ax - 22, by - 220, ax + 22, by - 106], fill=rgba((76, 82, 96)), outline=o, width=3)
        dr.ellipse([ax - 24, by - 246, ax + 24, by - 200], fill=rgba(bone), outline=o, width=3)
        draw_flame(im, ax, by - 240, 18, 38, (24, 152, 212), (96, 234, 255), (228, 254, 255), (72, 224, 255))
        dr = ImageDraw.Draw(im)

    add_grain(im, seed=101, strength=5)
    finish(im, 220, 270).save(os.path.join(SKEL_DIR, "skel_throne.png"))

    # HERO PROP 2: Gothic Bone Colonnade Pillar (116x256, 2x: 232x512, piv 0.5, 0.12)
    im = Image.new("RGBA", (232, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 116, 466
    draw_iso_box(dr, cx, by, 72, 36, 42, rgba((96, 102, 114)), rgba((74, 80, 92)), rgba((54, 60, 70)), o, 3)
    # Fluted gothic stone shaft with curved bone ribs embracing it
    dr.rectangle([cx - 34, 110, cx + 34, by - 56], fill=rgba((82, 88, 100)), outline=o, width=3)
    for fx in (-22, -6, 10, 24):
        dr.line([(cx + fx, 114), (cx + fx, by - 60)], fill=rgba((52, 58, 68)), width=3)
    # Carved ivory bone bands & skull capital
    for ry in (150, 250, 350):
        dr.rectangle([cx - 40, ry, cx + 40, ry + 18], fill=rgba((62, 68, 78)), outline=o, width=3)
    draw_iso_box(dr, cx, 126, 66, 33, 46, rgba((108, 114, 126)), rgba((84, 90, 102)), rgba((60, 66, 76)), o, 3)
    # Mini carved skull on front of capital with glowing cyan eyes
    dr.ellipse([cx - 18, 92, cx + 18, 124], fill=rgba(bone), outline=o, width=2)
    dr.ellipse([cx - 10, 102, cx - 3, 110], fill=rgba(cyan))
    dr.ellipse([cx + 3, 102, cx + 10, 110], fill=rgba(cyan))
    add_grain(im, seed=102, strength=6)
    finish(im, 116, 256).save(os.path.join(SKEL_DIR, "skel_pillar.png"))

    # HERO PROP 3: Ancient Carved Stone Bone Sarcophagus (184x148, 2x: 368x296, piv 0.5, 0.20)
    im = Image.new("RGBA", (368, 296), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 184, 248
    draw_iso_box(dr, cx, by, 140, 70, 58, rgba((96, 102, 114)), rgba((72, 78, 90)), rgba((52, 58, 68)), o, 3)
    # Sloped stone lid slightly inset
    draw_iso_box(dr, cx, by - 58, 118, 59, 26, rgba((114, 120, 134)), rgba((86, 92, 104)), rgba((64, 70, 82)), o, 3)
    # Glowing cyan rune cross & skull relief on top lid
    dr.line([(cx - 56, by - 120), (cx + 56, by - 168)], fill=rgba(cyan), width=5)
    dr.line([(cx - 28, by - 162), (cx + 28, by - 126)], fill=rgba(cyan), width=5)
    dr.ellipse([cx - 20, by - 164, cx + 20, by - 134], fill=rgba(bone), outline=o, width=2)
    add_grain(im, seed=103, strength=6)
    finish(im, 184, 148).save(os.path.join(SKEL_DIR, "skel_sarcophagus.png"))

    # HERO PROP 4: Cursed Royal Treasure Chest (132x124, 2x: 264x248, piv 0.5, 0.20)
    im = Image.new("RGBA", (264, 248), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 132, 206
    draw_iso_box(dr, cx, by, 88, 44, 64, rgba((68, 50, 42)), rgba((58, 40, 34)), rgba((42, 28, 24)), o, 3)
    # Gold & iron strap bands
    for off in (-42, 0, 42):
        dr.line([(cx + off, by - 22 - abs(off) // 2), (cx + off, by - 84 - abs(off) // 2)], fill=rgba(gold), width=7)
    # Glowing cyan soul gems & gold coins peeking out of slightly ajar lid!
    for gx, gy, c in [(cx - 32, by - 96, cyan), (cx - 10, by - 108, gold), (cx + 14, by - 104, cyan), (cx + 34, by - 92, gold)]:
        dr.polygon([(gx, gy - 16), (gx + 12, gy), (gx, gy + 10), (gx - 12, gy)], fill=rgba(c), outline=o)
    draw_iso_box(dr, cx + 8, by - 88, 86, 43, 22, rgba((84, 62, 52)), rgba((64, 46, 38)), rgba((48, 34, 28)), o, 3)
    add_grain(im, seed=104, strength=5)
    finish(im, 132, 124).save(os.path.join(SKEL_DIR, "skel_chest.png"))

    # HERO PROP 5: Necromancer Ritual Table & Candles (190x156, 2x: 380x312, piv 0.5, 0.22)
    im = Image.new("RGBA", (380, 312), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 190, 260
    # Legs & heavy stone table
    draw_iso_box(dr, cx, by, 132, 66, 22, rgba((76, 82, 92)), rgba((58, 64, 74)), rgba((42, 46, 54)), o, 3)
    draw_iso_box(dr, cx, by - 58, 140, 70, 24, rgba((92, 98, 110)), rgba((68, 74, 86)), rgba((50, 56, 66)), o, 3)
    # Tattered crimson ritual cloth draped across center
    dr.polygon([(cx - 48, by - 120), (cx + 48, by - 168), (cx + 76, by - 154), (cx - 20, by - 106)],
               fill=rgba(crimson), outline=o)
    # Open glowing grimoire + skull + twin soul candles!
    dr.polygon([(cx - 26, by - 134), (cx + 6, by - 150), (cx + 28, by - 136), (cx - 4, by - 120)],
               fill=rgba((234, 224, 198)), outline=o)
    for kcx, kcy in [(cx - 66, by - 136), (cx + 62, by - 140)]:
        dr.rectangle([kcx - 6, kcy - 22, kcx + 6, kcy], fill=rgba(bone), outline=o, width=2)
        draw_flame(im, kcx, kcy - 22, 12, 24, (28, 162, 220), (112, 240, 255), (235, 255, 255), (72, 224, 255))
        dr = ImageDraw.Draw(im)
    add_grain(im, seed=105, strength=5)
    finish(im, 190, 156).save(os.path.join(SKEL_DIR, "skel_altar.png"))
    print(f"Saved Skeleton Bone Citadel Interior sprites -> {SKEL_DIR}")


# ======================================================================
# 3. GREAT PYRAMID INTERIOR SPRITES (Assets/Resources/FantasiaPyramidInterior/)
# ======================================================================
def build_pyramid_interior_sprites():
    out_col = (44, 32, 20)
    sand = (224, 186, 118)
    mortar = (146, 108, 60)
    turq = (42, 168, 162)
    lapis = (32, 74, 134)
    gold = (242, 196, 68)
    gold_hi = (255, 234, 136)

    # Floors & Carpet
    draw_iso_floor_tile((222, 184, 116), turq, mortar, (176, 138, 78), (144, 108, 56), out_col, "stone", 31)\
        .save(os.path.join(PYR_DIR, "pyr_floor_sandstone.png"))
    draw_iso_floor_tile((196, 156, 92), turq, mortar, (152, 116, 64), (122, 90, 46), out_col, "border", 32)\
        .save(os.path.join(PYR_DIR, "pyr_floor_border.png"))
    draw_iso_floor_tile((214, 174, 96), lapis, mortar, (168, 130, 68), (138, 102, 50), out_col, "dais", 33, glow_rgb=gold_hi)\
        .save(os.path.join(PYR_DIR, "pyr_floor_gold_dais.png"))
    draw_iso_carpet_tile(lapis, (22, 52, 98), gold, turq, 34)\
        .save(os.path.join(PYR_DIR, "pyr_carpet_royal.png"))

    # Walls, Sacred Reliefs & Monumental Exit Door
    w_se = draw_iso_wall_se(sand, mortar, lapis, turq, out_col, "banner", "pyramid", 41)
    w_se.save(os.path.join(PYR_DIR, "pyr_wall_se.png"))
    w_se.transpose(Image.FLIP_LEFT_RIGHT).save(os.path.join(PYR_DIR, "pyr_wall_sw.png"))

    rel_se = draw_iso_wall_se(sand, mortar, lapis, turq, out_col, "window", "pyramid", 42)
    rel_se.save(os.path.join(PYR_DIR, "pyr_relief_se.png"))
    rel_se.transpose(Image.FLIP_LEFT_RIGHT).save(os.path.join(PYR_DIR, "pyr_relief_sw.png"))

    draw_iso_door_se((196, 156, 92), (118, 76, 40), gold, (255, 224, 118), out_col, "pyramid")\
        .save(os.path.join(PYR_DIR, "pyr_door_se.png"))

    o = rgba(out_col)

    # HERO PROP 1: Grand Golden Pharaoh Sarcophagus & Royal Dais (240x256, 2x: 480x512, piv 0.5, 0.15)
    im = Image.new("RGBA", (480, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 240, 460
    # 2-tier sandstone & lapis-lazuli grand altar dais
    draw_iso_box(dr, cx, by, 198, 99, 32, rgba((234, 198, 126)), rgba((204, 162, 92)), rgba((166, 126, 66)), o, 3)
    draw_iso_box(dr, cx, by - 48, 146, 73, 28, rgba(lapis), rgba((24, 58, 108)), rgba((18, 44, 84)), o, 3)
    # Ornate turquoise/gold stair runner
    dr.polygon([(cx - 40, by - 88), (cx + 40, by - 88), (cx + 54, by - 6), (cx - 54, by - 6)], fill=rgba(lapis), outline=o)
    dr.line([(cx - 34, by - 82), (cx - 44, by - 10)], fill=rgba(gold), width=5)
    dr.line([(cx + 34, by - 82), (cx + 44, by - 10)], fill=rgba(gold), width=5)

    # Upright / semi-reclined Radiant Solid-Gold Pharaoh Sarcophagus!
    # Outer golden coffin silhouette
    dr.polygon([
        (cx - 58, by - 116), (cx - 76, by - 270), (cx - 64, by - 360), (cx, by - 404),
        (cx + 64, by - 360), (cx + 76, by - 270), (cx + 58, by - 116), (cx, by - 92),
    ], fill=rgba(gold), outline=o)
    # Gleaming gold specular highlight
    dr.polygon([
        (cx - 44, by - 134), (cx - 58, by - 266), (cx - 44, by - 344), (cx, by - 382),
        (cx + 22, by - 348), (cx + 12, by - 134),
    ], fill=rgba(gold_hi, 175))
    # Iconic striped Gold & Lapis-Lazuli Nemes Headdress!
    for sy in range(0, 7):
        yy = by - 382 + sy * 15
        w_span = 46 + min(sy * 6, 26)
        col = lapis if sy % 2 == 0 else gold_hi
        dr.polygon([(cx - w_span, yy), (cx + w_span, yy), (cx + w_span - 2, yy + 9), (cx - w_span + 2, yy + 9)],
                   fill=rgba(col), outline=o)
    # Golden Pharaoh Face Mask with sculpted kohl eyes, nose, lips & Cobra Uraeus
    dr.ellipse([cx - 33, by - 370, cx + 33, by - 292], fill=rgba(gold), outline=o, width=3)
    dr.ellipse([cx - 26, by - 362, cx + 20, by - 304], fill=rgba(gold_hi, 195))
    # Cobra Uraeus crest on forehead
    dr.polygon([(cx, by - 384), (cx - 10, by - 360), (cx + 10, by - 360)], fill=rgba(turq), outline=o)
    dr.ellipse([cx - 5, by - 378, cx + 5, by - 368], fill=rgba((224, 52, 48)), outline=o, width=2)
    # Kohl-lined almond Egyptian eyes
    dr.polygon([(cx - 22, by - 338), (cx - 12, by - 344), (cx - 4, by - 338), (cx - 12, by - 333)], fill=(250, 248, 242, 255), outline=o)
    dr.polygon([(cx + 4, by - 338), (cx + 12, by - 344), (cx + 22, by - 338), (cx + 12, by - 333)], fill=(250, 248, 242, 255), outline=o)
    dr.ellipse([cx - 15, by - 341, cx - 9, by - 335], fill=rgba(lapis))
    dr.ellipse([cx + 9, by - 341, cx + 15, by - 335], fill=rgba(lapis))
    # Nose bridge & regal mouth
    dr.line([(cx, by - 336), (cx, by - 320)], fill=rgba((168, 118, 32)), width=3)
    dr.line([(cx - 9, by - 312), (cx + 9, by - 312)], fill=rgba((158, 108, 28)), width=3)
    # Braided lapis & gold ceremonial Pharaoh beard
    dr.rectangle([cx - 8, by - 296, cx + 8, by - 258], fill=rgba(lapis), outline=o, width=2)
    for by_s in range(by - 290, by - 260, 8):
        dr.line([(cx - 7, by_s), (cx + 7, by_s)], fill=rgba(gold), width=2)
    # Broad turquoise & lapis collar (Usekh)
    dr.arc([cx - 58, by - 306, cx + 58, by - 224], 15, 165, fill=rgba(turq), width=14)
    dr.arc([cx - 48, by - 294, cx + 48, by - 234], 15, 165, fill=rgba(lapis), width=8)
    # Crossed Golden Crook & Flail over chest
    dr.line([(cx - 40, by - 180), (cx + 38, by - 252)], fill=rgba(gold_hi), width=8)
    dr.line([(cx + 40, by - 180), (cx - 38, by - 252)], fill=rgba(turq), width=8)
    # Golden Winged Scarab at lower lid
    dr.ellipse([cx - 16, by - 170, cx + 16, by - 144], fill=rgba(turq), outline=o, width=3)
    dr.polygon([(cx - 16, by - 158), (cx - 52, by - 168), (cx - 44, by - 148), (cx - 14, by - 150)], fill=rgba(gold_hi), outline=o)
    dr.polygon([(cx + 16, by - 158), (cx + 52, by - 168), (cx + 44, by - 148), (cx + 14, by - 150)], fill=rgba(gold_hi), outline=o)

    # Radiant golden aura behind sarcophagus
    gl = Image.new("RGBA", (480, 512), (0, 0, 0, 0))
    ImageDraw.Draw(gl).ellipse([cx - 95, by - 415, cx + 95, by - 235], fill=(255, 224, 96, 60))
    gl = gl.filter(ImageFilter.GaussianBlur(16))
    im_out = Image.new("RGBA", (480, 512), (0, 0, 0, 0))
    im_out.alpha_composite(gl)
    im_out.alpha_composite(im)
    add_grain(im_out, seed=201, strength=4)
    finish(im_out, 240, 256).save(os.path.join(PYR_DIR, "pyr_sarcophagus.png"))

    # HERO PROP 2: Egyptian Lotus Sandstone Pillar (120x258, 2x: 240x516, piv 0.5, 0.12)
    im = Image.new("RGBA", (240, 516), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 120, 470
    draw_iso_box(dr, cx, by, 72, 36, 38, rgba((238, 202, 130)), rgba((208, 168, 96)), rgba((168, 130, 68)), o, 3)
    # Tapered sandstone column shaft with warm cylindrical lighting
    dr.polygon([(cx - 38, by - 54), (cx + 38, by - 54), (cx + 30, 148), (cx - 30, 148)],
               fill=rgba((218, 178, 106)), outline=o)
    dr.polygon([(cx - 28, by - 56), (cx - 4, by - 56), (cx - 6, 150), (cx - 22, 150)],
               fill=rgba((244, 212, 142), 185))
    dr.polygon([(cx + 12, by - 56), (cx + 36, by - 56), (cx + 28, 150), (cx + 10, 150)],
               fill=rgba((168, 130, 68), 165))
    # Painted Egyptian turquoise/crimson/gold decorative bands
    for band_y, c in [(178, turq), (200, gold), (222, (176, 52, 42)), (332, lapis), (354, gold), (376, turq)]:
        dr.rectangle([cx - 35, band_y, cx + 35, band_y + 18], fill=rgba(c), outline=o, width=2)
    # Flared Papyrus/Lotus Blossom Capital sitting flush under abacus!
    dr.polygon([(cx - 32, 152), (cx - 64, 98), (cx + 64, 98), (cx + 32, 152)],
               fill=rgba((232, 194, 116)), outline=o)
    for lx in (-42, -18, 6, 30):
        dr.polygon([(cx + lx, 100), (cx + lx + 12, 146), (cx + lx + 20, 100)], fill=rgba(turq), outline=o)
    # Flush golden abacus block resting directly on lotus capital top!
    draw_iso_box(dr, cx, 114, 58, 29, 26, rgba(gold_hi), rgba(gold), rgba((184, 134, 38)), o, 3)
    add_grain(im, seed=202, strength=5)
    finish(im, 120, 258).save(os.path.join(PYR_DIR, "pyr_pillar.png"))

    # HERO PROP 3: Black Obsidian & Gold Anubis Jackal Guardian Statue (152x214, 2x: 304x428, piv 0.5, 0.14)
    im = Image.new("RGBA", (304, 428), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 152, 384
    draw_iso_box(dr, cx, by, 100, 50, 48, rgba((232, 194, 120)), rgba((202, 162, 92)), rgba((162, 124, 64)), o, 3)
    dr.polygon([(cx - 90, by - 64), (cx - 2, by - 20), (cx - 2, by - 34), (cx - 90, by - 78)], fill=rgba(lapis), outline=o)
    dr.polygon([(cx + 2, by - 20), (cx + 90, by - 64), (cx + 90, by - 78), (cx + 2, by - 34)], fill=rgba(turq), outline=o)

    obs = (34, 38, 48)
    obs_hi = (72, 78, 96)
    # Regal seated jackal silhouette (haunches, curved tail, proud chest, sleek neck & head seamlessly connected!)
    # Haunch + wrapped tail
    dr.ellipse([cx - 10, by - 160, cx + 68, by - 72], fill=rgba(obs), outline=o, width=3)
    dr.arc([cx - 4, by - 110, cx + 74, by - 58], 350, 175, fill=rgba(obs_hi), width=10)
    # Upright muscular torso + proud chest
    dr.polygon([(cx - 38, by - 88), (cx + 52, by - 96), (cx + 32, by - 214), (cx - 6, by - 246),
                (cx - 44, by - 212)], fill=rgba(obs), outline=o)
    dr.polygon([(cx - 34, by - 206), (cx - 12, by - 224), (cx - 8, by - 110), (cx - 34, by - 104)],
               fill=rgba(obs_hi, 165))
    # Proud front paws & forelegs resting on pedestal
    dr.polygon([(cx - 44, by - 202), (cx - 22, by - 198), (cx - 24, by - 80), (cx - 50, by - 86)], fill=rgba(obs_hi), outline=o)
    dr.ellipse([cx - 60, by - 94, cx - 22, by - 72], fill=rgba(obs), outline=o, width=3)
    # Golden anklets
    dr.rectangle([cx - 49, by - 104, cx - 23, by - 92], fill=rgba(gold), outline=o, width=2)
    # Broad ornate Golden & Turquoise Collar (Usekh)
    dr.polygon([(cx - 44, by - 222), (cx + 24, by - 214), (cx + 18, by - 184), (cx - 46, by - 194)], fill=rgba(gold), outline=o)
    dr.line([(cx - 42, by - 208), (cx + 20, by - 200)], fill=rgba(turq), width=6)
    dr.line([(cx - 43, by - 198), (cx + 19, by - 190)], fill=rgba(lapis), width=4)
    # Tall twin Anubis ears attached directly into the top of the cranium!
    dr.polygon([(cx - 20, by - 262), (cx - 28, by - 356), (cx + 2, by - 268)], fill=rgba(obs), outline=o)
    dr.polygon([(cx - 14, by - 270), (cx - 21, by - 336), (cx - 4, by - 272)], fill=rgba(gold))
    dr.polygon([(cx + 2, by - 260), (cx + 14, by - 352), (cx + 26, by - 256)], fill=rgba(obs), outline=o)
    dr.polygon([(cx + 7, by - 266), (cx + 14, by - 330), (cx + 20, by - 264)], fill=rgba(gold))
    # Sleek sculpted Jackal head & elongated muzzle (drawn OVER ear bases so 100% seamless!)
    dr.polygon([(cx - 32, by - 222), (cx - 82, by - 232), (cx - 86, by - 246),
                (cx - 46, by - 266), (cx - 16, by - 280), (cx + 22, by - 268), (cx + 20, by - 226)],
               fill=rgba(obs), outline=o)
    # Highlight along bridge of muzzle + glowing golden eye + golden brow stripe
    dr.line([(cx - 78, by - 244), (cx - 26, by - 270)], fill=rgba(obs_hi), width=4)
    dr.ellipse([cx - 48, by - 262, cx - 32, by - 250], fill=rgba(gold_hi), outline=o, width=2)
    dr.line([(cx - 32, by - 256), (cx - 14, by - 252)], fill=rgba(gold), width=3)
    add_grain(im, seed=203, strength=4)
    finish(im, 152, 214).save(os.path.join(PYR_DIR, "pyr_anubis.png"))

    # HERO PROP 4: Golden Lotus Temple Brazier (116x176, 2x: 232x352, piv 0.5, 0.11)
    im = Image.new("RGBA", (232, 352), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 116, 316
    draw_iso_box(dr, cx, by, 56, 28, 26, rgba((228, 190, 118)), rgba((198, 158, 90)), rgba((158, 120, 62)), o, 3)
    # Ornate bronze/gold pedestal stem
    dr.polygon([(cx - 22, by - 34), (cx + 22, by - 34), (cx + 14, by - 134), (cx - 14, by - 134)], fill=rgba(gold), outline=o)
    dr.rectangle([cx - 20, by - 96, cx + 20, by - 80], fill=rgba(turq), outline=o, width=2)
    # Wide fluted golden bowl
    dr.polygon([(cx - 58, by - 168), (cx + 58, by - 168), (cx + 36, by - 128), (cx - 36, by - 128)], fill=rgba(gold), outline=o)
    dr.ellipse([cx - 60, by - 182, cx + 60, by - 154], fill=rgba((104, 42, 18)), outline=o, width=3)
    draw_flame(im, cx, by - 166, 46, 108, (242, 92, 18), (255, 186, 42), (255, 248, 186), (255, 168, 44))
    add_grain(im, seed=204, strength=4)
    finish(im, 116, 176).save(os.path.join(PYR_DIR, "pyr_brazier.png"))

    # HERO PROP 5: Egyptian Golden Treasury Chest (136x128, 2x: 272x256, piv 0.5, 0.20)
    im = Image.new("RGBA", (272, 256), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 136, 212
    draw_iso_box(dr, cx, by, 92, 46, 62, rgba(gold_hi), rgba(gold), rgba((188, 136, 36)), o, 3)
    # Lapis & turquoise inlaid stripes
    dr.polygon([(cx - 82, by - 58), (cx - 6, by - 20), (cx - 6, by - 36), (cx - 82, by - 74)], fill=rgba(lapis), outline=o)
    dr.polygon([(cx + 6, by - 20), (cx + 82, by - 58), (cx + 82, by - 74), (cx + 6, by - 36)], fill=rgba(turq), outline=o)
    # Overflowing golden goblets & rubies/emeralds
    for gx, gy, c in [(cx - 34, by - 96, gold_hi), (cx - 8, by - 110, (238, 56, 64)), (cx + 18, by - 104, turq), (cx + 38, by - 92, gold_hi)]:
        dr.ellipse([gx - 12, gy - 12, gx + 12, gy + 12], fill=rgba(c), outline=o, width=2)
    draw_iso_box(dr, cx + 6, by - 90, 90, 45, 22, rgba(gold_hi), rgba(gold), rgba((188, 136, 36)), o, 3)
    add_grain(im, seed=205, strength=4)
    finish(im, 136, 128).save(os.path.join(PYR_DIR, "pyr_chest.png"))

    # HERO PROP 6: Sacred Canopic Jars & Offering Plinth (132x122, 2x: 264x244, piv 0.5, 0.20)
    im = Image.new("RGBA", (264, 244), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 132, 202
    draw_iso_box(dr, cx, by, 86, 43, 30, rgba((228, 190, 120)), rgba((198, 158, 92)), rgba((160, 122, 64)), o, 3)
    for jx, jy, cap_c in [(cx - 34, by - 56, gold), (cx + 2, by - 72, turq), (cx + 36, by - 54, lapis)]:
        dr.polygon([(jx - 16, jy), (jx + 16, jy), (jx + 22, jy - 44), (jx - 22, jy - 44)], fill=rgba((238, 222, 184)), outline=o)
        dr.rectangle([jx - 19, jy - 34, jx + 19, jy - 24], fill=rgba(cap_c), outline=o, width=2)
        dr.ellipse([jx - 16, jy - 68, jx + 16, jy - 38], fill=rgba(gold), outline=o, width=2)
    add_grain(im, seed=206, strength=4)
    finish(im, 132, 122).save(os.path.join(PYR_DIR, "pyr_urns.png"))
    print(f"Saved Great Pyramid Interior sprites -> {PYR_DIR}")


if __name__ == "__main__":
    build_great_pyramid()
    build_skeleton_castle_sprites()
    build_pyramid_interior_sprites()
