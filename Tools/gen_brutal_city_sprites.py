"""
Generates a cohesive, architectural-grade Brutalism isometric sprite pack
in Assets/Resources/FantasiaBrutalCity/ with matching Unity Sprite .meta files.

Palette: Cold board-formed concrete greys + deep recessed charcoal shadows
         + weathered rain patina + dark glass + warm amber sodium-vapor glow.
All buildings/props are drawn at 4x supersampling for crisp edges and proper
2:1 dimetric isometric projection (matching tileStepX=0.94, tileStepY=0.47, PPU=100).
"""
import hashlib
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(PROJECT_ROOT, "Assets", "Resources", "FantasiaBrutalCity")

# Brutalism palette (cold concrete + deep shadow + amber accent)
C_CONC_TOP   = (176, 181, 186)   # sun-washed flat roof slab
C_CONC_LIGHT = (152, 157, 163)   # NW/SW lit concrete wall
C_CONC_MID   = (124, 129, 136)   # mid concrete panel
C_CONC_SHAD  = (88,  93,  100)   # SE shadowed concrete face
C_CONC_DEEP  = (56,  60,  67)    # recessed overhang / void shadow
C_CONC_DARK  = (35,  38,  44)    # deepest window / doorway core
C_LINE       = (26,  29,  34)    # subtle architectural ink edge
C_STEEL      = (64,  70,  78)    # dark steel mullions / vents
C_AMBER      = (248, 178, 68)    # warm sodium-vapor window glow
C_AMBER_HI   = (255, 224, 132)   # amber core highlight
C_AMBER_DIM  = (176, 114, 42)    # dimmer indirect amber light
C_WATER_TOP  = (58,  70,  82)    # dark steel reflecting water
C_WATER_HI   = (92,  108, 122)   # soft ripple reflection
C_FOLIAGE_1  = (78,  90,  78)    # muted brutalist urban sage/olive
C_FOLIAGE_2  = (100, 112, 98)
C_FOLIAGE_SH = (50,  58,  52)
C_TRUNK      = (68,  62,  58)
C_WOOD       = (108, 78,  54)    # dark walnut bench slats


def _rgba(rgb, a=255):
    return (int(rgb[0]), int(rgb[1]), int(rgb[2]), int(a))


def _clamp(v):
    return max(0, min(255, int(v)))


def _add_concrete_texture(img, seed=1, strength=7.0, formwork_step=16, rain=True):
    """Adds subtle board-formed concrete grain, horizontal seam lines, and vertical rain streaks."""
    arr = np.array(img, dtype=np.float32)
    h, w, _ = arr.shape
    mask = arr[:, :, 3] > 18
    if not np.any(mask):
        return img
    rng = np.random.default_rng(seed)
    grain = rng.normal(0.0, strength, size=(h, w))
    # Soft 2x2-like variation via row/col streaks
    if rain:
        col_streak = rng.normal(0.0, strength * 0.55, size=(1, w))
        # Fade gently downward
        y_fade = np.linspace(0.7, 1.0, h)[:, None]
        grain += col_streak * y_fade
    if formwork_step > 0:
        for yy in range(formwork_step, h, formwork_step):
            grain[yy, :] -= strength * 0.9
            if yy + 1 < h:
                grain[yy + 1, :] += strength * 0.35
    for c in range(3):
        arr[:, :, c] = np.where(mask, np.clip(arr[:, :, c] + grain, 0, 255), arr[:, :, c])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def _iso_diamond(cx, cy, hw, hh):
    return [(cx, cy - hh), (cx + hw, cy), (cx, cy + hh), (cx - hw, cy)]


def _draw_iso_box(draw, cx, cy_base, w_sw, d_se, h,
                  c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD,
                  outline=C_LINE, ow=2, formwork=0, seed=1, draw_ties=False):
    """
    Draws a 2:1 dimetric isometric box anchored at its BOTTOM-FRONT corner (cx, cy_base).
    - w_sw: extent going up-left (-x = -w_sw*2, -y = -w_sw) -> front-left (SW) face
    - d_se: extent going up-right (+x = +d_se*2, -y = -d_se) -> front-right (SE) face
    Wait: here w_sw, d_se are pixel half-steps so 2:1 slope is preserved:
      v_sw = (-2*w_sw, -w_sw)
      v_se = (+2*d_se, -d_se)
    """
    b_f = (cx, cy_base)
    b_l = (cx - 2 * w_sw, cy_base - w_sw)
    b_r = (cx + 2 * d_se, cy_base - d_se)
    b_k = (cx - 2 * w_sw + 2 * d_se, cy_base - w_sw - d_se)

    t_f = (b_f[0], b_f[1] - h)
    t_l = (b_l[0], b_l[1] - h)
    t_r = (b_r[0], b_r[1] - h)
    t_k = (b_k[0], b_k[1] - h)

    # Left (SW-facing) face
    draw.polygon([b_l, b_f, t_f, t_l], fill=_rgba(c_left), outline=_rgba(outline))
    # Right (SE-facing) face
    draw.polygon([b_f, b_r, t_r, t_f], fill=_rgba(c_right), outline=_rgba(outline))
    # Top face
    draw.polygon([t_k, t_r, t_f, t_l], fill=_rgba(c_top), outline=_rgba(outline))

    # Crisp edge highlight along front vertical edge & top ridges
    if ow > 0:
        hi = _rgba((_clamp(c_top[0] + 24), _clamp(c_top[1] + 24), _clamp(c_top[2] + 26)), 185)
        draw.line([t_l, t_f], fill=hi, width=max(1, ow // 2))
        draw.line([t_f, t_r], fill=_rgba(outline), width=max(1, ow // 2))
        draw.line([b_f, t_f], fill=_rgba((_clamp(c_left[0] + 18), _clamp(c_left[1] + 18), _clamp(c_left[2] + 18)), 160), width=max(1, ow // 2))
        # Outer silhouette stroke
        for a, b in [(b_l, b_f), (b_f, b_r), (b_l, t_l), (b_r, t_r), (t_l, t_k), (t_k, t_r)]:
            draw.line([a, b], fill=_rgba(outline), width=ow)

    # Board-formed horizontal seam lines + optional tie-rod pinholes on visible faces
    if formwork > 0:
        rng = random.Random(seed)
        for yy in range(formwork, int(h), formwork):
            y_off = yy
            l_col = _rgba((_clamp(c_left[0] - 20), _clamp(c_left[1] - 20), _clamp(c_left[2] - 20)), 140)
            r_col = _rgba((_clamp(c_right[0] - 18), _clamp(c_right[1] - 18), _clamp(c_right[2] - 18)), 140)
            draw.line([(b_l[0], b_l[1] - y_off), (b_f[0], b_f[1] - y_off)], fill=l_col, width=max(1, ow // 2))
            draw.line([(b_f[0], b_f[1] - y_off), (b_r[0], b_r[1] - y_off)], fill=r_col, width=max(1, ow // 2))
            if draw_ties:
                for t in (0.2, 0.5, 0.8):
                    px_l = b_l[0] + (b_f[0] - b_l[0]) * t
                    py_l = b_l[1] + (b_f[1] - b_l[1]) * t - y_off + formwork * 0.5
                    draw.ellipse([px_l - 2, py_l - 2, px_l + 2, py_l + 2], fill=_rgba(C_CONC_DEEP, 150))
                    px_r = b_f[0] + (b_r[0] - b_f[0]) * t
                    py_r = b_f[1] + (b_r[1] - b_f[1]) * t - y_off + formwork * 0.5
                    draw.ellipse([px_r - 2, py_r - 2, px_r + 2, py_r + 2], fill=_rgba(C_CONC_DARK, 150))
                if rng.random() < 0.35:
                    # Subtle weathering stain
                    tx = rng.uniform(0.15, 0.85)
                    px_l = b_l[0] + (b_f[0] - b_l[0]) * tx
                    py_l = b_l[1] + (b_f[1] - b_l[1]) * tx - h
                    draw.line([(px_l, py_l), (px_l, py_l + rng.uniform(0.15, 0.45) * h)],
                              fill=_rgba(C_CONC_SHAD, 65), width=max(2, ow))

    return {'b_f': b_f, 'b_l': b_l, 'b_r': b_r, 'b_k': b_k, 't_f': t_f, 't_l': t_l, 't_r': t_r, 't_k': t_k}


def _face_quad(p_bl, p_br, u0, u1, v0, v1, h):
    """Computes a window/recess quad on a vertical iso face from bottom-left->bottom-right."""
    def pt(u, v):
        bx = p_bl[0] + (p_br[0] - p_bl[0]) * u
        by = p_bl[1] + (p_br[1] - p_bl[1]) * u
        return (bx, by - v * h)
    return [pt(u0, v0), pt(u1, v0), pt(u1, v1), pt(u0, v1)]


def _draw_window_grid(draw, p_bl, p_br, h, cols, rows, u_pad=0.10, v_bot=0.14, v_top=0.88,
                      u_gap=0.05, v_gap=0.05, amber_prob=0.38, seed=1, depth_col=C_CONC_DEEP,
                      slit=False):
    rng = random.Random(seed)
    du = (1.0 - 2 * u_pad - u_gap * (cols - 1)) / max(1, cols)
    dv = (v_top - v_bot - v_gap * (rows - 1)) / max(1, rows)
    for r in range(rows):
        v0 = v_bot + r * (dv + v_gap)
        v1 = v0 + dv
        for c in range(cols):
            u0 = u_pad + c * (du + u_gap)
            u1 = u0 + du
            q = _face_quad(p_bl, p_br, u0, u1, v0, v1, h)
            # Deep brutalist recessed shadow frame
            draw.polygon(q, fill=_rgba(depth_col), outline=_rgba(C_LINE))
            # Inner glass pane shifted slightly inward (simulated recess depth)
            inset_u = du * (0.14 if not slit else 0.18)
            inset_v = dv * (0.14 if not slit else 0.10)
            q_in = _face_quad(p_bl, p_br, u0 + inset_u, u1 - inset_u * 0.6, v0 + inset_v, v1 - inset_v * 0.9, h)
            lit = rng.random() < amber_prob
            if lit:
                gc = C_AMBER if rng.random() < 0.7 else C_AMBER_DIM
                draw.polygon(q_in, fill=_rgba(gc))
                # Bright upper-lower subtle highlight bar
                q_hi = _face_quad(p_bl, p_br, u0 + inset_u * 1.3, u1 - inset_u * 1.1, v0 + inset_v * 1.3, v0 + dv * 0.42, h)
                draw.polygon(q_hi, fill=_rgba(C_AMBER_HI, 175))
            else:
                draw.polygon(q_in, fill=_rgba(C_CONC_DARK))
                # Subtle cold sky diagonal tint
                q_sky = _face_quad(p_bl, p_br, u0 + inset_u, u1 - inset_u * 0.8, v1 - dv * 0.38, v1 - inset_v, h)
                draw.polygon(q_sky, fill=_rgba((64, 74, 88), 115))


def _make_canvas(w, h, ss=4):
    return Image.new("RGBA", (w * ss, h * ss), (0, 0, 0, 0)), ss


def _finish(img, w, h, seed=1, grain_strength=5.5, formwork=0, rain=True):
    img = _add_concrete_texture(img, seed=seed, strength=grain_strength, formwork_step=formwork, rain=rain)
    return img.resize((w, h), Image.LANCZOS)


def _add_glow(base, cx, cy, rx, ry, color=C_AMBER, alpha=88):
    ov = Image.new("RGBA", base.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=_rgba(color, alpha))
    ov = ov.filter(ImageFilter.GaussianBlur(radius=max(4, int(min(rx, ry) * 0.55))))
    base.alpha_composite(ov)


def _write_meta(png_path, pivot_x, pivot_y, ppu=100, filter_mode=1):
    name_base = os.path.splitext(os.path.basename(png_path))[0]
    rel = os.path.relpath(png_path, PROJECT_ROOT).replace("\\", "/")
    im = Image.open(png_path)
    w, h = im.size
    h_hex = hashlib.md5(f"brutal_city:{rel}".encode()).hexdigest()
    guid = h_hex[:32]
    int_id = int(h_hex[:15], 16) % 800000000000000000 + 100000000000000000
    sp_id = h_hex[8:24] + "0800000000000000"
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
    filterMode: {filter_mode}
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
    spriteID: {h_hex[:32]}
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


# ---------------- TILE BUILDERS ----------------

def make_ground_tile(variant):
    W, H = 96, 50
    img, ss = _make_canvas(W, H, ss=4)
    d = ImageDraw.Draw(img)
    cx, cy = W * ss * 0.5, H * ss * 0.5
    hw, hh = 47.2 * ss, 23.8 * ss
    pts = _iso_diamond(cx, cy, hw, hh)
    colors = [
        (134, 140, 146),
        (122, 128, 134),
        (142, 146, 151),
        (158, 162, 166),  # plaza
        (78,  82,  90),   # dark asphalt boulevard
        C_WATER_TOP,      # canal water
    ]
    base = colors[variant]
    d.polygon(pts, fill=_rgba(base))

    # Subtle internal concrete panel grid matching iso axes
    def seam(col, width=2, alpha=130):
        c = _rgba(col, alpha)
        for t in (0.5,):
            a = (pts[0][0] + (pts[1][0] - pts[0][0]) * t, pts[0][1] + (pts[1][1] - pts[0][1]) * t)
            b = (pts[3][0] + (pts[2][0] - pts[3][0]) * t, pts[3][1] + (pts[2][1] - pts[3][1]) * t)
            d.line([a, b], fill=c, width=width)
            a2 = (pts[0][0] + (pts[3][0] - pts[0][0]) * t, pts[0][1] + (pts[3][1] - pts[0][1]) * t)
            b2 = (pts[1][0] + (pts[2][0] - pts[1][0]) * t, pts[1][1] + (pts[2][1] - pts[1][1]) * t)
            d.line([a2, b2], fill=c, width=width)

    if variant in (0, 1, 2):
        seam((92, 97, 104), width=3, alpha=110)
        d.polygon(pts, outline=_rgba((104, 110, 118), 115), width=2)
        if variant == 1:
            # Subtle poured-concrete crack & tie-rod dots
            d.line([(cx - 16 * ss, cy - 3 * ss), (cx - 4 * ss, cy + 2 * ss), (cx + 9 * ss, cy - 1 * ss)],
                   fill=_rgba((76, 80, 88), 130), width=2)
        for ox, oy in [(-18, -4), (18, -4), (0, 8), (0, -10)]:
            d.ellipse([cx + ox * ss - 3, cy + oy * ss - 2, cx + ox * ss + 3, cy + oy * ss + 2],
                      fill=_rgba((82, 86, 94), 95))
    elif variant == 3:
        # Hero coffered plaza pavers with subtle brass/amber seam highlights
        seam((104, 110, 118), width=4, alpha=150)
        inner = _iso_diamond(cx, cy, hw * 0.72, hh * 0.72)
        d.polygon(inner, outline=_rgba((190, 194, 198), 160), width=3)
        d.polygon(pts, outline=_rgba((108, 114, 122), 160), width=3)
        # Tiny corner amber rivet dots
        for px, py in inner:
            d.ellipse([px - 4, py - 3, px + 4, py + 3], fill=_rgba(C_AMBER_DIM, 180))
    elif variant == 4:
        # Dark basalt boulevard tile with clean light-grey edge bevel & expansion line
        seam((58, 62, 70), width=3, alpha=145)
        d.polygon(pts, outline=_rgba((60, 64, 72), 140), width=2)
        d.line([(cx - 12 * ss, cy), (cx + 12 * ss, cy)], fill=_rgba((106, 112, 120), 90), width=3)
    elif variant == 5:
        # Reflecting canal water with crisp architectural horizontal reflections
        rng = random.Random(901)
        for i in range(9):
            ry = cy - hh * 0.68 + i * (hh * 0.17)
            xspan = hw * (0.68 - abs(ry - cy) / hh * 0.52)
            ox = rng.uniform(-10 * ss, 10 * ss)
            d.line([(cx - xspan * 0.5 + ox, ry), (cx + xspan * 0.4 + ox, ry)],
                   fill=_rgba(C_WATER_HI, rng.randint(55, 110)), width=rng.randint(2, 4))
        # Soft amber reflection flecks
        d.line([(cx - 12 * ss, cy - 3 * ss), (cx - 2 * ss, cy - 3 * ss)], fill=_rgba(C_AMBER, 42), width=3)
        d.polygon(pts, outline=_rgba((40, 48, 58), 120), width=2)

    return _finish(img, W, H, seed=10 + variant, grain_strength=4.5 if variant < 5 else 2.2, rain=False)


# ---------------- ARCHITECTURE BUILDERS ----------------

def make_gate():
    """Monumental Brutalist concrete twin-pylon portal gatehouse facing SW (clean symmetric arch + cantilevered lintel)."""
    W, H = 380, 380
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    # Gate spans along w_sw (bottom-right -> top-left) so the wide archway opens SW (bottom-left) & NE (top-right)!
    cx = W * 0.50 * ss + 14 * ss
    by = H * 0.90 * ss

    # Ground shadow under doorway
    ov_sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov_sh).polygon(_iso_diamond(cx - 24 * ss, by - 36 * ss, 130 * ss, 56 * ss), fill=(10, 12, 16, 80))
    img.alpha_composite(ov_sh.filter(ImageFilter.GaussianBlur(8)))

    # Right rear buttress wall wing (extends SE behind right pylon)
    _draw_iso_box(d, cx + 62 * ss, by - 4 * ss, w_sw=18 * ss, d_se=18 * ss, h=148 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=4, formwork=24 * ss, seed=101, draw_ties=True)
    # Left rear buttress wall wing (extends NW behind left pylon)
    _draw_iso_box(d, cx - 96 * ss, by - 82 * ss, w_sw=18 * ss, d_se=18 * ss, h=148 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=4, formwork=24 * ss, seed=102, draw_ties=True)

    # Left monolithic concrete pylon
    lp = _draw_iso_box(d, cx - 54 * ss, by - 60 * ss, w_sw=24 * ss, d_se=22 * ss, h=204 * ss,
                       c_top=C_CONC_TOP, c_left=(164, 169, 175), c_right=C_CONC_SHAD, ow=4, formwork=26 * ss, seed=103, draw_ties=True)
    _draw_window_grid(d, lp['b_l'], lp['b_f'], 204 * ss, cols=1, rows=3, u_pad=0.30, v_bot=0.20, v_top=0.80, amber_prob=0.90, seed=11, slit=True)

    # Deep dark doorway threshold slab between both pylons
    _draw_iso_box(d, cx + 10 * ss, by - 14 * ss, w_sw=34 * ss, d_se=20 * ss, h=6 * ss,
                  c_top=(96, 102, 110), c_left=(74, 80, 88), c_right=C_CONC_DEEP, ow=3, seed=109)

    # Dark archway shadow depth panel on right inner wall of left pylon (reads as a deep portal passage!)
    void_pts = [lp['b_f'], (lp['b_f'][0] + 44 * ss, lp['b_f'][1] + 22 * ss),
                (lp['b_f'][0] + 44 * ss, lp['b_f'][1] + 22 * ss - 122 * ss),
                (lp['b_f'][0], lp['b_f'][1] - 122 * ss)]
    d.polygon(void_pts, fill=_rgba(C_CONC_DARK, 225))

    # Right forward monolithic concrete pylon
    rp = _draw_iso_box(d, cx + 44 * ss, by - 11 * ss, w_sw=24 * ss, d_se=22 * ss, h=204 * ss,
                       c_top=C_CONC_TOP, c_left=(160, 165, 171), c_right=C_CONC_SHAD, ow=4, formwork=26 * ss, seed=104, draw_ties=True)
    _draw_window_grid(d, rp['b_l'], rp['b_f'], 204 * ss, cols=1, rows=3, u_pad=0.30, v_bot=0.20, v_top=0.80, amber_prob=0.90, seed=12, slit=True)
    _draw_window_grid(d, rp['b_f'], rp['b_r'], 204 * ss, cols=1, rows=3, u_pad=0.34, v_bot=0.20, v_top=0.80, amber_prob=0.45, seed=13, slit=True)

    # Overhead massive cantilevered Brutalist lintel spanning cleanly over BOTH pylons!
    lintel = _draw_iso_box(d, cx + 48 * ss, by - 150 * ss, w_sw=78 * ss, d_se=28 * ss, h=58 * ss,
                           c_top=(188, 193, 198), c_left=(146, 151, 158), c_right=(82, 87, 94), ow=5, formwork=18 * ss, seed=105, draw_ties=True)
    # Recessed coffered brutalist crown block
    _draw_iso_box(d, cx + 44 * ss, by - 208 * ss, w_sw=72 * ss, d_se=22 * ss, h=26 * ss,
                  c_top=(198, 203, 208), c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, seed=106)

    # Vertical concrete fins across front lintel face with center glowing amber emblem slits
    p_bl, p_br = lintel['b_l'], lintel['b_f']
    for i in range(7):
        u0 = 0.06 + i * 0.132
        q_rib = _face_quad(p_bl, p_br, u0, u0 + 0.080, 0.18, 0.82, 58 * ss)
        d.polygon(q_rib, fill=_rgba(C_CONC_DEEP), outline=_rgba(C_LINE))
        if i in (2, 3, 4):
            q_gl = _face_quad(p_bl, p_br, u0 + 0.015, u0 + 0.065, 0.28, 0.72, 58 * ss)
            d.polygon(q_gl, fill=_rgba(C_AMBER if i != 3 else C_AMBER_HI))

    # Warm amber sodium-vapor light bar tucked directly under lintel overhang
    p_s0 = (p_bl[0] + (p_br[0] - p_bl[0]) * 0.24, p_bl[1] + (p_br[1] - p_bl[1]) * 0.24 + 5 * ss)
    p_s1 = (p_bl[0] + (p_br[0] - p_bl[0]) * 0.76, p_bl[1] + (p_br[1] - p_bl[1]) * 0.76 + 5 * ss)
    d.line([p_s0, p_s1], fill=_rgba(C_AMBER_HI), width=5 * ss)
    _add_glow(img, (p_s0[0] + p_s1[0]) * 0.5, (p_s0[1] + p_s1[1]) * 0.5 + 14 * ss, 62 * ss, 28 * ss, C_AMBER, alpha=78)

    # Rooftop subtle antennae/beacons
    for ox, oy in [(-58, -264), (16, -228)]:
        ax, ay = cx + ox * ss, by + oy * ss
        d.line([(ax, ay), (ax, ay - 28 * ss)], fill=_rgba(C_STEEL), width=3)
        d.ellipse([ax - 5, ay - 30 * ss - 5, ax + 5, ay - 30 * ss + 5], fill=_rgba(C_AMBER_HI))

    return _finish(img, W, H, seed=201, grain_strength=5.6)


def make_citadel():
    """Towering Brutalist Central Ministry Citadel (stepped inverted-ziggurat concrete fortress)."""
    W, H = 480, 530
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx = W * 0.50 * ss
    by = H * 0.91 * ss

    # Ground shadow plinth
    _draw_iso_box(d, cx, by, w_sw=96 * ss, d_se=96 * ss, h=20 * ss,
                  c_top=(142, 148, 154), c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=4, seed=300)

    # Rear left structural core slab
    _draw_iso_box(d, cx - 16 * ss, by - 22 * ss, w_sw=68 * ss, d_se=52 * ss, h=210 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_MID, c_right=C_CONC_SHAD, ow=4, formwork=24 * ss, seed=301, draw_ties=True)

    # Grand main podium block with deep brutalist colonnade
    pod = _draw_iso_box(d, cx + 10 * ss, by - 16 * ss, w_sw=76 * ss, d_se=70 * ss, h=110 * ss,
                        c_top=(170, 175, 180), c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, formwork=24 * ss, seed=302, draw_ties=True)
    # Recessed grand dark entrance colonnade on SW face
    _draw_window_grid(d, pod['b_l'], pod['b_f'], 110 * ss, cols=5, rows=1, u_pad=0.09, v_bot=0.04, v_top=0.62, u_gap=0.05, amber_prob=0.55, seed=303)
    _draw_window_grid(d, pod['b_f'], pod['b_r'], 110 * ss, cols=4, rows=2, u_pad=0.10, v_bot=0.22, v_top=0.80, amber_prob=0.35, seed=304)

    # Glowing amber entrance lobby portal at center of SW face
    q_door = _face_quad(pod['b_l'], pod['b_f'], 0.36, 0.64, 0.02, 0.56, 110 * ss)
    d.polygon(q_door, fill=_rgba(C_CONC_DARK), outline=_rgba(C_LINE))
    q_dl = _face_quad(pod['b_l'], pod['b_f'], 0.41, 0.59, 0.04, 0.48, 110 * ss)
    d.polygon(q_dl, fill=_rgba(C_AMBER, 220))
    _add_glow(img, (q_dl[0][0] + q_dl[2][0]) * 0.5, (q_dl[0][1] + q_dl[2][1]) * 0.5, 42 * ss, 28 * ss, C_AMBER, alpha=80)

    # Inverted-ziggurat cantilevered mid-tier (wider than podium!)
    mid = _draw_iso_box(d, cx + 10 * ss, by - 122 * ss, w_sw=84 * ss, d_se=78 * ss, h=86 * ss,
                        c_top=(182, 187, 192), c_left=(156, 161, 168), c_right=(86, 91, 98), ow=5, formwork=20 * ss, seed=305, draw_ties=True)
    _draw_window_grid(d, mid['b_l'], mid['b_f'], 86 * ss, cols=6, rows=2, u_pad=0.07, v_bot=0.18, v_top=0.80, u_gap=0.04, amber_prob=0.45, seed=306)
    _draw_window_grid(d, mid['b_f'], mid['b_r'], 86 * ss, cols=5, rows=2, u_pad=0.08, v_bot=0.18, v_top=0.80, u_gap=0.04, amber_prob=0.30, seed=307)

    # Dramatic cantilevered crown level (widest brutalist waffle slab!)
    top = _draw_iso_box(d, cx + 10 * ss, by - 208 * ss, w_sw=92 * ss, d_se=84 * ss, h=92 * ss,
                        c_top=(198, 203, 208), c_left=(166, 171, 177), c_right=(92, 97, 104), ow=5, formwork=22 * ss, seed=308, draw_ties=True)
    _draw_window_grid(d, top['b_l'], top['b_f'], 92 * ss, cols=7, rows=2, u_pad=0.06, v_bot=0.20, v_top=0.78, u_gap=0.035, amber_prob=0.48, seed=309)
    _draw_window_grid(d, top['b_f'], top['b_r'], 92 * ss, cols=6, rows=2, u_pad=0.07, v_bot=0.20, v_top=0.78, u_gap=0.04, amber_prob=0.36, seed=310)

    # Iconic vertical elevator / brutalist service tower rising above the crown on the back-left!
    core = _draw_iso_box(d, cx - 20 * ss, by - 294 * ss, w_sw=34 * ss, d_se=28 * ss, h=110 * ss,
                         c_top=(202, 207, 212), c_left=(158, 163, 170), c_right=(84, 89, 96), ow=5, formwork=22 * ss, seed=311, draw_ties=True)
    _draw_window_grid(d, core['b_l'], core['b_f'], 110 * ss, cols=1, rows=4, u_pad=0.34, v_bot=0.14, v_top=0.86, amber_prob=0.92, seed=312, slit=True)

    # Rooftop mechanical penthouses & twin amber beacons
    _draw_iso_box(d, cx + 30 * ss, by - 304 * ss, w_sw=22 * ss, d_se=20 * ss, h=38 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=4, seed=313)
    for ax, ay, ah in [(cx - 32 * ss, by - 412 * ss, 62 * ss), (cx - 12 * ss, by - 404 * ss, 42 * ss)]:
        d.line([(ax, ay), (ax, ay - ah)], fill=_rgba(C_STEEL), width=4)
        d.ellipse([ax - 6, ay - ah - 6, ax + 6, ay - ah + 6], fill=_rgba(C_AMBER_HI))
        _add_glow(img, ax, ay - ah, 18 * ss, 18 * ss, C_AMBER, alpha=95)

    return _finish(img, W, H, seed=314, grain_strength=5.2)


def make_tower_a():
    """Brutalist residential slab tower with stacked cantilevered concrete loggias."""
    W, H = 320, 456
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss + 8 * ss, H * 0.91 * ss

    # Ground podium slab
    _draw_iso_box(d, cx, by, w_sw=62 * ss, d_se=54 * ss, h=20 * ss,
                  c_top=(148, 153, 160), c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=4, seed=401)
    # Main tower mass
    body = _draw_iso_box(d, cx + 4 * ss, by - 18 * ss, w_sw=54 * ss, d_se=46 * ss, h=266 * ss,
                         c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, formwork=26 * ss, seed=402, draw_ties=True)
    # Stacked deep recessed balcony ribbons
    _draw_window_grid(d, body['b_l'], body['b_f'], 266 * ss, cols=4, rows=6, u_pad=0.10, v_bot=0.12, v_top=0.90, u_gap=0.05, v_gap=0.04, amber_prob=0.40, seed=403)
    _draw_window_grid(d, body['b_f'], body['b_r'], 266 * ss, cols=3, rows=6, u_pad=0.11, v_bot=0.12, v_top=0.90, u_gap=0.06, v_gap=0.04, amber_prob=0.30, seed=404)

    # Side brutalist stair core fin rising slightly taller
    core = _draw_iso_box(d, cx - 54 * ss, by - 46 * ss, w_sw=16 * ss, d_se=22 * ss, h=298 * ss,
                         c_top=(192, 197, 202), c_left=(146, 151, 158), c_right=(78, 83, 90), ow=4, formwork=28 * ss, seed=405)
    _draw_window_grid(d, core['b_l'], core['b_f'], 298 * ss, cols=1, rows=6, u_pad=0.34, v_bot=0.14, v_top=0.90, amber_prob=0.72, seed=406, slit=True)

    # Cantilevered eyebrow roof slab
    _draw_iso_box(d, cx + 8 * ss, by - 282 * ss, w_sw=60 * ss, d_se=50 * ss, h=22 * ss,
                  c_top=(194, 199, 204), c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, seed=407)
    # Warm ground lobby entrance door
    q_d = _face_quad(body['b_l'], body['b_f'], 0.34, 0.62, 0.01, 0.10, 266 * ss)
    d.polygon(q_d, fill=_rgba(C_AMBER, 205), outline=_rgba(C_LINE))
    _add_glow(img, (q_d[0][0] + q_d[2][0]) * 0.5, (q_d[0][1] + q_d[2][1]) * 0.5, 28 * ss, 18 * ss, C_AMBER, alpha=68)

    # Roof vent box
    _draw_iso_box(d, cx + 10 * ss, by - 306 * ss, w_sw=20 * ss, d_se=18 * ss, h=28 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=3, seed=408)
    return _finish(img, W, H, seed=409, grain_strength=5.6)


def make_tower_b():
    """Brutalist Habitat-67 inspired interlocking concrete cube apartment block."""
    W, H = 320, 410
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.90 * ss

    # Podium plinth
    _draw_iso_box(d, cx, by, w_sw=64 * ss, d_se=58 * ss, h=18 * ss,
                  c_top=(150, 155, 162), c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=4, seed=500)
    # Stacked shifted modules
    mods = [
        (cx - 22 * ss, by - 26 * ss, 36 * ss, 34 * ss, 76 * ss, 501),
        (cx + 28 * ss, by - 20 * ss, 32 * ss, 34 * ss, 80 * ss, 502),
        (cx + 4 * ss,  by - 92 * ss, 46 * ss, 40 * ss, 78 * ss, 503),
        (cx - 26 * ss, by - 166 * ss, 38 * ss, 32 * ss, 72 * ss, 504),
        (cx + 30 * ss, by - 160 * ss, 34 * ss, 30 * ss, 84 * ss, 505),
        (cx + 4 * ss,  by - 234 * ss, 40 * ss, 34 * ss, 62 * ss, 506),
    ]
    for mx, my, ww, dd, hh, sd in mods:
        b = _draw_iso_box(d, mx, my, w_sw=ww, d_se=dd, h=hh,
                          c_top=(184, 189, 195), c_left=(156, 161, 168), c_right=(88, 93, 100),
                          ow=4, formwork=24 * ss, seed=sd, draw_ties=True)
        _draw_window_grid(d, b['b_l'], b['b_f'], hh, cols=2, rows=1, u_pad=0.14, v_bot=0.22, v_top=0.76, u_gap=0.08, amber_prob=0.52, seed=sd + 20)
        _draw_window_grid(d, b['b_f'], b['b_r'], hh, cols=2, rows=1, u_pad=0.16, v_bot=0.22, v_top=0.76, u_gap=0.08, amber_prob=0.32, seed=sd + 40)

    # Roof parapet frame
    _draw_iso_box(d, cx + 4 * ss, by - 294 * ss, w_sw=34 * ss, d_se=28 * ss, h=14 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_MID, c_right=C_CONC_SHAD, ow=3, seed=507)
    return _finish(img, W, H, seed=508, grain_strength=5.6)


def make_monument():
    """Brutalist Central Plaza Reflecting Obelisk recessed cleanly inside a concrete water basin."""
    W, H = 260, 290
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.88 * ss

    # Outer stepped concrete basin plinth (drawn FIRST)
    outer = _draw_iso_box(d, cx, by, w_sw=54 * ss, d_se=54 * ss, h=18 * ss,
                          c_top=(170, 175, 180), c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, seed=601)
    # Recessed dark slate reflecting water surface sitting cleanly INSIDE outer['t_*'] top face!
    top_cy = outer['t_f'][1] - 54 * ss
    water_pts = _iso_diamond(cx, top_cy, 88 * ss, 44 * ss)
    d.polygon(water_pts, fill=_rgba(C_WATER_TOP), outline=_rgba(C_CONC_DEEP), width=4)
    # Subtle water curb shadow along back edges (NW/NE)
    d.line([water_pts[3], water_pts[0], water_pts[1]], fill=_rgba(C_CONC_DARK, 210), width=5)
    for ox, oy, sp in [(-24, -6, 20), (14, 2, 24), (-10, 14, 18), (22, 12, 16)]:
        d.line([(cx + (ox - sp * 0.5) * ss, top_cy + oy * ss),
                (cx + (ox + sp * 0.5) * ss, top_cy + oy * ss)],
               fill=_rgba(C_WATER_HI, 115), width=3)

    # Central pedestal plinth rising cleanly from the middle of the water
    _draw_iso_box(d, cx, top_cy + 20 * ss, w_sw=22 * ss, d_se=22 * ss, h=20 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, seed=602)
    # Split brutalist twin monolith slabs framing a glowing warm-amber vertical light core!
    _draw_iso_box(d, cx - 14 * ss, top_cy - 2 * ss, w_sw=11 * ss, d_se=12 * ss, h=148 * ss,
                  c_top=(192, 197, 202), c_left=(158, 163, 170), c_right=(82, 87, 94), ow=4, formwork=28 * ss, seed=603)
    amber_pts = [(cx - 7 * ss, top_cy - 4 * ss), (cx + 7 * ss, top_cy - 4 * ss),
                 (cx + 7 * ss, top_cy - 140 * ss), (cx - 7 * ss, top_cy - 140 * ss)]
    d.polygon(amber_pts, fill=_rgba(C_AMBER))
    d.rectangle([cx - 3 * ss, top_cy - 138 * ss, cx + 3 * ss, top_cy - 6 * ss], fill=_rgba(C_AMBER_HI))
    _add_glow(img, cx, top_cy - 70 * ss, 36 * ss, 76 * ss, C_AMBER, alpha=88)

    _draw_iso_box(d, cx + 16 * ss, top_cy + 4 * ss, w_sw=10 * ss, d_se=12 * ss, h=134 * ss,
                  c_top=(188, 193, 198), c_left=(146, 151, 158), c_right=(76, 81, 88), ow=4, formwork=28 * ss, seed=604)
    return _finish(img, W, H, seed=605, grain_strength=5.2)


def make_bridge():
    """Brutalist board-formed concrete slab bridge spanning SW->NE cleanly over a 3-tile canal."""
    W, H = 290, 220
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx = W * 0.50 * ss - 36 * ss
    cy = H * 0.85 * ss

    # Ground shadow cast softly into the canal under deck
    ov_sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sh_pts = [(cx - 64 * ss, cy - 28 * ss), (cx + 12 * ss, cy + 12 * ss),
              (cx + 132 * ss, cy - 48 * ss), (cx + 56 * ss, cy - 88 * ss)]
    ImageDraw.Draw(ov_sh).polygon(sh_pts, fill=(14, 18, 24, 100))
    img.alpha_composite(ov_sh.filter(ImageFilter.GaussianBlur(7)))

    # Main heavy concrete deck slab spanning along d_se (SW -> NE)
    deck = _draw_iso_box(d, cx + 10 * ss, cy - 2 * ss, w_sw=36 * ss, d_se=60 * ss, h=18 * ss,
                         c_top=(154, 160, 166), c_left=(120, 126, 134), c_right=(70, 75, 82), ow=4, seed=702)
    # Concrete deck expansion joints & center tactile strip
    for t in (0.16, 0.33, 0.50, 0.67, 0.84):
        p0 = (deck['t_l'][0] + (deck['t_k'][0] - deck['t_l'][0]) * t, deck['t_l'][1] + (deck['t_k'][1] - deck['t_l'][1]) * t)
        p1 = (deck['t_f'][0] + (deck['t_r'][0] - deck['t_f'][0]) * t, deck['t_f'][1] + (deck['t_r'][1] - deck['t_f'][1]) * t)
        d.line([p0, p1], fill=_rgba((86, 92, 100), 165), width=3)

    # Low battered far concrete parapet wall (flush along NW edge)
    _draw_iso_box(d, deck['t_l'][0] + 12 * ss, deck['t_l'][1] + 6 * ss, w_sw=6 * ss, d_se=60 * ss, h=20 * ss,
                  c_top=(190, 195, 200), c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=3, seed=703)
    # Low battered near concrete parapet wall (flush along SE edge) with warm amber knee-height light slits
    par = _draw_iso_box(d, deck['t_f'][0], deck['t_f'][1], w_sw=6 * ss, d_se=60 * ss, h=20 * ss,
                        c_top=(188, 193, 198), c_left=C_CONC_LIGHT, c_right=(86, 91, 98), ow=3, seed=704)
    for t in (0.20, 0.50, 0.80):
        lx = par['b_f'][0] + (par['b_r'][0] - par['b_f'][0]) * t
        ly = par['b_f'][1] + (par['b_r'][1] - par['b_f'][1]) * t - 10 * ss
        d.rectangle([lx - 5 * ss, ly - 3 * ss, lx + 5 * ss, ly + 2 * ss], fill=_rgba(C_AMBER_HI))
        _add_glow(img, lx, ly, 16 * ss, 10 * ss, C_AMBER, alpha=62)

    return _finish(img, W, H, seed=706, grain_strength=5.0)


def make_lamp():
    W, H = 72, 156
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.92 * ss

    # Ground plinth
    _draw_iso_box(d, cx, by, w_sw=9 * ss, d_se=9 * ss, h=14 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=3, seed=801)
    # Slender concrete mast
    _draw_iso_box(d, cx, by - 14 * ss, w_sw=4 * ss, d_se=4 * ss, h=96 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=3, seed=802)
    # Cantilevered brutalist L-arm hood
    _draw_iso_box(d, cx + 10 * ss, by - 106 * ss, w_sw=12 * ss, d_se=6 * ss, h=14 * ss,
                  c_top=(188, 193, 198), c_left=C_CONC_MID, c_right=C_CONC_DEEP, ow=3, seed=803)
    # Warm amber sodium-vapor light strip + halo
    d.rectangle([cx + 4 * ss, by - 106 * ss, cx + 18 * ss, by - 100 * ss], fill=_rgba(C_AMBER_HI))
    _add_glow(img, cx + 11 * ss, by - 96 * ss, 22 * ss, 24 * ss, C_AMBER, alpha=110)
    return _finish(img, W, H, seed=804, grain_strength=4.0)


def make_bench():
    W, H = 112, 84
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.44 * ss, H * 0.82 * ss
    # Two brutalist trapezoidal concrete leg blocks resting squarely on ground beneath BOTH ends
    _draw_iso_box(d, cx - 2 * ss, by, w_sw=11 * ss, d_se=7 * ss, h=16 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=3, seed=811)
    _draw_iso_box(d, cx + 38 * ss, by - 20 * ss, w_sw=11 * ss, d_se=7 * ss, h=16 * ss,
                  c_top=C_CONC_TOP, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=3, seed=812)
    # Heavy concrete slab seat with warm dark-walnut slats sitting cleanly across both legs
    top = _draw_iso_box(d, cx, by - 16 * ss, w_sw=12 * ss, d_se=27 * ss, h=8 * ss,
                        c_top=C_WOOD, c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=3, seed=813)
    for t in (0.33, 0.66):
        a = (top['t_l'][0] + (top['t_f'][0] - top['t_l'][0]) * t, top['t_l'][1] + (top['t_f'][1] - top['t_l'][1]) * t)
        b = (top['t_k'][0] + (top['t_r'][0] - top['t_k'][0]) * t, top['t_k'][1] + (top['t_r'][1] - top['t_k'][1]) * t)
        d.line([a, b], fill=_rgba((64, 46, 30), 200), width=3)
    return _finish(img, W, H, seed=814, grain_strength=4.0)


def make_planter():
    W, H = 112, 106
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.85 * ss
    box = _draw_iso_box(d, cx, by, w_sw=20 * ss, d_se=20 * ss, h=28 * ss,
                        c_top=(68, 62, 56), c_left=C_CONC_LIGHT, c_right=C_CONC_SHAD, ow=4, seed=821)
    # Dark soil rim inset
    d.polygon([box['t_k'], box['t_r'], box['t_f'], box['t_l']], fill=_rgba((62, 58, 52)), outline=_rgba(C_CONC_TOP), width=4)
    # Sculpted geometric olive-sage boxwood cushion
    _draw_iso_box(d, cx, by - 28 * ss, w_sw=15 * ss, d_se=15 * ss, h=24 * ss,
                  c_top=C_FOLIAGE_2, c_left=C_FOLIAGE_1, c_right=C_FOLIAGE_SH, ow=3, seed=822)
    return _finish(img, W, H, seed=823, grain_strength=4.5)


def make_tree(variant):
    """Minimalist architectural urban tree in concrete ring grate with faceted low-poly brutalist canopy."""
    W, H = (156, 214) if variant == 0 else (140, 216)
    img, ss = _make_canvas(W, H, ss=3)
    d = ImageDraw.Draw(img)
    cx, by = W * 0.50 * ss, H * 0.90 * ss

    # Flush concrete base ring
    d.polygon(_iso_diamond(cx, by - 4 * ss, 30 * ss, 15 * ss), fill=_rgba(C_CONC_MID), outline=_rgba(C_LINE), width=3)
    d.polygon(_iso_diamond(cx, by - 4 * ss, 19 * ss, 9.5 * ss), fill=_rgba((64, 60, 56)))

    # Sculptural dark-charcoal trunk
    d.polygon([(cx - 5 * ss, by - 6 * ss), (cx + 5 * ss, by - 6 * ss),
               (cx + 3 * ss, by - 88 * ss), (cx - 4 * ss, by - 88 * ss)], fill=_rgba(C_TRUNK), outline=_rgba(C_LINE))

    if variant == 0:
        # Crisp faceted architectural box-hedge / stepped cloud canopy (fits brutalist concrete vibe!)
        d.line([(cx - 1 * ss, by - 58 * ss), (cx - 24 * ss, by - 92 * ss)], fill=_rgba(C_TRUNK), width=5 * ss)
        d.line([(cx + 1 * ss, by - 64 * ss), (cx + 24 * ss, by - 98 * ss)], fill=_rgba(C_TRUNK), width=5 * ss)
        _draw_iso_box(d, cx - 18 * ss, by - 90 * ss, w_sw=20 * ss, d_se=18 * ss, h=30 * ss,
                      c_top=C_FOLIAGE_2, c_left=C_FOLIAGE_1, c_right=C_FOLIAGE_SH, ow=3, seed=851)
        _draw_iso_box(d, cx + 22 * ss, by - 96 * ss, w_sw=18 * ss, d_se=18 * ss, h=28 * ss,
                      c_top=C_FOLIAGE_2, c_left=C_FOLIAGE_1, c_right=C_FOLIAGE_SH, ow=3, seed=852)
        _draw_iso_box(d, cx, by - 112 * ss, w_sw=26 * ss, d_se=24 * ss, h=34 * ss,
                      c_top=(118, 130, 114), c_left=C_FOLIAGE_2, c_right=C_FOLIAGE_1, ow=3, seed=853)
        _draw_iso_box(d, cx - 4 * ss, by - 142 * ss, w_sw=16 * ss, d_se=15 * ss, h=20 * ss,
                      c_top=(130, 142, 126), c_left=C_FOLIAGE_2, c_right=C_FOLIAGE_1, ow=3, seed=854)
    else:
        # Tall stepped architectural cypress column
        _draw_iso_box(d, cx, by - 76 * ss, w_sw=18 * ss, d_se=18 * ss, h=34 * ss,
                      c_top=C_FOLIAGE_1, c_left=C_FOLIAGE_1, c_right=C_FOLIAGE_SH, ow=3, seed=855)
        _draw_iso_box(d, cx, by - 108 * ss, w_sw=15 * ss, d_se=15 * ss, h=34 * ss,
                      c_top=C_FOLIAGE_2, c_left=C_FOLIAGE_2, c_right=C_FOLIAGE_SH, ow=3, seed=856)
        _draw_iso_box(d, cx, by - 140 * ss, w_sw=11 * ss, d_se=11 * ss, h=28 * ss,
                      c_top=(124, 136, 120), c_left=C_FOLIAGE_2, c_right=C_FOLIAGE_1, ow=3, seed=857)
        _draw_iso_box(d, cx, by - 166 * ss, w_sw=7 * ss, d_se=7 * ss, h=18 * ss,
                      c_top=(134, 146, 130), c_left=(116, 128, 114), c_right=C_FOLIAGE_1, ow=3, seed=858)

    return _finish(img, W, H, seed=860 + variant, grain_strength=5.2, rain=False)


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    specs = [
        ("brutal_ground_00.png", lambda: make_ground_tile(0), 0.5, 0.5),
        ("brutal_ground_01.png", lambda: make_ground_tile(1), 0.5, 0.5),
        ("brutal_ground_02.png", lambda: make_ground_tile(2), 0.5, 0.5),
        ("brutal_plaza_00.png",  lambda: make_ground_tile(3), 0.5, 0.5),
        ("brutal_path_00.png",   lambda: make_ground_tile(4), 0.5, 0.5),
        ("brutal_water_00.png",  lambda: make_ground_tile(5), 0.5, 0.5),
        ("brutal_gate.png",      make_gate,                   0.5, 0.14),
        ("brutal_citadel.png",   make_citadel,                0.5, 0.15),
        ("brutal_tower_a.png",   make_tower_a,                0.5, 0.14),
        ("brutal_tower_b.png",   make_tower_b,                0.5, 0.15),
        ("brutal_monument.png",  make_monument,               0.5, 0.16),
        ("brutal_bridge.png",    make_bridge,                 0.5, 0.22),
        ("brutal_lamp.png",      make_lamp,                   0.5, 0.08),
        ("brutal_bench.png",     make_bench,                  0.5, 0.18),
        ("brutal_planter.png",   make_planter,                0.5, 0.18),
        ("brutal_tree_00.png",   lambda: make_tree(0),        0.5, 0.10),
        ("brutal_tree_01.png",   lambda: make_tree(1),        0.5, 0.10),
    ]
    for fn, builder, px, py in specs:
        out_p = os.path.join(OUT_DIR, fn)
        im = builder()
        im.save(out_p)
        _write_meta(out_p, px, py, ppu=100, filter_mode=1)
        print(f"GENERATED {fn:22s} {im.size} pivot=({px},{py})")

    # Build visual preview contact sheet
    sheet = Image.new("RGB", (1180, 920), (34, 38, 46))
    dr = ImageDraw.Draw(sheet)
    x, y, row_h = 20, 20, 0
    for fn, _, _, _ in specs:
        im = Image.open(os.path.join(OUT_DIR, fn)).convert("RGBA")
        thumb = im.copy()
        thumb.thumbnail((190, 200), Image.LANCZOS)
        if x + 205 > 1160:
            x = 20
            y += row_h + 26
            row_h = 0
        sheet.paste(thumb, (x + (190 - thumb.width) // 2, y + (200 - thumb.height) // 2), thumb)
        dr.text((x + 4, y + 202), fn.replace(".png", ""), fill=(220, 224, 232))
        x += 220
        row_h = max(row_h, 200)
    prev = "/home/pc/.gemini/antigravity/brain/f1700f91-c74f-47e4-b235-177621e90e70/scratch/brutal_sprites_preview.png"
    sheet.save(prev)
    print(f"PREVIEW: {prev}")


if __name__ == "__main__":
    main()
