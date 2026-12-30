#!/usr/bin/env python3
"""Redraw crisp 4x-supersampled 2:1 isometric dungeon stone staircases for Capital Prison:
- Assets/Resources/FantasiaPrison/prison_stairs_down.png (152x118 RGBA, pivot 0.5, 0.44)
- Assets/Resources/FantasiaPrison/prison_stairs_up.png   (152x134 RGBA, pivot 0.5, 0.24)
Preserves existing Unity .meta GUIDs by overwriting PNGs in place.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(REPO, "Assets/Resources/FantasiaPrison")
SCRATCH = "/home/pc/.gemini/antigravity/brain/1faad83d-1de9-4954-a2aa-f1fea6d820cc/scratch"
S = 4  # 4x supersample factor

INK = (20, 22, 26, 255)
IRON_DARK = (44, 48, 56, 255)
IRON_MID = (78, 86, 98, 255)
IRON_HI = (132, 144, 160, 255)


def make_stone_noise(w, h, seed=42, base=(122, 128, 136), amp=22, moss_prob=0.14):
    rng = np.random.default_rng(seed)
    # Multi-scale smooth noise for authentic weathered dungeon slate
    n_lo = rng.normal(0, 1, (max(4, h // 24), max(4, w // 24)))
    n_md = rng.normal(0, 1, (max(8, h // 10), max(8, w // 10)))
    n_hi = rng.normal(0, 1, (max(16, h // 4), max(16, w // 4)))

    def up(arr):
        im = Image.fromarray(np.clip((arr * 0.25 + 0.5) * 255, 0, 255).astype(np.uint8))
        return np.array(im.resize((w, h), Image.BICUBIC), dtype=np.float32) / 255.0 - 0.5

    field = up(n_lo) * 1.15 + up(n_md) * 0.7 + up(n_hi) * 0.35
    rgb = np.zeros((h, w, 3), dtype=np.float32)
    for c in range(3):
        rgb[:, :, c] = base[c] + field * amp * 2.2

    # Subtle green-grey dungeon moss flecks matching prison_floor_stone.png
    m_lo = rng.uniform(0, 1, (max(4, h // 18), max(4, w // 18)))
    m_im = Image.fromarray((m_lo * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
    m = np.array(m_im, dtype=np.float32) / 255.0
    moss = np.clip((m - (1.0 - moss_prob * 1.8)) * 3.8, 0.0, 0.42)[:, :, None]
    moss_col = np.array([76, 94, 72], dtype=np.float32)[None, None, :]
    rgb = rgb * (1.0 - moss) + moss_col * moss
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")


def paste_poly_tex(canvas, pts, tex_rgb, outline_w=0, outline_col=INK, shade=1.0, add_rgb=None):
    w, h = canvas.size
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    arr = np.array(tex_rgb, dtype=np.float32) * shade
    if add_rgb is not None:
        arr += np.array(add_rgb, dtype=np.float32)[None, None, :]
    layer = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    layer.putalpha(mask)
    canvas.alpha_composite(layer)
    if outline_w > 0:
        d = ImageDraw.Draw(canvas)
        d.line(pts + [pts[0]], fill=outline_col, width=outline_w, joint="curve")


def draw_iron_post(d, bx, by, top_y, w_px):
    # Base plinth
    d.rectangle((bx - w_px - 3, by - 5, bx + w_px + 3, by + 5), fill=IRON_DARK, outline=INK, width=4)
    # Main wrought-iron shaft
    d.rectangle((bx - w_px, top_y, bx + w_px, by), fill=IRON_DARK, outline=INK, width=5)
    d.rectangle((bx - w_px + 4, top_y + 4, bx - 1, by - 4), fill=IRON_MID)
    d.line([(bx - w_px + 6, top_y + 8), (bx - w_px + 6, by - 8)], fill=IRON_HI, width=3)
    # Chamfered medieval finial cap (not a goofy ball!)
    cap = [
        (bx - w_px - 4, top_y + 2),
        (bx - w_px - 4, top_y - 8),
        (bx, top_y - 16),
        (bx + w_px + 4, top_y - 8),
        (bx + w_px + 4, top_y + 2),
    ]
    d.polygon(cap, fill=IRON_MID, outline=INK)
    d.line(cap + [cap[0]], fill=INK, width=4, joint="curve")
    d.line([(bx - w_px, top_y - 7), (bx, top_y - 13)], fill=IRON_HI, width=3)


def draw_iron_rail(d, p0, p1, w_outer=16, w_mid=9):
    d.line([p0, p1], fill=INK, width=w_outer, joint="curve")
    d.line([p0, p1], fill=IRON_DARK, width=w_mid + 3, joint="curve")
    d.line([(p0[0], p0[1] - 2), (p1[0], p1[1] - 2)], fill=IRON_HI, width=4, joint="curve")


def build_stairs_down():
    W, H = 152 * S, 118 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    tex_rim = make_stone_noise(W, H, seed=101, base=(136, 142, 150), amp=20, moss_prob=0.16)
    tex_step = make_stone_noise(W, H, seed=202, base=(118, 124, 134), amp=22, moss_prob=0.14)
    tex_wall = make_stone_noise(W, H, seed=303, base=(86, 92, 102), amp=20, moss_prob=0.22)

    # Outer 2:1 isometric curb diamond (centered to match pivot y=0.44)
    # Center = (304, 286), half-width = 250, half-height = 125
    cx, cy = W // 2, int(H * 0.62)
    hw, hh = 256, 128

    top = (cx, cy - hh)
    right = (cx + hw, cy)
    bottom = (cx, cy + hh)
    left = (cx - hw, cy)

    # Subtle outer ground thickness (beveled stone skirt on front two edges)
    skirt_h = 18
    paste_poly_tex(im, [left, bottom, (bottom[0], bottom[1] + skirt_h), (left[0], left[1] + skirt_h)], tex_wall, outline_w=5, shade=0.72)
    paste_poly_tex(im, [bottom, right, (right[0], right[1] + skirt_h), (bottom[0], bottom[1] + skirt_h)], tex_wall, outline_w=5, shade=0.58)

    # Top stone curb frame
    paste_poly_tex(im, [top, right, bottom, left], tex_rim, outline_w=6, shade=1.02)

    # Ashlar mortar joints on curb frame
    for t in (0.25, 0.5, 0.75):
        # Back-left edge ticks
        p_o = (top[0] + (left[0] - top[0]) * t, top[1] + (left[1] - top[1]) * t)
        p_i = (p_o[0] + 24, p_o[1] + 22)
        d.line([p_o, p_i], fill=(42, 46, 54, 190), width=4)
        # Back-right edge ticks
        p_o = (top[0] + (right[0] - top[0]) * t, top[1] + (right[1] - top[1]) * t)
        p_i = (p_o[0] - 24, p_o[1] + 22)
        d.line([p_o, p_i], fill=(42, 46, 54, 190), width=4)
        # Front-left edge ticks
        p_o = (left[0] + (bottom[0] - left[0]) * t, left[1] + (bottom[1] - left[1]) * t)
        p_i = (p_o[0] + 20, p_o[1] - 18)
        d.line([p_o, p_i], fill=(42, 46, 54, 190), width=4)
        # Front-right edge ticks
        p_o = (bottom[0] + (right[0] - bottom[0]) * t, bottom[1] + (right[1] - bottom[1]) * t)
        p_i = (p_o[0] - 20, p_o[1] - 18)
        d.line([p_o, p_i], fill=(42, 46, 54, 190), width=4)

    # Inner rectangular stairwell opening (strictly inset inside the curb!)
    inset = 0.78
    i_top = (cx, cy - int(hh * inset))
    i_right = (cx + int(hw * inset), cy)
    i_bottom = (cx, cy + int(hh * inset))
    i_left = (cx - int(hw * inset), cy)

    # Deep pit background layer (dark dungeon void)
    pit_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pit_mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(pit_mask).polygon([i_top, i_right, i_bottom, i_left], fill=255)
    pit_d = ImageDraw.Draw(pit_layer)
    pit_d.polygon([i_top, i_right, i_bottom, i_left], fill=(10, 12, 18, 255))

    # Inner back-left & back-right retaining stone walls (visible inside the pit)
    wall_drop = 155
    wl = [i_left, i_top, (i_top[0], i_top[1] + wall_drop), (i_left[0], i_left[1] + wall_drop)]
    wr = [i_top, i_right, (i_right[0], i_right[1] + wall_drop), (i_top[0], i_top[1] + wall_drop)]
    paste_poly_tex(pit_layer, wl, tex_wall, outline_w=3, shade=0.68)
    paste_poly_tex(pit_layer, wr, tex_wall, outline_w=3, shade=0.46)

    # Course lines inside pit retaining walls
    for dy in (28, 56, 84, 112):
        pit_d.line([(i_left[0], i_left[1] + dy), (i_top[0], i_top[1] + dy)], fill=(26, 28, 34, 180), width=4)
        pit_d.line([(i_top[0], i_top[1] + dy), (i_right[0], i_right[1] + dy)], fill=(20, 22, 28, 190), width=4)

    # 6 clean stone steps descending along the SW->NE axis (from left-bottom edge into top-right void)
    # Parameter u moves from front-left opening (u=0) toward back-right darkness (u=1)
    def lerp(a, b, t):
        return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)

    n_steps = 6
    for i in range(n_steps):
        u0 = i / n_steps * 0.90
        u1 = (i + 1) / n_steps * 0.90
        drop = i * 24
        next_drop = (i + 1) * 24

        # Step tread endpoints (parallel to left->bottom edge, marching along left->top direction)
        p_bl = lerp(i_left, i_top, u0)
        p_br = lerp(i_bottom, i_right, u0)
        p_fl = lerp(i_left, i_top, u1)
        p_fr = lerp(i_bottom, i_right, u1)

        tread = [
            (p_bl[0], p_bl[1] + drop),
            (p_br[0], p_br[1] + drop),
            (p_fr[0], p_fr[1] + drop),
            (p_fl[0], p_fl[1] + drop),
        ]
        riser = [
            (p_fl[0], p_fl[1] + drop),
            (p_fr[0], p_fr[1] + drop),
            (p_fr[0], p_fr[1] + next_drop),
            (p_fl[0], p_fl[1] + next_drop),
        ]
        t_shade = max(0.16, 0.98 - i * 0.145)
        r_shade = max(0.10, 0.56 - i * 0.09)
        paste_poly_tex(pit_layer, tread, tex_step, outline_w=4, shade=t_shade)
        paste_poly_tex(pit_layer, riser, tex_step, outline_w=4, shade=r_shade)

        # Crisp light bevel along front lip of each step
        if i < n_steps - 1:
            hi_alpha = max(30, 155 - i * 24)
            pit_d.line([tread[3], tread[2]], fill=(205, 214, 224, hi_alpha), width=4)

    # Dark ambient gradient deepening into the back-right stairwell abyss
    yg, xg = np.mgrid[0:H, 0:W].astype(np.float32)
    # Direction from i_left->i_top (descending axis)
    dx, dy = i_top[0] - i_left[0], i_top[1] - i_left[1]
    dlen = dx * dx + dy * dy
    proj = ((xg - i_left[0]) * dx + (yg - i_left[1]) * dy) / dlen
    proj_mid = ((xg - i_bottom[0]) * dx + (yg - i_bottom[1]) * dy) / dlen
    depth = np.clip((proj + proj_mid) * 0.5, 0.0, 1.0)
    dark_alpha = np.clip((depth - 0.35) / 0.65, 0.0, 1.0) ** 1.4 * 205.0
    dark_overlay = Image.new("RGBA", (W, H), (6, 8, 14, 0))
    dark_overlay.putalpha(Image.fromarray(dark_alpha.astype(np.uint8), "L"))
    pit_layer.alpha_composite(dark_overlay)

    # Strictly clip the ENTIRE pit & steps to the inner curb diamond!
    clipped_pit = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    clipped_pit.paste(pit_layer, (0, 0), pit_mask)
    im.alpha_composite(clipped_pit)

    # Crisp dark bevel outline around the inner opening
    d.line([i_top, i_right, i_bottom, i_left, i_top], fill=INK, width=7, joint="curve")
    # Bright stone highlight along front-lower lip edges
    d.line([left, bottom, right], fill=(198, 208, 218, 130), width=4)

    # Wrought-iron safety guardrail along back-left and back-right edges ONLY (front stays open!)
    post_h = 112
    p_l = (left[0] + 24, left[1])
    p_t = (top[0], top[1] + 14)
    p_r = (right[0] - 24, right[1])

    # Mid crossbars (lower rail)
    draw_iron_rail(d, (p_l[0], p_l[1] - int(post_h * 0.48)), (p_t[0], p_t[1] - int(post_h * 0.48)), w_outer=11, w_mid=6)
    draw_iron_rail(d, (p_t[0], p_t[1] - int(post_h * 0.48)), (p_r[0], p_r[1] - int(post_h * 0.48)), w_outer=11, w_mid=6)
    # Top rails
    draw_iron_rail(d, (p_l[0], p_l[1] - post_h), (p_t[0], p_t[1] - post_h), w_outer=16, w_mid=9)
    draw_iron_rail(d, (p_t[0], p_t[1] - post_h), (p_r[0], p_r[1] - post_h), w_outer=16, w_mid=9)

    # Three wrought-iron bollards with chamfered caps
    draw_iron_post(d, p_l[0], p_l[1], p_l[1] - post_h, 11)
    draw_iron_post(d, p_t[0], p_t[1], p_t[1] - post_h, 11)
    draw_iron_post(d, p_r[0], p_r[1], p_r[1] - post_h, 11)

    # Subtle warm torch reflection from top corner sconce (very restrained, atmospheric!)
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((p_t[0] - 48, p_t[1] - post_h - 60, p_t[0] + 48, p_t[1] - post_h + 36), fill=(255, 178, 76, 85))
    glow = glow.filter(ImageFilter.GaussianBlur(18))
    im.alpha_composite(glow)

    # Small wall-mounted iron torch lantern on the top corner bollard
    tx, ty = p_t[0], p_t[1] - post_h - 28
    d.polygon([(tx - 10, ty + 16), (tx + 10, ty + 16), (tx + 6, ty - 2), (tx - 6, ty - 2)], fill=IRON_DARK, outline=INK)
    d.ellipse((tx - 9, ty - 22, tx + 9, ty - 2), fill=(255, 140, 36, 255), outline=(180, 68, 12, 220), width=2)
    d.ellipse((tx - 5, ty - 16, tx + 5, ty - 5), fill=(255, 232, 128, 255))

    final = im.resize((152, 118), Image.LANCZOS)
    out = os.path.join(OUT_DIR, "prison_stairs_down.png")
    final.save(out, "PNG", optimize=True)
    return out, final


def build_stairs_up():
    W, H = 152 * S, 134 * S
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    tex_tread = make_stone_noise(W, H, seed=404, base=(134, 140, 148), amp=20, moss_prob=0.14)
    tex_riser = make_stone_noise(W, H, seed=505, base=(96, 102, 112), amp=18, moss_prob=0.20)
    tex_side = make_stone_noise(W, H, seed=606, base=(86, 92, 102), amp=22, moss_prob=0.24)

    # Soft ground drop shadow (matches shifted stair base)
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([(104, 428), (244, 502), (528, 362), (388, 288)], fill=(0, 0, 0, 105))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(14)))

    # 5 solid chiseled stone steps rising from SW (bottom-left) to NE (upper-right)
    n = 5
    dx, dy = 60, -30   # 2:1 isometric step advance along NE axis
    rise = 36           # vertical rise per step
    wx, wy = 140, 70    # step width vector (along SE axis)
    base_x, base_y = 98, 412

    # Clean top landing with no clipped outer aura

    # Draw from bottom to top, then solid ashlar stone side-wall columns
    for i in range(n):
        sx = base_x + i * dx
        sy = base_y + i * dy - i * rise

        # Front riser (facing SW)
        r_bl = (sx, sy)
        r_br = (sx + wx, sy + wy)
        r_tr = (sx + wx, sy + wy - rise)
        r_tl = (sx, sy - rise)
        paste_poly_tex(im, [r_bl, r_br, r_tr, r_tl], tex_riser, outline_w=5, shade=0.92 + i * 0.03)
        # Stone joint vertical line on riser
        mid_b = ((r_bl[0] + r_br[0]) * 0.5, (r_bl[1] + r_br[1]) * 0.5)
        mid_t = ((r_tl[0] + r_tr[0]) * 0.5, (r_tl[1] + r_tr[1]) * 0.5)
        d.line([mid_b, mid_t], fill=(38, 42, 48, 170), width=4)

        # Side masonry wall column (facing SE) grounded straight down to base plane
        depth_w = dx + 12 if i == n - 1 else dx
        depth_h = dy - 6 if i == n - 1 else dy
        g_y0 = base_y + i * dy + wy
        g_y1 = base_y + (i + 1) * dy + wy
        s_bl = (sx + wx, g_y0)
        s_br = (sx + wx + dx, g_y1)
        s_tr = (sx + wx + dx, sy + wy - rise + dy)
        s_tl = (sx + wx, sy + wy - rise)
        paste_poly_tex(im, [s_bl, s_br, s_tr, s_tl], tex_side, outline_w=5, shade=0.78 - i * 0.02)
        # Ashlar brick courses on side wall
        cur_y = s_tl[1] + 34
        row_idx = 0
        while cur_y < s_bl[1] - 10:
            y_r = cur_y + dy
            d.line([(s_tl[0], cur_y), (s_tr[0], y_r)], fill=(28, 32, 38, 175), width=4)
            if row_idx % 2 == 1:
                mx = (s_tl[0] + s_tr[0]) * 0.5
                my = (cur_y + y_r) * 0.5
                d.line([(mx, my), (mx, min(my + 34, (s_bl[1] + s_br[1]) * 0.5))], fill=(28, 32, 38, 150), width=4)
            cur_y += 34
            row_idx += 1

        # Top horizontal stone tread
        t_bl = r_tl
        t_br = r_tr
        t_tr = (sx + wx + dx, sy + wy - rise + dy)
        t_tl = (sx + dx, sy - rise + dy)
        tread_shade = 0.96 + i * 0.045
        paste_poly_tex(im, [t_bl, t_br, t_tr, t_tl], tex_tread, outline_w=5, shade=tread_shade)
        # Subtle worn slab joint across tread
        mt_l = ((t_bl[0] + t_tl[0]) * 0.5, (t_bl[1] + t_tl[1]) * 0.5)
        mt_r = ((t_br[0] + t_tr[0]) * 0.5, (t_br[1] + t_tr[1]) * 0.5)
        d.line([mt_l, mt_r], fill=(46, 50, 58, 120), width=3)
        # Crisp bright front edge bevel
        d.line([t_bl, t_br], fill=(224, 232, 240, 175), width=4)
        d.line([t_br, t_tr], fill=(208, 218, 230, 130), width=3)

    # Sturdy wrought-iron handrail running along the back-left (NW) edge
    post_h = 74
    posts = [
        (base_x + 16, base_y - rise + 12),
        (base_x + 2 * dx + 16, base_y + 2 * dy - 3 * rise + 12),
        (base_x + (n - 1) * dx + 38, base_y + (n - 1) * dy - n * rise + 2),
    ]
    # Mid & top angled iron rails
    for frac, wo, wm in [(0.48, 11, 6), (1.0, 16, 9)]:
        draw_iron_rail(d, (posts[0][0], posts[0][1] - int(post_h * frac)),
                       (posts[-1][0], posts[-1][1] - int(post_h * frac)), w_outer=wo, w_mid=wm)
    for px, py in posts:
        draw_iron_post(d, px, py, py - post_h, 10)

    final = im.resize((152, 134), Image.LANCZOS)
    out = os.path.join(OUT_DIR, "prison_stairs_up.png")
    final.save(out, "PNG", optimize=True)
    return out, final


def main():
    p_down, im_down = build_stairs_down()
    p_up, im_up = build_stairs_up()

    # Side-by-side enlarged preview on dark dungeon stone floor background
    prev = Image.new("RGBA", (680, 320), (46, 50, 58, 255))
    pd = ImageDraw.Draw(prev)
    for lbl, img, x0 in [("prison_stairs_down (152x118)", im_down, 28), ("prison_stairs_up (152x134)", im_up, 356)]:
        pd.rectangle((x0 - 8, 24, x0 + 304, 292), fill=(68, 74, 84, 255), outline=(140, 152, 168, 255), width=2)
        up = img.resize((img.width * 2, img.height * 2), Image.NEAREST)
        prev.alpha_composite(up, (x0 + (296 - up.width) // 2, 32 + (248 - up.height) // 2))
        pd.text((x0 + 8, 298), lbl, fill=(240, 244, 250, 255))
    out_prev = os.path.join(SCRATCH, "prison_stairs_preview.png")
    prev.save(out_prev)
    print(f"Saved:\n  {p_down} {im_down.size} {im_down.mode}\n  {p_up} {im_up.size} {im_up.mode}\n  {out_prev}")


if __name__ == "__main__":
    main()
