"""
Generates a cohesive medieval stone City Prison sprite pack (exterior fortress + interior
cells, walls, barred grates, iron doors, bunk cot, warden desk, torches, crates) into
Assets/Resources/FantasiaPrison/ with valid Unity Sprite .meta files.

Tile / Wall geometry matches FantasiaCastleInteriorMap25D / FantasiaArenaBasementMap25D:
- Floor diamond: 128x80, pivot (0.5, 0.6), PPU=100 (tileStepX=1.26, tileStepY=0.63)
- Wall block (2 tiles wide): 136x212, pivot (0.5, 0.1816), PPU=100
- Door wall: 128x199, pivot (0.5, 0.1809), PPU=100
"""
import hashlib
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "FantasiaPrison")

# Medieval grim stone dungeon palette (harmonized with city_castle_00.png ashlar stone)
S_TOP    = (146, 146, 142)
S_LIGHT  = (118, 120, 118)
S_MID    = (94,  96,  98)
S_SHAD   = (68,  71,  76)
S_DEEP   = (44,  47,  52)
S_DARK   = (24,  26,  30)
S_LINE   = (18,  20,  24)
S_IRON   = (58,  62,  68)
S_IRON_H = (112, 118, 126)
S_WOOD   = (104, 72,  46)
S_WOOD_D = (68,  46,  30)
S_STRAW  = (164, 142, 82)
S_ROOF   = (64,  76,  96)   # slate-blue roof cap matching Fantasia City!
S_ROOF_D = (44,  52,  68)
S_AMBER  = (248, 172, 62)
S_AMB_HI = (255, 224, 134)
S_MOON   = (112, 168, 224)


def _rgba(rgb, a=255):
    return (int(rgb[0]), int(rgb[1]), int(rgb[2]), int(a))


def _grain(img, seed=1, strength=6.0):
    arr = np.array(img, dtype=np.float32)
    mask = arr[:, :, 3] > 18
    if not np.any(mask):
        return img
    rng = np.random.default_rng(seed)
    noise = rng.normal(0.0, strength, size=(arr.shape[0], arr.shape[1]))
    for c in range(3):
        arr[:, :, c] = np.where(mask, np.clip(arr[:, :, c] + noise, 0, 255), arr[:, :, c])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def _glow(base, cx, cy, rx, ry, col=S_AMBER, alpha=90):
    ov = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=_rgba(col, alpha))
    base.alpha_composite(ov.filter(ImageFilter.GaussianBlur(max(4, int(min(rx, ry) * 0.55)))))


def _iso_box(draw, cx, by, w_sw, d_se, h, ct=S_TOP, cl=S_LIGHT, cr=S_SHAD, ow=3, ashlar=False, seed=1):
    bf = (cx, by)
    bl = (cx - 2 * w_sw, by - w_sw)
    br = (cx + 2 * d_se, by - d_se)
    bk = (cx - 2 * w_sw + 2 * d_se, by - w_sw - d_se)
    tf, tl, tr, tk = (bf[0], bf[1] - h), (bl[0], bl[1] - h), (br[0], br[1] - h), (bk[0], bk[1] - h)

    draw.polygon([bl, bf, tf, tl], fill=_rgba(cl), outline=_rgba(S_LINE))
    draw.polygon([bf, br, tr, tf], fill=_rgba(cr), outline=_rgba(S_LINE))
    draw.polygon([tk, tr, tf, tl], fill=_rgba(ct), outline=_rgba(S_LINE))

    if ashlar:
        rng = random.Random(seed)
        rows = max(2, int(h // (16 * 3)))
        for r in range(1, rows):
            v = r / rows
            p0, p1 = (bl[0], bl[1] - v * h), (bf[0], bf[1] - v * h)
            p2 = (br[0], br[1] - v * h)
            draw.line([p0, p1], fill=_rgba(S_DEEP, 150), width=2)
            draw.line([p1, p2], fill=_rgba(S_DARK, 160), width=2)
            # Staggered vertical stone joints
            for c in range(1, 4):
                u = (c + (0.5 if r % 2 else 0.0)) / 4.2
                if 0.05 < u < 0.95:
                    jl = (bl[0] + (bf[0] - bl[0]) * u, bl[1] + (bf[1] - bl[1]) * u)
                    draw.line([(jl[0], jl[1] - v * h), (jl[0], jl[1] - (v - 1.0 / rows) * h)],
                              fill=_rgba(S_DEEP, 130), width=2)
                    jr = (bf[0] + (br[0] - bf[0]) * u, bf[1] + (br[1] - bf[1]) * u)
                    draw.line([(jr[0], jr[1] - v * h), (jr[0], jr[1] - (v - 1.0 / rows) * h)],
                              fill=_rgba(S_DARK, 140), width=2)
        if rng.random() < 0.9:
            pass

    if ow > 0:
        for a, b in [(bl, bf), (bf, br), (bl, tl), (br, tr), (tl, tk), (tk, tr)]:
            draw.line([a, b], fill=_rgba(S_LINE), width=ow)
        draw.line([tl, tf], fill=_rgba((164, 164, 160), 170), width=max(1, ow // 2))
    return {'bf': bf, 'bl': bl, 'br': br, 'bk': bk, 'tf': tf, 'tl': tl, 'tr': tr, 'tk': tk}


def _face_quad(p0, p1, u0, u1, v0, v1, h):
    def pt(u, v):
        return (p0[0] + (p1[0] - p0[0]) * u, p0[1] + (p1[1] - p0[1]) * u - v * h)
    return [pt(u0, v0), pt(u1, v0), pt(u1, v1), pt(u0, v1)]


def _write_meta(png_path, px, py, ppu=100):
    name_base = os.path.splitext(os.path.basename(png_path))[0]
    rel = os.path.relpath(png_path, PROJECT_ROOT).replace("\\", "/")
    w, h = Image.open(png_path).size
    hh = hashlib.md5(f"fantasia_prison:{rel}".encode()).hexdigest()
    guid = hh[:32]
    int_id = int(hh[:15], 16) % 800000000000000000 + 100000000000000000
    sp_id = hh[8:24] + "0800000000000000"
    meta = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable:
  - first:
      213: {int_id}
    second: {name_base}_0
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
  maxTextureSize: 2048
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
  spritePivot: {{x: {px}, y: {py}}}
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
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Android
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites:
    - serializedVersion: 2
      name: {name_base}_0
      rect:
        serializedVersion: 2
        x: 0
        y: 0
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0, y: 0}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData: 
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sp_id}
      internalID: {int_id}
      vertices: []
      indices: 
      edges: []
      weights: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {guid}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries:
      - key: SpriteEditor.SerializeOutline
        value: []
      - key: SpriteEditor.SerializePhysicsShape
        value: []
      - key: SpriteEditor.SerializeBones
        value: []
    nameFileIdTable:
      {name_base}_0: {int_id}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
  assetOrigin:
    productId: 
    productV: 0
    assetPath: 
    productName: 
    productVersion: 0
    productSpace: 
  assetCatalog: {{}}
  managedSteamDocs: []
  assetPath: 
  managedData: {{}}
"""
    with open(png_path + ".meta", "w", encoding="utf-8") as f:
        f.write(meta)


# ---------------- EXTERIOR FORTRESS ----------------

def make_exterior():
    """Grim medieval stone City Prison Keep matching Fantasia City slate-roof & stone aesthetic, door facing SW."""
    W, H = 360, 470
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss + 8 * ss, H * 0.90 * ss

    # Ground shadow
    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).polygon([(cx - 175 * ss, by - 68 * ss), (cx, by + 22 * ss),
                                (cx + 158 * ss, by - 62 * ss), (cx - 18 * ss, by - 148 * ss)], fill=(12, 14, 18, 85))
    img.alpha_composite(ov.filter(ImageFilter.GaussianBlur(7)))

    # Main heavy ashlar stone prison block
    keep = _iso_box(d, cx, by, w_sw=74 * ss, d_se=64 * ss, h=172 * ss,
                    ct=(132, 134, 132), cl=(116, 118, 116), cr=(70, 73, 78), ow=4, ashlar=True, seed=1)

    # Battlement merlons crowning the roof perimeter
    for t in (0.12, 0.36, 0.60, 0.84):
        mx = keep['tl'][0] + (keep['tf'][0] - keep['tl'][0]) * t
        my = keep['tl'][1] + (keep['tf'][1] - keep['tl'][1]) * t
        _iso_box(d, mx + 12 * ss, my + 4 * ss, w_sw=8 * ss, d_se=6 * ss, h=18 * ss, ct=S_TOP, cl=S_LIGHT, cr=S_SHAD, ow=3)
        mx2 = keep['tf'][0] + (keep['tr'][0] - keep['tf'][0]) * t
        my2 = keep['tf'][1] + (keep['tr'][1] - keep['tf'][1]) * t
        _iso_box(d, mx2, my2, w_sw=6 * ss, d_se=8 * ss, h=18 * ss, ct=S_TOP, cl=S_LIGHT, cr=S_SHAD, ow=3)

    # Square stone watchtower seated squarely on the rear roof terrace (matching Fantasia City slate roof!)
    wt = _iso_box(d, cx - 18 * ss, by - 224 * ss, w_sw=34 * ss, d_se=30 * ss, h=96 * ss,
                  ct=(136, 138, 136), cl=(118, 120, 120), cr=(68, 72, 78), ow=4, ashlar=True, seed=2)
    # Barred high slit window on watchtower
    wq = _face_quad(wt['bl'], wt['bf'], 0.30, 0.70, 0.36, 0.74, 96 * ss)
    d.polygon(wq, fill=_rgba(S_DARK), outline=_rgba(S_LINE))
    for k in (0.43, 0.57):
        b0 = (wt['bl'][0] + (wt['bf'][0] - wt['bl'][0]) * k, wt['bl'][1] + (wt['bf'][1] - wt['bl'][1]) * k)
        d.line([(b0[0], b0[1] - 0.36 * 96 * ss), (b0[0], b0[1] - 0.74 * 96 * ss)], fill=_rgba(S_IRON_H), width=3)
    # Steep slate-blue pyramid roof on watchtower
    apex = ((wt['tk'][0] + wt['tf'][0]) * 0.5, (wt['tk'][1] + wt['tf'][1]) * 0.5 - 64 * ss)
    d.polygon([wt['tl'], wt['tf'], apex], fill=_rgba(S_ROOF), outline=_rgba(S_LINE))
    d.polygon([wt['tf'], wt['tr'], apex], fill=_rgba(S_ROOF_D), outline=_rgba(S_LINE))
    d.line([wt['tl'], apex], fill=_rgba((104, 124, 152)), width=4)
    # Small gold/iron finial spear
    d.line([apex, (apex[0], apex[1] - 20 * ss)], fill=_rgba(S_IRON), width=4)
    d.ellipse([apex[0] - 6, apex[1] - 23 * ss - 6, apex[0] + 6, apex[1] - 23 * ss + 6], fill=_rgba(S_AMBER))

    # Iron-barred prison cell windows across BOTH walls
    for row_v in ((0.60, 0.80), (0.30, 0.48)):
        for u0 in (0.12, 0.44, 0.74):
            if row_v[0] < 0.45 and 0.30 < u0 < 0.65:
                continue  # Leave center SW lower wall for grand barred entrance gate!
            q = _face_quad(keep['bl'], keep['bf'], u0, u0 + 0.16, row_v[0], row_v[1], 172 * ss)
            d.polygon(q, fill=_rgba(S_DARK), outline=_rgba(S_LINE))
            for bu in (u0 + 0.04, u0 + 0.08, u0 + 0.12):
                bx = keep['bl'][0] + (keep['bf'][0] - keep['bl'][0]) * bu
                byy = keep['bl'][1] + (keep['bf'][1] - keep['bl'][1]) * bu
                d.line([(bx, byy - row_v[0] * 172 * ss), (bx, byy - row_v[1] * 172 * ss)], fill=_rgba(S_IRON_H), width=3)
    for row_v in ((0.60, 0.80), (0.30, 0.48)):
        for u0 in (0.16, 0.56):
            q = _face_quad(keep['bf'], keep['br'], u0, u0 + 0.20, row_v[0], row_v[1], 172 * ss)
            d.polygon(q, fill=_rgba(S_DARK), outline=_rgba(S_LINE))
            for bu in (u0 + 0.05, u0 + 0.10, u0 + 0.15):
                bx = keep['bf'][0] + (keep['br'][0] - keep['bf'][0]) * bu
                byy = keep['bf'][1] + (keep['br'][1] - keep['bf'][1]) * bu
                d.line([(bx, byy - row_v[0] * 172 * ss), (bx, byy - row_v[1] * 172 * ss)], fill=_rgba(S_IRON_H), width=3)

    # Grand heavy iron-portcullis entrance door on SW face!
    dq = _face_quad(keep['bl'], keep['bf'], 0.34, 0.66, 0.01, 0.48, 172 * ss)
    d.polygon(dq, fill=_rgba(S_DARK), outline=_rgba(S_IRON), width=5)
    # Stone arch frame surround
    fq = _face_quad(keep['bl'], keep['bf'], 0.30, 0.70, 0.0, 0.52, 172 * ss)
    d.line([fq[0], fq[3], fq[2], fq[1]], fill=_rgba((146, 146, 142)), width=6 * ss)
    # Vertical & horizontal iron portcullis bars
    for i in range(1, 5):
        u = 0.34 + i * (0.32 / 5.0)
        bx = keep['bl'][0] + (keep['bf'][0] - keep['bl'][0]) * u
        byy = keep['bl'][1] + (keep['bf'][1] - keep['bl'][1]) * u
        d.line([(bx, byy - 0.02 * 172 * ss), (bx, byy - 0.47 * 172 * ss)], fill=_rgba(S_IRON_H), width=4)
    for v in (0.16, 0.32):
        hq = _face_quad(keep['bl'], keep['bf'], 0.34, 0.66, v, v + 0.01, 172 * ss)
        d.line([hq[0], hq[1]], fill=_rgba(S_IRON_H), width=4)

    # Twin warm amber wall torches flanking the iron gate!
    for tu in (0.24, 0.76):
        tx = keep['bl'][0] + (keep['bf'][0] - keep['bl'][0]) * tu
        ty = keep['bl'][1] + (keep['bf'][1] - keep['bl'][1]) * tu - 0.34 * 172 * ss
        d.rectangle([tx - 4, ty, tx + 4, ty + 16 * ss], fill=_rgba(S_IRON))
        d.ellipse([tx - 8, ty - 14 * ss, tx + 8, ty + 2], fill=_rgba(S_AMBER))
        d.ellipse([tx - 4, ty - 10 * ss, tx + 4, ty - 2], fill=_rgba(S_AMB_HI))
        _glow(img, tx, ty - 6 * ss, 26 * ss, 28 * ss, S_AMBER, alpha=85)

    # Crossed iron chains emblem plaque above gate
    pq = _face_quad(keep['bl'], keep['bf'], 0.43, 0.57, 0.56, 0.70, 172 * ss)
    d.polygon(pq, fill=_rgba(S_IRON), outline=_rgba(S_LINE))
    d.line([pq[0], pq[2]], fill=_rgba(S_IRON_H), width=3)
    d.line([pq[1], pq[3]], fill=_rgba(S_IRON_H), width=3)

    return _grain(img, seed=11, strength=5.0).resize((W, H), Image.LANCZOS)


# ---------------- INTERIOR FLOOR TILES (128x80, pivot 0.5, 0.6) ----------------

def make_floor(kind):
    W, H = 128, 80
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = W * 0.5 * ss, H * 0.40 * ss  # pivot y=0.6 from bottom -> 0.4 from top!
    hw, hh = 63.0 * ss, 31.5 * ss
    pts = [(cx, cy - hh), (cx + hw, cy), (cx, cy + hh), (cx - hw, cy)]
    base = {'stone': (86, 90, 96), 'cell': (74, 72, 66), 'border': (58, 62, 68)}[kind]
    d.polygon(pts, fill=_rgba(base), outline=_rgba(S_DEEP), width=4)
    # Slab joints
    for t in (0.5,):
        a = (pts[0][0] + (pts[1][0] - pts[0][0]) * t, pts[0][1] + (pts[1][1] - pts[0][1]) * t)
        b = (pts[3][0] + (pts[2][0] - pts[3][0]) * t, pts[3][1] + (pts[2][1] - pts[3][1]) * t)
        d.line([a, b], fill=_rgba(S_DEEP, 175), width=3)
        a2 = (pts[0][0] + (pts[3][0] - pts[0][0]) * t, pts[0][1] + (pts[3][1] - pts[0][1]) * t)
        b2 = (pts[1][0] + (pts[2][0] - pts[1][0]) * t, pts[1][1] + (pts[2][1] - pts[1][1]) * t)
        d.line([a2, b2], fill=_rgba(S_DEEP, 175), width=3)
    if kind == 'cell':
        # Subtle scattered damp straw flecks inside prison cells
        rng = random.Random(55)
        for _ in range(14):
            ox, oy = rng.uniform(-34, 34) * ss, rng.uniform(-12, 12) * ss
            ang = rng.uniform(-6, 6) * ss
            d.line([(cx + ox, cy + oy), (cx + ox + ang, cy + oy + rng.uniform(-2, 2) * ss)],
                   fill=_rgba(S_STRAW, 185), width=3)
    return _grain(img, seed=20 + len(kind), strength=5.0).resize((W, H), Image.LANCZOS)


# ---------------- INTERIOR WALLS (136x212, pivot 0.5, 0.1816) ----------------

def make_wall(dir_se, grate=False, door=False):
    W, H = (128, 199) if door else (136, 212)
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = W * 0.5 * ss
    # Bottom edge aligned exactly to castle/basement wall pivot (0.1816 from bottom)
    by = H * (1.0 - (0.1809 if door else 0.1816)) * ss
    hw, hh, wh = 63.0 * ss, 31.5 * ss, 134.0 * ss
    if dir_se:
        # Left-back wall sloping up-left -> down-right
        poly = [(cx - hw, by - hh), (cx + hw, by + hh), (cx + hw, by + hh - wh), (cx - hw, by - hh - wh)]
        p0, p1 = (cx - hw, by - hh), (cx + hw, by + hh)
        col = (94, 98, 102)
    else:
        # Right-back wall sloping down-left -> up-right
        poly = [(cx - hw, by + hh), (cx + hw, by - hh), (cx + hw, by - hh - wh), (cx - hw, by + hh - wh)]
        p0, p1 = (cx - hw, by + hh), (cx + hw, by - hh)
        col = (72, 76, 82)
    d.polygon(poly, fill=_rgba(col), outline=_rgba(S_LINE), width=4)
    # Stone courses with staggered ashlar vertical mortar joints
    rows = 7
    for r in range(1, rows + 1):
        v = r / rows
        if r < rows:
            d.line([(p0[0], p0[1] - v * wh), (p1[0], p1[1] - v * wh)], fill=_rgba(S_DEEP, 160), width=2)
        v_prev = (r - 1) / rows
        for c in range(1, 4):
            u = (c + (0.5 if r % 2 else 0.0)) / 4.2
            if 0.04 < u < 0.96:
                jx = p0[0] + (p1[0] - p0[0]) * u
                jy = p0[1] + (p1[1] - p0[1]) * u
                d.line([(jx, jy - v_prev * wh), (jx, jy - v * wh)], fill=_rgba(S_DEEP, 130), width=2)
    # Heavy top cornice cap
    d.polygon([poly[3], poly[2], (poly[2][0], poly[2][1] - 12 * ss), (poly[3][0], poly[3][1] - 12 * ss)],
              fill=_rgba(S_TOP), outline=_rgba(S_LINE), width=3)

    if grate:
        q = _face_quad(p0, p1, 0.28, 0.72, 0.56, 0.84, wh)
        d.polygon(q, fill=_rgba((46, 68, 96)), outline=_rgba(S_LINE), width=4)
        # Moonlight sheen inside high barred window
        qi = _face_quad(p0, p1, 0.34, 0.66, 0.60, 0.80, wh)
        d.polygon(qi, fill=_rgba(S_MOON, 150))
        for bu in (0.38, 0.50, 0.62):
            bx = p0[0] + (p1[0] - p0[0]) * bu
            byy = p0[1] + (p1[1] - p0[1]) * bu
            d.line([(bx, byy - 0.56 * wh), (bx, byy - 0.84 * wh)], fill=_rgba(S_IRON), width=4)
    if door:
        dq = _face_quad(p0, p1, 0.26, 0.74, 0.02, 0.70, wh)
        d.polygon(dq, fill=_rgba(S_WOOD_D), outline=_rgba(S_IRON), width=5)
        # Vertical oak planks + riveted iron bands
        for u in (0.38, 0.50, 0.62):
            bx = p0[0] + (p1[0] - p0[0]) * u
            byy = p0[1] + (p1[1] - p0[1]) * u
            d.line([(bx, byy - 0.03 * wh), (bx, byy - 0.69 * wh)], fill=_rgba((42, 28, 18)), width=3)
        for v in (0.20, 0.50):
            bq = _face_quad(p0, p1, 0.26, 0.74, v, v + 0.04, wh)
            d.polygon(bq, fill=_rgba(S_IRON_H))
        # Barred peep window
        pq = _face_quad(p0, p1, 0.42, 0.58, 0.48, 0.62, wh)
        d.polygon(pq, fill=_rgba(S_DARK), outline=_rgba(S_IRON_H), width=3)
        # Glowing wall torch next to exit door
        tx = p0[0] + (p1[0] - p0[0]) * 0.84
        ty = p0[1] + (p1[1] - p0[1]) * 0.84 - 0.52 * wh
        d.ellipse([tx - 7, ty - 14 * ss, tx + 7, ty + 2], fill=_rgba(S_AMBER))
        _glow(img, tx, ty - 6 * ss, 26 * ss, 26 * ss, S_AMBER, alpha=95)

    return _grain(img, seed=30 + (1 if dir_se else 0) + (2 if grate else 0) + (4 if door else 0), strength=5.0).resize((W, H), Image.LANCZOS)


# ---------------- IRON CELL BARS & PROPS ----------------

def make_bars(dir_se):
    W, H = 128, 180
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.5 * ss, H * 0.84 * ss
    hw, hh, bh = 58 * ss, 29 * ss, 118 * ss
    p0, p1 = ((cx - hw, by - hh), (cx + hw, by + hh)) if dir_se else ((cx - hw, by + hh), (cx + hw, by - hh))
    # Bottom stone curb + top iron beam
    d.line([p0, p1], fill=_rgba(S_MID), width=9 * ss)
    d.line([(p0[0], p0[1] - bh), (p1[0], p1[1] - bh)], fill=_rgba(S_IRON), width=8 * ss)
    d.line([(p0[0], p0[1] - bh * 0.5), (p1[0], p1[1] - bh * 0.5)], fill=_rgba(S_IRON), width=4 * ss)
    # 7 vertical wrought-iron prison bars
    for i in range(7):
        u = i / 6.0
        bx = p0[0] + (p1[0] - p0[0]) * u
        byy = p0[1] + (p1[1] - p0[1]) * u
        d.line([(bx, byy), (bx, byy - bh)], fill=_rgba(S_IRON), width=5 * ss)
        d.line([(bx - 1, byy), (bx - 1, byy - bh)], fill=_rgba(S_IRON_H), width=2)
    # Lock box on center bar
    mx, my = (p0[0] + p1[0]) * 0.5, (p0[1] + p1[1]) * 0.5 - bh * 0.5
    d.rectangle([mx - 7 * ss, my - 9 * ss, mx + 7 * ss, my + 9 * ss], fill=_rgba(S_DEEP), outline=_rgba(S_IRON_H), width=3)
    return img.resize((W, H), Image.LANCZOS)


def make_cot():
    W, H = 116, 90
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.48 * ss, H * 0.80 * ss
    _iso_box(d, cx, by, w_sw=16 * ss, d_se=30 * ss, h=14 * ss, ct=S_WOOD, cl=S_WOOD_D, cr=(52, 36, 24), ow=3)
    # Thin worn straw mattress
    _iso_box(d, cx, by - 14 * ss, w_sw=14 * ss, d_se=28 * ss, h=8 * ss, ct=S_STRAW, cl=(132, 114, 66), cr=(104, 88, 52), ow=3)
    # Rolled grey blanket pillow
    _iso_box(d, cx + 36 * ss, by - 40 * ss, w_sw=12 * ss, d_se=8 * ss, h=8 * ss, ct=(126, 130, 138), cl=(98, 102, 110), cr=S_SHAD, ow=3)
    return _grain(img, seed=61, strength=4.5).resize((W, H), Image.LANCZOS)


def make_desk():
    W, H = 132, 106
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.80 * ss
    _iso_box(d, cx, by, w_sw=22 * ss, d_se=30 * ss, h=28 * ss, ct=S_WOOD, cl=(88, 60, 38), cr=S_WOOD_D, ow=3)
    # Ledger book + brass lantern
    _iso_box(d, cx - 10 * ss, by - 28 * ss, w_sw=8 * ss, d_se=10 * ss, h=5 * ss, ct=(218, 206, 178), cl=(166, 152, 126), cr=(130, 118, 94), ow=2)
    _iso_box(d, cx + 22 * ss, by - 44 * ss, w_sw=5 * ss, d_se=5 * ss, h=14 * ss, ct=S_AMBER, cl=S_AMBER, cr=(200, 126, 38), ow=2)
    _glow(img, cx + 22 * ss, by - 50 * ss, 24 * ss, 24 * ss, S_AMBER, alpha=95)
    return _grain(img, seed=62, strength=4.5).resize((W, H), Image.LANCZOS)


def make_torch():
    W, H = 60, 136
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.92 * ss
    _iso_box(d, cx, by, w_sw=8 * ss, d_se=8 * ss, h=12 * ss, ct=S_IRON_H, cl=S_IRON, cr=S_DEEP, ow=3)
    d.rectangle([cx - 3 * ss, by - 82 * ss, cx + 3 * ss, by - 10 * ss], fill=_rgba(S_IRON), outline=_rgba(S_LINE))
    _iso_box(d, cx, by - 80 * ss, w_sw=9 * ss, d_se=9 * ss, h=10 * ss, ct=S_IRON_H, cl=S_IRON, cr=S_DEEP, ow=3)
    d.polygon([(cx - 8 * ss, by - 88 * ss), (cx + 8 * ss, by - 88 * ss), (cx, by - 116 * ss)], fill=_rgba(S_AMBER))
    d.polygon([(cx - 4 * ss, by - 88 * ss), (cx + 4 * ss, by - 88 * ss), (cx, by - 106 * ss)], fill=_rgba(S_AMB_HI))
    _glow(img, cx, by - 96 * ss, 22 * ss, 26 * ss, S_AMBER, alpha=110)
    return img.resize((W, H), Image.LANCZOS)


def make_crates():
    W, H = 112, 102
    ss = 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.82 * ss
    _iso_box(d, cx - 10 * ss, by, w_sw=16 * ss, d_se=16 * ss, h=28 * ss, ct=S_WOOD, cl=(92, 62, 38), cr=S_WOOD_D, ow=3)
    _iso_box(d, cx + 18 * ss, by - 16 * ss, w_sw=12 * ss, d_se=12 * ss, h=22 * ss, ct=S_WOOD, cl=(92, 62, 38), cr=S_WOOD_D, ow=3)
    _iso_box(d, cx - 4 * ss, by - 28 * ss, w_sw=12 * ss, d_se=12 * ss, h=20 * ss, ct=(118, 84, 54), cl=S_WOOD, cr=S_WOOD_D, ow=3)
    return _grain(img, seed=64, strength=4.5).resize((W, H), Image.LANCZOS)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    items = [
        ("prison_exterior.png", make_exterior, 0.5, 0.14),
        ("prison_floor_stone.png", lambda: make_floor('stone'), 0.5, 0.6),
        ("prison_floor_cell.png", lambda: make_floor('cell'), 0.5, 0.6),
        ("prison_floor_border.png", lambda: make_floor('border'), 0.5, 0.6),
        ("prison_wall_se.png", lambda: make_wall(True, False, False), 0.5, 0.1816),
        ("prison_wall_sw.png", lambda: make_wall(False, False, False), 0.5, 0.1816),
        ("prison_wall_grate_se.png", lambda: make_wall(True, True, False), 0.5, 0.1816),
        ("prison_wall_grate_sw.png", lambda: make_wall(False, True, False), 0.5, 0.1816),
        ("prison_door_se.png", lambda: make_wall(True, False, True), 0.5, 0.1809),
        ("prison_bars_se.png", lambda: make_bars(True), 0.5, 0.16),
        ("prison_bars_sw.png", lambda: make_bars(False), 0.5, 0.16),
        ("prison_cot.png", make_cot, 0.5, 0.22),
        ("prison_desk.png", make_desk, 0.5, 0.22),
        ("prison_torch.png", make_torch, 0.5, 0.08),
        ("prison_crates.png", make_crates, 0.5, 0.20),
    ]
    for fn, fn_b, px, py in items:
        p = os.path.join(OUT_DIR, fn)
        im = fn_b()
        im.save(p)
        _write_meta(p, px, py, ppu=100)
        print(f"GENERATED {fn:26s} {im.size} pivot=({px},{py})")

    sheet = Image.new("RGB", (1100, 720), (32, 36, 44))
    dr = ImageDraw.Draw(sheet)
    x, y = 20, 20
    for fn, _, _, _ in items:
        im = Image.open(os.path.join(OUT_DIR, fn)).convert("RGBA")
        im.thumbnail((160, 170), Image.LANCZOS)
        if x + 180 > 1080:
            x = 20
            y += 220
        sheet.paste(im, (x + (160 - im.width) // 2, y + (170 - im.height) // 2), im)
        dr.text((x, y + 176), fn.replace(".png", ""), fill=(224, 228, 236))
        x += 180
    prev = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch/prison_sprites_preview.png"
    sheet.save(prev)
    print(f"PREVIEW: {prev}")


if __name__ == "__main__":
    main()
