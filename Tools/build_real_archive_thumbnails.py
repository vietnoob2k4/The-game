"""Generates genuine full-map miniature isometric overview thumbnails for all 48 maps
in Assets/Resources/ArchiveMaps/*.png — replacing the old fake 2-building mockups.

- 21 maps present in SampleScene.unity are rendered directly from their REAL scene objects
  (with live runtime upgrades injected for Modern City 2.0x facades, extra greenery,
  enlarged trees, and parallel parked cars).
- 6 Prison floors are rendered with the fixed opaque border flagstones & sealed iron-bar cells.
- 21 procedural biome maps are rendered from their actual full-grid terrain, rivers, roads,
  buildings, gates, bridges, trees, and props (including the redesigned Garden & Centaur Village).
"""
import os, re, glob, math, random
from collections import defaultdict
from PIL import Image, ImageDraw

OUT_DIR = "Assets/Resources/ArchiveMaps"
os.makedirs(OUT_DIR, exist_ok=True)

# Ambient biome backdrop (top_rgb, bot_rgb)
BG_COLORS = {
    "HouseRoot": ((34, 28, 24), (20, 16, 14)),
    "HallwayRoot": ((36, 40, 50), (22, 24, 32)),
    "RooftopRoot": ((92, 142, 198), (176, 204, 232)),
    "StreetRoot": ((104, 152, 204), (192, 214, 236)),
    "NeighborhoodRoot": ((108, 156, 206), (196, 218, 238)),
    "GymStreetRoot": ((102, 152, 204), (192, 214, 236)),
    "ParkRoot": ((110, 168, 208), (192, 224, 196)),
    "EastStreetRoot": ((96, 138, 190), (186, 206, 228)),
    "BikeShopInteriorRoot": ((34, 36, 42), (20, 22, 26)),
    "GroceryStoreRoot": ((46, 40, 34), (28, 24, 20)),
    "GoldShopRoot": ((54, 34, 24), (30, 18, 12)),
    "GymInteriorRoot": ((32, 36, 44), (18, 20, 28)),
    "HospitalInteriorRoot": ((142, 180, 180), (104, 142, 144)),
    "CompanyOfficeRoot": ((42, 50, 66), (26, 30, 42)),
    "NightclubInteriorRoot": ((30, 14, 52), (14, 8, 28)),
    "FantasiaCastleInteriorRoot": ((44, 36, 52), (24, 18, 30)),
    "FantasiaArenaKeepRoot": ((58, 24, 26), (30, 12, 14)),
    "FantasiaArenaBasementRoot": ((28, 24, 24), (16, 14, 14)),
    "FantasiaPrisonRoot": ((26, 30, 38), (14, 16, 22)),
    "FantasiaPrisonB1Root": ((22, 28, 42), (12, 16, 26)),
    "FantasiaPrisonB2Root": ((38, 28, 20), (20, 14, 10)),
    "FantasiaPrisonB3Root": ((20, 34, 30), (10, 18, 16)),
    "FantasiaPrisonB4Root": ((40, 22, 22), (20, 10, 10)),
    "FantasiaPrisonB5Root": ((28, 20, 46), (14, 10, 26)),
    "FantasiaForestRoot": ((52, 92, 56), (28, 52, 34)),
    "FantasiaHouseRoot": ((46, 32, 22), (26, 18, 12)),
    "FantasiaCityRoot": ((104, 152, 204), (182, 206, 226)),
    "FantasiaArenaRoot": ((168, 140, 104), (208, 184, 144)),
    "FantasiaAmazonRoot": ((28, 66, 38), (16, 38, 22)),
    "FantasiaMinotaurCaveRoot": ((26, 22, 20), (14, 12, 10)),
    "FantasiaDragonCaveRoot": ((44, 16, 14), (20, 8, 6)),
    "FantasiaCaveRoot": ((18, 28, 48), (10, 16, 30)),
    "FantasiaDemonRealmRoot": ((56, 18, 26), (24, 8, 14)),
    "FantasiaSkeletonRealmRoot": ((32, 28, 48), (16, 14, 28)),
    "FantasiaIceForestRoot": ((142, 184, 214), (204, 224, 240)),
    "FantasiaIceCityRoot": ((136, 176, 210), (196, 218, 238)),
    "FantasiaBrutalCityRoot": ((46, 50, 58), (88, 94, 104)),
    "FantasiaBeachRoot": ((84, 174, 214), (186, 226, 236)),
    "FantasiaChinaRoot": ((176, 140, 118), (218, 194, 168)),
    "FantasiaDesertRoot": ((210, 172, 108), (234, 206, 154)),
    "FantasiaGrandPlainsRoot": ((86, 148, 86), (176, 214, 148)),
    "FantasiaCentaurVillageRoot": ((82, 134, 66), (156, 176, 108)),
    "FantasiaGardenRoot": ((92, 162, 92), (178, 218, 152)),
    "FantasiaJapanRoot": ((196, 154, 174), (232, 206, 214)),
    "FantasiaMikoShrineRoot": ((202, 158, 172), (234, 210, 210)),
    "FantasiaNinjaRoot": ((34, 54, 58), (20, 32, 36)),
    "FantasiaVanXuanRoot": ((174, 118, 136), (226, 194, 176)),
    "FantasiaReserveVaultRoot": ((22, 30, 56), (12, 18, 36)),
    "FantasiaCaveFloor2Root": ((22, 32, 54), (10, 16, 30)),
    "FantasiaSkeletonCastleRoot": ((34, 24, 44), (16, 12, 24)),
    "FantasiaAmazonPyramidRoot": ((34, 52, 34), (18, 28, 18)),
    "FantasiaPyramidInteriorRoot": ((68, 52, 30), (34, 24, 14)),
}

_img_cache = {}
_meta_cache = {}

def load_meta(path):
    if path in _meta_cache: return _meta_cache[path]
    ppu, piv = 100.0, (0.5, 0.5)
    mp = path + ".meta"
    if os.path.exists(mp):
        txt = open(mp, errors="ignore").read(3500)
        rp = re.search(r"spritePixelsToUnits:\s*([\d.]+)", txt)
        rv = re.search(r"spritePivot:\s*\{x:\s*([\d.]+),\s*y:\s*([\d.]+)\}", txt)
        if rp: ppu = float(rp.group(1))
        if rv: piv = (float(rv.group(1)), float(rv.group(2)))
    _meta_cache[path] = (ppu, piv)
    return ppu, piv

def load_img(path):
    if not path or not os.path.exists(path): return None
    if path in _img_cache: return _img_cache[path]
    im = Image.open(path).convert("RGBA")
    _img_cache[path] = im
    return im

def load_sp(path, piv_override=None, ppu_override=None):
    im = load_img(path)
    if im is None: return None
    ppu, piv = load_meta(path)
    if piv_override is not None: piv = piv_override
    if ppu_override is not None: ppu = ppu_override
    return (im, ppu, piv)

def make_bg(w, h, key):
    top, bot = BG_COLORS.get(key, ((40, 44, 54), (20, 22, 28)))
    im = Image.new("RGBA", (w, h), (*top, 255))
    dr = ImageDraw.Draw(im)
    for y in range(h):
        t = y / max(1, h - 1)
        col = (int(top[0]+(bot[0]-top[0])*t), int(top[1]+(bot[1]-top[1])*t), int(top[2]+(bot[2]-top[2])*t), 255)
        dr.line((0, y, w, y), fill=col)
    return im

def render_items(items, out_key, out_size=(320, 180), pad=0.05):
    """items: list of (sortingOrder, lx, ly, scale, flipX, tint_rgba, (pil_im, ppu, (px,py)))."""
    if not items: return False
    # Compute exact world bounds
    min_x = min_y = 1e9
    max_x = max_y = -1e9
    for _, lx, ly, sc, _, _, sp in items:
        im, ppu, (pvx, pvy) = sp
        ww = im.width / ppu * sc
        wh = im.height / ppu * sc
        x0 = lx - ww * pvx
        x1 = x0 + ww
        y0 = ly - wh * pvy
        y1 = y0 + wh
        if x0 < min_x: min_x = x0
        if x1 > max_x: max_x = x1
        if y0 < min_y: min_y = y0
        if y1 > max_y: max_y = y1

    span_x = max(1.0, max_x - min_x)
    span_y = max(1.0, max_y - min_y)
    # 2x supersampling for crisp edges
    RW, RH = out_size[0] * 2, out_size[1] * 2
    ppm = min((RW * (1 - pad * 2)) / span_x, (RH * (1 - pad * 2)) / span_y)
    cx_w = (min_x + max_x) * 0.5
    cy_w = (min_y + max_y) * 0.5
    ox, oy = RW * 0.5, RH * 0.5

    canvas = make_bg(RW, RH, out_key)
    items.sort(key=lambda t: t[0])

    scaled_cache = {}
    for _, lx, ly, sc, fx, tint, sp in items:
        im, ppu, (pvx, pvy) = sp
        iw = max(1, int(round(im.width * (ppm / ppu) * sc)))
        ih = max(1, int(round(im.height * (ppm / ppu) * sc)))
        t_key = (id(im), iw, ih, fx, tint)
        rim = scaled_cache.get(t_key)
        if rim is None:
            rim = im.resize((iw, ih), Image.BILINEAR)
            if fx: rim = rim.transpose(Image.FLIP_LEFT_RIGHT)
            if tint is not None and tint != (255, 255, 255, 255):
                r_m, g_m, b_m, a_m = tint
                rr, gg, bb, aa = rim.split()
                rr = rr.point(lambda v: (v * r_m) // 255)
                gg = gg.point(lambda v: (v * g_m) // 255)
                bb = bb.point(lambda v: (v * b_m) // 255)
                if a_m < 255: aa = aa.point(lambda v: (v * a_m) // 255)
                rim = Image.merge("RGBA", (rr, gg, bb, aa))
            if len(scaled_cache) < 2500:
                scaled_cache[t_key] = rim
        px = int(round(ox + (lx - cx_w) * ppm - iw * pvx))
        py = int(round(oy - (ly - cy_w) * ppm - ih * (1.0 - pvy)))
        if px + iw <= 0 or py + ih <= 0 or px >= RW or py >= RH:
            continue
        canvas.alpha_composite(rim, (px, py))

    out = canvas.resize(out_size, Image.LANCZOS)
    dr = ImageDraw.Draw(out)
    dr.rectangle((0, 0, out_size[0] - 1, out_size[1] - 1), outline=(226, 184, 87, 175), width=1)
    out.convert("RGB").save(os.path.join(OUT_DIR, out_key + ".png"), "PNG", optimize=True)
    return True

def g2l(gx, gy, w, h, sx=0.94, sy=0.47):
    cx, cy = gx - w * 0.5, gy - h * 0.5
    return (cx - cy) * (sx * 0.5), -(cx + cy) * (sy * 0.5)

# ---------------------------------------------------------
# 1. Parse SampleScene.unity once!
# ---------------------------------------------------------
print("Parsing SampleScene.unity...")
guid_to_path = {}
for m in glob.glob("Assets/**/*.meta", recursive=True):
    mt = re.search(r"guid:\s*([0-9a-f]{32})", open(m, errors="ignore").read(400))
    if mt: guid_to_path[mt.group(1)] = m[:-5]

raw = open("Assets/Scenes/SampleScene.unity", errors="ignore").read()
docs = re.split(r"\n--- !u!", raw)
go_name, tr_go, tr_parent, tr_pos, tr_sc, sr_data = {}, {}, {}, {}, {}, {}
for d in docs[1:]:
    nl = d.find("\n"); hdr = d[:nl]; body = d[nl+1:]
    mt = re.match(r"(\d+) &(\d+)", hdr)
    if not mt: continue
    c, fid = mt.group(1), mt.group(2)
    if c == "1":
        mn = re.search(r"m_Name:\s*(.*)", body)
        ma = re.search(r"m_IsActive:\s*(\d)", body)
        go_name[fid] = (mn.group(1).strip() if mn else "", ma.group(1) if ma else "1")
    elif c == "4":
        mg = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)\}", body)
        mp = re.search(r"m_Father:\s*\{fileID:\s*(\d+)\}", body)
        mpos = re.search(r"m_LocalPosition:\s*\{x:\s*([-\d.eE+]+),\s*y:\s*([-\d.eE+]+)", body)
        msc = re.search(r"m_LocalScale:\s*\{x:\s*([-\d.eE+]+),\s*y:\s*([-\d.eE+]+)", body)
        if mg:
            tr_go[fid] = mg.group(1)
            tr_parent[fid] = mp.group(1) if mp else "0"
            if mpos: tr_pos[fid] = (float(mpos.group(1)), float(mpos.group(2)))
            if msc: tr_sc[fid] = (float(msc.group(1)), float(msc.group(2)))
    elif c == "212":
        mg = re.search(r"m_GameObject:\s*\{fileID:\s*(\d+)\}", body)
        ms = re.search(r"m_Sprite:\s*\{fileID:\s*-?\d+(?:,\s*guid:\s*([0-9a-f]+))?", body)
        mo = re.search(r"m_SortingOrder:\s*(-?\d+)", body)
        mf = re.search(r"m_FlipX:\s*(\d)", body)
        mc = re.search(r"m_Color:\s*\{r:\s*([\d.]+),\s*g:\s*([\d.]+),\s*b:\s*([\d.]+),\s*a:\s*([\d.]+)", body)
        me = re.search(r"m_Enabled:\s*(\d)", body)
        if mg:
            sr_data[mg.group(1)] = (
                guid_to_path.get(ms.group(1)) if (ms and ms.group(1)) else None,
                int(mo.group(1)) if mo else 0,
                mf.group(1) == "1" if mf else False,
                (int(float(mc.group(1))*255), int(float(mc.group(2))*255), int(float(mc.group(3))*255), int(float(mc.group(4))*255)) if mc else (255,255,255,255),
                me.group(1) == "1" if me else True,
            )

go_to_tr = {v: k for k, v in tr_go.items()}

def get_world_pos_scale(tr_id):
    # Relative to zone root (stop before parent=='0')
    px, py = 0.0, 0.0
    sx, sy = 1.0, 1.0
    cur = tr_id
    chain = []
    while cur in tr_parent and tr_parent[cur] != "0":
        chain.append(cur)
        cur = tr_parent[cur]
    for node in reversed(chain):
        nx, ny = tr_pos.get(node, (0.0, 0.0))
        nsx, nsy = tr_sc.get(node, (1.0, 1.0))
        px += nx * sx
        py += ny * sy
        sx *= nsx
        sy *= nsy
    return px, py, sx, sy, go_name.get(tr_go.get(cur, ""), ("?", "1"))[0]

# Collect items per scene root
scene_items = defaultdict(list)
for gid, (spath, ordv, fx, tint, en) in sr_data.items():
    if not en or not spath or not os.path.exists(spath): continue
    if tint[3] < 20: continue
    tr = go_to_tr.get(gid)
    if not tr: continue
    nm, act = go_name.get(gid, ("", "1"))
    if act == "0": continue
    # Skip NPC / monster / player character sprites in overview maps for clean architecture clarity
    if any(s in spath for s in ["Sheet", "Walk", "Attack"]) or nm in ("Player",):
        continue
    lx, ly, sx, sy, rn = get_world_pos_scale(tr)
    sp = load_sp(spath)
    if sp is None: continue
    if sx < 0: fx = not fx; sx = -sx
    # Inject enlarged tree scales for city maps!
    if rn in ("StreetRoot", "NeighborhoodRoot", "GymStreetRoot", "ParkRoot", "EastStreetRoot", "RooftopRoot"):
        is_rt = rn == "RooftopRoot"
        if nm.startswith("ParkTree") or nm.startswith("Tree_"):
            if sx < 1.20: sx = max(1.28, min(1.44, sx * 1.46))
        elif nm.startswith("TallTree"):
            mt = 1.12 if is_rt else 1.06
            if sx < mt: sx = max(mt, min(1.22 if is_rt else 1.18, sx * 1.32))
        elif nm.startswith("Boug_"):
            mb = 1.04 if is_rt else 0.90
            if sx < mb: sx = max(mb, min(1.12 if is_rt else 1.02, sx * 1.28))
        elif nm.startswith("Citrus_"):
            mc = 1.04 if is_rt else 0.86
            if sx < mc: sx = max(mc, min(1.12 if is_rt else 0.98, sx * 1.28))
    # Skip legacy 1.0x street facades so we inject the doubled 2.0x row!
    if rn in ("StreetRoot", "NeighborhoodRoot", "GymStreetRoot", "EastStreetRoot") and nm.startswith("Facade_"):
        continue
    # Skip legacy BikeShop/Gym/Hospital/CompanyOffice raw walls? Keep them if already aligned; update BikeShop shutter & Gym/Hospital/Office walls cleanly
    scene_items[rn].append((ordv, lx, ly, sx, fx, tint, sp))

# Inject doubled 2.0x city facades, +108 extra greenery, and 15 parallel parked cars!
CITY_DIMS = {"StreetRoot": (30, 14), "NeighborhoodRoot": (30, 15), "GymStreetRoot": (30, 14), "ParkRoot": (34, 20), "EastStreetRoot": (30, 14)}
CT = "Assets/Sprites/CityStreetTiles/"
FACADES = {
    "StreetRoot": (["city_bldg_cafe_sw","city_bldg_apt_sw","city_bldg_cafe_sw","city_bldg_lobby_sw","city_bldg_bikeshop_sw","city_bldg_apt_sw","city_bldg_cafe_sw","city_bldg_apt_sw"], 0.5),
    "NeighborhoodRoot": (["city_bldg_apt_sw","city_bldg_cafe_sw","city_bldg_gold_sw","city_bldg_apt_sw","city_bldg_cafe_sw","city_bldg_store_sw","city_bldg_cafe_sw","city_bldg_apt_sw","city_bldg_cafe_sw"], -1.5),
    "GymStreetRoot": (["city_bldg_apt_sw","city_bldg_cafe_sw","city_bldg_apt_sw","city_bldg_gym_sw","city_bldg_hospital_sw","city_bldg_cafe_sw","city_bldg_apt_sw","city_bldg_cafe_sw"], 0.5),
    "EastStreetRoot": (["city_bldg_cafe_sw","city_bldg_office_sw","city_bldg_apt_sw","city_bldg_office_sw","city_bldg_nightclub_sw","city_bldg_office_sw","city_bldg_cafe_sw","city_bldg_office_sw"], 0.5),
}
for rn, (bnames, start_gx) in FACADES.items():
    w, h = CITY_DIMS[rn]
    for i, bn in enumerate(bnames):
        sp = load_sp(CT + bn + ".png")
        if sp:
            lx, ly = g2l(start_gx + i * 4.0, -0.4, w, h, 1.26, 0.63)
            scene_items[rn].append((-round(ly * 100) - 24, lx, ly, 2.0, False, (255,255,255,255), sp))

# Extra greenery from ModularCityMap25D.cs
mc_txt = open("Assets/Scripts/ModularCityMap25D.cs").read()
PROP_MAP = {
    "propCityTree": CT + "city_tree.png", "propBush": CT + "park_bush.png",
    "propFlowerBed": CT + "city_flower_bed.png", "propTallTree": CT + "roof_tall_tree.png",
    "propCitrusPot": CT + "roof_citrus_pot.png", "propBougainvillea": CT + "roof_bougainvillea.png",
}
cur_case = None
for line in mc_txt.splitlines():
    mm = re.search(r"case MapPreset\.(\w+):", line)
    if mm: cur_case = mm.group(1) + "Root"
    if "AddIfMissing(" in line and cur_case in CITY_DIMS:
        am = re.search(r'AddIfMissing\("([^"]+)",\s*(\w+),\s*([-\d.]+)f?,\s*([-\d.]+)f?,\s*([-\d.]+)f?,\s*(true|false)\)', line)
        if am and am.group(2) in PROP_MAP:
            nm, sk, gx, gy, sc, fx = am.group(1), am.group(2), float(am.group(3)), float(am.group(4)), float(am.group(5)), am.group(6)=="true"
            if nm.startswith("ParkTree") or nm.startswith("Tree_"): sc = max(1.28, min(1.44, sc * 1.46))
            elif nm.startswith("TallTree"): sc = max(1.06, min(1.18, sc * 1.32))
            elif nm.startswith("Boug_"): sc = max(0.90, min(1.02, sc * 1.28))
            elif nm.startswith("Citrus_"): sc = max(0.86, min(0.98, sc * 1.28))
            w, h = CITY_DIMS[cur_case]
            lx, ly = g2l(gx, gy, w, h, 1.26, 0.63)
            sp = load_sp(PROP_MAP[sk])
            if sp: scene_items[cur_case].append((-round(ly * 100), lx, ly, sc, fx, (255,255,255,255), sp))

# Parked cars
CARS = {
    "StreetRoot": [("black", 6.75, 5.05), ("white", 19.00, 5.05)],
    "NeighborhoodRoot": [("blue", 3.25, 6.05), ("white", 18.75, 6.05)],
    "GymStreetRoot": [("orange", 12.50, 5.05), ("blue", 16.25, 5.05)],
    "ParkRoot": [("white", 11.50, 13.10), ("blue", 21.50, 13.10), ("orange", 30.00, 13.10)],
    "EastStreetRoot": [("orange", 8.00, 5.05), ("white", 13.00, 5.05), ("blue", 19.25, 5.05)],
}
for rn, lst in CARS.items():
    w, h = CITY_DIMS[rn]
    for col, gx, gy in lst:
        sp = load_sp(f"Assets/Resources/Vehicles/car_{col}_se.png", piv_override=(0.5, 0.25), ppu_override=100.0)
        if sp:
            lx, ly = g2l(gx, gy, w, h, 1.26, 0.63)
            scene_items[rn].append((-round(ly * 100), lx, ly, 0.72, False, (255,255,255,255), sp))

# Render all 21 Scene-baked maps (except FantasiaReserveVaultRoot if it has few tiles)
done = 0
SCENE_ROOTS = [
    "BikeShopInteriorRoot","CompanyOfficeRoot","EastStreetRoot","FantasiaAmazonRoot",
    "FantasiaArenaBasementRoot","FantasiaArenaKeepRoot","FantasiaCastleInteriorRoot",
    "FantasiaMinotaurCaveRoot","GoldShopRoot","GroceryStoreRoot","GymInteriorRoot",
    "GymStreetRoot","HallwayRoot","HospitalInteriorRoot","HouseRoot","NeighborhoodRoot",
    "NightclubInteriorRoot","ParkRoot","RooftopRoot","StreetRoot",
]
for rn in SCENE_ROOTS:
    print(f"  Rendering scene map {rn} ({len(scene_items[rn])} sprites)...")
    if render_items(scene_items[rn], rn, (320, 180)): done += 1

# ---------------------------------------------------------
# 2. All 6 Prison Floors (fixed border + sealed bars!)
# ---------------------------------------------------------
PR = "Assets/Resources/FantasiaPrison/"
p_fs = load_sp(PR + "prison_floor_stone.png", (0.5, 0.6), 100.0)
p_fc = load_sp(PR + "prison_floor_cell.png", (0.5, 0.6), 100.0)
p_fb = load_sp(PR + "prison_floor_border.png", (0.5, 0.6), 100.0)
p_wse = load_sp(PR + "prison_wall_se.png", (0.5, 0.1816), 100.0)
p_wsw = load_sp(PR + "prison_wall_sw.png", (0.5, 0.1816), 100.0)
p_wgse = load_sp(PR + "prison_wall_grate_se.png", (0.5, 0.1816), 100.0)
p_wgsw = load_sp(PR + "prison_wall_grate_sw.png", (0.5, 0.1816), 100.0)
p_dse = load_sp(PR + "prison_door_se.png", (0.5, 0.1809), 100.0)
p_bse = load_sp(PR + "prison_bars_se.png", (0.5, 0.16), 100.0)
p_bsw = load_sp(PR + "prison_bars_sw.png", (0.5, 0.16), 100.0)
p_cot = load_sp(PR + "prison_cot.png", (0.5, 0.22), 100.0)
p_desk = load_sp(PR + "prison_desk.png", (0.5, 0.22), 100.0)
p_torch = load_sp(PR + "prison_torch.png", (0.5, 0.08), 100.0)
p_st_u = load_sp(PR + "prison_stairs_up.png", (0.5, 0.24), 100.0)
p_st_d = load_sp(PR + "prison_stairs_down.png", (0.5, 0.44), 100.0)
PR_TINTS = [
    (255,255,255,255), (230,240,255,255), (250,224,199,255),
    (204,235,219,255), (245,199,194,255), (209,189,250,255),
]
for fi in range(6):
    key = "FantasiaPrisonRoot" if fi == 0 else f"FantasiaPrisonB{fi}Root"
    w, h = (30, 20) if fi <= 2 else ((32, 22) if fi <= 4 else (36, 24))
    tint = PR_TINTS[fi]
    it = []
    def is_cell(gx, gy):
        if fi == 0: return (5<=gx<=21 and 0<=gy<=4) or (24<=gx<=29 and 5<=gy<=16)
        if fi == 1: return (6<=gx<=21 and gy<=4) or (gx>=24 and 6<=gy<=14)
        if fi == 2: return 7<=gx<=22 and gy<=4
        if fi == 3: return (6<=gx<=23 and gy<=4) or (6<=gx<=21 and gy>=16)
        if fi == 4: return (5<=gx<=11 and gy<=4) or (18<=gx<=24 and gy<=4) or (5<=gx<=11 and gy>=16) or (18<=gx<=24 and gy>=16)
        return gx>=28 and 6<=gy<=17
    for s in range(w+h-1):
        for gx in range(max(0, s-(h-1)), min(w-1, s)+1):
            gy = s - gx
            lx, ly = g2l(gx, gy, w, h, 1.26, 0.63)
            sp = p_fc if is_cell(gx, gy) else (p_fb if (gx==0 or gy==0 or gx==w-1 or gy==h-1) else p_fs)
            it.append((-20000+s*2, lx, ly, 1.0, False, tint, sp))
    for gy in range(0, h, 2):
        lx, ly = g2l(-0.5, gy+0.5, w, h, 1.26, 0.63)
        sp = p_dse if (fi==0 and gy==10) else (p_wgse if gy in (2,6,14,18,h-4) else p_wse)
        it.append((-round(ly*100)-24, lx, ly, 1.0, False, tint, sp))
    for gx in range(0, w, 2):
        lx, ly = g2l(gx+0.5, -0.5, w, h, 1.26, 0.63)
        sp = p_wgsw if (gx%6==4 if fi>0 else gx in (6,12,18,24,28)) else p_wsw
        it.append((-round(ly*100)-24, lx, ly, 1.0, False, tint, sp))
    def pb(se, gx, gy):
        lx, ly = g2l(gx, gy, w, h, 1.26, 0.63)
        it.append((-round(ly*100), lx, ly, 1.0, False, tint, p_bse if se else p_bsw))
    def pp(sp, gx, gy, sc=0.94):
        lx, ly = g2l(gx, gy, w, h, 1.26, 0.63)
        it.append((-round(ly*100), lx, ly, sc, False, (255,255,255,255), sp))
    if fi == 0:
        for gx in (5.5,7.5,14.5,16.5,18.5,20.5): pb(False, gx, 4.5)
        for gx in (4.5,8.5,13.5,17.5,21.5):
            for gy in (0.5,2.5,3.5): pb(True, gx, gy)
        for gy in (5.5,7.5,9.5,11.5,13.5,15.5): pb(True, 23.5, gy)
        for gy in (4.5,8.5,12.5,16.5):
            for gx in (24.5,26.5,28.5): pb(False, gx, gy)
        for gx,gy in [(6.6,1.5),(11.0,1.5),(15.6,1.5),(19.6,1.5),(27.0,6.5),(27.0,10.5),(27.0,14.5)]: pp(p_cot, gx, gy)
        pp(p_desk, 8.5, 10.5, 1.02); pp(p_desk, 18.5, 10.5, 0.98)
        for gx,gy in [(3.0,8.2),(3.0,12.8),(9.0,6.5),(14.5,6.5),(20.5,6.5),(11.5,16.6),(17.5,16.6),(21.5,12.5)]: pp(p_torch, gx, gy, 0.82)
    elif fi == 1:
        for gx in (6.5,8.5,9.5,17.5,19.5,20.5): pb(False, gx, 4.5)
        for gx in (5.5,10.5,16.5,21.5):
            for gy in (0.5,2.5,3.5): pb(True, gx, gy)
        for gy in (6.5,8.5,10.5,12.5,13.5): pb(True, 23.5, gy)
        for gy in (5.5,9.5,14.5):
            for gx in (24.5,26.5,28.5): pb(False, gx, gy)
        for gx,gy in [(8.0,1.5),(13.5,1.5),(19.0,1.5),(27.0,7.5),(27.0,12.0)]: pp(p_cot, gx, gy)
        pp(p_desk, 8.5, 12.2, 0.98)
        for gx,gy in [(6.5,6.8),(15.0,6.8),(21.5,6.8),(11.8,16.6),(18.2,16.6),(21.5,13.5)]: pp(p_torch, gx, gy, 0.82)
    elif fi == 2:
        for gx in (7.5,9.5,11.5,13.5,15.5,17.5,19.5,21.5): pb(False, gx, 4.5)
        for gx in (6.5,11.5,16.5,22.5):
            for gy in (0.5,2.5,3.5): pb(True, gx, gy)
        for gx,gy in [(9.0,1.5),(14.0,1.5),(19.5,1.5)]: pp(p_cot, gx, gy)
        pp(p_desk, 9.5, 10.5, 1.0); pp(p_desk, 20.5, 10.5, 1.0)
        for gx,gy in [(7.5,7.2),(22.5,7.2),(7.5,14.5),(22.5,14.5),(15.0,7.2),(11.8,16.6),(18.2,16.6)]: pp(p_torch, gx, gy, 0.82)
    elif fi == 3:
        for gx in (6.5,8.5,10.5,18.5,20.5,22.5): pb(False, gx, 4.5)
        for gx in (5.5,11.5,17.5,23.5):
            for gy in (0.5,2.5,3.5): pb(True, gx, gy)
        for gx in (6.5,8.5,10.5,12.5,14.5,16.5,18.5,20.5): pb(False, gx, 15.5)
        for gx in (5.5,11.0,16.5,21.5):
            for gy in (16.5,18.5,20.5): pb(True, gx, gy)
        for gx,gy in [(8.5,1.5),(14.5,1.5),(20.5,1.5),(8.2,18.5),(13.8,18.5),(19.0,18.5)]: pp(p_cot, gx, gy)
        pp(p_desk, 27.5, 9.5, 0.98)
        for gx,gy in [(7.0,7.5),(13.5,7.5),(20.0,7.5),(25.0,7.5),(7.0,13.5),(13.5,13.5),(20.0,13.5),(25.0,13.5)]: pp(p_torch, gx, gy, 0.82)
    elif fi == 4:
        for gx in (5.5,7.5,9.5,10.5,18.5,20.5,22.5,23.5): pb(False, gx, 4.5); pb(False, gx, 15.5)
        for gx in (4.5,11.5,17.5,24.5):
            for gy in (0.5,2.5,3.5,16.5,18.5,20.5): pb(True, gx, gy)
        for gx,gy in [(8.0,1.8),(21.0,1.8),(8.0,18.5),(21.0,18.5)]: pp(p_cot, gx, gy)
        pp(p_desk, 15.0, 10.5, 1.04)
        for gx,gy in [(12.2,7.5),(17.8,7.5),(12.2,13.5),(17.8,13.5),(27.8,7.0),(27.8,13.2)]: pp(p_torch, gx, gy, 0.82)
    else:
        for gy in (6.5,8.5,10.5,12.5,14.5,16.5): pb(True, 27.5, gy)
        for gx in (28.5,30.5,32.5,34.5): pb(False, gx, 5.5); pb(False, gx, 17.5)
        pp(p_cot, 32.0, 11.5, 1.0); pp(p_desk, 24.8, 11.5, 1.06)
        for gx,gy in [(7.0,7.2),(7.0,15.8),(12.0,7.2),(12.0,15.8),(17.0,7.2),(17.0,15.8),(22.0,7.2),(22.0,15.8),(26.0,7.2),(26.0,15.8)]: pp(p_torch, gx, gy, 0.82)
    if fi > 0:
        ugy = 9.5 if fi <= 2 else (10.5 if fi <= 4 else 11.5)
        lx, ly = g2l(2.8, ugy, w, h, 1.26, 0.63)
        it.append((-round(ly*100), lx, ly, 1.60, False, (255,255,255,255), p_st_u))
    if fi < 5:
        dgx = 14.5 if fi == 0 else (15.0 if fi <= 2 else (28.2 if fi == 4 else 28.0))
        dgy = 16.6 if fi <= 2 else 18.2
        lx, ly = g2l(dgx, dgy, w, h, 1.26, 0.63)
        it.append((-15000, lx, ly, 1.65, False, (255,255,255,255), p_st_d))
    if render_items(it, key, (320, 180)): done += 1

# ---------------------------------------------------------
# 3. Helper for procedural isometric maps
# ---------------------------------------------------------
def proc_grid(w, h, tile_fn, props_list, out_key, out_size=(320, 180), step=1, tile_scale=1.0, sx=0.94, sy=0.47):
    it = []
    for s in range(0, w+h-1, step):
        for gx in range(max(0, s-(h-1)), min(w-1, s)+1, step):
            gy = s - gx
            if gy < 0 or gy >= h: continue
            sp = tile_fn(gx, gy)
            if sp:
                lx, ly = g2l(gx, gy, w, h, sx, sy)
                it.append((-20000 + (gx+gy)*2, lx, ly, tile_scale, False, (255,255,255,255), sp))
    for sp, gx, gy, sc, fx in props_list:
        if sp:
            lx, ly = g2l(gx, gy, w, h, sx, sy)
            it.append((-round(ly*100), lx, ly, sc, fx, (255,255,255,255), sp))
    return render_items(it, out_key, out_size)

# 3A. Garden (36x36 — REAL upgraded sprites & organic randomized woodland!)
GP = "Assets/Resources/FantasiaGarden/"
g0, g1, gp, gw = load_sp(GP+"garden_grass_00.png"), load_sp(GP+"garden_grass_01.png"), load_sp(GP+"garden_path_00.png"), load_sp(GP+"garden_water_00.png")
sdry = load_sp(GP+"garden_soil_dry.png")
g_oak, g_app, g_emp = load_sp(GP+"garden_tree_oak.png",(0.5,0.11)), load_sp(GP+"garden_tree_apple.png",(0.5,0.12)), load_sp(GP+"garden_tree_empty.png",(0.5,0.12))
g_bf, g_be = load_sp(GP+"garden_bush_berry.png",(0.5,0.16)), load_sp(GP+"garden_bush_empty.png",(0.5,0.16))
g_shed, g_well, g_fence, g_bench = load_sp(GP+"garden_shed.png",(0.5,0.14)), load_sp(GP+"garden_well.png",(0.5,0.18)), load_sp(GP+"garden_fence.png",(0.5,0.18)), load_sp(GP+"garden_bench.png",(0.5,0.2))
g_crops = [load_sp(GP+"garden_crop_carrot.png"), load_sp(GP+"garden_crop_strawberry.png"), load_sp(GP+"garden_crop_wheat.png"), load_sp(GP+"garden_crop_herb.png")]
rng = random.Random(20261229)
g_props = []
for ry in range(4):
    for rx in range(4):
        gx, gy = 10+rx*2, 21+ry*2
        g_props.append((sdry, gx, gy, 1.18, False))
        g_props.append((g_crops[(rx+ry)%4], gx, gy-0.1, 0.9, False))
g_props += [(g_shed,26,11,1.05,False),(g_well,11.5,14,0.9,False),(g_bench,20.5,16,0.78,False),(g_bench,14.5,16,0.78,False),
            (g_bf,8,16,0.92,False),(g_bf,29,17,0.92,False),(g_bf,21,29,0.92,False),
            (g_app,7,25,1.32,False),(g_app,30.2,26.2,1.36,False),(g_app,28.4,14.8,1.24,False)]
for gx in range(6, 31, 3):
    g_props += [(g_fence, gx, 6.2, 0.85, False), (g_fence, gx, 31.2, 0.85, False)]
placed = []
for _ in range(420):
    if len(placed) >= 72: break
    side = rng.randrange(4)
    if side == 0: tx, ty = rng.uniform(1.6, 32.4), rng.uniform(1.6, 6.6)
    elif side == 1: tx, ty = rng.uniform(1.6, 32.4), rng.uniform(29.8, 34.3)
    elif side == 2: tx, ty = rng.uniform(1.6, 6.4), rng.uniform(4.0, 32.0)
    else: tx, ty = rng.uniform(29.8, 34.3), rng.uniform(4.0, 32.0)
    if math.hypot(tx-26,ty-11)<5 or math.hypot(tx-18,ty-11.8)<4.5: continue
    if any(math.hypot(tx-px,ty-py)<2.35 for px,py in placed): continue
    placed.append((tx,ty))
    g_props.append((g_oak if rng.randrange(2)==0 else g_emp, tx, ty, rng.uniform(1.16,1.56), rng.randrange(2)==0))
for bx,by in [(6.6,8.4),(14,7.6),(21.6,7.8),(29.8,9),(6.9,20.5),(30.4,21.8),(12.2,30.2),(25.2,30.1)]:
    g_props.append((g_be, bx, by, 0.9, rng.randrange(2)==0))
def g_tile(gx, gy):
    if 23<=gx<=29 and 21<=gy<=26: return gw
    if (15<=gx<=21 and 11<=gy<=19) or (abs(gx-18)<=1 and 11<=gy<=30) or (abs(gy-18)<=1 and 8<=gx<=28) or (21<=gx<=26 and 12<=gy<=15): return gp
    return g1 if ((gx*13+gy*7)%100<38) else g0
if proc_grid(36, 36, g_tile, g_props, "FantasiaGardenRoot", (320, 180)): done += 1

# 3B. Centaur Village (64x64 — REAL redesigned pixel-art v2 sprites & layout!)
CP = "Assets/Resources/FantasiaCentaur/"
c_g0 = load_sp(CP+"centaur_grass_00.png",(0.5,0.5),100)
c_g1 = load_sp(CP+"centaur_grass_01.png",(0.5,0.5),100)
c_g2 = load_sp(CP+"centaur_grass_02.png",(0.5,0.5),100)
c_pt = load_sp(CP+"centaur_path_00.png",(0.5,0.5),100)
c_pz = load_sp(CP+"centaur_plaza_00.png",(0.5,0.5),100)
c_bk = load_sp(CP+"centaur_bank_00.png",(0.5,0.5),100)
c_wt = load_sp(CP+"centaur_water_00.png",(0.5,0.5),100)
c_gt = load_sp(CP+"centaur_gate_ne.png",(0.5,0.14),102)
c_yt0 = load_sp(CP+"centaur_yurt_00.png",(0.5,0.17),100)
c_yt1 = load_sp(CP+"centaur_yurt_01.png",(0.5,0.17),100)
c_ch = load_sp(CP+"centaur_chief_hall.png",(0.5,0.17),100)
c_tm = load_sp(CP+"centaur_totem_00.png",(0.5,0.08),100)
c_cf = load_sp(CP+"centaur_campfire_00.png",(0.5,0.24),92)
c_tr = load_sp(CP+"centaur_trough_00.png",(0.5,0.22),102)
c_pl = load_sp(CP+"centaur_palisade_00.png",(0.5,0.28),104)
c_br = load_sp(CP+"centaur_brazier_00.png",(0.5,0.10),104)
c_st = load_sp(CP+"centaur_stall_00.png",(0.5,0.16),100)
c_hy = load_sp(CP+"centaur_haystack_00.png",(0.5,0.15),108)
c_dm = load_sp(CP+"centaur_dummy_00.png",(0.5,0.12),105)
c_ac = load_sp(CP+"centaur_tree_acacia.png",(0.5,0.10),100)
c_ok = load_sp(CP+"centaur_tree_oak.png",(0.5,0.11),100)
c_props = [(c_gt,32,6,1.08,False),(c_cf,32,30,1.08,False),(c_tm,26.6,28.0,0.96,False),(c_tm,37.4,28.0,0.96,False),
           (c_ch,18.2,19.2,1.10,False),(c_st,40.2,24.4,0.94,False),(c_st,44.8,31.8,0.94,False)]
for x in (19.6,22.0,24.4,26.8,29.0,35.0,37.2,39.6,42.0,44.4): c_props.append((c_pl, x, 6, 1.02, False))
c_yurts = [(46.2,17.2),(50.2,30.2),(15.8,36.2),(35.8,50.2),(47.2,44.5)]
for idx_y, (x,y) in enumerate(c_yurts): c_props.append((c_yt1 if idx_y%2==1 else c_yt0, x, y, 0.98, False))
for x,y in [(43.2,20.4),(19.2,39.4),(43.8,47.4),(23.2,47.2)]: c_props.append((c_tr, x, y, 0.88, False))
for x,y in [(29.2,9.2),(34.8,9.2),(26.5,33.8),(37.5,33.8),(29.2,23.5),(34.8,23.5),(18.5,24.0),(24.0,19.5)]: c_props.append((c_br, x, y, 0.88, False))
for x,y in [(14.5,23.0),(49.5,22.0),(49.8,36.2),(39.8,49.5),(26.5,46.8)]: c_props.append((c_hy, x, y, 0.84, False))
for x,y in [(28.2,42.5),(31.2,44.8),(36.2,42.8)]: c_props.append((c_dm, x, y, 0.88, False))
for x,y in [(25.8,14.5),(42.2,13.0),(13.5,45.5),(25.5,52.8),(52.5,23.2),(52.5,38.0)]: c_props.append((c_ac, x, y, 1.02, False))
def _c_in_spring(gx, gy):
    return ((gx-17.2)/4.2)**2 + ((gy-49.5)/3.0)**2 <= 1 or ((gx-20.4)/3.0)**2 + ((gy-51.0)/2.4)**2 <= 1
def _c_in_bank(gx, gy):
    if _c_in_spring(gx, gy): return False
    return ((gx-17.2)/5.4)**2 + ((gy-49.5)/4.1)**2 <= 1 or ((gx-20.4)/4.2)**2 + ((gy-51.0)/3.5)**2 <= 1
def _c_is_road(gx, gy):
    if abs(gx-32)<=2.3 and 6<=gy<=24: return True
    if math.hypot(gx-32, gy-30) <= 8.4: return True
    if 18<=gx<=29 and 21<=gy<=29 and abs((gx-23.5)-(gy-25.0)*1.15)<=3.0: return True
    if math.hypot(gx-21.5, gy-23.5) <= 4.4: return True
    if 37<=gx<=48 and abs(gy-29.2)<=2.6: return True
    if math.hypot(gx-41.5, gy-28.0) <= 4.8: return True
    if 37<=gx<=45 and 19<=gy<=25 and abs((gx-41)+(gy-22))<=2.4: return True
    if ((gx-32.5)/6.2)**2 + ((gy-41.0)/5.0)**2 <= 1: return True
    if 19<=gx<=27 and abs(gy-(33.5+(27-gx)*0.55))<=1.8: return True
    if 17<=gx<=23 and 38<=gy<=46 and abs(gx-20.5)<=1.8: return True
    return False
rng = random.Random(20261299)
c_trees = [c_ac, c_ok]
for gx in range(2, 62, 3):
    for gy in range(2, 62, 3):
        outer = (gx<=7 or gx>=56 or gy<=6 or gy>=57)
        inner = (gx<=13 and gy<=14) or (gx>=50 and gy<=14) or (gx<=12 and 26<=gy<=44) or (gx>=52 and gy>=37) or (gx<=13 and gy>=51)
        if not (outer or inner): continue
        if 18<=gx<=46 and gy<=10: continue
        if _c_in_spring(gx, gy) or _c_in_bank(gx, gy) or _c_is_road(gx, gy): continue
        if math.hypot(gx-18.2, gy-19.2) < 7.8: continue
        if any(math.hypot(gx-yx, gy-yy) < 6.0 for yx, yy in c_yurts): continue
        if inner and not outer and rng.randrange(100) < 42: continue
        tsp = c_trees[rng.randrange(len(c_trees))]
        c_props.append((tsp, gx+rng.uniform(-0.4,0.4), gy+rng.uniform(-0.4,0.4), rng.uniform(0.96,1.22), rng.randrange(2)==0))
def c_tile(gx, gy):
    if _c_in_spring(gx, gy): return c_wt
    if _c_in_bank(gx, gy): return c_bk
    if math.hypot(gx-32, gy-30) <= 7.0 or math.hypot(gx-21.2, gy-23.0) <= 3.0 or (abs(gx-32)<=2.2 and 5<=gy<=9): return c_pz
    if _c_is_road(gx, gy): return c_pt
    r = (gx*7+gy*11)%100
    return c_g1 if r<36 else (c_g2 if r<64 else c_g0)
if proc_grid(64, 64, c_tile, c_props, "FantasiaCentaurVillageRoot", (480, 270)): done += 1

# 3C. Helper for all remaining 19 procedural maps using their REAL tiles & landmarks!
def simple_biome(key, w, h, tile_fn, props_list, step=2):
    global done
    if proc_grid(w, h, tile_fn, props_list, key, (320, 180), step=step, tile_scale=step*1.04):
        done += 1

# ReserveVault (88x88) — real marble hall + central fountain + all 235 existing + extra_vault_manifest NPCs
RV = "Assets/Sprites/FantasiaReserveVault/"
rv_m, rv_b, rv_g, rv_j, rv_v = load_sp(RV+"vault_floor_main.png"), load_sp(RV+"vault_bay_blue.png"), load_sp(RV+"vault_bay_gold.png"), load_sp(RV+"vault_bay_jade.png"), load_sp(RV+"vault_bay_violet.png")
def rv_t(gx, gy):
    if 28<=gx<=60 and 20<=gy<=32: return rv_v
    if 20<=gx<=38 and 36<=gy<=56: return rv_b
    if 50<=gx<=68 and 36<=gy<=56: return rv_g
    if 28<=gx<=60 and 59<=gy<=68: return rv_j
    return rv_m
rv_props = [
    (load_sp("Assets/Sprites/FantasiaCity/city_fountain_00.png",(0.5,0.2)), 44, 46, 0.96, False),
]
# Draw all existing Reserve Vault NPCs (SetupReserveVaultNPCs.cs) + extra manifest NPCs (Vault_236+)
rv_seen = set()
cs_vault = "Assets/Editor/SetupReserveVaultNPCs.cs"
if os.path.exists(cs_vault):
    import re as _re
    for _line in open(cs_vault, encoding="utf-8"):
        if "new Entry {" not in _line:
            continue
        _mg = _re.search(r'goName\s*=\s*"([^"]+)"', _line)
        _mf = _re.search(r'fileName\s*=\s*"([^"]+)"', _line)
        _mv = _re.search(r'Vector2\(\s*(\d+\.?\d*)f,\s*(\d+\.?\d*)f\s*\)', _line)
        if not (_mg and _mf and _mv):
            continue
        _go, _fn = _mg.group(1), _mf.group(1)
        _gx, _gy = float(_mv.group(1)), float(_mv.group(2))
        if "isOuter88 = true" not in _line:
            _gx += 12.0; _gy += 12.0
        _p = RV + "Residents/" + _fn
        if os.path.exists(_p) and _go not in rv_seen:
            _im = Image.open(_p).convert("RGBA").crop((0, 0, 168, 189))
            rv_props.append(((_im, 120.0, (0.5, 6.0/189.0)), _gx, _gy, 0.72, False))
            rv_seen.add(_go)
_manifest_p = "Assets/Resources/FantasiaReserveVault/extra_vault_manifest.json"
if os.path.exists(_manifest_p):
    import json as _json
    for _e in _json.load(open(_manifest_p, encoding="utf-8")).get("npcs", []):
        _go = _e.get("objectName", "")
        _p = "Assets/Resources/" + _e.get("resourcePath", "") + ".png"
        if _go and os.path.exists(_p) and _go not in rv_seen:
            _im = Image.open(_p).convert("RGBA").crop((0, 0, 168, 189))
            rv_props.append(((_im, 120.0, (0.5, 6.0/189.0)), float(_e["gridX"]), float(_e["gridY"]), 0.78, False))
            rv_seen.add(_go)
if proc_grid(88, 88, rv_t, rv_props, "FantasiaReserveVaultRoot", (640, 360), step=1, tile_scale=1.03):
    done += 1

# DragonCave (56x56)
DC = "Assets/Sprites/FantasiaDragonCave/"; DR = "Assets/Sprites/FantasiaDemonRealm/"
dc_f, dc_l = load_sp(DR+"demon_floor_00.png"), load_sp(DR+"demon_lava_00.png")
dc_props = [(load_sp(DC+"dragon_cave_entrance.png",(0.5,0.14)),28,49,1.2,False)]
for x,y in [(24,42),(32,42),(24,38),(32,38),(20,20),(36,20),(22,12),(34,12)]: dc_props.append((load_sp(DR+"demon_prop_brazier.png",(0.5,0.1)),x,y,1.0,False))
for x,y in [(12,30),(44,30),(10,16),(46,16),(18,10),(38,10),(8,44),(48,44)]: dc_props.append((load_sp(DR+"demon_prop_basalt.png",(0.5,0.14)),x,y,1.15,False))
for x,y in [(16,32),(40,32),(14,18),(42,18)]: dc_props.append((load_sp(DR+"demon_prop_crystal.png",(0.5,0.16)),x,y,1.0,False))
simple_biome("FantasiaDragonCaveRoot", 56, 56, lambda gx,gy: dc_l if (gx<=3 or gy<=3 or gx>=52 or gy>=52 or (39<=gy<=41 and abs(gx-28)>3) or ((gx-11)**2/14+(gy-22)**2/14<=1) or ((gx-45)**2/14+(gy-22)**2/14<=1)) else dc_f, dc_props, step=2)

# Cave Elf City (64x64)
CV = "Assets/Sprites/FantasiaCave/"; EC = CV + "ElfCity/"
cv_0, cv_1, cv_2, cv_w = load_sp(CV+"cave_floor_00.png"), load_sp(CV+"cave_floor_01.png"), load_sp(CV+"cave_floor_02.png"), load_sp(CV+"cave_water_00.png")
def cv_t(gx, gy):
    in_l = any(math.hypot(gx-cx,gy-cy)<=4.3 for cx,cy in [(14.5,14.5),(49.5,14.5),(14.5,49.5),(49.5,49.5)])
    on_p = (24<=gx<=40 and 24<=gy<=40) or (5<=gx<=58 and 29<=gy<=35) or (29<=gx<=35 and 5<=gy<=58)
    if in_l and not on_p: return cv_w
    if on_p: return cv_2
    return cv_0 if (gx+gy)%3!=0 else cv_1
cv_props = [(load_sp(EC+"elf_cave_citadel.png",(0.5,0.12)),32,14,1.3,False),(load_sp(EC+"elf_cave_fountain.png",(0.5,0.2)),32,32,1.1,False),
            (load_sp(CV+"cave_entrance_00.png",(0.5,0.14)),6,32,1.2,False)]
for x,y in [(18,22),(46,22),(18,44),(46,44),(24,52),(40,52)]: cv_props.append((load_sp(EC+"elf_cave_house.png",(0.5,0.14)),x,y,1.0,False))
for x,y in [(8,14),(56,14),(8,52),(56,52),(22,8),(42,8),(20,38),(44,38)]: cv_props.append((load_sp(EC+"elf_cave_tree_01.png",(0.5,0.1)),x,y,1.05,False))
simple_biome("FantasiaCaveRoot", 64, 64, cv_t, cv_props, step=2)

# Demon Realm (64x64)
dm_0, dm_2, dm_l = load_sp(DR+"demon_floor_00.png"), load_sp(DR+"demon_floor_02.png"), load_sp(DR+"demon_lava_00.png")
def dm_t(gx, gy):
    in_l = any(math.hypot(gx-cx,gy-cy)<=4.4 for cx,cy in [(14.5,14.5),(49.5,14.5),(14.5,49.5),(49.5,49.5)])
    on_p = (24<=gx<=40 and 24<=gy<=40) or (5<=gx<=58 and 29<=gy<=35) or (29<=gx<=35 and 5<=gy<=58)
    if in_l and not on_p: return dm_l
    if on_p: return dm_2
    return dm_0
dm_props = [(load_sp(DR+"demon_citadel.png",(0.5,0.12)),32,14,1.3,False),(load_sp(DR+"demon_fountain.png",(0.5,0.22)),32,32,1.1,False),(load_sp(DR+"demon_portal_arch.png",(0.5,0.16)),6,32,1.2,False)]
for x,y in [(18,22),(46,22),(18,44),(46,44),(24,52),(40,52)]: dm_props.append((load_sp(DR+"demon_house.png",(0.5,0.14)),x,y,1.0,False))
for x,y in [(8,12),(56,12),(8,52),(56,52),(22,8),(42,8)]: dm_props.append((load_sp(DR+"demon_tree_01.png",(0.5,0.1)),x,y,1.05,False))
simple_biome("FantasiaDemonRealmRoot", 64, 64, dm_t, dm_props, step=2)

# Skeleton Realm (88x88)
SK = "Assets/Sprites/FantasiaSkeleton/"
sk_0, sk_1, sk_p, sk_w = load_sp(SK+"skeleton_ground_00.png"), load_sp(SK+"skeleton_ground_01.png"), load_sp(SK+"skeleton_path_00.png"), load_sp(SK+"skeleton_water_00.png")
def sk_t(gx, gy):
    sr = 61<=gy<=64; nr = 26<=gy<=29
    if (sr and abs(gx-44)>3) or (nr and abs(gx-22)>2 and abs(gx-44)>3 and abs(gx-66)>2): return sk_w
    if (abs(gx-44)<=3 and 14<=gy<=81) or (abs(gy-47)<=2 and 10<=gx<=78): return sk_p
    return sk_0 if (gx+gy)%2==0 else sk_1
sk_props = [(load_sp(SK+"skeleton_citadel.png",(0.5,0.12)),44,14,1.35,False),(load_sp(SK+"skeleton_gate.png",(0.5,0.12)),78.5,35,1.25,False)]
for x,y in [(16,40),(24,42),(14,52),(26,54),(64,40),(72,42),(64,52),(72,54)]: sk_props.append((load_sp(SK+"skeleton_tomb.png",(0.5,0.14)),x,y,0.95,False))
for x,y in [(10,16),(24,16),(64,16),(78,16),(12,72),(28,74),(60,72),(76,74)]: sk_props.append((load_sp(SK+"skeleton_tree_00.png",(0.5,0.12)),x,y,1.05,False))
simple_biome("FantasiaSkeletonRealmRoot", 88, 88, sk_t, sk_props, step=2)

# FantasiaCity (52x52)
FC = "Assets/Sprites/FantasiaCity/"
fc_g, fc_c, fc_p = load_sp(FC+"city_tile_grass.png"), load_sp(FC+"city_tile_cobble.png"), load_sp(FC+"city_tile_plaza.png")
def fc_t(gx, gy):
    if 18<=gx<=34 and 18<=gy<=34: return fc_p
    if abs(gx-26)<=3 or abs(gy-26)<=3: return fc_c
    return fc_g
fc_props = [(load_sp(FC+"city_castle_00.png",(0.5,0.12)),26,11,1.35,False),(load_sp(FC+"city_fountain_00.png",(0.5,0.2)),26,26,1.15,False),(load_sp(FC+"city_gate_00.png",(0.5,0.14)),26,47,1.2,False)]
for x,y in [(12,18),(12,34),(40,18),(40,34),(16,42),(36,42)]: fc_props.append((load_sp(FC+"city_townhouse_00.png",(0.5,0.14)),x,y,1.0,False))
for x,y in [(6,10),(46,10),(6,42),(46,42),(42,10)]: fc_props.append((g_oak,x,y,1.25,False))
simple_biome("FantasiaCityRoot", 52, 52, fc_t, fc_props, step=2)

# FantasiaArena (54x54)
FA = "Assets/Sprites/FantasiaArena/"
fa_s, fa_m, fa_r = load_sp(FA+"arena_tile_sand.png"), load_sp(FA+"arena_tile_marble.png"), load_sp(FA+"arena_tile_ring.png")
def fa_t(gx, gy):
    d = math.hypot(gx-27, gy-27)
    if d <= 14: return fa_s
    if d <= 17: return fa_r
    return fa_m
fa_props = [(load_sp(FA+"arena_royal_box.png",(0.5,0.14)),27,10,1.25,False),(load_sp(FA+"arena_gate_00.png",(0.5,0.14)),4,27,1.15,True),
            (load_sp(FA+"arena_corner_turret.png",(0.5,0.14)),8,8,1.15,False),(load_sp(FA+"arena_corner_turret.png",(0.5,0.14)),46,8,1.15,False),
            (load_sp(FA+"arena_corner_turret.png",(0.5,0.14)),8,46,1.15,False),(load_sp(FA+"arena_corner_turret.png",(0.5,0.14)),46,46,1.15,False)]
for x,y in [(17,17),(37,17),(17,37),(37,37)]: fa_props.append((load_sp(FA+"arena_prop_brazier.png",(0.5,0.1)),x,y,0.95,False))
simple_biome("FantasiaArenaRoot", 54, 54, fa_t, fa_props, step=2)

# FantasiaForest (96x72)
FF = "Assets/Sprites/FantasiaForest/"
ff_g, ff_p, ff_w = load_sp(FF+"ground_00.png"), load_sp(FF+"ground_08.png"), load_sp(FF+"water_00.png")
ff_t0, ff_t1 = load_sp(FF+"tree_00.png",(0.5,0.08)), load_sp(FF+"tree_01.png",(0.5,0.08))
def ff_t(gx, gy):
    if math.hypot(gx-68, gy-44)<=7 or math.hypot(gx-22, gy-54)<=5.5: return ff_w
    if (abs(gy-36)<=2 and 8<=gx<=88) or (abs(gx-48)<=2 and 8<=gy<=64): return ff_p
    return ff_g
ff_props = [(load_sp(FF+"FantasiaHouse_Full.png",(0.5,0.14)),46,32,1.0,False),(load_sp(FF+"cottage_00.png",(0.5,0.14)),56,30,0.95,False),
            (load_sp(FF+"village_inn_00.png",(0.5,0.14)),30,22,1.0,False),(load_sp(FF+"village_blacksmith_00.png",(0.5,0.14)),40,22,0.95,False),
            (load_sp(FF+"vn_village_gate_00.png",(0.5,0.14)),34,50,1.05,False),(load_sp(FF+"field_windmill_00.png",(0.5,0.14)),78,24,1.05,False)]
rng = random.Random(42)
for gx in range(4, 92, 6):
    for gy in range(4, 68, 6):
        if 24<=gx<=60 and 18<=gy<=54: continue
        if math.hypot(gx-68,gy-44)<9 or math.hypot(gx-22,gy-54)<7: continue
        ff_props.append((ff_t0 if rng.randrange(2)==0 else ff_t1, gx+rng.uniform(-1.5,1.5), gy+rng.uniform(-1.5,1.5), rng.uniform(1.0,1.35), rng.randrange(2)==0))
simple_biome("FantasiaForestRoot", 96, 72, ff_t, ff_props, step=2)

# FantasiaHouse (22x16)
FH = "Assets/Sprites/FantasiaHouseTiles/"
fh_f, fh_wse, fh_wsw = load_sp(FH+"fh_floor_oak_0.png",(0.5,0.6)), load_sp(FH+"fh_wall_se.png",(0.5,0.18)), load_sp(FH+"fh_wall_sw.png",(0.5,0.18))
it = []
for s in range(22+16-1):
    for gx in range(max(0,s-15), min(21,s)+1):
        gy = s-gx
        lx, ly = g2l(gx, gy, 22, 16, 1.26, 0.63)
        it.append((-20000+s*2, lx, ly, 1.0, False, (255,255,255,255), fh_f))
for gy in range(0,16,2):
    lx, ly = g2l(-0.5, gy+0.5, 22, 16, 1.26, 0.63)
    it.append((-round(ly*100)-24, lx, ly, 1.0, False, (255,255,255,255), fh_wse))
for gx in range(0,22,2):
    lx, ly = g2l(gx+0.5, -0.5, 22, 16, 1.26, 0.63)
    it.append((-round(ly*100)-24, lx, ly, 1.0, False, (255,255,255,255), fh_wsw))
for nm, gx, gy, sc in [("fh_bed",4,3,1.0),("fh_fireplace",11,1.5,1.05),("fh_bookshelf",16,1.5,1.0),("fh_table",11,8,1.0)]:
    sp = load_sp(FH+nm+".png")
    if sp:
        lx, ly = g2l(gx, gy, 22, 16, 1.26, 0.63)
        it.append((-round(ly*100), lx, ly, sc, False, (255,255,255,255), sp))
if render_items(it, "FantasiaHouseRoot", (320, 180)): done += 1

# FantasiaGrandPlains (128x128 — including SE Slime Colony zone!)
gp_t = load_sp(GP+"garden_grass_00.png"); gp_t1 = load_sp(GP+"garden_grass_01.png"); gp_p = load_sp(GP+"garden_path_00.png")
def gp_tile(gx, gy):
    if (abs(gx-64)<=4 and 6<=gy<=122) or (abs(gy-64)<=4 and 6<=gx<=122): return gp_p
    if math.hypot(gx-28,gy-34)<=8 or math.hypot(gx-96,gy-40)<=7: return g_tile(25,23) # water
    return gp_t if (gx+gy)%4!=0 else gp_t1
gpl_props = [
    (load_sp("Assets/Sprites/FantasiaCity/city_gate_00.png",(0.5,0.16),100),64,8,1.08,False),
    (load_sp("Assets/Resources/FantasiaCentaur/centaur_gate_ne.png",(0.5,0.14),102),64,120,1.08,False),
    (load_sp("Assets/Sprites/FantasiaForest/vn_village_gate_00.png",(0.5,0.14),100),8,64,1.16,False),
    (load_sp("Assets/Sprites/FantasiaAmazon/amazon_gate.png",(0.5,0.14),100),120,64,1.14,True),
]
_gp_cw, _gp_cwb, _gp_ct = load_sp("Assets/Resources/FantasiaCity/city_wall_sw.png",(0.5,0.14),100), load_sp("Assets/Resources/FantasiaCity/city_wall_banner_sw.png",(0.5,0.14),100), load_sp("Assets/Resources/FantasiaCity/city_wall_tower.png",(0.5,0.10),100)
_gp_vw, _gp_vwb, _gp_vt = load_sp("Assets/Resources/FantasiaVanXuan/vx_wall_se.png",(0.5,0.14),100), load_sp("Assets/Resources/FantasiaVanXuan/vx_wall_banner_se.png",(0.5,0.14),100), load_sp("Assets/Resources/FantasiaVanXuan/vx_wall_tower.png",(0.5,0.10),100)
_gp_sw, _gp_swb, _gp_st = load_sp(CP+"centaur_wall_sw.png",(0.5,0.14),100), load_sp(CP+"centaur_wall_banner_sw.png",(0.5,0.14),100), load_sp(CP+"centaur_wall_tower.png",(0.5,0.10),100)
_gp_aw, _gp_awb, _gp_at = load_sp("Assets/Resources/FantasiaAmazon/amazon_wall_se.png",(0.5,0.14),100), load_sp("Assets/Resources/FantasiaAmazon/amazon_wall_banner_se.png",(0.5,0.14),100), load_sp("Assets/Resources/FantasiaAmazon/amazon_wall_tower.png",(0.5,0.10),100)
for _idx, _g in enumerate(range(9, 120, 2)):
    if not (60 < _g < 68):
        gpl_props.append((_gp_cwb if _idx%3==1 else _gp_cw, _g, 8.0, 1.0, False))
        gpl_props.append((_gp_swb if _idx%3==1 else _gp_sw, _g, 120.0, 1.0, False))
    if not (58 < _g < 70):
        gpl_props.append((_gp_vwb if _idx%3==1 else _gp_vw, 8.0, _g, 1.0, False))
        gpl_props.append((_gp_awb if _idx%3==1 else _gp_aw, 120.0, _g, 1.0, False))
for _tx in (8,22,36,50,60.2,67.8,78,92,106,120): gpl_props.append((_gp_ct, _tx, 8.0, 1.02, False))
for _tx in (22,36,50,60,68,78,92,106): gpl_props.append((_gp_st, _tx, 120.0, 1.02, False))
for _ty in (22,36,50,58.6,69.4,78,92,106,120): gpl_props.append((_gp_vt, 8.0, _ty, 1.02, False))
for _ty in (22,36,50,58.8,69.2,78,92,106,120): gpl_props.append((_gp_at, 120.0, _ty, 1.02, False))
rng = random.Random(2026)
for gx in range(12, 117, 10):
    for gy in range(12, 117, 10):
        if abs(gx-64)<9 or abs(gy-64)<9 or (gx>82 and gy>82): continue
        gpl_props.append((g_oak, gx+rng.uniform(-2,2), gy+rng.uniform(-2,2), rng.uniform(1.3,1.8), rng.randrange(2)==0))
# Slime colony visual markers in SE corner!
sl_b = load_img("Assets/Resources/FantasiaGrandPlains/SlimeBlueWalkSheet.png")
sl_r = load_img("Assets/Resources/FantasiaGrandPlains/SlimeRedBossWalkSheet.png")
if sl_b and sl_r:
    sb = (sl_b.crop((0,0,sl_b.width//8,sl_b.height//4)), 90.0, (0.5,0.12))
    sr = (sl_r.crop((0,0,sl_r.width//8,sl_r.height//4)), 75.0, (0.5,0.12))
    gpl_props.append((sr, 100, 100, 2.2, False))
    for ox,oy in [(-7,-5),(6,-6),(-8,4),(8,3),(0,-10),(-4,9),(6,8),(10,-1)]: gpl_props.append((sb, 100+ox, 100+oy, 1.5, False))
simple_biome("FantasiaGrandPlainsRoot", 128, 128, gp_tile, gpl_props, step=3)

# Brutal City (72x72)
BC = "Assets/Resources/FantasiaBrutalCity/"
bc_g, bc_p, bc_w = load_sp(BC+"brutal_plaza_00.png"), load_sp(BC+"brutal_path_00.png"), load_sp(BC+"brutal_water_00.png") or load_sp(SK+"skeleton_water_00.png")
bc_props = [(load_sp(BC+"brutal_citadel.png",(0.5,0.12)),36,12,1.3,False),(load_sp(BC+"brutal_monument.png",(0.5,0.14)),36,36,1.15,False)]
for x,y in [(16,16),(56,16),(16,38),(56,38),(22,56),(50,56)]: bc_props.append((load_sp(BC+"brutal_tower_a.png",(0.5,0.14)),x,y,1.0,False))
simple_biome("FantasiaBrutalCityRoot", 72, 72, lambda gx,gy: bc_w if (21<=gy<=25 or 48<=gy<=52) and abs(gx-36)>3 else (bc_p if abs(gx-36)<=3 or abs(gy-36)<=2 else bc_g), bc_props, step=2)

# Beach (76x76)
FB = "Assets/Sprites/FantasiaBeach/"
fb_s, fb_o, fb_p = load_sp(FB+"beach_sand_00.png"), load_sp(FB+"beach_ocean_00.png"), load_sp(FB+"beach_wood_path.png") or load_sp(FB+"beach_sand_00.png")
fb_props = [(load_sp(FB+"beach_house.png",(0.5,0.14)),20,26,1.05,False),(load_sp(FB+"beach_house.png",(0.5,0.14)),56,28,1.05,False)]
for x,y in [(14,18),(30,18),(46,18),(62,20),(18,40),(54,40)]: fb_props.append((load_sp(FB+"beach_palm_00.png",(0.5,0.1)),x,y,1.1,False))
for x,y in [(26,46),(36,48),(48,46)]: fb_props.append((load_sp(FB+"beach_umbrella_00.png",(0.5,0.16)),x,y,1.0,False))
simple_biome("FantasiaBeachRoot", 76, 76, lambda gx,gy: fb_o if gy>=54 else (fb_p if abs(gx-38)<=2 and gy>=20 else fb_s), fb_props, step=2)

# China (80x80)
CN = "Assets/Sprites/FantasiaChina/"
cn_g, cn_p, cn_w = load_sp(CN+"china_ground_00.png"), load_sp(CN+"china_path_00.png"), load_sp(CN+"china_water_00.png")
cn_props = [(load_sp(CN+"china_palace.png",(0.5,0.12)),40,14,1.3,False),(load_sp(CN+"china_gate.png",(0.5,0.14)),40,70,1.2,False)]
for x,y in [(18,38),(62,38),(22,50),(58,50)]: cn_props.append((load_sp(CN+"china_house.png",(0.5,0.14)),x,y,1.0,False))
for x,y in [(10,16),(70,16),(12,64),(68,64)]: cn_props.append((load_sp(CN+"china_tree_00.png",(0.5,0.1)),x,y,1.15,False))
simple_biome("FantasiaChinaRoot", 80, 80, lambda gx,gy: cn_w if (23<=gy<=28 or 54<=gy<=59) and abs(gx-40)>4 else (cn_p if abs(gx-40)<=3 or abs(gy-41)<=2 else cn_g), cn_props, step=2)

# Desert (84x84)
DS = "Assets/Sprites/FantasiaDesert/"
ds_s, ds_p, ds_w = load_sp(DS+"desert_sand_00.png"), load_sp(DS+"desert_stone_path.png"), load_sp(DS+"desert_oasis_water.png")
ds_props = [(load_sp(DS+"desert_pyramid.png",(0.5,0.14)),42,16,1.45,False),(load_sp(DS+"desert_gate.png",(0.5,0.14)),10,42,1.2,False)]
for x,y in [(26,48),(58,48),(32,62),(52,62)]: ds_props.append((load_sp(DS+"desert_tent.png",(0.5,0.16)),x,y,1.0,False))
for x,y in [(34,26),(50,26),(24,20),(60,20)]: ds_props.append((load_sp(DS+"desert_obelisk.png",(0.5,0.1)),x,y,1.1,False))
simple_biome("FantasiaDesertRoot", 84, 84, lambda gx,gy: ds_w if math.hypot(gx-42,gy-50)<=6.5 else (ds_p if abs(gy-42)<=2 or abs(gx-42)<=2 else ds_s), ds_props, step=2)

# Ice Forest (76x76) & Ice City (72x72)
IF = "Assets/Sprites/FantasiaIceForest/"; IC = "Assets/Sprites/FantasiaIceCity/"
if_0, if_p = load_sp(IF+"ice_ground_00.png"), load_sp(IF+"ice_ground_01.png")
if_props = [(load_sp(IF+"ice_cabin.png",(0.5,0.14)),38,38,1.1,False),(load_sp(IF+"ice_gate.png",(0.5,0.14)),38,68,1.2,False)]
for x,y in [(16,18),(60,18),(18,52),(58,52),(24,34),(52,34)]: if_props.append((load_sp(IF+"ice_crystal.png",(0.5,0.12)),x,y,1.05,False))
simple_biome("FantasiaIceForestRoot", 76, 76, lambda gx,gy: if_p if abs(gx-38)<=3 or abs(gy-38)<=3 else if_0, if_props, step=2)

ic_pl = load_sp(IC+"ice_plaza.png") or if_0
ic_props = [(load_sp(IC+"ice_castle.png",(0.5,0.12)),36,14,1.35,False),(load_sp(IC+"ice_fountain.png",(0.5,0.2)),36,36,1.15,False)]
for x,y in [(16,28),(56,28),(16,48),(56,48)]: ic_props.append((load_sp(IC+"ice_townhouse.png",(0.5,0.14)),x,y,1.05,False))
simple_biome("FantasiaIceCityRoot", 72, 72, lambda gx,gy: ic_pl if (abs(gx-36)<=4 or abs(gy-36)<=4 or (22<=gx<=50 and 22<=gy<=50)) else if_0, ic_props, step=2)

# Japan (56x56) & Miko Shrine (52x52)
JP = "Assets/Sprites/FantasiaJapan/"; MK = "Assets/Sprites/FantasiaMikoShrine/"
jp_g, jp_p = load_sp(JP+"japan_ground_00.png"), load_sp(JP+"japan_path_00.png")
jp_props = [(load_sp(JP+"japan_shrine.png",(0.5,0.14)),28,14,1.2,False),(load_sp(JP+"japan_torii_gate.png",(0.5,0.14)),28,46,1.15,False)]
for x,y in [(12,16),(44,16),(12,38),(44,38),(18,28),(38,28)]: jp_props.append((load_sp(JP+"japan_tree_00.png",(0.5,0.1)),x,y,1.1,False))
simple_biome("FantasiaJapanRoot", 56, 56, lambda gx,gy: jp_p if abs(gx-28)<=2 or abs(gy-28)<=2 else jp_g, jp_props, step=2)

mk_props = [(load_sp(MK+"miko_shrine_hall.png",(0.5,0.14)),26,12,1.25,False),(load_sp(MK+"miko_gate.png",(0.5,0.14)),26,44,1.15,False)]
for x,y in [(14,23),(38,23),(15,38),(37,40)]: mk_props.append((load_sp(JP+"japan_tree_00.png",(0.5,0.1)),x,y,1.05,False))
simple_biome("FantasiaMikoShrineRoot", 52, 52, lambda gx,gy: jp_p if abs(gx-26)<=2 or (16<=gx<=36 and 16<=gy<=34) else jp_g, mk_props, step=2)

# Ninja Village (84x84)
NJ = "Assets/Sprites/FantasiaNinja/"
nj_g, nj_p, nj_w = load_sp(NJ+"ninja_ground_00.png"), load_sp(NJ+"ninja_ground_01.png"), load_sp(CV+"cave_water_00.png")
nj_props = [(load_sp(NJ+"ninja_dojo.png",(0.5,0.12)),42,14,1.3,False),(load_sp(NJ+"ninja_gate.png",(0.5,0.14)),42,74,1.2,False)]
for x,y in [(16,42),(68,42),(22,52),(62,52)]: nj_props.append((load_sp(NJ+"ninja_house.png",(0.5,0.14)),x,y,1.0,False))
for x,y in [(10,18),(74,18),(12,66),(72,66)]: nj_props.append((load_sp(FF+"tree_02.png",(0.5,0.08)),x,y,1.15,False))
simple_biome("FantasiaNinjaRoot", 84, 84, lambda gx,gy: nj_w if (24<=gy<=29 or 58<=gy<=63) and abs(gx-42)>4 else (nj_p if abs(gx-42)<=4 or abs(gy-42)<=2 else nj_g), nj_props, step=2)

# Van Xuan (108x108)
VX = "Assets/Sprites/FantasiaVanXuan/"
vx_g, vx_p, vx_w = load_sp(VX+"vx_ground_00.png"), load_sp(VX+"vx_path_00.png"), load_sp(CN+"china_water_00.png")
vx_props = [(load_sp(FF+"vn_village_gate_00.png",(0.5,0.14)),54,96,1.3,False),(load_sp(CN+"china_palace.png",(0.5,0.12)),24,54,1.2,False)]
vx_dao, vx_mai = load_sp(VX+"vx_tree_dao_bich.png",(0.5,0.1)), load_sp(VX+"vx_tree_mai_vang.png",(0.5,0.1))
for i in range(28):
    ang = i * 2 * math.pi / 28
    vx_props.append((vx_dao if i%2==0 else vx_mai, 54+math.cos(ang)*36, 54+math.sin(ang)*36, 1.25, False))
simple_biome("FantasiaVanXuanRoot", 108, 108, lambda gx,gy: vx_w if (math.hypot(gx-54,gy-54)<=16 and abs(gx-54)>3 and abs(gy-54)>3) else (vx_p if abs(gx-54)<=3 or abs(gy-54)<=3 else vx_g), vx_props, step=3)

# ---------------------------------------------------------
# 4. 4 New Maps (Cave Floor 2, Skeleton Castle, Amazon Pyramid, Desert Pyramid Interior)
# ---------------------------------------------------------
def render_interior_room(key, w, h, floor_fn, wall_l_fn, wall_r_fn, props_list, sx=1.26, sy=0.63):
    it = []
    for s in range(w + h - 1):
        for gx in range(max(0, s - (h - 1)), min(w - 1, s) + 1):
            gy = s - gx
            sp = floor_fn(gx, gy)
            if sp:
                lx, ly = g2l(gx, gy, w, h, sx, sy)
                it.append((-20000 + s * 2, lx, ly, 1.0, False, (255, 255, 255, 255), sp))
    for gy in range(0, h, 2):
        sp = wall_l_fn(gy)
        if sp:
            lx, ly = g2l(-0.5, gy + 0.5, w, h, sx, sy)
            it.append((-round(ly * 100) - 24, lx, ly, 1.0, False, (255, 255, 255, 255), sp))
    for gx in range(0, w, 2):
        sp = wall_r_fn(gx)
        if sp:
            lx, ly = g2l(gx + 0.5, -0.5, w, h, sx, sy)
            it.append((-round(ly * 100) - 24, lx, ly, 1.0, False, (255, 255, 255, 255), sp))
    for sp, gx, gy, sc, fx in props_list:
        if sp:
            lx, ly = g2l(gx, gy, w, h, sx, sy)
            it.append((-round(ly * 100), lx, ly, sc, fx, (255, 255, 255, 255), sp))
    return render_items(it, key, (320, 180))

# Cave Floor 2 (48x48)
cf2_g, cf2_c, cf2_w = load_sp(CV+"cave_ground_00.png"), load_sp(CV+"cave_cobble_00.png") or load_sp(CV+"cave_ground_01.png"), load_sp(CV+"cave_water_00.png")
cf2_props = [(load_sp(CV+"cave_crystal_00.png",(0.5,0.12)),x,y,1.1,False) for x,y in [(14,14),(34,14),(14,34),(34,34),(24,18),(24,30)]]
cf2_props += [(load_sp(CV+"cave_house_00.png",(0.5,0.14)),24,12,1.0,False)]
simple_biome("FantasiaCaveFloor2Root", 48, 48, lambda gx,gy: cf2_w if (math.hypot(gx-24,gy-24)<=11 and abs(gx-24)>3 and abs(gy-24)>3) else (cf2_c if abs(gx-24)<=3 or abs(gy-24)<=3 else cf2_g), cf2_props, step=2)

# Skeleton Castle (26x18)
SC = "Assets/Resources/FantasiaSkeletonCastle/"
sc_fs, sc_fb, sc_fd, sc_cp = load_sp(SC+"skel_floor_stone.png",(0.5,0.6),100.0), load_sp(SC+"skel_floor_border.png",(0.5,0.6),100.0), load_sp(SC+"skel_floor_dais.png",(0.5,0.6),100.0), load_sp(SC+"skel_carpet_crimson.png",(0.5,0.6),100.0)
sc_wl, sc_wr, sc_winl, sc_winr, sc_dl = load_sp(SC+"skel_wall_se.png",(0.5,0.18),100.0), load_sp(SC+"skel_wall_sw.png",(0.5,0.18),100.0), load_sp(SC+"skel_window_se.png",(0.5,0.18),100.0), load_sp(SC+"skel_window_sw.png",(0.5,0.18),100.0), load_sp(SC+"skel_door_se.png",(0.5,0.18),100.0)
sc_props = [
    (load_sp(SC+"skel_throne.png",(0.5,0.20),100.0), 19.5, 4.0, 1.0, False),
    (load_sp(SC+"skel_altar.png",(0.5,0.20),100.0), 13.0, 9.0, 1.0, False),
    (load_sp(SC+"skel_sarcophagus.png",(0.5,0.20),100.0), 8.0, 4.5, 0.95, False),
    (load_sp(SC+"skel_sarcophagus.png",(0.5,0.20),100.0), 18.0, 13.5, 0.95, False),
]
for px,py in [(6,6),(12,6),(18,6),(6,12),(12,12),(18,12)]: sc_props.append((load_sp(SC+"skel_pillar.png",(0.5,0.14),100.0), px, py, 1.0, False))
for bx,by in [(10,9),(16,9),(21,5),(21,13)]: sc_props.append((load_sp(SC+"skel_brazier.png",(0.5,0.12),100.0), bx, by, 0.9, False))
if render_interior_room("FantasiaSkeletonCastleRoot", 26, 18,
    lambda gx,gy: sc_fd if (16<=gx<=22 and 2<=gy<=6) else (sc_cp if abs(gy-9)<=1 and 2<=gx<=20 else (sc_fb if (gx==0 or gy==0 or gx==25 or gy==17) else sc_fs)),
    lambda gy: sc_dl if gy==8 else (sc_winl if gy in (4,12) else sc_wl),
    lambda gx: sc_winr if gx%6==4 else sc_wr,
    sc_props): done += 1

# Amazon Pyramid Interior (26x18)
AP = "Assets/Resources/FantasiaAmazonPyramid/"
ap_fm, ap_fb, ap_fd, ap_cp = load_sp(AP+"amz_floor_moss.png",(0.5,0.6),100.0), load_sp(AP+"amz_floor_border.png",(0.5,0.6),100.0), load_sp(AP+"amz_floor_sun_dais.png",(0.5,0.6),100.0), load_sp(AP+"amz_carpet_jade.png",(0.5,0.6),100.0)
ap_wl, ap_wr, ap_rl, ap_rr, ap_dl = load_sp(AP+"amz_wall_se.png",(0.5,0.18),100.0), load_sp(AP+"amz_wall_sw.png",(0.5,0.18),100.0), load_sp(AP+"amz_relief_se.png",(0.5,0.18),100.0), load_sp(AP+"amz_relief_sw.png",(0.5,0.18),100.0), load_sp(AP+"amz_door_se.png",(0.5,0.18),100.0)
ap_props = [
    (load_sp(AP+"amz_sun_altar.png",(0.5,0.20),100.0), 19.5, 9.0, 1.05, False),
    (load_sp(AP+"amz_jaguar_statue.png",(0.5,0.18),100.0), 15.0, 5.0, 0.95, False),
    (load_sp(AP+"amz_jaguar_statue.png",(0.5,0.18),100.0), 15.0, 13.0, 0.95, True),
    (load_sp(AP+"amz_chest.png",(0.5,0.20),100.0), 23.0, 9.0, 0.95, False),
]
for px,py in [(6,5),(12,5),(6,13),(12,13)]: ap_props.append((load_sp(AP+"amz_pillar.png",(0.5,0.14),100.0), px, py, 1.0, False))
for bx,by in [(9,7),(9,11),(17,7),(17,11)]: ap_props.append((load_sp(AP+"amz_brazier.png",(0.5,0.12),100.0), bx, by, 0.9, False))
if render_interior_room("FantasiaAmazonPyramidRoot", 26, 18,
    lambda gx,gy: ap_fd if (17<=gx<=22 and 6<=gy<=12) else (ap_cp if abs(gy-9)<=1 and 2<=gx<=20 else (ap_fb if (gx==0 or gy==0 or gx==25 or gy==17) else ap_fm)),
    lambda gy: ap_dl if gy==8 else (ap_rl if gy in (4,12) else ap_wl),
    lambda gx: ap_rr if gx%6==4 else ap_wr,
    ap_props): done += 1

# Desert Pyramid Interior (22x16)
PI = "Assets/Resources/FantasiaPyramidInterior/"
pi_fs, pi_fb, pi_fd, pi_cp = load_sp(PI+"pyr_floor_sandstone.png",(0.5,0.6),100.0), load_sp(PI+"pyr_floor_border.png",(0.5,0.6),100.0), load_sp(PI+"pyr_floor_gold_dais.png",(0.5,0.6),100.0), load_sp(PI+"pyr_carpet_royal.png",(0.5,0.6),100.0)
pi_wl, pi_wr, pi_dl = load_sp(PI+"pyr_wall_se.png",(0.5,0.18),100.0), load_sp(PI+"pyr_wall_sw.png",(0.5,0.18),100.0), load_sp(PI+"pyr_door_se.png",(0.5,0.18),100.0)
pi_hl, pi_hr = load_sp(PI+"pyr_hiero_se.png",(0.5,0.18),100.0) or pi_wl, load_sp(PI+"pyr_hiero_sw.png",(0.5,0.18),100.0) or pi_wr
pi_props = [
    (load_sp(PI+"pyr_sarcophagus.png",(0.5,0.20),100.0), 16.5, 8.0, 1.05, False),
    (load_sp(PI+"pyr_anubis_statue.png",(0.5,0.18),100.0), 12.5, 4.5, 0.95, False),
    (load_sp(PI+"pyr_anubis_statue.png",(0.5,0.18),100.0), 12.5, 11.5, 0.95, True),
    (load_sp(PI+"pyr_chest.png",(0.5,0.20),100.0), 19.2, 8.0, 0.95, False),
]
for px,py in [(6,4),(10,4),(6,12),(10,12)]: pi_props.append((load_sp(PI+"pyr_pillar.png",(0.5,0.14),100.0), px, py, 1.0, False))
for bx,by in [(8,6),(8,10),(15,6),(15,10)]: pi_props.append((load_sp(PI+"pyr_brazier.png",(0.5,0.12),100.0), bx, by, 0.9, False))
if render_interior_room("FantasiaPyramidInteriorRoot", 22, 16,
    lambda gx,gy: pi_fd if (14<=gx<=19 and 5<=gy<=11) else (pi_cp if abs(gy-8)<=1 and 2<=gx<=16 else (pi_fb if (gx==0 or gy==0 or gx==21 or gy==15) else pi_fs)),
    lambda gy: pi_dl if gy==8 else (pi_hl if gy in (4,12) else pi_wl),
    lambda gx: pi_hr if gx%6==4 else pi_wr,
    pi_props): done += 1

print(f"DONE! Generated {done} / 55 real archive map thumbnails.")
