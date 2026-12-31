#!/usr/bin/env python3
"""
Generates matching 2:1 isometric exterior city wall & watchtower sprites for:
  1. Amazon Sun Temple Fortress (SE-facing along gy):
       Assets/Resources/FantasiaAmazon/amazon_wall_se.png
       Assets/Resources/FantasiaAmazon/amazon_wall_banner_se.png
       Assets/Resources/FantasiaAmazon/amazon_wall_tower.png
  2. Centaur Village Timber-Stone Fortress (SW-facing along gx):
       Assets/Resources/FantasiaCentaur/centaur_wall_sw.png
       Assets/Resources/FantasiaCentaur/centaur_wall_banner_sw.png
       Assets/Resources/FantasiaCentaur/centaur_wall_tower.png

Exact 2:1 isometric tile math matching FantasiaGrandPlainsMap25D (tileStepX=0.94, tileStepY=0.47, PPU=100):
  - 2 tiles along gx = (+94, -47) px -> SW-facing (slope '\\', left-high to right-low)
  - 2 tiles along gy = (-94, -47) px -> SE-facing (slope '/', left-low to right-high)
"""
import hashlib
import os
import random
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def make_guid(key: str) -> str:
    return hashlib.md5(key.encode("utf-8")).hexdigest()


def write_folder_meta(folder_path: str):
    meta_path = folder_path.rstrip("/\\") + ".meta"
    if os.path.exists(meta_path):
        return
    rel = os.path.relpath(folder_path, ROOT).replace("\\", "/")
    guid = make_guid("folder:" + rel)
    txt = f"""fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    with open(meta_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(txt)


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
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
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
    edges: 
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
    with open(png_path + ".meta", "w", encoding="utf-8", newline="\n") as f:
        f.write(meta)


def add_grain(img: Image.Image, seed: int = 1, strength: float = 3.8):
    px = img.load()
    w, h = img.size
    rng = random.Random(seed)
    amp = int(round(strength * 1.4))
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 20:
                n = rng.randint(-amp, amp)
                px[x, y] = (
                    max(0, min(255, r + n)),
                    max(0, min(255, g + n)),
                    max(0, min(255, b + n)),
                    a,
                )
    return img


# ==============================================================================
# 1. AMAZON FORTRESS — Mossy Maya/Aztec Limestone + Jade Frieze + Hanging Vines
# ==============================================================================
def build_amazon_wall(banner: bool = False, size=(120, 184)):
    OL = (44, 42, 34, 255)
    STONE_T = (206, 198, 166, 255)
    STONE_L = (182, 174, 140, 255)
    STONE_R = (146, 140, 110, 255)
    STONE_D = (104, 100, 76, 255)
    MORTAR = (76, 74, 58, 175)
    JADE_L = (76, 164, 134, 255)
    JADE_D = (44, 112, 92, 255)
    GOLD = (224, 188, 92, 255)
    MOSS = (84, 128, 56, 255)
    MOSS_HI = (118, 162, 74, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 94 * ss
    th_y = 9 * ss

    # SE-facing wall (runs along gy -> left-low to right-high '/')
    bl, br = (mx - dx, my + dy), (mx + dx, my - dy)
    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)
    tl_b, tr_b = (tl[0], tl[1] - th_y), (tr[0], tr[1] - th_y)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Top stone walkway + limestone curtain body + darker plinth
    d.polygon([tl_b, tr_b, tr, tl], fill=STONE_T, outline=OL, width=4)
    d.polygon([tl, tr, br, bl], fill=STONE_R, outline=OL, width=4)
    d.polygon([pt(0, 0.82), pt(1, 0.82), br, bl], fill=STONE_D, outline=OL, width=3)
    d.line([pt(0, 0.82), pt(1, 0.82)], fill=STONE_L, width=3)

    # Weathered ashlar limestone blocks
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    rng = random.Random(702 if banner else 701)
    rows = 7
    for r in range(1, rows):
        v = r * 0.82 / rows
        d.line([pt(0, v), pt(1, v)], fill=MORTAR, width=3)
        for c in range(5):
            u = (c + (0.5 if r % 2 else 0.0) + rng.uniform(-0.04, 0.04)) / 5.0
            if 0.04 < u < 0.96:
                va = (r - 1) * 0.82 / rows
                if rng.random() < 0.55:
                    u2 = min(0.98, u + 0.17)
                    shade = (212, 204, 168, 52) if rng.random() < 0.5 else (82, 80, 58, 50)
                    od.polygon([pt(u, va), pt(u2, va), pt(u2, v), pt(u, v)], fill=shade)
                d.line([pt(u, va), pt(u, v)], fill=MORTAR, width=3)
    cv.alpha_composite(ov)

    # Signature turquoise jade Mayan frieze band matching amazon_gate.png!
    d.polygon([pt(0, 0.10), pt(1, 0.10), pt(1, 0.25), pt(0, 0.25)], fill=JADE_D, outline=OL, width=3)
    for i in range(6):
        u0 = i / 6.0 + 0.02
        u1 = u0 + 0.12
        d.polygon([pt(u0, 0.13), pt(u1, 0.13), pt(u1, 0.22), pt(u0, 0.22)], fill=JADE_L, outline=JADE_D, width=2)
        d.polygon([pt(u0 + 0.03, 0.16), pt(u1 - 0.03, 0.16), pt(u1 - 0.03, 0.19), pt(u0 + 0.03, 0.19)], fill=JADE_D)

    # Upper cornice lip
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.10), pt(0, 0.10)], fill=STONE_T, outline=OL, width=3)

    # 3 mossy stepped Mayan merlons
    mh = 18 * ss
    for i in range(3):
        u0 = 0.05 + i * 0.33
        u1 = u0 + 0.22
        m_bl, m_br = pt(u0, 0.0), pt(u1, 0.0)
        m_tl, m_tr = (m_bl[0], m_bl[1] - mh), (m_br[0], m_br[1] - mh)
        m_tl_b, m_tr_b = (m_tl[0], m_tl[1] - th_y * 0.5), (m_tr[0], m_tr[1] - th_y * 0.5)
        d.polygon([m_tl_b, m_tr_b, m_tr, m_tl], fill=STONE_T, outline=OL, width=3)
        d.polygon([m_tl, m_tr, m_br, m_bl], fill=STONE_L, outline=OL, width=3)
        if i in (0, 2):
            # Soft moss cap on alternating merlons
            d.polygon([m_tl_b, pt(u0 + 0.09, -0.22), pt(u0 + 0.10, -0.10), m_tl], fill=MOSS_HI, outline=OL, width=2)

    # Center carved recess or glowing Sun-God jade crest banner
    if not banner:
        p0, p1, p2, p3 = pt(0.45, 0.36), pt(0.55, 0.36), pt(0.55, 0.62), pt(0.45, 0.62)
        d.polygon([p0, p1, p2, p3], fill=(56, 56, 44, 255), outline=OL, width=3)
    else:
        bu0, bu1, bv0, bv1 = 0.30, 0.70, 0.31, 0.74
        d.polygon([pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(bu0, bv1)], fill=JADE_D, outline=OL, width=4)
        d.polygon([pt(bu0 + 0.05, bv0 + 0.05), pt(bu1 - 0.05, bv0 + 0.05), pt(bu1 - 0.05, bv1 - 0.05), pt(bu0 + 0.05, bv1 - 0.05)], fill=JADE_L, outline=GOLD, width=3)
        cp = pt(0.50, 0.525)
        r_out = 9.5 * ss
        r_in = 5.5 * ss
        d.ellipse([cp[0] - r_out, cp[1] - r_out, cp[0] + r_out, cp[1] + r_out], fill=GOLD, outline=OL, width=3)
        d.ellipse([cp[0] - r_in, cp[1] - r_in, cp[0] + r_in, cp[1] + r_in], fill=(88, 224, 178, 255), outline=JADE_D, width=2)

    # Organic hanging jungle vines & moss clumps
    for vx_u, vlen in [(0.16, 0.34), (0.82, 0.28), (0.28 if banner else 0.64, 0.20)]:
        vp0 = pt(vx_u, 0.06)
        for seg in range(5):
            va = 0.06 + seg * (vlen / 5.0)
            vb = va + (vlen / 5.0)
            wig = rng.uniform(-0.02, 0.02)
            pa, pb = pt(vx_u + wig, va), pt(vx_u - wig, vb)
            d.line([pa, pb], fill=MOSS if seg % 2 else MOSS_HI, width=int(2.4 * ss))
            d.ellipse([pb[0] - 2.6*ss, pb[1] - 1.8*ss, pb[0] + 2.6*ss, pb[1] + 1.8*ss], fill=MOSS_HI if seg < 2 else MOSS, outline=OL, width=1)
        _ = vp0

    # Soft translucent moss tufts along plinth
    for mu in (0.14, 0.44, 0.78):
        mp = pt(mu, 0.91)
        d.ellipse([mp[0] - 5.5*ss, mp[1] - 2.6*ss, mp[0] + 5.5*ss, mp[1] + 2.6*ss], fill=MOSS, outline=OL, width=1)
        d.ellipse([mp[0] - 3.5*ss, mp[1] - 3.6*ss, mp[0] + 2.5*ss, mp[1] + 1.0*ss], fill=MOSS_HI)

    d.line([bl, br], fill=OL, width=5)
    d.line([tl, bl], fill=OL, width=4)
    d.line([tr, br], fill=OL, width=4)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=72 if banner else 71, strength=3.6)


def build_amazon_tower(size=(144, 316)):
    OL = (44, 42, 34, 255)
    STONE_T = (206, 198, 166, 255)
    STONE_L = (182, 174, 140, 255)
    STONE_R = (144, 138, 108, 255)
    STONE_D = (104, 100, 76, 255)
    JADE_L = (76, 164, 134, 255)
    JADE_D = (44, 112, 92, 255)
    GOLD = (224, 188, 92, 255)
    MOSS = (84, 128, 56, 255)
    MOSS_HI = (118, 162, 74, 255)
    FIRE = (255, 190, 68, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    cx = W * 0.5
    base_y = H * (1.0 - 0.10)
    hw = 38 * ss
    hd = 19 * ss

    # Ground shadow
    d.ellipse([cx - hw * 1.15, base_y - hd * 0.6, cx + hw * 1.15, base_y + hd * 1.1], fill=(24, 32, 20, 88))

    # Stepped Mayan square stone base
    def iso_box(y_bot, h_px, rx, ry, col_l, col_r, col_t):
        yt = y_bot - h_px
        pl = [(cx - rx, y_bot), (cx, y_bot + ry), (cx, yt + ry), (cx - rx, yt)]
        pr = [(cx, y_bot + ry), (cx + rx, y_bot), (cx + rx, yt), (cx, yt + ry)]
        pt_top = [(cx, yt - ry), (cx + rx, yt), (cx, yt + ry), (cx - rx, yt)]
        d.polygon(pl, fill=col_l, outline=OL, width=4)
        d.polygon(pr, fill=col_r, outline=OL, width=4)
        d.polygon(pt_top, fill=col_t, outline=OL, width=4)
        return yt

    y1 = iso_box(base_y + hd * 0.4, 28 * ss, hw, hd, STONE_L, STONE_R, STONE_T)
    y2 = iso_box(y1 + hd * 0.1, 134 * ss, hw * 0.88, hd * 0.88, STONE_L, STONE_R, STONE_T)
    # Jade decorative frieze collar near crown
    iso_box(y2 + 34 * ss, 18 * ss, hw * 0.92, hd * 0.92, JADE_L, JADE_D, STONE_T)
    y3 = iso_box(y2 + hd * 0.1, 22 * ss, hw * 0.98, hd * 0.98, STONE_L, STONE_R, STONE_T)
    # Top ziggurat parapet rim (clean stepped isometric crown)
    y3_rim = iso_box(y3 + 2 * ss, 14 * ss, hw * 0.98, hd * 0.98, STONE_L, STONE_R, STONE_T)
    # 4 corner merlon blocks cleanly aligned to isometric corners
    for mx_off, my_off in [(-hw * 0.76, 0), (hw * 0.76, 0), (0, -hd * 0.76), (0, hd * 0.76)]:
        m_y = y3_rim + my_off
        rx_m, ry_m = 9.5 * ss, 4.8 * ss
        d.polygon([(cx + mx_off - rx_m, m_y), (cx + mx_off, m_y + ry_m), (cx + mx_off, m_y + ry_m - 12*ss), (cx + mx_off - rx_m, m_y - 12*ss)], fill=STONE_L, outline=OL, width=2)
        d.polygon([(cx + mx_off, m_y + ry_m), (cx + mx_off + rx_m, m_y), (cx + mx_off + rx_m, m_y - 12*ss), (cx + mx_off, m_y + ry_m - 12*ss)], fill=STONE_R, outline=OL, width=2)
        d.polygon([(cx + mx_off, m_y - 12*ss - ry_m), (cx + mx_off + rx_m, m_y - 12*ss), (cx + mx_off, m_y - 12*ss + ry_m), (cx + mx_off - rx_m, m_y - 12*ss)], fill=STONE_T, outline=OL, width=2)
    # Stepped temple cap
    y4 = iso_box(y3_rim - 8 * ss, 24 * ss, hw * 0.54, hd * 0.54, STONE_L, STONE_R, STONE_T)
    # Softly glowing emerald-gold sun brazier atop watchtower
    glow_top = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gt = ImageDraw.Draw(glow_top)
    for gr, ga in [(26*ss, 28), (18*ss, 50), (12*ss, 80)]:
        gt.ellipse([cx - gr, y4 - 14*ss - gr * 0.85, cx + gr, y4 - 14*ss + gr * 0.85], fill=(255, 198, 76, ga))
    cv.alpha_composite(glow_top)
    d = ImageDraw.Draw(cv)
    d.ellipse([cx - 11*ss, y4 - 14*ss, cx + 11*ss, y4 + 4*ss], fill=GOLD, outline=OL, width=3)
    d.ellipse([cx - 6.5*ss, y4 - 22*ss, cx + 6.5*ss, y4 - 3*ss], fill=FIRE, outline=(224, 108, 28, 255), width=2)

    # Slit watch windows
    d.rounded_rectangle([cx - hw * 0.56, y1 - 88 * ss, cx - hw * 0.32, y1 - 56 * ss], radius=3*ss, fill=(38, 36, 30, 255), outline=OL, width=2)
    d.rounded_rectangle([cx + hw * 0.28, y1 - 88 * ss, cx + hw * 0.52, y1 - 56 * ss], radius=3*ss, fill=(38, 36, 30, 255), outline=OL, width=2)

    # Subtle stone masonry lines across the tower shaft
    for k in range(1, 5):
        yy = y1 - k * 25 * ss
        d.line([cx - hw * 0.88, yy, cx, yy + hd * 0.88], fill=(76, 74, 58, 120), width=2)
        d.line([cx, yy + hd * 0.88, cx + hw * 0.88, yy], fill=(76, 74, 58, 120), width=2)

    # Fine tapering hanging moss & vine strands
    for xoff, ytop, ylen in [(-hw * 0.72, y2 + 12*ss, 48*ss), (hw * 0.62, y2 + 16*ss, 42*ss)]:
        for k in range(6):
            yy = ytop + k * (ylen / 6.0)
            wx = 1.8 * ss * (1 if k % 2 == 0 else -1)
            lr = (4.2 - k * 0.35) * ss
            d.ellipse([cx + xoff + wx - lr, yy - lr * 0.65, cx + xoff + wx + lr, yy + lr * 0.65], fill=MOSS_HI if k % 2 == 0 else MOSS, outline=OL, width=1)

    # Warm glowing wall torch sconce (alpha-composited radial glow!)
    tx, ty = cx - hw * 0.44, y1 - 36 * ss
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for gr, ga in [(22*ss, 26), (15*ss, 48), (10*ss, 78)]:
        gd.ellipse([tx - gr, ty - gr, tx + gr, ty + gr], fill=(255, 198, 76, ga))
    cv.alpha_composite(glow)
    d = ImageDraw.Draw(cv)
    d.ellipse([tx - 5.5*ss, ty - 7.5*ss, tx + 5.5*ss, ty + 4*ss], fill=FIRE, outline=OL, width=2)

    return add_grain(cv.resize(size, Image.LANCZOS), seed=73, strength=3.6)


# ==============================================================================
# 2. CENTAUR VILLAGE — Stone Plinth + Sharpened Oak Timber Wall + Tribal Banner
# ==============================================================================
def build_centaur_wall(banner: bool = False, size=(120, 184)):
    OL = (48, 34, 24, 255)
    STONE_L = (196, 182, 152, 255)
    STONE_R = (160, 146, 118, 255)
    WOOD_T = (182, 134, 82, 255)
    WOOD_L = (146, 98, 54, 255)
    WOOD_D = (106, 68, 36, 255)
    ROPE = (206, 174, 112, 255)
    BAN_RED = (188, 74, 52, 255)
    BAN_TEAL = (74, 158, 148, 255)
    GOLD = (232, 192, 96, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 88 * ss

    # SW-facing wall (runs along gx -> left-high to right-low '\')
    bl, br = (mx - dx, my - dy), (mx + dx, my + dy)
    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Sturdy carved sandstone plinth matching centaur_gate_ne.png!
    d.polygon([pt(0, 0.72), pt(1, 0.72), br, bl], fill=STONE_L, outline=OL, width=4)
    d.polygon([pt(0, 0.88), pt(1, 0.88), br, bl], fill=STONE_R, outline=OL, width=3)
    for c in range(5):
        u = (c + 0.5) / 5.0
        d.line([pt(u, 0.72), pt(u, 0.88)], fill=OL, width=2)
    d.line([pt(0, 0.72), pt(1, 0.72)], fill=(224, 212, 182, 255), width=3)

    # Row of 7 tall sharpened oak palisade logs rising from the stone plinth
    num_logs = 7
    rng = random.Random(802 if banner else 801)
    for i in range(num_logs):
        u0 = i / num_logs
        u1 = (i + 1) / num_logs
        um = (u0 + u1) * 0.5
        log_h_lift = rng.uniform(0.06, 0.16)
        p_bl, p_br = pt(u0, 0.72), pt(u1, 0.72)
        p_tl, p_tr = pt(u0, 0.04 - log_h_lift * 0.4), pt(u1, 0.04 - log_h_lift * 0.4)
        tip = pt(um, -0.18 - log_h_lift)
        fill_c = WOOD_L if i % 2 == 0 else WOOD_D
        d.polygon([p_tl, tip, p_tr, p_br, p_bl], fill=fill_c, outline=OL, width=3)
        # Highlight bevel on log left side
        d.polygon([pt(u0 + 0.015, 0.04), pt(u0 + 0.045, 0.04), pt(u0 + 0.045, 0.71), pt(u0 + 0.015, 0.71)], fill=WOOD_T)
        # Conical tip highlight
        d.polygon([p_tl, tip, pt(um, 0.02)], fill=WOOD_T, outline=OL, width=2)

    # Twin horizontal heavy lash-beams with golden rope X-bindings
    for bv in (0.24, 0.54):
        d.polygon([pt(0, bv - 0.04), pt(1, bv - 0.04), pt(1, bv + 0.04), pt(0, bv + 0.04)], fill=WOOD_D, outline=OL, width=3)
        d.line([pt(0, bv - 0.03), pt(1, bv - 0.03)], fill=WOOD_T, width=3)
        for i in range(1, num_logs):
            u = i / num_logs
            d.line([pt(u - 0.025, bv - 0.055), pt(u + 0.025, bv + 0.055)], fill=ROPE, width=4)
            d.line([pt(u + 0.025, bv - 0.055), pt(u - 0.025, bv + 0.055)], fill=ROPE, width=4)

    # Optional woven tribal banner matching centaur_gate_ne.png!
    if banner:
        bu0, bu1, bv0, bv1 = 0.33, 0.67, 0.22, 0.72
        d.line([pt(bu0 - 0.04, bv0), pt(bu1 + 0.04, bv0)], fill=GOLD, width=int(3.2 * ss))
        d.polygon([pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(0.50, bv1 + 0.08), pt(bu0, bv1)], fill=BAN_RED, outline=OL, width=3)
        d.polygon([pt(bu0 + 0.04, bv0 + 0.06), pt(bu1 - 0.04, bv0 + 0.06), pt(bu1 - 0.04, bv1 - 0.05), pt(0.50, bv1 + 0.01), pt(bu0 + 0.04, bv1 - 0.05)], fill=BAN_TEAL, outline=GOLD, width=2)
        cp = pt(0.50, 0.44)
        d.polygon([(cp[0], cp[1] - 7*ss), (cp[0] + 6*ss, cp[1]), (cp[0], cp[1] + 7*ss), (cp[0] - 6*ss, cp[1])], fill=GOLD, outline=OL, width=2)

    d.line([bl, br], fill=OL, width=5)
    return add_grain(cv.resize(size, Image.LANCZOS), seed=82 if banner else 81, strength=3.5)


def build_centaur_tower(size=(144, 316)):
    OL = (48, 34, 24, 255)
    STONE_L = (196, 182, 152, 255)
    STONE_R = (158, 144, 116, 255)
    STONE_T = (220, 206, 174, 255)
    WOOD_L = (152, 102, 56, 255)
    WOOD_D = (108, 70, 38, 255)
    WOOD_T = (186, 138, 86, 255)
    THATCH_L = (218, 184, 104, 255)
    THATCH_D = (174, 138, 68, 255)
    BAN_RED = (188, 74, 52, 255)
    LANTERN = (255, 208, 92, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    cx = W * 0.5
    base_y = H * (1.0 - 0.10)
    hw = 38 * ss
    hd = 19 * ss

    # Ground shadow
    d.ellipse([cx - hw * 1.15, base_y - hd * 0.6, cx + hw * 1.15, base_y + hd * 1.1], fill=(28, 22, 14, 88))

    def iso_box(y_bot, h_px, rx, ry, col_l, col_r, col_t):
        yt = y_bot - h_px
        pl = [(cx - rx, y_bot), (cx, y_bot + ry), (cx, yt + ry), (cx - rx, yt)]
        pr = [(cx, y_bot + ry), (cx + rx, y_bot), (cx + rx, yt), (cx, yt + ry)]
        pt_top = [(cx, yt - ry), (cx + rx, yt), (cx, yt + ry), (cx - rx, yt)]
        d.polygon(pl, fill=col_l, outline=OL, width=4)
        d.polygon(pr, fill=col_r, outline=OL, width=4)
        d.polygon(pt_top, fill=col_t, outline=OL, width=4)
        return yt

    # Carved sandstone foundation matching centaur_gate_ne.png
    y1 = iso_box(base_y + hd * 0.4, 52 * ss, hw, hd, STONE_L, STONE_R, STONE_T)
    # Timber tower shaft
    y2 = iso_box(y1 + hd * 0.1, 88 * ss, hw * 0.80, hd * 0.80, WOOD_L, WOOD_D, WOOD_T)
    # Elevated wooden lookout deck + railings
    y3 = iso_box(y2 + 6 * ss, 14 * ss, hw * 0.98, hd * 0.98, WOOD_L, WOOD_D, WOOD_T)
    for px_off in (-hw * 0.82, 0, hw * 0.82):
        d.rectangle([cx + px_off - 4.5*ss, y3 - 44*ss, cx + px_off + 4.5*ss, y3 + 6*ss], fill=WOOD_L, outline=OL, width=3)
    d.line([cx - hw * 0.82, y3 - 22*ss, cx + hw * 0.82, y3 - 22*ss], fill=WOOD_T, width=int(4*ss))

    # Peaked golden thatched straw roof
    ry_base = y3 - 40 * ss
    ry_peak = ry_base - 64 * ss
    d.polygon([(cx, ry_peak), (cx - hw * 1.18, ry_base + 12*ss), (cx, ry_base + hd * 1.45)], fill=THATCH_L, outline=OL, width=4)
    d.polygon([(cx, ry_peak), (cx, ry_base + hd * 1.45), (cx + hw * 1.18, ry_base + 12*ss)], fill=THATCH_D, outline=OL, width=4)
    for k in range(1, 4):
        frac = k / 4.0
        d.line([cx, ry_peak, cx - hw * 1.12 * frac, ry_base + 12*ss + (hd * 1.45 - 12*ss) * (1 - frac)], fill=OL, width=2)
        d.line([cx, ry_peak, cx + hw * 1.12 * frac, ry_base + 12*ss + (hd * 1.45 - 12*ss) * (1 - frac)], fill=OL, width=2)

    # Vertical timber plank grain & horizontal banding on tower shaft
    for k in range(1, 3):
        frac = k / 3.0
        d.line([cx - hw * 0.80 * frac, y1 + hd * 0.80 * (1 - frac), cx - hw * 0.80 * frac, y2 + hd * 0.80 * (1 - frac)], fill=OL, width=2)
        d.line([cx + hw * 0.80 * frac, y1 + hd * 0.80 * (1 - frac), cx + hw * 0.80 * frac, y2 + hd * 0.80 * (1 - frac)], fill=OL, width=2)
    for k in (0.35, 0.70):
        yy = y1 - (y1 - y2) * k
        d.line([cx - hw * 0.80, yy, cx, yy + hd * 0.80], fill=WOOD_T, width=int(2.4*ss))
        d.line([cx, yy + hd * 0.80, cx + hw * 0.80, yy], fill=WOOD_T, width=int(2.4*ss))

    # Tribal red banner (left face) & softly glowing hanging lantern (right face)
    bx, by = cx - hw * 0.42, y1 - 62 * ss
    d.polygon([(bx - 8.5*ss, by), (bx + 8.5*ss, by + 4*ss), (bx + 8.5*ss, by + 34*ss), (bx, by + 41*ss), (bx - 8.5*ss, by + 30*ss)], fill=BAN_RED, outline=OL, width=3)
    lx, ly = cx + hw * 0.44, y1 - 36 * ss
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for gr, ga in [(22*ss, 26), (15*ss, 48), (10*ss, 78)]:
        gd.ellipse([lx - gr, ly - gr, lx + gr, ly + gr], fill=(255, 204, 82, ga))
    cv.alpha_composite(glow)
    d = ImageDraw.Draw(cv)
    d.rounded_rectangle([lx - 5*ss, ly - 7*ss, lx + 5*ss, ly + 6*ss], radius=2*ss, fill=LANTERN, outline=OL, width=2)

    return add_grain(cv.resize(size, Image.LANCZOS), seed=83, strength=3.4)


def main():
    amz_dir = os.path.join(ROOT, "Assets", "Resources", "FantasiaAmazon")
    os.makedirs(amz_dir, exist_ok=True)
    write_folder_meta(amz_dir)

    p1 = os.path.join(amz_dir, "amazon_wall_se.png")
    build_amazon_wall(banner=False).save(p1)
    write_sprite_meta(p1, 100.0, 0.5, 0.14)

    p2 = os.path.join(amz_dir, "amazon_wall_banner_se.png")
    build_amazon_wall(banner=True).save(p2)
    write_sprite_meta(p2, 100.0, 0.5, 0.14)

    p3 = os.path.join(amz_dir, "amazon_wall_tower.png")
    build_amazon_tower().save(p3)
    write_sprite_meta(p3, 100.0, 0.5, 0.10)

    cen_dir = os.path.join(ROOT, "Assets", "Resources", "FantasiaCentaur")
    os.makedirs(cen_dir, exist_ok=True)

    p4 = os.path.join(cen_dir, "centaur_wall_sw.png")
    build_centaur_wall(banner=False).save(p4)
    write_sprite_meta(p4, 100.0, 0.5, 0.14)

    p5 = os.path.join(cen_dir, "centaur_wall_banner_sw.png")
    build_centaur_wall(banner=True).save(p5)
    write_sprite_meta(p5, 100.0, 0.5, 0.14)

    p6 = os.path.join(cen_dir, "centaur_wall_tower.png")
    build_centaur_tower().save(p6)
    write_sprite_meta(p6, 100.0, 0.5, 0.10)

    print("Generated 6 wall/tower sprites + .meta files for Amazon & Centaur Village!")


if __name__ == "__main__":
    main()
