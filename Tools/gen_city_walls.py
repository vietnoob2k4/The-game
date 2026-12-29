#!/usr/bin/env python3
"""
Generates 5 cohesive medieval Royal Capital limestone city wall sprites matching
Assets/Sprites/FantasiaCity/city_gate_00.png & city_castle_00.png into
Assets/Resources/FantasiaCity/ with valid Unity Sprite .meta files (PPU=100).

Exact tile math matching FantasiaCityMap25D (tileStepX=0.94, tileStepY=0.47, PPU=100):
- 1 tile along gx = (+47, -23.5) px  |  2 tiles = (+94, -47) px
- 1 tile along gy = (-47, -23.5) px  |  2 tiles = (-94, -47) px
- Wall thickness along perpendicular = ~18 px (subtle 3D top parapet walkway)
"""
import hashlib
import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "FantasiaCity")
SCRATCH = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch"
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(SCRATCH, exist_ok=True)

# Warm cream-limestone + slate-blue roof + royal blue banner palette matching city_gate_00.png
OL       = (52, 46, 40, 255)
STONE_T  = (224, 216, 198, 255)   # sunlit parapet top
STONE_L  = (208, 198, 178, 255)   # sunlit SW wall face
STONE_R  = (166, 158, 142, 255)   # shaded SE wall face
STONE_D  = (124, 118, 108, 255)   # deep shadow / corbel under-lip
MORTAR   = (92, 86, 78, 180)
ROOF_L   = (96, 128, 164, 255)
ROOF_M   = (74, 100, 134, 255)
ROOF_D   = (52, 70, 98, 255)
GOLD     = (228, 188, 78, 255)
GOLD_HI  = (252, 226, 132, 255)
BAN_B    = (64, 116, 178, 255)
BAN_D    = (42, 78, 128, 255)
IRON     = (58, 60, 66, 255)


def make_guid(key: str) -> str:
    return hashlib.md5(key.encode("utf-8")).hexdigest()


def write_sprite_meta(png_path: str, ppu: float = 100.0, piv_x: float = 0.5, piv_y: float = 0.14):
    rel = os.path.relpath(png_path, ROOT).replace("\\", "/")
    guid = make_guid("sprite:" + rel)
    meta = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 512
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 9
  spritePivot: {{x: {piv_x}, y: {piv_y}}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlacement
    maxTextureSize: 512
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    with open(png_path + ".meta", "w", encoding="utf-8") as f:
        f.write(meta)


def add_stone_grain(img: Image.Image, seed: int = 1, strength: float = 5.0):
    arr = np.array(img, dtype=np.float32)
    mask = arr[:, :, 3] > 20
    rng = np.random.default_rng(seed)
    n = rng.normal(0.0, strength, size=(arr.shape[0], arr.shape[1]))
    for c in range(3):
        arr[:, :, c] = np.where(mask, np.clip(arr[:, :, c] + n, 0, 255), arr[:, :, c])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def build_wall(direction="sw", banner=False, lantern=False, size=(120, 184)):
    """
    direction='sw': runs along gx (+2 tiles = (+94, +47) downward-right on screen)
    direction='se': runs along gy (-2 tiles = (+94, -47) upward-right on screen)
    Exact seamless span: 94 px horizontal, 47 px vertical!
    """
    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 94 * ss
    th_x, th_y = 0, 9 * ss  # straight vertical depth lip so zero triangular wing protrudes past segment ends!

    if direction == "sw":
        bl = (mx - dx, my - dy)
        br = (mx + dx, my + dy)
        back_vec = (th_x, -th_y)
        c_face, c_side = STONE_L, STONE_R
    else:
        bl = (mx - dx, my + dy)
        br = (mx + dx, my - dy)
        back_vec = (th_x, -th_y)
        c_face, c_side = STONE_R, STONE_L

    tl = (bl[0], bl[1] - wh)
    tr = (br[0], br[1] - wh)
    tl_b = (tl[0] + back_vec[0], tl[1] + back_vec[1])
    tr_b = (tr[0] + back_vec[0], tr[1] + back_vec[1])

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u,
                tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Top parapet walkway slab trimmed flush at ends so neighboring segments click together seamlessly!
    d.polygon([tl_b, tr_b, tr, tl], fill=STONE_T, outline=OL, width=4)
    # Main ashlar stone wall face
    d.polygon([tl, tr, br, bl], fill=c_face, outline=OL, width=4)

    # Battered protruding stone plinth base skirt
    d.polygon([pt(0, 0.84), pt(1, 0.84), br, bl], fill=STONE_D if direction == "se" else STONE_R, outline=OL, width=3)
    d.line([pt(0, 0.84), pt(1, 0.84)], fill=STONE_T, width=3)

    # Staggered cream-limestone ashlar masonry courses (subtle stone-tone overlay via alpha_composite!)
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    rows = 7
    rng = random.Random(101 if direction == "sw" else 202)
    for r in range(1, rows):
        v = r * 0.84 / rows
        d.line([pt(0, v), pt(1, v)], fill=MORTAR, width=2)
        for c in range(5):
            u = (c + (0.5 if r % 2 else 0.0) + rng.uniform(-0.04, 0.04)) / 5.0
            if 0.04 < u < 0.96:
                va = (r - 1) * 0.84 / rows
                if rng.random() < 0.45:
                    u2 = min(0.98, u + 0.16)
                    shade = (238, 232, 214, 52) if rng.random() < 0.5 else (112, 106, 98, 44)
                    od.polygon([pt(u, va), pt(u2, va), pt(u2, v), pt(u, v)], fill=shade)
                d.line([pt(u, va), pt(u, v)], fill=MORTAR, width=2)
    cv.alpha_composite(ov)

    # Machicolation corbel lip under battlements
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.11), pt(0, 0.11)], fill=STONE_T if direction == "sw" else STONE_L, outline=OL, width=3)
    for i in range(6):
        u0 = i / 6.0 + 0.02
        u1 = u0 + 0.07
        d.polygon([pt(u0, 0.11), pt(u1, 0.11), pt(u1, 0.18), pt(u0, 0.18)], fill=STONE_D, outline=OL, width=2)

    # 3 crisp crenellated merlons rising above parapet walkway!
    mh = 18 * ss
    for i in range(3):
        u0 = 0.05 + i * 0.33
        u1 = u0 + 0.22
        m_bl = pt(u0, 0.0)
        m_br = pt(u1, 0.0)
        m_tl = (m_bl[0], m_bl[1] - mh)
        m_tr = (m_br[0], m_br[1] - mh)
        # Back-depth edge on merlon
        m_tl_b = (m_tl[0] + back_vec[0] * 0.42, m_tl[1] + back_vec[1] * 0.42)
        m_tr_b = (m_tr[0] + back_vec[0] * 0.42, m_tr[1] + back_vec[1] * 0.42)
        d.polygon([m_tl_b, m_tr_b, m_tr, m_tl], fill=STONE_T, outline=OL, width=3)
        d.polygon([m_tl, m_tr, m_br, m_bl], fill=c_face, outline=OL, width=3)
        # Right/left tiny 3D side return on merlon
        if direction == "sw":
            m_br_b = (m_br[0] + back_vec[0] * 0.42, m_br[1] + back_vec[1] * 0.42)
            d.polygon([m_tr, m_tr_b, m_br_b, m_br], fill=c_side, outline=OL, width=2)
        else:
            m_bl_b = (m_bl[0] + back_vec[0] * 0.42, m_bl[1] + back_vec[1] * 0.42)
            d.polygon([m_tl_b, m_tl, m_bl, m_bl_b], fill=c_side, outline=OL, width=2)

    # Arrow slit centered on plain walls
    if not banner:
        sp = pt(0.50, 0.44)
        d.rectangle([sp[0] - 2.2*ss, sp[1] - 11*ss, sp[0] + 2.2*ss, sp[1] + 11*ss], fill=OL)
        d.rectangle([sp[0] - 5.5*ss, sp[1] - 1.8*ss, sp[0] + 5.5*ss, sp[1] + 1.8*ss], fill=OL)
    else:
        # Royal blue & gold heraldic banner draped neatly down wall face (matches city_gate_00.png!)
        bu0, bu1 = 0.34, 0.66
        bv0, bv1 = 0.24, 0.72
        rod_l, rod_r = pt(bu0 - 0.04, bv0), pt(bu1 + 0.04, bv0)
        d.line([rod_l, rod_r], fill=GOLD, width=int(3.6*ss))
        b_pts = [pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(0.50, bv1 - 0.10), pt(bu0, bv1)]
        d.polygon(b_pts, fill=BAN_B, outline=OL, width=3)
        # Inner gold trim & tiny crest diamond
        in_pts = [pt(bu0+0.04, bv0+0.04), pt(bu1-0.04, bv0+0.04), pt(bu1-0.04, bv1-0.06), pt(0.50, bv1-0.14), pt(bu0+0.04, bv1-0.06)]
        d.polygon(in_pts, fill=BAN_D, outline=GOLD, width=2)
        cp = pt(0.50, 0.44)
        d.polygon([(cp[0], cp[1]-7*ss), (cp[0]+5*ss, cp[1]), (cp[0], cp[1]+7*ss), (cp[0]-5*ss, cp[1])], fill=GOLD_HI, outline=OL, width=2)

    # Clean seamless back-depth trimmed flush to wall ends
    d.polygon([tl_b, tr_b, tr, tl], fill=STONE_T, outline=OL, width=4) if False else None
    d.line([bl, br], fill=OL, width=5)
    d.line([tl, bl], fill=OL, width=4)
    d.line([tr, br], fill=OL, width=4)

    out = cv.resize(size, Image.LANCZOS)
    return add_stone_grain(out, seed=3 if direction == "sw" else 4, strength=3.8)


def build_tower(size=(144, 316)):
    """Cylindrical royal limestone corner/interval watchtower matching city_gate_00.png turrets."""
    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * (1.0 - 0.10)

    # Soft ground contact shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([cx - 48*ss, by - 14*ss, cx + 48*ss, by + 22*ss], fill=(28, 24, 20, 92))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))

    # Battered cylindrical stone base plinth (clean rounded front arc!)
    rx_b, ry_b = 42 * ss, 18 * ss
    d.ellipse([cx - rx_b, by - ry_b, cx + rx_b, by + ry_b], fill=STONE_D, outline=OL, width=4)
    d.rectangle([cx - rx_b, by - 24*ss, cx + rx_b, by], fill=STONE_R)
    d.rectangle([cx - rx_b + 3, by - 24*ss, cx - 2*ss, by], fill=STONE_L)
    d.arc([cx - rx_b, by - ry_b, cx + rx_b, by + ry_b], 0, 180, fill=OL, width=4)
    d.line([(cx - rx_b, by - 24*ss), (cx - rx_b, by)], fill=OL, width=4)
    d.line([(cx + rx_b, by - 24*ss), (cx + rx_b, by)], fill=OL, width=4)
    d.ellipse([cx - rx_b, by - 24*ss - ry_b*0.75, cx + rx_b, by - 24*ss + ry_b*0.75], fill=STONE_T, outline=OL, width=4)

    # Main cylindrical tower drum
    rx, ry = 35 * ss, 15 * ss
    top_y = by - 126 * ss
    d.ellipse([cx - rx, by - 24*ss - ry*0.65, cx + rx, by - 24*ss + ry*0.65], fill=STONE_R, outline=OL, width=4)
    d.rectangle([cx - rx, top_y, cx + rx, by - 24*ss], fill=STONE_R)
    d.rectangle([cx - rx + 3, top_y, cx + 2*ss, by - 24*ss], fill=STONE_L)
    # Ashlar rings on cylinder
    for r in range(1, 7):
        yy = top_y + r * (102 * ss) / 7.0
        d.arc([cx - rx, yy - ry*0.5, cx + rx, yy + ry*0.5], 0, 180, fill=MORTAR, width=2)
    for ox in (-20, -4, 14):
        d.line([(cx + ox*ss, top_y), (cx + ox*ss, by - 24*ss)], fill=(92, 86, 78, 85), width=2)
    d.arc([cx - rx, by - 24*ss - ry*0.65, cx + rx, by - 24*ss + ry*0.65], 0, 180, fill=OL, width=4)
    d.line([(cx - rx, top_y), (cx - rx, by - 24*ss)], fill=OL, width=4)
    d.line([(cx + rx, top_y), (cx + rx, by - 24*ss)], fill=OL, width=4)

    # Two arched narrow arrow-slit windows
    for wx in (-15, 14):
        wy = by - 78 * ss
        d.rounded_rectangle([cx + (wx-4)*ss, wy - 10*ss, cx + (wx+4)*ss, wy + 12*ss], radius=4*ss, fill=(32, 34, 42, 255), outline=OL, width=3)

    # Flared stone corbel gallery parapet
    rx_p, ry_p = 43 * ss, 16 * ss
    d.ellipse([cx - rx_p, top_y - 4*ss, cx + rx_p, top_y + ry_p], fill=STONE_D, outline=OL, width=4)
    d.rectangle([cx - rx_p, top_y - 24*ss, cx + rx_p, top_y + 2*ss], fill=STONE_R)
    d.rectangle([cx - rx_p + 3, top_y - 24*ss, cx + 2*ss, top_y + 2*ss], fill=STONE_L)
    d.arc([cx - rx_p, top_y - 4*ss, cx + rx_p, top_y + ry_p], 0, 180, fill=OL, width=4)
    d.line([(cx - rx_p, top_y - 24*ss), (cx - rx_p, top_y + 2*ss)], fill=OL, width=4)
    d.line([(cx + rx_p, top_y - 24*ss), (cx + rx_p, top_y + 2*ss)], fill=OL, width=4)
    for ox in (-36, -18, 0, 18, 30):
        d.rectangle([cx + ox*ss, top_y - 34*ss, cx + (ox+12)*ss, top_y - 20*ss], fill=STONE_L if ox < 6 else STONE_R, outline=OL, width=3)
    d.ellipse([cx - rx_p, top_y - 24*ss - ry_p*0.45, cx + rx_p, top_y - 24*ss + ry_p*0.45], fill=STONE_T, outline=OL, width=3)

    # Steep slate-blue shingled conical roof matching city_gate_00.png!
    roof_base = top_y - 24 * ss
    roof_tip = roof_base - 82 * ss
    d.polygon([(cx - 48*ss, roof_base + 4*ss), (cx, roof_tip), (cx + 48*ss, roof_base + 4*ss)], fill=ROOF_M, outline=OL, width=4)
    d.polygon([(cx - 46*ss, roof_base + 3*ss), (cx, roof_tip + 3*ss), (cx - 4*ss, roof_base + 8*ss)], fill=ROOF_L)
    d.polygon([(cx + 4*ss, roof_base + 8*ss), (cx, roof_tip + 3*ss), (cx + 46*ss, roof_base + 3*ss)], fill=ROOF_D)
    for k in range(1, 6):
        t = k / 6.0
        yy = roof_tip + (roof_base - roof_tip) * t
        rw = 48 * ss * t
        d.arc([cx - rw, yy - 6*ss*t, cx + rw, yy + 10*ss*t], 0, 180, fill=(32, 44, 62, 175), width=2)
    d.line([(cx - 48*ss, roof_base + 4*ss), (cx, roof_tip)], fill=OL, width=4)
    d.line([(cx + 48*ss, roof_base + 4*ss), (cx, roof_tip)], fill=OL, width=4)
    d.arc([cx - 48*ss, roof_base - 8*ss, cx + 48*ss, roof_base + 14*ss], 0, 180, fill=OL, width=4)

    # Gleaming golden finial spire (plenty of headroom above roof_tip!)
    d.line([(cx, roof_tip), (cx, roof_tip - 24*ss)], fill=GOLD, width=int(4*ss))
    d.ellipse([cx - 5*ss, roof_tip - 8*ss, cx + 5*ss, roof_tip + 2*ss], fill=GOLD_HI, outline=OL, width=3)
    d.polygon([(cx - 3.5*ss, roof_tip - 20*ss), (cx, roof_tip - 34*ss), (cx + 3.5*ss, roof_tip - 20*ss)], fill=GOLD_HI, outline=OL, width=2)

    # Warm hanging iron lantern glowing on lower tower face
    lx, ly = cx - 22*ss, by - 46*ss
    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(gl).ellipse([lx - 14*ss, ly - 14*ss, lx + 14*ss, ly + 14*ss], fill=(255, 200, 92, 95))
    cv.alpha_composite(gl.filter(ImageFilter.GaussianBlur(8)))
    d.rectangle([lx - 4*ss, ly - 6*ss, lx + 4*ss, ly + 6*ss], fill=(255, 214, 102, 255), outline=IRON, width=3)

    out = cv.resize(size, Image.LANCZOS)
    return add_stone_grain(out, seed=5, strength=3.2)


def main():
    specs = [
        ("city_wall_sw", build_wall("sw", banner=False), 0.5, 0.14),
        ("city_wall_se", build_wall("se", banner=False), 0.5, 0.14),
        ("city_wall_banner_sw", build_wall("sw", banner=True), 0.5, 0.14),
        ("city_wall_banner_se", build_wall("se", banner=True), 0.5, 0.14),
        ("city_wall_tower", build_tower(), 0.5, 0.10),
    ]
    for name, im, px, py in specs:
        p = os.path.join(OUT_DIR, name + ".png")
        im.save(p)
        write_sprite_meta(p, 100.0, px, py)

    # Contact sheet + corner seam check!
    W, H = 960, 420
    cv = Image.new("RGBA", (W, H), (54, 64, 58, 255))
    dr = ImageDraw.Draw(cv)
    x = 20
    for name, im, _, _ in specs:
        cv.alpha_composite(im, (x, 300 - im.height))
        dr.text((x, 310), name, fill=(255, 232, 150))
        x += im.width + 26
    cv.save(os.path.join(SCRATCH, "city_walls_sprites_preview.png"))

    # Full corner seam + wall run mockup (12x12 tile corner with tower + 4 SE walls + 4 SW walls)
    mw, mh = 1000, 620
    mc = Image.new("RGBA", (mw, mh), (84, 128, 72, 255))
    ox, oy = 480, 120
    def g2p(gx, gy): return (ox + (gx - gy) * 47.0, oy + (gx + gy) * 23.5)
    ws = {n: (im, px, py) for n, im, px, py in specs}
    def paste_g(name, gx, gy):
        im, px, py = ws[name]
        x, y = g2p(gx, gy)
        mc.alpha_composite(im, (int(round(x - px * im.width)), int(round(y - (1 - py) * im.height))))
    # North corner (0,0) + West run (gy=2,4,6,8) + North run (gx=2,4,6,8)
    for gy in (1.0, 3.0, 5.0, 7.0):
        paste_g("city_wall_banner_se" if gy == 3.0 else "city_wall_se", 0.0, gy)
    for gx in (1.0, 3.0, 5.0, 7.0):
        paste_g("city_wall_banner_sw" if gx == 3.0 else "city_wall_sw", gx, 0.0)
    paste_g("city_wall_tower", 0.0, 0.0)
    paste_g("city_wall_tower", 0.0, 8.0)
    paste_g("city_wall_tower", 8.0, 0.0)
    mc.save(os.path.join(SCRATCH, "city_walls_corner_check.png"))
    print(f"Generated {len(specs)} city wall sprites in Assets/Resources/FantasiaCity/!")


if __name__ == "__main__":
    main()
