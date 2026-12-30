#!/usr/bin/env python3
"""
Generates 4 bespoke isometric city wall & watchtower sprite sets (20 PNGs + 20 .meta files)
for the 4 Fantasia cities that previously lacked perimeter walls:
  1. Assets/Resources/FantasiaIceCity/ice_wall_{sw,se,banner_sw,banner_se,tower}.png
  2. Assets/Resources/FantasiaBrutalCity/brutal_wall_{sw,se,banner_sw,banner_se,tower}.png
  3. Assets/Resources/FantasiaVanXuan/vx_wall_{sw,se,banner_sw,banner_se,tower}.png
  4. Assets/Resources/FantasiaChina/china_wall_{sw,se,banner_sw,banner_se,tower}.png

Exact 2:1 isometric tile math matching all Fantasia*Map25D scripts (tileStepX=0.94, tileStepY=0.47, PPU=100):
- 1 tile along gx = (+47, -23.5) px  |  2 tiles = (+94, -47) px
- 1 tile along gy = (-47, -23.5) px  |  2 tiles = (-94, -47) px
"""
import hashlib
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRATCH = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch"
os.makedirs(SCRATCH, exist_ok=True)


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
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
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


def add_grain(img: Image.Image, seed: int = 1, strength: float = 4.0):
    arr = np.array(img, dtype=np.float32)
    mask = arr[:, :, 3] > 20
    rng = np.random.default_rng(seed)
    n = rng.normal(0.0, strength, size=(arr.shape[0], arr.shape[1]))
    for c in range(3):
        arr[:, :, c] = np.where(mask, np.clip(arr[:, :, c] + n, 0, 255), arr[:, :, c])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


# ==============================================================================
# 1. ICE CITY — Frost-Marble & Glacier Stone Walls + Sky-Blue Spire Watchtower
# ==============================================================================
def build_ice_wall(direction="sw", banner=False, size=(120, 184)):
    OL      = (56, 70, 90, 255)
    SNOW_T  = (244, 249, 255, 255)
    STONE_L = (218, 230, 242, 255)
    STONE_R = (176, 194, 214, 255)
    STONE_D = (132, 152, 178, 255)
    MORTAR  = (106, 124, 148, 170)
    BAN_L   = (104, 174, 232, 255)
    BAN_D   = (66, 128, 188, 255)
    ICE_HI  = (220, 246, 255, 255)
    SILVER  = (208, 224, 240, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 94 * ss
    th_y = 9 * ss

    if direction == "sw":
        bl, br = (mx - dx, my - dy), (mx + dx, my + dy)
        c_face, c_side = STONE_L, STONE_R
    else:
        bl, br = (mx - dx, my + dy), (mx + dx, my - dy)
        c_face, c_side = STONE_R, STONE_L

    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)
    tl_b, tr_b = (tl[0], tl[1] - th_y), (tr[0], tr[1] - th_y)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Snow-capped parapet walkway & frost ashlar wall
    d.polygon([tl_b, tr_b, tr, tl], fill=SNOW_T, outline=OL, width=4)
    d.polygon([tl, tr, br, bl], fill=c_face, outline=OL, width=4)
    # Frosted plinth base
    d.polygon([pt(0, 0.84), pt(1, 0.84), br, bl], fill=STONE_D if direction == "se" else STONE_R, outline=OL, width=3)
    d.line([pt(0, 0.84), pt(1, 0.84)], fill=SNOW_T, width=3)

    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    rng = random.Random(301 if direction == "sw" else 302)
    rows = 7
    for r in range(1, rows):
        v = r * 0.84 / rows
        d.line([pt(0, v), pt(1, v)], fill=MORTAR, width=2)
        for c in range(5):
            u = (c + (0.5 if r % 2 else 0.0) + rng.uniform(-0.04, 0.04)) / 5.0
            if 0.04 < u < 0.96:
                va = (r - 1) * 0.84 / rows
                if rng.random() < 0.45:
                    u2 = min(0.98, u + 0.16)
                    shade = (245, 250, 255, 65) if rng.random() < 0.55 else (112, 134, 162, 48)
                    od.polygon([pt(u, va), pt(u2, va), pt(u2, v), pt(u, v)], fill=shade)
                d.line([pt(u, va), pt(u, v)], fill=MORTAR, width=2)
    cv.alpha_composite(ov)

    # Corbel cornice + snow lip
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.11), pt(0, 0.11)], fill=SNOW_T if direction == "sw" else STONE_L, outline=OL, width=3)
    for i in range(6):
        u0 = i / 6.0 + 0.02
        d.polygon([pt(u0, 0.11), pt(u0 + 0.07, 0.11), pt(u0 + 0.07, 0.18), pt(u0, 0.18)], fill=STONE_D, outline=OL, width=2)

    # 3 snow-topped merlons
    mh = 18 * ss
    for i in range(3):
        u0 = 0.05 + i * 0.33
        u1 = u0 + 0.22
        m_bl, m_br = pt(u0, 0.0), pt(u1, 0.0)
        m_tl, m_tr = (m_bl[0], m_bl[1] - mh), (m_br[0], m_br[1] - mh)
        m_tl_b, m_tr_b = (m_tl[0], m_tl[1] - th_y * 0.5), (m_tr[0], m_tr[1] - th_y * 0.5)
        d.polygon([m_tl_b, m_tr_b, m_tr, m_tl], fill=SNOW_T, outline=OL, width=3)
        d.polygon([m_tl, m_tr, m_br, m_bl], fill=c_face, outline=OL, width=3)

    if not banner:
        sp = pt(0.50, 0.44)
        d.rounded_rectangle([sp[0] - 2.8*ss, sp[1] - 11*ss, sp[0] + 2.8*ss, sp[1] + 11*ss], radius=3*ss, fill=(64, 96, 134, 255), outline=OL, width=2)
    else:
        bu0, bu1, bv0, bv1 = 0.34, 0.66, 0.24, 0.72
        d.line([pt(bu0 - 0.04, bv0), pt(bu1 + 0.04, bv0)], fill=SILVER, width=int(3.6*ss))
        d.polygon([pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(0.50, bv1 - 0.10), pt(bu0, bv1)], fill=BAN_L, outline=OL, width=3)
        d.polygon([pt(bu0+0.04, bv0+0.04), pt(bu1-0.04, bv0+0.04), pt(bu1-0.04, bv1-0.06), pt(0.50, bv1-0.14), pt(bu0+0.04, bv1-0.06)], fill=BAN_D, outline=ICE_HI, width=2)
        cp = pt(0.50, 0.44)
        d.polygon([(cp[0], cp[1]-8*ss), (cp[0]+5.5*ss, cp[1]), (cp[0], cp[1]+8*ss), (cp[0]-5.5*ss, cp[1])], fill=ICE_HI, outline=OL, width=2)

    d.line([bl, br], fill=OL, width=5)
    d.line([tl, bl], fill=OL, width=4)
    d.line([tr, br], fill=OL, width=4)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=11 if direction == "sw" else 12, strength=3.0)


def build_ice_tower(size=(144, 316)):
    OL      = (56, 70, 90, 255)
    SNOW_T  = (244, 249, 255, 255)
    STONE_L = (218, 230, 242, 255)
    STONE_R = (176, 194, 214, 255)
    STONE_D = (132, 152, 178, 255)
    MORTAR  = (106, 124, 148, 160)
    ROOF_L  = (142, 204, 248, 255)
    ROOF_M  = (104, 172, 226, 255)
    ROOF_D  = (72, 132, 192, 255)
    CRYSTAL = (196, 244, 255, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * (1.0 - 0.10)

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([cx - 48*ss, by - 14*ss, cx + 48*ss, by + 22*ss], fill=(42, 58, 82, 82))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))

    # Battered frost-stone plinth
    rx_b, ry_b = 42 * ss, 18 * ss
    d.ellipse([cx - rx_b, by - ry_b, cx + rx_b, by + ry_b], fill=STONE_D, outline=OL, width=4)
    d.rectangle([cx - rx_b, by - 24*ss, cx + rx_b, by], fill=STONE_R)
    d.rectangle([cx - rx_b + 3, by - 24*ss, cx - 2*ss, by], fill=STONE_L)
    d.arc([cx - rx_b, by - ry_b, cx + rx_b, by + ry_b], 0, 180, fill=OL, width=4)
    d.line([(cx - rx_b, by - 24*ss), (cx - rx_b, by)], fill=OL, width=4)
    d.line([(cx + rx_b, by - 24*ss), (cx + rx_b, by)], fill=OL, width=4)
    d.ellipse([cx - rx_b, by - 24*ss - ry_b*0.75, cx + rx_b, by - 24*ss + ry_b*0.75], fill=SNOW_T, outline=OL, width=4)

    # Cylindrical frost drum
    rx, ry = 35 * ss, 15 * ss
    top_y = by - 126 * ss
    d.ellipse([cx - rx, by - 24*ss - ry*0.65, cx + rx, by - 24*ss + ry*0.65], fill=STONE_R, outline=OL, width=4)
    d.rectangle([cx - rx, top_y, cx + rx, by - 24*ss], fill=STONE_R)
    d.rectangle([cx - rx + 3, top_y, cx + 2*ss, by - 24*ss], fill=STONE_L)
    for r in range(1, 7):
        yy = top_y + r * (102 * ss) / 7.0
        d.arc([cx - rx, yy - ry*0.5, cx + rx, yy + ry*0.5], 0, 180, fill=MORTAR, width=2)
    d.arc([cx - rx, by - 24*ss - ry*0.65, cx + rx, by - 24*ss + ry*0.65], 0, 180, fill=OL, width=4)
    d.line([(cx - rx, top_y), (cx - rx, by - 24*ss)], fill=OL, width=4)
    d.line([(cx + rx, top_y), (cx + rx, by - 24*ss)], fill=OL, width=4)

    # Warm amber lancet windows (matching ice_castle.png!)
    for wx in (-15, 14):
        wy = by - 78 * ss
        d.rounded_rectangle([cx + (wx-4.5)*ss, wy - 10*ss, cx + (wx+4.5)*ss, wy + 12*ss], radius=4*ss, fill=(246, 206, 118, 255), outline=OL, width=3)

    # Snow-crested flared gallery
    rx_p, ry_p = 43 * ss, 16 * ss
    d.ellipse([cx - rx_p, top_y - 4*ss, cx + rx_p, top_y + ry_p], fill=STONE_D, outline=OL, width=4)
    d.rectangle([cx - rx_p, top_y - 24*ss, cx + rx_p, top_y + 2*ss], fill=STONE_R)
    d.rectangle([cx - rx_p + 3, top_y - 24*ss, cx + 2*ss, top_y + 2*ss], fill=STONE_L)
    d.arc([cx - rx_p, top_y - 4*ss, cx + rx_p, top_y + ry_p], 0, 180, fill=OL, width=4)
    d.line([(cx - rx_p, top_y - 24*ss), (cx - rx_p, top_y + 2*ss)], fill=OL, width=4)
    d.line([(cx + rx_p, top_y - 24*ss), (cx + rx_p, top_y + 2*ss)], fill=OL, width=4)
    for ox in (-36, -18, 0, 18, 30):
        d.rectangle([cx + ox*ss, top_y - 34*ss, cx + (ox+12)*ss, top_y - 20*ss], fill=SNOW_T if ox < 6 else STONE_L, outline=OL, width=3)
    d.ellipse([cx - rx_p, top_y - 24*ss - ry_p*0.45, cx + rx_p, top_y - 24*ss + ry_p*0.45], fill=SNOW_T, outline=OL, width=3)

    # Sky-blue ice-shingled conical roof matching ice_castle.png!
    roof_base = top_y - 24 * ss
    roof_tip = roof_base - 84 * ss
    d.polygon([(cx - 48*ss, roof_base + 4*ss), (cx, roof_tip), (cx + 48*ss, roof_base + 4*ss)], fill=ROOF_M, outline=OL, width=4)
    d.polygon([(cx - 46*ss, roof_base + 3*ss), (cx, roof_tip + 3*ss), (cx - 4*ss, roof_base + 8*ss)], fill=ROOF_L)
    d.polygon([(cx + 4*ss, roof_base + 8*ss), (cx, roof_tip + 3*ss), (cx + 46*ss, roof_base + 3*ss)], fill=ROOF_D)
    for k in range(1, 6):
        t = k / 6.0
        yy = roof_tip + (roof_base - roof_tip) * t
        rw = 48 * ss * t
        d.arc([cx - rw, yy - 6*ss*t, cx + rw, yy + 10*ss*t], 0, 180, fill=(56, 98, 148, 165), width=2)
    d.line([(cx - 48*ss, roof_base + 4*ss), (cx, roof_tip)], fill=OL, width=4)
    d.line([(cx + 48*ss, roof_base + 4*ss), (cx, roof_tip)], fill=OL, width=4)
    d.arc([cx - 48*ss, roof_base - 8*ss, cx + 48*ss, roof_base + 14*ss], 0, 180, fill=OL, width=4)

    # Crystal spire finial
    d.line([(cx, roof_tip), (cx, roof_tip - 24*ss)], fill=(180, 218, 244, 255), width=int(4*ss))
    d.polygon([(cx - 5*ss, roof_tip - 18*ss), (cx, roof_tip - 35*ss), (cx + 5*ss, roof_tip - 18*ss), (cx, roof_tip - 8*ss)], fill=CRYSTAL, outline=OL, width=3)

    # Cyan frost lantern glow on lower wall
    lx, ly = cx - 22*ss, by - 46*ss
    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(gl).ellipse([lx - 14*ss, ly - 14*ss, lx + 14*ss, ly + 14*ss], fill=(110, 224, 255, 110))
    cv.alpha_composite(gl.filter(ImageFilter.GaussianBlur(8)))
    d.rectangle([lx - 4*ss, ly - 6*ss, lx + 4*ss, ly + 6*ss], fill=CRYSTAL, outline=OL, width=3)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=13, strength=2.6)


# ==============================================================================
# 2. BRUTALIST CITY — Monumental Raw Concrete Walls + Monolithic Bastion Pylons
# ==============================================================================
def build_brutal_wall(direction="sw", beacon=False, size=(120, 184)):
    OL      = (44, 48, 54, 255)
    CONC_T  = (184, 188, 192, 255)
    CONC_L  = (154, 158, 164, 255)
    CONC_R  = (118, 122, 128, 255)
    CONC_D  = (82, 86, 92, 255)
    SEAM    = (74, 78, 84, 190)
    AMBER   = (244, 174, 62, 255)
    AMBER_H = (255, 222, 128, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 98 * ss
    th_y = 11 * ss

    if direction == "sw":
        bl, br = (mx - dx, my - dy), (mx + dx, my + dy)
        c_face = CONC_L
    else:
        bl, br = (mx - dx, my + dy), (mx + dx, my - dy)
        c_face = CONC_R

    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)
    tl_b, tr_b = (tl[0], tl[1] - th_y), (tr[0], tr[1] - th_y)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Heavy flat cantilevered concrete top slab + monumental wall face
    d.polygon([tl_b, tr_b, tr, tl], fill=CONC_T, outline=OL, width=4)
    d.polygon([tl, tr, br, bl], fill=c_face, outline=OL, width=4)

    # Stepped brutalist concrete plinth base (matching brutal_gate.png!)
    d.polygon([pt(0, 0.82), pt(1, 0.82), br, bl], fill=CONC_D, outline=OL, width=3)
    d.line([pt(0, 0.88), pt(1, 0.88)], fill=OL, width=2)
    d.line([pt(0, 0.82), pt(1, 0.82)], fill=CONC_T, width=3)

    # Horizontal board-formed concrete pouring seams + tie-rod holes
    for r in range(1, 6):
        v = r * 0.82 / 6.0
        d.line([pt(0, v), pt(1, v)], fill=SEAM, width=2)
        for u in (0.16, 0.50, 0.84):
            p = pt(u, v - 0.06)
            d.ellipse([p[0] - 1.6*ss, p[1] - 1.6*ss, p[0] + 1.6*ss, p[1] + 1.6*ss], fill=CONC_D)

    # Bold recessed concrete cornice beam near top (no medieval merlons — pure Brutalism!)
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.14), pt(0, 0.14)], fill=CONC_T if direction == "sw" else CONC_L, outline=OL, width=3)
    d.polygon([pt(0, 0.14), pt(1, 0.14), pt(1, 0.21), pt(0, 0.21)], fill=CONC_D, outline=OL, width=2)
    # Vertical concrete buttress ribs
    for u0 in (0.04, 0.90):
        d.polygon([pt(u0, 0.21), pt(u0 + 0.06, 0.21), pt(u0 + 0.06, 0.82), pt(u0, 0.82)], fill=CONC_D if direction == "se" else CONC_R, outline=OL, width=2)

    if beacon:
        # Recessed glowing amber sodium-vapor brutalist observation bays (matching brutal_gate.png!)
        for u0, u1 in ((0.18, 0.44), (0.56, 0.82)):
            poly = [pt(u0, 0.34), pt(u1, 0.34), pt(u1, 0.48), pt(u0, 0.48)]
            d.polygon(poly, fill=AMBER, outline=OL, width=3)
            d.polygon([pt(u0+0.03, 0.36), pt(u1-0.03, 0.36), pt(u1-0.03, 0.42), pt(u0+0.03, 0.42)], fill=AMBER_H)
    else:
        # Deep concrete horizontal shadow embrasure
        d.polygon([pt(0.22, 0.36), pt(0.78, 0.36), pt(0.78, 0.46), pt(0.22, 0.46)], fill=(52, 56, 62, 255), outline=OL, width=3)

    d.line([bl, br], fill=OL, width=5)
    d.line([tl, bl], fill=OL, width=4)
    d.line([tr, br], fill=OL, width=4)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=21 if direction == "sw" else 22, strength=5.0)


def build_brutal_tower(size=(144, 316)):
    OL      = (44, 48, 54, 255)
    CONC_T  = (188, 192, 196, 255)
    CONC_L  = (156, 160, 166, 255)
    CONC_R  = (114, 118, 124, 255)
    CONC_D  = (78, 82, 88, 255)
    AMBER   = (244, 174, 62, 255)
    AMBER_H = (255, 224, 134, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * (1.0 - 0.10)

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([(cx, by + 22*ss), (cx + 50*ss, by), (cx, by - 22*ss), (cx - 50*ss, by)], fill=(24, 26, 30, 96))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(9)))

    def draw_iso_box(bcy, rx, ry, h, top_c, left_c, right_c, bands=0):
        # Bottom diamond (bcy = front corner y? Use center of diamond = bcy)
        bot_l = (cx - rx, bcy)
        bot_f = (cx, bcy + ry)
        bot_r = (cx + rx, bcy)
        top_l = (bot_l[0], bot_l[1] - h)
        top_f = (bot_f[0], bot_f[1] - h)
        top_r = (bot_r[0], bot_r[1] - h)
        top_b = (cx, bcy - ry - h)
        d.polygon([top_b, top_r, top_f, top_l], fill=top_c, outline=OL, width=4)
        d.polygon([top_l, top_f, bot_f, bot_l], fill=left_c, outline=OL, width=4)
        d.polygon([top_f, top_r, bot_r, bot_f], fill=right_c, outline=OL, width=4)
        for k in range(1, bands):
            t = k / float(bands)
            yy = h * t
            d.line([(top_l[0], top_l[1] + yy), (top_f[0], top_f[1] + yy)], fill=(70, 74, 80, 175), width=2)
            d.line([(top_f[0], top_f[1] + yy), (top_r[0], top_r[1] + yy)], fill=(58, 62, 68, 175), width=2)
        return (top_l, top_f, top_r, top_b)

    # 1. Stepped heavy brutalist plinth
    draw_iso_box(by, 44*ss, 22*ss, 26*ss, CONC_T, CONC_L, CONC_R, bands=3)
    # 2. Main monolithic shaft
    tl, tf, tr, tb = draw_iso_box(by - 26*ss, 35*ss, 17.5*ss, 118*ss, CONC_T, CONC_L, CONC_R, bands=7)
    # Vertical amber slit beacons on shaft
    for side in (-1, 1):
        u0, u1 = 0.35, 0.65
        if side == -1:
            p0 = (tl[0] + (tf[0]-tl[0])*u0, tl[1] + (tf[1]-tl[1])*u0 + 24*ss)
            p1 = (tl[0] + (tf[0]-tl[0])*u1, tl[1] + (tf[1]-tl[1])*u1 + 24*ss)
        else:
            p0 = (tf[0] + (tr[0]-tf[0])*u0, tf[1] + (tr[1]-tf[1])*u0 + 24*ss)
            p1 = (tf[0] + (tr[0]-tf[0])*u1, tf[1] + (tr[1]-tf[1])*u1 + 24*ss)
        d.polygon([p0, p1, (p1[0], p1[1] + 22*ss), (p0[0], p0[1] + 22*ss)], fill=AMBER, outline=OL, width=3)
        d.polygon([(p0[0], p0[1]+3*ss), (p1[0], p1[1]+3*ss), (p1[0], p1[1]+10*ss), (p0[0], p0[1]+10*ss)], fill=AMBER_H)

    # 3. Overhanging cantilevered Brutalist observation crown!
    ctl, ctf, ctr, ctb = draw_iso_box(by - 144*ss, 44*ss, 22*ss, 44*ss, CONC_T, CONC_L, CONC_R, bands=3)
    # Wrap-around glowing amber observation ribbon windows
    for u0, u1 in ((0.14, 0.44), (0.56, 0.86)):
        p0 = (ctl[0] + (ctf[0]-ctl[0])*u0, ctl[1] + (ctf[1]-ctl[1])*u0 + 13*ss)
        p1 = (ctl[0] + (ctf[0]-ctl[0])*u1, ctl[1] + (ctf[1]-ctl[1])*u1 + 13*ss)
        d.polygon([p0, p1, (p1[0], p1[1]+14*ss), (p0[0], p0[1]+14*ss)], fill=AMBER, outline=OL, width=3)
        q0 = (ctf[0] + (ctr[0]-ctf[0])*u0, ctf[1] + (ctr[1]-ctf[1])*u0 + 13*ss)
        q1 = (ctf[0] + (ctr[0]-ctf[0])*u1, ctf[1] + (ctr[1]-ctf[1])*u1 + 13*ss)
        d.polygon([q0, q1, (q1[0], q1[1]+14*ss), (q0[0], q0[1]+14*ss)], fill=(214, 146, 48, 255), outline=OL, width=3)

    # 4. Upper concrete roof cap + twin steel antennas
    rtl, rtf, rtr, rtb = draw_iso_box(by - 188*ss, 30*ss, 15*ss, 18*ss, CONC_T, CONC_L, CONC_D, bands=2)
    ant_y = by - 206*ss
    d.line([(cx - 10*ss, ant_y), (cx - 10*ss, ant_y - 42*ss)], fill=OL, width=int(3.5*ss))
    d.line([(cx + 12*ss, ant_y + 4*ss), (cx + 12*ss, ant_y - 28*ss)], fill=OL, width=int(3.0*ss))
    d.ellipse([cx - 13*ss, ant_y - 45*ss, cx - 7*ss, ant_y - 39*ss], fill=AMBER_H, outline=OL, width=2)

    return add_grain(cv.resize(size, Image.LANCZOS), seed=23, strength=4.6)


# ==============================================================================
# 3. VẠN XUÂN THÀNH — Ancient Vietnamese Imperial Terracotta Brick Citadel Walls
# ==============================================================================
def build_vanxuan_wall(direction="sw", banner=False, size=(120, 184)):
    OL       = (56, 36, 28, 255)
    CREAM_T  = (232, 218, 190, 255)
    BRICK_L  = (196, 128, 90, 255)
    BRICK_R  = (158, 96, 66, 255)
    BRICK_D  = (118, 68, 48, 255)
    MORTAR   = (88, 56, 42, 175)
    RED_B    = (198, 44, 42, 255)
    RED_D    = (146, 28, 30, 255)
    GOLD     = (238, 192, 66, 255)
    GOLD_HI  = (255, 232, 134, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 92 * ss
    th_y = 9 * ss

    if direction == "sw":
        bl, br = (mx - dx, my - dy), (mx + dx, my + dy)
        c_face = BRICK_L
    else:
        bl, br = (mx - dx, my + dy), (mx + dx, my - dy)
        c_face = BRICK_R

    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)
    tl_b, tr_b = (tl[0], tl[1] - th_y), (tr[0], tr[1] - th_y)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    d.polygon([tl_b, tr_b, tr, tl], fill=CREAM_T, outline=OL, width=4)
    d.polygon([tl, tr, br, bl], fill=c_face, outline=OL, width=4)

    # Laterite dark stone base skirt
    d.polygon([pt(0, 0.80), pt(1, 0.80), br, bl], fill=BRICK_D, outline=OL, width=3)
    d.line([pt(0, 0.80), pt(1, 0.80)], fill=CREAM_T, width=3)

    # Ancient terracotta brick courses (warm moss & weathered brick tones)
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    rng = random.Random(401 if direction == "sw" else 402)
    rows = 8
    for r in range(1, rows):
        v = r * 0.80 / rows
        d.line([pt(0, v), pt(1, v)], fill=MORTAR, width=2)
        for c in range(6):
            u = (c + (0.5 if r % 2 else 0.0) + rng.uniform(-0.03, 0.03)) / 6.0
            if 0.04 < u < 0.96:
                va = (r - 1) * 0.80 / rows
                if rng.random() < 0.5:
                    u2 = min(0.98, u + 0.14)
                    shade = (226, 162, 114, 52) if rng.random() < 0.5 else (98, 52, 36, 48)
                    od.polygon([pt(u, va), pt(u2, va), pt(u2, v), pt(u, v)], fill=shade)
                d.line([pt(u, va), pt(u, v)], fill=MORTAR, width=2)
    cv.alpha_composite(ov)

    # Cream lime-plaster imperial frieze band under crenellations
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.13), pt(0, 0.13)], fill=CREAM_T if direction == "sw" else (206, 190, 162, 255), outline=OL, width=3)

    # Traditional Vietnamese brick crenellations (lỗ châu mai — 3 wide merlons with cream coping)
    mh = 16 * ss
    for i in range(3):
        u0 = 0.05 + i * 0.33
        u1 = u0 + 0.23
        m_bl, m_br = pt(u0, 0.0), pt(u1, 0.0)
        m_tl, m_tr = (m_bl[0], m_bl[1] - mh), (m_br[0], m_br[1] - mh)
        d.polygon([(m_tl[0], m_tl[1] - 4*ss), (m_tr[0], m_tr[1] - 4*ss), m_tr, m_tl], fill=CREAM_T, outline=OL, width=3)
        d.polygon([m_tl, m_tr, m_br, m_bl], fill=c_face, outline=OL, width=3)

    if banner:
        # Festive Vietnamese Tết crimson & gold silk banner!
        bu0, bu1, bv0, bv1 = 0.34, 0.66, 0.22, 0.72
        d.line([pt(bu0 - 0.05, bv0), pt(bu1 + 0.05, bv0)], fill=GOLD, width=int(3.8*ss))
        d.polygon([pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(0.50, bv1 - 0.10), pt(bu0, bv1)], fill=RED_B, outline=OL, width=3)
        d.polygon([pt(bu0+0.04, bv0+0.04), pt(bu1-0.04, bv0+0.04), pt(bu1-0.04, bv1-0.06), pt(0.50, bv1-0.14), pt(bu0+0.04, bv1-0.06)], fill=RED_D, outline=GOLD, width=2)
        cp = pt(0.50, 0.43)
        d.polygon([(cp[0], cp[1]-7*ss), (cp[0]+5.5*ss, cp[1]), (cp[0], cp[1]+7*ss), (cp[0]-5.5*ss, cp[1])], fill=GOLD_HI, outline=OL, width=2)
    else:
        sp = pt(0.50, 0.44)
        d.rounded_rectangle([sp[0] - 3*ss, sp[1] - 10*ss, sp[0] + 3*ss, sp[1] + 10*ss], radius=3*ss, fill=OL)

    d.line([bl, br], fill=OL, width=5)
    d.line([tl, bl], fill=OL, width=4)
    d.line([tr, br], fill=OL, width=4)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=31 if direction == "sw" else 32, strength=4.2)


def build_vanxuan_tower(size=(152, 316)):
    """Ancient Vietnamese Vọng Lâu watchtower: battered brick bastion + curved terracotta tiled pavilion roof!"""
    OL       = (56, 36, 28, 255)
    CREAM_T  = (232, 218, 190, 255)
    BRICK_L  = (196, 128, 90, 255)
    BRICK_R  = (158, 96, 66, 255)
    BRICK_D  = (118, 68, 48, 255)
    ROOF_L   = (176, 62, 48, 255)
    ROOF_R   = (134, 42, 34, 255)
    WOOD_R   = (154, 38, 34, 255)
    GOLD     = (238, 192, 66, 255)
    GOLD_HI  = (255, 232, 134, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * (1.0 - 0.10)

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([(cx, by + 22*ss), (cx + 52*ss, by), (cx, by - 22*ss), (cx - 52*ss, by)], fill=(36, 24, 18, 92))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(9)))

    def draw_iso_box(bcy, rx, ry, h, top_c, left_c, right_c, bands=0):
        bl, bf, br_ = (cx - rx, bcy), (cx, bcy + ry), (cx + rx, bcy)
        tl, tf, tr_, tb = (bl[0], bl[1] - h), (bf[0], bf[1] - h), (br_[0], br_[1] - h), (cx, bcy - ry - h)
        d.polygon([tb, tr_, tf, tl], fill=top_c, outline=OL, width=4)
        d.polygon([tl, tf, bf, bl], fill=left_c, outline=OL, width=4)
        d.polygon([tf, tr_, br_, bf], fill=right_c, outline=OL, width=4)
        for k in range(1, bands):
            yy = h * (k / float(bands))
            d.line([(tl[0], tl[1] + yy), (tf[0], tf[1] + yy)], fill=(96, 56, 38, 165), width=2)
            d.line([(tf[0], tf[1] + yy), (tr_[0], tr_[1] + yy)], fill=(78, 44, 30, 165), width=2)
        return (tl, tf, tr_, tb)

    # 1. Battered terracotta brick bastion base
    draw_iso_box(by, 46*ss, 23*ss, 22*ss, CREAM_T, BRICK_R, BRICK_D, bands=2)
    draw_iso_box(by - 22*ss, 40*ss, 20*ss, 88*ss, CREAM_T, BRICK_L, BRICK_R, bands=6)
    # Parapet rim with cream coping
    draw_iso_box(by - 110*ss, 43*ss, 21.5*ss, 14*ss, CREAM_T, CREAM_T, (200, 184, 156, 255), bands=1)

    # 2. Crimson lacquered timber pavilion chamber (Vọng Lâu)
    ptl, ptf, ptr, ptb = draw_iso_box(by - 124*ss, 30*ss, 15*ss, 42*ss, WOOD_R, (176, 48, 42, 255), (132, 32, 30, 255), bands=0)
    # Warm golden glowing paper lattice windows
    for side in (-1, 1):
        if side == -1:
            p0 = (ptl[0] + (ptf[0]-ptl[0])*0.25, ptl[1] + (ptf[1]-ptl[1])*0.25 + 10*ss)
            p1 = (ptl[0] + (ptf[0]-ptl[0])*0.75, ptl[1] + (ptf[1]-ptl[1])*0.75 + 10*ss)
        else:
            p0 = (ptf[0] + (ptr[0]-ptf[0])*0.25, ptf[1] + (ptr[1]-ptf[1])*0.25 + 10*ss)
            p1 = (ptf[0] + (ptr[0]-ptf[0])*0.75, ptf[1] + (ptr[1]-ptf[1])*0.75 + 10*ss)
        d.polygon([p0, p1, (p1[0], p1[1]+20*ss), (p0[0], p0[1]+20*ss)], fill=GOLD_HI, outline=OL, width=3)

    # 3. Two-tier curved-eave Vietnamese terracotta tiled roof!
    def draw_curved_roof(ry_base, half_w, half_d, roof_h, ridge_w):
        # Sweeping upturned eave corners
        eave_l = (cx - half_w, ry_base - 4*ss)
        eave_f = (cx, ry_base + half_d)
        eave_r = (cx + half_w, ry_base - 4*ss)
        peak_l = (cx - ridge_w, ry_base - roof_h)
        peak_r = (cx + ridge_w, ry_base - roof_h)
        # Left sunlit roof slope + right shaded slope
        d.polygon([eave_l, peak_l, peak_r, eave_f], fill=ROOF_L, outline=OL, width=4)
        d.polygon([eave_f, peak_r, eave_r], fill=ROOF_R, outline=OL, width=4)
        # Tile rib lines
        for k in range(1, 6):
            t = k / 6.0
            ax = eave_l[0] + (eave_f[0] - eave_l[0]) * t
            ay = eave_l[1] + (eave_f[1] - eave_l[1]) * t
            bx = peak_l[0] + (peak_r[0] - peak_l[0]) * t
            by_ = peak_l[1] + (peak_r[1] - peak_l[1]) * t
            d.line([(ax, ay), (bx, by_)], fill=(116, 36, 28, 175), width=2)
        # Golden ridge beam & upturned finials
        d.line([peak_l, peak_r], fill=GOLD, width=int(4.5*ss))
        d.ellipse([peak_l[0]-4*ss, peak_l[1]-6*ss, peak_l[0]+4*ss, peak_l[1]+2*ss], fill=GOLD_HI, outline=OL, width=2)
        d.ellipse([peak_r[0]-4*ss, peak_r[1]-6*ss, peak_r[0]+4*ss, peak_r[1]+2*ss], fill=GOLD_HI, outline=OL, width=2)

    draw_curved_roof(by - 166*ss, 54*ss, 24*ss, 36*ss, 16*ss)
    draw_iso_box(by - 196*ss, 22*ss, 11*ss, 20*ss, WOOD_R, (176, 48, 42, 255), (132, 32, 30, 255), bands=0)
    draw_curved_roof(by - 216*ss, 42*ss, 18*ss, 34*ss, 10*ss)

    # Golden finial & red hanging Tet lantern
    d.polygon([(cx - 4*ss, by - 252*ss), (cx, by - 268*ss), (cx + 4*ss, by - 252*ss)], fill=GOLD_HI, outline=OL, width=2)
    lx, ly = cx - 22*ss, by - 58*ss
    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(gl).ellipse([lx - 14*ss, ly - 14*ss, lx + 14*ss, ly + 14*ss], fill=(255, 168, 62, 105))
    cv.alpha_composite(gl.filter(ImageFilter.GaussianBlur(8)))
    d.ellipse([lx - 5.5*ss, ly - 7*ss, lx + 5.5*ss, ly + 7*ss], fill=(238, 54, 42, 255), outline=GOLD, width=3)

    return add_grain(cv.resize(size, Image.LANCZOS), seed=33, strength=3.4)


# ==============================================================================
# 4. ANCIENT CHINA — Vermilion Imperial Walls + Golden-Roofed Corner Watchtower
# ==============================================================================
def build_china_wall(direction="sw", banner=False, size=(120, 184)):
    OL       = (54, 34, 30, 255)
    GOLD_T   = (232, 182, 74, 255)
    GOLD_HI  = (252, 222, 122, 255)
    RED_L    = (188, 66, 56, 255)
    RED_R    = (148, 48, 42, 255)
    GRAN_L   = (216, 212, 202, 255)
    GRAN_R   = (174, 170, 160, 255)
    TEAL     = (52, 128, 124, 255)
    BAN_R    = (196, 36, 36, 255)
    BAN_D    = (140, 22, 24, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 94 * ss
    th_y = 10 * ss

    if direction == "sw":
        bl, br = (mx - dx, my - dy), (mx + dx, my + dy)
        c_face, c_base = RED_L, GRAN_L
    else:
        bl, br = (mx - dx, my + dy), (mx + dx, my - dy)
        c_face, c_base = RED_R, GRAN_R

    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)
    tl_b, tr_b = (tl[0], tl[1] - th_y), (tr[0], tr[1] - th_y)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Golden glazed-tile coping top + imperial vermilion stucco wall
    d.polygon([tl_b, tr_b, tr, tl], fill=GOLD_T, outline=OL, width=4)
    d.polygon([tl, tr, br, bl], fill=c_face, outline=OL, width=4)

    # Carved pale-granite stone plinth base (matching china_palace.png!)
    d.polygon([pt(0, 0.72), pt(1, 0.72), br, bl], fill=c_base, outline=OL, width=3)
    d.line([pt(0, 0.72), pt(1, 0.72)], fill=(240, 236, 226, 255), width=3)
    d.line([pt(0, 0.86), pt(1, 0.86)], fill=(120, 116, 108, 175), width=2)
    for u in (0.20, 0.45, 0.70, 0.90):
        d.line([pt(u, 0.72), pt(u, 1.0)], fill=(112, 108, 100, 165), width=2)

    # Teal-green & gold dougong imperial frieze right beneath golden coping
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.09), pt(0, 0.09)], fill=GOLD_T, outline=OL, width=3)
    d.polygon([pt(0, 0.09), pt(1, 0.09), pt(1, 0.17), pt(0, 0.17)], fill=TEAL, outline=OL, width=2)
    for i in range(6):
        u = 0.08 + i * 0.165
        d.line([pt(u, 0.09), pt(u, 0.17)], fill=GOLD_HI, width=int(2.5*ss))

    # Golden glazed-tile pitched parapet battlements (3 imperial merlons)
    mh = 16 * ss
    for i in range(3):
        u0 = 0.05 + i * 0.33
        u1 = u0 + 0.22
        m_bl, m_br = pt(u0, 0.0), pt(u1, 0.0)
        m_tl, m_tr = (m_bl[0], m_bl[1] - mh), (m_br[0], m_br[1] - mh)
        d.polygon([(m_tl[0], m_tl[1] - 5*ss), (m_tr[0], m_tr[1] - 5*ss), m_tr, m_tl], fill=GOLD_HI, outline=OL, width=3)
        d.polygon([m_tl, m_tr, m_br, m_bl], fill=c_face, outline=OL, width=3)

    if banner:
        bu0, bu1, bv0, bv1 = 0.34, 0.66, 0.22, 0.66
        d.line([pt(bu0 - 0.05, bv0), pt(bu1 + 0.05, bv0)], fill=GOLD_HI, width=int(3.8*ss))
        d.polygon([pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(0.50, bv1 - 0.09), pt(bu0, bv1)], fill=BAN_R, outline=OL, width=3)
        d.polygon([pt(bu0+0.04, bv0+0.04), pt(bu1-0.04, bv0+0.04), pt(bu1-0.04, bv1-0.06), pt(0.50, bv1-0.13), pt(bu0+0.04, bv1-0.06)], fill=BAN_D, outline=GOLD_T, width=2)
        cp = pt(0.50, 0.41)
        d.polygon([(cp[0], cp[1]-7*ss), (cp[0]+5.5*ss, cp[1]), (cp[0], cp[1]+7*ss), (cp[0]-5.5*ss, cp[1])], fill=GOLD_HI, outline=OL, width=2)
    else:
        # Subtle recessed vermilion panel frame
        d.polygon([pt(0.18, 0.26), pt(0.82, 0.26), pt(0.82, 0.62), pt(0.18, 0.62)], outline=(112, 34, 30, 150), width=3)

    d.line([bl, br], fill=OL, width=5)
    d.line([tl, bl], fill=OL, width=4)
    d.line([tr, br], fill=OL, width=4)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=41 if direction == "sw" else 42, strength=3.4)


def build_china_tower(size=(156, 316)):
    """Imperial Chinese Corner Watchtower (Giác Lâu): granite/vermilion bastion + 2-tier Golden Glazed-Tile Pagoda Roof!"""
    OL       = (54, 34, 30, 255)
    GRAN_T   = (232, 228, 218, 255)
    GRAN_L   = (212, 208, 198, 255)
    GRAN_R   = (168, 164, 154, 255)
    RED_L    = (188, 64, 54, 255)
    RED_R    = (146, 46, 40, 255)
    TEAL     = (52, 128, 124, 255)
    GOLD_L   = (236, 184, 70, 255)
    GOLD_R   = (192, 142, 46, 255)
    GOLD_HI  = (255, 228, 126, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * (1.0 - 0.10)

    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([(cx, by + 22*ss), (cx + 52*ss, by), (cx, by - 22*ss), (cx - 52*ss, by)], fill=(36, 26, 20, 92))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(9)))

    def draw_iso_box(bcy, rx, ry, h, top_c, left_c, right_c, bands=0):
        bl, bf, br_ = (cx - rx, bcy), (cx, bcy + ry), (cx + rx, bcy)
        tl, tf, tr_, tb = (bl[0], bl[1] - h), (bf[0], bf[1] - h), (br_[0], br_[1] - h), (cx, bcy - ry - h)
        d.polygon([tb, tr_, tf, tl], fill=top_c, outline=OL, width=4)
        d.polygon([tl, tf, bf, bl], fill=left_c, outline=OL, width=4)
        d.polygon([tf, tr_, br_, bf], fill=right_c, outline=OL, width=4)
        for k in range(1, bands):
            yy = h * (k / float(bands))
            d.line([(tl[0], tl[1] + yy), (tf[0], tf[1] + yy)], fill=(104, 96, 88, 150), width=2)
            d.line([(tf[0], tf[1] + yy), (tr_[0], tr_[1] + yy)], fill=(86, 80, 72, 150), width=2)
        return (tl, tf, tr_, tb)

    # 1. White-granite imperial terrace plinth + vermilion fortress bastion
    draw_iso_box(by, 46*ss, 23*ss, 30*ss, GRAN_T, GRAN_L, GRAN_R, bands=3)
    draw_iso_box(by - 30*ss, 40*ss, 20*ss, 78*ss, GRAN_T, RED_L, RED_R, bands=4)
    # Carved white-marble railing collar
    draw_iso_box(by - 108*ss, 43*ss, 21.5*ss, 12*ss, GRAN_T, GRAN_T, GRAN_R, bands=1)

    # 2. Crimson imperial upper pavilion with teal dougong eaves
    ptl, ptf, ptr, ptb = draw_iso_box(by - 120*ss, 31*ss, 15.5*ss, 42*ss, TEAL, RED_L, RED_R, bands=0)
    for side in (-1, 1):
        if side == -1:
            p0 = (ptl[0] + (ptf[0]-ptl[0])*0.22, ptl[1] + (ptf[1]-ptl[1])*0.22 + 12*ss)
            p1 = (ptl[0] + (ptf[0]-ptl[0])*0.78, ptl[1] + (ptf[1]-ptl[1])*0.78 + 12*ss)
        else:
            p0 = (ptf[0] + (ptr[0]-ptf[0])*0.22, ptf[1] + (ptr[1]-ptf[1])*0.22 + 12*ss)
            p1 = (ptf[0] + (ptr[0]-ptf[0])*0.78, ptf[1] + (ptr[1]-ptf[1])*0.78 + 12*ss)
        d.polygon([p0, p1, (p1[0], p1[1]+18*ss), (p0[0], p0[1]+18*ss)], fill=GOLD_HI, outline=OL, width=3)
    # Teal dougong strip
    d.line([ptl, ptf, ptr], fill=TEAL, width=int(5*ss))

    # 3. Two-tier upturned Golden Glazed-Tile Pagoda Roof (matching china_palace.png!)
    def draw_golden_roof(ry_base, half_w, half_d, roof_h, ridge_w):
        eave_l = (cx - half_w, ry_base - 6*ss)
        eave_f = (cx, ry_base + half_d)
        eave_r = (cx + half_w, ry_base - 6*ss)
        peak_l = (cx - ridge_w, ry_base - roof_h)
        peak_r = (cx + ridge_w, ry_base - roof_h)
        d.polygon([eave_l, peak_l, peak_r, eave_f], fill=GOLD_L, outline=OL, width=4)
        d.polygon([eave_f, peak_r, eave_r], fill=GOLD_R, outline=OL, width=4)
        for k in range(1, 7):
            t = k / 7.0
            ax = eave_l[0] + (eave_f[0] - eave_l[0]) * t
            ay = eave_l[1] + (eave_f[1] - eave_l[1]) * t
            bx = peak_l[0] + (peak_r[0] - peak_l[0]) * t
            by_ = peak_l[1] + (peak_r[1] - peak_l[1]) * t
            d.line([(ax, ay), (bx, by_)], fill=(154, 108, 28, 175), width=2)
        d.line([peak_l, peak_r], fill=GOLD_HI, width=int(5*ss))
        # Upturned dragon-ridge horn finials
        d.polygon([(peak_l[0]-5*ss, peak_l[1]-8*ss), (peak_l[0]+3*ss, peak_l[1]), (peak_l[0]-3*ss, peak_l[1]+3*ss)], fill=GOLD_HI, outline=OL, width=2)
        d.polygon([(peak_r[0]+5*ss, peak_r[1]-8*ss), (peak_r[0]-3*ss, peak_r[1]), (peak_r[0]+3*ss, peak_r[1]+3*ss)], fill=GOLD_HI, outline=OL, width=2)

    draw_golden_roof(by - 162*ss, 56*ss, 24*ss, 36*ss, 16*ss)
    draw_iso_box(by - 192*ss, 22*ss, 11*ss, 22*ss, TEAL, RED_L, RED_R, bands=0)
    draw_golden_roof(by - 214*ss, 44*ss, 19*ss, 36*ss, 10*ss)

    # Golden spire jewel + crimson silk palace lantern
    d.polygon([(cx - 4*ss, by - 252*ss), (cx, by - 270*ss), (cx + 4*ss, by - 252*ss)], fill=GOLD_HI, outline=OL, width=2)
    lx, ly = cx - 22*ss, by - 58*ss
    gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(gl).ellipse([lx - 14*ss, ly - 14*ss, lx + 14*ss, ly + 14*ss], fill=(255, 112, 72, 100))
    cv.alpha_composite(gl.filter(ImageFilter.GaussianBlur(8)))
    d.ellipse([lx - 5.5*ss, ly - 7*ss, lx + 5.5*ss, ly + 7*ss], fill=(230, 42, 38, 255), outline=GOLD_HI, width=3)

    return add_grain(cv.resize(size, Image.LANCZOS), seed=43, strength=3.0)


def main():
    sets = [
        ("FantasiaIceCity", "ice_wall", [
            ("sw",        build_ice_wall("sw", False), 0.5, 0.14),
            ("se",        build_ice_wall("se", False), 0.5, 0.14),
            ("banner_sw", build_ice_wall("sw", True),  0.5, 0.14),
            ("banner_se", build_ice_wall("se", True),  0.5, 0.14),
            ("tower",     build_ice_tower(),           0.5, 0.10),
        ], (160, 186, 212, 255)),
        ("FantasiaBrutalCity", "brutal_wall", [
            ("sw",        build_brutal_wall("sw", False), 0.5, 0.14),
            ("se",        build_brutal_wall("se", False), 0.5, 0.14),
            ("banner_sw", build_brutal_wall("sw", True),  0.5, 0.14),
            ("banner_se", build_brutal_wall("se", True),  0.5, 0.14),
            ("tower",     build_brutal_tower(),           0.5, 0.10),
        ], (96, 100, 106, 255)),
        ("FantasiaVanXuan", "vx_wall", [
            ("sw",        build_vanxuan_wall("sw", False), 0.5, 0.14),
            ("se",        build_vanxuan_wall("se", False), 0.5, 0.14),
            ("banner_sw", build_vanxuan_wall("sw", True),  0.5, 0.14),
            ("banner_se", build_vanxuan_wall("se", True),  0.5, 0.14),
            ("tower",     build_vanxuan_tower(),           0.5, 0.10),
        ], (102, 134, 82, 255)),
        ("FantasiaChina", "china_wall", [
            ("sw",        build_china_wall("sw", False), 0.5, 0.14),
            ("se",        build_china_wall("se", False), 0.5, 0.14),
            ("banner_sw", build_china_wall("sw", True),  0.5, 0.14),
            ("banner_se", build_china_wall("se", True),  0.5, 0.14),
            ("tower",     build_china_tower(),           0.5, 0.10),
        ], (94, 126, 84, 255)),
    ]

    # Save all 20 PNGs + .meta files & render contact sheet + 2x2 corner seam check!
    cs_w, cs_h = 900, 340 * 4
    contact = Image.new("RGBA", (cs_w, cs_h), (48, 54, 64, 255))
    cdr = ImageDraw.Draw(contact)

    mw, mh = 560, 380
    corners = Image.new("RGBA", (mw * 2, mh * 2), (48, 54, 64, 255))

    for idx, (folder, prefix, specs, bg_col) in enumerate(sets):
        out_dir = os.path.join(ROOT, "Assets", "Resources", folder)
        os.makedirs(out_dir, exist_ok=True)
        ws = {}
        x = 20
        y_base = idx * 340 + 320
        cdr.text((12, idx * 340 + 8), f"{folder} ({prefix}_*)", fill=(255, 240, 120, 255))
        for tag, im, px, py in specs:
            fname = f"{prefix}_{tag}.png"
            p = os.path.join(out_dir, fname)
            im.save(p, optimize=True)
            write_sprite_meta(p, 100.0, px, py)
            ws[tag] = (im, px, py)
            contact.alpha_composite(im, (x, y_base - im.height))
            cdr.text((x, y_base + 2), tag, fill=(220, 232, 248, 255))
            x += im.width + 24

        # Render exact corner seam test (North corner + 3 SE segments + 3 SW segments + 3 towers)
        tile = Image.new("RGBA", (mw, mh), bg_col)
        ox, oy = mw * 0.5, 92
        def g2p(gx, gy): return (ox + (gx - gy) * 47.0, oy + (gx + gy) * 23.5)
        def paste_g(tag, gx, gy):
            im, px, py = ws[tag]
            px_, py_ = g2p(gx, gy)
            tile.alpha_composite(im, (int(round(px_ - px * im.width)), int(round(py_ - (1 - py) * im.height))))
        # Sort by depth (-y on screen -> gy + gx increasing!)
        items = []
        items.append((0.0, "tower", 0.0, 0.0))
        for gy in (1.0, 3.0, 5.0):
            items.append((gy, "banner_se" if gy == 3.0 else "se", 0.0, gy))
        for gx in (1.0, 3.0, 5.0):
            items.append((gx, "banner_sw" if gx == 3.0 else "sw", gx, 0.0))
        items.append((6.0, "tower", 0.0, 6.0))
        items.append((6.0, "tower", 6.0, 0.0))
        items.sort(key=lambda t: t[0])
        for _, tag, gx, gy in items:
            paste_g(tag, gx, gy)
        ImageDraw.Draw(tile).text((10, 8), f"{folder} — Corner & Seam Check", fill=(255, 245, 140, 255))
        r, c = divmod(idx, 2)
        corners.alpha_composite(tile, (c * mw, r * mh))

    contact.convert("RGB").save(os.path.join(SCRATCH, "fantasia_4city_walls_sprites.png"))
    corners.convert("RGB").save(os.path.join(SCRATCH, "fantasia_4city_walls_corners.png"))
    print("Generated 20 wall/tower PNGs + 20 .meta files for all 4 Fantasia cities!")


if __name__ == "__main__":
    main()
