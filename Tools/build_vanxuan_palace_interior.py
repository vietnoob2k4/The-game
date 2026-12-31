#!/usr/bin/env python3
"""
High-detail 2x-supersampled 2.5D isometric Ancient Vietnamese Imperial Palace interior
sprite generator + Unity .meta writer for:
  "Bên trong Hoàng Cung Vạn Xuân" (Đại Điện Thái Hòa Vạn Xuân) -> Assets/Resources/FantasiaVanXuanPalace/

Pixel-locked geometry matching FantasiaJapanCastleMap25D / FantasiaCastleInteriorMap25D:
  - Floors:  128x80, pivot (0.5, 0.6)
  - Carpets: 128x66, pivot (0.5, 0.5)
  - Walls / Windows: 136x212, pivot (0.5, 0.1816)
  - Door:    128x199, pivot (0.5, 0.1809)
  - 9 bespoke Vietnamese Imperial props + 3 festive Tet pots copied into Resources/FantasiaVanXuanPalace/
"""
import hashlib
import math
import os
import random
import shutil
from PIL import Image, ImageDraw, ImageFilter

REPO = "/home/pc/My project"
OUT_DIR = os.path.join(REPO, "Assets/Resources/FantasiaVanXuanPalace")
SPR_VX = os.path.join(REPO, "Assets/Sprites/FantasiaVanXuan")
os.makedirs(OUT_DIR, exist_ok=True)


def clamp(v, lo=0, hi=255):
    return max(lo, min(hi, int(round(v))))


def shade(rgb, f):
    return (clamp(rgb[0] * f), clamp(rgb[1] * f), clamp(rgb[2] * f))


def rgba(rgb, a=255):
    return (rgb[0], rgb[1], rgb[2], a)


def add_grain(im, seed=1, strength=5, mask_alpha_min=200):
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


def draw_iso_box(dr, cx, by, rx, ry, h, top_c, left_c, right_c, outline=(46, 28, 20, 255), lw=2):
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


def add_glow_ellipse(im, bbox, color_rgb, alpha=95, blur=10):
    g = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse(bbox, fill=rgba(color_rgb, alpha))
    im.alpha_composite(g.filter(ImageFilter.GaussianBlur(blur)))


def draw_blossom(dr, cx, cy, r, petal_c, center_c=(255, 226, 98), outline=(146, 56, 62)):
    for k in range(5):
        ang = k * math.tau / 5.0 - math.pi / 2.0
        px = cx + math.cos(ang) * r * 0.66
        py = cy + math.sin(ang) * r * 0.66
        pr = r * 0.54
        dr.ellipse([px - pr, py - pr, px + pr, py + pr], fill=rgba(petal_c), outline=rgba(outline, 190), width=1)
    dr.ellipse([cx - r * 0.28, cy - r * 0.28, cx + r * 0.28, cy + r * 0.28], fill=rgba(center_c))


def draw_dongson_star(dr, cx, cy, rx, ry, rays=12, fill_c=(244, 206, 92), ol_c=(92, 66, 36)):
    pts = []
    for k in range(rays * 2):
        ang = k * math.pi / rays
        s = 1.0 if k % 2 == 0 else 0.42
        pts.append((cx + math.cos(ang) * rx * s, cy + math.sin(ang) * ry * s))
    dr.polygon(pts, fill=rgba(fill_c), outline=rgba(ol_c))


def write_sprite_meta(png_path, pivot_x=0.5, pivot_y=0.5, ppu=100):
    meta_path = png_path + ".meta"
    rel = os.path.relpath(png_path, REPO).replace("\\", "/")
    h = hashlib.md5(("fantasia_vx_palace_v1:" + rel).encode("utf-8")).hexdigest()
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
  maxTextureSize: 1024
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
    maxTextureSize: 1024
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
"""
    with open(meta_path, "w", encoding="utf-8") as f:
        f.write(content)


def save_asset(im, name, piv_x=0.5, piv_y=0.5):
    p = os.path.join(OUT_DIR, name)
    im.save(p)
    write_sprite_meta(p, piv_x, piv_y)
    print(f"Saved {name}: {im.size} pivot=({piv_x},{piv_y})")


# ----------------------------------------------------------------------
# 1. FLOORS & IMPERIAL CARPET (exact 128x80 & 128x66 pixel-locked tiles)
# ----------------------------------------------------------------------
def draw_floor_tile(pattern="terracotta", seed=1):
    W, H = 256, 160
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    top, right, bot, left = (128, 2), (254, 65), (128, 128), (2, 65)
    slab_d = 14
    bot2, left2, right2 = (128, 128 + slab_d), (2, 65 + slab_d), (254, 65 + slab_d)

    if pattern == "terracotta":
        base_rgb = (182, 114, 76)
        line_rgb = (118, 66, 44)
        edge_l, edge_r = (134, 78, 52), (102, 58, 38)
        ol_rgb = (68, 40, 28)
    elif pattern == "jade":
        base_rgb = (224, 214, 184)
        line_rgb = (164, 150, 118)
        edge_l, edge_r = (178, 166, 134), (144, 132, 104)
        ol_rgb = (86, 72, 52)
    else:  # imperial lacquer dais
        base_rgb = (136, 30, 32)
        line_rgb = (228, 184, 72)
        edge_l, edge_r = (92, 20, 22), (68, 14, 18)
        ol_rgb = (54, 18, 18)

    dr.polygon([left, bot, bot2, left2], fill=rgba(edge_l))
    dr.polygon([bot, right, right2, bot2], fill=rgba(edge_r))
    dr.polygon([top, right, bot, left], fill=rgba(base_rgb))

    pat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pdr = ImageDraw.Draw(pat)
    rng = random.Random(seed)

    def iso_pt(u, v):
        return (top[0] + (u - v) * 126, top[1] + (u + v) * 63)

    if pattern == "terracotta":
        # Authentic Bát Tràng 2x2 warm square terracotta paving tiles with recessed mortar
        for iu in range(2):
            for iv in range(2):
                u0, u1 = iu * 0.5, (iu + 1) * 0.5
                v0, v1 = iv * 0.5, (iv + 1) * 0.5
                c = shade(base_rgb, 0.94 + rng.random() * 0.12)
                pdr.polygon([iso_pt(u0, v0), iso_pt(u1, v0), iso_pt(u1, v1), iso_pt(u0, v1)],
                            fill=rgba(c), outline=rgba(line_rgb, 215))
                pdr.line([iso_pt(u0 + 0.04, v0 + 0.04), iso_pt(u1 - 0.04, v0 + 0.04)],
                         fill=rgba(shade(c, 1.15), 140), width=2)
        # Subtle gold-bronze decorative center stud at the 4-tile intersection
        pdr.polygon([iso_pt(0.5, 0.43), iso_pt(0.57, 0.5), iso_pt(0.5, 0.57), iso_pt(0.43, 0.5)],
                    fill=rgba((146, 86, 54)), outline=rgba(line_rgb, 200))
    elif pattern == "jade":
        # Polished imperial cream-jade stone slabs with delicate bronze-gold isometric border inlay
        pdr.polygon([top, right, bot, left], fill=rgba(base_rgb))
        pdr.polygon([iso_pt(0.06, 0.06), iso_pt(0.94, 0.06), iso_pt(0.94, 0.94), iso_pt(0.06, 0.94)],
                    fill=rgba(shade(base_rgb, 1.03)), outline=rgba((204, 174, 102), 215))
        pdr.polygon([iso_pt(0.16, 0.16), iso_pt(0.84, 0.16), iso_pt(0.84, 0.84), iso_pt(0.16, 0.84)],
                    fill=rgba(base_rgb), outline=rgba(line_rgb, 165))
        pdr.polygon([iso_pt(0.35, 0.35), iso_pt(0.65, 0.35), iso_pt(0.65, 0.65), iso_pt(0.35, 0.65)],
                    fill=rgba((214, 200, 162)), outline=rgba((192, 162, 92), 195))
    else:
        # Raised gilded crimson imperial lacquer throne dais
        gold = (238, 194, 78)
        pdr.polygon([top, right, bot, left], fill=rgba(base_rgb))
        pdr.polygon([iso_pt(0.05, 0.05), iso_pt(0.95, 0.05), iso_pt(0.95, 0.95), iso_pt(0.05, 0.95)],
                    fill=rgba((110, 22, 24)), outline=rgba(gold, 245))
        pdr.polygon([iso_pt(0.13, 0.13), iso_pt(0.87, 0.13), iso_pt(0.87, 0.87), iso_pt(0.13, 0.87)],
                    fill=rgba(base_rgb), outline=rgba(gold, 235))
        pdr.polygon([iso_pt(0.28, 0.28), iso_pt(0.72, 0.28), iso_pt(0.72, 0.72), iso_pt(0.28, 0.72)],
                    fill=rgba((166, 38, 36)), outline=rgba(gold, 245))
        c = iso_pt(0.5, 0.5)
        draw_dongson_star(pdr, c[0], c[1], 24, 12, rays=8, fill_c=(248, 214, 102), ol_c=(126, 78, 24))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).polygon([top, right, bot, left], fill=255)
    im.paste(pat, (0, 0), mask)
    add_grain(im, seed=seed + 19, strength=4)

    dr = ImageDraw.Draw(im)
    dr.line([top, left], fill=rgba(shade(base_rgb, 1.18), 185), width=2)
    dr.line([top, right], fill=rgba(shade(base_rgb, 1.10), 175), width=2)
    for a, b in [(top, right), (right, bot), (bot, left), (left, top),
                 (left, left2), (bot, bot2), (right, right2), (left2, bot2), (bot2, right2)]:
        dr.line([a, b], fill=rgba(ol_rgb, 225), width=2)
    return finish(im, 128, 80)


def draw_imperial_carpet(seed=7):
    W, H = 256, 132
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    top, right, bot, left = (128, 3), (254, 66), (128, 129), (2, 66)

    def iso_pt(u, v):
        return (top[0] + (u - v) * 126, top[1] + (u + v) * 63)

    main_c = (178, 34, 34)
    deep_c = (132, 22, 24)
    gold_c = (242, 198, 78)

    dr.polygon([top, right, bot, left], fill=rgba(main_c))
    dr.polygon([iso_pt(0.06, 0.06), iso_pt(0.94, 0.06), iso_pt(0.94, 0.94), iso_pt(0.06, 0.94)], fill=rgba(deep_c))
    dr.polygon([iso_pt(0.12, 0.12), iso_pt(0.88, 0.12), iso_pt(0.88, 0.88), iso_pt(0.12, 0.88)], fill=rgba(gold_c))
    dr.polygon([iso_pt(0.17, 0.17), iso_pt(0.83, 0.17), iso_pt(0.83, 0.83), iso_pt(0.17, 0.83)], fill=rgba(main_c))
    # Woven imperial gold Đông Sơn sunburst emblem in center
    c = iso_pt(0.5, 0.5)
    draw_dongson_star(dr, c[0], c[1], 24, 12, rays=8, fill_c=gold_c, ol_c=deep_c)

    add_grain(im, seed=seed, strength=4)
    dr = ImageDraw.Draw(im)
    for a, b in [(top, right), (right, bot), (bot, left), (left, top)]:
        dr.line([a, b], fill=rgba((86, 18, 18), 220), width=2)
    return finish(im, 128, 66)


# ----------------------------------------------------------------------
# 2. IMPERIAL VIETNAMESE PALACE WALLS, MOON-LATTICE WINDOWS & DOOR
# ----------------------------------------------------------------------
def draw_palace_wall_se(variant="wall", seed=1):
    """Exact 136x212 (2x: 272x424) Vietnamese imperial palace wall."""
    W, H = 272, 424
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)

    OL      = (56, 32, 24)
    PLASTER = (238, 218, 174)
    TIMBER  = (146, 34, 30)   # Imperial vermilion lacquer beams
    WOOD_D  = (98, 52, 34)    # Carved ironwood dado
    GOLD    = (242, 198, 76)
    GOLD_D  = (186, 138, 42)
    RED_D   = (158, 32, 32)

    def wp(u, v):
        x = 10 + u * 252
        y_top = 138 - u * 126
        y = y_top + v * 274
        return (x, y)

    # Warm imperial ochre plaster body
    dr.polygon([wp(0, 0), wp(1, 0), wp(1, 1), wp(0, 1)], fill=rgba(PLASTER))
    # Lower carved dark ironwood wainscoting (bức bàn gỗ lim)
    dr.polygon([wp(0, 0.72), wp(1, 0.72), wp(1, 1.0), wp(0, 1.0)], fill=rgba(WOOD_D), outline=rgba(OL))
    for k in range(1, 5):
        u = k / 5.0
        dr.line([wp(u, 0.72), wp(u, 1.0)], fill=rgba((66, 34, 22), 210), width=2)
    # Recessed gold-trimmed dado panels
    for c in range(4):
        u0 = 0.10 + c * 0.21
        dr.polygon([wp(u0, 0.77), wp(u0 + 0.17, 0.77), wp(u0 + 0.17, 0.94), wp(u0, 0.94)],
                   fill=rgba((116, 62, 40)), outline=rgba(GOLD_D))

    # Top vermilion-and-gold lacquer cornice + side pillars
    dr.polygon([wp(0, 0.0), wp(1, 0.0), wp(1, 0.07), wp(0, 0.07)], fill=rgba((176, 46, 38)), outline=rgba(OL))
    dr.polygon([wp(0, 0.07), wp(1, 0.07), wp(1, 0.14), wp(0, 0.14)], fill=rgba(TIMBER), outline=rgba(OL))
    dr.polygon([wp(0, 0.68), wp(1, 0.68), wp(1, 0.73), wp(0, 0.73)], fill=rgba(TIMBER), outline=rgba(OL))
    dr.polygon([wp(0, 0.0), wp(0.08, 0.0), wp(0.08, 1.0), wp(0, 1.0)], fill=rgba(TIMBER), outline=rgba(OL))
    dr.polygon([wp(0.92, 0.0), wp(1.0, 0.0), wp(1.0, 1.0), wp(0.92, 1.0)], fill=rgba(TIMBER), outline=rgba(OL))
    for ku in (0.18, 0.50, 0.82):
        pt = wp(ku, 0.105)
        dr.ellipse([pt[0] - 5, pt[1] - 5, pt[0] + 5, pt[1] + 5], fill=rgba(GOLD), outline=rgba(OL), width=1)

    if variant == "window":
        # Backlit warm Vietnamese carved wooden lattice window with golden apricot/peach glow!
        paper_bg = (255, 234, 178)
        paper_hi = (255, 248, 218)
        dr.polygon([wp(0.14, 0.18), wp(0.86, 0.18), wp(0.86, 0.65), wp(0.14, 0.65)],
                   fill=rgba(WOOD_D), outline=rgba(OL))
        inner = [wp(0.18, 0.21), wp(0.82, 0.21), wp(0.82, 0.62), wp(0.18, 0.62)]
        dr.polygon(inner, fill=rgba(paper_bg), outline=rgba(OL))
        dr.polygon([wp(0.24, 0.25), wp(0.76, 0.25), wp(0.76, 0.58), wp(0.24, 0.58)], fill=rgba(paper_hi, 220))

        # Silhouette of blooming Mai & Đào branches outside the window
        dr.line([wp(0.20, 0.48), wp(0.52, 0.36), wp(0.78, 0.30)], fill=rgba((128, 72, 48), 130), width=4)
        for bu, bv, pc in [(0.34, 0.42, (255, 174, 198)), (0.50, 0.36, (255, 216, 78)),
                           (0.66, 0.32, (255, 174, 198)), (0.60, 0.46, (255, 216, 78))]:
            bp = wp(bu, bv)
            draw_blossom(dr, bp[0], bp[1], 8, pc, (255, 238, 150), (168, 92, 62))

        # Traditional Vietnamese ornate diamond + bar wood lattice (hoa văn chữ Thọ / song con tiện)
        for c in range(1, 5):
            u = 0.18 + c * (0.64 / 5.0)
            dr.line([wp(u, 0.21), wp(u, 0.62)], fill=rgba(TIMBER), width=3)
        for r in range(1, 4):
            v = 0.21 + r * (0.41 / 4.0)
            dr.line([wp(0.18, v), wp(0.82, v)], fill=rgba(TIMBER), width=3)
        # Central golden circular moon-frame accent inside window
        dr.polygon([wp(0.50, 0.26), wp(0.70, 0.415), wp(0.50, 0.57), wp(0.30, 0.415)],
                   outline=rgba(GOLD_D), width=4)

        gl = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(gl).polygon(inner, fill=rgba((255, 224, 148), 64))
        im.alpha_composite(gl.filter(ImageFilter.GaussianBlur(9)))
    else:
        # Imperial Hoành Phi (horizontal gilded lacquered plaque) + painted gold-brocade mural
        dr.polygon([wp(0.16, 0.18), wp(0.84, 0.18), wp(0.84, 0.34), wp(0.16, 0.34)],
                   fill=rgba(RED_D), outline=rgba(GOLD))
        dr.polygon([wp(0.20, 0.20), wp(0.80, 0.20), wp(0.80, 0.32), wp(0.20, 0.32)],
                   fill=rgba((132, 22, 24)), outline=rgba(GOLD))
        # Stylized golden imperial emblem dots across Hoành Phi plaque
        for du in (0.34, 0.50, 0.66):
            dp = wp(du, 0.26)
            dr.polygon([(dp[0], dp[1] - 7), (dp[0] + 7, dp[1]), (dp[0], dp[1] + 7), (dp[0] - 7, dp[1])],
                       fill=rgba(GOLD))

        # Lower golden silk tapestry panel with blooming Hoàng Mai & Đào Phai!
        dr.polygon([wp(0.18, 0.38), wp(0.82, 0.38), wp(0.82, 0.64), wp(0.18, 0.64)],
                   fill=rgba((232, 194, 96)), outline=rgba(TIMBER))
        dr.polygon([wp(0.21, 0.40), wp(0.79, 0.40), wp(0.79, 0.62), wp(0.21, 0.62)],
                   fill=rgba((244, 214, 126)), outline=rgba(GOLD_D))
        dr.line([wp(0.24, 0.56), wp(0.50, 0.48), wp(0.76, 0.44)], fill=rgba((86, 48, 30)), width=4)
        for bu, bv, pc in [(0.34, 0.52, (255, 206, 48)), (0.50, 0.48, (255, 166, 194)),
                           (0.66, 0.45, (255, 206, 48)), (0.58, 0.56, (255, 166, 194))]:
            bp = wp(bu, bv)
            draw_blossom(dr, bp[0], bp[1], 9, pc, (255, 240, 146), (144, 66, 44))

    add_grain(im, seed=seed + 31, strength=4)
    dr = ImageDraw.Draw(im)
    for a, b in [(wp(0, 0), wp(1, 0)), (wp(1, 0), wp(1, 1)), (wp(1, 1), wp(0, 1)), (wp(0, 1), wp(0, 0))]:
        dr.line([a, b], fill=rgba(OL), width=3)
    return finish(im, 136, 212)


def draw_palace_door_se():
    """Exact 128x199 (2x: 256x398) crimson lacquered double imperial Vietnamese palace door."""
    W, H = 256, 398
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    OL     = (54, 26, 20)
    FRAME  = (146, 32, 30)
    DOOR   = (168, 36, 32)
    GOLD   = (244, 200, 78)
    GLOW   = (255, 238, 174)
    WOOD_D = (96, 48, 30)

    def dp(u, v):
        x = 16 + u * 224
        y_top = 128 - u * 112
        y = y_top + v * 252
        return (x, y)

    dr.polygon([dp(0, 0), dp(1, 0), dp(1, 1), dp(0, 1)], fill=rgba(FRAME), outline=rgba(OL))
    # Golden arch lintel trim
    dr.polygon([dp(0.06, 0.04), dp(0.94, 0.04), dp(0.94, 0.12), dp(0.06, 0.12)], fill=rgba(GOLD), outline=rgba(OL))
    dr.polygon([dp(0.09, 0.14), dp(0.91, 0.14), dp(0.91, 0.98), dp(0.09, 0.98)], fill=rgba(DOOR), outline=rgba(OL))

    for u0, u1 in [(0.13, 0.46), (0.54, 0.87)]:
        # Upper warm sunlit palace lattice panel
        dr.polygon([dp(u0, 0.20), dp(u1, 0.20), dp(u1, 0.52), dp(u0, 0.52)],
                   fill=rgba(GLOW, 225), outline=rgba(OL))
        for k in range(1, 3):
            uk = u0 + (u1 - u0) * (k / 3.0)
            dr.line([dp(uk, 0.20), dp(uk, 0.52)], fill=rgba(WOOD_D), width=3)
        for r in range(1, 4):
            vr = 0.20 + 0.32 * (r / 4.0)
            dr.line([dp(u0, vr), dp(u1, vr)], fill=rgba(WOOD_D), width=3)
        # Lower crimson carved panel with gold border & decorative brass studs
        dr.polygon([dp(u0, 0.58), dp(u1, 0.58), dp(u1, 0.92), dp(u0, 0.92)],
                   fill=rgba((134, 24, 24)), outline=rgba(GOLD))
        for su in (u0 + 0.07, u1 - 0.07):
            for sv in (0.64, 0.86):
                sp = dp(su, sv)
                dr.ellipse([sp[0] - 4, sp[1] - 4, sp[0] + 4, sp[1] + 4], fill=rgba(GOLD), outline=rgba(OL))

    # Glowing exit light slit + golden lion-head ring handles
    dr.line([dp(0.50, 0.15), dp(0.50, 0.98)], fill=rgba(GLOW, 245), width=7)
    for hu in (0.43, 0.57):
        hp = dp(hu, 0.66)
        dr.ellipse([hp[0] - 7, hp[1] - 7, hp[0] + 7, hp[1] + 7], fill=rgba(GOLD), outline=rgba(OL), width=2)

    add_grain(im, seed=71, strength=4)
    return finish(im, 128, 199)


# ----------------------------------------------------------------------
# 3. BESPOKE ANCIENT VIETNAMESE IMPERIAL PROPS (2x supersampled)
# ----------------------------------------------------------------------
def draw_dragon_throne():
    """Ngai Vàng Vạn Xuân — Imperial Dragon Throne on 3-step gilded dais + 5-panel Tết Golden Screen."""
    W, H = 440, 472
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 220, 424
    OL     = (52, 24, 18, 255)
    RED_L  = (188, 38, 36, 255)
    RED_D  = (132, 22, 24, 255)
    EBONY  = (56, 30, 24, 255)
    GOLD   = (244, 198, 72, 255)
    GOLD_H = (255, 232, 132, 255)
    GOLD_D = (186, 134, 38, 255)

    # Soft ground shadow
    add_glow_ellipse(im, [cx - 178, by - 58, cx + 178, by + 26], (28, 14, 10), alpha=105, blur=12)

    # 1. Five-panel imperial golden folding screen behind throne (Bình phong Sơn Son Thếp Vàng)
    panels = [
        (cx - 166, cx - 102, by - 252, by - 270, by - 88, by - 104),
        (cx - 102, cx - 34,  by - 270, by - 284, by - 104, by - 116),
        (cx - 34,  cx + 34,  by - 284, by - 284, by - 116, by - 116),
        (cx + 34,  cx + 102, by - 284, by - 270, by - 116, by - 104),
        (cx + 102, cx + 166, by - 270, by - 252, by - 104, by - 88),
    ]
    for idx, (x0, x1, yt0, yt1, yb0, yb1) in enumerate(panels):
        c_fill = (242, 206, 98, 255) if idx % 2 == 0 else (232, 190, 84, 255)
        dr.polygon([(x0, yt0), (x1, yt1), (x1, yb1), (x0, yb0)], fill=c_fill, outline=RED_D)
        # Crimson-gold outer frame rails
        dr.line([(x0, yt0), (x1, yt1)], fill=RED_L, width=7)
        dr.line([(x0, yt0), (x0, yb0)], fill=RED_D, width=5)
        dr.line([(x1, yt1), (x1, yb1)], fill=RED_D, width=5)
    # Radiant crimson imperial sun & blooming Đào / Mai boughs across golden screen
    dr.ellipse([cx - 46, by - 252, cx + 46, by - 160], fill=(192, 46, 38, 235), outline=GOLD_D, width=3)
    dr.line([(cx - 146, by - 156), (cx - 54, by - 196), (cx + 42, by - 192), (cx + 148, by - 154)],
            fill=(88, 46, 28, 255), width=7)
    for bx, by_p, pc in [
        (cx - 130, by - 166, (255, 174, 200)), (cx - 88, by - 188, (255, 218, 66)),
        (cx - 40, by - 202, (255, 174, 200)), (cx + 38, by - 200, (255, 218, 66)),
        (cx + 88, by - 186, (255, 174, 200)), (cx + 130, by - 164, (255, 218, 66)),
    ]:
        draw_blossom(dr, bx, by_p, 13, pc, (255, 242, 154), (144, 54, 48))

    # 2. Stepped 3-tier imperial dais
    draw_iso_box(dr, cx, by, 158, 79, 26, (164, 34, 32, 255), EBONY, (42, 22, 18, 255), OL, 3)
    draw_iso_box(dr, cx, by - 26, 124, 62, 22, RED_L, RED_D, (104, 18, 20, 255), OL, 3)
    # Front central golden-edged royal steps
    draw_iso_box(dr, cx, by + 18, 48, 24, 16, RED_L, RED_D, EBONY, OL, 2)
    dr.line([(cx - 28, by + 4), (cx + 28, by + 4)], fill=GOLD_H, width=4)

    # 3. Gilded Dragon Throne seat & towering carved dragon backrest (Ngai Vàng!)
    ty = by - 58
    # Throne seat pedestal & silk yellow cushion
    draw_iso_box(dr, cx, ty, 64, 32, 34, GOLD, RED_L, RED_D, OL, 3)
    draw_iso_box(dr, cx, ty - 34, 52, 26, 14, (252, 214, 72, 255), GOLD, GOLD_D, OL, 2)

    # Carved golden dragon armrests
    for side in (-1, 1):
        ax = cx + side * 48
        dr.rounded_rectangle([ax - 12, ty - 74, ax + 12, ty - 20], radius=6, fill=GOLD, outline=OL, width=3)
        dr.ellipse([ax - 11, ty - 84, ax + 11, ty - 62], fill=GOLD_H, outline=OL, width=2)

    # High arched dragon backrest with imperial golden halo crest
    dr.polygon([
        (cx - 56, ty - 34), (cx - 60, ty - 144), (cx - 24, ty - 166),
        (cx, ty - 182), (cx + 24, ty - 166), (cx + 60, ty - 144), (cx + 56, ty - 34)
    ], fill=RED_L, outline=OL, width=3)
    dr.polygon([
        (cx - 46, ty - 42), (cx - 48, ty - 134), (cx, ty - 164), (cx + 48, ty - 134), (cx + 46, ty - 42)
    ], fill=GOLD, outline=GOLD_D, width=3)
    # Coiled golden dragon emblem inside backrest
    draw_dongson_star(dr, cx, ty - 104, 30, 30, rays=12, fill_c=(255, 236, 142), ol_c=(158, 52, 30))
    dr.ellipse([cx - 14, ty - 118, cx + 14, ty - 90], fill=RED_L, outline=GOLD_H, width=3)
    # Top golden flame-pearl finial
    dr.polygon([(cx - 12, ty - 180), (cx, ty - 206), (cx + 12, ty - 180)], fill=GOLD_H, outline=OL, width=2)

    add_grain(im, seed=101, strength=4)
    return finish(im, 220, 236)


def draw_imperial_pillar():
    """Vermilion-lacquered ironwood palace column on white marble lotus plinth + gold cloud rings."""
    W, H = 220, 464
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 110, 404
    OL     = (52, 24, 18, 255)
    STONE_T = (232, 224, 206, 255)
    STONE_L = (204, 194, 174, 255)
    STONE_R = (164, 154, 136, 255)
    RED_HI  = (206, 48, 42, 255)
    RED_M   = (168, 34, 32, 255)
    RED_D   = (118, 22, 22, 255)
    GOLD    = (244, 198, 72, 255)
    GOLD_H  = (255, 234, 142, 255)

    add_glow_ellipse(im, [cx - 64, by - 26, cx + 64, by + 20], (26, 14, 10), alpha=95, blur=8)
    # Carved marble square plinth + round lotus drum base
    draw_iso_box(dr, cx, by, 54, 27, 24, STONE_T, STONE_L, STONE_R, OL, 3)
    draw_iso_box(dr, cx, by - 24, 40, 20, 14, STONE_T, STONE_L, STONE_R, OL, 2)

    # Tall rounded vermilion column shaft with left sunlit specular & right shading
    col_b = by - 36
    col_t = 68
    dr.rectangle([cx - 32, col_t, cx + 32, col_b], fill=RED_M, outline=OL, width=3)
    dr.rectangle([cx - 28, col_t + 2, cx - 10, col_b - 2], fill=RED_HI)
    dr.rectangle([cx + 12, col_t + 2, cx + 28, col_b - 2], fill=RED_D)
    dr.ellipse([cx - 32, col_b - 10, cx + 32, col_b + 10], fill=RED_M, outline=OL, width=2)

    # Decorative gilded dragon-scroll collar bands + red-and-gold Tết vertical scroll banner!
    for ry in (col_b - 24, col_t + 24, col_t + 54):
        dr.rectangle([cx - 35, ry - 7, cx + 35, ry + 7], fill=GOLD, outline=OL, width=2)
        dr.line([(cx - 30, ry - 2), (cx + 30, ry - 2)], fill=GOLD_H, width=2)

    # Hanging vertical red-gold couplet plaque (Câu Đối) mounted down the front of pillar
    dr.rounded_rectangle([cx - 17, col_t + 84, cx + 17, col_b - 58], radius=6, fill=(138, 22, 24, 255), outline=GOLD, width=3)
    for dy in range(col_t + 106, col_b - 72, 34):
        dr.polygon([(cx, dy - 7), (cx + 7, dy), (cx, dy + 7), (cx - 7, dy)], fill=GOLD_H)

    # Ornate carved wooden corbel capital (Đấu Củng)
    draw_iso_box(dr, cx, col_t + 14, 46, 23, 20, GOLD, RED_M, RED_D, OL, 3)
    draw_iso_box(dr, cx, col_t - 6, 56, 28, 16, GOLD_H, GOLD, (186, 136, 38, 255), OL, 3)

    add_grain(im, seed=102, strength=4)
    return finish(im, 110, 232)


def draw_dongson_drum():
    """Trống Đồng Đông Sơn — Iconic antique bronze drum with golden 12-ray starburst face on carved wood stand."""
    W, H = 256, 276
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 128, 224
    OL      = (44, 30, 20, 255)
    WOOD_L  = (142, 42, 34, 255)
    WOOD_D  = (94, 26, 24, 255)
    BRONZE_L = (164, 146, 94, 255)
    BRONZE_M = (122, 112, 74, 255)
    BRONZE_D = (78, 76, 54, 255)
    PATINA  = (96, 134, 108, 255)
    GOLD    = (232, 194, 92, 255)

    add_glow_ellipse(im, [cx - 74, by - 26, cx + 74, by + 22], (28, 18, 12), alpha=95, blur=8)
    # Carved crimson-lacquered wooden drum stand
    draw_iso_box(dr, cx, by, 68, 34, 22, (168, 52, 40, 255), WOOD_L, WOOD_D, OL, 3)
    draw_iso_box(dr, cx, by - 22, 50, 25, 22, GOLD, WOOD_L, WOOD_D, OL, 2)

    # Hourglass bronze drum body (flared base, waist, wide bulging shoulder)
    dy_bot = by - 36
    dy_mid = by - 84
    dy_top = by - 134
    dr.polygon([
        (cx - 50, dy_bot), (cx + 50, dy_bot), (cx + 42, dy_mid), (cx + 58, dy_top),
        (cx - 58, dy_top), (cx - 42, dy_mid)
    ], fill=BRONZE_M, outline=OL, width=3)
    dr.polygon([
        (cx - 46, dy_bot - 2), (cx - 10, dy_bot - 2), (cx - 10, dy_top + 2),
        (cx - 54, dy_top + 2), (cx - 39, dy_mid)
    ], fill=BRONZE_L)
    dr.polygon([
        (cx + 14, dy_bot - 2), (cx + 46, dy_bot - 2), (cx + 39, dy_mid),
        (cx + 54, dy_top + 2), (cx + 14, dy_top + 2)
    ], fill=BRONZE_D)
    # Patina & gold engraved rings around drum waist
    for ry in (dy_bot - 14, dy_mid, dy_top + 16):
        dr.arc([cx - 48, ry - 12, cx + 48, ry + 14], 0, 180, fill=PATINA, width=5)
        dr.arc([cx - 46, ry - 9, cx + 46, ry + 11], 0, 180, fill=GOLD, width=2)

    # Elliptical bronze top drumhead with iconic 12-ray Đông Sơn starburst & concentric bird rings!
    dr.ellipse([cx - 64, dy_top - 32, cx + 64, dy_top + 32], fill=BRONZE_L, outline=OL, width=3)
    dr.ellipse([cx - 52, dy_top - 26, cx + 52, dy_top + 26], fill=BRONZE_M, outline=GOLD, width=2)
    dr.ellipse([cx - 38, dy_top - 19, cx + 38, dy_top + 19], fill=PATINA, outline=GOLD, width=2)
    draw_dongson_star(dr, cx, dy_top, 30, 15, rays=12, fill_c=(248, 214, 106), ol_c=(78, 62, 34))
    # 4 tiny bronze frog figurines perched around the rim (signature Đông Sơn detail!)
    for ang in (0.4, 2.7, 3.6, 5.9):
        fx = cx + math.cos(ang) * 56
        fy = dy_top + math.sin(ang) * 28
        dr.ellipse([fx - 6, fy - 4, fx + 6, fy + 4], fill=GOLD, outline=OL, width=2)

    add_grain(im, seed=103, strength=4)
    return finish(im, 128, 138)


def draw_incense_burner():
    """Đỉnh Đồng Hoàng Gia — Ornate golden-bronze tripod incense censer with soft aromatic smoke."""
    W, H = 236, 304
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 118, 250
    OL       = (46, 28, 18, 255)
    STONE_T  = (224, 214, 194, 255)
    STONE_L  = (186, 174, 154, 255)
    STONE_R  = (146, 136, 118, 255)
    GOLD_H   = (252, 224, 118, 255)
    GOLD_M   = (216, 168, 58, 255)
    GOLD_D   = (148, 104, 34, 255)

    add_glow_ellipse(im, [cx - 62, by - 22, cx + 62, by + 20], (28, 18, 12), alpha=95, blur=8)
    draw_iso_box(dr, cx, by, 52, 26, 20, STONE_T, STONE_L, STONE_R, OL, 3)

    # 3 curved bronze tripod legs
    for lx in (cx - 28, cx, cx + 28):
        dr.rounded_rectangle([lx - 7, by - 78, lx + 7, by - 24], radius=5, fill=GOLD_D, outline=OL, width=3)
    # Ornate round gilded cauldron belly
    cy_b = by - 96
    dr.ellipse([cx - 48, cy_b - 32, cx + 48, cy_b + 36], fill=GOLD_M, outline=OL, width=3)
    dr.ellipse([cx - 34, cy_b - 22, cx + 6, cy_b + 16], fill=GOLD_H)
    # Dragon ear handles
    for side in (-1, 1):
        hx = cx + side * 52
        dr.arc([hx - 14, cy_b - 34, hx + 14, cy_b + 6], 0, 360, fill=GOLD_M, width=6)
        dr.ellipse([hx - 7, cy_b - 38, hx + 7, cy_b - 24], fill=GOLD_H, outline=OL, width=2)
    # Pierced domed lid seated snugly on rim with golden Nghê (imperial lion-dog) finial
    dr.ellipse([cx - 44, cy_b - 42, cx + 44, cy_b - 8], fill=GOLD_D, outline=OL, width=3)
    dr.chord([cx - 40, cy_b - 68, cx + 40, cy_b + 8], 180, 360, fill=GOLD_M, outline=OL, width=3)
    dr.ellipse([cx - 40, cy_b - 39, cx + 40, cy_b - 19], fill=GOLD_M, outline=OL, width=2)
    dr.chord([cx - 38, cy_b - 66, cx + 38, cy_b + 4], 180, 360, fill=GOLD_M, outline=OL, width=2)
    dr.arc([cx - 28, cy_b - 56, cx + 10, cy_b - 22], 190, 290, fill=GOLD_H, width=4)
    dr.ellipse([cx - 12, cy_b - 84, cx + 12, cy_b - 62], fill=GOLD_H, outline=OL, width=2)

    # Gentle curling incense smoke wisps rising cleanly above finial
    sm = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    smd = ImageDraw.Draw(sm)
    for k in range(5):
        sy = cy_b - 94 - k * 18
        sx = cx + math.sin(k * 1.1) * 10
        rr = 7 + k * 2.5
        smd.ellipse([sx - rr, sy - rr * 0.7, sx + rr, sy + rr * 0.7], fill=(248, 246, 238, 120 - k * 18))
    im.alpha_composite(sm.filter(ImageFilter.GaussianBlur(5)))

    add_grain(im, seed=104, strength=4)
    return finish(im, 118, 152)


def draw_court_lantern():
    """Đèn Lồng Cung Đình — Carved rosewood tall floor stand with glowing hexagonal red-gold silk lantern."""
    W, H = 192, 356
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 96, 310
    OL     = (48, 24, 18, 255)
    WOOD_L = (128, 62, 38, 255)
    WOOD_D = (84, 38, 24, 255)
    RED    = (224, 52, 40, 255)
    GOLD   = (246, 204, 78, 255)
    GLOW   = (255, 224, 124, 255)

    add_glow_ellipse(im, [cx - 46, by - 18, cx + 46, by + 16], (28, 16, 10), alpha=90, blur=7)
    # Stepped carved wood base & tall slender shaft
    draw_iso_box(dr, cx, by, 38, 19, 18, WOOD_L, WOOD_L, WOOD_D, OL, 3)
    dr.rectangle([cx - 7, 134, cx + 7, by - 16], fill=WOOD_L, outline=OL, width=3)
    # Curved carved crossbar bracket at top
    dr.line([(cx - 42, 134), (cx + 42, 134)], fill=WOOD_D, width=10)
    dr.line([(cx - 42, 134), (cx + 42, 134)], fill=GOLD, width=4)
    # Warm golden ambient halo around the palace lantern
    add_glow_ellipse(im, [cx - 64, 58, cx + 64, 190], (255, 184, 72), alpha=90, blur=16)

    # Ornate hexagonal red-and-gold silk lantern perched atop stand
    ly = 114
    dr.polygon([(cx - 34, ly - 24), (cx - 16, ly - 44), (cx + 16, ly - 44), (cx + 34, ly - 24),
                (cx + 34, ly + 22), (cx + 16, ly + 38), (cx - 16, ly + 38), (cx - 34, ly + 22)],
               fill=RED, outline=OL, width=3)
    dr.polygon([(cx - 22, ly - 20), (cx + 22, ly - 20), (cx + 22, ly + 18), (cx - 22, ly + 18)],
               fill=GLOW, outline=GOLD, width=3)
    dr.line([(cx, ly - 20), (cx, ly + 18)], fill=RED, width=3)
    # Upturned carved wooden lantern crown + red silk tassel
    dr.polygon([(cx - 42, ly - 32), (cx, ly - 58), (cx + 42, ly - 32)], fill=WOOD_D, outline=GOLD, width=3)
    dr.ellipse([cx - 6, ly - 66, cx + 6, ly - 54], fill=GOLD, outline=OL, width=2)
    for tx in (cx - 26, cx + 26):
        dr.line([(tx, ly + 30), (tx, ly + 56)], fill=RED, width=4)
        dr.ellipse([tx - 4, ly + 28, tx + 4, ly + 36], fill=GOLD, outline=OL)

    add_grain(im, seed=105, strength=4)
    return finish(im, 96, 178)


def draw_banquet_table():
    """Bàn Ngự Yến Tết Cổ — Rosewood banquet table with Bánh Chưng, tea set, mandarins & silk cushions."""
    W, H = 372, 288
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 186, 224
    OL      = (52, 26, 18, 255)
    WOOD_T  = (156, 78, 46, 255)
    WOOD_L  = (124, 58, 34, 255)
    WOOD_R  = (88, 40, 24, 255)
    GOLD    = (244, 198, 76, 255)
    RED     = (196, 42, 38, 255)
    BANH    = (74, 148, 66, 255)
    BANH_D  = (46, 98, 42, 255)

    add_glow_ellipse(im, [cx - 148, by - 48, cx + 148, by + 32], (28, 16, 10), alpha=90, blur=10)
    # 4 Crimson-and-gold brocade floor cushions around table
    for ox, oy in [(-96, -12), (96, -12), (-54, 18), (54, 18)]:
        draw_iso_box(dr, cx + ox, by + oy, 30, 15, 11, RED, (152, 28, 28, 255), (112, 20, 20, 255), OL, 2)
        dr.polygon([(cx + ox, by + oy - 22), (cx + ox + 16, by + oy - 15),
                    (cx + ox, by + oy - 8), (cx + ox - 16, by + oy - 15)], outline=GOLD, width=2)

    # Low carved imperial rosewood table (legs connect directly under the 98x49 tabletop)
    for lx, ly in [(0, -40), (-78, -80), (78, -80)]:
        dr.rectangle([cx + lx - 8, by + ly, cx + lx + 8, by + ly + 42], fill=WOOD_R, outline=OL, width=2)
    draw_iso_box(dr, cx, by - 36, 98, 49, 18, WOOD_T, WOOD_L, WOOD_R, OL, 3)

    # Exact tabletop center: by - 36 - 49 - 18 = by - 103
    top_cy = by - 103
    # Gold inlaid tabletop border seated cleanly on rosewood top
    dr.polygon([(cx, top_cy - 42), (cx + 84, top_cy), (cx, top_cy + 42), (cx - 84, top_cy)],
               outline=GOLD, width=3)

    # Centerpiece: Bánh Chưng xanh tied with bamboo lạt on a gilded platter!
    bc_x, bc_y = cx - 28, top_cy + 14
    draw_iso_box(dr, bc_x, bc_y, 24, 12, 13, BANH, BANH_D, (36, 76, 34, 255), OL, 2)
    # Top face of Bánh Chưng is centered at (bc_x, bc_y - 12 - 13 = bc_y - 25)
    dr.line([(bc_x - 13, bc_y - 31), (bc_x + 13, bc_y - 19)], fill=(238, 214, 146, 255), width=3)
    dr.line([(bc_x + 13, bc_y - 31), (bc_x - 13, bc_y - 19)], fill=(238, 214, 146, 255), width=3)

    # Golden tray with red ceramic teapot, lid knob & tiny cups on right half of tabletop!
    tx, ty = cx + 28, top_cy - 2
    dr.ellipse([tx - 30, ty - 15, tx + 30, ty + 15], fill=GOLD, outline=OL, width=2)
    dr.ellipse([tx - 14, ty - 28, tx + 14, ty - 2], fill=RED, outline=OL, width=2)
    dr.ellipse([tx - 5, ty - 34, tx + 5, ty - 24], fill=GOLD, outline=OL, width=2)
    for cx_cup, cy_cup in [(tx - 20, ty + 2), (tx + 18, ty + 3)]:
        dr.ellipse([cx_cup - 5, cy_cup - 4, cx_cup + 5, cy_cup + 4], fill=(248, 242, 224, 255), outline=OL, width=2)

    # Bright orange Tết mandarins on a small lacquer plate toward the front corner
    dr.ellipse([cx - 12, top_cy + 12, cx + 26, top_cy + 30], fill=(138, 26, 26, 255), outline=GOLD, width=2)
    for mx, my in [(cx - 1, top_cy + 18), (cx + 12, top_cy + 17), (cx + 6, top_cy + 23)]:
        dr.ellipse([mx - 7, my - 6, mx + 7, my + 6], fill=(248, 134, 34, 255), outline=OL, width=2)

    add_grain(im, seed=106, strength=4)
    return finish(im, 186, 144)


def draw_scroll_desk():
    """Án Thư Hoàng Triều — Imperial calligraphy & decree desk with golden scrolls, inkstone & brush stand."""
    W, H = 352, 300
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 176, 232
    OL      = (48, 24, 18, 255)
    WOOD_T  = (146, 68, 40, 255)
    WOOD_L  = (114, 48, 28, 255)
    WOOD_R  = (82, 34, 20, 255)
    GOLD    = (244, 202, 82, 255)
    PAPER   = (252, 236, 178, 255)
    RED     = (192, 40, 36, 255)

    add_glow_ellipse(im, [cx - 126, by - 42, cx + 126, by + 26], (28, 16, 10), alpha=90, blur=10)
    # Scholar's lacquered desk legs & carved apron
    draw_iso_box(dr, cx, by, 96, 48, 62, WOOD_T, WOOD_L, WOOD_R, OL, 3)
    # Carved recessed front leg arch cutout illusion + brass drawer pulls
    dr.polygon([(cx - 72, by - 36), (cx - 14, by - 7), (cx - 14, by - 48), (cx - 72, by - 77)],
               fill=(96, 42, 26, 255), outline=GOLD, width=2)
    dr.polygon([(cx + 14, by - 7), (cx + 72, by - 36), (cx + 72, by - 77), (cx + 14, by - 48)],
               fill=(68, 28, 18, 255), outline=GOLD, width=2)

    # Unrolled golden-yellow Imperial Edict Scroll across desktop!
    ty = by - 96
    dr.polygon([(cx - 48, ty - 6), (cx + 16, ty - 38), (cx + 46, ty - 22), (cx - 18, ty + 10)],
               fill=PAPER, outline=RED, width=3)
    # Wooden scroll rollers at both ends
    dr.line([(cx - 52, ty - 8), (cx - 16, ty + 12)], fill=RED, width=8)
    dr.line([(cx + 14, ty - 40), (cx + 50, ty - 20)], fill=RED, width=8)
    # Delicate ink calligraphy marks & red imperial seal
    for k in range(3):
        dr.line([(cx - 24 + k * 14, ty - 14 - k * 6), (cx - 6 + k * 14, ty - 4 - k * 6)],
                fill=(42, 34, 30, 220), width=3)
    dr.rectangle([cx - 14, ty - 4, cx - 2, ty + 4], fill=RED)

    # Inkstone, upright brush rack & porcelain scroll jar packed with red/gold scrolls!
    dr.ellipse([cx - 72, ty - 18, cx - 44, ty - 2], fill=(48, 52, 58, 255), outline=OL, width=2)
    # Porcelain scroll cylinder jar at right corner
    jx, jy = cx + 56, ty - 16
    dr.rounded_rectangle([jx - 16, jy - 44, jx + 16, jy + 10], radius=6, fill=(224, 232, 240, 255), outline=OL, width=2)
    dr.rectangle([jx - 14, jy - 24, jx + 14, jy - 10], fill=(74, 118, 178, 255))
    for sx, sc in [(-7, RED), (0, GOLD), (7, (242, 212, 114, 255))]:
        dr.rectangle([jx + sx - 4, jy - 70, jx + sx + 4, jy - 40], fill=sc, outline=OL, width=2)

    add_grain(im, seed=107, strength=4)
    return finish(im, 176, 150)


def draw_treasure_chest():
    """Rương Báu Ngự Khố — Vermilion-lacquered ironwood imperial treasury chest with gold bands & ingots."""
    W, H = 268, 252
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 134, 204
    OL     = (48, 24, 18, 255)
    RED_L  = (176, 36, 32, 255)
    RED_D  = (124, 22, 22, 255)
    GOLD   = (244, 198, 72, 255)
    GOLD_H = (255, 234, 138, 255)
    JADE   = (74, 196, 146, 255)

    add_glow_ellipse(im, [cx - 88, by - 32, cx + 88, by + 20], (28, 16, 10), alpha=95, blur=9)
    draw_iso_box(dr, cx, by, 72, 36, 54, (206, 46, 38, 255), RED_L, RED_D, OL, 3)
    # Ornate gilded brass straps & round imperial lock plate on front-right face
    for t in (0.28, 0.72):
        lx0 = cx - 72 * (1 - t)
        ly0 = by - 36 * (1 - t)
        dr.line([(lx0, ly0), (lx0, ly0 - 54)], fill=GOLD, width=7)
        rx0 = cx + 72 * t
        ry0 = by - 36 * t
        dr.line([(rx0, ry0), (rx0, ry0 - 54)], fill=GOLD, width=7)
    # Round imperial bronze padlock clasp
    dr.ellipse([cx + 22, by - 58, cx + 46, by - 34], fill=GOLD_H, outline=OL, width=3)
    dr.ellipse([cx + 30, by - 50, cx + 38, by - 42], fill=RED_D)

    # Recessed dark crimson-ebony inner coffer well with golden inner rim
    dr.polygon([(cx, by - 118), (cx + 56, by - 90), (cx, by - 62), (cx - 56, by - 90)],
               fill=(78, 18, 18, 255), outline=GOLD, width=3)

    # Crown of golden bullion ingots & imperial jade orbs brimming out of open coffer!
    for ix, iy, col in [
        (cx - 24, by - 94, GOLD_H), (cx, by - 102, GOLD), (cx + 24, by - 92, GOLD_H),
        (cx - 12, by - 84, JADE), (cx + 12, by - 82, GOLD_H), (cx, by - 90, GOLD_H),
    ]:
        dr.ellipse([ix - 15, iy - 10, ix + 15, iy + 10], fill=col, outline=OL, width=2)

    add_grain(im, seed=108, strength=4)
    return finish(im, 134, 126)


def draw_weapon_rack():
    """Giá Binh Khí Cấm Vệ — Ceremonial imperial guard rack with gilded halberds & dragon swords."""
    W, H = 288, 324
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    cx, by = 144, 276
    OL     = (46, 24, 18, 255)
    WOOD_L = (138, 38, 34, 255)
    WOOD_D = (92, 24, 22, 255)
    GOLD   = (244, 198, 72, 255)
    STEEL  = (214, 224, 236, 255)
    STEEL_D = (146, 160, 178, 255)
    RED    = (216, 44, 38, 255)

    add_glow_ellipse(im, [cx - 88, by - 26, cx + 88, by + 20], (26, 14, 10), alpha=90, blur=8)
    # Lacquered wooden stand base & upright posts along isometric SW-NE angle
    pL = (cx - 64, by - 32)
    pR = (cx + 64, by + 32)
    for px, py in (pL, pR):
        draw_iso_box(dr, px, py, 20, 10, 14, GOLD, WOOD_L, WOOD_D, OL, 2)
        dr.rectangle([px - 8, py - 142, px + 8, py - 12], fill=WOOD_L, outline=OL, width=3)
    # Crossbars
    for bh in (44, 118):
        dr.line([(pL[0], pL[1] - bh), (pR[0], pR[1] - bh)], fill=OL, width=14)
        dr.line([(pL[0], pL[1] - bh), (pR[0], pR[1] - bh)], fill=WOOD_L, width=9)
        dr.line([(pL[0], pL[1] - bh - 3), (pR[0], pR[1] - bh - 3)], fill=GOLD, width=2)

    # 4 upright ceremonial royal halberds (Kích) & imperial blades with crimson silk tassels!
    for k in range(4):
        t = 0.18 + k * 0.21
        wx = pL[0] + (pR[0] - pL[0]) * t
        wy = pL[1] + (pR[1] - pL[1]) * t
        dr.line([(wx, wy - 12), (wx, wy - 196)], fill=OL, width=9)
        dr.line([(wx, wy - 12), (wx, wy - 196)], fill=(156, 86, 46, 255), width=5)
        # Gleaming steel & gold halberd spearhead + crescent blade
        dr.polygon([(wx - 7, wy - 192), (wx, wy - 232), (wx + 7, wy - 192)], fill=STEEL, outline=OL, width=2)
        dr.polygon([(wx, wy - 232), (wx + 7, wy - 192), (wx, wy - 192)], fill=STEEL_D)
        if k in (0, 3):
            dr.polygon([(wx + 5, wy - 208), (wx + 24, wy - 196), (wx + 18, wy - 178), (wx + 5, wy - 188)],
                       fill=GOLD, outline=OL, width=2)
        # Crimson ceremonial tassel beneath blade
        dr.ellipse([wx - 8, wy - 192, wx + 8, wy - 174], fill=RED, outline=GOLD, width=2)

    add_grain(im, seed=109, strength=4)
    return finish(im, 144, 162)


def main():
    # 1. Floors & Carpet
    save_asset(draw_floor_tile("terracotta", seed=11), "vxp_floor_terracotta.png", 0.5, 0.6)
    save_asset(draw_floor_tile("jade",       seed=12), "vxp_floor_jade.png",       0.5, 0.6)
    save_asset(draw_floor_tile("dais",       seed=13), "vxp_floor_dais.png",       0.5, 0.6)
    save_asset(draw_imperial_carpet(seed=14),          "vxp_carpet_imperial.png",  0.5, 0.5)

    # 2. Walls, Windows & Door
    w_se = draw_palace_wall_se("wall", seed=21)
    w_sw = w_se.transpose(Image.FLIP_LEFT_RIGHT)
    win_se = draw_palace_wall_se("window", seed=22)
    win_sw = win_se.transpose(Image.FLIP_LEFT_RIGHT)
    door_se = draw_palace_door_se()

    save_asset(w_se,    "vxp_wall_se.png",   0.5, 0.1816)
    save_asset(w_sw,    "vxp_wall_sw.png",   0.5, 0.1816)
    save_asset(win_se,  "vxp_window_se.png", 0.5, 0.1816)
    save_asset(win_sw,  "vxp_window_sw.png", 0.5, 0.1816)
    save_asset(door_se, "vxp_door_se.png",   0.5, 0.1809)

    # 3. Signature Ancient Vietnamese Imperial Props
    save_asset(draw_dragon_throne(),   "vxp_dragon_throne.png",  0.5, 0.16)
    save_asset(draw_imperial_pillar(), "vxp_pillar.png",         0.5, 0.14)
    save_asset(draw_dongson_drum(),    "vxp_dongson_drum.png",   0.5, 0.22)
    save_asset(draw_incense_burner(),  "vxp_incense_burner.png", 0.5, 0.20)
    save_asset(draw_court_lantern(),   "vxp_lantern.png",        0.5, 0.14)
    save_asset(draw_banquet_table(),   "vxp_banquet_table.png",  0.5, 0.24)
    save_asset(draw_scroll_desk(),     "vxp_scroll_desk.png",    0.5, 0.24)
    save_asset(draw_treasure_chest(),  "vxp_treasure_chest.png", 0.5, 0.24)
    save_asset(draw_weapon_rack(),     "vxp_weapon_rack.png",    0.5, 0.20)

    # 4. Copy festive Imperial Đào, Mai & Quất Tết pots into Resources/FantasiaVanXuanPalace/
    for src_name, dst_name in [
        ("vx_tree_dao_pot.png", "vxp_pot_dao.png"),
        ("vx_tree_mai_pot.png", "vxp_pot_mai.png"),
        ("vx_tree_quat.png",    "vxp_pot_quat.png"),
    ]:
        src = os.path.join(SPR_VX, src_name)
        dst = os.path.join(OUT_DIR, dst_name)
        if os.path.exists(src):
            shutil.copy2(src, dst)
            write_sprite_meta(dst, 0.5, 0.14)
            print(f"Copied & indexed {dst_name}")


if __name__ == "__main__":
    main()
