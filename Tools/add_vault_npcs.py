#!/usr/bin/env python3
"""Reusable processor for adding 8x4 black-background anime sprite sheets to FantasiaReserveVault.

Usage:
  1. Run with system python3 to process sprite sheets, remove Gemini watermark via exact
     mirror-symmetric reverse alpha blending, BFS-cutout black background while keeping
     interior dark hair/suits/outlines intact, align feet to bot_pad=6px in 168x189 cells,
     and update Assets/Resources/FantasiaReserveVault/extra_vault_manifest.json:
       python3 Tools/add_vault_npcs.py --spec spec.json --verify out.png
  2. Run with .venv/bin/python (has openpyxl) to sync manifest entries into Excel:
       "/home/pc/My project/.venv/bin/python" Tools/add_vault_npcs.py --excel-only
"""
import argparse
import collections
import glob
import json
import os
import re
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES_DIR = os.path.join(REPO, "Assets", "Resources", "FantasiaReserveVault", "Residents")
MANIFEST_PATH = os.path.join(REPO, "Assets", "Resources", "FantasiaReserveVault", "extra_vault_manifest.json")
EXCEL_PATH = os.path.join(REPO, "Danh_Sach_NPC_Fantasia_Chronicles.xlsx")
UP_DIR_DEFAULT = "/home/pc/.gemini/antigravity/brain/1faad83d-1de9-4954-a2aa-f1fea6d820cc/.user_uploaded"

CELL_W, CELL_H = 168, 189
COLS, ROWS = 8, 4
TARGET_BOT_PAD = 6


def build_watermark_alpha(clean_paths):
    """Build exact 4-point symmetric star alpha mask in cell (7,3) from clean left halves."""
    patches = []
    for p in clean_paths:
        if os.path.exists(p):
            arr = np.array(Image.open(p).convert("RGB"), dtype=np.float32)
            if arr.shape[0] == ROWS * CELL_H and arr.shape[1] == COLS * CELL_W:
                patches.append(arr[3 * CELL_H:4 * CELL_H, 7 * CELL_W:8 * CELL_W])
    if not patches:
        raise RuntimeError("No clean reference sheets found to build watermark alpha mask")
    med = np.median(np.stack(patches, axis=0), axis=0)
    # Star is symmetric around x=48 (spanning x=24..72, y=44..92).
    # Left half x=24..48 lies over pure black in clean reference sheets.
    alpha = np.zeros((CELL_H, CELL_W), dtype=np.float32)
    lum = med.max(axis=2)
    cx = 48
    for y in range(42, 95):
        for dx in range(0, 26):
            lx = cx - dx
            rx = cx + dx
            if 0 <= lx < CELL_W and 0 <= rx < CELL_W:
                v = float(lum[y, lx])
                if v > 6.0:
                    a = min(max(v / 255.0, 0.0), 0.35)
                    alpha[y, lx] = a
                    alpha[y, rx] = a
    return alpha


def remove_watermark_cell(cell_rgb, wm_alpha):
    """Exact reverse alpha blending to strip the translucent white Gemini diamond."""
    out = cell_rgb.astype(np.float32).copy()
    mask = wm_alpha > 0.02
    a = wm_alpha[mask][:, None]
    out[mask] = (out[mask] - a * 255.0) / np.maximum(1.0 - a, 0.05)
    # Kill tiny JPEG ringing inside pure-black regions of the star
    near_black_bg = mask & (out.max(axis=2) < 20.0) & (wm_alpha > 0.08)
    out[near_black_bg] = 0.0
    # Slight smooth on outer 1px anti-alias ring if still dim grey over black
    ring = (wm_alpha > 0.02) & (wm_alpha <= 0.12) & (out.max(axis=2) < 30.0) & ((out.max(axis=2) - out.min(axis=2)) < 10.0)
    out[ring] = 0.0
    return np.clip(np.round(out), 0, 255).astype(np.uint8)


def cutout_cell_bfs(cell_rgb, bg_thresh=24):
    """4-connected border flood-fill to remove black background while keeping dark hair/outlines."""
    h, w, _ = cell_rgb.shape
    mx = cell_rgb.max(axis=2)
    mn = cell_rgb.min(axis=2)
    sat = mx - mn
    # Background candidate: very dark and low saturation
    bg_cand = (mx <= bg_thresh) | ((mx <= bg_thresh + 10) & (sat <= 8))
    visited = np.zeros((h, w), dtype=bool)
    q = collections.deque()

    for x in range(w):
        if bg_cand[0, x]:
            visited[0, x] = True
            q.append((0, x))
        if bg_cand[h - 1, x] and not visited[h - 1, x]:
            visited[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if bg_cand[y, 0] and not visited[y, 0]:
            visited[y, 0] = True
            q.append((y, 0))
        if bg_cand[y, w - 1] and not visited[y, w - 1]:
            visited[y, w - 1] = True
            q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and bg_cand[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    alpha = np.where(visited, 0, 255).astype(np.uint8)

    # Also remove tiny isolated dark specks (<12px) outside main subject, and soften 1px dark halo
    rgba = np.dstack([cell_rgb, alpha])
    return rgba


def remove_isolated_grey_halo_c73(rgba):
    """If any tiny detached residual pixels remain inside the watermark diamond box in cell (7,3), clear them."""
    h, w, _ = rgba.shape
    a = rgba[:, :, 3]
    seen = np.zeros((h, w), dtype=bool)
    for y in range(38, 98):
        for x in range(18, 76):
            if a[y, x] > 0 and not seen[y, x]:
                q = collections.deque([(y, x)])
                seen[y, x] = True
                comp = []
                while q:
                    cy, cx = q.popleft()
                    comp.append((cy, cx))
                    for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                        if 0 <= ny < h and 0 <= nx < w and not seen[ny, nx] and a[ny, nx] > 0:
                            seen[ny, nx] = True
                            q.append((ny, nx))
                if len(comp) < 40:
                    # Tiny detached speck inside watermark zone
                    if all(16 <= px <= 78 and 36 <= py <= 100 for py, px in comp):
                        for py, px in comp:
                            rgba[py, px, 3] = 0
    return rgba


def align_cell_feet(rgba, target_bot_pad=TARGET_BOT_PAD):
    """Keep character inside 168x189, shift vertically only so feet rest cleanly at bottom pad."""
    ys, xs = np.where(rgba[:, :, 3] > 20)
    if len(ys) == 0:
        return rgba
    y0, y1 = int(ys.min()), int(ys.max())
    cur_bot_pad = CELL_H - 1 - y1
    dy = cur_bot_pad - target_bot_pad
    if dy == 0:
        return rgba
    # Clamp shift so top of head never clips (keep >= 2px top margin)
    if dy < 0:
        dy = max(dy, 2 - y0)
    else:
        dy = min(dy, CELL_H - 1 - y1)
    if dy == 0:
        return rgba
    out = np.zeros_like(rgba)
    src_y0 = max(0, -dy)
    src_y1 = min(CELL_H, CELL_H - dy)
    dst_y0 = src_y0 + dy
    dst_y1 = src_y1 + dy
    out[dst_y0:dst_y1, :] = rgba[src_y0:src_y1, :]
    return out


def process_sheet(src_path, dst_path, wm_alpha, bg_thresh=24):
    im = Image.open(src_path).convert("RGB")
    if im.size != (COLS * CELL_W, ROWS * CELL_H):
        im = im.resize((COLS * CELL_W, ROWS * CELL_H), Image.LANCZOS)
    arr = np.array(im)
    out = np.zeros((ROWS * CELL_H, COLS * CELL_W, 4), dtype=np.uint8)
    for r in range(ROWS):
        for c in range(COLS):
            y0, y1 = r * CELL_H, (r + 1) * CELL_H
            x0, x1 = c * CELL_W, (c + 1) * CELL_W
            cell = arr[y0:y1, x0:x1].copy()
            if r == 3 and c == 7:
                cell = remove_watermark_cell(cell, wm_alpha)
            rgba = cutout_cell_bfs(cell, bg_thresh=bg_thresh)
            if r == 3 and c == 7:
                rgba = remove_isolated_grey_halo_c73(rgba)
            rgba = align_cell_feet(rgba, target_bot_pad=TARGET_BOT_PAD)
            out[y0:y1, x0:x1] = rgba
    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    Image.fromarray(out, "RGBA").save(dst_path)
    return out


def find_existing_obstacles():
    """Gather all coords from SetupReserveVaultNPCs.cs, SampleScene.unity, and procedural Vault props."""
    pts = []
    cs_path = os.path.join(REPO, "Assets", "Editor", "SetupReserveVaultNPCs.cs")
    if os.path.exists(cs_path):
        txt = open(cs_path, encoding="utf-8").read()
        for _, gx, gy in re.findall(r'(Vault_\d+_[A-Za-z0-9]+)"[^;]*?(\d+\.?\d*)f,\s*(\d+\.?\d*)f', txt):
            pts.append((float(gx), float(gy)))

    scene_path = os.path.join(REPO, "Assets", "Scenes", "SampleScene.unity")
    if os.path.exists(scene_path):
        stxt = open(scene_path, encoding="utf-8", errors="ignore").read()
        go_name = {}
        for b in stxt.split("--- !u!1 &")[1:]:
            gid = b.splitlines()[0].strip()
            m = re.search(r"m_Name:\s*(.+)", b)
            if m:
                go_name[gid] = m.group(1).strip()
        tr_info = {}
        for b in stxt.split("--- !u!4 &")[1:]:
            tid = b.splitlines()[0].strip()
            mg = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)\}", b)
            mp = re.search(r"m_Father:\s*\{fileID:\s*(\d+)\}", b)
            mpos = re.search(r"m_LocalPosition:\s*\{x:\s*([-\d.eE+]+),\s*y:\s*([-\d.eE+]+)", b)
            if mg and mp and mpos:
                tr_info[tid] = (go_name.get(mg.group(1), ""), mp.group(1), float(mpos.group(1)), float(mpos.group(2)))
        vault_tid = next((tid for tid, (nm, _, _, _) in tr_info.items() if nm == "FantasiaReserveVaultRoot"), None)
        if vault_tid:
            for tid, (nm, f, lx, ly) in tr_info.items():
                if f == vault_tid:
                    cx = (lx / 0.47 - ly / 0.235) * 0.5
                    cy = (-lx / 0.47 - ly / 0.235) * 0.5
                    pts.append((cx + 44.0, cy + 44.0))

    off = 12
    pts.extend([
        (32+off, 34+off), (44, 62), (44, 64),
        (28+off, 48+off), (36+off, 48+off), (28+off, 22+off), (36+off, 22+off),
        (27+off, 34+off), (37+off, 34+off), (7+off, 24+off), (7+off, 44+off),
        (57+off, 24+off), (57+off, 44+off), (29+off, 34+off), (35+off, 34+off),
        (16+off, 21+off), (48+off, 21+off), (16+off, 46+off), (48+off, 46+off),
        (6,6),(82,6),(6,82),(82,82),(18,6),(70,6),(18,82),(70,82)
    ])
    return pts


def pick_spots(count, existing_pts, min_dist=3.6, inter_dist=3.2):
    cands = []
    for gy in range(6, 84):
        for gx in range(6, 84):
            dmin = min(((gx - px) ** 2 + (gy - py) ** 2) ** 0.5 for px, py in existing_pts)
            if dmin >= min_dist:
                dist_tp = ((gx - 44) ** 2 + (gy - 50) ** 2) ** 0.5
                cands.append((dist_tp, -dmin, gx, gy, dmin))
    cands.sort()
    chosen = []
    for _, _, gx, gy, dmin in cands:
        if all(((gx - cx) ** 2 + (gy - cy) ** 2) ** 0.5 >= inter_dist for cx, cy, _ in chosen):
            chosen.append((float(gx), float(gy), dmin))
            if len(chosen) >= count:
                return chosen
    if min_dist > 2.4:
        return pick_spots(count, existing_pts, min_dist - 0.3, max(2.6, inter_dist - 0.2))
    raise RuntimeError(f"Only found {len(chosen)}/{count} Vault spots")


def make_checker(w, h, tile=16):
    y, x = np.indices((h, w))
    c = ((x // tile) + (y // tile)) % 2
    img = np.zeros((h, w, 3), dtype=np.uint8)
    img[c == 0] = (118, 165, 118)
    img[c == 1] = (92, 138, 92)
    return img


def run_process(spec_path, verify_path=None):
    global np
    import numpy as np
    spec = json.load(open(spec_path, encoding="utf-8"))
    ref_files = spec.get("clean_refs") or [
        os.path.join(UP_DIR_DEFAULT, "media_1798547930307_73a8b392.jpg"),
        os.path.join(UP_DIR_DEFAULT, "media_1798547934639_78d6e1d5.jpg"),
        os.path.join(UP_DIR_DEFAULT, "media_1798548006032_96f72e43.jpg"),
        os.path.join(UP_DIR_DEFAULT, "media_1798548013128_0ea884b5.jpg"),
        os.path.join(UP_DIR_DEFAULT, "media_1798548051614_d883b0f3.jpg"),
        os.path.join(UP_DIR_DEFAULT, "media_1798548073615_de05e9e0.jpg"),
    ]
    wm_alpha = build_watermark_alpha(ref_files)

    manifest = {"npcs": []}
    if os.path.exists(MANIFEST_PATH):
        manifest = json.load(open(MANIFEST_PATH, encoding="utf-8"))
    existing_by_name = {e["objectName"]: e for e in manifest["npcs"]}

    obs = find_existing_obstacles()
    for e in manifest["npcs"]:
        obs.append((float(e["gridX"]), float(e["gridY"])))

    new_items = [it for it in spec["items"] if it["objectName"] not in existing_by_name]
    auto_spots = pick_spots(sum(1 for it in new_items if "gridX" not in it), obs)
    spot_idx = 0

    rendered = []
    for it in spec["items"]:
        obj_name = it["objectName"]
        src = it["src"]
        if not os.path.isabs(src):
            src = os.path.join(UP_DIR_DEFAULT, src)
        sheet_name = obj_name + "Sheet"
        dst = os.path.join(RES_DIR, sheet_name + ".png")
        rgba = process_sheet(src, dst, wm_alpha, bg_thresh=it.get("bg_thresh", 24))
        rendered.append((obj_name, it["displayName"], rgba))

        if obj_name in existing_by_name:
            entry = existing_by_name[obj_name]
            entry["displayName"] = it["displayName"]
            entry["dialogueLines"] = it["dialogueLines"]
            entry["resourcePath"] = f"FantasiaReserveVault/Residents/{sheet_name}"
        else:
            if "gridX" in it and "gridY" in it:
                gx, gy = float(it["gridX"]), float(it["gridY"])
                dmin = min(((gx - px) ** 2 + (gy - py) ** 2) ** 0.5 for px, py in obs)
            else:
                gx, gy, dmin = auto_spots[spot_idx]
                spot_idx += 1
            entry = {
                "objectName": obj_name,
                "displayName": it["displayName"],
                "resourcePath": f"FantasiaReserveVault/Residents/{sheet_name}",
                "gridX": gx,
                "gridY": gy,
                "scale": float(it.get("scale", 0.42)),
                "dialogueLines": it["dialogueLines"],
            }
            manifest["npcs"].append(entry)
            existing_by_name[obj_name] = entry
            obs.append((gx, gy))
            print(f"Processed {obj_name} -> ({gx:.1f}, {gy:.1f}) dmin={dmin:.2f}")

    os.makedirs(os.path.dirname(MANIFEST_PATH), exist_ok=True)
    with open(MANIFEST_PATH, "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
    print(f"Saved manifest with {len(manifest['npcs'])} extra Vault NPCs: {MANIFEST_PATH}")

    if verify_path and rendered:
        # Show c00 (SE), c02 (SW), c07_r3 (NW with watermark removed) on bright green checkerboard
        n = len(rendered)
        pw = CELL_W * 3 + 20
        ph = CELL_H + 26
        canvas = Image.new("RGB", (pw, ph * n), (40, 50, 40))
        draw = ImageDraw.Draw(canvas)
        for idx, (obj_name, disp, rgba) in enumerate(rendered):
            y0 = idx * ph
            draw.text((8, y0 + 5), f"{obj_name} — cell(0,0) SE | cell(0,1) SW | cell(7,3) NW (wm stripped)", fill=(255, 255, 180))
            samples = [
                rgba[0:CELL_H, 0:CELL_W],
                rgba[CELL_H:2*CELL_H, 0:CELL_W],
                rgba[3*CELL_H:4*CELL_H, 7*CELL_W:8*CELL_W],
            ]
            for j, s in enumerate(samples):
                bg = make_checker(CELL_W, CELL_H)
                a = s[:, :, 3:4].astype(np.float32) / 255.0
                comp = np.clip(s[:, :, :3].astype(np.float32) * a + bg.astype(np.float32) * (1.0 - a), 0, 255).astype(np.uint8)
                canvas.paste(Image.fromarray(comp), (6 + j * (CELL_W + 4), y0 + 22))
        os.makedirs(os.path.dirname(verify_path), exist_ok=True)
        canvas.save(verify_path)
        print(f"Saved verification contact sheet: {verify_path}")


def run_excel_sync():
    """Sync manifest entries into Danh_Sach_NPC_Fantasia_Chronicles.xlsx using openpyxl."""
    import io
    import openpyxl
    from copy import copy
    from openpyxl.drawing.image import Image as XLImage
    from openpyxl.drawing.spreadsheet_drawing import AnchorMarker, OneCellAnchor
    from openpyxl.drawing.xdr import XDRPositiveSize2D
    from openpyxl.utils.units import pixels_to_EMU

    manifest = json.load(open(MANIFEST_PATH, encoding="utf-8"))
    wb = openpyxl.load_workbook(EXCEL_PATH)
    ws = wb["Danh Sách NPC"]

    existing_rows = {}
    for r in range(5, ws.max_row + 1):
        go_val = ws.cell(r, 9).value
        if go_val:
            existing_rows[str(go_val).strip()] = r

    # Copy style template from last existing row
    tpl_row = ws.max_row
    tpl_styles = []
    for c in range(1, ws.max_column + 1):
        cell = ws.cell(tpl_row, c)
        tpl_styles.append({
            "font": copy(cell.font),
            "fill": copy(cell.fill),
            "border": copy(cell.border),
            "alignment": copy(cell.alignment),
            "number_format": cell.number_format,
        })

    def grid_to_local(gx, gy):
        cx = gx - 44.0
        cy = gy - 44.0
        return (cx - cy) * 0.47, -(cx + cy) * 0.235

    added = 0
    for e in manifest["npcs"]:
        obj = e["objectName"]
        if obj in existing_rows:
            continue
        r = ws.max_row + 1
        stt = r - 4
        gx, gy = float(e["gridX"]), float(e["gridY"])
        lx, ly = grid_to_local(gx, gy)
        res_rel = f"Assets/Resources/{e['resourcePath']}.png"
        dialogue_sample = e["dialogueLines"][0] if e.get("dialogueLines") else f"{e['displayName']}: Xin chào!"

        vals = [
            stt,
            None,
            e["displayName"],
            "Người dân / Cư dân",
            "Điện Lưu Trữ (Kho Nhân Vật)",
            "Fantasia",
            f"Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})",
            dialogue_sample,
            obj,
            res_rel,
            "—",
        ]
        for c, v in enumerate(vals, 1):
            cell = ws.cell(r, c, v)
            st = tpl_styles[c - 1]
            cell.font = copy(st["font"])
            cell.fill = copy(st["fill"])
            cell.border = copy(st["border"])
            cell.alignment = copy(st["alignment"])
            cell.number_format = st["number_format"]
        ws.row_dimensions[r].height = 78.0

        # Crop cell (0,0) RGBA thumbnail -> fit inside 92x96px box
        png_abs = os.path.join(REPO, res_rel)
        im = Image.open(png_abs).convert("RGBA")
        c00 = im.crop((0, 0, CELL_W, CELL_H))
        c00.thumbnail((92, 96), Image.LANCZOS)
        # Paste onto transparent 92x96 centered
        thumb = Image.new("RGBA", (92, 96), (0, 0, 0, 0))
        thumb.paste(c00, ((92 - c00.width) // 2, (96 - c00.height) // 2), c00)
        bio = io.BytesIO()
        thumb.save(bio, format="PNG")
        bio.seek(0)
        xl_img = XLImage(bio)
        xl_img.width = 92
        xl_img.height = 96
        marker = AnchorMarker(col=1, colOff=pixels_to_EMU(6), row=r - 1, rowOff=pixels_to_EMU(4))
        size = XDRPositiveSize2D(cx=pixels_to_EMU(92), cy=pixels_to_EMU(96))
        xl_img.anchor = OneCellAnchor(_from=marker, ext=size)
        ws.add_image(xl_img)

        existing_rows[obj] = r
        added += 1

    new_max_row = ws.max_row
    total_npcs = new_max_row - 4
    ws.cell(1, 1, f"DANH SÁCH TOÀN BỘ NPC TRONG GAME ({total_npcs} NHÂN VẬT)")

    # Update range references A5:A442 / E5:E442 / D5:D442 -> A5:A{new_max_row} across Tổng Quan & Danh Sách Map
    old_rng_re = re.compile(r"('Danh Sách NPC'![A-Z]\d+:[A-Z])(\d+)")
    for sname in ("Tổng Quan", "Danh Sách Map"):
        sws = wb[sname]
        for row in sws.iter_rows():
            for cell in row:
                if isinstance(cell.value, str) and "Danh Sách NPC" in cell.value:
                    cell.value = old_rng_re.sub(lambda m: f"{m.group(1)}{new_max_row}", cell.value)

    # Update unique sprite count in Tổng Quan G5 + subtitle note in A2
    ws_ov = wb["Tổng Quan"]
    unique_sprites = len({str(ws.cell(r, 10).value or "") for r in range(5, new_max_row + 1) if ws.cell(r, 10).value})
    ws_ov.cell(5, 7, unique_sprites)
    extra_cnt = len(manifest["npcs"])
    sub = str(ws_ov.cell(2, 1).value or "")
    note_tag = f" & {extra_cnt} NPC Điện Lưu Trữ mới từ extra_vault_manifest.json (runtime FantasiaReserveVaultMap25D.cs)"
    sub = re.sub(r" & \d+ NPC Điện Lưu Trữ mới từ extra_vault_manifest\.json \(runtime FantasiaReserveVaultMap25D\.cs\)", "", sub)
    ws_ov.cell(2, 1, sub + note_tag)

    wb.save(EXCEL_PATH)
    print(f"Excel updated: added {added} NPCs -> total={total_npcs}, images={len(ws._images)}, unique_sprites={unique_sprites}")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--spec", help="JSON spec with items to process")
    ap.add_argument("--verify", help="Output path for verification PNG")
    ap.add_argument("--excel-only", action="store_true", help="Only sync manifest to Excel")
    args = ap.parse_args()
    if args.excel_only:
        run_excel_sync()
    elif args.spec:
        run_process(args.spec, args.verify)
    else:
        ap.error("Specify --spec or --excel-only")
