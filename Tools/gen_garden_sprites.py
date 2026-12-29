"""
Generates a cozy sunlit isometric Garden Sanctuary ("Vườn Cây") sprite pack
including terrain, tilled dry/wet soil beds, crop growth stages, harvestable
forageable bushes/trees/lotus, garden shed/well/fence/bench/lantern/oak,
and 7 crisp 96x96 inventory icons inside Assets/Resources/FantasiaGarden/.
"""
import hashlib
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "FantasiaGarden")

G_DARK = (58, 108, 48)
G_MID  = (84, 146, 62)
G_HI   = (114, 178, 78)
G_CLOV = (146, 206, 98)
DIRT_D = (92, 62, 38)
DIRT_M = (128, 88, 54)
DIRT_W = (70, 44, 28)
DIRT_WH = (96, 62, 40)
PATH_A = (204, 186, 148)
PATH_B = (176, 158, 122)
WATER  = (62, 168, 198)
WATER_H = (122, 214, 232)
WOOD   = (142, 96, 56)
WOOD_D = (96, 64, 38)
WOOD_H = (182, 132, 82)
STONE  = (144, 146, 140)
STONE_D = (98, 102, 100)
STONE_H = (186, 186, 178)
GLASS  = (168, 224, 232)
RED    = (222, 56, 62)
RED_H  = (252, 118, 112)
ORANGE = (242, 132, 42)
GOLD   = (244, 198, 66)
GOLD_H = (255, 234, 132)
CYAN   = (86, 228, 222)
CYAN_H = (192, 255, 248)
PINK   = (244, 132, 176)
LINE   = (34, 42, 32)


def _rgba(c, a=255):
    return (int(c[0]), int(c[1]), int(c[2]), int(a))


def _grain(img, seed=1, strength=5.0):
    arr = np.array(img, dtype=np.float32)
    mask = arr[:, :, 3] > 18
    if not np.any(mask):
        return img
    rng = np.random.default_rng(seed)
    n = rng.normal(0.0, strength, size=(arr.shape[0], arr.shape[1]))
    for c in range(3):
        arr[:, :, c] = np.where(mask, np.clip(arr[:, :, c] + n, 0, 255), arr[:, :, c])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def _diamond(cx, cy, hw, hh):
    return [(cx, cy - hh), (cx + hw, cy), (cx, cy + hh), (cx - hw, cy)]


def _iso_box(d, cx, by, w_sw, d_se, h, ct, cl, cr, ow=3):
    bf = (cx, by)
    bl = (cx - 2 * w_sw, by - w_sw)
    br = (cx + 2 * d_se, by - d_se)
    bk = (cx - 2 * w_sw + 2 * d_se, by - w_sw - d_se)
    tf, tl, tr, tk = (bf[0], bf[1] - h), (bl[0], bl[1] - h), (br[0], br[1] - h), (bk[0], bk[1] - h)
    d.polygon([bl, bf, tf, tl], fill=_rgba(cl), outline=_rgba(LINE))
    d.polygon([bf, br, tr, tf], fill=_rgba(cr), outline=_rgba(LINE))
    d.polygon([tk, tr, tf, tl], fill=_rgba(ct), outline=_rgba(LINE))
    if ow > 0:
        for a, b in [(bl, bf), (bf, br), (bl, tl), (br, tr), (tl, tk), (tk, tr)]:
            d.line([a, b], fill=_rgba(LINE), width=ow)
    return {'bf': bf, 'bl': bl, 'br': br, 'bk': bk, 'tf': tf, 'tl': tl, 'tr': tr, 'tk': tk}


def _glow(base, cx, cy, rx, ry, col, alpha=90):
    ov = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=_rgba(col, alpha))
    base.alpha_composite(ov.filter(ImageFilter.GaussianBlur(max(4, int(min(rx, ry) * 0.55)))))


def _write_meta(png_path, px, py, ppu=100):
    name_base = os.path.splitext(os.path.basename(png_path))[0]
    rel = os.path.relpath(png_path, PROJECT_ROOT).replace("\\", "/")
    w, h = Image.open(png_path).size
    hh = hashlib.md5(f"fantasia_garden:{rel}".encode()).hexdigest()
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


def make_tile(kind):
    W, H, ss = 96, 50, 4
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = W * 0.5 * ss, H * 0.5 * ss
    hw, hh = 47.4 * ss, 23.9 * ss
    pts = _diamond(cx, cy, hw, hh)
    rng = random.Random(hash(kind) & 0xFFFF)

    if kind in ('grass0', 'grass1'):
        d.polygon(pts, fill=_rgba(G_MID if kind == 'grass0' else (76, 138, 56)))
        for _ in range(18):
            ox, oy = rng.uniform(-28, 28) * ss, rng.uniform(-12, 12) * ss
            if abs(ox) / hw + abs(oy) / hh > 0.85:
                continue
            d.ellipse([cx + ox - 5 * ss, cy + oy - 2.5 * ss, cx + ox + 5 * ss, cy + oy + 2.5 * ss],
                      fill=_rgba(G_HI if rng.random() < 0.6 else G_CLOV, 140))
        if kind == 'grass1':
            # Tiny meadow daisies
            for ox, oy in [(-12, -2), (10, 4), (-2, -8)]:
                d.ellipse([cx + ox * ss - 3, cy + oy * ss - 2, cx + ox * ss + 3, cy + oy * ss + 2], fill=_rgba((255, 248, 224)))
    elif kind == 'path':
        d.polygon(pts, fill=_rgba((122, 150, 74)))
        for ox, oy, rx, ry in [(-16, -2, 12, 6), (8, -6, 13, 6.5), (14, 5, 11, 5.5), (-8, 7, 12, 6), (0, 0, 14, 7)]:
            d.ellipse([cx + ox * ss - rx * ss, cy + oy * ss - ry * ss, cx + ox * ss + rx * ss, cy + oy * ss + ry * ss],
                      fill=_rgba(PATH_A if rng.random() < 0.6 else PATH_B), outline=_rgba((116, 98, 72)), width=2)
    elif kind == 'water':
        d.polygon(pts, fill=_rgba(WATER), outline=_rgba((46, 132, 162)), width=2)
        for ox, oy, sp in [(-16, -6, 18), (6, -1, 22), (-10, 7, 16), (12, 6, 14)]:
            d.line([(cx + (ox - sp * 0.5) * ss, cy + oy * ss), (cx + (ox + sp * 0.5) * ss, cy + oy * ss)],
                   fill=_rgba(WATER_H, 160), width=4)
    elif kind in ('soil_dry', 'soil_wet'):
        # Wooden raised garden bed frame enclosing tilled furrows!
        col_base = DIRT_M if kind == 'soil_dry' else DIRT_WH
        col_fur  = DIRT_D if kind == 'soil_dry' else DIRT_W
        d.polygon(pts, fill=_rgba(WOOD_D), outline=_rgba(LINE), width=3)
        inner = _diamond(cx, cy, hw * 0.86, hh * 0.86)
        d.polygon(inner, fill=_rgba(col_base), outline=_rgba(WOOD), width=4)
        for i in range(-2, 3):
            off = i * 5.2 * ss
            d.line([(cx - 24 * ss + off * 0.7, cy + off * 0.35 - 7 * ss),
                    (cx + 12 * ss + off * 0.7, cy + off * 0.35 + 11 * ss)],
                   fill=_rgba(col_fur), width=5)
    return _grain(img, seed=10 + len(kind), strength=4.2).resize((W, H), Image.LANCZOS)


def make_crop(kind):
    W, H, ss = 96, 96, 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.5 * ss, H * 0.74 * ss

    if kind == 'seed':
        for ox, oy in [(-14, -4), (0, 4), (14, -2), (-4, -10)]:
            d.ellipse([cx + ox * ss - 5 * ss, by + oy * ss - 3 * ss, cx + ox * ss + 5 * ss, by + oy * ss + 3 * ss],
                      fill=_rgba((214, 186, 128)), outline=_rgba(DIRT_D), width=2)
    elif kind == 'sprout':
        for ox, oy in [(-10, -2), (10, 2), (0, -8)]:
            sx, sy = cx + ox * ss, by + oy * ss
            d.line([(sx, sy), (sx, sy - 16 * ss)], fill=_rgba(G_DARK), width=4 * ss)
            d.ellipse([sx - 10 * ss, sy - 22 * ss, sx, sy - 12 * ss], fill=_rgba(G_CLOV), outline=_rgba(LINE), width=2)
            d.ellipse([sx, sy - 22 * ss, sx + 10 * ss, sy - 12 * ss], fill=_rgba(G_HI), outline=_rgba(LINE), width=2)
    elif kind == 'carrot':
        for ox, oy in [(-16, 0), (14, 2), (-2, -8)]:
            sx, sy = cx + ox * ss, by + oy * ss
            # Leafy plumes
            for lx, ly in [(-8, -26), (0, -32), (8, -26)]:
                d.line([(sx, sy - 8 * ss), (sx + lx * ss, sy + ly * ss)], fill=_rgba(G_HI), width=5 * ss)
            # Plump orange carrot shoulder peeking out of dirt
            d.polygon([(sx - 9 * ss, sy - 12 * ss), (sx + 9 * ss, sy - 12 * ss), (sx, sy + 4 * ss)],
                      fill=_rgba(ORANGE), outline=_rgba(LINE))
            d.ellipse([sx - 9 * ss, sy - 15 * ss, sx + 9 * ss, sy - 6 * ss], fill=_rgba((252, 162, 68)), outline=_rgba(LINE), width=2)
    elif kind == 'strawberry':
        for bx, by_o, r in [(-14, -12, 16), (14, -10, 15), (0, -18, 18)]:
            d.ellipse([cx + (bx - r) * ss, by + (by_o - r * 0.8) * ss, cx + (bx + r) * ss, by + (by_o + r * 0.8) * ss],
                      fill=_rgba(G_MID), outline=_rgba(LINE), width=2)
        for fx, fy in [(-16, -12), (-6, -4), (4, -18), (16, -8), (8, -2)]:
            d.ellipse([cx + (fx - 5.5) * ss, by + (fy - 6) * ss, cx + (fx + 5.5) * ss, by + (fy + 6) * ss],
                      fill=_rgba(RED), outline=_rgba(LINE), width=2)
            d.ellipse([cx + (fx - 2.5) * ss, by + (fy - 3.5) * ss, cx + (fx + 0.5) * ss, by + (fy - 0.5) * ss], fill=_rgba(RED_H))
    elif kind == 'wheat':
        for ox, lean in [(-18, -5), (-9, -2), (0, 0), (9, 2), (18, 5)]:
            sx = cx + ox * ss
            d.line([(sx, by), (sx + lean * ss, by - 46 * ss)], fill=_rgba((198, 158, 48)), width=4 * ss)
            d.ellipse([sx + (lean - 5.5) * ss, by - 58 * ss, sx + (lean + 5.5) * ss, by - 30 * ss],
                      fill=_rgba(GOLD), outline=_rgba((126, 92, 24)), width=2)
            d.line([(sx + lean * ss, by - 56 * ss), (sx + lean * ss, by - 34 * ss)], fill=_rgba(GOLD_H), width=2)
    elif kind == 'herb':
        _glow(img, cx, by - 24 * ss, 30 * ss, 26 * ss, CYAN, alpha=110)
        for ox, oy, h in [(-14, -4, 34), (0, 0, 48), (14, -4, 32)]:
            sx, sy = cx + ox * ss, by + oy * ss
            d.polygon([(sx, sy - h * ss), (sx + 9 * ss, sy - h * 0.45 * ss), (sx, sy), (sx - 9 * ss, sy - h * 0.45 * ss)],
                      fill=_rgba(CYAN), outline=_rgba((26, 92, 98)))
            d.polygon([(sx, sy - h * 0.9 * ss), (sx + 4 * ss, sy - h * 0.45 * ss), (sx, sy - h * 0.2 * ss), (sx - 4 * ss, sy - h * 0.45 * ss)],
                      fill=_rgba(CYAN_H))
    return img.resize((W, H), Image.LANCZOS)


def make_forage(kind):
    if kind in ('bush_full', 'bush_empty'):
        W, H, ss = 120, 110, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.5 * ss, H * 0.84 * ss
        d.ellipse([cx - 42 * ss, by - 12 * ss, cx + 42 * ss, by + 10 * ss], fill=(22, 34, 22, 80))
        for bx, by_o, r, col in [(-24, -22, 24, G_DARK), (24, -20, 22, G_DARK), (0, -32, 30, G_MID), (-10, -40, 22, G_HI), (12, -36, 18, G_HI)]:
            d.ellipse([cx + (bx - r) * ss, by + (by_o - r * 0.8) * ss, cx + (bx + r) * ss, by + (by_o + r * 0.8) * ss],
                      fill=_rgba(col), outline=_rgba(LINE), width=3)
        if kind == 'bush_full':
            for fx, fy in [(-20, -24), (-6, -42), (10, -30), (22, -18), (-10, -18), (4, -20)]:
                d.ellipse([cx + (fx - 5.5) * ss, by + (fy - 5.5) * ss, cx + (fx + 5.5) * ss, by + (fy + 5.5) * ss],
                          fill=_rgba(RED), outline=_rgba(LINE), width=2)
                d.ellipse([cx + (fx - 2.5) * ss, by + (fy - 3.5) * ss, cx + (fx + 0.5) * ss, by + (fy - 0.5) * ss], fill=_rgba(RED_H))
        return _grain(img, seed=71, strength=4.5).resize((W, H), Image.LANCZOS)

    if kind in ('apple_full', 'apple_empty'):
        W, H, ss = 160, 200, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.5 * ss, H * 0.88 * ss
        d.ellipse([cx - 48 * ss, by - 14 * ss, cx + 48 * ss, by + 10 * ss], fill=(22, 34, 22, 80))
        d.polygon([(cx - 10 * ss, by), (cx + 10 * ss, by), (cx + 7 * ss, by - 76 * ss), (cx - 7 * ss, by - 76 * ss)],
                  fill=_rgba(WOOD_D), outline=_rgba(LINE))
        for bx, by_o, r, col in [(-32, -98, 34, G_DARK), (32, -100, 32, G_DARK), (0, -122, 46, G_MID), (-18, -134, 34, G_HI), (18, -128, 30, G_HI), (0, -146, 26, G_CLOV)]:
            d.ellipse([cx + (bx - r) * ss, by + (by_o - r * 0.85) * ss, cx + (bx + r) * ss, by + (by_o + r * 0.85) * ss],
                      fill=_rgba(col), outline=_rgba(LINE), width=3)
        if kind == 'apple_full':
            for fx, fy in [(-32, -104), (-14, -128), (12, -140), (30, -106), (2, -106), (-22, -88), (22, -88)]:
                d.ellipse([cx + (fx - 7) * ss, by + (fy - 7) * ss, cx + (fx + 7) * ss, by + (fy + 7) * ss],
                          fill=_rgba(RED), outline=_rgba(LINE), width=2)
                d.ellipse([cx + (fx - 3) * ss, by + (fy - 4) * ss, cx + (fx + 1) * ss, by + (fy) * ss], fill=_rgba(RED_H))
        return _grain(img, seed=72, strength=4.5).resize((W, H), Image.LANCZOS)

    # Lotus pond flower
    W, H, ss = 96, 84, 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.5 * ss, H * 0.72 * ss
    d.ellipse([cx - 28 * ss, by - 14 * ss, cx + 28 * ss, by + 12 * ss], fill=_rgba(G_MID), outline=_rgba(LINE), width=3)
    d.polygon([(cx, by), (cx + 28 * ss, by - 6 * ss), (cx + 26 * ss, by + 4 * ss)], fill=_rgba(WATER))
    if kind == 'lotus_full':
        _glow(img, cx, by - 12 * ss, 26 * ss, 22 * ss, PINK, alpha=105)
        for ang_x, ang_y in [(-14, -12), (14, -12), (-8, -20), (8, -20), (0, -24)]:
            d.ellipse([cx + (ang_x - 8) * ss, by + (ang_y - 10) * ss, cx + (ang_x + 8) * ss, by + (ang_y + 10) * ss],
                      fill=_rgba(PINK), outline=_rgba((128, 42, 78)), width=2)
        d.ellipse([cx - 7 * ss, by - 18 * ss, cx + 7 * ss, by - 4 * ss], fill=_rgba(GOLD_H))
    return img.resize((W, H), Image.LANCZOS)


def make_prop(kind):
    if kind == 'shed':
        W, H, ss = 260, 260, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.5 * ss, H * 0.88 * ss
        body = _iso_box(d, cx, by, w_sw=48 * ss, d_se=44 * ss, h=86 * ss, ct=WOOD_H, cl=WOOD, cr=WOOD_D, ow=4)
        # Greenhouse sunlit glass window panel on SE face
        p0, p1 = body['bf'], body['br']
        gq = [(p0[0] + (p1[0] - p0[0]) * 0.16, p0[1] + (p1[1] - p0[1]) * 0.16 - 24 * ss),
              (p0[0] + (p1[0] - p0[0]) * 0.84, p0[1] + (p1[1] - p0[1]) * 0.84 - 24 * ss),
              (p0[0] + (p1[0] - p0[0]) * 0.84, p0[1] + (p1[1] - p0[1]) * 0.84 - 72 * ss),
              (p0[0] + (p1[0] - p0[0]) * 0.16, p0[1] + (p1[1] - p0[1]) * 0.16 - 72 * ss)]
        d.polygon(gq, fill=_rgba(GLASS), outline=_rgba(WOOD_D), width=4)
        # Wooden door on SW face
        pl, pr = body['bl'], body['bf']
        dq = [(pl[0] + (pr[0] - pl[0]) * 0.34, pl[1] + (pr[1] - pl[1]) * 0.34),
              (pl[0] + (pr[0] - pl[0]) * 0.66, pl[1] + (pr[1] - pl[1]) * 0.66),
              (pl[0] + (pr[0] - pl[0]) * 0.66, pl[1] + (pr[1] - pl[1]) * 0.66 - 60 * ss),
              (pl[0] + (pr[0] - pl[0]) * 0.34, pl[1] + (pr[1] - pl[1]) * 0.34 - 60 * ss)]
        d.polygon(dq, fill=_rgba(WOOD_D), outline=_rgba(LINE), width=4)
        # Pitched warm terracotta-green timber roof
        ridge_f = ((body['tl'][0] + body['tf'][0]) * 0.5, (body['tl'][1] + body['tf'][1]) * 0.5 - 48 * ss)
        ridge_b = ((body['tk'][0] + body['tr'][0]) * 0.5, (body['tk'][1] + body['tr'][1]) * 0.5 - 48 * ss)
        d.polygon([body['tl'], body['tf'], ridge_f], fill=_rgba((168, 86, 62)), outline=_rgba(LINE), width=4)
        d.polygon([body['tf'], body['tr'], ridge_b, ridge_f], fill=_rgba((124, 62, 46)), outline=_rgba(LINE), width=4)
        d.polygon([body['tl'], ridge_f, ridge_b, body['tk']], fill=_rgba((186, 102, 74)), outline=_rgba(LINE), width=4)
        return _grain(img, seed=81, strength=4.5).resize((W, H), Image.LANCZOS)

    if kind == 'well':
        W, H, ss = 128, 138, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.5 * ss, H * 0.84 * ss
        _iso_box(d, cx, by, w_sw=22 * ss, d_se=22 * ss, h=26 * ss, ct=STONE_H, cl=STONE, cr=STONE_D, ow=4)
        d.polygon(_diamond(cx, by - 48 * ss, 30 * ss, 15 * ss), fill=_rgba(WATER), outline=_rgba(STONE_D), width=3)
        d.rectangle([cx - 30 * ss, by - 94 * ss, cx - 22 * ss, by - 36 * ss], fill=_rgba(WOOD_D), outline=_rgba(LINE))
        d.rectangle([cx + 22 * ss, by - 94 * ss, cx + 30 * ss, by - 36 * ss], fill=_rgba(WOOD_D), outline=_rgba(LINE))
        d.polygon([(cx - 44 * ss, by - 88 * ss), (cx, by - 114 * ss), (cx + 44 * ss, by - 88 * ss)], fill=_rgba((168, 86, 62)), outline=_rgba(LINE), width=4)
        return img.resize((W, H), Image.LANCZOS)

    if kind == 'fence':
        W, H, ss = 96, 86, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.5 * ss, H * 0.82 * ss
        _iso_box(d, cx - 28 * ss, by - 12 * ss, 4 * ss, 4 * ss, 36 * ss, WOOD_H, WOOD, WOOD_D, ow=2)
        _iso_box(d, cx + 28 * ss, by - 40 * ss, 4 * ss, 4 * ss, 36 * ss, WOOD_H, WOOD, WOOD_D, ow=2)
        for ry in (14, 28):
            d.line([(cx - 28 * ss, by - 12 * ss - ry * ss), (cx + 28 * ss, by - 40 * ss - ry * ss)], fill=_rgba(WOOD), width=5 * ss)
        return img.resize((W, H), Image.LANCZOS)

    if kind == 'bench':
        W, H, ss = 112, 84, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.44 * ss, H * 0.82 * ss
        _iso_box(d, cx - 2 * ss, by, 10 * ss, 7 * ss, 15 * ss, WOOD_H, WOOD, WOOD_D, ow=3)
        _iso_box(d, cx + 36 * ss, by - 19 * ss, 10 * ss, 7 * ss, 15 * ss, WOOD_H, WOOD, WOOD_D, ow=3)
        _iso_box(d, cx, by - 15 * ss, 12 * ss, 26 * ss, 8 * ss, WOOD_H, WOOD, WOOD_D, ow=3)
        return img.resize((W, H), Image.LANCZOS)

    if kind == 'lantern':
        W, H, ss = 72, 148, 3
        img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        cx, by = W * 0.5 * ss, H * 0.92 * ss
        _iso_box(d, cx, by, 9 * ss, 9 * ss, 14 * ss, STONE_H, STONE, STONE_D, ow=3)
        d.rectangle([cx - 3 * ss, by - 88 * ss, cx + 3 * ss, by - 12 * ss], fill=_rgba((64, 68, 62)))
        _iso_box(d, cx, by - 86 * ss, 10 * ss, 10 * ss, 18 * ss, GOLD_H, GOLD, (218, 152, 42), ow=3)
        _iso_box(d, cx, by - 104 * ss, 12 * ss, 12 * ss, 8 * ss, STONE_H, STONE, STONE_D, ow=3)
        _glow(img, cx, by - 94 * ss, 26 * ss, 28 * ss, GOLD, alpha=110)
        return img.resize((W, H), Image.LANCZOS)

    # Lush oak meadow tree
    W, H, ss = 170, 210, 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, by = W * 0.5 * ss, H * 0.89 * ss
    d.ellipse([cx - 50 * ss, by - 14 * ss, cx + 50 * ss, by + 10 * ss], fill=(22, 34, 22, 80))
    d.polygon([(cx - 10 * ss, by), (cx + 10 * ss, by), (cx + 7 * ss, by - 82 * ss), (cx - 7 * ss, by - 82 * ss)], fill=_rgba(WOOD_D), outline=_rgba(LINE))
    for bx, by_o, r, col in [(-36, -104, 36, G_DARK), (36, -106, 34, G_DARK), (0, -126, 48, G_MID), (-20, -140, 36, G_HI), (20, -134, 32, G_HI), (0, -152, 28, G_CLOV)]:
        d.ellipse([cx + (bx - r) * ss, by + (by_o - r * 0.85) * ss, cx + (bx + r) * ss, by + (by_o + r * 0.85) * ss], fill=_rgba(col), outline=_rgba(LINE), width=3)
    return _grain(img, seed=85, strength=4.5).resize((W, H), Image.LANCZOS)


def make_icon(kind):
    W, H, ss = 96, 96, 3
    img = Image.new("RGBA", (W * ss, H * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = W * 0.5 * ss, H * 0.52 * ss
    if kind == 'carrot':
        d.polygon([(cx + 10 * ss, cy - 16 * ss), (cx + 26 * ss, cy - 30 * ss), (cx + 18 * ss, cy - 10 * ss)], fill=_rgba(G_HI), outline=_rgba(LINE))
        d.polygon([(cx + 4 * ss, cy - 20 * ss), (cx + 14 * ss, cy - 34 * ss), (cx + 12 * ss, cy - 14 * ss)], fill=_rgba(G_CLOV), outline=_rgba(LINE))
        d.polygon([(cx - 26 * ss, cy + 28 * ss), (cx + 18 * ss, cy - 12 * ss), (cx + 2 * ss, cy - 26 * ss)], fill=_rgba(ORANGE), outline=_rgba(LINE))
        d.line([(cx - 10 * ss, cy + 6 * ss), (cx - 2 * ss, cy + 12 * ss)], fill=_rgba((194, 88, 22)), width=4)
    elif kind == 'strawberry':
        d.polygon([(cx, cy + 28 * ss), (cx - 24 * ss, cy - 6 * ss), (cx - 12 * ss, cy - 22 * ss), (cx + 12 * ss, cy - 22 * ss), (cx + 24 * ss, cy - 6 * ss)], fill=_rgba(RED), outline=_rgba(LINE))
        d.polygon([(cx - 16 * ss, cy - 18 * ss), (cx, cy - 30 * ss), (cx + 16 * ss, cy - 18 * ss), (cx, cy - 12 * ss)], fill=_rgba(G_HI), outline=_rgba(LINE))
        for ox, oy in [(-10, -2), (0, 6), (10, -2), (-4, 14), (6, 12)]:
            d.ellipse([cx + ox * ss - 3, cy + oy * ss - 4, cx + ox * ss + 3, cy + oy * ss + 4], fill=_rgba(GOLD_H))
    elif kind == 'golden_wheat':
        for ox, rot in [(-14, -8), (0, 0), (14, 8)]:
            d.line([(cx + ox * 0.4 * ss, cy + 30 * ss), (cx + ox * ss, cy - 26 * ss)], fill=_rgba((196, 152, 42)), width=5)
            d.ellipse([cx + (ox - 7) * ss, cy - 30 * ss, cx + (ox + 7) * ss, cy + 6 * ss], fill=_rgba(GOLD), outline=_rgba((132, 92, 22)), width=3)
    elif kind == 'crystal_herb':
        _glow(img, cx, cy, 32 * ss, 32 * ss, CYAN, alpha=110)
        d.polygon([(cx, cy - 32 * ss), (cx + 22 * ss, cy - 2 * ss), (cx, cy + 28 * ss), (cx - 22 * ss, cy - 2 * ss)], fill=_rgba(CYAN), outline=_rgba((26, 92, 98)))
        d.polygon([(cx, cy - 24 * ss), (cx + 10 * ss, cy - 2 * ss), (cx, cy + 16 * ss), (cx - 10 * ss, cy - 2 * ss)], fill=_rgba(CYAN_H))
    elif kind == 'red_berry':
        for ox, oy in [(-12, 8), (12, 8), (0, -8)]:
            d.ellipse([cx + (ox - 14) * ss, cy + (oy - 14) * ss, cx + (ox + 14) * ss, cy + (oy + 14) * ss], fill=_rgba(RED), outline=_rgba(LINE), width=3)
            d.ellipse([cx + (ox - 6) * ss, cy + (oy - 8) * ss, cx + (ox) * ss, cy + (oy - 2) * ss], fill=_rgba(RED_H))
    elif kind == 'garden_apple':
        d.line([(cx, cy - 18 * ss), (cx + 4 * ss, cy - 32 * ss)], fill=_rgba(WOOD_D), width=5)
        d.ellipse([cx + 4 * ss, cy - 32 * ss, cx + 24 * ss, cy - 18 * ss], fill=_rgba(G_HI), outline=_rgba(LINE), width=2)
        d.ellipse([cx - 26 * ss, cy - 18 * ss, cx + 26 * ss, cy + 28 * ss], fill=_rgba(RED), outline=_rgba(LINE), width=4)
        d.ellipse([cx - 16 * ss, cy - 10 * ss, cx - 4 * ss, cy + 4 * ss], fill=_rgba(RED_H))
    elif kind == 'lotus_dew':
        _glow(img, cx, cy, 30 * ss, 30 * ss, PINK, alpha=100)
        for ox, oy in [(-16, 4), (16, 4), (-10, -10), (10, -10), (0, -18)]:
            d.ellipse([cx + (ox - 11) * ss, cy + (oy - 14) * ss, cx + (ox + 11) * ss, cy + (oy + 14) * ss], fill=_rgba(PINK), outline=_rgba((128, 42, 78)), width=3)
        d.ellipse([cx - 10 * ss, cy - 6 * ss, cx + 10 * ss, cy + 12 * ss], fill=_rgba(GOLD_H))
    return img.resize((W, H), Image.LANCZOS)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    specs = [
        ("garden_grass_00.png", lambda: make_tile('grass0'), 0.5, 0.5),
        ("garden_grass_01.png", lambda: make_tile('grass1'), 0.5, 0.5),
        ("garden_path_00.png",  lambda: make_tile('path'),   0.5, 0.5),
        ("garden_water_00.png", lambda: make_tile('water'),  0.5, 0.5),
        ("garden_soil_dry.png", lambda: make_tile('soil_dry'), 0.5, 0.5),
        ("garden_soil_wet.png", lambda: make_tile('soil_wet'), 0.5, 0.5),
        ("garden_stage_seed.png",   lambda: make_crop('seed'), 0.5, 0.25),
        ("garden_stage_sprout.png", lambda: make_crop('sprout'), 0.5, 0.25),
        ("garden_crop_carrot.png",  lambda: make_crop('carrot'), 0.5, 0.25),
        ("garden_crop_strawberry.png", lambda: make_crop('strawberry'), 0.5, 0.25),
        ("garden_crop_wheat.png",   lambda: make_crop('wheat'), 0.5, 0.25),
        ("garden_crop_herb.png",    lambda: make_crop('herb'), 0.5, 0.25),
        ("garden_bush_berry.png",   lambda: make_forage('bush_full'), 0.5, 0.16),
        ("garden_bush_empty.png",   lambda: make_forage('bush_empty'), 0.5, 0.16),
        ("garden_tree_apple.png",   lambda: make_forage('apple_full'), 0.5, 0.12),
        ("garden_tree_empty.png",   lambda: make_forage('apple_empty'), 0.5, 0.12),
        ("garden_lotus_full.png",   lambda: make_forage('lotus_full'), 0.5, 0.28),
        ("garden_lotus_empty.png",  lambda: make_forage('lotus_empty'), 0.5, 0.28),
        ("garden_shed.png",         lambda: make_prop('shed'), 0.5, 0.14),
        ("garden_well.png",         lambda: make_prop('well'), 0.5, 0.18),
        ("garden_fence.png",        lambda: make_prop('fence'), 0.5, 0.18),
        ("garden_bench.png",        lambda: make_prop('bench'), 0.5, 0.18),
        ("garden_lantern.png",      lambda: make_prop('lantern'), 0.5, 0.08),
        ("garden_tree_oak.png",     lambda: make_prop('oak'), 0.5, 0.11),
        ("icon_carrot.png",         lambda: make_icon('carrot'), 0.5, 0.5),
        ("icon_strawberry.png",     lambda: make_icon('strawberry'), 0.5, 0.5),
        ("icon_golden_wheat.png",   lambda: make_icon('golden_wheat'), 0.5, 0.5),
        ("icon_crystal_herb.png",   lambda: make_icon('crystal_herb'), 0.5, 0.5),
        ("icon_red_berry.png",      lambda: make_icon('red_berry'), 0.5, 0.5),
        ("icon_garden_apple.png",   lambda: make_icon('garden_apple'), 0.5, 0.5),
        ("icon_lotus_dew.png",      lambda: make_icon('lotus_dew'), 0.5, 0.5),
    ]
    for fn, builder, px, py in specs:
        p = os.path.join(OUT_DIR, fn)
        im = builder()
        im.save(p)
        _write_meta(p, px, py, ppu=100)
    print(f"GENERATED {len(specs)} garden sprites + .meta in {OUT_DIR}")

    sheet = Image.new("RGB", (1180, 960), (34, 42, 34))
    dr = ImageDraw.Draw(sheet)
    x, y = 16, 16
    for fn, _, _, _ in specs:
        im = Image.open(os.path.join(OUT_DIR, fn)).convert("RGBA")
        im.thumbnail((128, 128), Image.LANCZOS)
        if x + 144 > 1164:
            x = 16
            y += 156
        sheet.paste(im, (x + (128 - im.width) // 2, y + (128 - im.height) // 2), im)
        dr.text((x, y + 132), fn.replace(".png", "").replace("garden_", ""), fill=(224, 232, 224))
        x += 144
    prev = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch/garden_sprites_preview.png"
    sheet.save(prev)
    print(f"PREVIEW: {prev}")


if __name__ == "__main__":
    main()
