#!/usr/bin/env python3
"""
Generates crisp, authentic 16-bit Pixel Art 6-frame fire animations, stepped pixel glow halos,
and pixel ember sparks for all torches, braziers, bonfires & fireplaces across Fantasia Chronicles:
  - WarmFlame    (fire_warm_0..5, fire_glow_warm, fire_ember_warm)
  - SoulCyan     (fire_soul_0..5, fire_glow_soul, fire_ember_soul)
  - EmeraldGreen (fire_emerald_0..5, fire_glow_emerald, fire_ember_emerald)
All exported at native 1/2-res scaled 2x NEAREST with Unity Sprite .meta (textureType: 8, filterMode: 0 Point).
"""
import hashlib
import math
import os
from PIL import Image, ImageDraw

ROOT = "/home/pc/My project"
OUT_DIR = os.path.join(ROOT, "Assets/Resources/PixelFire")
TEMPLATE_META = os.path.join(ROOT, "Assets/Resources/FantasiaPrison/prison_wall_se.png.meta")

PALETTES = {
    "warm": {
        "outer":  (186, 44, 22, 255),
        "mid":    (238, 114, 28, 255),
        "inner":  (252, 198, 52, 255),
        "core":   (255, 248, 196, 255),
        "glow":   (255, 168, 58),
        "ember":  (255, 208, 72, 255),
        "ember2": (244, 112, 32, 255),
    },
    "soul": {
        "outer":  (28, 76, 178, 255),
        "mid":    (46, 168, 236, 255),
        "inner":  (124, 234, 255, 255),
        "core":   (232, 254, 255, 255),
        "glow":   (76, 212, 255),
        "ember":  (164, 244, 255, 255),
        "ember2": (56, 174, 246, 255),
    },
    "emerald": {
        "outer":  (22, 118, 72, 255),
        "mid":    (46, 196, 116, 255),
        "inner":  (132, 248, 168, 255),
        "core":   (234, 255, 228, 255),
        "glow":   (76, 236, 146),
        "ember":  (156, 255, 186, 255),
        "ember2": (48, 202, 118, 255),
    },
}


def draw_flame_frame(pal, frame_idx):
    """Draws a crisp 32x36 native 16-bit pixel flame frame (2x NEAREST -> 64x72)."""
    nw, nh = 32, 36
    im = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    px = im.load()

    phase = (frame_idx / 6.0) * math.pi * 2.0
    cx = 15.5

    # Compute smooth organic flame density field sampled strictly onto the 32x36 pixel grid
    # and quantized into 4 crisp retro pixel-art color bands (zero anti-aliasing!)
    for y in range(nh):
        # Normalized height from base (y=32 -> h=0) to tip (y=4 -> h=1)
        h_norm = (32.0 - y) / 26.0
        if h_norm < -0.18 or h_norm > 1.15:
            continue

        # Multi-frequency lateral sway of flame tongue
        sway = (
            math.sin(phase + h_norm * 3.8) * (1.8 + h_norm * 2.4)
            + math.cos(phase * 2.0 - h_norm * 5.2) * (0.7 * h_norm)
        )
        # Side flame lick pulses
        lick_l = math.sin(phase + 1.1 + h_norm * 4.5) * 1.4
        lick_r = math.cos(phase + 2.4 + h_norm * 4.2) * 1.4

        # Base width tapers upward into a flickering tip
        half_w = max(0.0, (1.0 - max(0.0, h_norm) ** 1.18) * 9.5)
        if h_norm < 0.0:
            # Rounded bottom seated inside brazier bowl
            half_w = max(0.0, (1.0 - (h_norm / -0.22) ** 2) * 8.6)

        for x in range(nw):
            dx = (x - (cx + sway))
            # Secondary tongues on left/right flanks
            d_main = abs(dx) / max(0.5, half_w)
            d_left = abs((x - (cx - 4.2 + lick_l))) / max(0.5, (1.0 - max(0.0, h_norm * 1.45)) * 4.6)
            d_right = abs((x - (cx + 4.2 + lick_r))) / max(0.5, (1.0 - max(0.0, h_norm * 1.45)) * 4.6)
            dist = min(d_main, d_left if h_norm < 0.65 else 9.0, d_right if h_norm < 0.65 else 9.0)

            # Vertical flame tip flicker (clamp both factors >= 0 so negative * negative never happens!)
            tip_cut = 0.92 + 0.14 * math.sin(phase + x * 0.45)
            h_factor = max(0.0, 1.0 - max(0.0, h_norm / tip_cut) ** 2.2)
            val = max(0.0, 1.0 - dist) * h_factor

            # Quantize cleanly into 4 authentic 16-bit pixel color tiers
            if val > 0.62 and h_norm < 0.56:
                px[x, y] = pal["core"]
            elif val > 0.40 and h_norm < 0.78:
                px[x, y] = pal["inner"]
            elif val > 0.20:
                px[x, y] = pal["mid"]
            elif val > 0.07:
                px[x, y] = pal["outer"]

    # Add 2 crisp detached pixel spark flecks dancing above the flame tip!
    spark_specs = [
        (0, [(14, 7, "inner"), (19, 10, "mid")]),
        (1, [(16, 5, "mid"),   (12, 9, "inner")]),
        (2, [(18, 6, "inner"), (14, 4, "outer")]),
        (3, [(15, 4, "mid"),   (20, 8, "inner")]),
        (4, [(13, 6, "inner"), (17, 5, "outer")]),
        (5, [(17, 7, "mid"),   (13, 10, "inner")]),
    ]
    for sx, sy, tier in spark_specs[frame_idx][1]:
        if 1 <= sx < nw - 1 and 1 <= sy < nh - 1 and px[sx, sy][3] == 0:
            px[sx, sy] = pal[tier]

    return im.resize((nw * 2, nh * 2), Image.NEAREST)


def draw_pixel_glow(pal):
    """Stepped retro dithered pixel glow halo (native 32x32 -> 64x64) — zero smooth Gaussian blur!"""
    nw, nh = 32, 32
    im = Image.new("RGBA", (nw, nh), (0, 0, 0, 0))
    px = im.load()
    r, g, b = pal["glow"]
    cx, cy = 15.5, 15.5
    for y in range(nh):
        for x in range(nw):
            d = math.hypot(x - cx, y - cy) / 15.0
            if d < 0.36:
                a = 128
            elif d < 0.62:
                a = 72 if (x + y) % 2 == 0 else 48
            elif d < 0.88:
                a = 38 if ((x % 2 == 0) and (y % 2 == 0)) else 0
            else:
                a = 0
            if a > 0:
                px[x, y] = (r, g, b, a)
    return im.resize((64, 64), Image.NEAREST)


def draw_pixel_ember(pal):
    """Tiny crisp 4x4 (2x2 native) pixel spark."""
    im = Image.new("RGBA", (4, 4), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 3, 3], fill=pal["ember2"])
    d.rectangle([1, 1, 2, 2], fill=pal["ember"])
    return im


def make_meta(template, rel_path, stem, w, h, px, py):
    guid = hashlib.md5(("fantasia_pixelfire:" + rel_path).encode("utf-8")).hexdigest()
    sid_main = hashlib.md5(("sprite_main:" + rel_path).encode("utf-8")).hexdigest()
    sid_sub = hashlib.md5(("sprite_sub:" + rel_path).encode("utf-8")).hexdigest()[:16] + "0800000000000000"
    int_id = int(hashlib.md5(("int_id:" + rel_path).encode("utf-8")).hexdigest()[:15], 16)
    out = template
    out = out.replace("guid: 8ba82befb293b7df6c122e79409e8f69", f"guid: {guid}")
    out = out.replace("728958854740786045", str(int_id))
    out = out.replace("prison_wall_se_0", f"{stem}_0")
    out = out.replace("spritePivot: {x: 0.5, y: 0.1816}", f"spritePivot: {{x: {px}, y: {py}}}")
    out = out.replace("width: 136\n        height: 212", f"width: {w}\n        height: {h}")
    out = out.replace("b293b7df6c122e790800000000000000", sid_sub)
    out = out.replace("8ba82befb293b7df6c122e79409e8f69", sid_main)
    out = out.replace("filterMode: 1", "filterMode: 0")
    return out


def make_folder_meta(rel_path):
    guid = hashlib.md5(("fantasia_folder:" + rel_path).encode("utf-8")).hexdigest()
    return f"""fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    fm = OUT_DIR + ".meta"
    if not os.path.exists(fm):
        open(fm, "w", encoding="utf-8").write(make_folder_meta("Assets/Resources/PixelFire"))

    template = open(TEMPLATE_META, "r", encoding="utf-8").read()
    count = 0
    for theme, pal in PALETTES.items():
        for i in range(6):
            fn = f"fire_{theme}_{i}.png"
            fp = os.path.join(OUT_DIR, fn)
            im = draw_flame_frame(pal, i)
            im.save(fp, "PNG", optimize=True)
            open(fp + ".meta", "w", encoding="utf-8").write(
                make_meta(template, f"Assets/Resources/PixelFire/{fn}", fn[:-4], im.width, im.height, 0.5, 0.14)
            )
            count += 1
        fn_g = f"fire_glow_{theme}.png"
        fp_g = os.path.join(OUT_DIR, fn_g)
        im_g = draw_pixel_glow(pal)
        im_g.save(fp_g, "PNG", optimize=True)
        open(fp_g + ".meta", "w", encoding="utf-8").write(
            make_meta(template, f"Assets/Resources/PixelFire/{fn_g}", fn_g[:-4], im_g.width, im_g.height, 0.5, 0.5)
        )
        count += 1

        fn_e = f"fire_ember_{theme}.png"
        fp_e = os.path.join(OUT_DIR, fn_e)
        im_e = draw_pixel_ember(pal)
        im_e.save(fp_e, "PNG", optimize=True)
        open(fp_e + ".meta", "w", encoding="utf-8").write(
            make_meta(template, f"Assets/Resources/PixelFire/{fn_e}", fn_e[:-4], im_e.width, im_e.height, 0.5, 0.5)
        )
        count += 1

    print(f"DONE! Created {count} pixel fire sprites + Unity Point-filter .meta files in {OUT_DIR}")


if __name__ == "__main__":
    main()
