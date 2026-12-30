#!/usr/bin/env python3
"""Generate crisp 2x-supersampled 8x4 Walk & Attack sprite sheets (1024x512, 128x128 cells)
for all 17 new dungeon/adventure enemy & boss types in Assets/Resources/Enemies/.
Row order matches SlimeBlueWalkSheet / WolfEnemy25D:
  row 0 = SW (front-left), row 1 = SE (front-right), row 2 = NE (back-right), row 3 = NW (back-left).
"""
import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(REPO, "Assets/Resources/Enemies")
SCRATCH = "/home/pc/.gemini/antigravity/brain/1faad83d-1de9-4954-a2aa-f1fea6d820cc/scratch"

CELL = 128
SS = 256  # 2x supersample per cell -> razor sharp & fast (34 sheets in ~8s)
INK = (26, 20, 22, 255)


def clamp_c(v):
    return max(0, min(255, int(v)))


def shade_c(rgb, f):
    return (clamp_c(rgb[0] * f), clamp_c(rgb[1] * f), clamp_c(rgb[2] * f), 255)


def draw_shadow(d, cx, cy, rx, ry):
    d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(12, 10, 18, 92))


def draw_glow_arc(im, cx, cy, r, col, facing_right, atk_t):
    if atk_t <= 0.15 or atk_t >= 0.92:
        return
    g = Image.new("RGBA", im.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(g)
    sx = 1 if facing_right else -1
    r = min(r, 54)
    ox = max(r + 8, min(SS - r - 8, cx + sx * int(r * 0.42)))
    oy = max(r + 8, min(SS - r - 8, cy - int(r * 0.10)))
    alpha = int(225 * math.sin(((atk_t - 0.15) / 0.77) * math.pi))
    c_out = (col[0], col[1], col[2], alpha)
    c_in = (255, 255, 255, min(240, int(alpha * 1.05)))
    if facing_right:
        gd.arc((ox - r, oy - r, ox + r, oy + r), start=295, end=75, fill=c_out, width=20)
        gd.arc((ox - r + 6, oy - r + 6, ox + r - 6, oy + r - 6), start=305, end=65, fill=c_in, width=7)
    else:
        gd.arc((ox - r, oy - r, ox + r, oy + r), start=105, end=245, fill=c_out, width=20)
        gd.arc((ox - r + 6, oy - r + 6, ox + r - 6, oy + r - 6), start=115, end=235, fill=c_in, width=7)
    im.alpha_composite(g)


def draw_eyes(d, cx, eye_y, sx, col, back, r=6, sep=13):
    if back:
        return
    ex1 = cx + sx * 6 - sep
    ex2 = cx + sx * 6 + sep
    for ex in (ex1, ex2):
        d.ellipse((ex - r - 2, eye_y - r - 2, ex + r + 2, eye_y + r + 2), fill=INK)
        d.ellipse((ex - r, eye_y - r, ex + r, eye_y + r), fill=col)
        d.ellipse((ex - r // 2, eye_y - r // 2, ex, eye_y), fill=(255, 255, 255, 220))


def draw_quadruped(im, cfg, frame, is_atk, facing_right, back):
    """Wolves, Rats, Scorpions, Scarabs."""
    d = ImageDraw.Draw(im)
    cx, base_y = SS // 2, 228
    sx = 1 if facing_right else -1
    phase = (frame / 8.0) * math.tau
    bob = int(math.sin(phase * 2) * 5)
    stride = int(math.sin(phase) * 14)
    atk_t = (frame / 7.0) if is_atk else 0.0
    lunge = int(math.sin(atk_t * math.pi) * 16) * sx if is_atk else 0
    if is_atk and frame in (3, 4, 5):
        bob -= 8

    body = cfg["body"]
    accent = cfg["accent"]
    eye = cfg["eye"]
    kind = cfg["kind"]

    draw_shadow(d, cx + lunge // 2, base_y, 68, 20)
    cx += lunge

    if kind == "scarab":
        # Gleaming golden-lapis sacred scarab beetle
        cy = base_y - 46 + bob
        # 6 articulated legs
        for li in (-1, 0, 1):
            off = stride if (li % 2 == 0) else -stride
            for side in (-1, 1):
                lx = cx + side * 46 + li * 10
                ly = cy + 16 + li * 8
                d.line([(cx + side * 26, cy + 8), (lx, ly + off // 3), (lx + side * 16, base_y - 4)], fill=INK, width=10)
                d.line([(cx + side * 26, cy + 8), (lx, ly + off // 3), (lx + side * 16, base_y - 4)], fill=shade_c(accent, 0.8), width=4)
        # Wing shell carapace
        d.ellipse((cx - 56, cy - 38, cx + 56, cy + 34), fill=body, outline=INK, width=8)
        d.ellipse((cx - 42, cy - 30, cx + 42, cy + 14), fill=shade_c(body, 1.2))
        d.line([(cx, cy - 34), (cx, cy + 30)], fill=INK, width=6)
        # Lapis jewel stripe
        d.polygon([(cx, cy - 26), (cx + 24, cy), (cx, cy + 20), (cx - 24, cy)], fill=accent, outline=INK)
        d.ellipse((cx - 26, cy - 26, cx - 10, cy - 12), fill=(255, 255, 230, 210))
        # Head & golden pincers
        hx = cx + sx * (22 if not back else 12)
        hy = cy + (14 if not back else -24)
        d.ellipse((hx - 24, hy - 18, hx + 24, hy + 18), fill=shade_c(body, 0.88), outline=INK, width=7)
        if not back:
            for side in (-1, 1):
                d.line([(hx + sx * 12, hy + side * 8), (hx + sx * 36, hy + side * 18)], fill=INK, width=9)
                d.line([(hx + sx * 12, hy + side * 8), (hx + sx * 36, hy + side * 18)], fill=(255, 224, 96, 255), width=4)
            draw_eyes(d, hx, hy - 2, sx, eye, back, r=5, sep=10)
        if is_atk:
            draw_glow_arc(im, cx, cy, 58, (255, 215, 70), facing_right, atk_t)
        return

    if kind == "scorpion":
        cy = base_y - 44 + bob
        # Segmented curved venom tail arching overhead
        tail_swing = int(math.sin(atk_t * math.pi) * 28) if is_atk else int(math.sin(phase) * 6)
        t_pts = [
            (cx - sx * 34, cy),
            (cx - sx * 56, cy - 34),
            (cx - sx * 42, cy - 76),
            (cx - sx * 6 + sx * tail_swing, cy - 94 + tail_swing // 2),
            (cx + sx * (22 + tail_swing), cy - 72 + tail_swing),
        ]
        for i in range(len(t_pts) - 1):
            d.line([t_pts[i], t_pts[i + 1]], fill=INK, width=22 - i * 2)
            d.line([t_pts[i], t_pts[i + 1]], fill=shade_c(body, 0.85 + i * 0.05), width=12 - i)
        st = t_pts[-1]
        d.ellipse((st[0] - 11, st[1] - 11, st[0] + 11, st[1] + 11), fill=accent, outline=INK, width=5)
        # Legs
        for li in (-1, 0, 1):
            off = stride // 2 if (li % 2 == 0) else -stride // 2
            d.line([(cx + li * 16, cy + 12), (cx + li * 22 + off, base_y - 2)], fill=INK, width=10)
            d.line([(cx + li * 16, cy + 12), (cx + li * 22 + off, base_y - 2)], fill=shade_c(body, 0.7), width=4)
        # Armored body
        d.ellipse((cx - 52, cy - 26, cx + 52, cy + 28), fill=body, outline=INK, width=8)
        d.arc((cx - 38, cy - 18, cx + 38, cy + 18), start=190, end=350, fill=shade_c(body, 1.3), width=6)
        # Pincer claws
        if not back:
            for side in (-1, 1):
                px = cx + sx * 48
                py = cy + 6 + side * 20
                d.ellipse((px - 18, py - 14, px + 18, py + 14), fill=shade_c(body, 1.1), outline=INK, width=6)
            draw_eyes(d, cx + sx * 22, cy - 4, sx, eye, back, r=5, sep=9)
        if is_atk:
            draw_glow_arc(im, cx + sx * 10, cy - 20, 62, accent, facing_right, atk_t)
        return

    # Wolf or Giant Rat quadruped
    cy = base_y - 62 + bob
    # Tail
    tail_y = cy - 12 + int(math.sin(phase) * 8)
    if kind == "rat":
        d.line([(cx - sx * 44, cy + 6), (cx - sx * 86, cy + 18), (cx - sx * 104, tail_y + 18)], fill=INK, width=14, joint="curve")
        d.line([(cx - sx * 44, cy + 6), (cx - sx * 86, cy + 18), (cx - sx * 104, tail_y + 18)], fill=accent, width=6, joint="curve")
    else:
        tpts = [(cx - sx * 40, cy - 4), (cx - sx * 82, tail_y - 26), (cx - sx * 92, tail_y + 6), (cx - sx * 52, cy + 14)]
        d.polygon(tpts, fill=accent, outline=INK)
        d.line(tpts + [tpts[0]], fill=INK, width=7, joint="curve")

    # 4 legs
    leg_xs = [cx - 32 + stride, cx - 12 - stride, cx + 16 - stride, cx + 34 + stride]
    for lx in leg_xs:
        d.rounded_rectangle((lx - 9, cy + 16, lx + 9, base_y - 4), radius=6, fill=shade_c(body, 0.78), outline=INK, width=6)

    # Torso + frost/fur ruff
    d.ellipse((cx - 56, cy - 32, cx + 56, cy + 32), fill=body, outline=INK, width=8)
    d.ellipse((cx - 42, cy - 26, cx + 36, cy + 6), fill=shade_c(body, 1.16))
    # Mane / shoulder fur
    mx = cx + sx * 24
    d.ellipse((mx - 34, cy - 40, mx + 34, cy + 24), fill=accent, outline=INK, width=7)

    # Head + pointed ears
    hx = cx + sx * 40
    hy = cy - 26 + (4 if not back else -6)
    ear1 = [(hx - 18, hy - 14), (hx - 28, hy - 48), (hx - 2, hy - 26)]
    ear2 = [(hx + 18, hy - 14), (hx + 28, hy - 48), (hx + 2, hy - 26)]
    for ep in (ear1, ear2):
        d.polygon(ep, fill=body, outline=INK)
        d.line(ep + [ep[0]], fill=INK, width=6, joint="curve")
    d.ellipse((hx - 30, hy - 26, hx + 30, hy + 26), fill=body, outline=INK, width=7)
    if not back:
        # Snout & fangs
        d.ellipse((hx + sx * 10 - 16, hy + 2, hx + sx * 10 + 16, hy + 22), fill=shade_c(body, 1.18), outline=INK, width=5)
        d.ellipse((hx + sx * 20 - 5, hy + 6, hx + sx * 20 + 5, hy + 14), fill=INK)
        draw_eyes(d, hx, hy - 6, sx, eye, back, r=5, sep=11)
    if is_atk:
        draw_glow_arc(im, hx, hy, 56, eye, facing_right, atk_t)


def draw_golem_or_wisp(im, cfg, frame, is_atk, facing_right, back):
    """Ice Golem, Frost Giant Boss, Crystal Wisp, Crystal Golem, Moon Crystal Guardian Boss."""
    d = ImageDraw.Draw(im)
    cx, base_y = SS // 2, 232
    sx = 1 if facing_right else -1
    phase = (frame / 8.0) * math.tau
    atk_t = (frame / 7.0) if is_atk else 0.0
    lunge = int(math.sin(atk_t * math.pi) * 14) * sx if is_atk else 0

    body = cfg["body"]
    accent = cfg["accent"]
    eye = cfg["eye"]
    kind = cfg["kind"]

    if kind == "wisp":
        # Floating luminous crystal fairy/wisp
        hover = int(math.sin(phase) * 12)
        cy = 132 + hover
        draw_shadow(d, cx, base_y - 4, 38, 12)
        cx += lunge
        wing_flap = int(math.sin(phase * 2) * 14)
        for side in (-1, 1):
            wpts = [(cx + side * 12, cy), (cx + side * 66, cy - 34 + wing_flap), (cx + side * 74, cy + 8 + wing_flap // 2), (cx + side * 20, cy + 20)]
            d.polygon(wpts, fill=(accent[0], accent[1], accent[2], 210), outline=INK)
            d.line(wpts + [wpts[0]], fill=INK, width=6, joint="curve")
        # Faceted crystal body
        cpts = [(cx, cy - 52), (cx + 36, cy), (cx, cy + 54), (cx - 36, cy)]
        d.polygon(cpts, fill=body, outline=INK)
        d.polygon([(cx, cy - 52), (cx, cy + 54), (cx - 36, cy)], fill=shade_c(body, 1.22))
        d.line(cpts + [cpts[0]], fill=INK, width=8, joint="curve")
        draw_eyes(d, cx, cy - 4, sx, eye, back, r=6, sep=11)
        if is_atk:
            draw_glow_arc(im, cx, cy, 62, eye, facing_right, atk_t)
        return

    # Heavy Crystal/Ice Golem or Giant Boss
    is_boss = cfg.get("boss", False)
    bob = int(math.sin(phase * 2) * 6)
    stride = int(math.sin(phase) * 14)
    draw_shadow(d, cx + lunge // 2, base_y, 76 if is_boss else 62, 22)
    cx += lunge

    # Chunky crystalline legs
    for side, off in [(-1, stride), (1, -stride)]:
        lx = cx + side * (26 if is_boss else 22)
        d.rounded_rectangle((lx - 17, base_y - 68 + off // 2, lx + 17, base_y - 4 + off // 3), radius=8,
                            fill=shade_c(body, 0.72), outline=INK, width=7)

    # Massive faceted torso
    ty = base_y - (102 if is_boss else 98) + bob
    tw = 64 if is_boss else 52
    torso = [(cx - tw, ty - 34), (cx, ty - 54), (cx + tw, ty - 34), (cx + tw - 14, ty + 48), (cx, ty + 60), (cx - tw + 14, ty + 48)]
    d.polygon(torso, fill=body, outline=INK)
    d.polygon([(cx - tw, ty - 34), (cx, ty - 54), (cx, ty + 60), (cx - tw + 14, ty + 48)], fill=shade_c(body, 1.15))
    d.line(torso + [torso[0]], fill=INK, width=8, joint="curve")

    # Glowing arcane/ice chest core
    if not back:
        core = [(cx, ty - 14), (cx + 18, ty + 8), (cx, ty + 30), (cx - 18, ty + 8)]
        d.polygon(core, fill=eye, outline=INK)
        d.line(core + [core[0]], fill=INK, width=5, joint="curve")

    # Jagged crystal shoulder pauldrons
    for side in (-1, 1):
        px = cx + side * (tw + 4)
        ppts = [(px - side * 16, ty - 42), (px + side * 26, ty - 70 if is_boss else ty - 52), (px + side * 28, ty - 10), (px - side * 8, ty + 4)]
        d.polygon(ppts, fill=accent, outline=INK)
        d.line(ppts + [ppts[0]], fill=INK, width=7, joint="curve")

    # Heavy smashing arms
    arm_swing = int(math.sin(atk_t * math.pi) * 44) if is_atk else int(math.sin(phase) * 10)
    for side in (-1, 1):
        ax = cx + side * (tw + 14)
        ay = ty + 8 - (arm_swing if (side == sx and is_atk) else side * arm_swing // 2)
        d.rounded_rectangle((ax - 18, ay - 22, ax + 18, ay + 46), radius=10, fill=shade_c(body, 0.88), outline=INK, width=7)

    # Head + Crown for Boss
    hy = ty - 62
    hpts = [(cx - 28, hy - 22), (cx, hy - 36), (cx + 28, hy - 22), (cx + 24, hy + 20), (cx - 24, hy + 20)]
    d.polygon(hpts, fill=shade_c(body, 1.08), outline=INK)
    d.line(hpts + [hpts[0]], fill=INK, width=7, joint="curve")
    if is_boss:
        cpts = [(cx - 30, hy - 20), (cx - 34, hy - 44), (cx - 12, hy - 30), (cx, hy - 50), (cx + 12, hy - 30), (cx + 34, hy - 44), (cx + 30, hy - 20)]
        d.polygon(cpts, fill=eye, outline=INK)
        d.line(cpts + [cpts[0]], fill=INK, width=6, joint="curve")
    draw_eyes(d, cx, hy - 2, sx, eye, back, r=6, sep=12)
    if is_atk:
        draw_glow_arc(im, cx + sx * 18, ty, 78 if is_boss else 64, eye, facing_right, atk_t)


def draw_humanoid(im, cfg, frame, is_atk, facing_right, back):
    """Mummy, Pharaoh Boss, Dark Bone Knight, Bone Lich, Reaper Lord Boss, Phantom Jailer, Chained Wraith, Shadow Warden Boss."""
    d = ImageDraw.Draw(im)
    cx, base_y = SS // 2, 232
    sx = 1 if facing_right else -1
    phase = (frame / 8.0) * math.tau
    atk_t = (frame / 7.0) if is_atk else 0.0
    lunge = int(math.sin(atk_t * math.pi) * 16) * sx if is_atk else 0

    body = cfg["body"]
    accent = cfg["accent"]
    eye = cfg["eye"]
    kind = cfg["kind"]
    is_boss = cfg.get("boss", False)
    floating = kind in ("wraith", "lich", "reaper", "jailer")

    bob = int(math.sin(phase) * 9) if floating else int(math.sin(phase * 2) * 5)
    stride = int(math.sin(phase) * 14)
    draw_shadow(d, cx + lunge // 2, base_y, 62 if is_boss else 50, 18)
    cx += lunge

    # Lower body: ragged floating spectral hem OR armored legs
    ty = base_y - (104 if is_boss else 102) + bob
    if floating:
        hem = [
            (cx - 42, ty + 18), (cx + 42, ty + 18),
            (cx + 52, base_y - 18 + bob), (cx + 26, base_y - 34 + bob),
            (cx, base_y - 12 + bob), (cx - 26, base_y - 34 + bob),
            (cx - 52, base_y - 18 + bob),
        ]
        d.polygon(hem, fill=shade_c(body, 0.82), outline=INK)
        d.line(hem + [hem[0]], fill=INK, width=7, joint="curve")
    else:
        for side, off in [(-1, stride), (1, -stride)]:
            lx = cx + side * 18
            d.rounded_rectangle((lx - 13, base_y - 62 + off // 2, lx + 13, base_y - 4 + off // 3), radius=6,
                                fill=shade_c(body, 0.72), outline=INK, width=7)

    # Cloak / Torso
    tw = 48 if is_boss else 40
    torso = [(cx - tw, ty - 28), (cx + tw, ty - 28), (cx + tw - 8, ty + 46), (cx - tw + 8, ty + 46)]
    d.polygon(torso, fill=body, outline=INK)
    d.line(torso + [torso[0]], fill=INK, width=8, joint="curve")

    # Kind-specific torso details
    if kind == "mummy":
        for by in range(ty - 16, ty + 42, 14):
            d.line([(cx - tw + 6, by), (cx + tw - 6, by + 6)], fill=shade_c(body, 0.68), width=5)
    elif kind == "pharaoh":
        # Golden royal collar & belt
        d.arc((cx - 38, ty - 42, cx + 38, ty + 4), start=10, end=170, fill=(252, 204, 64, 255), width=14)
        d.rectangle((cx - tw + 8, ty + 24, cx + tw - 8, ty + 40), fill=(252, 204, 64, 255), outline=INK, width=5)
    elif kind in ("knight", "warden"):
        # Breastplate trim & belt
        d.line([(cx, ty - 24), (cx, ty + 42)], fill=accent, width=6)
        d.rectangle((cx - tw + 8, ty + 22, cx + tw - 8, ty + 38), fill=accent, outline=INK, width=5)
    elif kind == "wraith":
        # Heavy iron chains wrapped across chest
        d.line([(cx - 38, ty - 14), (cx + 38, ty + 32)], fill=INK, width=12)
        d.line([(cx - 38, ty - 14), (cx + 38, ty + 32)], fill=(156, 168, 184, 255), width=5)
        d.line([(cx + 38, ty - 14), (cx - 38, ty + 32)], fill=INK, width=12)
        d.line([(cx + 38, ty - 14), (cx - 38, ty + 32)], fill=(156, 168, 184, 255), width=5)

    # Weapon in primary hand (swings dynamically during Attack!)
    wx = cx + sx * (tw + 14)
    wy = ty + 6 - (int(math.sin(atk_t * math.pi) * 32) if is_atk else 0)
    if kind in ("knight", "warden"):
        # Greatsword / Halberd
        tip_x = wx + sx * (42 if is_atk else 14)
        tip_y = wy - (28 if is_atk else 68)
        d.line([(wx, wy + 24), (tip_x, tip_y)], fill=INK, width=18)
        d.line([(wx, wy + 24), (tip_x, tip_y)], fill=accent, width=9)
        d.line([(wx - 12, wy + 4), (wx + 12, wy + 4)], fill=INK, width=10)
    elif kind == "reaper":
        # Massive curved Soul Scythe
        sx0, sy0 = wx - sx * 10, wy + 44
        sx1, sy1 = wx + sx * (24 if is_atk else 14), wy - 56
        d.line([(sx0, sy0), (sx1, sy1)], fill=INK, width=14)
        d.line([(sx0, sy0), (sx1, sy1)], fill=(134, 92, 62, 255), width=6)
        blade = [(sx1, sy1), (sx1 - sx * 62, sy1 + 14), (sx1 - sx * 42, sy1 + 36), (sx1 - sx * 6, sy1 + 16)]
        d.polygon(blade, fill=eye, outline=INK)
        d.line(blade + [blade[0]], fill=INK, width=6, joint="curve")
    elif kind in ("lich", "pharaoh", "jailer"):
        # Glowing staff / royal crook / iron lantern pole
        tx, ty_top = wx + sx * (24 if is_atk else 8), wy - 64
        d.line([(wx, wy + 42), (tx, ty_top)], fill=INK, width=13)
        d.line([(wx, wy + 42), (tx, ty_top)], fill=accent, width=6)
        d.ellipse((tx - 16, ty_top - 16, tx + 16, ty_top + 16), fill=eye, outline=INK, width=6)
        d.ellipse((tx - 6, ty_top - 6, tx + 2, ty_top + 2), fill=(255, 255, 255, 230))

    # Head / Hood / Helm / Nemes
    hy = ty - 56
    if kind == "pharaoh":
        # Striped golden-lapis Nemes headdress
        npts = [(cx - 46, hy + 24), (cx - 38, hy - 34), (cx, hy - 48), (cx + 38, hy - 34), (cx + 46, hy + 24), (cx + 22, hy + 24), (cx - 22, hy + 24)]
        d.polygon(npts, fill=(252, 204, 64, 255), outline=INK)
        for ny in range(hy - 22, hy + 18, 12):
            d.line([(cx - 38, ny), (cx + 38, ny)], fill=(36, 76, 168, 255), width=5)
        d.line(npts + [npts[0]], fill=INK, width=7, joint="curve")
        d.ellipse((cx - 24, hy - 22, cx + 24, hy + 22), fill=(68, 92, 74, 255), outline=INK, width=6)
    elif kind in ("lich", "reaper", "wraith", "jailer"):
        # Pointed dark hood
        hpts = [(cx - 36, hy + 24), (cx - 32, hy - 22), (cx, hy - 48), (cx + 32, hy - 22), (cx + 36, hy + 24)]
        d.polygon(hpts, fill=shade_c(body, 0.92), outline=INK)
        d.line(hpts + [hpts[0]], fill=INK, width=7, joint="curve")
        if is_boss:
            # Curved demon/reaper horns
            for side in (-1, 1):
                hp = [(cx + side * 20, hy - 22), (cx + side * 44, hy - 44), (cx + side * 32, hy - 12)]
                d.polygon(hp, fill=accent, outline=INK)
                d.line(hp + [hp[0]], fill=INK, width=6, joint="curve")
        if not back:
            d.ellipse((cx - 22, hy - 18, cx + 22, hy + 20), fill=(24, 18, 28, 255), outline=INK, width=5)
    else:
        # Helm / Mummy head
        d.ellipse((cx - 28, hy - 28, cx + 28, hy + 26), fill=shade_c(body, 1.12), outline=INK, width=7)
        if kind in ("knight", "warden"):
            # Plume / horns
            if is_boss:
                for side in (-1, 1):
                    hp = [(cx + side * 20, hy - 20), (cx + side * 48, hy - 50), (cx + side * 32, hy - 8)]
                    d.polygon(hp, fill=accent, outline=INK)
                    d.line(hp + [hp[0]], fill=INK, width=6, joint="curve")
            else:
                d.polygon([(cx - 10, hy - 26), (cx + 10, hy - 26), (cx + 22, hy - 54), (cx - 4, hy - 48)], fill=eye, outline=INK)
        elif kind == "mummy":
            d.line([(cx - 24, hy - 10), (cx + 24, hy - 6)], fill=shade_c(body, 0.7), width=4)
            d.line([(cx - 22, hy + 10), (cx + 22, hy + 14)], fill=shade_c(body, 0.7), width=4)

    draw_eyes(d, cx, hy - 2, sx, eye, back, r=6, sep=11)
    if is_atk:
        draw_glow_arc(im, cx + sx * 16, ty, 74 if is_boss else 60, eye, facing_right, atk_t)


ENEMIES = [
    # 1. Rừng Băng Giá (3)
    dict(key="IceWolf",           draw=draw_quadruped,      kind="wolf",     body=(214, 238, 252, 255), accent=(118, 198, 242, 255), eye=(76, 238, 255, 255)),
    dict(key="IceGolem",          draw=draw_golem_or_wisp,  kind="golem",    body=(138, 210, 246, 255), accent=(196, 242, 255, 255), eye=(72, 244, 255, 255)),
    dict(key="FrostGiantBoss",    draw=draw_golem_or_wisp,  kind="golem",    body=(96, 168, 224, 255),  accent=(188, 240, 255, 255), eye=(118, 252, 255, 255), boss=True),
    # 2. Hang Làng Elf - Tầng 2 (3)
    dict(key="CrystalWisp",       draw=draw_golem_or_wisp,  kind="wisp",     body=(92, 236, 244, 255),  accent=(192, 134, 255, 255), eye=(244, 255, 168, 255)),
    dict(key="CrystalGolem",      draw=draw_golem_or_wisp,  kind="golem",    body=(118, 86, 184, 255),  accent=(86, 232, 242, 255),  eye=(118, 255, 236, 255)),
    dict(key="MoonCrystalBoss",   draw=draw_golem_or_wisp,  kind="golem",    body=(82, 62, 158, 255),   accent=(114, 246, 255, 255), eye=(255, 232, 128, 255), boss=True),
    # 3. Bên trong Kim Tự Tháp (3)
    dict(key="GoldenScarab",      draw=draw_quadruped,      kind="scarab",   body=(244, 196, 56, 255),  accent=(42, 108, 212, 255),  eye=(102, 255, 174, 255)),
    dict(key="AncientMummy",      draw=draw_humanoid,       kind="mummy",    body=(222, 206, 168, 255), accent=(168, 146, 104, 255), eye=(96, 255, 128, 255)),
    dict(key="RisenPharaohBoss",  draw=draw_humanoid,       kind="pharaoh",  body=(48, 84, 156, 255),   accent=(252, 204, 64, 255),  eye=(88, 255, 146, 255), boss=True),
    # 4. Bên trong Lâu Đài Xương (3)
    dict(key="DarkBoneKnight",    draw=draw_humanoid,       kind="knight",   body=(58, 56, 70, 255),    accent=(176, 186, 204, 255), eye=(255, 62, 74, 255)),
    dict(key="BoneLich",          draw=draw_humanoid,       kind="lich",     body=(92, 46, 134, 255),   accent=(214, 188, 114, 255), eye=(112, 255, 196, 255)),
    dict(key="ReaperLordBoss",    draw=draw_humanoid,       kind="reaper",   body=(42, 26, 46, 255),    accent=(206, 42, 54, 255),   eye=(255, 68, 92, 255), boss=True),
    # 5. Nhà tù Kinh thành B1-B5 (5)
    dict(key="DungeonRat",        draw=draw_quadruped,      kind="rat",      body=(124, 106, 98, 255),  accent=(196, 136, 138, 255), eye=(255, 68, 68, 255)),
    dict(key="PhantomJailer",     draw=draw_humanoid,       kind="jailer",   body=(66, 82, 102, 255),   accent=(186, 148, 76, 255),  eye=(255, 198, 72, 255)),
    dict(key="ChainedWraith",     draw=draw_humanoid,       kind="wraith",   body=(64, 116, 132, 255),  accent=(166, 178, 194, 255), eye=(114, 252, 224, 255)),
    dict(key="VenomScorpion",     draw=draw_quadruped,      kind="scorpion", body=(116, 52, 68, 255),   accent=(134, 242, 68, 255),  eye=(198, 255, 86, 255)),
    dict(key="ShadowWardenBoss",  draw=draw_humanoid,       kind="warden",   body=(52, 34, 78, 255),    accent=(212, 72, 86, 255),   eye=(255, 88, 224, 255), boss=True),
]


def render_sheet(cfg, is_atk):
    sheet = Image.new("RGBA", (CELL * 8, CELL * 4), (0, 0, 0, 0))
    # Row 0=SW (front-left), 1=SE (front-right), 2=NE (back-right), 3=NW (back-left)
    dirs = [(False, False), (True, False), (True, True), (False, True)]
    for r, (facing_right, back) in enumerate(dirs):
        for c in range(8):
            cell_hi = Image.new("RGBA", (SS, SS), (0, 0, 0, 0))
            cfg["draw"](cell_hi, cfg, c, is_atk, facing_right, back)
            cell = cell_hi.resize((CELL, CELL), Image.LANCZOS)
            sheet.paste(cell, (c * CELL, r * CELL), cell)
    suffix = "AttackSheet" if is_atk else "WalkSheet"
    out_path = os.path.join(OUT_DIR, f"{cfg['key']}_{suffix}.png")
    sheet.save(out_path, "PNG", optimize=True)
    return out_path, sheet


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    previews = []
    for cfg in ENEMIES:
        wp, ws = render_sheet(cfg, is_atk=False)
        ap, as_ = render_sheet(cfg, is_atk=True)
        # Extract SE walk frame 0 and SE attack frame 4 for contact sheet
        w_fr = ws.crop((0, CELL, CELL, CELL * 2))
        a_fr = as_.crop((4 * CELL, CELL, 5 * CELL, CELL * 2))
        previews.append((cfg["key"], w_fr, a_fr))

    # Build contact sheet preview: 6 cols x 3 rows, each tile shows Walk + Attack side-by-side
    cols, tw, th = 4, 220, 128
    rows = (len(previews) + cols - 1) // cols
    board = Image.new("RGBA", (cols * tw, rows * th), (24, 28, 38, 255))
    bd = ImageDraw.Draw(board)
    for i, (key, wf, af) in enumerate(previews):
        x, y = (i % cols) * tw, (i // cols) * th
        bd.rectangle((x + 4, y + 4, x + tw - 4, y + th - 4), fill=(40, 46, 62, 255), outline=(120, 138, 170, 255), width=1)
        w2 = wf.resize((96, 96), Image.LANCZOS)
        a2 = af.resize((96, 96), Image.LANCZOS)
        board.alpha_composite(w2, (x + 10, y + 6))
        board.alpha_composite(a2, (x + 112, y + 6))
        bd.text((x + 10, y + th - 20), f"{key} (Walk | Atk)", fill=(238, 242, 250, 255))

    out_prev = os.path.join(SCRATCH, "new_enemies_preview.png")
    board.save(out_prev)
    print(f"Generated {len(ENEMIES) * 2} sprite sheets ({len(ENEMIES)} enemies x Walk/Attack) -> {OUT_DIR}")
    print(f"Preview saved -> {out_prev}")


if __name__ == "__main__":
    main()
