#!/usr/bin/env python3
"""
Upgrades Vạn Xuân Thành's sprite suite into one cohesive, natural 2.5D isometric
Ancient Vietnamese visual style matching vn_village_gate_00 / vn_village_inn_00:
  1. Assets/Resources/FantasiaVanXuan/vx_wall_{sw,se,banner_sw,banner_se}.png
     - Rich weathered mossy terracotta brick & stone plinth walls (exact 2:1 94x47 seam)
  2. Assets/Resources/FantasiaVanXuan/vx_wall_tower.png
     - Proportioned curved-tile Vọng Lâu watchtower matching Vietnamese roof craft
  3. Assets/Resources/FantasiaVanXuan/vx_bridge_{se,sw}.png
     - Exact 2:1 isometric crimson wooden arched bridges (zero angle skew!)
  4. Assets/Resources/FantasiaVanXuan/vx_{house_sw,pavilion_sw,gate_sw,stall_se,palace_se}.png
     - Light-consistent mirrored variants + golden-ridge Imperial Hall centerpiece
  5. Cleans harsh opaque grey ground smudges under vx_tree_{dao_bich,dao_phai,mai_vang}.png
     into soft transparent shadows while keeping roots, petals & blossoms untouched.
"""
import hashlib
import math
import os
import random
import re
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = "/home/pc/My project"
RES_VX = os.path.join(ROOT, "Assets/Resources/FantasiaVanXuan")
SPR_VX = os.path.join(ROOT, "Assets/Sprites/FantasiaVanXuan")
SPR_FOR = os.path.join(ROOT, "Assets/Sprites/FantasiaForest")
os.makedirs(RES_VX, exist_ok=True)


def make_guid(key: str) -> str:
    return hashlib.md5(key.encode("utf-8")).hexdigest()


def read_existing_guid(meta_path: str):
    if not os.path.exists(meta_path):
        return None
    with open(meta_path, "r", encoding="utf-8", errors="ignore") as f:
        m = re.search(r"^guid:\s*([0-9a-f]{32})", f.read(), re.M)
    return m.group(1) if m else None


def write_sprite_meta(png_path: str, ppu: float = 100.0, piv_x: float = 0.5, piv_y: float = 0.14, max_size: int = 512):
    meta_path = png_path + ".meta"
    rel = os.path.relpath(png_path, ROOT).replace("\\", "/")
    guid = read_existing_guid(meta_path) or make_guid("sprite:" + rel)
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
  maxTextureSize: {max_size}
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
    maxTextureSize: {max_size}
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
    with open(meta_path, "w", encoding="utf-8") as f:
        f.write(meta)


def painterly_finish(img: Image.Image, seed: int = 1, grain: float = 3.2):
    """Adds subtle organic warm brushwork texture matching vn_village_* hand-painted sprites."""
    arr = np.array(img, dtype=np.float32)
    mask = arr[:, :, 3] > 24
    rng = np.random.default_rng(seed)
    h, w = arr.shape[:2]
    # Soft multi-scale paper/brush variation (no harsh digital static)
    coarse = Image.fromarray(np.clip(128 + rng.normal(0, 26, (max(4, h // 3), max(4, w // 3))), 0, 255).astype(np.uint8), "L")
    coarse = np.array(coarse.resize((w, h), Image.BILINEAR), dtype=np.float32) - 128.0
    fine = rng.normal(0.0, grain * 0.65, size=(h, w))
    delta = coarse * (grain / 24.0) + fine
    for c, mul in enumerate((1.05, 0.98, 0.90)):
        arr[:, :, c] = np.where(mask, np.clip(arr[:, :, c] + delta * mul, 0, 255), arr[:, :, c])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


# ==============================================================================
# 1. WEATHERED VIETNAMESE TERRACOTTA BRICK CITADEL WALLS (matches vn_village_gate_00)
# ==============================================================================
def build_vanxuan_wall(direction="sw", banner=False, size=(120, 184)):
    OL        = (66, 46, 36, 255)
    OL_SOFT   = (92, 66, 52, 235)
    STONE_T   = (224, 210, 184, 255)
    STONE_L   = (194, 178, 150, 255)
    STONE_D   = (146, 132, 108, 255)
    PLASTER_L = (212, 172, 132, 255)
    PLASTER_R = (182, 142, 108, 255)
    BRICK_1   = (188, 104, 72, 255)
    BRICK_2   = (166, 86, 58, 255)
    BRICK_3   = (144, 72, 50, 255)
    BRICK_HI  = (212, 130, 92, 255)
    MORTAR    = (114, 78, 58, 195)
    MOSS_1    = (118, 132, 66, 165)
    MOSS_2    = (88, 106, 52, 150)
    TILE_L    = (194, 88, 54, 255)
    TILE_D    = (146, 62, 40, 255)
    RED_B     = (196, 48, 42, 255)
    RED_D     = (142, 30, 28, 255)
    GOLD      = (238, 194, 78, 255)
    GOLD_HI   = (252, 230, 142, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    # Exact 2:1 isometric tile seam matching tileStepX=0.94, tileStepY=0.47
    mx, my = W * 0.5, H * (1.0 - 0.14)
    dx, dy = 47.5 * ss, 23.75 * ss
    wh = 84 * ss
    cap_d = 10 * ss  # Wall top walkway depth

    if direction == "sw":
        bl, br = (mx - dx, my - dy), (mx + dx, my + dy)
        c_plaster = PLASTER_L
        shade_mul = 1.0
        seed = 411 + (10 if banner else 0)
    else:
        bl, br = (mx - dx, my + dy), (mx + dx, my - dy)
        c_plaster = PLASTER_R
        shade_mul = 0.86
        seed = 421 + (10 if banner else 0)

    def tint(c, m):
        return (int(min(255, c[0] * m)), int(min(255, c[1] * m)), int(min(255, c[2] * m)), c[3])

    tl, tr = (bl[0], bl[1] - wh), (br[0], br[1] - wh)
    tl_b, tr_b = (tl[0], tl[1] - cap_d), (tr[0], tr[1] - cap_d)

    def pt(u, v):
        return (tl[0] + (tr[0] - tl[0]) * u, tl[1] + (tr[1] - tl[1]) * u + wh * v)

    # Subtle ground contact shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    sd.polygon([
        (bl[0], bl[1] + 5 * ss), (br[0], br[1] + 5 * ss),
        (br[0], br[1] - 3 * ss), (bl[0], bl[1] - 3 * ss)
    ], fill=(42, 32, 22, 65))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5)))

    # Stone parapet top walkway
    d.polygon([tl_b, tr_b, tr, tl], fill=STONE_T, outline=OL, width=3)

    # Main wall body (warm ochre plaster + exposed weathered terracotta brickwork like vn_village_gate_00)
    d.polygon([tl, tr, br, bl], fill=c_plaster, outline=OL, width=4)

    # Weathered terracotta brick courses across wall face (matching vn_village_gate_00 aesthetic!)
    rng = random.Random(seed)
    brick_ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bd = ImageDraw.Draw(brick_ov)
    rows = 9
    for r in range(rows):
        va = 0.14 + (r / rows) * 0.66
        vb = 0.14 + ((r + 1) / rows) * 0.66
        cols = 6
        offset = 0.5 if (r % 2 == 1) else 0.0
        for c in range(-1, cols + 1):
            u0 = max(0.01, (c + offset) / cols)
            u1 = min(0.99, (c + offset + 0.94) / cols)
            if u1 - u0 < 0.04:
                continue
            # Mix exposed brick with aged ochre plaster patches (just like vn_village_gate_00!)
            roll = rng.random()
            if roll < 0.66:
                bc = rng.choice([BRICK_1, BRICK_2, BRICK_3, BRICK_HI])
                bc = tint(bc, shade_mul)
                bd.polygon([pt(u0, va + 0.008), pt(u1, va + 0.008), pt(u1, vb - 0.006), pt(u0, vb - 0.006)],
                           fill=bc, outline=MORTAR, width=2)
                # Top-left warm edge highlight on each brick
                bd.line([pt(u0 + 0.01, va + 0.014), pt(u1 - 0.01, va + 0.014)],
                        fill=tint((236, 174, 126, 120), shade_mul), width=2)
            elif roll < 0.86:
                # Subtle plastered stone mortar line
                bd.line([pt(u0, vb), pt(u1, vb)], fill=(142, 108, 82, 110), width=2)

    # Organic green-olive moss patches near bottom & upper joints (matching vn_village_gate_00!)
    for _ in range(11):
        mu = rng.uniform(0.06, 0.94)
        mv = rng.choice([rng.uniform(0.68, 0.84), rng.uniform(0.14, 0.24)])
        rx = rng.uniform(0.025, 0.065)
        ry = rng.uniform(0.022, 0.055)
        mc = MOSS_1 if rng.random() < 0.55 else MOSS_2
        p0, p1, p2, p3 = pt(mu - rx, mv - ry), pt(mu + rx, mv - ry), pt(mu + rx, mv + ry), pt(mu - rx, mv + ry)
        bd.polygon([p0, p1, p2, p3], fill=mc)

    cv.alpha_composite(brick_ov)

    # Hewn stone foundation plinth (matching vn_village_gate_00 stone steps/plinth!)
    d.polygon([pt(0, 0.80), pt(1, 0.80), br, bl], fill=tint(STONE_L, shade_mul), outline=OL, width=3)
    d.line([pt(0, 0.80), pt(1, 0.80)], fill=STONE_T, width=4)
    for k in range(1, 4):
        uk = k / 4.0 + rng.uniform(-0.03, 0.03)
        d.line([pt(uk, 0.80), pt(uk, 0.99)], fill=OL_SOFT, width=2)
    # Bottom weathered base shadow gradient
    d.polygon([pt(0, 0.91), pt(1, 0.91), br, bl], fill=tint(STONE_D, shade_mul))

    # Molded stone cornice molding & terracotta tile lip under merlons
    d.polygon([pt(0, 0.0), pt(1, 0.0), pt(1, 0.13), pt(0, 0.13)], fill=tint(STONE_L, shade_mul), outline=OL, width=3)
    d.line([pt(0, 0.04), pt(1, 0.04)], fill=STONE_T, width=3)

    # 3 Traditional Vietnamese terracotta-capped brick merlons (lỗ châu mai)
    mh = 15 * ss
    for i in range(3):
        u0 = 0.05 + i * 0.33
        u1 = u0 + 0.23
        m_bl, m_br = pt(u0, 0.0), pt(u1, 0.0)
        m_tl, m_tr = (m_bl[0], m_bl[1] - mh), (m_br[0], m_br[1] - mh)
        # Sloped clay tile cap on each merlon!
        d.polygon([(m_tl[0], m_tl[1] - 5 * ss), (m_tr[0], m_tr[1] - 5 * ss), m_tr, m_tl],
                  fill=tint(TILE_L, shade_mul), outline=OL, width=3)
        d.polygon([m_tl, m_tr, m_br, m_bl], fill=tint(BRICK_1, shade_mul), outline=OL, width=3)
        # Horizontal brick line on merlon
        d.line([(m_tl[0], m_tl[1] + mh * 0.5), (m_tr[0], m_tr[1] + mh * 0.5)], fill=MORTAR, width=2)

    if banner:
        # Festive Vietnamese Tết crimson & gold scroll banner (matching vn_village_gate_00 red scrolls!)
        bu0, bu1, bv0, bv1 = 0.34, 0.66, 0.21, 0.72
        # Carved timber pole with gold tips
        d.line([pt(bu0 - 0.05, bv0), pt(bu1 + 0.05, bv0)], fill=GOLD, width=int(3.6 * ss))
        d.polygon([pt(bu0, bv0), pt(bu1, bv0), pt(bu1, bv1), pt(0.50, bv1 - 0.09), pt(bu0, bv1)],
                  fill=tint(RED_B, shade_mul), outline=OL, width=3)
        d.polygon([pt(bu0 + 0.04, bv0 + 0.04), pt(bu1 - 0.04, bv0 + 0.04), pt(bu1 - 0.04, bv1 - 0.06),
                   pt(0.50, bv1 - 0.13), pt(bu0 + 0.04, bv1 - 0.06)],
                  fill=tint(RED_D, shade_mul), outline=GOLD, width=2)
        cp = pt(0.50, 0.43)
        d.polygon([(cp[0], cp[1] - 7 * ss), (cp[0] + 5.5 * ss, cp[1]),
                   (cp[0], cp[1] + 7 * ss), (cp[0] - 5.5 * ss, cp[1])],
                  fill=GOLD_HI, outline=OL, width=2)
    else:
        # Recessed dark stone embrasure slit with bevel
        sp = pt(0.50, 0.46)
        d.rounded_rectangle([sp[0] - 3.8 * ss, sp[1] - 11 * ss, sp[0] + 3.8 * ss, sp[1] + 11 * ss],
                            radius=2.5 * ss, fill=tint(STONE_D, shade_mul), outline=OL, width=2)
        d.rounded_rectangle([sp[0] - 2.2 * ss, sp[1] - 9 * ss, sp[0] + 2.2 * ss, sp[1] + 9 * ss],
                            radius=1.5 * ss, fill=(52, 34, 26, 255))

    # Soft outer edges (subtle dark-brown ink outline matching vn_village_gate_00)
    d.line([bl, br], fill=OL, width=4)
    d.line([tl, bl], fill=OL, width=3)
    d.line([tr, br], fill=OL, width=3)

    out = cv.resize(size, Image.LANCZOS)
    return painterly_finish(out, seed=seed, grain=2.8)


# ==============================================================================
# 2. AUTHENTIC CURVED-EAVE VỌNG LÂU WATCHTOWER (matches vn_village_gate_00 & inn)
# ==============================================================================
def build_vanxuan_tower(size=(176, 268)):
    """Grounded, well-proportioned Vietnamese Vọng Lâu bastion with curved terracotta tiled roofs."""
    OL       = (66, 46, 36, 255)
    STONE_T  = (224, 210, 184, 255)
    STONE_L  = (194, 178, 150, 255)
    STONE_D  = (146, 132, 108, 255)
    BRICK_L  = (194, 114, 78, 255)
    BRICK_R  = (156, 86, 58, 255)
    BRICK_HI = (214, 142, 102, 255)
    WOOD_L   = (132, 74, 48, 255)
    WOOD_D   = (92, 50, 34, 255)
    RED_D    = (166, 44, 38, 255)
    TILE_L   = (204, 102, 62, 255)
    TILE_M   = (178, 80, 48, 255)
    TILE_R   = (144, 62, 38, 255)
    MOSS     = (114, 128, 62, 155)
    GOLD     = (238, 196, 86, 255)
    GOLD_HI  = (255, 236, 154, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)
    cx, by = W * 0.5, H * (1.0 - 0.11)
    rng = random.Random(777)

    # Soft ground contact shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).polygon([
        (cx, by + 26 * ss), (cx + 58 * ss, by + 2 * ss),
        (cx, by - 24 * ss), (cx - 58 * ss, by + 2 * ss)
    ], fill=(38, 28, 18, 82))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(8)))

    def draw_iso_box(bcy, rx, ry, h, top_c, left_c, right_c, brick_rows=0):
        bl, bf, br_ = (cx - rx, bcy), (cx, bcy + ry), (cx + rx, bcy)
        tl, tf, tr_, tb = (bl[0], bl[1] - h), (bf[0], bf[1] - h), (br_[0], br_[1] - h), (cx, bcy - ry - h)
        d.polygon([tb, tr_, tf, tl], fill=top_c, outline=OL, width=3)
        d.polygon([tl, tf, bf, bl], fill=left_c, outline=OL, width=3)
        d.polygon([tf, tr_, br_, bf], fill=right_c, outline=OL, width=3)
        if brick_rows > 0:
            ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            od = ImageDraw.Draw(ov)
            for r in range(brick_rows):
                va = r / float(brick_rows)
                vb = (r + 1) / float(brick_rows)
                ya, yb = h * va, h * vb
                # Left face bricks
                for c in range(3):
                    u0 = (c + (0.35 if r % 2 else 0.0)) / 3.0
                    u1 = min(0.98, u0 + 0.30)
                    u0 = max(0.02, u0)
                    if rng.random() < 0.55:
                        p0 = (tl[0] + (tf[0] - tl[0]) * u0, tl[1] + (tf[1] - tl[1]) * u0 + ya)
                        p1 = (tl[0] + (tf[0] - tl[0]) * u1, tl[1] + (tf[1] - tl[1]) * u1 + ya)
                        p2 = (tl[0] + (tf[0] - tl[0]) * u1, tl[1] + (tf[1] - tl[1]) * u1 + yb)
                        p3 = (tl[0] + (tf[0] - tl[0]) * u0, tl[1] + (tf[1] - tl[1]) * u0 + yb)
                        od.polygon([p0, p1, p2, p3], fill=BRICK_HI if rng.random() < 0.5 else (172, 92, 62, 180))
                # Right face bricks
                for c in range(3):
                    u0 = (c + (0.35 if r % 2 else 0.0)) / 3.0
                    u1 = min(0.98, u0 + 0.30)
                    u0 = max(0.02, u0)
                    if rng.random() < 0.55:
                        p0 = (tf[0] + (tr_[0] - tf[0]) * u0, tf[1] + (tr_[1] - tf[1]) * u0 + ya)
                        p1 = (tf[0] + (tr_[0] - tf[0]) * u1, tf[1] + (tr_[1] - tf[1]) * u1 + ya)
                        p2 = (tf[0] + (tr_[0] - tf[0]) * u1, tf[1] + (tr_[1] - tf[1]) * u1 + yb)
                        p3 = (tf[0] + (tr_[0] - tf[0]) * u0, tf[1] + (tr_[1] - tf[1]) * u0 + yb)
                        od.polygon([p0, p1, p2, p3], fill=(134, 70, 48, 180) if rng.random() < 0.5 else (174, 98, 66, 160))
                od.line([(tl[0], tl[1] + yb), (tf[0], tf[1] + yb)], fill=(96, 62, 46, 165), width=2)
                od.line([(tf[0], tf[1] + yb), (tr_[0], tr_[1] + yb)], fill=(82, 50, 36, 165), width=2)
            cv.alpha_composite(ov)
        return (tl, tf, tr_, tb)

    # 1. Grounded stone foundation & battered ancient terracotta brick bastion (aligned to wall height!)
    draw_iso_box(by, 50 * ss, 25 * ss, 20 * ss, STONE_T, STONE_L, STONE_D, brick_rows=0)
    draw_iso_box(by - 20 * ss, 44 * ss, 22 * ss, 70 * ss, STONE_T, BRICK_L, BRICK_R, brick_rows=6)
    # Stone parapet coping ledge
    draw_iso_box(by - 90 * ss, 48 * ss, 24 * ss, 13 * ss, STONE_T, STONE_L, STONE_D, brick_rows=0)

    # Moss touches on stone base
    ov_m = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    omd = ImageDraw.Draw(ov_m)
    for ox, oy, rad in [(-30, -14, 7), (26, -10, 6), (-12, -26, 6), (16, -86, 5)]:
        omd.ellipse([cx + (ox - rad) * ss, by + (oy - rad * 0.5) * ss,
                     cx + (ox + rad) * ss, by + (oy + rad * 0.5) * ss], fill=MOSS)
    cv.alpha_composite(ov_m)

    # 2. Timber-pillared Vọng Lâu pavilion chamber (matching vn_village_inn_00 warm wood & red lattice!)
    ptl, ptf, ptr, ptb = draw_iso_box(by - 103 * ss, 36 * ss, 18 * ss, 42 * ss, WOOD_D, RED_D, (132, 34, 30, 255))
    # Corner dark-wood columns & warm wooden railing balustrade
    for px, py in [(ptl[0] + 2 * ss, ptl[1]), (ptf[0], ptf[1]), (ptr[0] - 2 * ss, ptr[1])]:
        d.rectangle([px - 3.5 * ss, py, px + 3.5 * ss, py + 42 * ss], fill=WOOD_L, outline=OL, width=2)
    # Glowing carved lattice windows on both visible faces
    for side in (-1, 1):
        if side == -1:
            p0 = (ptl[0] + (ptf[0] - ptl[0]) * 0.24, ptl[1] + (ptf[1] - ptl[1]) * 0.24 + 9 * ss)
            p1 = (ptl[0] + (ptf[0] - ptl[0]) * 0.76, ptl[1] + (ptf[1] - ptl[1]) * 0.76 + 9 * ss)
        else:
            p0 = (ptf[0] + (ptr[0] - ptf[0]) * 0.24, ptf[1] + (ptr[1] - ptf[1]) * 0.24 + 9 * ss)
            p1 = (ptf[0] + (ptr[0] - ptf[0]) * 0.76, ptf[1] + (ptr[1] - ptf[1]) * 0.76 + 9 * ss)
        win = [p0, p1, (p1[0], p1[1] + 20 * ss), (p0[0], p0[1] + 20 * ss)]
        d.polygon(win, fill=GOLD_HI if side == -1 else GOLD, outline=WOOD_D, width=3)
        # Window mullion crossbars
        mid_t = ((p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5)
        d.line([mid_t, (mid_t[0], mid_t[1] + 20 * ss)], fill=WOOD_D, width=2)
        d.line([(p0[0], p0[1] + 10 * ss), (p1[0], p1[1] + 10 * ss)], fill=WOOD_D, width=2)

    # 3. Sweeping Curved-Eave Vietnamese Barrel-Tile Roof (2 tiers, matching vn_village_inn_00!)
    def draw_vn_roof(ry_base, half_w, half_d, roof_h, ridge_w):
        # Sweeping concave eaves with upturned stone finials!
        el = (cx - half_w, ry_base - 5 * ss)
        ef = (cx, ry_base + half_d)
        er = (cx + half_w, ry_base - 5 * ss)
        eb = (cx, ry_base - half_d * 0.85)
        pl = (cx - ridge_w, ry_base - roof_h)
        pr = (cx + ridge_w, ry_base - roof_h)

        # Under-eave shadow soffit
        d.polygon([el, ef, (ef[0], ef[1] + 4 * ss), (el[0] + 4 * ss, el[1] + 4 * ss)], fill=WOOD_D)
        d.polygon([ef, er, (er[0] - 4 * ss, er[1] + 4 * ss), (ef[0], ef[1] + 4 * ss)], fill=(68, 36, 24, 255))

        # Left sunlit tiled roof slope + Right shaded slope
        d.polygon([el, pl, pr, ef], fill=TILE_L, outline=OL, width=3)
        d.polygon([ef, pr, er], fill=TILE_R, outline=OL, width=3)

        # Draw individual curved terracotta barrel tile ribs (matches vn_village_inn_00!)
        for k in range(1, 9):
            t = k / 9.0
            ax = el[0] + (ef[0] - el[0]) * t
            ay = el[1] + (ef[1] - el[1]) * t
            bx = pl[0] + (pr[0] - pl[0]) * t
            by_ = pl[1] + (pr[1] - pl[1]) * t
            d.line([(ax, ay), (bx, by_)], fill=(122, 48, 30, 185), width=3)
            d.line([(ax + 2 * ss, ay), (bx + 2 * ss, by_)], fill=(228, 134, 86, 120), width=2)
        for k in range(1, 6):
            t = k / 6.0
            ax = ef[0] + (er[0] - ef[0]) * t
            ay = ef[1] + (er[1] - ef[1]) * t
            bx = pr[0] + (er[0] - pr[0]) * t * 0.12
            by_ = pr[1] + (er[1] - pr[1]) * t * 0.12
            d.line([(ax, ay), (bx, by_)], fill=(96, 36, 24, 185), width=3)

        # Cream stone ridge beams & curled dragon-tail corner scrolls (đầu đao!)
        d.line([el, pl], fill=STONE_T, width=int(4.0 * ss))
        d.line([pl, pr], fill=STONE_T, width=int(5.0 * ss))
        d.line([pr, er], fill=STONE_L, width=int(4.0 * ss))
        d.line([ef, pr], fill=STONE_L, width=int(3.2 * ss))
        # Upturned scroll hooks at eave tips
        for tip_x, tip_y, dx_tip in [(el[0], el[1], -5 * ss), (er[0], er[1], 5 * ss), (ef[0], ef[1], 0)]:
            d.polygon([
                (tip_x - 3 * ss, tip_y + 1 * ss), (tip_x + 3 * ss, tip_y + 1 * ss),
                (tip_x + dx_tip, tip_y - 9 * ss)
            ], fill=STONE_T, outline=OL, width=2)

    draw_vn_roof(by - 144 * ss, 66 * ss, 26 * ss, 34 * ss, 18 * ss)
    # Upper compact clerestory & crown roof
    draw_iso_box(by - 172 * ss, 24 * ss, 12 * ss, 18 * ss, WOOD_D, RED_D, (124, 30, 28, 255))
    draw_vn_roof(by - 188 * ss, 50 * ss, 19 * ss, 28 * ss, 12 * ss)

    # Stone-and-gold lotus roof finial (no blurry neon glow!)
    fin_y = by - 216 * ss
    d.polygon([(cx - 5 * ss, fin_y), (cx, fin_y - 14 * ss), (cx + 5 * ss, fin_y)], fill=GOLD, outline=OL, width=2)
    d.ellipse([cx - 3.5 * ss, fin_y - 10 * ss, cx + 3.5 * ss, fin_y - 3 * ss], fill=GOLD_HI, outline=OL, width=2)

    # Crisp hanging red Tết lantern under left eave (matching vn_village_gate_00 lanterns!)
    lx, ly = cx - 40 * ss, by - 134 * ss
    d.line([(lx, ly - 10 * ss), (lx, ly - 5 * ss)], fill=OL, width=2)
    d.ellipse([lx - 6 * ss, ly - 6 * ss, lx + 6 * ss, ly + 6 * ss], fill=(226, 62, 42, 255), outline=OL, width=2)
    d.ellipse([lx - 3.5 * ss, ly - 4 * ss, lx + 2.5 * ss, ly + 3 * ss], fill=(252, 168, 74, 210))
    d.line([(lx, ly + 6 * ss), (lx, ly + 13 * ss)], fill=(196, 38, 32, 255), width=3)

    out = cv.resize(size, Image.LANCZOS)
    return painterly_finish(out, seed=779, grain=2.6)


# ==============================================================================
# 3. EXACT 2:1 ISOMETRIC VIETNAMESE ARCHED BRIDGES (vx_bridge_se & vx_bridge_sw)
# ==============================================================================
def build_vanxuan_bridge(direction="se", size=(390, 250)):
    """
    Exact 2:1 isometric Vietnamese crimson-lacquered wooden arched bridge spanning 4 full tiles!
    - direction='se': spans along +gx (top-left <-> bottom-right), crosses NE<->SW West Canal cleanly.
    - direction='sw': spans along +gy (top-right <-> bottom-left), crosses Hồ Xuân Thủy cleanly.
    Pivot = (0.5, 0.30) at exact bridge center on water surface.
    """
    OL       = (64, 42, 32, 255)
    STONE_T  = (214, 202, 178, 255)
    STONE_L  = (176, 164, 142, 255)
    STONE_D  = (132, 122, 104, 255)
    WOOD_L   = (194, 144, 92, 255)
    WOOD_M   = (166, 118, 74, 255)
    WOOD_D   = (118, 78, 48, 255)
    RED_HI   = (214, 64, 48, 255)
    RED_M    = (178, 44, 36, 255)
    RED_D    = (128, 30, 26, 255)
    GOLD     = (244, 202, 86, 255)
    GOLD_HI  = (255, 236, 152, 255)
    PETAL_P  = (246, 150, 178, 255)
    PETAL_Y  = (252, 214, 66, 255)

    ss = 4
    W, H = size[0] * ss, size[1] * ss
    cv = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(cv)

    # Exact 2:1 basis vectors matching tileStepX=0.94, tileStepY=0.47 (1 tile = 47px X, 23.5px Y)
    cx, cy = W * 0.5, H * (1.0 - 0.42)
    if direction == "se":
        # Along +gx (down-right): (+47, +23.5) in image Y-down coords!
        ax, ay = 47.0 * ss, 23.5 * ss
        # Across width (+gy, down-left): (-47, +23.5)
        bx, by = -47.0 * ss, 23.5 * ss
    else:
        # Along +gy (down-left): (-47, +23.5) in image Y-down coords!
        ax, ay = -47.0 * ss, 23.5 * ss
        # Across width (+gx, down-right): (+47, +23.5)
        bx, by = 47.0 * ss, 23.5 * ss

    half_len = 2.55   # Spans 5.1 tiles total (4-tile canal + stone bank landings on both ends!)
    half_wid = 0.88   # Comfortable ~1.76-tile wide deck
    arch_h = 20.0 * ss

    def arch_z(s):
        # Smooth hump over water (s in [-half_len, +half_len]); flat stone ramps at ends
        u = s / half_len
        if abs(u) >= 1.0:
            return 0.0
        return arch_h * math.cos(u * math.pi * 0.5) ** 1.35

    def bpt(s, t, extra_z=0.0):
        z = arch_z(s) + extra_z
        return (cx + ax * s + bx * t, cy + ay * s + by * t - z)

    # Soft arch shadow cast onto water surface beneath bridge
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    sh_pts = [bpt(s, -half_wid, -arch_z(s) - 6 * ss) for s in np.linspace(-half_len, half_len, 16)] + \
             [bpt(s, half_wid, -arch_z(s) - 6 * ss) for s in np.linspace(half_len, -half_len, 16)]
    sd.polygon(sh_pts, fill=(18, 48, 56, 85))
    cv.alpha_composite(sh.filter(ImageFilter.GaussianBlur(7)))

    # Determine which railing side is BACK (higher Y on screen = smaller pixel y) vs FRONT (larger pixel y)
    # Check screen-Y of t = -half_wid vs t = +half_wid:
    back_t = -half_wid if by > 0 else half_wid
    front_t = -back_t

    # 1. Back curved arch apron & underside timber beams
    n_seg = 24
    ss_vals = np.linspace(-half_len, half_len, n_seg + 1)

    # Stone abutment blocks at both ends (-half_len and +half_len)
    for end_s in (-half_len, half_len):
        s_in = end_s - math.copysign(0.55, end_s)
        s_out = end_s + math.copysign(0.12, end_s)
        # Top stone landing pad
        d.polygon([bpt(s_in, back_t), bpt(s_out, back_t), bpt(s_out, front_t), bpt(s_in, front_t)],
                  fill=STONE_T, outline=OL, width=3)
        # Front masonry side wall of stone landing
        d.polygon([
            bpt(s_in, front_t), bpt(s_out, front_t),
            bpt(s_out, front_t, -11 * ss), bpt(s_in, front_t, -11 * ss)
        ], fill=STONE_L, outline=OL, width=3)
        # Outer end step face
        d.polygon([
            bpt(s_out, back_t), bpt(s_out, front_t),
            bpt(s_out, front_t, -11 * ss), bpt(s_out, back_t, -11 * ss)
        ], fill=STONE_D, outline=OL, width=3)

    # 2. Back crimson railing (drawn BEFORE deck so deck & front railing cleanly layer in front!)
    rail_h = 19 * ss
    post_ss = np.linspace(-half_len + 0.34, half_len - 0.34, 7)
    rail_ss = np.linspace(post_ss[0], post_ss[-1], 24)

    def draw_railing(t_side, is_front):
        c_rail = RED_HI if is_front else RED_M
        c_post = RED_M if is_front else RED_D
        # Bottom sill & mid/top curved rails terminating cleanly at outer posts (no prongs!)
        for rz, w_px in [(4 * ss, 4 * ss), (11 * ss, 3.2 * ss), (rail_h, 4.8 * ss)]:
            pts = [bpt(s, t_side, rz) for s in rail_ss]
            d.line(pts, fill=OL, width=int(w_px + 4))
            d.line(pts, fill=c_rail, width=int(w_px))
        # Baluster spindles between posts
        for i in range(len(post_ss) - 1):
            for k in (0.33, 0.67):
                sm = post_ss[i] + (post_ss[i + 1] - post_ss[i]) * k
                d.line([bpt(sm, t_side, 3 * ss), bpt(sm, t_side, rail_h - 1 * ss)], fill=OL, width=int(3.6 * ss))
                d.line([bpt(sm, t_side, 3 * ss), bpt(sm, t_side, rail_h - 1 * ss)], fill=c_post, width=int(2.2 * ss))
        # Posts with golden lotus finials
        for ps in post_ss:
            p_bot = bpt(ps, t_side, 0)
            p_top = bpt(ps, t_side, rail_h + 4 * ss)
            d.line([p_bot, p_top], fill=OL, width=int(6.4 * ss))
            d.line([p_bot, p_top], fill=c_post, width=int(4.4 * ss))
            # Golden finial orb on top of every post
            r_orb = 3.2 * ss
            d.ellipse([p_top[0] - r_orb, p_top[1] - r_orb * 1.4, p_top[0] + r_orb, p_top[1] + r_orb * 0.7],
                      fill=GOLD, outline=OL, width=2)
            d.ellipse([p_top[0] - r_orb * 0.45, p_top[1] - r_orb * 1.0, p_top[0] + r_orb * 0.25, p_top[1] - r_orb * 0.2],
                      fill=GOLD_HI)

    draw_railing(back_t, is_front=False)

    # 3. Arched wooden plank deck (individual weathered timber planks perpendicular to bridge span!)
    rng = random.Random(510 if direction == "se" else 520)
    # Front visible arch girder underneath deck edge
    arch_top = [bpt(s, front_t, 0) for s in ss_vals]
    arch_bot = [bpt(s, front_t, -9.5 * ss) for s in reversed(ss_vals)]
    d.polygon(arch_top + arch_bot, fill=RED_D, outline=OL, width=3)
    d.line([bpt(s, front_t, -3 * ss) for s in ss_vals], fill=WOOD_D, width=int(3 * ss))

    # Draw wooden planks across deck
    for i in range(n_seg):
        s0, s1 = ss_vals[i], ss_vals[i + 1]
        is_end_stone = abs(s0 + s1) * 0.5 > half_len - 0.52
        if is_end_stone:
            col = STONE_T if (i % 2 == 0) else (202, 190, 166, 255)
        else:
            col = rng.choice([WOOD_L, WOOD_M, (182, 132, 84, 255)])
        d.polygon([bpt(s0, back_t), bpt(s1, back_t), bpt(s1, front_t), bpt(s0, front_t)],
                  fill=col, outline=(102, 68, 44, 170), width=2)

    # Subtle scattered pink đào & golden mai blossom petals on deck
    for _ in range(10):
        ps = rng.uniform(-half_len + 0.6, half_len - 0.6)
        pt_t = rng.uniform(-half_wid * 0.72, half_wid * 0.72)
        pp = bpt(ps, pt_t, 1 * ss)
        pc = PETAL_P if rng.random() < 0.55 else PETAL_Y
        d.ellipse([pp[0] - 2.2 * ss, pp[1] - 1.4 * ss, pp[0] + 2.2 * ss, pp[1] + 1.4 * ss], fill=pc)

    # 4. Front crimson railing (drawn last, with crisp hanging warm gold lanterns at midpoint!)
    draw_railing(front_t, is_front=True)
    for ls in (-0.42, 0.42):
        lp = bpt(ls, front_t, rail_h - 6 * ss)
        d.ellipse([lp[0] - 4 * ss, lp[1] - 5 * ss, lp[0] + 4 * ss, lp[1] + 5 * ss],
                  fill=(252, 188, 72, 255), outline=OL, width=2)
        d.ellipse([lp[0] - 2 * ss, lp[1] - 3 * ss, lp[0] + 2 * ss, lp[1] + 2 * ss],
                  fill=GOLD_HI)

    out = cv.resize(size, Image.LANCZOS)
    return painterly_finish(out, seed=601 if direction == "se" else 602, grain=2.4)


# ==============================================================================
# 4. LIGHT-CONSISTENT MIRRORED ARCHITECTURAL VARIANTS + IMPERIAL GOLDEN PALACE
# ==============================================================================
def make_light_balanced_mirror(src_path: str, dst_path: str, piv_y: float = 0.14):
    """
    Flips a hand-painted SE building sprite horizontally to face SW while gently re-balancing
    horizontal luminance so the top-left sunlight direction stays natural alongside SE buildings.
    """
    im = Image.open(src_path).convert("RGBA").transpose(Image.FLIP_LEFT_RIGHT)
    arr = np.array(im, dtype=np.float32)
    h, w = arr.shape[:2]
    # Gentle horizontal lighting gradient: slightly brighten left (+7%) and shade right (-6%)
    x_grad = np.linspace(1.07, 0.94, w, dtype=np.float32)[None, :, None]
    mask = arr[:, :, 3:4] > 16
    arr[:, :, :3] = np.where(mask, np.clip(arr[:, :, :3] * x_grad, 0, 255), arr[:, :, :3])
    out = Image.fromarray(arr.astype(np.uint8), "RGBA")
    out.save(dst_path)
    write_sprite_meta(dst_path, ppu=100.0, piv_x=0.5, piv_y=piv_y, max_size=512)


def make_imperial_palace_variant(src_path: str, dst_path: str):
    """
    Creates a distinguished Đại Đình Vạn Xuân (Imperial Palace) sprite from vn_village_inn_00.png
    with warmer golden-amber glazed ridge trim, richer crimson doors, and deeper ceremonial presence
    so the Imperial Citadel centerpiece is visually distinct from ordinary pavilions!
    """
    im = Image.open(src_path).convert("RGBA")
    arr = np.array(im, dtype=np.float32)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    h, w = r.shape
    yy = np.linspace(0, 1, h)[:, None]

    # Upper roof stone ridges (pale low-saturation highlights in top 50%) -> gilded imperial gold trim!
    sat = np.maximum(np.maximum(r, g), b) - np.minimum(np.minimum(r, g), b)
    lum = 0.3 * r + 0.59 * g + 0.11 * b
    is_ridge = (a > 120) & (yy < 0.52) & (sat < 48) & (lum > 118)
    arr[:, :, 0] = np.where(is_ridge, np.clip(lum * 1.18 + 18, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(is_ridge, np.clip(lum * 0.98 + 4, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(is_ridge, np.clip(lum * 0.44, 0, 255), arr[:, :, 2])

    # Richer imperial terracotta roof & vermilion woodwork warmth
    is_terracotta = (a > 120) & (yy < 0.62) & (r > g + 16) & (r > b + 28)
    arr[:, :, 0] = np.where(is_terracotta, np.clip(arr[:, :, 0] * 1.08, 0, 255), arr[:, :, 0])
    arr[:, :, 1] = np.where(is_terracotta, np.clip(arr[:, :, 1] * 0.96, 0, 255), arr[:, :, 1])
    arr[:, :, 2] = np.where(is_terracotta, np.clip(arr[:, :, 2] * 0.88, 0, 255), arr[:, :, 2])

    out = Image.fromarray(arr.astype(np.uint8), "RGBA")
    out = ImageEnhance.Contrast(out).enhance(1.06)
    out.save(dst_path)
    write_sprite_meta(dst_path, ppu=100.0, piv_x=0.5, piv_y=0.14, max_size=512)


# ==============================================================================
# 5. CLEAN UGLY FLAT-GREY GROUND BLOTCH UNDER ĐÀO / MAI TREES
# ==============================================================================
def clean_tree_ground_shadow(png_path: str):
    """
    Replaces the harsh opaque flat grey ground oval around the roots of
    vx_tree_dao_bich / vx_tree_dao_phai / vx_tree_mai_vang with a soft, natural
    translucent ground shadow while keeping 100% of roots, trunk, petals & canopy crisp.
    """
    im = Image.open(png_path).convert("RGBA")
    arr = np.array(im, dtype=np.float32)
    h, w = arr.shape[:2]
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]

    # Identify flat grey shadow pixels in the bottom 36% of the tree image:
    # low saturation (|r-g|<18, |g-b|<18, |r-b|<18), mid-light grey (125..215)
    yy = np.linspace(0.0, 1.0, h)[:, None]
    sat = np.maximum(np.maximum(r, g), b) - np.minimum(np.minimum(r, g), b)
    lum = (r + g + b) / 3.0
    is_grey_blob = (yy > 0.62) & (a > 20) & (sat < 22) & (lum > 125) & (lum < 225)

    # Convert those grey pixels into a soft translucent dark-moss drop shadow
    # Feathered softly by distance from the trunk center (0.50, 0.85)
    xx = np.linspace(0.0, 1.0, w)[None, :]
    d_norm = np.sqrt(((xx - 0.50) / 0.42) ** 2 + ((yy - 0.85) / 0.16) ** 2)
    soft_alpha = np.clip((1.0 - d_norm) * 95.0, 0.0, 72.0)

    arr[:, :, 0] = np.where(is_grey_blob, 34.0, arr[:, :, 0])
    arr[:, :, 1] = np.where(is_grey_blob, 42.0, arr[:, :, 1])
    arr[:, :, 2] = np.where(is_grey_blob, 26.0, arr[:, :, 2])
    arr[:, :, 3] = np.where(is_grey_blob, np.minimum(a, soft_alpha), arr[:, :, 3])

    out = Image.fromarray(arr.astype(np.uint8), "RGBA")
    out.save(png_path)
    print(f"Cleaned grey shadow blotch: {os.path.basename(png_path)} ({int(is_grey_blob.sum())} px softened)")


def main():
    # 1. Weathered Vietnamese Citadel Walls & Vọng Lâu Watchtower
    walls = [
        ("vx_wall_sw.png",        build_vanxuan_wall("sw", False), 0.14),
        ("vx_wall_se.png",        build_vanxuan_wall("se", False), 0.14),
        ("vx_wall_banner_sw.png", build_vanxuan_wall("sw", True),  0.14),
        ("vx_wall_banner_se.png", build_vanxuan_wall("se", True),  0.14),
        ("vx_wall_tower.png",     build_vanxuan_tower(),           0.11),
    ]
    for fn, img, py in walls:
        p = os.path.join(RES_VX, fn)
        img.save(p)
        write_sprite_meta(p, ppu=100.0, piv_x=0.5, piv_y=py, max_size=512)
        print(f"Generated {fn}: {img.size}")

    # 2. Exact 2:1 Isometric Vietnamese Arched Bridges
    for dname in ("se", "sw"):
        fn = f"vx_bridge_{dname}.png"
        p = os.path.join(RES_VX, fn)
        bimg = build_vanxuan_bridge(dname)
        bimg.save(p)
        write_sprite_meta(p, ppu=100.0, piv_x=0.5, piv_y=0.42, max_size=512)
        print(f"Generated {fn}: {bimg.size}")

    # 3. Light-consistent mirrored variants + golden Imperial Hall centerpiece
    make_light_balanced_mirror(
        os.path.join(SPR_FOR, "vn_village_house_tile_00.png"),
        os.path.join(RES_VX, "vx_house_sw.png"),
        piv_y=0.14,
    )
    make_light_balanced_mirror(
        os.path.join(SPR_FOR, "vn_village_inn_00.png"),
        os.path.join(RES_VX, "vx_pavilion_sw.png"),
        piv_y=0.14,
    )
    make_light_balanced_mirror(
        os.path.join(SPR_FOR, "vn_village_gate_00.png"),
        os.path.join(RES_VX, "vx_gate_sw.png"),
        piv_y=0.08,
    )
    make_light_balanced_mirror(
        os.path.join(SPR_FOR, "vn_village_stall_00.png"),
        os.path.join(RES_VX, "vx_stall_se.png"),
        piv_y=0.14,
    )
    make_imperial_palace_variant(
        os.path.join(SPR_FOR, "vn_village_inn_00.png"),
        os.path.join(RES_VX, "vx_palace_se.png"),
    )
    print("Generated light-balanced SW/SE variants & Imperial Palace centerpiece.")

    # 4. Soften harsh opaque grey blotches under VanXuan Đào & Mai trees
    for tfn in ("vx_tree_dao_bich.png", "vx_tree_dao_phai.png", "vx_tree_mai_vang.png"):
        tp = os.path.join(SPR_VX, tfn)
        if os.path.exists(tp):
            clean_tree_ground_shadow(tp)


if __name__ == "__main__":
    main()
