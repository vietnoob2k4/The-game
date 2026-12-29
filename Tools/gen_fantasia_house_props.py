#!/usr/bin/env python3
"""
Generate 14 cohesive cozy medieval-fantasy cottage interior sprites (2:1 dimetric isometric,
4x supersampled, dark walnut hand-inked outlines #2c1d13, warm wood grain & glowing accents)
into Assets/Resources/FantasiaHouse/ with matching Unity Sprite .meta files (ppu=100).
Also copies 4 authentic FantasiaCave/Base sprites (cb_crates, cb_shelf, cb_chest, cb_war_table, cb_rug)
so FantasiaHouseMap25D can load them safely at runtime via Resources.Load.
"""
import hashlib
import math
import os
import shutil
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "FantasiaHouse")
os.makedirs(OUT_DIR, exist_ok=True)

OL = (44, 29, 19, 255)      # dark warm brown ink outline matching fh_* tiles
OL_SOFT = (68, 46, 30, 255)
WOOD_TOP = (182, 128, 76, 255)
WOOD_MID = (152, 101, 56, 255)
WOOD_DRK = (108, 69, 37, 255)
WOOD_HI  = (212, 162, 106, 255)
OAK_DRK  = (88, 56, 31, 255)
IRON     = (96, 102, 112, 255)
IRON_HI  = (146, 154, 166, 255)
IRON_DRK = (56, 60, 68, 255)
BRASS    = (214, 168, 72, 255)
BRASS_HI = (246, 212, 118, 255)
STONE_T  = (166, 162, 156, 255)
STONE_L  = (138, 134, 128, 255)
STONE_R  = (104, 100, 96, 255)
GRN_T    = (94, 146, 86, 255)
GRN_M    = (68, 114, 64, 255)
GRN_D    = (46, 80, 44, 255)
CRM_T    = (172, 54, 58, 255)
CRM_M    = (136, 38, 44, 255)
CRM_D    = (94, 26, 32, 255)
CREAM    = (238, 224, 194, 255)
GLOW_Y   = (255, 228, 122, 255)
GLOW_O   = (255, 146, 52, 255)


def make_guid(key: str) -> str:
    return hashlib.md5(key.encode("utf-8")).hexdigest()


def write_sprite_meta(png_path: str, ppu: float = 100.0, piv_x: float = 0.5, piv_y: float = 0.16):
    rel = os.path.relpath(png_path, ROOT).replace("\\", "/")
    guid = make_guid("sprite:" + rel)
    w, h = Image.open(png_path).size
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


def iso_pt(cx, by, gx, gy, gz=0.0):
    """2:1 dimetric isometric projection (1 unit = 1 tile half-scale, scaled externally by ss)."""
    return (cx + (gx - gy), by + (gx + gy) * 0.5 - gz)


def draw_iso_box(d, cx, by, x0, x1, y0, y1, z0, z1, c_top, c_left, c_right, outline=OL, w=4):
    """Draws a shaded 2:1 dimetric box with left (SW facing) and right (SE facing) faces."""
    p = lambda gx, gy, gz: iso_pt(cx, by, gx, gy, gz)
    # Left face (y = y1)
    d.polygon([p(x0, y1, z1), p(x1, y1, z1), p(x1, y1, z0), p(x0, y1, z0)], fill=c_left, outline=outline, width=w)
    # Right face (x = x1)
    d.polygon([p(x1, y0, z1), p(x1, y1, z1), p(x1, y1, z0), p(x1, y0, z0)], fill=c_right, outline=outline, width=w)
    # Top face (z = z1)
    d.polygon([p(x0, y0, z1), p(x1, y0, z1), p(x1, y1, z1), p(x0, y1, z1)], fill=c_top, outline=outline, width=w)


def draw_shadow(cv, cx, by, rx, ry, alpha=70):
    ov = Image.new("RGBA", cv.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.ellipse([cx - rx, by - ry, cx + rx, by + ry], fill=(20, 12, 6, alpha))
    cv.alpha_composite(ov)


def new_ss(w, h, ss=4):
    cv = Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0))
    return cv, ImageDraw.Draw(cv), ss


def finish(cv, w, h, name, piv_x=0.5, piv_y=0.16):
    im = cv.resize((w, h), Image.LANCZOS)
    p = os.path.join(OUT_DIR, name + ".png")
    im.save(p)
    write_sprite_meta(p, 100.0, piv_x, piv_y)
    return name


def gen_sofa_green():
    w, h = 152, 124
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.72
    draw_shadow(cv, cx, by + 6 * ss, 58 * ss, 26 * ss, 85)
    # Oak legs
    for lx, ly in [(-46, -18), (38, -18), (-46, 12), (38, 12)]:
        draw_iso_box(d, cx, by, lx*ss/1.0, (lx+8)*ss/1.0, ly*ss/1.0, (ly+8)*ss/1.0, 0, 10*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=3)
    # Timber base frame
    draw_iso_box(d, cx, by, -48*ss, 48*ss, -20*ss, 20*ss, 8*ss, 20*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=4)
    # Plush forest-green seat cushions (2 cushions)
    draw_iso_box(d, cx, by, -42*ss, 0*ss, -15*ss, 17*ss, 20*ss, 32*ss, GRN_T, GRN_M, GRN_D, w=4)
    draw_iso_box(d, cx, by, 1*ss, 42*ss, -15*ss, 17*ss, 20*ss, 32*ss, GRN_T, GRN_M, GRN_D, w=4)
    # Backrest & wooden cap
    draw_iso_box(d, cx, by, -48*ss, 48*ss, -22*ss, -8*ss, 20*ss, 58*ss, WOOD_TOP, GRN_M, WOOD_DRK, w=4)
    draw_iso_box(d, cx, by, -42*ss, -1*ss, -14*ss, -6*ss, 32*ss, 52*ss, GRN_T, GRN_T, GRN_M, w=3)
    draw_iso_box(d, cx, by, 2*ss, 42*ss, -14*ss, -6*ss, 32*ss, 52*ss, GRN_T, GRN_T, GRN_M, w=3)
    # Cream throw pillow tucked snugly inside back-left seat corner
    p = lambda gx, gy, gz: iso_pt(cx, by, gx, gy, gz)
    d.polygon([p(-32*ss, -6*ss, 46*ss), p(-18*ss, -6*ss, 46*ss), p(-16*ss, 4*ss, 32*ss), p(-30*ss, 4*ss, 32*ss)], fill=CREAM, outline=OL, width=3)
    # Armrests drawn last so near edges cleanly wrap cushions
    draw_iso_box(d, cx, by, -52*ss, -42*ss, -20*ss, 19*ss, 18*ss, 40*ss, WOOD_HI, WOOD_MID, WOOD_DRK, w=4)
    draw_iso_box(d, cx, by, 42*ss, 52*ss, -20*ss, 19*ss, 18*ss, 40*ss, WOOD_HI, WOOD_MID, WOOD_DRK, w=4)
    return finish(cv, w, h, "fh_sofa_green", 0.5, 0.22)


def gen_dining_table():
    w, h = 192, 152
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.72
    draw_shadow(cv, cx, by + 6 * ss, 76 * ss, 34 * ss, 85)
    # Legs
    for lx, ly in [(-58, -22), (48, -22), (-58, 12), (48, 12)]:
        draw_iso_box(d, cx, by, lx*ss, (lx+10)*ss, ly*ss, (ly+10)*ss, 0, 34*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=3)
    # Crossbar
    draw_iso_box(d, cx, by, -52*ss, 52*ss, -3*ss, 3*ss, 10*ss, 16*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=3)
    # Thick oak tabletop
    draw_iso_box(d, cx, by, -64*ss, 64*ss, -28*ss, 28*ss, 34*ss, 44*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=5)
    # Plank seams
    p = lambda gx, gy, gz: iso_pt(cx, by, gx, gy, gz)
    for sy in (-14, 0, 14):
        d.line([p(-62*ss, sy*ss, 44*ss), p(62*ss, sy*ss, 44*ss)], fill=OL_SOFT, width=2)
    # Crimson woven table runner
    draw_iso_box(d, cx, by, -54*ss, 54*ss, -10*ss, 10*ss, 44*ss, 46*ss, CRM_T, CRM_M, CRM_D, w=3)
    # Feast items: roast platter, golden bread loaf, cheese wheel, wine bottle, 2 mugs, glowing candle
    pt = p(0, 0, 46*ss)
    d.ellipse([pt[0]-18*ss, pt[1]-10*ss, pt[0]+18*ss, pt[1]+10*ss], fill=IRON_HI, outline=OL, width=3)
    d.ellipse([pt[0]-12*ss, pt[1]-9*ss, pt[0]+12*ss, pt[1]+6*ss], fill=(168, 92, 46, 255), outline=OL, width=3)
    # Bread loaf
    bp = p(-30*ss, 2*ss, 46*ss)
    d.ellipse([bp[0]-11*ss, bp[1]-8*ss, bp[0]+11*ss, bp[1]+6*ss], fill=(214, 152, 74, 255), outline=OL, width=3)
    d.line([bp[0]-5*ss, bp[1]-5*ss, bp[0]-1*ss, bp[1]+1*ss], fill=WOOD_DRK, width=2)
    d.line([bp[0]+2*ss, bp[1]-5*ss, bp[0]+6*ss, bp[1]+1*ss], fill=WOOD_DRK, width=2)
    # Cheese wheel
    cp = p(28*ss, 6*ss, 46*ss)
    d.ellipse([cp[0]-9*ss, cp[1]-6*ss, cp[0]+9*ss, cp[1]+5*ss], fill=(244, 206, 88, 255), outline=OL, width=3)
    # Wine bottle
    wp = p(22*ss, -12*ss, 46*ss)
    d.rectangle([wp[0]-4*ss, wp[1]-18*ss, wp[0]+4*ss, wp[1]+1*ss], fill=(48, 98, 56, 255), outline=OL, width=3)
    d.rectangle([wp[0]-2*ss, wp[1]-24*ss, wp[0]+2*ss, wp[1]-17*ss], fill=(48, 98, 56, 255), outline=OL, width=2)
    # Glowing beeswax candle
    kp = p(-12*ss, -14*ss, 46*ss)
    d.ellipse([kp[0]-5*ss, kp[1]-3*ss, kp[0]+5*ss, kp[1]+3*ss], fill=BRASS, outline=OL, width=2)
    d.rectangle([kp[0]-2.5*ss, kp[1]-13*ss, kp[0]+2.5*ss, kp[1]], fill=CREAM, outline=OL, width=2)
    d.ellipse([kp[0]-3.5*ss, kp[1]-21*ss, kp[0]+3.5*ss, kp[1]-12*ss], fill=GLOW_O)
    d.ellipse([kp[0]-2*ss, kp[1]-19*ss, kp[0]+2*ss, kp[1]-14*ss], fill=GLOW_Y)
    # Wooden tankards
    for mx, my in [(-28, -12), (38, -2)]:
        mp = p(mx*ss, my*ss, 46*ss)
        d.rectangle([mp[0]-3.5*ss, mp[1]-9*ss, mp[0]+3.5*ss, mp[1]+1*ss], fill=WOOD_MID, outline=OL, width=2)
    return finish(cv, w, h, "fh_dining_table", 0.5, 0.22)


def gen_kitchen_stove():
    w, h = 132, 168
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.80
    draw_shadow(cv, cx, by + 6 * ss, 52 * ss, 24 * ss, 90)
    # Flue chimney back sitting flush behind stone hearth
    draw_iso_box(d, cx, by, -16*ss, 16*ss, -26*ss, -10*ss, 40*ss, 118*ss, STONE_T, STONE_L, STONE_R, w=4)
    p = lambda gx, gy, gz: iso_pt(cx, by, gx, gy, gz)
    for zz in (72, 92, 106):
        d.line([p(-16*ss, -10*ss, zz*ss), p(16*ss, -10*ss, zz*ss)], fill=OL_SOFT, width=2)
    # Main stone hearth body
    draw_iso_box(d, cx, by, -34*ss, 34*ss, -24*ss, 24*ss, 0, 48*ss, STONE_T, STONE_L, STONE_R, w=5)
    # Stone mortar joints
    for zz in (16, 32):
        d.line([p(-34*ss, 24*ss, zz*ss), p(34*ss, 24*ss, zz*ss)], fill=OL_SOFT, width=2)
        d.line([p(34*ss, -24*ss, zz*ss), p(34*ss, 24*ss, zz*ss)], fill=OL_SOFT, width=2)
    # Iron cooktop slab
    draw_iso_box(d, cx, by, -36*ss, 36*ss, -26*ss, 26*ss, 48*ss, 54*ss, IRON_HI, IRON, IRON_DRK, w=4)
    # Firebox glowing arch on left face
    fp = p(-8*ss, 24*ss, 22*ss)
    d.polygon([p(-20*ss, 24*ss, 6*ss), p(12*ss, 24*ss, 6*ss), p(12*ss, 24*ss, 30*ss), p(-20*ss, 24*ss, 30*ss)], fill=(38, 22, 16, 255), outline=IRON_DRK, width=4)
    d.ellipse([fp[0]-13*ss, fp[1]-4*ss, fp[0]+5*ss, fp[1]+16*ss], fill=GLOW_O)
    d.ellipse([fp[0]-8*ss, fp[1]+2*ss, fp[0]+1*ss, fp[1]+15*ss], fill=GLOW_Y)
    # Simmering iron soup pot
    sp = p(-12*ss, 0, 54*ss)
    d.ellipse([sp[0]-13*ss, sp[1]-14*ss, sp[0]+13*ss, sp[1]+7*ss], fill=IRON_DRK, outline=OL, width=4)
    d.ellipse([sp[0]-11*ss, sp[1]-13*ss, sp[0]+11*ss, sp[1]-3*ss], fill=(198, 128, 54, 255), outline=OL, width=3)
    # Copper kettle
    kp = p(16*ss, -4*ss, 54*ss)
    d.ellipse([kp[0]-9*ss, kp[1]-11*ss, kp[0]+9*ss, kp[1]+6*ss], fill=(196, 114, 58, 255), outline=OL, width=3)
    d.arc([kp[0]-7*ss, kp[1]-20*ss, kp[0]+7*ss, kp[1]-6*ss], 180, 360, fill=OL, width=4)
    # Soft steam puffs
    for dx, dy, r in [(-14, -26, 6), (-8, -36, 7), (16, -24, 5)]:
        ov = Image.new("RGBA", cv.size, (0, 0, 0, 0))
        ImageDraw.Draw(ov).ellipse([sp[0]+(dx+12)*ss-r*ss, sp[1]+dy*ss-r*ss, sp[0]+(dx+12)*ss+r*ss, sp[1]+dy*ss+r*ss], fill=(246, 244, 236, 110))
        cv.alpha_composite(ov)
    return finish(cv, w, h, "fh_kitchen_stove", 0.5, 0.16)


def gen_kitchen_counter():
    w, h = 152, 124
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.74
    draw_shadow(cv, cx, by + 6 * ss, 60 * ss, 26 * ss, 85)
    # Oak cabinet base + thick butcher-block top
    draw_iso_box(d, cx, by, -46*ss, 46*ss, -20*ss, 20*ss, 0, 38*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=4)
    # Cabinet doors on front face
    p = lambda gx, gy, gz: iso_pt(cx, by, gx, gy, gz)
    for x0, x1 in [(-38, -6), (4, 36)]:
        d.polygon([p(x0*ss, 20*ss, 6*ss), p(x1*ss, 20*ss, 6*ss), p(x1*ss, 20*ss, 32*ss), p(x0*ss, 20*ss, 32*ss)], fill=WOOD_DRK, outline=OL, width=3)
        hp = p(((x0+x1)*0.5)*ss, 20*ss, 19*ss)
        d.ellipse([hp[0]-2.5*ss, hp[1]-2.5*ss, hp[0]+2.5*ss, hp[1]+2.5*ss], fill=BRASS)
    draw_iso_box(d, cx, by, -49*ss, 49*ss, -23*ss, 23*ss, 38*ss, 46*ss, WOOD_HI, WOOD_MID, WOOD_DRK, w=4)
    # Cutting board + herbs + ceramic bowl + flour jar
    draw_iso_box(d, cx, by, -32*ss, -4*ss, -8*ss, 10*ss, 46*ss, 49*ss, (222, 184, 134, 255), WOOD_TOP, WOOD_MID, w=2)
    # Carrot & herbs on board
    cp = p(-18*ss, 2*ss, 49*ss)
    d.polygon([(cp[0]-6*ss, cp[1]+1*ss), (cp[0]+6*ss, cp[1]-3*ss), (cp[0]+4*ss, cp[1]+4*ss)], fill=(232, 118, 38, 255), outline=OL, width=2)
    # Ceramic bowl
    bp = p(16*ss, 2*ss, 46*ss)
    d.ellipse([bp[0]-10*ss, bp[1]-6*ss, bp[0]+10*ss, bp[1]+6*ss], fill=CREAM, outline=OL, width=3)
    d.ellipse([bp[0]-7*ss, bp[1]-5*ss, bp[0]+7*ss, bp[1]+2*ss], fill=(214, 72, 62, 255))
    # Flour crock
    jp = p(32*ss, -8*ss, 46*ss)
    d.rectangle([jp[0]-6*ss, jp[1]-15*ss, jp[0]+6*ss, jp[1]+2*ss], fill=(218, 206, 184, 255), outline=OL, width=3)
    d.ellipse([jp[0]-6*ss, jp[1]-18*ss, jp[0]+6*ss, jp[1]-12*ss], fill=(162, 116, 72, 255), outline=OL, width=2)
    return finish(cv, w, h, "fh_kitchen_counter", 0.5, 0.20)


def draw_barrel(d, cx, by, r, h, ss):
    draw_shadow(d, cx, by + 4*ss, r*1.12, r*0.56, 80) if False else None
    # Barrel body
    d.rounded_rectangle([cx - r, by - h, cx + r, by + r*0.35], radius=int(r*0.38), fill=WOOD_MID, outline=OL, width=4)
    # Shaded staves
    d.line([cx - r*0.42, by - h*0.92, cx - r*0.42, by + r*0.30], fill=OAK_DRK, width=2)
    d.line([cx, by - h*0.90, cx, by + r*0.34], fill=OAK_DRK, width=2)
    d.line([cx + r*0.42, by - h*0.92, cx + r*0.42, by + r*0.30], fill=OAK_DRK, width=2)
    # Iron hoops
    for hy in (0.78, 0.22):
        yy = by - h * hy
        d.arc([cx - r, yy - r*0.28, cx + r, yy + r*0.28], 0, 180, fill=IRON_DRK, width=int(5*ss))
    # Top lid
    d.ellipse([cx - r*0.86, by - h - r*0.22, cx + r*0.86, by - h + r*0.38], fill=WOOD_TOP, outline=OL, width=4)
    d.ellipse([cx - r*0.70, by - h - r*0.14, cx + r*0.70, by - h + r*0.30], fill=WOOD_HI, outline=OAK_DRK, width=2)


def gen_barrel_pair():
    w, h = 118, 108
    cv, d, ss = new_ss(w, h)
    draw_shadow(cv, w*ss*0.5, h*ss*0.76, 46*ss, 22*ss, 85)
    draw_barrel(d, 44*ss, 66*ss, 20*ss, 42*ss, ss)
    draw_barrel(d, 74*ss, 74*ss, 22*ss, 44*ss, ss)
    # Brass spigot on front barrel
    d.rectangle([82*ss, 60*ss, 92*ss, 66*ss], fill=BRASS, outline=OL, width=2)
    # Mug sitting on back barrel
    d.rectangle([38*ss, 16*ss, 48*ss, 27*ss], fill=IRON_HI, outline=OL, width=2)
    return finish(cv, w, h, "fh_barrel_pair", 0.5, 0.20)


def gen_weapon_rack():
    w, h = 122, 138
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.80
    draw_shadow(cv, cx, by + 5*ss, 46*ss, 20*ss, 85)
    # Timber A-frame stand
    draw_iso_box(d, cx, by, -34*ss, 34*ss, -12*ss, 12*ss, 0, 10*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=4)
    draw_iso_box(d, cx, by, -30*ss, -22*ss, -5*ss, 5*ss, 10*ss, 76*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=3)
    draw_iso_box(d, cx, by, 22*ss, 30*ss, -5*ss, 5*ss, 10*ss, 76*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=3)
    draw_iso_box(d, cx, by, -32*ss, 32*ss, -4*ss, 4*ss, 54*ss, 62*ss, WOOD_HI, WOOD_MID, WOOD_DRK, w=3)
    draw_iso_box(d, cx, by, -32*ss, 32*ss, -4*ss, 4*ss, 24*ss, 30*ss, WOOD_HI, WOOD_MID, WOOD_DRK, w=3)
    # Iron broadsword
    d.polygon([(cx-18*ss, by-16*ss), (cx-12*ss, by-16*ss), (cx-12*ss, by-68*ss), (cx-15*ss, by-80*ss), (cx-18*ss, by-68*ss)], fill=IRON_HI, outline=OL, width=3)
    d.rectangle([cx-24*ss, by-64*ss, cx-6*ss, by-58*ss], fill=BRASS, outline=OL, width=2)
    d.rectangle([cx-17*ss, by-82*ss, cx-13*ss, by-64*ss], fill=CRM_M, outline=OL, width=2)
    # Spear
    d.line([cx+4*ss, by-8*ss, cx+4*ss, by-96*ss], fill=WOOD_DRK, width=int(4.5*ss))
    d.polygon([(cx-1*ss, by-92*ss), (cx+4*ss, by-108*ss), (cx+9*ss, by-92*ss)], fill=IRON_HI, outline=OL, width=3)
    # Round wooden shield leaning on right
    sx, sy = cx+22*ss, by-26*ss
    d.ellipse([sx-18*ss, sy-20*ss, sx+18*ss, sy+20*ss], fill=WOOD_TOP, outline=IRON_DRK, width=int(5*ss))
    d.ellipse([sx-12*ss, sy-14*ss, sx+12*ss, sy+14*ss], fill=CRM_M, outline=OL, width=2)
    d.ellipse([sx-5*ss, sy-6*ss, sx+5*ss, sy+6*ss], fill=BRASS_HI, outline=OL, width=2)
    return finish(cv, w, h, "fh_weapon_rack", 0.5, 0.16)


def gen_armor_stand():
    w, h = 104, 152
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.84
    draw_shadow(cv, cx, by + 4*ss, 32*ss, 14*ss, 85)
    # Wooden plinth & pole
    draw_iso_box(d, cx, by, -18*ss, 18*ss, -14*ss, 14*ss, 0, 10*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=4)
    d.rectangle([cx-3.5*ss, by-92*ss, cx+3.5*ss, by-8*ss], fill=WOOD_DRK, outline=OL, width=3)
    # Flowing crimson cloak behind
    d.polygon([(cx-20*ss, by-86*ss), (cx+20*ss, by-86*ss), (cx+24*ss, by-22*ss), (cx-22*ss, by-18*ss)], fill=CRM_D, outline=OL, width=4)
    # Iron cuirass + pauldrons + tunic skirt
    d.rounded_rectangle([cx-17*ss, by-84*ss, cx+17*ss, by-46*ss], radius=int(6*ss), fill=IRON_HI, outline=OL, width=4)
    d.line([cx, by-82*ss, cx, by-48*ss], fill=IRON_DRK, width=2)
    d.ellipse([cx-26*ss, by-88*ss, cx-10*ss, by-68*ss], fill=IRON, outline=OL, width=3)
    d.ellipse([cx+10*ss, by-88*ss, cx+26*ss, by-68*ss], fill=IRON, outline=OL, width=3)
    d.rectangle([cx-18*ss, by-54*ss, cx+18*ss, by-44*ss], fill=(122, 74, 38, 255), outline=OL, width=3)
    d.rectangle([cx-5*ss, by-54*ss, cx+5*ss, by-44*ss], fill=BRASS_HI, outline=OL, width=2)
    # Knight helm with plume
    d.ellipse([cx-13*ss, by-114*ss, cx+13*ss, by-84*ss], fill=IRON_HI, outline=OL, width=4)
    d.rectangle([cx-8*ss, by-99*ss, cx+8*ss, by-94*ss], fill=(32, 32, 38, 255))
    d.polygon([(cx-4*ss, by-114*ss), (cx+6*ss, by-130*ss), (cx+16*ss, by-116*ss), (cx+4*ss, by-110*ss)], fill=CRM_T, outline=OL, width=3)
    return finish(cv, w, h, "fh_armor_stand", 0.5, 0.14)


def gen_alchemy_bench():
    w, h = 152, 134
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.74
    draw_shadow(cv, cx, by + 6*ss, 60*ss, 26*ss, 85)
    for lx, ly in [(-46, -18), (38, -18), (-46, 12), (38, 12)]:
        draw_iso_box(d, cx, by, lx*ss, (lx+8)*ss, ly*ss, (ly+8)*ss, 0, 34*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=3)
    draw_iso_box(d, cx, by, -50*ss, 50*ss, -22*ss, 22*ss, 34*ss, 42*ss, WOOD_TOP, WOOD_MID, WOOD_DRK, w=4)
    p = lambda gx, gy, gz: iso_pt(cx, by, gx, gy, gz)
    # Open spellbook
    d.polygon([p(-36*ss, -6*ss, 42*ss), p(-10*ss, -6*ss, 42*ss), p(-10*ss, 14*ss, 42*ss), p(-36*ss, 14*ss, 42*ss)], fill=CREAM, outline=CRM_D, width=4)
    d.line([p(-23*ss, -6*ss, 42*ss), p(-23*ss, 14*ss, 42*ss)], fill=OL_SOFT, width=2)
    # Glowing potion flasks (cyan, pink, emerald)
    flasks = [(-4, -10, (78, 222, 242, 255)), (14, -4, (242, 108, 178, 255)), (30, -10, (108, 232, 124, 255)), (24, 8, (255, 198, 72, 255))]
    for fx, fy, col in flasks:
        fp = p(fx*ss, fy*ss, 42*ss)
        d.ellipse([fp[0]-7*ss, fp[1]-14*ss, fp[0]+7*ss, fp[1]+1*ss], fill=col, outline=OL, width=3)
        d.rectangle([fp[0]-2.5*ss, fp[1]-22*ss, fp[0]+2.5*ss, fp[1]-12*ss], fill=(224, 238, 248, 220), outline=OL, width=2)
        d.ellipse([fp[0]-3*ss, fp[1]-10*ss, fp[0]+1*ss, fp[1]-6*ss], fill=(255, 255, 255, 190))
    # Mortar & pestle
    mp = p(2*ss, 10*ss, 42*ss)
    d.ellipse([mp[0]-7*ss, mp[1]-6*ss, mp[0]+7*ss, mp[1]+5*ss], fill=STONE_T, outline=OL, width=3)
    d.line([mp[0]+1*ss, mp[1]-2*ss, mp[0]+8*ss, mp[1]-13*ss], fill=STONE_L, width=int(3.5*ss))
    return finish(cv, w, h, "fh_alchemy_bench", 0.5, 0.20)


def gen_candelabra():
    w, h = 68, 148
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.86
    draw_shadow(cv, cx, by + 3*ss, 20*ss, 9*ss, 80)
    # Tripod iron base + slender shaft
    d.ellipse([cx-15*ss, by-7*ss, cx+15*ss, by+5*ss], fill=IRON_DRK, outline=OL, width=3)
    d.rectangle([cx-3*ss, by-96*ss, cx+3*ss, by-2*ss], fill=IRON, outline=OL, width=3)
    # Curved arms
    d.arc([cx-22*ss, by-104*ss, cx+22*ss, by-72*ss], 0, 180, fill=IRON_DRK, width=int(4.5*ss))
    # 3 glowing beeswax candles + soft warm halo
    for dx, dy in [(-20, -90), (0, -104), (20, -90)]:
        kx, ky = cx + dx*ss, by + dy*ss
        ov = Image.new("RGBA", cv.size, (0, 0, 0, 0))
        ImageDraw.Draw(ov).ellipse([kx-16*ss, ky-30*ss, kx+16*ss, ky+2*ss], fill=(255, 212, 110, 56))
        cv.alpha_composite(ov)
        d.ellipse([kx-5*ss, ky-2*ss, kx+5*ss, ky+4*ss], fill=BRASS, outline=OL, width=2)
        d.rectangle([kx-2.5*ss, ky-16*ss, kx+2.5*ss, ky], fill=CREAM, outline=OL, width=2)
        d.ellipse([kx-4*ss, ky-25*ss, kx+4*ss, ky-15*ss], fill=GLOW_O)
        d.ellipse([kx-2*ss, ky-23*ss, kx+2*ss, ky-17*ss], fill=GLOW_Y)
    return finish(cv, w, h, "fh_candelabra", 0.5, 0.12)


def gen_woodpile():
    w, h = 114, 96
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.78
    draw_shadow(cv, cx, by + 4*ss, 44*ss, 18*ss, 80)
    # Flat aligned iron cradle & stacked split oak logs (clean front rack)
    d.rectangle([cx-36*ss, by-8*ss, cx+36*ss, by+2*ss], fill=IRON, outline=OL, width=4)
    d.rectangle([cx-36*ss, by-48*ss, cx-30*ss, by+2*ss], fill=IRON_DRK, outline=OL, width=3)
    d.rectangle([cx+30*ss, by-48*ss, cx+36*ss, by+2*ss], fill=IRON_DRK, outline=OL, width=3)
    for row in range(3):
        yy = by - (15 + row * 12) * ss
        cnt = 4 if row < 2 else 3
        span = (cnt - 1) * 14
        for i in range(cnt):
            lx = cx - span * 0.5 * ss + i * 14 * ss
            d.rounded_rectangle([lx - 7*ss, yy - 7*ss, lx + 9*ss, yy + 7*ss], radius=int(6*ss), fill=WOOD_DRK, outline=OL, width=3)
            d.ellipse([lx - 8*ss, yy - 7*ss, lx + 5*ss, yy + 7*ss], fill=(224, 184, 130, 255), outline=OL, width=3)
            d.ellipse([lx - 3.5*ss, yy - 2.5*ss, lx + 0.5*ss, yy + 1.5*ss], fill=WOOD_MID)
    return finish(cv, w, h, "fh_woodpile", 0.5, 0.20)


def gen_rug_crimson():
    w, h = 236, 138
    cv, d, ss = new_ss(w, h)
    cx, cy = w * ss * 0.5, h * ss * 0.5
    p = lambda gx, gy: (cx + (gx - gy), cy + (gx + gy) * 0.5)
    # Fringe tassels
    for t in range(-58, 60, 12):
        for side in (-1, 1):
            a = p(t*ss, side*36*ss)
            b = p(t*ss, side*42*ss)
            d.line([a, b], fill=BRASS_HI, width=int(3.2*ss))
    d.polygon([p(-62*ss,-36*ss), p(62*ss,-36*ss), p(62*ss,36*ss), p(-62*ss,36*ss)], fill=CRM_D, outline=OL, width=5)
    d.polygon([p(-54*ss,-29*ss), p(54*ss,-29*ss), p(54*ss,29*ss), p(-54*ss,29*ss)], fill=CRM_T, outline=BRASS, width=int(4.5*ss))
    d.polygon([p(-42*ss,-20*ss), p(42*ss,-20*ss), p(42*ss,20*ss), p(-42*ss,20*ss)], fill=CRM_M, outline=BRASS_HI, width=int(2.5*ss))
    # Center golden diamond medallion
    d.polygon([p(0,-13*ss), p(20*ss,0), p(0,13*ss), p(-20*ss,0)], fill=BRASS, outline=OL, width=3)
    d.polygon([p(0,-6*ss), p(9*ss,0), p(0,6*ss), p(-9*ss,0)], fill=CRM_T)
    return finish(cv, w, h, "fh_rug_crimson", 0.5, 0.5)


def gen_tapestry_crest():
    w, h = 76, 114
    cv, d, ss = new_ss(w, h)
    cx = w * ss * 0.5
    # Hanging brass rod
    d.rectangle([8*ss, 10*ss, 68*ss, 16*ss], fill=BRASS, outline=OL, width=3)
    d.ellipse([5*ss, 8*ss, 13*ss, 18*ss], fill=BRASS_HI, outline=OL, width=2)
    d.ellipse([63*ss, 8*ss, 71*ss, 18*ss], fill=BRASS_HI, outline=OL, width=2)
    # Banner cloth w/ swallowtail cut
    d.polygon([(16*ss, 16*ss), (60*ss, 16*ss), (60*ss, 98*ss), (cx, 82*ss), (16*ss, 98*ss)], fill=CRM_M, outline=OL, width=4)
    d.polygon([(20*ss, 20*ss), (56*ss, 20*ss), (56*ss, 90*ss), (cx, 76*ss), (20*ss, 90*ss)], fill=CRM_T, outline=BRASS, width=3)
    # Golden crest star
    pts = []
    for k in range(8):
        ang = k * math.pi / 4 - math.pi / 2
        r = (14 if k % 2 == 0 else 6) * ss
        pts.append((cx + math.cos(ang)*r, 50*ss + math.sin(ang)*r))
    d.polygon(pts, fill=BRASS_HI, outline=OL, width=2)
    return finish(cv, w, h, "fh_tapestry_crest", 0.5, 0.5)


def gen_flower_vase():
    w, h = 76, 116
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.84
    draw_shadow(cv, cx, by + 3*ss, 20*ss, 9*ss, 80)
    # Tall terracotta amphora
    d.polygon([(cx-12*ss, by-2*ss), (cx+12*ss, by-2*ss), (cx+17*ss, by-26*ss), (cx+9*ss, by-48*ss), (cx-9*ss, by-48*ss), (cx-17*ss, by-26*ss)], fill=(184, 98, 62, 255), outline=OL, width=4)
    d.ellipse([cx-10*ss, by-52*ss, cx+10*ss, by-44*ss], fill=(142, 70, 42, 255), outline=OL, width=3)
    # Lush leaves & colorful meadow blossoms
    for dx, dy, r in [(-14, -56, 10), (14, -58, 10), (0, -68, 12), (-8, -74, 9), (10, -72, 9)]:
        d.ellipse([cx+dx*ss-r*ss, by+dy*ss-r*ss, cx+dx*ss+r*ss, by+dy*ss+r*ss], fill=GRN_M, outline=OL, width=3)
    blossoms = [(-16, -64, (252, 198, 64, 255)), (0, -82, (246, 112, 148, 255)), (15, -66, (255, 240, 204, 255)), (-6, -72, (166, 134, 244, 255)), (9, -78, (252, 152, 86, 255))]
    for dx, dy, col in blossoms:
        bx, bby = cx + dx*ss, by + dy*ss
        d.ellipse([bx-6.5*ss, bby-6.5*ss, bx+6.5*ss, bby+6.5*ss], fill=col, outline=OL, width=2)
        d.ellipse([bx-2.2*ss, bby-2.2*ss, bx+2.2*ss, bby+2.2*ss], fill=GLOW_Y)
    return finish(cv, w, h, "fh_flower_vase", 0.5, 0.14)


def gen_sack_pantry():
    w, h = 114, 96
    cv, d, ss = new_ss(w, h)
    cx, by = w * ss * 0.5, h * ss * 0.78
    draw_shadow(cv, cx, by + 4*ss, 44*ss, 18*ss, 80)
    # Tied burlap grain sacks
    for sx, sy, rw, rh, col in [(42, 66, 18, 26, (186, 154, 106, 255)), (68, 70, 17, 22, (168, 136, 92, 255))]:
        d.ellipse([sx*ss-rw*ss, sy*ss-rh*ss, sx*ss+rw*ss, sy*ss+8*ss], fill=col, outline=OL, width=4)
        d.polygon([(sx*ss-8*ss, sy*ss-rh*ss-8*ss), (sx*ss+8*ss, sy*ss-rh*ss-8*ss), (sx*ss+5*ss, sy*ss-rh*ss+2*ss), (sx*ss-5*ss, sy*ss-rh*ss+2*ss)], fill=col, outline=OL, width=3)
        d.line([sx*ss-6*ss, sy*ss-rh*ss+1*ss, sx*ss+6*ss, sy*ss-rh*ss+1*ss], fill=OAK_DRK, width=int(3.5*ss))
    # Basket of red apples in front
    d.ellipse([48*ss, 60*ss, 84*ss, 82*ss], fill=(176, 126, 68, 255), outline=OL, width=3)
    for ax, ay in [(58, 66), (68, 64), (74, 70), (62, 72)]:
        d.ellipse([ax*ss-4.5*ss, ay*ss-4.5*ss, ax*ss+4.5*ss, ay*ss+4.5*ss], fill=(214, 58, 56, 255), outline=OL, width=2)
    return finish(cv, w, h, "fh_sack_pantry", 0.5, 0.20)


def copy_cave_base_sprites():
    cb_dir = os.path.join(ROOT, "Assets", "Sprites", "FantasiaCave", "Base")
    copied = []
    specs = [
        ("cb_crates.png", 0.5, 0.18),
        ("cb_shelf.png", 0.5, 0.14),
        ("cb_chest.png", 0.5, 0.20),
        ("cb_war_table.png", 0.5, 0.22),
        ("cb_rug.png", 0.5, 0.50),
    ]
    for fn, px, py in specs:
        src = os.path.join(cb_dir, fn)
        dst = os.path.join(OUT_DIR, fn)
        if os.path.exists(src):
            shutil.copy2(src, dst)
            write_sprite_meta(dst, 100.0, px, py)
            copied.append(fn[:-4])
    return copied


def main():
    names = [
        gen_sofa_green(),
        gen_dining_table(),
        gen_kitchen_stove(),
        gen_kitchen_counter(),
        gen_barrel_pair(),
        gen_weapon_rack(),
        gen_armor_stand(),
        gen_alchemy_bench(),
        gen_candelabra(),
        gen_woodpile(),
        gen_rug_crimson(),
        gen_tapestry_crest(),
        gen_flower_vase(),
        gen_sack_pantry(),
    ]
    copied = copy_cave_base_sprites()
    print(f"Generated {len(names)} new props + copied {len(copied)} authentic Cave/Base props into Assets/Resources/FantasiaHouse/")

    # Build preview contact sheet
    all_names = names + copied
    W, H = 1280, 680
    cv = Image.new("RGBA", (W, H), (44, 38, 34, 255))
    dr = ImageDraw.Draw(cv)
    x, y, rh = 16, 16, 0
    for nm in all_names:
        im = Image.open(os.path.join(OUT_DIR, nm + ".png")).convert("RGBA")
        if im.width > 180 or im.height > 150:
            im.thumbnail((176, 148), Image.LANCZOS)
        if x + max(130, im.width) > W - 16:
            x = 16; y += rh + 28; rh = 0
        cv.alpha_composite(im, (x, y))
        dr.text((x, y + im.height + 2), nm, fill=(255, 224, 150))
        rh = max(rh, im.height)
        x += max(136, im.width + 18)
    scratch = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch"
    os.makedirs(scratch, exist_ok=True)
    cv.save(os.path.join(scratch, "fantasia_house_new_props.png"))
    print("Saved fantasia_house_new_props.png")


if __name__ == "__main__":
    main()
