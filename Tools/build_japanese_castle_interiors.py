#!/usr/bin/env python3
"""
High-detail 2x-supersampled 2.5D isometric RPG interior sprite generator + Unity .meta writer for:
1. Ninja Castle Interior ("Phủ Ảnh / Bên trong Thành Ninja") -> Assets/Resources/FantasiaNinjaCastle/
2. Miko Shrine Hall Interior ("Bên trong Chính Điện Miko")   -> Assets/Resources/FantasiaMikoHall/
3. Japan Pagoda-Castle Interior ("Bên trong Thành Hoa Anh Đào") -> Assets/Resources/FantasiaJapanCastle/

All tiles lock pixel-perfectly edge-to-edge with FantasiaCastleInteriorMap25D / FantasiaSkeletonCastleMap25D:
- Floors: 128x80, pivot (0.5, 0.6)
- Carpets: 128x66, pivot (0.5, 0.5)
- Walls / Shoji: 136x212, pivot (0.5, 0.1816)
- Doors: 128x199, pivot (0.5, 0.1809)
"""
import hashlib
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter

REPO = "/home/pc/My project"
NINJA_DIR = os.path.join(REPO, "Assets/Resources/FantasiaNinjaCastle")
MIKO_DIR = os.path.join(REPO, "Assets/Resources/FantasiaMikoHall")
JAPAN_DIR = os.path.join(REPO, "Assets/Resources/FantasiaJapanCastle")

for d in (NINJA_DIR, MIKO_DIR, JAPAN_DIR):
    os.makedirs(d, exist_ok=True)


# ----------------------------------------------------------------------
# SHARED RENDER HELPERS
# ----------------------------------------------------------------------
def clamp(v, lo=0, hi=255):
    return max(lo, min(hi, int(round(v))))


def shade(rgb, f):
    return (clamp(rgb[0] * f), clamp(rgb[1] * f), clamp(rgb[2] * f))


def blend(c1, c2, t):
    return (
        clamp(c1[0] * (1 - t) + c2[0] * t),
        clamp(c1[1] * (1 - t) + c2[1] * t),
        clamp(c1[2] * (1 - t) + c2[2] * t),
    )


def rgba(rgb, a=255):
    return (rgb[0], rgb[1], rgb[2], a)


def add_grain(im, seed=1, strength=6, mask_alpha_min=200):
    rng = random.Random(seed)
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a >= mask_alpha_min:
                d = rng.randint(-strength, strength)
                px[x, y] = (clamp(r + d), clamp(g + d), clamp(b + d), a)
    return im


def finish(im_2x, out_w, out_h):
    return im_2x.resize((out_w, out_h), Image.LANCZOS)


def draw_iso_box(dr, cx, by, rx, ry, h, top_c, left_c, right_c, outline=(36, 26, 20, 255), lw=2):
    b = (cx, by)
    l = (cx - rx, by - ry)
    r = (cx + rx, by - ry)
    bt = (cx, by - h)
    lt = (cx - rx, by - ry - h)
    tt = (cx, by - 2 * ry - h)
    rt = (cx + rx, by - ry - h)
    dr.polygon([l, b, bt, lt], fill=left_c, outline=outline)
    dr.polygon([b, r, rt, bt], fill=right_c, outline=outline)
    dr.polygon([lt, bt, rt, tt], fill=top_c, outline=outline)
    for p1, p2 in [(l, b), (b, r), (l, lt), (b, bt), (r, rt), (lt, bt), (bt, rt), (rt, tt), (tt, lt)]:
        dr.line([p1, p2], fill=outline, width=lw)


def add_glow_ellipse(im, bbox, color_rgb, alpha=110, blur=10):
    g = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse(bbox, fill=rgba(color_rgb, alpha))
    g = g.filter(ImageFilter.GaussianBlur(blur))
    im.alpha_composite(g)


def draw_sakura_blossom(dr, cx, cy, r, petal_c=(255, 186, 208), center_c=(255, 224, 108), outline=(146, 56, 86)):
    for k in range(5):
        ang = k * math.tau / 5.0 - math.pi / 2.0
        px = cx + math.cos(ang) * r * 0.68
        py = cy + math.sin(ang) * r * 0.68
        pr = r * 0.56
        dr.ellipse([px - pr, py - pr, px + pr, py + pr], fill=rgba(petal_c), outline=rgba(outline, 190), width=1)
    dr.ellipse([cx - r * 0.28, cy - r * 0.28, cx + r * 0.28, cy + r * 0.28], fill=rgba(center_c))


def draw_shuriken(dr, cx, cy, r, fill_c, out_c):
    pts = []
    for k in range(8):
        ang = k * math.pi / 4.0
        rad = r if k % 2 == 0 else r * 0.34
        pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
    dr.polygon(pts, fill=rgba(fill_c), outline=rgba(out_c))
    dr.ellipse([cx - r * 0.18, cy - r * 0.18, cx + r * 0.18, cy + r * 0.18], fill=rgba(out_c))


def write_sprite_meta(png_path, pivot_x=0.5, pivot_y=0.5, ppu=100):
    """Writes a Unity 6000.7 TextureImporter .meta with Single Sprite, exact custom pivot & PPU."""
    meta_path = png_path + ".meta"
    rel = os.path.relpath(png_path, REPO).replace("\\", "/")
    h = hashlib.md5(("fantasia_jp_interior_v1:" + rel).encode("utf-8")).hexdigest()
    sprite_id = hashlib.md5(("sprite_id:" + rel).encode("utf-8")).hexdigest()
    internal_id = int(hashlib.md5(("int_id:" + rel).encode("utf-8")).hexdigest()[:15], 16)
    base = os.path.splitext(os.path.basename(png_path))[0] + "_0"
    with Image.open(png_path) as im:
        w, h_px = im.size

    content = f"""fileFormatVersion: 2
guid: {h}
TextureImporter:
  internalIDToNameTable:
  - first:
      213: {internal_id}
    second: {base}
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
  spritePivot: {{x: {pivot_x}, y: {pivot_y}}}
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
      name: {base}
      rect:
        serializedVersion: 2
        x: 0
        y: 0
        width: {w}
        height: {h_px}
      alignment: 0
      pivot: {{x: 0, y: 0}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData: 
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sprite_id}
      internalID: {internal_id}
      vertices: []
      indices: 
      edges: []
      weights: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {h}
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
      {base}: {internal_id}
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
    with open(meta_path, "w", encoding="utf-8") as f:
        f.write(content)


def save_asset(im, path, pivot_x=0.5, pivot_y=0.5):
    im.save(path)
    write_sprite_meta(path, pivot_x, pivot_y)


# ----------------------------------------------------------------------
# ISOMETRIC FLOOR, CARPET, WALL & DOOR GENERATORS (PIXEL-LOCKED)
# ----------------------------------------------------------------------
def draw_jp_floor_tile(base_rgb, accent_rgb, line_rgb, edge_l_rgb, edge_r_rgb,
                       outline_rgb, pattern="wood", seed=1, crest_rgb=None):
    """Exact 128x80 isometric floor tile (2x: 256x160), pivot (0.5, 0.6)."""
    W, H = 256, 160
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    top, right, bot, left = (128, 2), (254, 65), (128, 128), (2, 65)
    slab_d = 14
    bot2, left2, right2 = (128, 128 + slab_d), (2, 65 + slab_d), (254, 65 + slab_d)

    dr.polygon([left, bot, bot2, left2], fill=rgba(edge_l_rgb))
    dr.polygon([bot, right, right2, bot2], fill=rgba(edge_r_rgb))
    dr.polygon([top, right, bot, left], fill=rgba(base_rgb))

    pat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pdr = ImageDraw.Draw(pat)
    rng = random.Random(seed)

    def iso_pt(u, v):
        return (top[0] + (u - v) * 126, top[1] + (u + v) * 63)

    if pattern == "wood":
        # Polished Japanese hinoki / cedar floorboards running along U
        planks = 5
        for ip in range(planks):
            v0, v1 = ip / planks, (ip + 1) / planks
            c = shade(base_rgb, 0.92 + rng.random() * 0.16)
            pdr.polygon([iso_pt(0, v0), iso_pt(1, v0), iso_pt(1, v1), iso_pt(0, v1)],
                        fill=rgba(c), outline=rgba(line_rgb, 200))
            pdr.line([iso_pt(0.03, v0 + 0.025), iso_pt(0.97, v0 + 0.025)],
                     fill=rgba(shade(c, 1.14), 150), width=2)
            # Subtle plank joint
            ju = 0.25 + (ip % 3) * 0.24
            pdr.line([iso_pt(ju, v0), iso_pt(ju, v1)], fill=rgba(line_rgb, 185), width=2)
    elif pattern == "tatami":
        # Brocade-edged tatami mat with fine woven reed lines
        pdr.polygon([iso_pt(0, 0), iso_pt(1, 0), iso_pt(1, 1), iso_pt(0, 1)], fill=rgba(accent_rgb))
        pdr.polygon([iso_pt(0.09, 0.09), iso_pt(0.91, 0.09), iso_pt(0.91, 0.91), iso_pt(0.09, 0.91)],
                    fill=rgba(base_rgb), outline=rgba(line_rgb, 220))
        # Fine woven reed texture lines
        for k in range(1, 11):
            t = 0.09 + k * (0.82 / 11.0)
            pdr.line([iso_pt(0.11, t), iso_pt(0.89, t)], fill=rgba(shade(base_rgb, 0.90), 145), width=2)
        # Subtle corner stitch highlights on brocade
        for cu, cv in [(0.05, 0.5), (0.95, 0.5), (0.5, 0.05), (0.5, 0.95)]:
            pdr.ellipse([iso_pt(cu, cv)[0] - 3, iso_pt(cu, cv)[1] - 3,
                         iso_pt(cu, cv)[0] + 3, iso_pt(cu, cv)[1] + 3], fill=rgba(crest_rgb or (228, 186, 84)))
    elif pattern == "dais":
        # Raised lacquered audience/sanctum dais with gold border & central crest
        pdr.polygon([iso_pt(0.04, 0.04), iso_pt(0.96, 0.04), iso_pt(0.96, 0.96), iso_pt(0.04, 0.96)],
                    fill=rgba(shade(base_rgb, 0.90)), outline=rgba(accent_rgb, 245))
        pdr.polygon([iso_pt(0.12, 0.12), iso_pt(0.88, 0.12), iso_pt(0.88, 0.88), iso_pt(0.12, 0.88)],
                    fill=rgba(base_rgb), outline=rgba(crest_rgb or (232, 190, 74), 240))
        pdr.polygon([iso_pt(0.5, 0.22), iso_pt(0.78, 0.5), iso_pt(0.5, 0.78), iso_pt(0.22, 0.5)],
                    fill=rgba(accent_rgb, 215), outline=rgba(crest_rgb or (242, 206, 94), 250))
        if crest_rgb:
            pdr.polygon([iso_pt(0.5, 0.35), iso_pt(0.65, 0.5), iso_pt(0.5, 0.65), iso_pt(0.35, 0.5)],
                        fill=rgba(crest_rgb, 240))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).polygon([top, right, bot, left], fill=255)
    im.paste(pat, (0, 0), mask)
    add_grain(im, seed=seed + 51, strength=5)

    dr = ImageDraw.Draw(im)
    dr.line([top, left], fill=rgba(shade(base_rgb, 1.18), 195), width=2)
    dr.line([top, right], fill=rgba(shade(base_rgb, 1.12), 185), width=2)
    for a, b in [(top, right), (right, bot), (bot, left), (left, top),
                 (left, left2), (bot, bot2), (right, right2), (left2, bot2), (bot2, right2)]:
        dr.line([a, b], fill=rgba(outline_rgb, 230), width=2)

    return finish(im, 128, 80)


def draw_jp_carpet_tile(main_rgb, border_rgb, gold_rgb, motif_rgb, seed=1, sakura=False):
    """Exact 128x66 seamless isometric royal runner tile (2x: 256x132), pivot (0.5, 0.5)."""
    W, H = 256, 132
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    top, right, bot, left = (128, 3), (254, 66), (128, 129), (2, 66)

    def iso_pt(u, v):
        return (top[0] + (u - v) * 126, top[1] + (u + v) * 63)

    dr.polygon([top, right, bot, left], fill=rgba(main_rgb))
    dr.polygon([iso_pt(0.06, 0.06), iso_pt(0.94, 0.06), iso_pt(0.94, 0.94), iso_pt(0.06, 0.94)], fill=rgba(border_rgb))
    dr.polygon([iso_pt(0.13, 0.13), iso_pt(0.87, 0.13), iso_pt(0.87, 0.87), iso_pt(0.13, 0.87)], fill=rgba(gold_rgb))
    dr.polygon([iso_pt(0.18, 0.18), iso_pt(0.82, 0.18), iso_pt(0.82, 0.82), iso_pt(0.18, 0.82)], fill=rgba(main_rgb))
    if sakura:
        c = iso_pt(0.5, 0.5)
        draw_sakura_blossom(dr, c[0], c[1], 14, motif_rgb, gold_rgb, shade(main_rgb, 0.55))
    else:
        dr.polygon([iso_pt(0.5, 0.30), iso_pt(0.70, 0.5), iso_pt(0.5, 0.70), iso_pt(0.30, 0.5)], fill=rgba(gold_rgb))
        dr.polygon([iso_pt(0.5, 0.38), iso_pt(0.62, 0.5), iso_pt(0.5, 0.62), iso_pt(0.38, 0.5)], fill=rgba(motif_rgb))

    add_grain(im, seed=seed, strength=4)
    dr = ImageDraw.Draw(im)
    for a, b in [(top, right), (right, bot), (bot, left), (left, top)]:
        dr.line([a, b], fill=rgba(shade(main_rgb, 0.48), 225), width=2)
    return finish(im, 128, 66)


def draw_jp_wall_se(plaster_rgb, timber_rgb, dado_rgb, accent_rgb, gold_rgb, outline_rgb,
                    variant="wall", theme="ninja", seed=1):
    """Exact 136x212 (2x: 272x424) Japanese castle/shrine wall matching FantasiaCastle geometry."""
    W, H = 272, 424
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)

    def wp(u, v):
        x = 10 + u * 252
        y_top = 138 - u * 126
        y = y_top + v * 274
        return (x, y)

    # Wall plaster body
    dr.polygon([wp(0, 0), wp(1, 0), wp(1, 1), wp(0, 1)], fill=rgba(plaster_rgb))
    # Lower timber wainscoting (dado)
    dr.polygon([wp(0, 0.74), wp(1, 0.74), wp(1, 1.0), wp(0, 1.0)], fill=rgba(dado_rgb), outline=rgba(outline_rgb))
    # Vertical dado board seams
    for k in range(1, 6):
        u = k / 6.0
        dr.line([wp(u, 0.74), wp(u, 1.0)], fill=rgba(shade(dado_rgb, 0.68), 200), width=2)

    # Top heavy timber lintel + roof cornice beam + vertical side posts
    dr.polygon([wp(0, 0.0), wp(1, 0.0), wp(1, 0.08), wp(0, 0.08)], fill=rgba(shade(timber_rgb, 1.18)), outline=rgba(outline_rgb))
    dr.polygon([wp(0, 0.08), wp(1, 0.08), wp(1, 0.14), wp(0, 0.14)], fill=rgba(timber_rgb), outline=rgba(outline_rgb))
    dr.polygon([wp(0, 0.70), wp(1, 0.70), wp(1, 0.75), wp(0, 0.75)], fill=rgba(timber_rgb), outline=rgba(outline_rgb))
    dr.polygon([wp(0, 0.0), wp(0.08, 0.0), wp(0.08, 1.0), wp(0, 1.0)], fill=rgba(timber_rgb), outline=rgba(outline_rgb))
    dr.polygon([wp(0.92, 0.0), wp(1.0, 0.0), wp(1.0, 1.0), wp(0.92, 1.0)], fill=rgba(timber_rgb), outline=rgba(outline_rgb))
    # Gold nail-cover ornaments (kugikakushi) on top beam
    for ku in (0.18, 0.50, 0.82):
        pt = wp(ku, 0.11)
        dr.ellipse([pt[0] - 5, pt[1] - 5, pt[0] + 5, pt[1] + 5], fill=rgba(gold_rgb), outline=rgba(outline_rgb), width=1)

    if variant == "shoji":
        # Glowing warm backlit kumiko shoji screen!
        paper_bg = (255, 232, 178) if theme == "ninja" else ((255, 224, 226) if theme == "miko" else (255, 234, 212))
        paper_core = (255, 248, 220) if theme == "ninja" else ((255, 242, 244) if theme == "miko" else (255, 246, 236))
        outer = [wp(0.14, 0.18), wp(0.86, 0.18), wp(0.86, 0.68), wp(0.14, 0.68)]
        inner = [wp(0.18, 0.21), wp(0.82, 0.21), wp(0.82, 0.65), wp(0.18, 0.65)]
        dr.polygon(outer, fill=rgba(timber_rgb), outline=rgba(outline_rgb))
        dr.polygon(inner, fill=rgba(paper_bg), outline=rgba(outline_rgb))
        dr.polygon([wp(0.24, 0.25), wp(0.76, 0.25), wp(0.76, 0.61), wp(0.24, 0.61)], fill=rgba(paper_core, 215))

        # Sakura silhouette branches on miko/japan shoji
        if theme in ("miko", "japan"):
            dr.line([wp(0.20, 0.34), wp(0.54, 0.42), wp(0.76, 0.32)], fill=rgba((142, 74, 86), 130), width=3)
            for bu, bv in [(0.34, 0.36), (0.50, 0.40), (0.64, 0.34), (0.44, 0.50)]:
                bp = wp(bu, bv)
                draw_sakura_blossom(dr, bp[0], bp[1], 8, (255, 174, 198), (255, 222, 130), (190, 96, 124))

        # Crisp kumiko wooden lattice grid
        for c in range(1, 5):
            u = 0.18 + c * (0.64 / 5.0)
            dr.line([wp(u, 0.21), wp(u, 0.65)], fill=rgba(timber_rgb), width=3)
        for r in range(1, 5):
            v = 0.21 + r * (0.44 / 5.0)
            dr.line([wp(0.18, v), wp(0.82, v)], fill=rgba(timber_rgb), width=3)

        # Soft warm inner glow
        gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(gl).polygon(inner, fill=rgba(paper_bg, 68))
        gl = gl.filter(ImageFilter.GaussianBlur(9))
        im.alpha_composite(gl)
    else:
        # Solid wall variant with theme-specific Japanese wall decor
        if theme == "ninja":
            # Crimson hanging shinobi clan banner (noren/kakejiku) with golden shuriken crest
            dr.line([wp(0.28, 0.21), wp(0.72, 0.21)], fill=rgba(gold_rgb), width=6)
            dr.polygon([wp(0.32, 0.22), wp(0.68, 0.22), wp(0.68, 0.64), wp(0.32, 0.64)],
                       fill=rgba(accent_rgb), outline=rgba(outline_rgb))
            dr.polygon([wp(0.36, 0.25), wp(0.64, 0.25), wp(0.64, 0.60), wp(0.36, 0.60)],
                       fill=rgba(shade(accent_rgb, 0.85)), outline=rgba(gold_rgb))
            sc = wp(0.50, 0.43)
            draw_shuriken(dr, sc[0], sc[1], 22, gold_rgb, outline_rgb)
        elif theme == "miko":
            # Sacred Shimenawa braided straw rope + hanging white zigzag Shide papers!
            dr.line([wp(0.10, 0.24), wp(0.32, 0.29), wp(0.50, 0.31), wp(0.68, 0.29), wp(0.90, 0.24)],
                    fill=rgba((212, 178, 98)), width=12)
            dr.line([wp(0.10, 0.24), wp(0.32, 0.29), wp(0.50, 0.31), wp(0.68, 0.29), wp(0.90, 0.24)],
                    fill=rgba((148, 114, 48)), width=2)
            for su in (0.28, 0.50, 0.72):
                sp = wp(su, 0.31)
                zpts = [
                    (sp[0] - 5, sp[1]), (sp[0] + 6, sp[1]),
                    (sp[0] + 10, sp[1] + 18), (sp[0] - 2, sp[1] + 22),
                    (sp[0] + 8, sp[1] + 42), (sp[0] - 6, sp[1] + 44),
                    (sp[0] - 10, sp[1] + 24), (sp[0] - 2, sp[1] + 16),
                ]
                dr.polygon(zpts, fill=(252, 250, 244, 255), outline=rgba(outline_rgb))
            # Crimson & gold sacred wall scroll center below shimenawa
            dr.polygon([wp(0.37, 0.42), wp(0.63, 0.42), wp(0.63, 0.66), wp(0.37, 0.66)],
                       fill=rgba(accent_rgb), outline=rgba(gold_rgb))
            cc = wp(0.50, 0.54)
            draw_sakura_blossom(dr, cc[0], cc[1], 12, (255, 214, 224), gold_rgb, outline_rgb)
        else:  # japan
            # Gilded gold-leaf wall panel (fusuma mural) painted with cherry blossoms!
            dr.polygon([wp(0.16, 0.20), wp(0.84, 0.20), wp(0.84, 0.66), wp(0.16, 0.66)],
                       fill=rgba((232, 194, 94)), outline=rgba(timber_rgb))
            dr.polygon([wp(0.20, 0.23), wp(0.80, 0.23), wp(0.80, 0.63), wp(0.20, 0.63)],
                       fill=rgba((244, 212, 118)), outline=rgba((186, 134, 42)))
            # Sweeping dark ink sakura bough across gold leaf
            dr.line([wp(0.22, 0.54), wp(0.46, 0.42), wp(0.76, 0.30)], fill=rgba((86, 44, 34)), width=5)
            dr.line([wp(0.44, 0.43), wp(0.64, 0.50)], fill=rgba((86, 44, 34)), width=4)
            for bu, bv, br in [(0.34, 0.46, 11), (0.48, 0.38, 13), (0.62, 0.32, 11), (0.72, 0.34, 10), (0.58, 0.50, 10)]:
                bp = wp(bu, bv)
                draw_sakura_blossom(dr, bp[0], bp[1], br, (255, 184, 206), (255, 232, 120), (156, 52, 78))

    add_grain(im, seed=seed + 23, strength=5)
    dr = ImageDraw.Draw(im)
    for a, b in [(wp(0, 0), wp(1, 0)), (wp(1, 0), wp(1, 1)), (wp(1, 1), wp(0, 1)), (wp(0, 1), wp(0, 0))]:
        dr.line([a, b], fill=rgba(outline_rgb), width=3)

    return finish(im, 136, 212)


def draw_jp_door_se(frame_rgb, door_rgb, gold_rgb, glow_rgb, outline_rgb, accent_rgb):
    """Exact 128x199 (2x: 256x398) isometric Japanese castle/shrine exit door."""
    W, H = 256, 398
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)

    def dp(u, v):
        x = 16 + u * 224
        y_top = 128 - u * 112
        y = y_top + v * 252
        return (x, y)

    # Outer lacquered/timber door frame
    dr.polygon([dp(0, 0), dp(1, 0), dp(1, 1), dp(0, 1)], fill=rgba(frame_rgb), outline=rgba(outline_rgb))
    # Inner double sliding / hinged palace doors
    dr.polygon([dp(0.09, 0.14), dp(0.91, 0.14), dp(0.91, 0.98), dp(0.09, 0.98)],
               fill=rgba(door_rgb), outline=rgba(outline_rgb))
    # Upper lattice panel on each door leaf
    for u0, u1 in [(0.13, 0.46), (0.54, 0.87)]:
        dr.polygon([dp(u0, 0.20), dp(u1, 0.20), dp(u1, 0.54), dp(u0, 0.54)],
                   fill=rgba(glow_rgb, 210), outline=rgba(outline_rgb))
        for k in range(1, 3):
            uk = u0 + (u1 - u0) * (k / 3.0)
            dr.line([dp(uk, 0.20), dp(uk, 0.54)], fill=rgba(frame_rgb), width=3)
        for r in range(1, 4):
            vr = 0.20 + 0.34 * (r / 4.0)
            dr.line([dp(u0, vr), dp(u1, vr)], fill=rgba(frame_rgb), width=3)
        # Lower decorative panel with brass pull
        dr.polygon([dp(u0, 0.60), dp(u1, 0.60), dp(u1, 0.92), dp(u0, 0.92)],
                   fill=rgba(accent_rgb), outline=rgba(gold_rgb))

    # Glowing exit seam down center so players immediately spot the doorway!
    dr.line([dp(0.50, 0.15), dp(0.50, 0.98)], fill=rgba(glow_rgb, 245), width=7)
    for hu in (0.43, 0.57):
        hc = dp(hu, 0.64)
        dr.ellipse([hc[0] - 7, hc[1] - 7, hc[0] + 7, hc[1] + 7], fill=rgba(gold_rgb), outline=rgba(outline_rgb), width=2)

    add_grain(im, seed=77, strength=4)
    dr = ImageDraw.Draw(im)
    for a, b in [(dp(0, 0), dp(1, 0)), (dp(1, 0), dp(1, 1)), (dp(1, 1), dp(0, 1)), (dp(0, 1), dp(0, 0))]:
        dr.line([a, b], fill=rgba(outline_rgb), width=3)
    return finish(im, 128, 199)


# ----------------------------------------------------------------------
# SHARED JAPANESE HERO PROPS HELPERS
# ----------------------------------------------------------------------
def draw_jp_pillar(col_rgb, band_rgb, gold_rgb, base_rgb, out_rgb, seed=1):
    """116x256 (2x: 232x512), pivot (0.5, 0.12)."""
    im = Image.new("RGBA", (232, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_rgb)
    cx, by = 116, 468
    draw_iso_box(dr, cx, by, 68, 34, 38, rgba(shade(base_rgb, 1.12)), rgba(base_rgb), rgba(shade(base_rgb, 0.78)), o, 3)
    # Cylindrical lacquer column shaft with specular strip
    dr.rectangle([cx - 32, 92, cx + 32, by - 50], fill=rgba(col_rgb), outline=o, width=3)
    dr.rectangle([cx - 22, 96, cx - 8, by - 54], fill=rgba(shade(col_rgb, 1.24), 190))
    dr.rectangle([cx + 14, 96, cx + 28, by - 54], fill=rgba(shade(col_rgb, 0.72), 180))
    # Ornate horizontal lacquer & gold rings
    for ry in (122, 232, 368):
        dr.rectangle([cx - 38, ry, cx + 38, ry + 18], fill=rgba(band_rgb), outline=o, width=3)
        dr.line([(cx - 35, ry + 9), (cx + 35, ry + 9)], fill=rgba(gold_rgb), width=4)
    # Japanese bracket capital (tokyō)
    draw_iso_box(dr, cx, 106, 64, 32, 34, rgba(shade(band_rgb, 1.15)), rgba(band_rgb), rgba(shade(band_rgb, 0.78)), o, 3)
    dr.ellipse([cx - 12, 82, cx + 12, 102], fill=rgba(gold_rgb), outline=o, width=2)
    add_grain(im, seed=seed, strength=4)
    return finish(im, 116, 256)


def draw_jp_lantern(frame_rgb, paper_rgb, glow_rgb, gold_rgb, out_rgb, seed=1):
    """110x175 (2x: 220x350) standing wooden Andon/Bonbori glowing lantern, pivot (0.5, 0.11)."""
    im = Image.new("RGBA", (220, 350), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_rgb)
    cx, by = 110, 314
    # Base plinth
    draw_iso_box(dr, cx, by, 54, 27, 22, rgba(shade(frame_rgb, 1.15)), rgba(frame_rgb), rgba(shade(frame_rgb, 0.75)), o, 3)
    # Slender corner posts
    for dx in (-28, 28):
        dr.rectangle([cx + dx - 6, by - 160, cx + dx + 6, by - 36], fill=rgba(frame_rgb), outline=o, width=2)
    # Glowing rice-paper lantern chamber
    add_glow_ellipse(im, [cx - 72, by - 224, cx + 72, by - 88], glow_rgb, alpha=115, blur=14)
    dr = ImageDraw.Draw(im)
    dr.rectangle([cx - 34, by - 208, cx + 34, by - 102], fill=rgba(paper_rgb), outline=o, width=3)
    dr.ellipse([cx - 20, by - 184, cx + 20, by - 124], fill=rgba((255, 252, 226), 235))
    # Lattice frame over paper
    dr.line([(cx, by - 208), (cx, by - 102)], fill=rgba(frame_rgb), width=4)
    dr.line([(cx - 34, by - 155), (cx + 34, by - 155)], fill=rgba(frame_rgb), width=4)
    # Curved miniature pagoda roof cap
    dr.polygon([(cx - 56, by - 206), (cx + 56, by - 206), (cx + 28, by - 242), (cx - 28, by - 242)],
               fill=rgba(frame_rgb), outline=o)
    dr.polygon([(cx - 46, by - 208), (cx + 46, by - 208), (cx, by - 252)],
               fill=rgba(shade(frame_rgb, 1.18)), outline=o)
    dr.ellipse([cx - 10, by - 268, cx + 10, by - 248], fill=rgba(gold_rgb), outline=o, width=2)
    add_grain(im, seed=seed, strength=4)
    return finish(im, 110, 175)


def draw_jp_chest(body_rgb, trim_rgb, gold_rgb, gem_rgb, out_rgb, seed=1):
    """132x124 (2x: 264x248) Japanese lacquer Tansu treasure chest, pivot (0.5, 0.20)."""
    im = Image.new("RGBA", (264, 248), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_rgb)
    cx, by = 132, 206
    draw_iso_box(dr, cx, by, 88, 44, 62, rgba(shade(body_rgb, 1.18)), rgba(body_rgb), rgba(shade(body_rgb, 0.72)), o, 3)
    # Brass corner fittings & strap bands
    for off in (-42, 0, 42):
        dr.line([(cx + off, by - 20 - abs(off) // 2), (cx + off, by - 82 - abs(off) // 2)], fill=rgba(gold_rgb), width=7)
    # Overflowing scrolls, gold koban coins & silk tassels
    for gx, gy, c in [(cx - 32, by - 96, gold_rgb), (cx - 6, by - 108, gem_rgb), (cx + 18, by - 102, gold_rgb), (cx + 36, by - 92, trim_rgb)]:
        dr.ellipse([gx - 12, gy - 12, gx + 12, gy + 12], fill=rgba(c), outline=o, width=2)
    draw_iso_box(dr, cx + 6, by - 88, 86, 43, 20, rgba(shade(trim_rgb, 1.16)), rgba(trim_rgb), rgba(shade(trim_rgb, 0.76)), o, 3)
    add_grain(im, seed=seed, strength=4)
    return finish(im, 132, 124)


def draw_armor_stand(armor_rgb, accent_rgb, gold_rgb, out_rgb, horned=False, seed=1):
    """148x210 (2x: 296x420) Samurai / Shinobi Yoroi armor display stand, pivot (0.5, 0.14)."""
    im = Image.new("RGBA", (296, 420), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_rgb)
    cx, by = 148, 376
    # Lacquered wooden armor storage box (gusoku-bitsu)
    draw_iso_box(dr, cx, by, 76, 38, 66, rgba((84, 52, 42)), rgba((64, 38, 30)), rgba((46, 26, 22)), o, 3)
    dr.rectangle([cx - 10, by - 140, cx + 10, by - 90], fill=rgba((52, 34, 28)), outline=o, width=2)
    # Tassets (kusazuri) & armored cuirass (do)
    dr.polygon([(cx - 66, by - 120), (cx + 66, by - 120), (cx + 52, by - 180), (cx - 52, by - 180)],
               fill=rgba(accent_rgb), outline=o)
    dr.polygon([(cx - 54, by - 178), (cx + 54, by - 178), (cx + 48, by - 266), (cx - 48, by - 266)],
               fill=rgba(armor_rgb), outline=o)
    # Laced lamellar horizontal bands
    for ly in range(by - 252, by - 126, 18):
        dr.line([(cx - 46, ly), (cx + 46, ly)], fill=rgba(gold_rgb), width=3)
    # Wide shoulder plates (sode)
    for side in (-1, 1):
        sx = cx + side * 66
        dr.polygon([(sx - 20, by - 258), (sx + 20, by - 258), (sx + 24, by - 188), (sx - 24, by - 188)],
                   fill=rgba(armor_rgb), outline=o)
        for ly in range(by - 246, by - 194, 16):
            dr.line([(sx - 18, ly), (sx + 18, ly)], fill=rgba(accent_rgb), width=3)
    # Kabuto helmet & neck guard (shikoro)
    dr.polygon([(cx - 48, by - 268), (cx + 48, by - 268), (cx + 38, by - 306), (cx - 38, by - 306)],
               fill=rgba(shade(armor_rgb, 0.85)), outline=o)
    dr.ellipse([cx - 36, by - 344, cx + 36, by - 282], fill=rgba(armor_rgb), outline=o, width=3)
    # Golden helmet crest (kuwagata / crescent moon)
    if horned:
        dr.polygon([(cx, by - 322), (cx - 54, by - 372), (cx - 36, by - 330), (cx, by - 310),
                    (cx + 36, by - 330), (cx + 54, by - 372)], fill=rgba(gold_rgb), outline=o)
    else:
        dr.polygon([(cx, by - 326), (cx - 58, by - 382), (cx - 22, by - 338), (cx, by - 318),
                    (cx + 22, by - 338), (cx + 58, by - 382)], fill=rgba(gold_rgb), outline=o)
        dr.ellipse([cx - 10, by - 338, cx + 10, by - 318], fill=rgba(accent_rgb), outline=o, width=2)
    add_grain(im, seed=seed, strength=4)
    return finish(im, 148, 210)


# ----------------------------------------------------------------------
# 1. NINJA CASTLE INTERIOR (Assets/Resources/FantasiaNinjaCastle/)
# ----------------------------------------------------------------------
def build_ninja_castle_sprites():
    out_c = (24, 24, 30)
    timber = (56, 52, 62)
    plaster = (224, 218, 206)
    crimson = (158, 36, 44)
    gold = (222, 180, 76)
    tatami = (156, 162, 108)
    wood = (88, 68, 56)

    save_asset(draw_jp_floor_tile(tatami, (42, 40, 56), (94, 98, 64), (72, 64, 52), (56, 48, 40), out_c, "tatami", 101, crimson),
               os.path.join(NINJA_DIR, "ninja_floor_tatami.png"), 0.5, 0.6)
    save_asset(draw_jp_floor_tile(wood, (62, 46, 38), (48, 34, 28), (64, 48, 38), (48, 36, 28), out_c, "wood", 102),
               os.path.join(NINJA_DIR, "ninja_floor_wood.png"), 0.5, 0.6)
    save_asset(draw_jp_floor_tile((54, 48, 58), crimson, (36, 32, 40), (42, 36, 46), (32, 28, 36), out_c, "dais", 103, gold),
               os.path.join(NINJA_DIR, "ninja_floor_dais.png"), 0.5, 0.6)
    save_asset(draw_jp_carpet_tile(crimson, (94, 20, 28), gold, (238, 224, 194), 104, sakura=False),
               os.path.join(NINJA_DIR, "ninja_carpet_crimson.png"), 0.5, 0.5)

    w_se = draw_jp_wall_se(plaster, timber, (68, 52, 46), crimson, gold, out_c, "wall", "ninja", 111)
    save_asset(w_se, os.path.join(NINJA_DIR, "ninja_wall_se.png"), 0.5, 0.1816)
    save_asset(w_se.transpose(Image.FLIP_LEFT_RIGHT), os.path.join(NINJA_DIR, "ninja_wall_sw.png"), 0.5, 0.1816)

    s_se = draw_jp_wall_se(plaster, timber, (68, 52, 46), crimson, gold, out_c, "shoji", "ninja", 112)
    save_asset(s_se, os.path.join(NINJA_DIR, "ninja_shoji_se.png"), 0.5, 0.1816)
    save_asset(s_se.transpose(Image.FLIP_LEFT_RIGHT), os.path.join(NINJA_DIR, "ninja_shoji_sw.png"), 0.5, 0.1816)

    save_asset(draw_jp_door_se(timber, (78, 58, 48), gold, (255, 224, 148), out_c, crimson),
               os.path.join(NINJA_DIR, "ninja_door_se.png"), 0.5, 0.1809)

    save_asset(draw_jp_pillar((62, 54, 62), crimson, gold, (88, 92, 100), out_c, 121),
               os.path.join(NINJA_DIR, "ninja_pillar.png"), 0.5, 0.12)
    save_asset(draw_jp_lantern((68, 50, 42), (255, 228, 156), (255, 196, 86), gold, out_c, 122),
               os.path.join(NINJA_DIR, "ninja_lantern.png"), 0.5, 0.11)
    save_asset(draw_jp_chest((50, 44, 54), crimson, gold, (236, 224, 186), out_c, 123),
               os.path.join(NINJA_DIR, "ninja_chest.png"), 0.5, 0.20)
    save_asset(draw_armor_stand((46, 48, 60), crimson, gold, out_c, horned=True, seed=124),
               os.path.join(NINJA_DIR, "ninja_armor_stand.png"), 0.5, 0.14)

    # HERO PROP: Kage Audience Throne + Golden Shuriken Byobu Folding Screen (224x270)
    im = Image.new("RGBA", (448, 540), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_c)
    cx, by = 224, 486
    draw_iso_box(dr, cx, by, 188, 94, 30, rgba((76, 62, 56)), rgba((56, 44, 40)), rgba((42, 34, 32)), o, 3)
    draw_iso_box(dr, cx, by - 44, 140, 70, 24, rgba((154, 160, 108)), rgba(crimson), rgba((106, 24, 32)), o, 3)
    # 4-panel Golden Byobu folding screen behind Kage seat
    panels = [
        [(cx - 156, by - 142), (cx - 80, by - 166), (cx - 80, by - 376), (cx - 156, by - 352)],
        [(cx - 80, by - 166), (cx, by - 152), (cx, by - 362), (cx - 80, by - 376)],
        [(cx, by - 152), (cx + 80, by - 166), (cx + 80, by - 376), (cx, by - 362)],
        [(cx + 80, by - 166), (cx + 156, by - 142), (cx + 156, by - 352), (cx + 80, by - 376)],
    ]
    for pi, pts in enumerate(panels):
        c = (232, 192, 86) if pi % 2 == 0 else (216, 174, 72)
        dr.polygon(pts, fill=rgba(c), outline=o)
        # Black lacquer frame border
        for k in range(4):
            dr.line([pts[k], pts[(k + 1) % 4]], fill=rgba((42, 36, 42)), width=7)
    # Painted crimson clouds & giant dark-gold shuriken clan crest on screen
    dr.ellipse([cx - 64, by - 318, cx + 64, by - 198], fill=rgba(crimson, 210), outline=o, width=3)
    draw_shuriken(dr, cx, by - 258, 48, (248, 220, 114), out_c)
    # Lacquered Kage Seat Cushion & Commander Armrests
    draw_iso_box(dr, cx, by - 92, 68, 34, 24, rgba((182, 42, 52)), rgba((138, 28, 38)), rgba((104, 20, 28)), o, 3)
    dr.line([(cx - 48, by - 118), (cx + 48, by - 118)], fill=rgba(gold), width=4)
    # Low lacquered Kage Desk with katana on stand in front
    draw_iso_box(dr, cx, by - 22, 62, 31, 22, rgba((56, 44, 48)), rgba((42, 32, 36)), rgba((30, 24, 28)), o, 3)
    dr.line([(cx - 42, by - 58), (cx + 42, by - 58)], fill=rgba((224, 232, 242)), width=5)
    dr.line([(cx - 42, by - 58), (cx - 24, by - 58)], fill=rgba(crimson), width=7)
    add_grain(im, seed=131, strength=4)
    save_asset(finish(im, 224, 270), os.path.join(NINJA_DIR, "ninja_kage_throne.png"), 0.5, 0.16)

    # HERO PROP: Shinobi Weapon Rack (172x152)
    im = Image.new("RGBA", (344, 304), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 172, 256
    draw_iso_box(dr, cx, by, 108, 54, 18, rgba((78, 56, 44)), rgba((58, 40, 32)), rgba((42, 28, 24)), o, 3)
    # Upright wooden rack frame
    dr.rectangle([cx - 72, by - 178, cx - 56, by - 40], fill=rgba((68, 46, 36)), outline=o, width=3)
    dr.rectangle([cx + 56, by - 178, cx + 72, by - 40], fill=rgba((68, 46, 36)), outline=o, width=3)
    dr.rectangle([cx - 80, by - 186, cx + 80, by - 168], fill=rgba(crimson), outline=o, width=3)
    # 3 Katanas & Wakizashi resting horizontally
    for ky, blade_len in [(by - 142, 92), (by - 106, 82), (by - 72, 68)]:
        dr.line([(cx - blade_len, ky), (cx + blade_len, ky)], fill=rgba((220, 228, 240)), width=9)
        dr.line([(cx - blade_len, ky), (cx - blade_len + 34, ky)], fill=rgba(crimson), width=11)
        dr.rectangle([cx - blade_len + 30, ky - 11, cx - blade_len + 38, ky + 11], fill=rgba(gold), outline=o, width=2)
    add_grain(im, seed=132, strength=4)
    save_asset(finish(im, 172, 152), os.path.join(NINJA_DIR, "ninja_weapon_rack.png"), 0.5, 0.20)

    # HERO PROP: Shinobi Strategy Scroll Table (190x156)
    im = Image.new("RGBA", (380, 312), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 190, 260
    draw_iso_box(dr, cx, by, 126, 63, 20, rgba((66, 48, 40)), rgba((50, 36, 30)), rgba((38, 26, 22)), o, 3)
    draw_iso_box(dr, cx, by - 50, 134, 67, 22, rgba((88, 62, 48)), rgba((64, 44, 34)), rgba((48, 32, 26)), o, 3)
    # Unrolled parchment strategy map scroll
    dr.polygon([(cx - 58, by - 118), (cx + 46, by - 166), (cx + 76, by - 148), (cx - 28, by - 100)],
               fill=rgba((238, 224, 188)), outline=o)
    dr.line([(cx - 20, by - 122), (cx + 32, by - 146)], fill=rgba(crimson), width=4)
    dr.ellipse([cx + 4, by - 140, cx + 18, by - 126], fill=rgba(crimson), outline=o, width=2)
    # Rolled extra scrolls & kunai
    dr.rectangle([cx - 84, by - 128, cx - 54, by - 114], fill=rgba((214, 196, 154)), outline=o, width=2)
    dr.rectangle([cx + 50, by - 126, cx + 78, by - 114], fill=rgba(crimson), outline=o, width=2)
    add_grain(im, seed=133, strength=4)
    save_asset(finish(im, 190, 156), os.path.join(NINJA_DIR, "ninja_scroll_table.png"), 0.5, 0.22)
    print(f"Saved 16 Ninja Castle Interior sprites + .meta -> {NINJA_DIR}")


# ----------------------------------------------------------------------
# 2. MIKO SHRINE HALL INTERIOR (Assets/Resources/FantasiaMikoHall/)
# ----------------------------------------------------------------------
def build_miko_hall_sprites():
    out_c = (52, 28, 24)
    vermilion = (196, 52, 42)
    hinoki = (206, 166, 114)
    plaster = (248, 242, 232)
    gold = (238, 196, 78)
    tatami = (168, 182, 122)
    sakura = (255, 186, 208)

    save_asset(draw_jp_floor_tile(hinoki, vermilion, (152, 112, 68), (168, 128, 82), (138, 102, 62), out_c, "wood", 201),
               os.path.join(MIKO_DIR, "miko_floor_hinoki.png"), 0.5, 0.6)
    save_asset(draw_jp_floor_tile(tatami, vermilion, (112, 126, 74), (132, 98, 62), (108, 78, 48), out_c, "tatami", 202, gold),
               os.path.join(MIKO_DIR, "miko_floor_tatami.png"), 0.5, 0.6)
    save_asset(draw_jp_floor_tile((244, 234, 218), vermilion, (186, 148, 92), (196, 164, 124), (166, 134, 98), out_c, "dais", 203, gold),
               os.path.join(MIKO_DIR, "miko_floor_sanctum.png"), 0.5, 0.6)
    save_asset(draw_jp_carpet_tile(vermilion, (142, 30, 26), gold, sakura, 204, sakura=True),
               os.path.join(MIKO_DIR, "miko_carpet_vermilion.png"), 0.5, 0.5)

    w_se = draw_jp_wall_se(plaster, vermilion, (166, 126, 84), vermilion, gold, out_c, "wall", "miko", 211)
    save_asset(w_se, os.path.join(MIKO_DIR, "miko_wall_se.png"), 0.5, 0.1816)
    save_asset(w_se.transpose(Image.FLIP_LEFT_RIGHT), os.path.join(MIKO_DIR, "miko_wall_sw.png"), 0.5, 0.1816)

    s_se = draw_jp_wall_se(plaster, vermilion, (166, 126, 84), vermilion, gold, out_c, "shoji", "miko", 212)
    save_asset(s_se, os.path.join(MIKO_DIR, "miko_shoji_se.png"), 0.5, 0.1816)
    save_asset(s_se.transpose(Image.FLIP_LEFT_RIGHT), os.path.join(MIKO_DIR, "miko_shoji_sw.png"), 0.5, 0.1816)

    save_asset(draw_jp_door_se(vermilion, (176, 132, 86), gold, (255, 236, 198), out_c, (158, 38, 34)),
               os.path.join(MIKO_DIR, "miko_door_se.png"), 0.5, 0.1809)

    save_asset(draw_jp_pillar(vermilion, (148, 32, 28), gold, (186, 178, 166), out_c, 221),
               os.path.join(MIKO_DIR, "miko_pillar.png"), 0.5, 0.12)
    save_asset(draw_jp_lantern(vermilion, (255, 240, 214), (255, 210, 140), gold, out_c, 222),
               os.path.join(MIKO_DIR, "miko_lantern.png"), 0.5, 0.11)
    save_asset(draw_jp_chest(vermilion, (238, 226, 206), gold, sakura, out_c, 223),
               os.path.join(MIKO_DIR, "miko_chest.png"), 0.5, 0.20)

    # HERO PROP: Sacred Miko Honden Mirror Altar (228x272)
    im = Image.new("RGBA", (456, 544), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_c)
    cx, by = 228, 490
    # 2-tier hinoki & vermilion sacred dais
    draw_iso_box(dr, cx, by, 192, 96, 30, rgba(hinoki), rgba((178, 138, 88)), rgba((148, 112, 68)), o, 3)
    draw_iso_box(dr, cx, by - 44, 142, 71, 24, rgba(vermilion), rgba((154, 36, 30)), rgba((118, 26, 22)), o, 3)
    # Miniature Sacred Honden Torii Shrine Arch behind altar
    for side in (-1, 1):
        px = cx + side * 112
        dr.rectangle([px - 14, by - 368, px + 14, by - 110], fill=rgba(vermilion), outline=o, width=3)
    dr.polygon([(cx - 154, by - 376), (cx + 154, by - 376), (cx + 138, by - 344), (cx - 138, by - 344)],
               fill=rgba(vermilion), outline=o)
    dr.polygon([(cx - 160, by - 392), (cx + 160, by - 392), (cx + 148, by - 372), (cx - 148, by - 372)],
               fill=rgba((62, 66, 76)), outline=o)
    # Golden Shinto Roof Chigi ornaments
    dr.polygon([(cx - 110, by - 392), (cx - 140, by - 442), (cx - 122, by - 448), (cx - 94, by - 392)], fill=rgba(gold), outline=o)
    dr.polygon([(cx + 110, by - 392), (cx + 140, by - 442), (cx + 122, by - 448), (cx + 94, by - 392)], fill=rgba(gold), outline=o)
    # Braided Shimenawa rope & white Shide hanging across arch
    dr.line([(cx - 112, by - 332), (cx, by - 314), (cx + 112, by - 332)], fill=rgba((224, 190, 108)), width=14)
    for sx in (-64, 0, 64):
        dr.polygon([(cx + sx - 8, by - 318), (cx + sx + 8, by - 318), (cx + sx + 12, by - 280), (cx + sx - 6, by - 274)],
                   fill=(254, 252, 248, 255), outline=o)
    # Radiant Sacred Mirror (Yata-no-Kagami) on golden lotus pedestal!
    add_glow_ellipse(im, [cx - 92, by - 310, cx + 92, by - 136], (255, 224, 146), alpha=125, blur=16)
    dr = ImageDraw.Draw(im)
    dr.polygon([(cx - 48, by - 126), (cx + 48, by - 126), (cx + 30, by - 170), (cx - 30, by - 170)], fill=rgba(gold), outline=o)
    dr.ellipse([cx - 56, by - 276, cx + 56, by - 164], fill=rgba(gold), outline=o, width=4)
    dr.ellipse([cx - 42, by - 262, cx + 42, by - 178], fill=(246, 252, 255, 255), outline=rgba((186, 154, 72)), width=3)
    dr.ellipse([cx - 26, by - 250, cx + 10, by - 210], fill=(255, 255, 255, 220))
    # Twin sakaki branches with sakura blossoms flanking altar
    for side in (-1, 1):
        vx = cx + side * 78
        dr.ellipse([vx - 14, by - 154, vx + 14, by - 118], fill=(248, 244, 236, 255), outline=o, width=2)
        draw_sakura_blossom(dr, vx, by - 170, 14, sakura, gold, (158, 56, 86))
        draw_sakura_blossom(dr, vx + side * 12, by - 156, 11, sakura, gold, (158, 56, 86))
    add_grain(im, seed=231, strength=4)
    save_asset(finish(im, 228, 272), os.path.join(MIKO_DIR, "miko_sacred_altar.png"), 0.5, 0.16)

    # HERO PROP: Saisenbako Offering Box (164x140)
    im = Image.new("RGBA", (328, 280), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 164, 234
    draw_iso_box(dr, cx, by, 108, 54, 76, rgba((184, 138, 86)), rgba((154, 110, 64)), rgba((124, 84, 46)), o, 3)
    # Slatted top grating
    for k in range(-3, 4):
        dr.line([(cx - 46 + k * 14, by - 102 - k * 7), (cx + 12 + k * 14, by - 131 - k * 7)], fill=o, width=4)
    # Vermilion front plaque with gold crest
    dr.polygon([(cx - 54, by - 58), (cx - 12, by - 37), (cx - 12, by - 14), (cx - 54, by - 35)], fill=rgba(vermilion), outline=rgba(gold))
    add_grain(im, seed=232, strength=4)
    save_asset(finish(im, 164, 140), os.path.join(MIKO_DIR, "miko_offering_box.png"), 0.5, 0.20)

    # HERO PROP: Kagura Ceremonial Taiko Drum (164x172)
    im = Image.new("RGBA", (328, 344), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 164, 292
    # Vermilion lacquer trestle stand
    draw_iso_box(dr, cx, by, 76, 38, 22, rgba(vermilion), rgba((154, 34, 28)), rgba((118, 24, 20)), o, 3)
    for side in (-1, 1):
        dr.rectangle([cx + side * 44 - 8, by - 160, cx + side * 44 + 8, by - 34], fill=rgba(vermilion), outline=o, width=3)
    # Barrel drum body & cream parchment head with gold studs & tomoe crest
    dr.ellipse([cx - 64, by - 224, cx + 64, by - 100], fill=rgba((142, 46, 34)), outline=o, width=4)
    dr.ellipse([cx - 52, by - 216, cx + 52, by - 108], fill=rgba((246, 236, 210)), outline=rgba(gold), width=4)
    # Swirling crimson triple tomoe motif
    for k in range(3):
        ang = k * math.tau / 3.0
        tx = cx + math.cos(ang) * 20
        ty = by - 162 + math.sin(ang) * 20
        dr.ellipse([tx - 11, ty - 11, tx + 11, ty + 11], fill=rgba(vermilion), outline=o, width=2)
    # Pair of wooden bachi drumsticks resting on stand
    dr.line([(cx - 54, by - 64), (cx + 38, by - 88)], fill=rgba(hinoki), width=7)
    dr.line([(cx - 48, by - 54), (cx + 44, by - 78)], fill=rgba(hinoki), width=7)
    add_grain(im, seed=233, strength=4)
    save_asset(finish(im, 164, 172), os.path.join(MIKO_DIR, "miko_taiko_drum.png"), 0.5, 0.18)

    # HERO PROP: Ofuda Talisman & Incense Table (186x154)
    im = Image.new("RGBA", (372, 308), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 186, 256
    draw_iso_box(dr, cx, by, 122, 61, 18, rgba(vermilion), rgba((154, 34, 28)), rgba((118, 24, 20)), o, 3)
    draw_iso_box(dr, cx, by - 48, 130, 65, 20, rgba(hinoki), rgba(vermilion), rgba((138, 30, 26)), o, 3)
    # Stacks of white & vermilion Ofuda talisman slips
    for ox, oy in [(cx - 46, by - 118), (cx - 10, by - 134), (cx + 28, by - 122)]:
        dr.polygon([(ox - 16, oy), (ox + 8, oy - 12), (ox + 22, oy - 4), (ox - 2, oy + 8)],
                   fill=(252, 248, 238, 255), outline=o)
        dr.line([(ox - 4, oy - 4), (ox + 10, oy - 4)], fill=rgba(vermilion), width=3)
    # Golden incense burner & sakura branch vase
    dr.ellipse([cx + 44, by - 146, cx + 74, by - 122], fill=rgba(gold), outline=o, width=2)
    draw_sakura_blossom(dr, cx - 64, by - 144, 12, sakura, gold, (158, 56, 86))
    add_grain(im, seed=234, strength=4)
    save_asset(finish(im, 186, 154), os.path.join(MIKO_DIR, "miko_ofuda_table.png"), 0.5, 0.22)
    print(f"Saved 16 Miko Shrine Hall Interior sprites + .meta -> {MIKO_DIR}")


# ----------------------------------------------------------------------
# 3. JAPAN PAGODA-CASTLE INTERIOR (Assets/Resources/FantasiaJapanCastle/)
# ----------------------------------------------------------------------
def build_japan_castle_sprites():
    out_c = (44, 26, 22)
    vermilion = (182, 46, 40)
    ebony = (52, 40, 44)
    cedar = (168, 118, 76)
    plaster = (246, 238, 226)
    gold = (240, 198, 80)
    tatami = (176, 184, 126)
    sakura = (255, 184, 208)

    save_asset(draw_jp_floor_tile(cedar, vermilion, (118, 78, 48), (132, 90, 56), (104, 68, 42), out_c, "wood", 301),
               os.path.join(JAPAN_DIR, "jp_floor_cedar.png"), 0.5, 0.6)
    save_asset(draw_jp_floor_tile(tatami, ebony, (118, 126, 78), (112, 82, 54), (88, 64, 42), out_c, "tatami", 302, gold),
               os.path.join(JAPAN_DIR, "jp_floor_tatami.png"), 0.5, 0.6)
    save_asset(draw_jp_floor_tile(ebony, vermilion, (34, 26, 30), (42, 30, 34), (30, 22, 26), out_c, "dais", 303, gold),
               os.path.join(JAPAN_DIR, "jp_floor_dais.png"), 0.5, 0.6)
    save_asset(draw_jp_carpet_tile((168, 38, 52), (106, 22, 34), gold, sakura, 304, sakura=True),
               os.path.join(JAPAN_DIR, "jp_carpet_sakura.png"), 0.5, 0.5)

    w_se = draw_jp_wall_se(plaster, vermilion, (108, 68, 46), vermilion, gold, out_c, "wall", "japan", 311)
    save_asset(w_se, os.path.join(JAPAN_DIR, "jp_wall_se.png"), 0.5, 0.1816)
    save_asset(w_se.transpose(Image.FLIP_LEFT_RIGHT), os.path.join(JAPAN_DIR, "jp_wall_sw.png"), 0.5, 0.1816)

    s_se = draw_jp_wall_se(plaster, vermilion, (108, 68, 46), vermilion, gold, out_c, "shoji", "japan", 312)
    save_asset(s_se, os.path.join(JAPAN_DIR, "jp_shoji_se.png"), 0.5, 0.1816)
    save_asset(s_se.transpose(Image.FLIP_LEFT_RIGHT), os.path.join(JAPAN_DIR, "jp_shoji_sw.png"), 0.5, 0.1816)

    save_asset(draw_jp_door_se(vermilion, (116, 72, 48), gold, (255, 232, 186), out_c, (148, 34, 42)),
               os.path.join(JAPAN_DIR, "jp_door_se.png"), 0.5, 0.1809)

    save_asset(draw_jp_pillar(vermilion, ebony, gold, (152, 148, 144), out_c, 321),
               os.path.join(JAPAN_DIR, "jp_pillar.png"), 0.5, 0.12)
    save_asset(draw_jp_lantern(ebony, (255, 236, 190), (255, 204, 114), gold, out_c, 322),
               os.path.join(JAPAN_DIR, "jp_lantern.png"), 0.5, 0.11)
    save_asset(draw_jp_chest(vermilion, ebony, gold, sakura, out_c, 323),
               os.path.join(JAPAN_DIR, "jp_chest.png"), 0.5, 0.20)
    save_asset(draw_armor_stand(vermilion, ebony, gold, out_c, horned=False, seed=324),
               os.path.join(JAPAN_DIR, "jp_armor_stand.png"), 0.5, 0.14)

    # HERO PROP: Imperial Shogun Throne + Gold-Leaf Sakura Byobu (228x272)
    im = Image.new("RGBA", (456, 544), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    o = rgba(out_c)
    cx, by = 228, 490
    draw_iso_box(dr, cx, by, 192, 96, 30, rgba(ebony), rgba((38, 28, 32)), rgba((28, 20, 24)), o, 3)
    draw_iso_box(dr, cx, by - 44, 144, 72, 24, rgba(tatami), rgba(vermilion), rgba((132, 28, 26)), o, 3)
    # 4-panel Towering Gold-Leaf Imperial Byobu painted with blossoming sakura tree & golden sun
    panels = [
        [(cx - 160, by - 144), (cx - 80, by - 168), (cx - 80, by - 386), (cx - 160, by - 362)],
        [(cx - 80, by - 168), (cx, by - 154), (cx, by - 372), (cx - 80, by - 386)],
        [(cx, by - 154), (cx + 80, by - 168), (cx + 80, by - 386), (cx, by - 372)],
        [(cx + 80, by - 168), (cx + 160, by - 144), (cx + 160, by - 362), (cx + 80, by - 386)],
    ]
    for pi, pts in enumerate(panels):
        c = (248, 212, 102) if pi % 2 == 0 else (232, 192, 84)
        dr.polygon(pts, fill=rgba(c), outline=o)
        for k in range(4):
            dr.line([pts[k], pts[(k + 1) % 4]], fill=rgba(vermilion), width=7)
    # Crimson sun disc & blossoming sakura branches across gold byobu
    dr.ellipse([cx - 48, by - 344, cx + 48, by - 248], fill=rgba(vermilion, 215), outline=rgba(gold), width=3)
    dr.line([(cx - 134, by - 220), (cx - 44, by - 266), (cx + 42, by - 252), (cx + 130, by - 294)],
            fill=rgba((86, 44, 34)), width=7)
    for bx, by_off, br in [(-112, 240, 15), (-68, 276, 17), (-18, 260, 16), (34, 254, 17), (86, 286, 16), (118, 304, 14)]:
        draw_sakura_blossom(dr, cx + bx, by - by_off, br, sakura, (255, 236, 128), (156, 48, 76))
    # Imperial Lacquer Shogun Throne Chair with crimson silk cushions & gold armrests
    draw_iso_box(dr, cx, by - 92, 74, 37, 26, rgba((186, 38, 52)), rgba((138, 24, 36)), rgba((102, 18, 28)), o, 3)
    for side in (-1, 1):
        ax = cx + side * 68
        dr.rectangle([ax - 12, by - 168, ax + 12, by - 104], fill=rgba(ebony), outline=o, width=3)
        dr.ellipse([ax - 12, by - 178, ax + 12, by - 158], fill=rgba(gold), outline=o, width=2)
    # Imperial Katana Stand on low dais table
    draw_iso_box(dr, cx, by - 20, 58, 29, 20, rgba(vermilion), rgba(ebony), rgba((34, 24, 28)), o, 3)
    dr.line([(cx - 40, by - 54), (cx + 40, by - 54)], fill=rgba((232, 238, 248)), width=5)
    add_grain(im, seed=331, strength=4)
    save_asset(finish(im, 228, 272), os.path.join(JAPAN_DIR, "jp_shogun_throne.png"), 0.5, 0.16)

    # HERO PROP: Imperial Tea Table & Zabuton Cushions (188x152)
    im = Image.new("RGBA", (376, 304), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 188, 254
    # Flanking crimson silk zabuton floor cushions
    for zx, zy in [(cx - 104, by - 54), (cx + 104, by - 54)]:
        draw_iso_box(dr, zx, zy, 44, 22, 12, rgba((184, 44, 58)), rgba((138, 30, 42)), rgba((106, 22, 32)), o, 2)
    # Low black-and-gold lacquer chabudai tea table
    draw_iso_box(dr, cx, by - 12, 92, 46, 38, rgba(ebony), rgba((38, 28, 32)), rgba((28, 20, 24)), o, 3)
    dr.polygon([(cx, by - 128), (cx + 76, by - 90), (cx, by - 52), (cx - 76, by - 90)],
               fill=rgba((72, 48, 44)), outline=rgba(gold))
    # Matcha ceramic teapot & tea cups + dango tray
    dr.ellipse([cx - 16, by - 110, cx + 16, by - 82], fill=rgba((62, 122, 86)), outline=o, width=2)
    for tx, ty in [(cx - 38, by - 92), (cx + 34, by - 88)]:
        dr.ellipse([tx - 10, ty - 8, tx + 10, ty + 8], fill=rgba((244, 238, 224)), outline=o, width=2)
        dr.ellipse([tx - 6, ty - 5, tx + 6, ty + 3], fill=rgba((112, 174, 96)))
    # Dango skewers on small plate
    for dx, dc in [(-12, sakura), (0, (248, 246, 236)), (12, (124, 184, 102))]:
        dr.ellipse([cx + dx - 6, by - 76, cx + dx + 6, by - 64], fill=rgba(dc), outline=o, width=1)
    add_grain(im, seed=332, strength=4)
    save_asset(finish(im, 188, 152), os.path.join(JAPAN_DIR, "jp_tea_table.png"), 0.5, 0.22)

    # HERO PROP: Blooming Imperial Sakura Bonsai Pedestal (146x188)
    im = Image.new("RGBA", (292, 376), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 146, 334
    # Tall carved ebony display stand
    draw_iso_box(dr, cx, by, 68, 34, 86, rgba(ebony), rgba((42, 30, 34)), rgba((30, 22, 26)), o, 3)
    # Ceramic turquoise bonsai tray
    draw_iso_box(dr, cx, by - 106, 56, 28, 26, rgba((46, 134, 142)), rgba((34, 106, 114)), rgba((26, 82, 90)), o, 3)
    # Gnarled sculpted dark bonsai trunk
    dr.line([(cx - 6, by - 146), (cx - 18, by - 196), (cx + 12, by - 236), (cx - 14, by - 268)], fill=rgba((84, 52, 40)), width=14)
    dr.line([(cx - 10, by - 208), (cx - 56, by - 232)], fill=rgba((84, 52, 40)), width=9)
    dr.line([(cx + 6, by - 228), (cx + 58, by - 242)], fill=rgba((84, 52, 40)), width=9)
    # Lush pink sakura canopy clouds + crisp blossom clusters
    for bx, by_c, br, col in [
        (cx - 54, by - 240, 34, (246, 152, 184)), (cx + 52, by - 246, 34, (246, 152, 184)),
        (cx, by - 274, 42, (255, 178, 206)), (cx - 26, by - 258, 32, (255, 198, 218)),
        (cx + 28, by - 262, 32, (255, 198, 218)),
    ]:
        dr.ellipse([bx - br, by_c - br * 0.78, bx + br, by_c + br * 0.78], fill=rgba(col), outline=rgba((146, 54, 84)), width=2)
    for bx, by_c in [(cx - 48, by - 242), (cx - 16, by - 276), (cx + 18, by - 270), (cx + 50, by - 248), (cx, by - 252)]:
        draw_sakura_blossom(dr, bx, by_c, 11, (255, 222, 234), gold, (158, 56, 86))
    add_grain(im, seed=333, strength=4)
    save_asset(finish(im, 146, 188), os.path.join(JAPAN_DIR, "jp_bonsai_stand.png"), 0.5, 0.16)
    print(f"Saved 16 Japan Pagoda-Castle Interior sprites + .meta -> {JAPAN_DIR}")


if __name__ == "__main__":
    build_ninja_castle_sprites()
    build_miko_hall_sprites()
    build_japan_castle_sprites()
