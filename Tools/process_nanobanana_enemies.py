#!/usr/bin/env python3
"""Post-process raw Nano Banana 8x4 enemy sprite sheets into game-ready
1344x756 RGBA transparent PNG sheets (8 cols x 4 rows, 168x189 per cell)
aligned to Fantasia Chronicles' isometric standard:
  Row 0 (top)    = SW (front-left)
  Row 1          = SE (front-right)
  Row 2          = NE (back-right)
  Row 3 (bottom) = NW (back-left)
Feet baseline placed at y = 171 (18px from bottom of 189px cell, pivot y = 18/189).
"""
import collections
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

OUT_W, OUT_H = 1344, 756
COLS, ROWS = 8, 4
CELL_W, CELL_H = OUT_W // COLS, OUT_H // ROWS  # 168 x 189
FOOT_MARGIN = 18  # pixels from bottom of cell (matches pivot 18f/189f)
TOP_MARGIN = 6
SIDE_MARGIN = 4


def remove_white_bg(rgb_arr: np.ndarray, remove_interior_holes: bool = True) -> np.ndarray:
    """Remove flat white background via border flood-fill + optional pure-white hole removal
    + anti-aliased edge despill so zero white halo appears on dark dungeon floors."""
    h, w, _ = rgb_arr.shape
    r = rgb_arr[:, :, 0].astype(np.int16)
    g = rgb_arr[:, :, 1].astype(np.int16)
    b = rgb_arr[:, :, 2].astype(np.int16)
    cmin = np.minimum(np.minimum(r, g), b)
    cmax = np.maximum(np.maximum(r, g), b)
    sat = cmax - cmin

    # Candidate background pixels: bright and nearly achromatic
    bg_cand = (cmin >= 224) & (sat <= 26)

    # Border flood-fill (4-connected)
    bg = np.zeros((h, w), dtype=bool)
    q = collections.deque()

    for x in range(w):
        if bg_cand[0, x] and not bg[0, x]:
            bg[0, x] = True
            q.append((0, x))
        if bg_cand[h - 1, x] and not bg[h - 1, x]:
            bg[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if bg_cand[y, 0] and not bg[y, 0]:
            bg[y, 0] = True
            q.append((y, 0))
        if bg_cand[y, w - 1] and not bg[y, w - 1]:
            bg[y, w - 1] = True
            q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        if cy > 0 and bg_cand[cy - 1, cx] and not bg[cy - 1, cx]:
            bg[cy - 1, cx] = True
            q.append((cy - 1, cx))
        if cy + 1 < h and bg_cand[cy + 1, cx] and not bg[cy + 1, cx]:
            bg[cy + 1, cx] = True
            q.append((cy + 1, cx))
        if cx > 0 and bg_cand[cy, cx - 1] and not bg[cy, cx - 1]:
            bg[cy, cx - 1] = True
            q.append((cy, cx - 1))
        if cx + 1 < w and bg_cand[cy, cx + 1] and not bg[cy, cx + 1]:
            bg[cy, cx + 1] = True
            q.append((cy, cx + 1))

    # Interior near-white background pockets (e.g. between legs, under cloak, inside lantern hook / halberd loop)
    if remove_interior_holes:
        hole_cand = (cmin >= 228) & (sat <= 20) & (~bg)
        visited = np.zeros((h, w), dtype=bool)
        ys, xs = np.nonzero(hole_cand)
        for sy, sx in zip(ys.tolist(), xs.tolist()):
            if visited[sy, sx]:
                continue
            comp = []
            dq = collections.deque([(sy, sx)])
            visited[sy, sx] = True
            pure_cnt = 0
            while dq:
                cy, cx = dq.popleft()
                comp.append((cy, cx))
                if cmin[cy, cx] >= 242 and sat[cy, cx] <= 12:
                    pure_cnt += 1
                for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                    if 0 <= ny < h and 0 <= nx < w and hole_cand[ny, nx] and not visited[ny, nx]:
                        visited[ny, nx] = True
                        dq.append((ny, nx))
            # Enclosed background gap must contain bright near-white core and be framed by dark outline
            if len(comp) >= 10 and pure_cnt >= max(4, int(len(comp) * 0.25)):
                dark_border = 0
                total_border = 0
                comp_set = set(comp)
                for cy, cx in comp:
                    for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                        if 0 <= ny < h and 0 <= nx < w and (ny, nx) not in comp_set:
                            total_border += 1
                            if cmax[ny, nx] < 175:
                                dark_border += 1
                if total_border > 0 and (dark_border / total_border) >= 0.30:
                    for cy, cx in comp:
                        bg[cy, cx] = True

    alpha = np.where(bg, 0, 255).astype(np.uint8)

    # Anti-aliased halo removal on 2-pixel fringe adjacent to bg
    # Identify foreground pixels touching bg
    bg_pad = np.pad(bg, 1, mode='constant', constant_values=True)
    near_bg1 = (
        bg_pad[:-2, 1:-1] | bg_pad[2:, 1:-1] |
        bg_pad[1:-1, :-2] | bg_pad[1:-1, 2:] |
        bg_pad[:-2, :-2] | bg_pad[:-2, 2:] |
        bg_pad[2:, :-2] | bg_pad[2:, 2:]
    ) & (~bg)

    out_rgb = rgb_arr.astype(np.float32).copy()

    # Fringe pixels that are very bright & desaturated -> semi-transparent & despilled
    fringe_bright = near_bg1 & (cmin >= 185) & (sat <= 32)
    if np.any(fringe_bright):
        lum = (0.299 * out_rgb[:, :, 0] + 0.587 * out_rgb[:, :, 1] + 0.114 * out_rgb[:, :, 2])
        # Map lum 185..245 -> alpha 220..0
        a_frac = np.clip((245.0 - lum) / 60.0, 0.0, 1.0)
        new_a = (a_frac * 255.0).astype(np.uint8)
        alpha = np.where(fringe_bright, new_a, alpha)
        # Un-premultiply white halo slightly on remaining translucent fringe
        mask_t = fringe_bright & (alpha > 8) & (alpha < 245)
        if np.any(mask_t):
            af = (alpha[mask_t].astype(np.float32) / 255.0)[:, None]
            # Solve C_obs = af * C_fg + (1 - af) * 255 -> C_fg = (C_obs - (1 - af)*255) / af
            fg = (out_rgb[mask_t] - (1.0 - af) * 255.0) / np.maximum(af, 0.25)
            out_rgb[mask_t] = np.clip(fg, 0.0, 255.0)

    # Second pass: kill isolated 1-2px bright specks left floating in bg
    fg_mask = alpha > 16
    fg_pad = np.pad(fg_mask, 1, mode='constant', constant_values=False)
    nbr_cnt = (
        fg_pad[:-2, :-2].astype(np.uint8) + fg_pad[:-2, 1:-1].astype(np.uint8) + fg_pad[:-2, 2:].astype(np.uint8) +
        fg_pad[1:-1, :-2].astype(np.uint8) + fg_pad[1:-1, 2:].astype(np.uint8) +
        fg_pad[2:, :-2].astype(np.uint8) + fg_pad[2:, 1:-1].astype(np.uint8) + fg_pad[2:, 2:].astype(np.uint8)
    )
    speck = fg_mask & (nbr_cnt <= 1) & (cmin >= 180)
    alpha[speck] = 0

    rgba = np.dstack([np.clip(out_rgb, 0, 255).astype(np.uint8), alpha])
    return rgba


def find_grid_cuts(alpha: np.ndarray, n: int, axis: int) -> list:
    """Find n+1 cut coordinates along an axis (axis=0 -> rows/y, axis=1 -> cols/x)
    by snapping uniform cuts to lowest-density valleys nearby so nothing gets clipped."""
    length = alpha.shape[axis]
    proj = (alpha > 20).sum(axis=1 - axis)
    cuts = [0]
    step = length / float(n)
    search_rad = max(6, int(step * 0.16))
    for i in range(1, n):
        ideal = int(round(i * step))
        lo = max(cuts[-1] + 8, ideal - search_rad)
        hi = min(length - 8, ideal + search_rad)
        window = proj[lo:hi + 1]
        min_val = window.min()
        # Pick index closest to ideal among pixels achieving min_val (or within +2 of min_val)
        cands = np.where(window <= min_val + 2)[0] + lo
        best = int(cands[np.argmin(np.abs(cands - ideal))])
        cuts.append(best)
    cuts.append(length)
    return cuts


def process_sheet(src_path: str, dst_path: str, row_map: list, remove_holes: bool = True,
                  floating: bool = False, extra_scale: float = 1.0) -> Image.Image:
    im = Image.open(src_path).convert("RGB")
    arr = np.array(im)
    rgba = remove_white_bg(arr, remove_interior_holes=remove_holes)
    alpha = rgba[:, :, 3]

    y_cuts = find_grid_cuts(alpha, ROWS, axis=0)
    x_cuts = find_grid_cuts(alpha, COLS, axis=1)

    # Extract raw 4x8 cell crops + tight bboxes
    raw_cells = []
    max_w, max_h = 1, 1
    for r in range(ROWS):
        row_list = []
        y0, y1 = y_cuts[r], y_cuts[r + 1]
        for c in range(COLS):
            x0, x1 = x_cuts[c], x_cuts[c + 1]
            cell = rgba[y0:y1, x0:x1]
            ca = cell[:, :, 3] > 20
            ys, xs = np.nonzero(ca)
            if len(ys) == 0:
                row_list.append(None)
                continue
            by0, by1 = int(ys.min()), int(ys.max()) + 1
            bx0, bx1 = int(xs.min()), int(xs.max()) + 1
            crop = Image.fromarray(cell[by0:by1, bx0:bx1], "RGBA")
            # Track vertical offset relative to row bottom so floating/bobbing motion is preserved!
            bot_gap = (y1 - y0) - by1
            row_list.append((crop, bx1 - bx0, by1 - by0, bot_gap))
            max_w = max(max_w, bx1 - bx0)
            max_h = max(max_h, by1 - by0)
        raw_cells.append(row_list)

    # Uniform scale across all 32 frames so sprite size never jitters
    avail_w = CELL_W - 2 * SIDE_MARGIN
    avail_h = CELL_H - FOOT_MARGIN - TOP_MARGIN - (10 if floating else 0)
    scale = min(avail_w / max_w, avail_h / max_h) * extra_scale

    out = Image.new("RGBA", (OUT_W, OUT_H), (0, 0, 0, 0))
    for out_r, spec in enumerate(row_map):
        if isinstance(spec, str) and spec.startswith("flip"):
            src_r = int(spec[4:])
            do_flip = True
        else:
            src_r = int(spec)
            do_flip = False

        # For floating sprites (like CrystalWisp), compute min bot_gap in this row to preserve bobbing
        gaps = [item[3] for item in raw_cells[src_r] if item is not None]
        min_gap = min(gaps) if gaps else 0

        for c in range(COLS):
            item = raw_cells[src_r][c]
            if item is None:
                continue
            crop, cw, ch, bot_gap = item
            if do_flip:
                crop = crop.transpose(Image.FLIP_LEFT_RIGHT)
            nw = max(1, int(round(cw * scale)))
            nh = max(1, int(round(ch * scale)))
            resized = crop.resize((nw, nh), Image.LANCZOS)

            px = c * CELL_W + (CELL_W - nw) // 2
            if floating:
                bob_px = int(round((bot_gap - min_gap) * scale * 0.7))
                py = out_r * CELL_H + (CELL_H - FOOT_MARGIN - 8 - nh - bob_px)
            else:
                py = out_r * CELL_H + (CELL_H - FOOT_MARGIN - nh)
            py = max(out_r * CELL_H + 2, min((out_r + 1) * CELL_H - nh - 2, py))
            out.alpha_composite(resized, (px, py))

    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    out.save(dst_path, "PNG", optimize=True)
    return out


def make_verification_board(sheets: list, out_path: str):
    """Build a dark-background verification contact sheet showing all 4 directions
    (SW, SE, NE, NW) for each processed enemy so we can inspect edges, halos, and facing."""
    tile_w, tile_h = 112, 126
    pad = 8
    label_w = 180
    w = label_w + 4 * (tile_w + pad) + pad
    h = 36 + len(sheets) * (tile_h + pad) + pad
    board = Image.new("RGBA", (w, h), (26, 30, 42, 255))
    draw = ImageDraw.Draw(board)
    dir_names = ["Row0: SW (front-L)", "Row1: SE (front-R)", "Row2: NE (back-R)", "Row3: NW (back-L)"]
    for d_i, dn in enumerate(dir_names):
        draw.text((label_w + d_i * (tile_w + pad) + 4, 10), dn, fill=(220, 232, 255, 255))

    for row_i, (name, sheet_img) in enumerate(sheets):
        y = 36 + row_i * (tile_h + pad)
        draw.rectangle((4, y, w - 4, y + tile_h), fill=(38, 44, 60, 255), outline=(72, 84, 112, 255))
        draw.text((12, y + tile_h // 2 - 8), name, fill=(245, 248, 255, 255))
        for d_i in range(4):
            # Take frame 2 (mid-stride / mid-action)
            cell = sheet_img.crop((2 * CELL_W, d_i * CELL_H, 3 * CELL_W, (d_i + 1) * CELL_H))
            thumb = cell.resize((tile_w, tile_h), Image.LANCZOS)
            x = label_w + d_i * (tile_w + pad)
            # Checkerboard dark tile behind sprite to reveal any white halo
            draw.rectangle((x, y + 2, x + tile_w, y + tile_h - 2), fill=(22, 25, 34, 255))
            board.alpha_composite(thumb, (x, y))

    board.save(out_path)
    print(f"Verification board saved -> {out_path}")


if __name__ == "__main__":
    print("Helper module ready.")
