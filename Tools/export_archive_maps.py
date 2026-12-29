#!/usr/bin/env python3
"""
Exports crisp 320x180 isometric diorama preview PNGs for EVERY map in
GameMiniMap25D.WorldNodes into Assets/Resources/ArchiveMaps/<rootName>.png
with valid Unity .meta files (unique MD5 GUIDs, Clamp, Bilinear, Uncompressed).
"""
import os
import re
import sys
import hashlib

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from map_thumb_builder import MAP_SPECS, build_map_thumbnail

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SPRITES_DIR = os.path.join(PROJECT_ROOT, "Assets", "Sprites")
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "ArchiveMaps")
MINIMAP_CS = os.path.join(PROJECT_ROOT, "Assets", "Scripts", "GameMiniMap25D.cs")
TEMPLATE_META = os.path.join(PROJECT_ROOT, "Assets", "Resources", "TitlePixel", "title_px_sky.png.meta")


def write_meta(png_path):
    rel = os.path.relpath(png_path, PROJECT_ROOT).replace("\\", "/")
    guid = hashlib.md5(("fantasia_archive_map:" + rel).encode("utf-8")).hexdigest()
    txt = open(TEMPLATE_META, "r", encoding="utf-8").read()
    txt = re.sub(r"^guid:\s*[0-9a-f]+", f"guid: {guid}", txt, count=1, flags=re.M)
    txt = re.sub(r"filterMode:\s*\d+", "filterMode: 1", txt, count=1)   # Bilinear
    txt = re.sub(r"wrapU:\s*\d+", "wrapU: 1", txt, count=1)             # Clamp
    txt = re.sub(r"wrapV:\s*\d+", "wrapV: 1", txt, count=1)             # Clamp
    txt = re.sub(r"maxTextureSize:\s*\d+", "maxTextureSize: 512", txt)
    with open(png_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(txt)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    mm = open(MINIMAP_CS, "r", encoding="utf-8").read()
    roots = re.findall(r'rootName\s*=\s*"([^"]+)"', mm)

    aliases = {"HouseRoot": "MainHouseRoot"}
    ok = 0
    missing = []
    for root in roots:
        spec_key = aliases.get(root, root)
        if spec_key not in MAP_SPECS:
            missing.append(root)
            continue
        out_png = os.path.join(OUT_DIR, f"{root}.png")
        res = build_map_thumbnail(spec_key, SPRITES_DIR, out_png, size=(320, 180))
        if res:
            write_meta(out_png)
            ok += 1
        else:
            missing.append(root)

    print(f"Exported {ok}/{len(roots)} ArchiveMap thumbnails to {OUT_DIR}")
    if missing:
        print("MISSING:", missing)


if __name__ == "__main__":
    main()
