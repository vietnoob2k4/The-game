import os
import re
import sys
import glob
import shutil
import tempfile
from PIL import Image, ImageDraw
import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
from openpyxl.drawing.image import Image as XLImage
from openpyxl.worksheet.datavalidation import DataValidation
from openpyxl.formatting.rule import FormulaRule

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from map_thumb_builder import MAP_SPECS, build_map_thumbnail
from item_thumb_builder import ITEM_CATALOG, build_item_thumbnail

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCENE_PATH = os.path.join(PROJECT_ROOT, 'Assets', 'Scenes', 'SampleScene.unity')
SCRIPTS_DIR = os.path.join(PROJECT_ROOT, 'Assets', 'Scripts')
SPRITES_DIR = os.path.join(PROJECT_ROOT, 'Assets', 'Sprites')
OUT_XLSX = os.path.join(PROJECT_ROOT, 'Danh_Sach_NPC_Fantasia_Chronicles.xlsx')

MAP_INFO = {
    'MainHouseRoot':              ('Trong nhà (Căn hộ)',           'Thế giới thực', 'Mở sẵn',             None),
    'HallwayRoot':                ('Hành lang chung cư',           'Thế giới thực', 'Mở sẵn',             None),
    'RooftopRoot':                ('Tầng thượng',                  'Thế giới thực', 'Mở sẵn',             None),
    'StreetRoot':                 ('Sảnh & Đường phố',             'Thế giới thực', 'Mở sẵn',             None),
    'BikeShopInteriorRoot':       ('Tiệm sửa xe',                  'Thế giới thực', 'Mở sẵn',             None),
    'NeighborhoodRoot':           ('Khu phố',                      'Thế giới thực', 'Mở sẵn',             None),
    'GroceryStoreRoot':           ('Tiệm tạp hoá',                 'Thế giới thực', 'Mở sẵn',             None),
    'GoldShopRoot':               ('Tiệm Vàng',                    'Thế giới thực', 'Mở sẵn',             None),
    'GymStreetRoot':              ('Phố Phòng Gym',                'Thế giới thực', 'Mở sẵn',             None),
    'GymInteriorRoot':            ('Phòng Gym',                    'Thế giới thực', 'Mở sẵn',             None),
    'HospitalInteriorRoot':       ('Bệnh viện',                    'Thế giới thực', 'Mở sẵn',             None),
    'ParkRoot':                   ('Công viên',                    'Thế giới thực', 'Mở sẵn',             None),
    'EastStreetRoot':             ('Khu phố Đông',                 'Thế giới thực', 'Mở sẵn',             None),
    'CompanyOfficeRoot':          ('Công ty',                      'Thế giới thực', 'Mở sẵn',             None),
    'NightclubInteriorRoot':      ('Quán Bar Vũ Trường',           'Thế giới thực', 'Mở sẵn',             None),
    'FantasiaForestRoot':         ('Fantasia - Khu rừng & Làng',   'Fantasia',      'Mở sẵn',             'FantasiaForestMap25D'),
    'FantasiaHouseRoot':          ('Fantasia - Trong nhà gỗ',      'Fantasia',      'Mở sẵn',             None),
    'FantasiaCityRoot':           ('Fantasia - Kinh thành',        'Fantasia',      'Mở sẵn',             'FantasiaCityMap25D'),
    'FantasiaCastleInteriorRoot': ('Fantasia - Bên trong Lâu đài', 'Fantasia',      'Mở sẵn',             'FantasiaCastleInteriorMap25D'),
    'FantasiaPrisonRoot':         ('Fantasia - Nhà tù Kinh thành', 'Fantasia',      'Mở sẵn',             'FantasiaPrisonMap25D'),
    'FantasiaPrisonB1Root':       ('Nhà tù - Tầng hầm B1 (Khu Giam Thường)', 'Fantasia', 'Mở sẵn',       'FantasiaPrisonBasementMap25D'),
    'FantasiaPrisonB2Root':       ('Nhà tù - Tầng hầm B2 (Khu Thẩm Vấn)',    'Fantasia', 'Mở sẵn',       'FantasiaPrisonBasementMap25D'),
    'FantasiaPrisonB3Root':       ('Nhà tù - Tầng hầm B3 (Hành Lang Cấm Kỵ)','Fantasia', 'Mở sẵn',       'FantasiaPrisonBasementMap25D'),
    'FantasiaPrisonB4Root':       ('Nhà tù - Tầng hầm B4 (Hầm Biệt Giam Cổ)','Fantasia', 'Mở sẵn',       'FantasiaPrisonBasementMap25D'),
    'FantasiaPrisonB5Root':       ('Nhà tù - Tầng hầm B5 (Ngục Tối Tối Cao)','Fantasia', 'Mở sẵn',       'FantasiaPrisonBasementMap25D'),
    'FantasiaArenaRoot':          ('Fantasia - Đấu trường',        'Fantasia',      'Mở sẵn',             'FantasiaArenaMap25D'),
    'FantasiaArenaKeepRoot':      ('Fantasia - Đại điện Đấu trường','Fantasia',     'Mở sẵn',             'FantasiaArenaKeepMap25D'),
    'FantasiaArenaBasementRoot':  ('Fantasia - Tầng hầm Đấu trường','Fantasia',     'Mở sẵn',             'FantasiaArenaBasementMap25D'),
    'FantasiaVanXuanRoot':        ('Vạn Xuân Thành (Tết Cổ)',      'Fantasia',      'Mở sẵn',             'FantasiaVanXuanMap25D'),
    'FantasiaDragonCaveRoot':     ('Hang Rồng (Hỏa Long Động)',    'Fantasia',      'Mở sẵn',             'FantasiaDragonCaveMap25D'),
    'FantasiaJapanRoot':          ('Nhật Bản - Xứ Hoa Anh Đào',    'Fantasia',      'Mở sẵn',             'FantasiaJapanMap25D'),
    'FantasiaJapanCastleRoot':    ('Bên trong Thành Hoa Anh Đào',  'Fantasia',      'Mở sẵn',             'FantasiaJapanCastleMap25D'),
    'FantasiaMikoShrineRoot':     ('Đền Thờ Miko',                 'Fantasia',      'Mở sẵn',             'FantasiaMikoShrineMap25D'),
    'FantasiaMikoHallRoot':       ('Bên trong Chính Điện Miko',    'Fantasia',      'Mở sẵn',             'FantasiaMikoHallMap25D'),
    'FantasiaCaveRoot':           ('Hang Làng Elf',                'Fantasia',      'Cần Allow Contents', 'FantasiaCaveMap25D'),
    'FantasiaCaveFloor2Root':     ('Hang Làng Elf - Tầng 2',       'Fantasia',      'Cần Allow Contents', 'FantasiaCaveFloor2Map25D'),
    'FantasiaDemonRealmRoot':     ('Quỷ Giới',                     'Fantasia',      'Cần Allow Contents', 'FantasiaDemonRealmMap25D'),
    'FantasiaNinjaRoot':          ('Làng Ninja - Mật Ẩn Thôn',     'Fantasia',      'Cần Allow Contents', 'FantasiaNinjaVillageMap25D'),
    'FantasiaNinjaCastleRoot':    ('Bên trong Thành Ninja',        'Fantasia',      'Cần Allow Contents', 'FantasiaNinjaCastleMap25D'),
    'FantasiaSkeletonRealmRoot':   ('Lãnh địa Người Xương',         'Fantasia',      'Mở sẵn',             'FantasiaSkeletonRealmMap25D'),
    'FantasiaSkeletonCastleRoot':  ('Bên trong Lâu Đài Xương',      'Fantasia',      'Mở sẵn',             'FantasiaSkeletonCastleMap25D'),
    'FantasiaIceForestRoot':       ('Rừng Băng Giá',                'Fantasia',      'Mở sẵn',             'FantasiaIceForestMap25D'),
    'FantasiaIceCityRoot':         ('Thành phố Băng Giá',           'Fantasia',      'Mở sẵn',             'FantasiaIceCityMap25D'),
    'FantasiaBrutalCityRoot':      ('Thành Phố Bê Tông (Brutalism)','Fantasia',      'Mở sẵn',             'FantasiaBrutalCityMap25D'),
    'FantasiaBeachRoot':           ('Bãi Biển Thiên Đường',         'Fantasia',      'Mở sẵn',             'FantasiaBeachMap25D'),
    'FantasiaChinaRoot':           ('Trung Nguyên Cổ Đại',          'Fantasia',      'Mở sẵn',             'FantasiaChinaMap25D'),
    'FantasiaDesertRoot':          ('Sa Mạc Hoàng Kim',             'Fantasia',      'Mở sẵn',             'FantasiaDesertMap25D'),
    'FantasiaPyramidInteriorRoot': ('Bên trong Kim Tự Tháp',        'Fantasia',      'Mở sẵn',             'FantasiaPyramidInteriorMap25D'),
    'FantasiaAmazonRoot':          ('Rừng Rậm Amazon',              'Fantasia',      'Mở sẵn',             'FantasiaAmazonMap25D'),
    'FantasiaAmazonPyramidRoot':   ('Bên trong Kim Tự Tháp Amazon', 'Fantasia',      'Mở sẵn',             'FantasiaAmazonPyramidMap25D'),
    'FantasiaMinotaurCaveRoot':   ('Hang Minotaur',                'Fantasia',      'Mở sẵn',             'FantasiaMinotaurCaveMap25D'),
    'FantasiaGrandPlainsRoot':    ('Đại Đồng Bằng Fantasia',       'Fantasia',      'Mở sẵn',             'FantasiaGrandPlainsMap25D'),
    'FantasiaCentaurVillageRoot': ('Làng Nhân Mã',                 'Fantasia',      'Mở sẵn',             'FantasiaCentaurVillageMap25D'),
    'FantasiaReserveVaultRoot':   ('Điện Lưu Trữ (Kho Nhân Vật)',  'Fantasia',      'Mở sẵn',             'FantasiaReserveVaultMap25D'),
    'FantasiaGardenRoot':         ('Vườn Cây (Nông trại)',         'Fantasia',      'Chỉ đến bằng TP',    'FantasiaGardenMap25D'),
}

MAP_ORDER = list(MAP_INFO.keys())


def decode_unity_str(val):
    if not val:
        return ''
    val = val.strip()
    if len(val) >= 2 and val[0] == '"' and val[-1] == '"':
        inner = val[1:-1]
        inner = re.sub(r'\\x([0-9a-fA-F]{2})', lambda m: chr(int(m.group(1), 16)), inner)
        inner = re.sub(r'\\u([0-9a-fA-F]{4})', lambda m: chr(int(m.group(1), 16)), inner)
        inner = inner.replace('\\"', '"').replace('\\\\', '\\').replace('\\n', ' ')
        return inner.strip()
    if len(val) >= 2 and val[0] == "'" and val[-1] == "'":
        inner = val[1:-1].replace("''", "'")
        inner = re.sub(r'\\x([0-9a-fA-F]{2})', lambda m: chr(int(m.group(1), 16)), inner)
        inner = re.sub(r'\\u([0-9a-fA-F]{4})', lambda m: chr(int(m.group(1), 16)), inner)
        return inner.strip()
    val = re.sub(r'\\x([0-9a-fA-F]{2})', lambda m: chr(int(m.group(1), 16)), val)
    val = re.sub(r'\\u([0-9a-fA-F]{4})', lambda m: chr(int(m.group(1), 16)), val)
    return val.strip()


def get_yaml_field(blk, key):
    m = re.search(rf'^  {key}:\s*(.*)$', blk, re.M)
    if not m:
        return ''
    line = m.group(1).rstrip()
    if line and (line[0] in ('"', "'") and (len(line) < 2 or line[-1] != line[0])):
        pos = m.end()
        parts = [line]
        for next_line in blk[pos:].splitlines():
            if not next_line:
                continue
            if next_line.startswith('    ') or next_line.startswith('\t'):
                parts.append(next_line.strip())
                if next_line.rstrip().endswith(line[0]):
                    break
            else:
                break
        line = ' '.join(parts)
    return decode_unity_str(line)


def get_first_list_str(blk, key):
    m = re.search(rf'^  {key}:\s*\n((?:  - .*\n?)+)', blk, re.M)
    if not m:
        return ''
    lines = m.group(1).splitlines()
    if not lines:
        return ''
    first = lines[0].strip()
    if first.startswith('- '):
        first = first[2:]
    return decode_unity_str(first)


def get_sprite_guid(blk, keys):
    for key in keys:
        m_single = re.search(rf'^  {key}:\s*\{{[^}}]*guid:\s*([0-9a-f]+)', blk, re.M)
        if m_single:
            return m_single.group(1)
        m_list = re.search(rf'^  {key}:\s*\n((?:  - .*\n?)+)', blk, re.M)
        if m_list:
            mg = re.search(r'guid:\s*([0-9a-f]+)', m_list.group(1))
            if mg:
                return mg.group(1)
    return ''


def get_num_field(blk, key, default=None):
    m = re.search(rf'^  {key}:\s*([-\d.eE+]+)', blk, re.M)
    if not m:
        return default
    try:
        v = float(m.group(1))
        return int(v) if v.is_integer() else v
    except Exception:
        return default


def parse_sprite_rect_from_meta(meta_txt, file_id, img_w, img_h):
    sm = re.search(r'spriteMode:\s*(\d+)', meta_txt)
    if sm and sm.group(1) == '1':
        return (0, 0, img_w, img_h)

    target_name = None
    m_id = re.search(rf'second:\s*{re.escape(str(file_id))}\s*\n\s*name:\s*([^\n]+)', meta_txt)
    if m_id:
        target_name = m_id.group(1).strip()
    if not target_name:
        m_id2 = re.search(rf'internalID:\s*{re.escape(str(file_id))}', meta_txt)
        if m_id2:
            before = meta_txt[max(0, m_id2.start() - 600):m_id2.start()]
            names = re.findall(r'name:\s*([^\n]+)', before)
            if names:
                target_name = names[-1].strip()

    if target_name:
        m_sp = re.search(
            rf'name:\s*{re.escape(target_name)}\s*\n\s*rect:\s*\n\s*serializedVersion:\s*\d+\s*\n\s*x:\s*([\d.]+)\s*\n\s*y:\s*([\d.]+)\s*\n\s*width:\s*([\d.]+)\s*\n\s*height:\s*([\d.]+)',
            meta_txt,
        )
        if m_sp:
            ux, uy, uw, uh = map(float, m_sp.groups())
            top = max(0, int(round(img_h - uy - uh)))
            left = max(0, int(round(ux)))
            return (left, top, min(img_w, left + int(round(uw))), min(img_h, top + int(round(uh))))

    m_first = re.search(
        r'rect:\s*\n\s*serializedVersion:\s*\d+\s*\n\s*x:\s*([\d.]+)\s*\n\s*y:\s*([\d.]+)\s*\n\s*width:\s*([\d.]+)\s*\n\s*height:\s*([\d.]+)',
        meta_txt,
    )
    if m_first:
        ux, uy, uw, uh = map(float, m_first.groups())
        if uw > 8 and uh > 8:
            top = max(0, int(round(img_h - uy - uh)))
            left = max(0, int(round(ux)))
            return (left, top, min(img_w, left + int(round(uw))), min(img_h, top + int(round(uh))))

    if img_w == 1344 and img_h == 756:
        return (0, 0, 168, 189)
    return (0, 0, img_w, img_h)


def build_workbook():
    thumb_dir = tempfile.mkdtemp(prefix='fantasia_npc_thumbs_')
    try:
        guid_to_script = {}
        for meta in glob.glob(os.path.join(SCRIPTS_DIR, '*.cs.meta')):
            name = os.path.basename(meta)[:-8]
            with open(meta, 'r', encoding='utf-8', errors='ignore') as f:
                for line in f:
                    if line.startswith('guid:'):
                        guid_to_script[line.split(':')[1].strip()] = name
                        break

        npc_scripts = {
            n for n in guid_to_script.values()
            if any(k in n for k in ['NPC', 'Duelist', 'Enemy', 'Villager', 'Companion', 'Follower', 'Merchant', 'Guard', 'Shop'])
            and n != 'NPCDrawer25D'
            and not n.endswith('Map25D')
        }

        guid_to_meta = {}
        for meta in glob.glob(os.path.join(SPRITES_DIR, '**', '*.meta'), recursive=True):
            if not (meta.endswith('.png.meta') or meta.endswith('.jpg.meta')):
                continue
            with open(meta, 'r', encoding='utf-8', errors='ignore') as f:
                txt = f.read()
            mg = re.search(r'^guid:\s*([0-9a-f]+)', txt, re.M)
            if mg:
                guid_to_meta[mg.group(1)] = (meta[:-5], txt)

        thumb_cache = {}

        def make_thumbnail(img_path, meta_txt, file_id, cache_key):
            if cache_key in thumb_cache:
                return thumb_cache[cache_key]
            im = Image.open(img_path).convert('RGBA')
            iw, ih = im.size
            box = parse_sprite_rect_from_meta(meta_txt, file_id, iw, ih)
            crop = im.crop(box)
            a = crop.split()[3]
            bbox = a.getbbox()
            if bbox:
                l, t, r, b = bbox
                crop = crop.crop((max(0, l - 3), max(0, t - 3), min(crop.width, r + 3), min(crop.height, b + 3)))

            cw, ch = 92, 96
            scale = min(82 / max(1, crop.width), 88 / max(1, crop.height))
            nw = max(1, int(round(crop.width * scale)))
            nh = max(1, int(round(crop.height * scale)))
            crop_rs = crop.resize((nw, nh), Image.LANCZOS)

            card = Image.new('RGBA', (cw, ch), (255, 255, 255, 0))
            dr = ImageDraw.Draw(card)
            dr.rounded_rectangle([1, 1, cw - 2, ch - 2], radius=10, fill=(44, 52, 68, 255), outline=(92, 108, 138, 255), width=2)
            card.alpha_composite(crop_rs, ((cw - nw) // 2, (ch - nh) // 2))

            out_p = os.path.join(thumb_dir, f'{cache_key}.png')
            card.save(out_p)
            thumb_cache[cache_key] = out_p
            return out_p

        with open(SCENE_PATH, 'r', encoding='utf-8', errors='ignore') as f:
            raw = f.read()

        docs = raw.split('--- !u!')
        gos, tfs, srs, map_params, npc_hits = {}, {}, {}, {}, []
        map_script_names = {v[3] for v in MAP_INFO.values() if v[3]}

        for d in docs[1:]:
            mh = re.match(r'(\d+) &(\d+)', d)
            if not mh:
                continue
            cid, fid = mh.group(1), mh.group(2)
            if cid == '1':
                mn = re.search(r'm_Name:\s*(.*)', d)
                if mn:
                    gos[fid] = mn.group(1).strip()
            elif cid == '4':
                mg = re.search(r'm_GameObject:\s*\{fileID:\s*(\d+)\}', d)
                mp = re.search(r'm_Father:\s*\{fileID:\s*(\d+)\}', d)
                ml = re.search(r'm_LocalPosition:\s*\{x:\s*([-\d.eE+]+),\s*y:\s*([-\d.eE+]+)', d)
                if mg:
                    tfs[fid] = (
                        mg.group(1),
                        mp.group(1) if mp else '0',
                        (float(ml.group(1)), float(ml.group(2))) if ml else (0.0, 0.0),
                    )
            elif cid == '212':
                mg = re.search(r'm_GameObject:\s*\{fileID:\s*(\d+)\}', d)
                ms = re.search(r'm_Sprite:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([0-9a-f]+)', d)
                if mg and ms:
                    srs[mg.group(1)] = (ms.group(2), ms.group(1))
            elif cid == '114':
                msc = re.search(r'm_Script:\s*\{fileID:\s*\d+,\s*guid:\s*([0-9a-f]+)', d)
                if not msc:
                    continue
                sn = guid_to_script.get(msc.group(1), '')
                if sn in map_script_names:
                    map_params[sn] = (
                        get_num_field(d, 'mapWidth', 64),
                        get_num_field(d, 'mapHeight', 64),
                        get_num_field(d, 'tileStepX', 0.94),
                        get_num_field(d, 'tileStepY', 0.47),
                    )
                elif sn in npc_scripts:
                    mg = re.search(r'm_GameObject:\s*\{fileID:\s*(\d+)\}', d)
                    if mg:
                        npc_hits.append((mg.group(1), sn, d))

        go_to_tf = {v[0]: k for k, v in tfs.items()}

        def get_root_and_local(go_id):
            tf_id = go_to_tf.get(go_id)
            if not tf_id:
                return ('Unknown', (0.0, 0.0))
            lx, ly = tfs[tf_id][2]
            chain, seen, cur = [], set(), tf_id
            while cur and cur != '0' and cur not in seen:
                seen.add(cur)
                gid, pid, _ = tfs[cur]
                chain.append(gos.get(gid, '?'))
                cur = pid
            return (chain[-1] if chain else 'Unknown', (lx, ly))

        def local_to_grid(map_script, lx, ly):
            if not map_script or map_script not in map_params:
                return None
            mw, mh2, sx, sy = map_params[map_script]
            cx = (lx / (sx * 0.5) - ly / (sy * 0.5)) * 0.5
            cy = (-lx / (sx * 0.5) - ly / (sy * 0.5)) * 0.5
            return (cx + mw * 0.5, cy + mh2 * 0.5)

        def split_name_and_role(go_name, sname, blk):
            clean_p = re.sub(r'^\[E\]\s*', '', get_yaml_field(blk, 'promptLabel')).strip()
            npc_name = get_yaml_field(blk, 'npcName') or get_yaml_field(blk, 'npcDisplayName')
            role_detail = ''
            if '(' in clean_p and clean_p.endswith(')'):
                base_name, inside = clean_p.rsplit('(', 1)
                display_name = base_name.strip()
                role_detail = inside[:-1].strip()
            else:
                display_name = npc_name if npc_name else (clean_p if clean_p else go_name)

            if sname == 'ShopNPC25D':
                display_name, role, note = npc_name or 'Chủ tiệm tạp hoá', 'Thương nhân / Dịch vụ', 'Bán đồ tiêu hao / vật phẩm tạp hoá'
            elif sname == 'BlacksmithNPC25D':
                display_name, role, note = display_name or 'Thợ rèn', 'Thương nhân / Dịch vụ', 'Bán vũ khí'
            elif sname == 'FarmerNPC25D':
                display_name, role, note = display_name or 'Bác nông dân', 'Thương nhân / Dịch vụ', 'Bán lương thực'
            elif sname == 'GoldShopNPC25D':
                display_name, role, note = display_name or 'Chủ tiệm vàng', 'Thương nhân / Dịch vụ', 'Mua / bán vàng & đổi tiền Fantasia'
            elif sname == 'CaveExpMerchantNPC25D':
                display_name, role, note = display_name or 'Nữ kiếm sĩ Elf', 'Thương nhân / Dịch vụ', 'Bán thuốc tăng XP'
            elif sname == 'PotionMerchantNPC25D':
                display_name, role, note = display_name or 'Thương nhân Thuốc', 'Thương nhân / Dịch vụ', 'Bán bình máu & thể lực (Vàng Fantasia), hỗ trợ gán nhanh [Z]'
            elif sname == 'ArenaLeaderRebeccaNPC25D':
                display_name, role, note = 'Rebecca', 'Thủ lĩnh / Lãnh đạo', 'Sắp xếp trận đấu với các đấu sĩ trong Đấu trường'
            elif sname == 'CityGuardCaptainNPC25D':
                display_name, role, note = 'Đội trưởng Lính gác', 'Đội trưởng / Luyện tập', 'Tương tác để luyện tập chiến đấu'
            elif sname == 'CompanionNPC25D':
                role = 'Đồng hành chiến đấu'
                note = 'Thách đấu thắng để mời đồng hành' if ('Arena' in go_name or 'Darkness' in go_name) else 'Có thể mời đồng hành (tối đa 4 đồng hành)'
            elif sname == 'FollowNPC25D':
                role, note = 'Đồng hành chiến đấu', 'Đi theo hỗ trợ nhân vật chính'
            else:
                low_n = (go_name + ' ' + display_name + ' ' + role_detail).lower()
                if any(k in low_n for k in ['queen', 'leader', 'chief', 'trưởng làng', 'nữ vương', 'nữ chúa', 'thủ lĩnh']):
                    role = 'Thủ lĩnh / Lãnh đạo'
                elif any(k in low_n for k in ['guard', 'vệ binh', 'cận vệ', 'lính gác', 'cấm vệ', 'hộ vệ']):
                    role = 'Lính gác / Vệ binh'
                elif 'spectator' in go_name.lower() or 'khán giả' in low_n:
                    role = 'Khán giả'
                elif role_detail:
                    role = role_detail
                else:
                    role = 'Người dân / Cư dân'
                note = role_detail

            dlg = get_first_list_str(blk, 'dialogueLines') or get_first_list_str(blk, 'greetings')
            if dlg:
                note = f'{note} — {dlg}' if (note and role != role_detail) else dlg
            return display_name, role, (note[:147] + '...' if len(note) > 150 else note)

        npcs, enemies = [], []
        for gid, sname, blk in npc_hits:
            go_name = gos.get(gid, '?')
            root, (lx, ly) = get_root_and_local(gid)
            map_label, world_label, unlock_label, map_script = MAP_INFO.get(root, (root, 'Khác', 'Mở sẵn', None))
            gpos = local_to_grid(map_script, lx, ly)
            pos_str = f'Grid ({gpos[0]:.1f}, {gpos[1]:.1f})\nLocal ({lx:.2f}, {ly:.2f})' if gpos else f'Local ({lx:.2f}, {ly:.2f})'

            sguid, sfid = srs.get(gid, ('', '0'))
            img_path, meta_txt = guid_to_meta.get(sguid, ('', ''))
            rel_sprite = os.path.relpath(img_path, PROJECT_ROOT).replace('\\', '/') if img_path else ''
            thumb_path = make_thumbnail(img_path, meta_txt, sfid, f'sp_{sguid}_{sfid}') if img_path else None

            walk_guid = get_sprite_guid(blk, ('walkSE', 'walkSW', 'walkNE', 'walkNW', 'framesSE', 'framesSW', 'forgeFrames', 'idleSE', 'idleSW', 'idleNE', 'idleNW'))
            walk_path = guid_to_meta.get(walk_guid, ('', ''))[0]
            rel_walk = os.path.relpath(walk_path, PROJECT_ROOT).replace('\\', '/') if walk_path else rel_sprite

            atk_guid = get_sprite_guid(blk, ('attackSE', 'attackSW', 'attackNE', 'attackNW'))
            atk_path = guid_to_meta.get(atk_guid, ('', ''))[0]
            rel_atk = os.path.relpath(atk_path, PROJECT_ROOT).replace('\\', '/') if atk_path else '—'

            if sname == 'WolfEnemy25D':
                enemies.append({
                    'go_name': go_name,
                    'name': get_yaml_field(blk, 'enemyName') or go_name,
                    'type': 'Boss' if get_num_field(blk, 'isBoss', 0) == 1 else 'Quái thường',
                    'map_key': root, 'map': map_label, 'world': world_label, 'pos': pos_str,
                    'hp': get_num_field(blk, 'maxHp', ''),
                    'atk': get_num_field(blk, 'attackDamage', ''),
                    'xp': get_num_field(blk, 'expReward', '') or get_num_field(blk, 'xpReward', ''),
                    'sprite': rel_sprite, 'walk_sprite': rel_walk or '—', 'attack_sprite': rel_atk, 'thumb': thumb_path,
                })
            else:
                dname, role, note = split_name_and_role(go_name, sname, blk)
                npcs.append({
                    'go_name': go_name, 'name': dname, 'role': role,
                    'map_key': root, 'map': map_label, 'world': world_label, 'unlock': unlock_label,
                    'pos': pos_str, 'note': note, 'sprite': rel_sprite,
                    'walk_sprite': rel_walk or '—', 'attack_sprite': rel_atk, 'thumb': thumb_path,
                })

        # Pending Reserve Vault NPCs (skipped automatically once Unity saves FantasiaReserveVaultRoot into SampleScene.unity)
        pending_vault_count = 0
        if not any(r['map_key'] == 'FantasiaReserveVaultRoot' for r in npcs):
            vault_defs = [
                ('Vault_01_SuitSwordGirl', 'Kiếm sĩ Vest Đen', 20.0, 14.0, 'Vault_01_SuitSwordGirlSheet.png', 'Đang tạm nghỉ tại Điện Lưu Trữ — sẵn sàng chuyển sang bản đồ mới bất cứ lúc nào.'),
                ('Vault_02_DarkBobNinja', 'Kunoichi Tóc Ngắn', 26.0, 14.0, 'Vault_02_DarkBobNinjaSheet.png', 'Đang ẩn mình chờ lệnh tại Kho Nhân Vật.'),
                ('Vault_03_BeachShawlGirl', 'Cô gái Khăn Biển', 32.0, 14.0, 'Vault_03_BeachShawlGirlSheet.png', 'Chờ ngày được chuyển ra Bãi Biển Thiên Đường ngắm sóng!'),
                ('Vault_04_BlondeCheerGirl', 'Nữ sinh Tóc Vàng', 38.0, 14.0, 'Vault_04_BlondeCheerGirlSheet.png', 'Xin chào! Tớ đang đứng chờ ở Điện Lưu Trữ nhé.'),
                ('Vault_05_BunnyGirl', 'Cô gái Tai Thỏ', 44.0, 14.0, 'Vault_05_BunnyGirlSheet.png', 'Nơi này rộng rãi và yên tĩnh thật đấy!'),
                ('Vault_06_KimonoGunner', 'Xạ thủ Kimono', 13.0, 29.0, 'Vault_06_KimonoGunnerSheet.png', 'Khẩu súng này lúc nào cũng sẵn sàng nếu cậu cần thêm hỏa lực.'),
                ('Vault_07_AgentGlasses', 'Đặc vụ Đeo Kính', 21.0, 29.0, 'Vault_07_AgentGlassesSheet.png', 'Đang chờ nhiệm vụ mới tại khu lưu trữ phía tây.'),
                ('Vault_08_TwinBladeGirl', 'Song kiếm Tóc Vàng', 13.0, 39.0, 'Vault_08_TwinBladeGirlSheet.png', 'Cứ gọi bất cứ khi nào cậu muốn đưa tớ vào map nào nhé!'),
                ('Vault_09_MafiaLady', 'Nữ tướng Vest Đỏ', 21.0, 39.0, 'Vault_09_MafiaLadySheet.png', 'Không gian này khá tiện để tập hợp toàn bộ nhân sự dự bị.'),
                ('Vault_10_SilverEyepatchKatana', 'Nữ tướng Bịt Mắt', 42.0, 28.0, 'Vault_10_SilverEyepatchKatanaSheet.png', 'Thanh katana này luôn chờ ngày được ra trận.'),
                ('Vault_11_CrimsonSamurai', 'Nữ Samurai Tóc Đỏ', 47.0, 28.0, 'Vault_11_CrimsonSamuraiSheet.png', 'Khi nào có việc cần đến kiếm khách, cứ gọi ta.'),
                ('Vault_12_WhiteRibbonSwimmer', 'Cô gái Nơ Đỏ', 52.0, 28.0, 'Vault_12_WhiteRibbonSwimmerSheet.png', 'Hôm nay trời đẹp thật, khi nào mình ra bãi biển chơi?'),
                ('Vault_13_HornedPinkKatana', 'Song kiếm Sừng Hồng', 42.0, 34.0, 'Vault_13_HornedPinkKatanaSheet.png', 'Hai thanh kiếm của tôi đang nóng lòng muốn thử sức đấy.'),
                ('Vault_14_SilverFanKimono', 'Ca kỹ Cầm Quạt', 47.0, 34.0, 'Vault_14_SilverFanKimonoSheet.png', 'Gió thổi nhẹ qua điện đá cẩm thạch này thật dễ chịu.'),
                ('Vault_15_OrangeFurKimono', 'Tiểu thư Tóc Cam', 52.0, 34.0, 'Vault_15_OrangeFurKimonoSheet.png', 'Xin chào~ Chỗ này rộng rãi thoải mái ghê!'),
                ('Vault_16_BlondeClawElf', 'Chiến binh Móng Vuốt', 42.0, 40.0, 'Vault_16_BlondeClawElfSheet.png', 'Cặp vuốt thép này luôn sẵn sàng ở khu dự bị phía đông.'),
                ('Vault_17_OrangeHornDemon', 'Nữ Quỷ Giáp Đỏ', 47.0, 40.0, 'Vault_17_OrangeHornDemonSheet.png', 'Đang tạm dừng chân tại Điện Lưu Trữ.'),
                ('Vault_18_BlondeGogglesHorn', 'Nữ chiến binh Kính Gió', 52.0, 40.0, 'Vault_18_BlondeGogglesHornSheet.png', 'Cần một chiến binh xung phong thì đừng quên gọi tớ nhé!'),
                ('Vault_19_VioletRibbonMage', 'Tiên nữ Dải Lụa', 22.0, 51.0, 'Vault_19_VioletRibbonMageSheet.png', 'Dải lụa ánh trăng này dẫn lối về mọi vùng đất trong Fantasia.'),
                ('Vault_20_BlondeGreatswordElf', 'Kỵ sĩ Đại Kiếm', 27.0, 53.0, 'Vault_20_BlondeGreatswordElfSheet.png', 'Thanh đại kiếm băng lam luôn trực chiến bên trụ dịch chuyển.'),
                ('Vault_21_DarkShieldKnight', 'Nữ hiệp Khiên Tím', 42.0, 51.0, 'Vault_21_DarkShieldKnightSheet.png', 'Chiếc khiên pha lê này sẽ che chở mọi nhân sự nơi đây.'),
                ('Vault_22_RedBlueGlassesCoat', 'Nữ đặc vụ Kính Đỏ', 20.0, 18.5, 'Vault_22_RedBlueGlassesCoatSheet.png', 'Hồ sơ nhân sự dự bị đã sẵn sàng, cứ điều động bất cứ khi nào cần.'),
                ('Vault_23_SilverDragonCoat', 'Đội trưởng Rồng Vàng', 26.0, 18.5, 'Vault_23_SilverDragonCoatSheet.png', 'Thanh huyết đao và áo khoác rồng vàng này luôn chờ lệnh xuất kích.'),
                ('Vault_24_ElfFlowerSwimmer', 'Tiên nữ Bãi Biển', 32.0, 18.5, 'Vault_24_ElfFlowerSwimmerSheet.png', 'Đang giữ chỗ ở đây, khi nào cần người ra bãi biển thì gọi nhé~'),
                ('Vault_25_PinkCapeKnight', 'Nữ kỵ sĩ Áo Choàng Đỏ', 38.0, 18.5, 'Vault_25_PinkCapeKnightSheet.png', 'Thanh kiếm vàng của ta luôn sáng bóng chờ ngày ra trận.'),
                ('Vault_26_PinkWingDemon', 'Nữ quỷ Cánh Hồng', 44.0, 18.5, 'Vault_26_PinkWingDemonSheet.png', 'Đôi cánh dơi này hơi mỏi vì đợi lệnh rồi đấy nhé.'),
                ('Vault_27_MagentaHornFighter', 'Nữ đấu sĩ Sừng Tím', 23.0, 10.0, 'Vault_27_MagentaHornFighterSheet.png', 'Nếu cần một đấu sĩ cận chiến khỏe khoắn thì nhớ đến ta!'),
                ('Vault_28_SilverBlueHornSamurai', 'Samurai Sừng Xanh', 41.0, 10.0, 'Vault_28_SilverBlueHornSamuraiSheet.png', 'Lưỡi kiếm băng sương luôn tĩnh lặng chờ một trận đấu xứng tầm.'),
                ('Vault_29_SantaCapeGirl', 'Thiếu nữ Giáng Sinh', 18.0, 49.0, 'Vault_29_SantaCapeGirlSheet.png', 'Không khí ở Điện Lưu Trữ lúc nào cũng mát mẻ như mùa đông vậy!'),
                ('Vault_30_VioletHornKnight', 'Hiệp sĩ Sừng Đỏ', 18.0, 54.5, 'Vault_30_VioletHornKnightSheet.png', 'Đại kiếm hắc thiết luôn sẵn sàng chém tan mọi chướng ngại.'),
                ('Vault_31_BlondeWrestler', 'Đô vật Tóc Vàng', 23.0, 55.0, 'Vault_31_BlondeWrestlerSheet.png', 'Muốn so găng ở Đấu trường? Gọi tôi bất cứ lúc nào!'),
                ('Vault_32_BlueElfTrident', 'Nữ elf Đinh Ba', 37.0, 54.5, 'Vault_32_BlueElfTridentSheet.png', 'Cây đinh ba biển sâu này đang chờ ngày rời khỏi kho lưu trữ.'),
                ('Vault_33_BlackKunaiNinja', 'Nữ ninja Kunai', 46.0, 49.0, 'Vault_33_BlackKunaiNinjaSheet.png', 'Kunai trong tay luôn sẵn sàng trở về Mật Ẩn Thôn khi được gọi.'),
                ('Vault_34_BlondeDroneTech', 'Kỹ sư Drone', 46.0, 54.5, 'Vault_34_BlondeDroneTechSheet.png', 'Hệ thống drone hộ vệ đã nạp đầy pin, chờ nhiệm vụ mới!'),
                ('Vault_35_RamHornMage', 'Pháp sư Sừng Cừu', 13.0, 25.0, 'Vault_35_RamHornMageSheet.png', 'Quyền trượng tử tinh này đang giữ gìn ma lực chờ ngày xuất hiện.'),
                ('Vault_36_IceTwinSwordDemon', 'Song kiếm Băng Lam', 21.0, 25.0, 'Vault_36_IceTwinSwordDemonSheet.png', 'Cặp trọng kiếm này nặng lắm đấy, nhớ gọi ta khi gặp đối thủ xứng tầm!'),
                ('Vault_37_PurpleCyberSuit', 'Chiến binh Áo Tím', 13.0, 34.0, 'Vault_37_PurpleCyberSuitSheet.png', 'Giáp cơ động đã sẵn sàng, đang chờ lệnh phân công bản đồ.'),
                ('Vault_38_BlondeCapCommander', 'Chỉ huy Đao Đỏ', 21.0, 34.0, 'Vault_38_BlondeCapCommanderSheet.png', 'Sẵn sàng chỉ huy tuyến đầu ngay khi cậu mở khóa nhiệm vụ mới!'),
                ('Vault_39_DragonTailAxe', 'Chiến binh Đuôi Rồng', 13.0, 43.0, 'Vault_39_DragonTailAxeSheet.png', 'Rìu chiến và chiếc đuôi rồng này hơi nóng tính đấy, cẩn thận nhé.'),
                ('Vault_40_WolfGirlTank', 'Nữ Sói Hoang', 21.0, 43.0, 'Vault_40_WolfGirlTankSheet.png', 'Gừ... Khi nào ra khỏi đây cho tôi chạy nhảy trong rừng với nhé!'),
                ('Vault_41_BunnyWaitress', 'Phục vụ Tai Thỏ', 17.0, 10.0, 'Vault_41_BunnyWaitressSheet.png', 'Quý khách có muốn dùng một ly giải khát trong lúc duyệt nhân sự không?'),
                ('Vault_42_CentipedeBeastGirl', 'Nữ chủ Rết Khổng Lồ', 29.0, 10.0, 'Vault_42_CentipedeBeastGirlSheet.png', 'Đừng ngại bạn đồng hành nhiều chân của ta, nó ngoan lắm đấy.'),
                ('Vault_43_RedDemonSpearQueen', 'Nữ vương Thương Đỏ', 32.0, 10.0, 'Vault_43_RedDemonSpearQueenSheet.png', 'Ta tạm ngự tại chính bắc Điện Lưu Trữ cho đến khi Quỷ Giới gọi tên.'),
                ('Vault_44_WhiteFoxArcher', 'Xạ thủ Cáo Tuyết', 35.0, 10.0, 'Vault_44_WhiteFoxArcherSheet.png', 'Mũi tên lông vũ này sẽ bảo vệ đội hình từ xa ngay khi có lệnh.'),
                ('Vault_45_NavyMikoArcher', 'Miko Cung Thủ', 47.0, 10.0, 'Vault_45_NavyMikoArcherSheet.png', 'Nếu Đền Thờ Miko cần thêm người canh giữ, tôi luôn sẵn lòng đến ngay.'),
                ('Vault_46_PurpleScytheGlasses', 'Sát thủ Lưỡi Liềm', 20.0, 5.5, 'Vault_46_PurpleScytheGlassesSheet.png', 'Lưỡi liềm này luôn bén sẵn sàng chờ mệnh lệnh mới tại khu lưu trữ.'),
                ('Vault_47_FoxFisherGirl', 'Ngư phủ Hồ Ly', 26.0, 5.5, 'Vault_47_FoxFisherGirlSheet.png', 'Hôm nay câu được cả xô bạch tuộc đây, khi nào ra biển chơi nào?'),
                ('Vault_48_CheckeredFlagQueen', 'Nữ hoàng Cờ Đua', 32.0, 5.5, 'Vault_48_CheckeredFlagQueenSheet.png', 'Khi nào mở đường đua mới trong Fantasia nhớ gọi tôi phất cờ xuất phát nhé!'),
                ('Vault_49_PinkWingPistolDemon', 'Nữ quỷ Xạ Thủ', 38.0, 5.5, 'Vault_49_PinkWingPistolDemonSheet.png', 'Đạn đã lên nòng rồi đây, khi nào cần chi viện ở Quỷ Giới cứ gọi!'),
                ('Vault_50_DragonTavernMaid', 'Quản quán Đuôi Rồng', 44.0, 5.5, 'Vault_50_DragonTavernMaidSheet.png', 'Làm một vại bia lạnh rồi chọn nhân sự cho bản đồ tiếp theo nhé!'),
                ('Vault_51_SailorChainsawGirl', 'Nữ sinh Cưa Máy', 59.5, 28.0, 'Vault_51_SailorChainsawGirlSheet.png', 'Đồ nghề dọn dẹp rừng rậm của tớ nổ máy sẵn rồi đấy!'),
                ('Vault_52_MaskedRibbonHero', 'Nữ hiệp Dải Băng', 59.5, 34.0, 'Vault_52_MaskedRibbonHeroSheet.png', 'Công lý luôn chờ đợi ở hành lang phía đông Điện Lưu Trữ!'),
                ('Vault_53_SantaCandyCaneGirl', 'Cô gái Kẹo Giáng Sinh', 59.5, 40.0, 'Vault_53_SantaCandyCaneGirlSheet.png', 'Gậy kẹo ngọt này hợp với Rừng Băng Giá lắm đúng không?'),
                ('Vault_54_CrimsonLabCoat', 'Nhà khoa học Tóc Đỏ', 59.5, 46.0, 'Vault_54_CrimsonLabCoatSheet.png', 'Đang thống kê lại dữ liệu toàn bộ nhân vật dự bị trong đại sảnh.'),
                ('Vault_55_JellyfishBeachGirl', 'Tiên nữ Sứa Biển', 20.0, 59.5, 'Vault_55_JellyfishBeachGirlSheet.png', 'Đôi sứa phát sáng của em rất nhớ làn nước ấm của Bãi Biển Thiên Đường.'),
                ('Vault_56_ReindeerTreeGirl', 'Tuần lộc Noel', 28.0, 59.5, 'Vault_56_ReindeerTreeGirlSheet.png', 'Cây thông Noel đã sẵn sàng mang không khí lễ hội đến bất cứ map nào!'),
                ('Vault_57_OiranKimonoLady', 'Kỹ nữ Kimono Tím', 36.0, 59.5, 'Vault_57_OiranKimonoLadySheet.png', 'Ánh hoa anh đào nơi xứ Nhật hẳn sẽ rất hợp với bộ kimono này.'),
                ('Vault_58_GogglesDesertGirl', 'Thợ săn Sa Mạc', 44.0, 59.5, 'Vault_58_GogglesDesertGirlSheet.png', 'Kính chống cát đã sẵn sàng — khi nào mở vùng đất mới cứ dẫn đường nhé!'),
                ('Vault_59_SproutSpiritNinja', 'Ninja Tinh Linh Mầm', 4.5, 16.0, 'Vault_59_SproutSpiritNinjaSheet.png', 'Hai bé tinh linh mầm này sẽ canh chừng quanh hành lang phía tây.'),
                ('Vault_60_OliveGlaiveKnight', 'Chiến binh Trường Đao', 4.5, 22.0, 'Vault_60_OliveGlaiveKnightSheet.png', 'Trường đao đã mài sắc, khi nào cần giữ cửa cứ gọi ta.'),
                ('Vault_61_DualCannonMaid', 'Pháo thủ Súng Đôi', 4.5, 28.0, 'Vault_61_DualCannonMaidSheet.png', 'Hai khẩu pháo vai đã nạp năng lượng đầy đủ rồi đấy!'),
                ('Vault_62_RedCyberGlasses', 'Đặc vụ Giáp Đỏ', 4.5, 34.0, 'Vault_62_RedCyberGlassesSheet.png', 'Cảm biến chiến thuật hoạt động ổn định tại Điện Lưu Trữ.'),
                ('Vault_63_RedDemonHalberd', 'Nữ quỷ Đại Phủ', 4.5, 40.0, 'Vault_63_RedDemonHalberdSheet.png', 'Thanh đại phủ này nóng lòng muốn trở về Quỷ Giới lắm rồi!'),
                ('Vault_64_BlondeGoldCapeLady', 'Nữ tước Áo Choàng Đen', 4.5, 46.0, 'Vault_64_BlondeGoldCapeLadySheet.png', 'Thật thanh lịch khi dừng chân ở đại sảnh đá cẩm thạch này.'),
                ('Vault_65_PurpleOniPipe', 'Oni Tẩu Thuốc', 4.5, 52.0, 'Vault_65_PurpleOniPipeSheet.png', 'Làm một hơi tẩu ngắm bầu trời lưu trữ cũng thư thái ghê chứ~'),
                ('Vault_66_TealDualPistol', 'Xạ thủ Song Súng', 59.5, 16.0, 'Vault_66_TealDualPistolSheet.png', 'Hai khẩu súng bạc này luôn theo sát lệnh điều động của cậu.'),
                ('Vault_67_BlondeRedCapeHero', 'Nữ siêu nhân Áo Đỏ', 59.5, 22.0, 'Vault_67_BlondeRedCapeHeroSheet.png', 'Bất cứ khi nào thế giới cần người giải cứu, cứ bấm chuông gọi nhé!'),
                ('Vault_68_NavyClawTailcoat', 'Sát thủ Vuốt Thép', 59.5, 52.0, 'Vault_68_NavyClawTailcoatSheet.png', 'Móng vuốt bạc lặng lẽ trực chiến tại góc đông nam.'),
                ('Vault_69_PinkRoninHat', 'Lãng khách Nón Lá', 11.0, 13.0, 'Vault_69_PinkRoninHatSheet.png', 'Dưới vành nón lá này là kiếm khí chờ ngày du ngoạn xứ hoa anh đào.'),
                ('Vault_70_SilverRedRibbon', 'Chiến cơ Tóc Bạc', 53.0, 13.0, 'Vault_70_SilverRedRibbonSheet.png', 'Tôi luôn giữ vị trí sẵn sàng ở tiền sảnh đông bắc.'),
                ('Vault_71_BrownTwinSword', 'Song kiếm Xích Bích', 11.0, 53.0, 'Vault_71_BrownTwinSwordSheet.png', 'Hai lưỡi kiếm đỏ và bạc đã chuẩn bị xong, chờ xuất phát!'),
            ]
            vault_defs_88 = [
                ('Vault_72_PurpleFlameArcher', 'Cung thủ Ma Hỏa', 18.0, 9.0, 'Vault_72_PurpleFlameArcherSheet.png', 'Ngọn lửa tím này luôn sẵn sàng dẫn đường cho mũi tên đêm.'),
                ('Vault_73_CyberBladeGunner', 'Kiếm Xạ Cơ Giáp', 25.0, 9.0, 'Vault_73_CyberBladeGunnerSheet.png', 'Cả kiếm katana lẫn súng năng lượng đều đang ở trạng thái tốt nhất.'),
                ('Vault_74_CrimsonBatNoble', 'Quý tộc Dơi Đỏ', 32.0, 9.0, 'Vault_74_CrimsonBatNobleSheet.png', 'Đại sảnh mở rộng này thật xứng tầm làm nơi nghỉ ngơi cho quý tộc.'),
                ('Vault_75_NavyWhiteAxeGirl', 'Nữ chiến rìu Bạch Y', 39.0, 9.0, 'Vault_75_NavyWhiteAxeGirlSheet.png', 'Cây chiến rìu này có thể chẻ đôi mọi chướng ngại khi cần!'),
                ('Vault_76_CrimsonDaggerDemon', 'Thích khách Sừng Đỏ', 46.0, 9.0, 'Vault_76_CrimsonDaggerDemonSheet.png', 'Cặp dao găm đã tẩm sẵn ma lực tại hành lang phía bắc.'),
                ('Vault_77_OrangeCyberAgent', 'Đặc vụ Tóc Cam', 53.0, 9.0, 'Vault_77_OrangeCyberAgentSheet.png', 'Đang giữ liên lạc sẵn sàng với mọi cổng dịch chuyển trong đại sảnh.'),
                ('Vault_78_MechaWingAxeGirl', 'Cơ giáp Cánh Băng', 60.0, 9.0, 'Vault_78_MechaWingAxeGirlSheet.png', 'Bộ cánh đẩy và đại phủ băng lam sẵn sàng cất cánh!'),
                ('Vault_79_GreenArmorRedSword', 'Kỵ sĩ Kiếm Đỏ', 67.0, 9.0, 'Vault_79_GreenArmorRedSwordSheet.png', 'Lưỡi kiếm đỏ rực này luôn hướng về phía vinh quang.'),
                ('Vault_80_PinkDrillSpearGirl', 'Kỵ binh Thương Xoáy', 20.0, 79.0, 'Vault_80_PinkDrillSpearGirlSheet.png', 'Cây thương bạc này sẵn sàng xung phong mở đường!'),
                ('Vault_81_MechaJetPilot', 'Phi công Phản Lực', 28.0, 79.0, 'Vault_81_MechaJetPilotSheet.png', 'Động cơ phản lực đã kiểm tra xong, xin mời cấp lệnh bay!'),
                ('Vault_82_IceHairKatanaLady', 'Kiếm sĩ Tóc Lam', 36.0, 79.0, 'Vault_82_IceHairKatanaLadySheet.png', 'Lặng lẽ đứng gác phía nam điện đá cẩm thạch.'),
                ('Vault_83_SantaGunnerBikini', 'Xạ thủ Giáng Sinh', 44.0, 79.0, 'Vault_83_SantaGunnerBikiniSheet.png', 'Khẩu pháo quà tặng đã nạp đầy pháo hoa mừng lễ hội!'),
                ('Vault_84_CrimsonAdmiralSword', 'Đô đốc Kiếm Đỏ', 52.0, 79.0, 'Vault_84_CrimsonAdmiralSwordSheet.png', 'Hạm đội lưu trữ luôn giữ đội hình nghiêm chỉnh chờ lệnh tổng tư lệnh.'),
                ('Vault_85_PinkBeretScythe', 'Nữ họa sĩ Lưỡi Liềm', 60.0, 79.0, 'Vault_85_PinkBeretScytheSheet.png', 'Không gian mới rộng mênh mông thế này tha hồ phác thảo bản đồ!'),
                ('Vault_86_BioLabInjector', 'Bác sĩ Sinh Hóa', 68.0, 79.0, 'Vault_86_BioLabInjectorSheet.png', 'Cần thuốc tăng lực hay hồi phục cho cả đội thì cứ ghé quầy của tôi nhé~'),
                ('Vault_87_PurpleOniKanabo', 'Nữ Oni Trùy Tím', 8.0, 22.0, 'Vault_87_PurpleOniKanaboSheet.png', 'Cây trùy tím này nặng phết đấy, cẩn thận đừng đụng vào!'),
                ('Vault_88_CyberMaskTwinTail', 'Nữ hacker Khẩu Trang', 8.0, 30.0, 'Vault_88_CyberMaskTwinTailSheet.png', 'Hệ thống tường lửa quanh kho lưu trữ vẫn an toàn tuyệt đối.'),
                ('Vault_89_CyanMechaKnight', 'Chiến cơ Thanh Lam', 8.0, 38.0, 'Vault_89_CyanMechaKnightSheet.png', 'Giáp thanh lam đã hiệu chuẩn xong, sẵn sàng hộ tống!'),
                ('Vault_90_FloatingSwordMaid', 'Nữ hầu Song Kiếm Hoa', 8.0, 46.0, 'Vault_90_FloatingSwordMaidSheet.png', 'Hai thanh kiếm hoa bay quanh giúp tôi dọn dẹp lẫn bảo vệ chủ nhân.'),
                ('Vault_91_FireScarfBrawler', 'Hỏa quyền Khăn Đỏ', 8.0, 54.0, 'Vault_91_FireScarfBrawlerSheet.png', 'Nắm đấm lửa luôn nóng hổi chờ ngày ra đấu trường!'),
                ('Vault_92_GiantShurikenGirl', 'Kunoichi Đại Phi Tiêu', 8.0, 62.0, 'Vault_92_GiantShurikenGirlSheet.png', 'Phi tiêu bốn cánh sau lưng sẵn sàng phóng đi bất cứ lúc nào.'),
                ('Vault_93_PinkCapTwinSickle', 'Thích khách Song Liềm', 80.0, 22.0, 'Vault_93_PinkCapTwinSickleSheet.png', 'Cặp liềm đỏ này nhanh lắm, có việc gì gấp cứ ới nhé~'),
                ('Vault_94_PinkNunTome', 'Nữ tu Sách Thánh', 80.0, 30.0, 'Vault_94_PinkNunTomeSheet.png', 'Cầu chúc bình an cho toàn bộ những người bạn đang nghỉ nơi Điện Lưu Trữ.'),
                ('Vault_95_BikerJacketKatana', 'Kiếm khách Áo Da', 80.0, 38.0, 'Vault_95_BikerJacketKatanaSheet.png', 'Đang đợi kèo tỉ thí mới ở khu hành lang đông đây.'),
                ('Vault_96_GoldPistolDetective', 'Thám tử Súng Vàng', 80.0, 46.0, 'Vault_96_GoldPistolDetectiveSheet.png', 'Hồ sơ của cả 98 nhân sự dự bị đều nằm gọn trong tay tôi rồi.'),
                ('Vault_97_TrenchCoffeeMedic', 'Điều tra viên Cà Phê', 80.0, 54.0, 'Vault_97_TrenchCoffeeMedicSheet.png', 'Cà phê nóng và ống tiêm hồi sức luôn mang theo bên mình nhé!'),
                ('Vault_98_SageKimonoLady', 'Mỹ nhân Kimono Trắng', 80.0, 62.0, 'Vault_98_SageKimonoLadySheet.png', 'Không khí thanh tịnh ở đây khiến lòng người nhẹ nhõm thật.'),
                ('Vault_99_CrystalGolemFighter', 'Chiến binh Tinh Thạch', 18.0, 13.5, 'Vault_99_CrystalGolemFighterSheet.png', 'Nắm đấm tinh thạch băng và lưỡi kiếm pha lê đã sẵn sàng xung trận!'),
                ('Vault_100_BlueAlienDroneQueen', 'Chỉ huy Drone Bọ', 25.0, 13.5, 'Vault_100_BlueAlienDroneQueenSheet.png', 'Đàn drone cơ giới luôn lượn quanh bảo vệ toàn bộ Điện Lưu Trữ.'),
                ('Vault_101_DualSaberValkyrie', 'Song kiếm Ánh Sáng', 32.0, 13.5, 'Vault_101_DualSaberValkyrieSheet.png', 'Cặp kiếm năng lượng lam sáng sẵn sàng chẻ đôi bóng tối.'),
                ('Vault_102_BlueScouterGunner', 'Xạ thủ Kính Đơn', 39.0, 13.5, 'Vault_102_BlueScouterGunnerSheet.png', 'Kính ngắm điện tử đã khóa mục tiêu ở khoảng cách 500 mét.'),
                ('Vault_103_BlondeOniBiker', 'Nữ Oni Chùy Sắt', 46.0, 13.5, 'Vault_103_BlondeOniBikerSheet.png', 'Muốn thử xem cây chùy gai này nặng bao nhiêu không?'),
                ('Vault_104_CatEarDJGirl', 'Cô gái Tai Mèo DJ', 53.0, 13.5, 'Vault_104_CatEarDJGirlSheet.png', 'Tai nghe sẵn nhạc sôi động rồi — khi nào mở tiệc nhớ gọi tớ nha!'),
                ('Vault_105_CrimsonStaffWarrior', 'Nữ tướng Trường Côn', 60.0, 13.5, 'Vault_105_CrimsonStaffWarriorSheet.png', 'Trường côn bọc vàng này là vũ khí ưa thích nhất của ta.'),
                ('Vault_106_TigerTailOniSamurai', 'Oni Hổ Bạch Y', 67.0, 13.5, 'Vault_106_TigerTailOniSamuraiSheet.png', 'Đuôi hổ trắng và giáp sừng đỏ đang chờ dịp trổ tài ở xứ Anh Đào!'),
                ('Vault_107_PurpleTentacleHammer', 'Nữ quỷ Búa Tạ', 20.0, 75.2, 'Vault_107_PurpleTentacleHammerSheet.png', 'Đừng lo mấy luồng năng lượng tím này nhé, chúng chỉ phụ ta giữ chiếc búa khổng lồ thôi.'),
                ('Vault_108_SportyTowelGirl', 'Vận động viên Tóc Đỏ', 28.0, 75.2, 'Vault_108_SportyTowelGirlSheet.png', 'Tập luyện xong ra Bãi Biển Thiên Đường thư giãn thì tuyệt vời!'),
                ('Vault_109_ChakramBeachDancer', 'Vũ nữ Song Luân', 36.0, 75.2, 'Vault_109_ChakramBeachDancerSheet.png', 'Hai chiếc vòng lửa này xoay nhanh theo từng bước nhảy mùa hè.'),
                ('Vault_110_BlondeCheerPomPom', 'Cổ động viên Tóc Vàng', 44.0, 75.2, 'Vault_110_BlondeCheerPomPomSheet.png', 'Cố lên nào! Đội quân Điện Lưu Trữ luôn ủng hộ cậu!'),
                ('Vault_111_CyborgBrownBrawler', 'Nữ đấu sĩ Cơ Giới', 52.0, 75.2, 'Vault_111_CyborgBrownBrawlerSheet.png', 'Đôi găng thép đã chỉnh lực xong, sẵn sàng so tài!'),
                ('Vault_112_WhiteScarfKunoichi', 'Kunoichi Khăn Tím', 60.0, 75.2, 'Vault_112_WhiteScarfKunoichiSheet.png', 'Nhẫn thuật bạch y nhanh như gió — chờ lệnh từ Làng Ninja!'),
                ('Vault_113_BlueFlameDarkElf', 'Tiên nữ Hỏa Lam', 68.0, 75.2, 'Vault_113_BlueFlameDarkElfSheet.png', 'Ngọn lửa xanh lam quanh ta không đốt cháy đồng đội đâu, yên tâm nhé.'),
                ('Vault_114_SkyBlueCyberSuit', 'Tiên nữ Lam Bướm', 23.0, 4.5, 'Vault_114_SkyBlueCyberSuitSheet.png', 'Đôi cánh bướm trắng trên tóc giúp tôi giữ thăng bằng cực tốt!'),
                ('Vault_115_DarkGreenAdmiral', 'Nữ chỉ huy Bạch Bào', 29.0, 4.5, 'Vault_115_DarkGreenAdmiralSheet.png', 'Đứng tại hàng đầu phía bắc để điểm danh toàn bộ quân đoàn lưu trữ.'),
                ('Vault_116_IceRibbonElf', 'Tinh linh Nơ Băng', 35.0, 4.5, 'Vault_116_IceRibbonElfSheet.png', 'Hơi lạnh băng sương quanh sảnh đá cẩm thạch này hợp với tôi quá!'),
                ('Vault_117_CrimsonSpearMonk', 'Thương thủ Tóc Đỏ', 41.0, 4.5, 'Vault_117_CrimsonSpearMonkSheet.png', 'Khi nào mở cửa sang Trung Nguyên Cổ Đại nhớ cho tôi đi cùng nhé.'),
                ('Vault_118_BrownHairFighter', 'Chiến binh Nâu Bạch', 47.0, 4.5, 'Vault_118_BrownHairFighterSheet.png', 'Giáp nhẹ linh hoạt, sẵn sàng làm tiên phong mọi lúc.'),
                ('Vault_119_WhiteArmorGreatsword', 'Kỵ sĩ Trọng Kiếm', 53.0, 4.5, 'Vault_119_WhiteArmorGreatswordSheet.png', 'Lưỡi trọng kiếm lam ánh thép này đã bảo vệ bao nhiêu trận chiến.'),
                ('Vault_120_BlondeRedMace', 'Đấu sĩ Chùy Nặng', 59.0, 4.5, 'Vault_120_BlondeRedMaceSheet.png', 'Chiếc chùy cơ khí này đập nát giáp nặng chỉ bằng một cú!'),
                ('Vault_121_SantaSackGlasses', 'Tuần lộc Túi Quà', 65.0, 4.5, 'Vault_121_SantaSackGlassesSheet.png', 'Trong túi quà lớn này đầy ắp trang bị dự phòng cho cả đội đấy~'),
                ('Vault_122_PurpleShortDagger', 'Sát thủ Tóc Tím', 23.0, 83.5, 'Vault_122_PurpleShortDaggerSheet.png', 'Dao găm nhỏ nhưng ra đòn nhanh và chính xác lắm đấy.'),
                ('Vault_123_SilverGoldKatana', 'Kiếm sĩ Giáp Vàng', 30.0, 83.5, 'Vault_123_SilverGoldKatanaSheet.png', 'Dải khăn xanh ngọc và đôi găng vàng là dấu ấn của riêng tôi.'),
                ('Vault_124_NavyWhipOfficer', 'Sĩ quan Roi Da', 37.0, 83.5, 'Vault_124_NavyWhipOfficerSheet.png', 'Tất cả nhân sự dự bị giữ đúng hàng lối nhé!'),
                ('Vault_125_PastelBladeCyber', 'Đặc vụ Cầu Vồng', 44.0, 83.5, 'Vault_125_PastelBladeCyberSheet.png', 'Thanh đao ánh hồng này vừa đẹp mắt vừa cực kỳ sắc bén.'),
                ('Vault_126_BlondeBlueKatana', 'Kiếm khách Lam Bạch', 51.0, 83.5, 'Vault_126_BlondeBlueKatanaSheet.png', 'Song kiếm luôn tĩnh lặng chờ ngày được triệu hồi ra trận.'),
                ('Vault_127_PinkBunnyElf', 'Thỏ ngọc Tai Hồng', 58.0, 83.5, 'Vault_127_PinkBunnyElfSheet.png', 'Đôi tai hồng này nghe thấy hết tiếng bước chân từ phía trụ dịch chuyển!'),
                ('Vault_128_RedDemonHeartSpear', 'Nữ hầu Quỷ Đỏ', 65.0, 83.5, 'Vault_128_RedDemonHeartSpearSheet.png', 'Cây thương hình trái tim này sẵn sàng phục vụ ở Quỷ Giới bất cứ lúc nào.'),
                ('Vault_129_BunnyHelmetRifle', 'Xạ thủ Tai Thỏ', 12.5, 22.0, 'Vault_129_BunnyHelmetRifleSheet.png', 'Khẩu súng trường năng lượng lam đã hiệu chỉnh tầm bắn.'),
                ('Vault_130_PurpleSuitKatana', 'Kunoichi Áo Tím', 12.5, 29.0, 'Vault_130_PurpleSuitKatanaSheet.png', 'Bộ giáp tím này nhẹ nhàng và rất dễ di chuyển trong đêm.'),
                ('Vault_131_BlackWhiteHairKatana', 'Song sắc Kiếm Sĩ', 12.5, 36.0, 'Vault_131_BlackWhiteHairKatanaSheet.png', 'Một nửa tóc đen, một nửa bạch kim — cân bằng giữa ngày và đêm.'),
                ('Vault_132_BlondeChainOfficer', 'Đội trưởng Roi Xích', 12.5, 43.0, 'Vault_132_BlondeChainOfficerSheet.png', 'Roi xích bạc sẵn sàng giữ trật tự cho cả khu Tây!'),
                ('Vault_133_DarkSheerAgent', 'Mỹ nữ Bóng Đêm', 12.5, 50.0, 'Vault_133_DarkSheerAgentSheet.png', 'Nhiệm vụ mật nào cần thực hiện cứ giao cho tôi.'),
                ('Vault_134_OrangeYellowPuffer', 'Đấu sĩ Áo Vàng', 12.5, 57.0, 'Vault_134_OrangeYellowPufferSheet.png', 'Áo khoác vàng này ấm áp lắm, đi Rừng Băng Giá cũng chẳng ngại!'),
                ('Vault_135_SilverBobRifle', 'Lính đặc nhiệm Bạch Y', 12.5, 64.0, 'Vault_135_SilverBobRifleSheet.png', 'Súng trường tiêu chuẩn sẵn sàng yểm trợ mọi đội hình.'),
                ('Vault_136_SilverBunTattoo', 'Tiên nữ Búi Bạc', 75.5, 22.0, 'Vault_136_SilverBunTattooSheet.png', 'Đang tạm dừng chân ở hành lang đông Điện Lưu Trữ nhé.'),
                ('Vault_137_MintTwinSword', 'Song kiếm Tóc Ngọc', 75.5, 29.0, 'Vault_137_MintTwinSwordSheet.png', 'Cặp song kiếm sau lưng luôn sẵn sàng theo cậu ra trận.'),
                ('Vault_138_HeteroDaggerGirl', 'Sát thủ Dị Sắc', 75.5, 36.0, 'Vault_138_HeteroDaggerGirlSheet.png', 'Ánh mắt hai màu nhìn xuyên cả màn sương đêm đấy.'),
                ('Vault_139_RedScarfBrawler', 'Nữ hiệp Khăn Đỏ', 75.5, 43.0, 'Vault_139_RedScarfBrawlerSheet.png', 'Chiếc khăn đỏ này luôn tung bay mỗi khi tớ xung phong!'),
                ('Vault_140_DarkBraidChakram', 'Vũ nữ Song Luân Lam', 75.5, 50.0, 'Vault_140_DarkBraidChakramSheet.png', 'Khi nào mở cửa sang Sa Mạc Hoàng Kim nhớ gọi tớ nha~'),
                ('Vault_141_RaceFlagQueen', 'Nữ hoàng Cờ Đua', 75.5, 57.0, 'Vault_141_RaceFlagQueenSheet.png', 'Sẵn sàng phất cờ xuất phát cho cả đội hình!'),
                ('Vault_142_OrangeVampireLady', 'Nữ quý tộc Huyết Y', 75.5, 64.0, 'Vault_142_OrangeVampireLadySheet.png', 'Không khí ở khu dự trữ này rất hợp với ta đấy.'),
                ('Vault_143_BlondeBoStaff', 'Võ sư Trường Côn', 70.5, 26.0, 'Vault_143_BlondeBoStaffSheet.png', 'Đường côn của tớ lúc nào cũng dứt khoát và gọn gàng!'),
                ('Vault_144_StarMoonIdol', 'Thần tượng Ánh Sao', 70.5, 36.0, 'Vault_144_StarMoonIdolSheet.png', 'Cần một ca sĩ khuấy động Quán Bar Vũ Trường thì cứ gọi em nhé~'),
                ('Vault_145_AngelBunnyGuitar', 'Thiên thần Tai Thỏ', 70.5, 46.0, 'Vault_145_AngelBunnyGuitarSheet.png', 'Để tôi đệm một khúc guitar thánh ca thật êm cho cả sảnh nhé!'),
                ('Vault_146_SpikyCapeBaton', 'Hiệp khách Áo Choàng', 70.5, 56.0, 'Vault_146_SpikyCapeBatonSheet.png', 'Chiếc gậy gỗ này tuy đơn giản nhưng đánh rất chắc tay!'),
                ('Vault_147_BlueDressWaitress', 'Phục vụ Tóc Vàng', 3.5, 18.0, 'Vault_147_BlueDressWaitressSheet.png', 'Quý khách có muốn dùng một ly cocktail xanh mát lạnh không ạ?'),
                ('Vault_148_FoxCyberLauncher', 'Xạ thủ Cáo Cơ Giới', 3.5, 26.0, 'Vault_148_FoxCyberLauncherSheet.png', 'Pháo phóng tên lửa đã khóa mục tiêu, sẵn sàng yểm trợ cả đội!'),
                ('Vault_149_RaceSignGirl', 'Người mẫu Đường Đua', 3.5, 34.0, 'Vault_149_RaceSignGirlSheet.png', 'Biển số 69 đã sẵn sàng — khi nào khai mạc đường đua nhớ gọi em nha!'),
                ('Vault_150_PinkCardiganDagger', 'Kiếm khách Áo Hồng', 3.5, 42.0, 'Vault_150_PinkCardiganDaggerSheet.png', 'Con dao găm bạc này trông nhẹ vậy thôi chứ sắc lắm đấy.'),
                ('Vault_151_WhiteSamuraiKunoichi', 'Kunoichi Bạch Phát', 3.5, 50.0, 'Vault_151_WhiteSamuraiKunoichiSheet.png', 'Cặp song đao huyết anh luôn sẵn sàng xuất kích khi có lệnh.'),
                ('Vault_152_BlueDemonSpear', 'Ma nữ Lam Sừng', 3.5, 58.0, 'Vault_152_BlueDemonSpearSheet.png', 'Ngọn lửa xanh trên mắt ta soi thấu cả bóng tối của Quỷ Giới.'),
                ('Vault_153_DualPistolAgent', 'Đặc vụ Song Súng', 3.5, 66.0, 'Vault_153_DualPistolAgentSheet.png', 'Hai khẩu súng bạc đã lên đạn, chờ lệnh điều động tiếp theo!'),
                ('Vault_154_GreenKimonoRifle', 'Nữ hiệp Kimono Lục', 84.5, 18.0, 'Vault_154_GreenKimonoRifleSheet.png', 'Vừa cầm súng trường vừa đeo đoản đao thì chẳng ngán đối thủ nào.'),
                ('Vault_155_BlueHornBlonde', 'Long nữ Sừng Lam', 84.5, 26.0, 'Vault_155_BlueHornBlondeSheet.png', 'Cặp sừng lam này là dấu ấn của gia tộc rồng cổ đại đấy.'),
                ('Vault_156_HoodedCloakSpear', 'Thương thủ Áo Choàng', 84.5, 34.0, 'Vault_156_HoodedCloakSpearSheet.png', 'Chiếc áo choàng tím này giúp tôi ẩn mình lặng lẽ giữa hành lang đá.'),
                ('Vault_157_GreenSniperRadar', 'Xạ thủ Bắn Tỉa', 84.5, 42.0, 'Vault_157_GreenSniperRadarSheet.png', 'Khẩu súng bắn tỉa gắn radar đã quét sạch toàn bộ vùng trời quanh đây.'),
                ('Vault_158_PinkMechaGauntlet', 'Cơ giáp Cự Quyền', 84.5, 50.0, 'Vault_158_PinkMechaGauntletSheet.png', 'Đôi găng cơ giáp lam quang này đủ sức nghiền nát cả tường thành!'),
                ('Vault_159_FireOrbKatana', 'Kiếm sĩ Hỏa Cầu', 84.5, 58.0, 'Vault_159_FireOrbKatanaSheet.png', 'Ngọn lửa trên tay trái và thanh katana tay phải luôn hòa làm một.'),
                ('Vault_160_PinkStaffCrossMage', 'Pháp sư Thánh Thập', 84.5, 66.0, 'Vault_160_PinkStaffCrossMageSheet.png', 'Những thập tự bay quanh sẽ bảo vệ đồng đội khi chúng ta xuất kích.'),
                ('Vault_161_IceWhipCoatGirl', 'Nữ hiệp Roi Băng', 14.0, 70.5, 'Vault_161_IceWhipCoatGirlSheet.png', 'Cây roi sương giá này linh hoạt lắm, đối thủ không kịp trở tay đâu!'),
                ('Vault_162_VioletArmorKatana', 'Kiếm sĩ Giáp Lam', 19.0, 70.5, 'Vault_162_VioletArmorKatanaSheet.png', 'Đang rèn lại kiếm thuật tại khu sảnh nam Điện Lưu Trữ.'),
                ('Vault_163_SuitPistolDagger', 'Đặc vụ Hắc Y', 24.0, 70.5, 'Vault_163_SuitPistolDaggerSheet.png', 'Súng ngắn và dao găm — đủ cho mọi nhiệm vụ mật!'),
                ('Vault_164_MintHairMaid', 'Nữ hầu Tóc Ngọc', 64.0, 70.5, 'Vault_164_MintHairMaidSheet.png', 'Chủ nhân cần dọn dẹp hay pha trà ở sảnh lưu trữ cứ gọi em nhé~'),
                ('Vault_165_PurpleHoodRedDagger', 'Sát thủ Song Đao Đỏ', 69.0, 70.5, 'Vault_165_PurpleHoodRedDaggerSheet.png', 'Hai lưỡi dao huyết ngọc luôn lặng lẽ chờ hiệu lệnh.'),
                ('Vault_166_OrangeRapierCaptain', 'Nữ đội trưởng Kiếm Tây', 74.0, 70.5, 'Vault_166_OrangeRapierCaptainSheet.png', 'Thanh kiếm lễ phục này luôn hướng về phía công lý và danh dự!'),
                ('Vault_167_RedPonytailTwinKatana', 'Song kiếm Xích Phát', 3.5, 10.0, 'Vault_167_RedPonytailTwinKatanaSheet.png', 'Trực canh góc tây bắc để chào đón bất cứ ai ghé thăm Điện Lưu Trữ!'),
                ('Vault_168_TealBunLabCoat', 'Nữ bác sĩ Bạch Y', 3.5, 74.0, 'Vault_168_TealBunLabCoatSheet.png', 'Nếu bệnh viện thiếu nhân sự trực ca thì cứ chuyển tôi sang nhé!'),
                ('Vault_169_PurpleEyepatchButler', 'Quản gia Bịt Mắt', 18.0, 18.0, 'Vault_169_PurpleEyepatchButlerSheet.png', 'Quản gia luôn sẵn sàng phụng sự và bảo vệ toàn bộ Điện Lưu Trữ.'),
                ('Vault_170_BlondeBlueBride', 'Cô dâu Hoa Lam', 23.0, 18.0, 'Vault_170_BlondeBlueBrideSheet.png', 'Bó hoa lam này giữ sắc tươi lâu thật đấy, cả trong đại sảnh đá cẩm thạch!'),
                ('Vault_171_OrangeGlowBatGirl', 'Nữ quái Gậy Lam', 62.5, 18.0, 'Vault_171_OrangeGlowBatGirlSheet.png', 'Chiếc gậy phát sáng này gõ một phát là tỉnh ngủ ngay đấy nhé~'),
                ('Vault_172_OrangeStrawHatRonin', 'Lãng khách Nón Đen', 67.5, 18.0, 'Vault_172_OrangeStrawHatRoninSheet.png', 'Đang tạm nghỉ chân dưới vành nón lá chờ ngày về xứ hoa anh đào.'),
                ('Vault_173_WhiteRedSamurai', 'Samurai Bạch Vũ', 84.5, 10.0, 'Vault_173_WhiteRedSamuraiSheet.png', 'Bộ giáp trắng viền đỏ này luôn giữ danh dự của gia tộc nơi góc đông bắc.'),
                ('Vault_174_PurpleRedClawKatana', 'Hắc kiếm Vuốt Đỏ', 84.5, 74.0, 'Vault_174_PurpleRedClawKatanaSheet.png', 'Bàn tay vuốt huyết và thanh katana luôn sẵn sàng canh gác khu đông nam.'),
                ('Vault_175_PinkBunnySantaSword', 'Thỏ Giáng Sinh Kiếm Sĩ', 10.0, 74.0, 'Vault_175_PinkBunnySantaSwordSheet.png', 'Đôi tai thỏ đỏ luôn trực chiến chào đón mùa tuyết ở Rừng Băng Giá!'),
                ('Vault_176_DarkElfSwordSuit', 'Hắc tiên Kiếm Sĩ', 10.0, 8.0, 'Vault_176_DarkElfSwordSuitSheet.png', 'Đứng canh khu tây bắc Điện Lưu Trữ — khi nào cần hộ vệ cứ gọi.'),
                ('Vault_177_RedCloakHoodDagger', 'Thích khách Mũ Trùm', 74.0, 8.0, 'Vault_177_RedCloakHoodDaggerSheet.png', 'Chiếc áo choàng lót đỏ này luôn ẩn hiện giữa góc đông bắc đại sảnh.'),
                ('Vault_178_CowboyMaskRevolver', 'Xạ thủ Cao Bồi', 78.0, 10.0, 'Vault_178_CowboyMaskRevolverSheet.png', 'Khẩu súng lục bạc đã nạp đầy đạn, chờ lệnh xuất phát sang miền sa mạc!'),
                ('Vault_179_BlondeWhiteArmorKatana', 'Kỵ sĩ Bạch Giáp', 8.0, 12.0, 'Vault_179_BlondeWhiteArmorKatanaSheet.png', 'Bộ giáp trắng viền lam này luôn giữ vững lời thề hiệp sĩ.'),
                ('Vault_180_CyclopsMechaCrescentAxe', 'Cơ giáp Nguyệt Phủ', 72.0, 12.0, 'Vault_180_CyclopsMechaCrescentAxeSheet.png', 'Cảm biến quang học hoạt động 100%, đại phủ nguyệt luân đã sẵn sàng.'),
                ('Vault_181_PinkFestivalUmbrella', 'Thiếu nữ Lễ Hội', 12.0, 14.0, 'Vault_181_PinkFestivalUmbrellaSheet.png', 'Chiếc ô lễ hội khổng lồ này luôn sẵn sàng đi trẩy hội ở xứ Nhật!'),
                ('Vault_182_TanCyberGreenSuit', 'Chiến binh Thanh Lục', 76.0, 14.0, 'Vault_182_TanCyberGreenSuitSheet.png', 'Trang phục cơ động nhẹ nhàng giúp tôi chạy quanh sảnh cực nhanh.'),
                ('Vault_183_WhitePonytailCrimsonKatana', 'Kiếm nữ Huyết Anh', 82.0, 14.0, 'Vault_183_WhitePonytailCrimsonKatanaSheet.png', 'Thanh kiếm đỏ này luôn lặng lẽ chờ một đối thủ xứng tầm.'),
                ('Vault_184_WhiteBobRedJacketBunny', 'Cô thỏ Áo Đỏ', 10.0, 18.0, 'Vault_184_WhiteBobRedJacketBunnySheet.png', 'Đang tạm nghỉ chân ở khu tây bắc — tối ghé quán bar vũ trường chơi nhé!'),
                ('Vault_185_BlondeGlassesRoseBunny', 'Thỏ hồng Đeo Kính', 72.0, 18.0, 'Vault_185_BlondeGlassesRoseBunnySheet.png', 'Bông hồng đỏ trên tóc và đôi kính này hợp với không khí quý phái ở đây quá!'),
                ('Vault_186_PurpleFurFanDemon', 'Nữ yêu Quạt Tím', 78.0, 18.0, 'Vault_186_PurpleFurFanDemonSheet.png', 'Chiếc quạt gấm này phẩy nhẹ là tan hết mệt mỏi rồi.'),
                ('Vault_187_OrangeDualBlaster', 'Xạ thủ Trọng Pháo Cam', 28.0, 28.0, 'Vault_187_OrangeDualBlasterSheet.png', 'Cặp trọng pháo cầm tay vẫn còn bốc khói từ trận tập luyện vừa rồi!'),
                ('Vault_188_RedHornDualGunner', 'Nữ quỷ Sừng Đen', 60.0, 28.0, 'Vault_188_RedHornDualGunnerSheet.png', 'Đạn đã lên nòng — cần hỏa lực chi viện cứ gọi tôi!'),
                ('Vault_189_BlondeUniformGirl', 'Nữ sinh Tóc Vàng', 22.0, 30.0, 'Vault_189_BlondeUniformGirlSheet.png', 'Xin chào! Tớ đang đứng chờ ở khu sảnh tây Điện Lưu Trữ.'),
                ('Vault_190_MagentaClawSuit', 'Sát thủ Vuốt Tím', 64.0, 30.0, 'Vault_190_MagentaClawSuitSheet.png', 'Bộ vuốt thép sáng bóng này chưa từng biết trượt mục tiêu.'),
                ('Vault_191_BlondeTeacherWand', 'Cô giáo Tóc Vàng', 26.0, 32.0, 'Vault_191_BlondeTeacherWandSheet.png', 'Mọi người trong Điện Lưu Trữ giữ trật tự và ngay ngắn nhé!'),
                ('Vault_192_OrangeRedBunny', 'Cô thỏ Tóc Cam', 60.0, 34.0, 'Vault_192_OrangeRedBunnySheet.png', 'Cần một gương mặt tươi tắn đón khách thì nhớ gọi em nha~'),
                ('Vault_193_SnowDualSwordKnight', 'Kỵ sĩ Băng Tuyết', 66.0, 34.0, 'Vault_193_SnowDualSwordKnightSheet.png', 'Song kiếm và giáp trắng băng lam đã sẵn sàng trở về Rừng Băng Giá.'),
                ('Vault_194_OrangeFireOrbBlade', 'Hỏa kiếm Tóc Cam', 62.0, 56.0, 'Vault_194_OrangeFireOrbBladeSheet.png', 'Quả cầu ánh sáng này luôn dẫn lối qua những hang động tối.'),
                ('Vault_195_TealCoatCrimsonSword', 'Kiếm sĩ Huyết Nhận', 66.0, 58.0, 'Vault_195_TealCoatCrimsonSwordSheet.png', 'Cặp trọng kiếm đỏ rực này luôn sẵn sàng chờ nhiệm vụ mới.'),
                ('Vault_196_CrimsonCapWhipOfficer', 'Nữ sĩ quan Roi Da', 22.0, 60.0, 'Vault_196_CrimsonCapWhipOfficerSheet.png', 'Khu sảnh nam này do tôi phụ trách giữ kỷ luật!'),
                ('Vault_197_NavyBraidPistolMaid', 'Nữ hầu Xạ Thủ', 64.0, 62.0, 'Vault_197_NavyBraidPistolMaidSheet.png', 'Dọn dẹp và bảo vệ chủ nhân đều nằm trong phạm vi phục vụ của em.'),
                ('Vault_198_BrunetteGreenSuit', 'Đặc vụ Áo Lục', 66.0, 66.0, 'Vault_198_BrunetteGreenSuitSheet.png', 'Trang bị gọn nhẹ, sẵn sàng nhận lệnh bất cứ lúc nào.'),
                ('Vault_199_OrangeElfRapier', 'Nữ elf Kiếm Tây', 10.0, 4.0, 'Vault_199_OrangeElfRapierSheet.png', 'Thanh kiếm mảnh và bộ giáp tím hoàng gia đã sẵn sàng hộ tống!'),
                ('Vault_200_NavyBobDualKunai', 'Kunoichi Song Kunai', 74.0, 4.0, 'Vault_200_NavyBobDualKunaiSheet.png', 'Song kunai thép luôn lặng lẽ trực chiến phía đông bắc đại sảnh.'),
                ('Vault_201_WhiteElfOrbStaff', 'Tiên nữ Trượng Cầu', 14.0, 6.0, 'Vault_201_WhiteElfOrbStaffSheet.png', 'Quả cầu thủy tinh lam này cảm ứng được mọi dòng ma lực quanh đây.'),
                ('Vault_202_BrownMaskHoodie', 'Hacker Áo Khoác Đen', 78.0, 6.0, 'Vault_202_BrownMaskHoodieSheet.png', 'Thiết bị liên lạc đỏ trong tay luôn kết nối thẳng đến trụ dịch chuyển.'),
                ('Vault_203_BlueCapCheckeredFlag', 'Cổ động Cờ Tím', 4.0, 14.0, 'Vault_203_BlueCapCheckeredFlagSheet.png', 'Cờ ca-rô tím sẵn sàng phất hiệu lệnh xuất phát!'),
                ('Vault_204_OrangeCapYellowJacket', 'Cô gái Áo Vàng', 14.0, 18.0, 'Vault_204_OrangeCapYellowJacketSheet.png', 'Hôm nay nắng đẹp quá, dạo quanh Điện Lưu Trữ thư giãn thôi~'),
                ('Vault_205_BlueBunGalaDress', 'Quý cô Dạ Hội Lam', 28.0, 18.0, 'Vault_205_BlueBunGalaDressSheet.png', 'Bộ đầm dạ hội xanh này hợp với buổi tiệc ở Quán Bar Vũ Trường lắm đấy.'),
                ('Vault_206_OrangeFireArmorOrb', 'Hỏa vệ Song Cầu', 4.0, 22.0, 'Vault_206_OrangeFireArmorOrbSheet.png', 'Đôi cầu lửa luôn quay quanh hộ vệ người giữ cổng!'),
                ('Vault_207_SilverPurpleNobleWand', 'Nữ tước Quyền Trượng', 18.0, 22.0, 'Vault_207_SilverPurpleNobleWandSheet.png', 'Đại sảnh đá cẩm thạch này thật xứng tầm làm nơi tụ họp.'),
                ('Vault_208_SilverGreenBunnyMecha', 'Cơ giáp Thỏ Lục', 68.0, 22.0, 'Vault_208_SilverGreenBunnyMechaSheet.png', 'Cánh năng lượng xanh ngọc giúp tôi di chuyển nhẹ như lông hồng!'),
                ('Vault_209_PinkSunsetRuffleSkirt', 'Ca sĩ Hoàng Hôn', 84.0, 22.0, 'Vault_209_PinkSunsetRuffleSkirtSheet.png', 'Mái tóc ánh hoàng hôn này rất hợp với ánh đèn sân khấu!'),
                ('Vault_210_PinkVisorCheckeredFlag', 'Người dẫn Cờ Đỏ', 8.0, 26.0, 'Vault_210_PinkVisorCheckeredFlagSheet.png', 'Sẵn sàng vẫy cờ mở màn mọi giải đấu tại Đấu Trường!'),
                ('Vault_211_BlondeFlowerSwordCoat', 'Kiếm hoa Bạch Y', 80.0, 26.0, 'Vault_211_BlondeFlowerSwordCoatSheet.png', 'Nhành hoa vàng luôn tỏa hương nhẹ quanh hành lang phía đông.'),
                ('Vault_212_BlondeGreenArmorKatana', 'Kỵ sĩ Giáp Lục', 4.0, 30.0, 'Vault_212_BlondeGreenArmorKatanaSheet.png', 'Bộ giáp lục bảo và thanh kiếm bạc luôn sẵn sàng xuất trận!'),
                ('Vault_213_BlackBeretSniper', 'Xạ thủ Mũ Nồi Đen', 38.0, 38.0, 'Vault_213_BlackBeretSniperSheet.png', 'Khẩu súng bắn tỉa đã căn chỉnh xong — mục tiêu ở đâu cứ chỉ tọa độ.'),
                ('Vault_214_SilverBeretBazooka', 'Pháo thủ Mũ Nồi Bạc', 43.0, 38.0, 'Vault_214_SilverBeretBazookaSheet.png', 'Khẩu đại pháo này hơi nặng một chút, nhưng nổ cực kỳ uy lực đấy!'),
                ('Vault_215_BeigeBeretOfficer', 'Nữ sĩ quan Mũ Nồi', 48.0, 38.0, 'Vault_215_BeigeBeretOfficerSheet.png', 'Để tôi chăm sóc và giữ tinh thần cho cả đội ở Điện Lưu Trữ nhé~'),
                ('Vault_216_HardhatRoboHound', 'Kỹ sư Chó Cơ Giới', 8.0, 68.0, 'Vault_216_HardhatRoboHoundSheet.png', 'Công trình nào cần xây hay sửa chữa, tôi và bé chó máy sẵn sàng nhận thầu!'),
                ('Vault_217_CapMechanicDrone', 'Thợ máy Drone Bạc', 12.0, 82.0, 'Vault_217_CapMechanicDroneSheet.png', 'Cần dựng căn cứ hay bảo trì trang bị? Giao hết cho tôi và chiếc drone này!'),
                ('Vault_218_BlueCapCapeOfficer', 'Trưởng tàu Áo Choàng Lam', 40.0, 53.0, 'Vault_218_BlueCapCapeOfficerSheet.png', 'Xin chào! Bạn có muốn dùng một viên kẹo dâu trong lúc dạo quanh đại sảnh không?'),
                ('Vault_219_SilverDualPistolOfficer', 'Cảnh vệ Song Súng Bạc', 45.0, 53.0, 'Vault_219_SilverDualPistolOfficerSheet.png', 'Đừng coi thường tôi nha — tôi giữ an ninh tuyến tuần tra cực kỳ chuyên nghiệp đấy!'),
                ('Vault_220_SilverBlueConductor', 'Điều phối viên Áo Lam', 50.0, 53.0, 'Vault_220_SilverBlueConductorSheet.png', 'Lịch trình điều động nhân sự hôm nay đã được tôi kiểm tra đầy đủ trong sổ tay.'),
                ('Vault_221_RedHelmetRocketeer', 'Pháo thủ Mũ Đỏ', 53.0, 58.0, 'Vault_221_RedHelmetRocketeerSheet.png', 'Hộp đạn và ống phóng hỏa tiễn đã nạp đầy — sẵn sàng chi viện hỏa lực hạng nặng!'),
                ('Vault_222_SilverTwinTailCannon', 'Trọng pháo Tóc Bạc', 80.0, 70.0, 'Vault_222_SilverTwinTailCannonSheet.png', 'Khẩu trọng pháo này bắn một phát là rung chuyển cả chiến trường đấy nhé!'),
                ('Vault_223_StarryCrownDiva', 'Nữ thần Vương Miện Sao', 75.0, 76.0, 'Vault_223_StarryCrownDivaSheet.png', 'Xin hãy lắng nghe khúc ca ngân vang giữa đại sảnh ánh sao này.'),
                ('Vault_224_PinkPopDivaMic', 'Ca sĩ Tóc Hồng', 77.0, 84.0, 'Vault_224_PinkPopDivaMicSheet.png', 'Micro đã sẵn sàng — khi nào mở sân khấu âm nhạc lớn thì gọi tôi đầu tiên nhé!'),
                ('Vault_225_BlueStageIdolMic', 'Thần tượng Sân Khấu Lam', 44.0, 68.0, 'Vault_225_BlueStageIdolMicSheet.png', 'Một bản tình ca dịu êm sẽ khiến cả Điện Lưu Trữ rạng rỡ hơn nhiều đấy~'),
                ('Vault_226_NavyCapTwinTailOfficer', 'Cảnh sát Mũ Xanh', 52.0, 36.0, 'Vault_226_NavyCapTwinTailOfficerSheet.png', 'Cảnh sát tuần tra có mặt! Đường đi trong Điện Lưu Trữ hôm nay thông thoáng tuyệt đối!'),
                ('Vault_227_GoldVisorCatRifle', 'Xạ thủ Tai Mèo Vàng', 56.0, 36.0, 'Vault_227_GoldVisorCatRifleSheet.png', 'Kính ngắm quang học đã kích hoạt — cần yểm trợ tầm xa cứ gọi tôi.'),
                ('Vault_228_OliveVisorShotgunner', 'Chiến binh Kính Bạc', 50.0, 42.0, 'Vault_228_OliveVisorShotgunnerSheet.png', 'Khẩu súng trường chiến thuật này luôn sẵn sàng mở đường trong mọi địa hình.'),
                ('Vault_229_DualAntennaCommando', 'Biệt kích Ăng-ten Đôi', 52.0, 70.0, 'Vault_229_DualAntennaCommandoSheet.png', 'Tín hiệu liên lạc ổn định — tiểu đội biệt kích chờ lệnh điều động.'),
                ('Vault_230_PinkGoldArmorTrooper', 'Giáp binh Tóc Hồng Vàng', 8.0, 78.0, 'Vault_230_PinkGoldArmorTrooperSheet.png', 'Bộ giáp vàng đen tăng cường này chống chịu hỏa lực tốt lắm đấy!'),
                ('Vault_231_TacticalSupplyMedic', 'Quân y Hộp Tiếp Tế', 80.0, 76.0, 'Vault_231_TacticalSupplyMedicSheet.png', 'Hai vali thuốc men và vật tư tiếp tế luôn sẵn sàng hỗ trợ cả đội hình!'),
                ('Vault_232_SharkMaskNVGTrooper', 'Đặc nhiệm Kính Đêm', 32.0, 78.0, 'Vault_232_SharkMaskNVGTrooperSheet.png', 'Kính nhìn đêm đã bật chế độ tác chiến — bóng tối chẳng thể che giấu mục tiêu nào.'),
                ('Vault_233_GoldVisorShieldTrooper', 'Lính Khiên Kính Vàng', 40.0, 80.0, 'Vault_233_GoldVisorShieldTrooperSheet.png', 'Khiên chống đạn sau lưng sẵn sàng che chắn cho cả đội hình tuyến đầu!'),
                ('Vault_234_CyanReconRailgunner', 'Trinh sát Súng Điện Từ', 48.0, 80.0, 'Vault_234_CyanReconRailgunnerSheet.png', 'Khẩu súng điện từ tầm xa đã khóa tọa độ — sẵn sàng yểm trợ chính xác tuyệt đối.'),
                ('Vault_235_DesertBeltMGHeavy', 'Trọng liên Giáp Cát', 56.0, 78.0, 'Vault_235_DesertBeltMGHeavySheet.png', 'Băng đạn súng máy đã nạp đầy — sẵn sàng áp chế hỏa lực mọi mặt trận!'),
            ]
            # Core #1..#71 shifted (+12, +12) inside expanded 88x88 Điện Lưu Trữ; #72..#86 use direct 88x88 coords
            all_vault = [(g, d, gx + 12.0, gy + 12.0, fn, dl) for g, d, gx, gy, fn, dl in vault_defs] + vault_defs_88
            for go_name, dname, gx, gy, fn, dlg in all_vault:
                rel_sp = f'Assets/Sprites/FantasiaReserveVault/Residents/{fn}'
                abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
                cx, cy = gx - 88 * 0.5, gy - 88 * 0.5
                lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
                thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', f'pending_{go_name}') if os.path.exists(abs_sp) else None
                npcs.append({
                    'go_name': f'{go_name} (chờ Unity lưu)',
                    'name': dname,
                    'role': 'Người dân / Cư dân',
                    'map_key': 'FantasiaReserveVaultRoot',
                    'map': 'Điện Lưu Trữ (Kho Nhân Vật)',
                    'world': 'Fantasia',
                    'unlock': 'Mở sẵn',
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'note': f'{dname}: {dlg}',
                    'sprite': rel_sp,
                    'walk_sprite': rel_sp,
                    'attack_sprite': '—',
                    'thumb': thumb_p,
                })
            pending_vault_count = len(all_vault)
        else:
            # Append any newer Vault NPCs (e.g. Vault_136..146) that aren't saved into SampleScene.unity yet
            existing_vault_names = {r['go_name'] for r in npcs if r['map_key'] == 'FantasiaReserveVaultRoot'}
            batch12_defs = [
                ('Vault_136_SilverBunTattoo', 'Tiên nữ Búi Bạc', 75.5, 22.0, 'Vault_136_SilverBunTattooSheet.png', 'Đang tạm dừng chân ở hành lang đông Điện Lưu Trữ nhé.'),
                ('Vault_137_MintTwinSword', 'Song kiếm Tóc Ngọc', 75.5, 29.0, 'Vault_137_MintTwinSwordSheet.png', 'Cặp song kiếm sau lưng luôn sẵn sàng theo cậu ra trận.'),
                ('Vault_138_HeteroDaggerGirl', 'Sát thủ Dị Sắc', 75.5, 36.0, 'Vault_138_HeteroDaggerGirlSheet.png', 'Ánh mắt hai màu nhìn xuyên cả màn sương đêm đấy.'),
                ('Vault_139_RedScarfBrawler', 'Nữ hiệp Khăn Đỏ', 75.5, 43.0, 'Vault_139_RedScarfBrawlerSheet.png', 'Chiếc khăn đỏ này luôn tung bay mỗi khi tớ xung phong!'),
                ('Vault_140_DarkBraidChakram', 'Vũ nữ Song Luân Lam', 75.5, 50.0, 'Vault_140_DarkBraidChakramSheet.png', 'Khi nào mở cửa sang Sa Mạc Hoàng Kim nhớ gọi tớ nha~'),
                ('Vault_141_RaceFlagQueen', 'Nữ hoàng Cờ Đua', 75.5, 57.0, 'Vault_141_RaceFlagQueenSheet.png', 'Sẵn sàng phất cờ xuất phát cho cả đội hình!'),
                ('Vault_142_OrangeVampireLady', 'Nữ quý tộc Huyết Y', 75.5, 64.0, 'Vault_142_OrangeVampireLadySheet.png', 'Không khí ở khu dự trữ này rất hợp với ta đấy.'),
                ('Vault_143_BlondeBoStaff', 'Võ sư Trường Côn', 70.5, 26.0, 'Vault_143_BlondeBoStaffSheet.png', 'Đường côn của tớ lúc nào cũng dứt khoát và gọn gàng!'),
                ('Vault_144_StarMoonIdol', 'Thần tượng Ánh Sao', 70.5, 36.0, 'Vault_144_StarMoonIdolSheet.png', 'Cần một ca sĩ khuấy động Quán Bar Vũ Trường thì cứ gọi em nhé~'),
                ('Vault_145_AngelBunnyGuitar', 'Thiên thần Tai Thỏ', 70.5, 46.0, 'Vault_145_AngelBunnyGuitarSheet.png', 'Để tôi đệm một khúc guitar thánh ca thật êm cho cả sảnh nhé!'),
                ('Vault_146_SpikyCapeBaton', 'Hiệp khách Áo Choàng', 70.5, 56.0, 'Vault_146_SpikyCapeBatonSheet.png', 'Chiếc gậy gỗ này tuy đơn giản nhưng đánh rất chắc tay!'),
                ('Vault_147_BlueDressWaitress', 'Phục vụ Tóc Vàng', 3.5, 18.0, 'Vault_147_BlueDressWaitressSheet.png', 'Quý khách có muốn dùng một ly cocktail xanh mát lạnh không ạ?'),
                ('Vault_148_FoxCyberLauncher', 'Xạ thủ Cáo Cơ Giới', 3.5, 26.0, 'Vault_148_FoxCyberLauncherSheet.png', 'Pháo phóng tên lửa đã khóa mục tiêu, sẵn sàng yểm trợ cả đội!'),
                ('Vault_149_RaceSignGirl', 'Người mẫu Đường Đua', 3.5, 34.0, 'Vault_149_RaceSignGirlSheet.png', 'Biển số 69 đã sẵn sàng — khi nào khai mạc đường đua nhớ gọi em nha!'),
                ('Vault_150_PinkCardiganDagger', 'Kiếm khách Áo Hồng', 3.5, 42.0, 'Vault_150_PinkCardiganDaggerSheet.png', 'Con dao găm bạc này trông nhẹ vậy thôi chứ sắc lắm đấy.'),
                ('Vault_151_WhiteSamuraiKunoichi', 'Kunoichi Bạch Phát', 3.5, 50.0, 'Vault_151_WhiteSamuraiKunoichiSheet.png', 'Cặp song đao huyết anh luôn sẵn sàng xuất kích khi có lệnh.'),
                ('Vault_152_BlueDemonSpear', 'Ma nữ Lam Sừng', 3.5, 58.0, 'Vault_152_BlueDemonSpearSheet.png', 'Ngọn lửa xanh trên mắt ta soi thấu cả bóng tối của Quỷ Giới.'),
                ('Vault_153_DualPistolAgent', 'Đặc vụ Song Súng', 3.5, 66.0, 'Vault_153_DualPistolAgentSheet.png', 'Hai khẩu súng bạc đã lên đạn, chờ lệnh điều động tiếp theo!'),
                ('Vault_154_GreenKimonoRifle', 'Nữ hiệp Kimono Lục', 84.5, 18.0, 'Vault_154_GreenKimonoRifleSheet.png', 'Vừa cầm súng trường vừa đeo đoản đao thì chẳng ngán đối thủ nào.'),
                ('Vault_155_BlueHornBlonde', 'Long nữ Sừng Lam', 84.5, 26.0, 'Vault_155_BlueHornBlondeSheet.png', 'Cặp sừng lam này là dấu ấn của gia tộc rồng cổ đại đấy.'),
                ('Vault_156_HoodedCloakSpear', 'Thương thủ Áo Choàng', 84.5, 34.0, 'Vault_156_HoodedCloakSpearSheet.png', 'Chiếc áo choàng tím này giúp tôi ẩn mình lặng lẽ giữa hành lang đá.'),
                ('Vault_157_GreenSniperRadar', 'Xạ thủ Bắn Tỉa', 84.5, 42.0, 'Vault_157_GreenSniperRadarSheet.png', 'Khẩu súng bắn tỉa gắn radar đã quét sạch toàn bộ vùng trời quanh đây.'),
                ('Vault_158_PinkMechaGauntlet', 'Cơ giáp Cự Quyền', 84.5, 50.0, 'Vault_158_PinkMechaGauntletSheet.png', 'Đôi găng cơ giáp lam quang này đủ sức nghiền nát cả tường thành!'),
                ('Vault_159_FireOrbKatana', 'Kiếm sĩ Hỏa Cầu', 84.5, 58.0, 'Vault_159_FireOrbKatanaSheet.png', 'Ngọn lửa trên tay trái và thanh katana tay phải luôn hòa làm một.'),
                ('Vault_160_PinkStaffCrossMage', 'Pháp sư Thánh Thập', 84.5, 66.0, 'Vault_160_PinkStaffCrossMageSheet.png', 'Những thập tự bay quanh sẽ bảo vệ đồng đội khi chúng ta xuất kích.'),
                ('Vault_161_IceWhipCoatGirl', 'Nữ hiệp Roi Băng', 14.0, 70.5, 'Vault_161_IceWhipCoatGirlSheet.png', 'Cây roi sương giá này linh hoạt lắm, đối thủ không kịp trở tay đâu!'),
                ('Vault_162_VioletArmorKatana', 'Kiếm sĩ Giáp Lam', 19.0, 70.5, 'Vault_162_VioletArmorKatanaSheet.png', 'Đang rèn lại kiếm thuật tại khu sảnh nam Điện Lưu Trữ.'),
                ('Vault_163_SuitPistolDagger', 'Đặc vụ Hắc Y', 24.0, 70.5, 'Vault_163_SuitPistolDaggerSheet.png', 'Súng ngắn và dao găm — đủ cho mọi nhiệm vụ mật!'),
                ('Vault_164_MintHairMaid', 'Nữ hầu Tóc Ngọc', 64.0, 70.5, 'Vault_164_MintHairMaidSheet.png', 'Chủ nhân cần dọn dẹp hay pha trà ở sảnh lưu trữ cứ gọi em nhé~'),
                ('Vault_165_PurpleHoodRedDagger', 'Sát thủ Song Đao Đỏ', 69.0, 70.5, 'Vault_165_PurpleHoodRedDaggerSheet.png', 'Hai lưỡi dao huyết ngọc luôn lặng lẽ chờ hiệu lệnh.'),
                ('Vault_166_OrangeRapierCaptain', 'Nữ đội trưởng Kiếm Tây', 74.0, 70.5, 'Vault_166_OrangeRapierCaptainSheet.png', 'Thanh kiếm lễ phục này luôn hướng về phía công lý và danh dự!'),
                ('Vault_167_RedPonytailTwinKatana', 'Song kiếm Xích Phát', 3.5, 10.0, 'Vault_167_RedPonytailTwinKatanaSheet.png', 'Trực canh góc tây bắc để chào đón bất cứ ai ghé thăm Điện Lưu Trữ!'),
                ('Vault_168_TealBunLabCoat', 'Nữ bác sĩ Bạch Y', 3.5, 74.0, 'Vault_168_TealBunLabCoatSheet.png', 'Nếu bệnh viện thiếu nhân sự trực ca thì cứ chuyển tôi sang nhé!'),
                ('Vault_169_PurpleEyepatchButler', 'Quản gia Bịt Mắt', 18.0, 18.0, 'Vault_169_PurpleEyepatchButlerSheet.png', 'Quản gia luôn sẵn sàng phụng sự và bảo vệ toàn bộ Điện Lưu Trữ.'),
                ('Vault_170_BlondeBlueBride', 'Cô dâu Hoa Lam', 23.0, 18.0, 'Vault_170_BlondeBlueBrideSheet.png', 'Bó hoa lam này giữ sắc tươi lâu thật đấy, cả trong đại sảnh đá cẩm thạch!'),
                ('Vault_171_OrangeGlowBatGirl', 'Nữ quái Gậy Lam', 62.5, 18.0, 'Vault_171_OrangeGlowBatGirlSheet.png', 'Chiếc gậy phát sáng này gõ một phát là tỉnh ngủ ngay đấy nhé~'),
                ('Vault_172_OrangeStrawHatRonin', 'Lãng khách Nón Đen', 67.5, 18.0, 'Vault_172_OrangeStrawHatRoninSheet.png', 'Đang tạm nghỉ chân dưới vành nón lá chờ ngày về xứ hoa anh đào.'),
                ('Vault_173_WhiteRedSamurai', 'Samurai Bạch Vũ', 84.5, 10.0, 'Vault_173_WhiteRedSamuraiSheet.png', 'Bộ giáp trắng viền đỏ này luôn giữ danh dự của gia tộc nơi góc đông bắc.'),
                ('Vault_174_PurpleRedClawKatana', 'Hắc kiếm Vuốt Đỏ', 84.5, 74.0, 'Vault_174_PurpleRedClawKatanaSheet.png', 'Bàn tay vuốt huyết và thanh katana luôn sẵn sàng canh gác khu đông nam.'),
                ('Vault_175_PinkBunnySantaSword', 'Thỏ Giáng Sinh Kiếm Sĩ', 10.0, 74.0, 'Vault_175_PinkBunnySantaSwordSheet.png', 'Đôi tai thỏ đỏ luôn trực chiến chào đón mùa tuyết ở Rừng Băng Giá!'),
                ('Vault_176_DarkElfSwordSuit', 'Hắc tiên Kiếm Sĩ', 10.0, 8.0, 'Vault_176_DarkElfSwordSuitSheet.png', 'Đứng canh khu tây bắc Điện Lưu Trữ — khi nào cần hộ vệ cứ gọi.'),
                ('Vault_177_RedCloakHoodDagger', 'Thích khách Mũ Trùm', 74.0, 8.0, 'Vault_177_RedCloakHoodDaggerSheet.png', 'Chiếc áo choàng lót đỏ này luôn ẩn hiện giữa góc đông bắc đại sảnh.'),
                ('Vault_178_CowboyMaskRevolver', 'Xạ thủ Cao Bồi', 78.0, 10.0, 'Vault_178_CowboyMaskRevolverSheet.png', 'Khẩu súng lục bạc đã nạp đầy đạn, chờ lệnh xuất phát sang miền sa mạc!'),
                ('Vault_179_BlondeWhiteArmorKatana', 'Kỵ sĩ Bạch Giáp', 8.0, 12.0, 'Vault_179_BlondeWhiteArmorKatanaSheet.png', 'Bộ giáp trắng viền lam này luôn giữ vững lời thề hiệp sĩ.'),
                ('Vault_180_CyclopsMechaCrescentAxe', 'Cơ giáp Nguyệt Phủ', 72.0, 12.0, 'Vault_180_CyclopsMechaCrescentAxeSheet.png', 'Cảm biến quang học hoạt động 100%, đại phủ nguyệt luân đã sẵn sàng.'),
                ('Vault_181_PinkFestivalUmbrella', 'Thiếu nữ Lễ Hội', 12.0, 14.0, 'Vault_181_PinkFestivalUmbrellaSheet.png', 'Chiếc ô lễ hội khổng lồ này luôn sẵn sàng đi trẩy hội ở xứ Nhật!'),
                ('Vault_182_TanCyberGreenSuit', 'Chiến binh Thanh Lục', 76.0, 14.0, 'Vault_182_TanCyberGreenSuitSheet.png', 'Trang phục cơ động nhẹ nhàng giúp tôi chạy quanh sảnh cực nhanh.'),
                ('Vault_183_WhitePonytailCrimsonKatana', 'Kiếm nữ Huyết Anh', 82.0, 14.0, 'Vault_183_WhitePonytailCrimsonKatanaSheet.png', 'Thanh kiếm đỏ này luôn lặng lẽ chờ một đối thủ xứng tầm.'),
                ('Vault_184_WhiteBobRedJacketBunny', 'Cô thỏ Áo Đỏ', 10.0, 18.0, 'Vault_184_WhiteBobRedJacketBunnySheet.png', 'Đang tạm nghỉ chân ở khu tây bắc — tối ghé quán bar vũ trường chơi nhé!'),
                ('Vault_185_BlondeGlassesRoseBunny', 'Thỏ hồng Đeo Kính', 72.0, 18.0, 'Vault_185_BlondeGlassesRoseBunnySheet.png', 'Bông hồng đỏ trên tóc và đôi kính này hợp với không khí quý phái ở đây quá!'),
                ('Vault_186_PurpleFurFanDemon', 'Nữ yêu Quạt Tím', 78.0, 18.0, 'Vault_186_PurpleFurFanDemonSheet.png', 'Chiếc quạt gấm này phẩy nhẹ là tan hết mệt mỏi rồi.'),
                ('Vault_187_OrangeDualBlaster', 'Xạ thủ Trọng Pháo Cam', 28.0, 28.0, 'Vault_187_OrangeDualBlasterSheet.png', 'Cặp trọng pháo cầm tay vẫn còn bốc khói từ trận tập luyện vừa rồi!'),
                ('Vault_188_RedHornDualGunner', 'Nữ quỷ Sừng Đen', 60.0, 28.0, 'Vault_188_RedHornDualGunnerSheet.png', 'Đạn đã lên nòng — cần hỏa lực chi viện cứ gọi tôi!'),
                ('Vault_189_BlondeUniformGirl', 'Nữ sinh Tóc Vàng', 22.0, 30.0, 'Vault_189_BlondeUniformGirlSheet.png', 'Xin chào! Tớ đang đứng chờ ở khu sảnh tây Điện Lưu Trữ.'),
                ('Vault_190_MagentaClawSuit', 'Sát thủ Vuốt Tím', 64.0, 30.0, 'Vault_190_MagentaClawSuitSheet.png', 'Bộ vuốt thép sáng bóng này chưa từng biết trượt mục tiêu.'),
                ('Vault_191_BlondeTeacherWand', 'Cô giáo Tóc Vàng', 26.0, 32.0, 'Vault_191_BlondeTeacherWandSheet.png', 'Mọi người trong Điện Lưu Trữ giữ trật tự và ngay ngắn nhé!'),
                ('Vault_192_OrangeRedBunny', 'Cô thỏ Tóc Cam', 60.0, 34.0, 'Vault_192_OrangeRedBunnySheet.png', 'Cần một gương mặt tươi tắn đón khách thì nhớ gọi em nha~'),
                ('Vault_193_SnowDualSwordKnight', 'Kỵ sĩ Băng Tuyết', 66.0, 34.0, 'Vault_193_SnowDualSwordKnightSheet.png', 'Song kiếm và giáp trắng băng lam đã sẵn sàng trở về Rừng Băng Giá.'),
                ('Vault_194_OrangeFireOrbBlade', 'Hỏa kiếm Tóc Cam', 62.0, 56.0, 'Vault_194_OrangeFireOrbBladeSheet.png', 'Quả cầu ánh sáng này luôn dẫn lối qua những hang động tối.'),
                ('Vault_195_TealCoatCrimsonSword', 'Kiếm sĩ Huyết Nhận', 66.0, 58.0, 'Vault_195_TealCoatCrimsonSwordSheet.png', 'Cặp trọng kiếm đỏ rực này luôn sẵn sàng chờ nhiệm vụ mới.'),
                ('Vault_196_CrimsonCapWhipOfficer', 'Nữ sĩ quan Roi Da', 22.0, 60.0, 'Vault_196_CrimsonCapWhipOfficerSheet.png', 'Khu sảnh nam này do tôi phụ trách giữ kỷ luật!'),
                ('Vault_197_NavyBraidPistolMaid', 'Nữ hầu Xạ Thủ', 64.0, 62.0, 'Vault_197_NavyBraidPistolMaidSheet.png', 'Dọn dẹp và bảo vệ chủ nhân đều nằm trong phạm vi phục vụ của em.'),
                ('Vault_198_BrunetteGreenSuit', 'Đặc vụ Áo Lục', 66.0, 66.0, 'Vault_198_BrunetteGreenSuitSheet.png', 'Trang bị gọn nhẹ, sẵn sàng nhận lệnh bất cứ lúc nào.'),
                ('Vault_199_OrangeElfRapier', 'Nữ elf Kiếm Tây', 10.0, 4.0, 'Vault_199_OrangeElfRapierSheet.png', 'Thanh kiếm mảnh và bộ giáp tím hoàng gia đã sẵn sàng hộ tống!'),
                ('Vault_200_NavyBobDualKunai', 'Kunoichi Song Kunai', 74.0, 4.0, 'Vault_200_NavyBobDualKunaiSheet.png', 'Song kunai thép luôn lặng lẽ trực chiến phía đông bắc đại sảnh.'),
                ('Vault_201_WhiteElfOrbStaff', 'Tiên nữ Trượng Cầu', 14.0, 6.0, 'Vault_201_WhiteElfOrbStaffSheet.png', 'Quả cầu thủy tinh lam này cảm ứng được mọi dòng ma lực quanh đây.'),
                ('Vault_202_BrownMaskHoodie', 'Hacker Áo Khoác Đen', 78.0, 6.0, 'Vault_202_BrownMaskHoodieSheet.png', 'Thiết bị liên lạc đỏ trong tay luôn kết nối thẳng đến trụ dịch chuyển.'),
                ('Vault_203_BlueCapCheckeredFlag', 'Cổ động Cờ Tím', 4.0, 14.0, 'Vault_203_BlueCapCheckeredFlagSheet.png', 'Cờ ca-rô tím sẵn sàng phất hiệu lệnh xuất phát!'),
                ('Vault_204_OrangeCapYellowJacket', 'Cô gái Áo Vàng', 14.0, 18.0, 'Vault_204_OrangeCapYellowJacketSheet.png', 'Hôm nay nắng đẹp quá, dạo quanh Điện Lưu Trữ thư giãn thôi~'),
                ('Vault_205_BlueBunGalaDress', 'Quý cô Dạ Hội Lam', 28.0, 18.0, 'Vault_205_BlueBunGalaDressSheet.png', 'Bộ đầm dạ hội xanh này hợp với buổi tiệc ở Quán Bar Vũ Trường lắm đấy.'),
                ('Vault_206_OrangeFireArmorOrb', 'Hỏa vệ Song Cầu', 4.0, 22.0, 'Vault_206_OrangeFireArmorOrbSheet.png', 'Đôi cầu lửa luôn quay quanh hộ vệ người giữ cổng!'),
                ('Vault_207_SilverPurpleNobleWand', 'Nữ tước Quyền Trượng', 18.0, 22.0, 'Vault_207_SilverPurpleNobleWandSheet.png', 'Đại sảnh đá cẩm thạch này thật xứng tầm làm nơi tụ họp.'),
                ('Vault_208_SilverGreenBunnyMecha', 'Cơ giáp Thỏ Lục', 68.0, 22.0, 'Vault_208_SilverGreenBunnyMechaSheet.png', 'Cánh năng lượng xanh ngọc giúp tôi di chuyển nhẹ như lông hồng!'),
                ('Vault_209_PinkSunsetRuffleSkirt', 'Ca sĩ Hoàng Hôn', 84.0, 22.0, 'Vault_209_PinkSunsetRuffleSkirtSheet.png', 'Mái tóc ánh hoàng hôn này rất hợp với ánh đèn sân khấu!'),
                ('Vault_210_PinkVisorCheckeredFlag', 'Người dẫn Cờ Đỏ', 8.0, 26.0, 'Vault_210_PinkVisorCheckeredFlagSheet.png', 'Sẵn sàng vẫy cờ mở màn mọi giải đấu tại Đấu Trường!'),
                ('Vault_211_BlondeFlowerSwordCoat', 'Kiếm hoa Bạch Y', 80.0, 26.0, 'Vault_211_BlondeFlowerSwordCoatSheet.png', 'Nhành hoa vàng luôn tỏa hương nhẹ quanh hành lang phía đông.'),
                ('Vault_212_BlondeGreenArmorKatana', 'Kỵ sĩ Giáp Lục', 4.0, 30.0, 'Vault_212_BlondeGreenArmorKatanaSheet.png', 'Bộ giáp lục bảo và thanh kiếm bạc luôn sẵn sàng xuất trận!'),
                ('Vault_213_BlackBeretSniper', 'Xạ thủ Mũ Nồi Đen', 38.0, 38.0, 'Vault_213_BlackBeretSniperSheet.png', 'Khẩu súng bắn tỉa đã căn chỉnh xong — mục tiêu ở đâu cứ chỉ tọa độ.'),
                ('Vault_214_SilverBeretBazooka', 'Pháo thủ Mũ Nồi Bạc', 43.0, 38.0, 'Vault_214_SilverBeretBazookaSheet.png', 'Khẩu đại pháo này hơi nặng một chút, nhưng nổ cực kỳ uy lực đấy!'),
                ('Vault_215_BeigeBeretOfficer', 'Nữ sĩ quan Mũ Nồi', 48.0, 38.0, 'Vault_215_BeigeBeretOfficerSheet.png', 'Để tôi chăm sóc và giữ tinh thần cho cả đội ở Điện Lưu Trữ nhé~'),
                ('Vault_216_HardhatRoboHound', 'Kỹ sư Chó Cơ Giới', 8.0, 68.0, 'Vault_216_HardhatRoboHoundSheet.png', 'Công trình nào cần xây hay sửa chữa, tôi và bé chó máy sẵn sàng nhận thầu!'),
                ('Vault_217_CapMechanicDrone', 'Thợ máy Drone Bạc', 12.0, 82.0, 'Vault_217_CapMechanicDroneSheet.png', 'Cần dựng căn cứ hay bảo trì trang bị? Giao hết cho tôi và chiếc drone này!'),
                ('Vault_218_BlueCapCapeOfficer', 'Trưởng tàu Áo Choàng Lam', 40.0, 53.0, 'Vault_218_BlueCapCapeOfficerSheet.png', 'Xin chào! Bạn có muốn dùng một viên kẹo dâu trong lúc dạo quanh đại sảnh không?'),
                ('Vault_219_SilverDualPistolOfficer', 'Cảnh vệ Song Súng Bạc', 45.0, 53.0, 'Vault_219_SilverDualPistolOfficerSheet.png', 'Đừng coi thường tôi nha — tôi giữ an ninh tuyến tuần tra cực kỳ chuyên nghiệp đấy!'),
                ('Vault_220_SilverBlueConductor', 'Điều phối viên Áo Lam', 50.0, 53.0, 'Vault_220_SilverBlueConductorSheet.png', 'Lịch trình điều động nhân sự hôm nay đã được tôi kiểm tra đầy đủ trong sổ tay.'),
                ('Vault_221_RedHelmetRocketeer', 'Pháo thủ Mũ Đỏ', 53.0, 58.0, 'Vault_221_RedHelmetRocketeerSheet.png', 'Hộp đạn và ống phóng hỏa tiễn đã nạp đầy — sẵn sàng chi viện hỏa lực hạng nặng!'),
                ('Vault_222_SilverTwinTailCannon', 'Trọng pháo Tóc Bạc', 80.0, 70.0, 'Vault_222_SilverTwinTailCannonSheet.png', 'Khẩu trọng pháo này bắn một phát là rung chuyển cả chiến trường đấy nhé!'),
                ('Vault_223_StarryCrownDiva', 'Nữ thần Vương Miện Sao', 75.0, 76.0, 'Vault_223_StarryCrownDivaSheet.png', 'Xin hãy lắng nghe khúc ca ngân vang giữa đại sảnh ánh sao này.'),
                ('Vault_224_PinkPopDivaMic', 'Ca sĩ Tóc Hồng', 77.0, 84.0, 'Vault_224_PinkPopDivaMicSheet.png', 'Micro đã sẵn sàng — khi nào mở sân khấu âm nhạc lớn thì gọi tôi đầu tiên nhé!'),
                ('Vault_225_BlueStageIdolMic', 'Thần tượng Sân Khấu Lam', 44.0, 68.0, 'Vault_225_BlueStageIdolMicSheet.png', 'Một bản tình ca dịu êm sẽ khiến cả Điện Lưu Trữ rạng rỡ hơn nhiều đấy~'),
                ('Vault_226_NavyCapTwinTailOfficer', 'Cảnh sát Mũ Xanh', 52.0, 36.0, 'Vault_226_NavyCapTwinTailOfficerSheet.png', 'Cảnh sát tuần tra có mặt! Đường đi trong Điện Lưu Trữ hôm nay thông thoáng tuyệt đối!'),
                ('Vault_227_GoldVisorCatRifle', 'Xạ thủ Tai Mèo Vàng', 56.0, 36.0, 'Vault_227_GoldVisorCatRifleSheet.png', 'Kính ngắm quang học đã kích hoạt — cần yểm trợ tầm xa cứ gọi tôi.'),
                ('Vault_228_OliveVisorShotgunner', 'Chiến binh Kính Bạc', 50.0, 42.0, 'Vault_228_OliveVisorShotgunnerSheet.png', 'Khẩu súng trường chiến thuật này luôn sẵn sàng mở đường trong mọi địa hình.'),
                ('Vault_229_DualAntennaCommando', 'Biệt kích Ăng-ten Đôi', 52.0, 70.0, 'Vault_229_DualAntennaCommandoSheet.png', 'Tín hiệu liên lạc ổn định — tiểu đội biệt kích chờ lệnh điều động.'),
                ('Vault_230_PinkGoldArmorTrooper', 'Giáp binh Tóc Hồng Vàng', 8.0, 78.0, 'Vault_230_PinkGoldArmorTrooperSheet.png', 'Bộ giáp vàng đen tăng cường này chống chịu hỏa lực tốt lắm đấy!'),
                ('Vault_231_TacticalSupplyMedic', 'Quân y Hộp Tiếp Tế', 80.0, 76.0, 'Vault_231_TacticalSupplyMedicSheet.png', 'Hai vali thuốc men và vật tư tiếp tế luôn sẵn sàng hỗ trợ cả đội hình!'),
                ('Vault_232_SharkMaskNVGTrooper', 'Đặc nhiệm Kính Đêm', 32.0, 78.0, 'Vault_232_SharkMaskNVGTrooperSheet.png', 'Kính nhìn đêm đã bật chế độ tác chiến — bóng tối chẳng thể che giấu mục tiêu nào.'),
                ('Vault_233_GoldVisorShieldTrooper', 'Lính Khiên Kính Vàng', 40.0, 80.0, 'Vault_233_GoldVisorShieldTrooperSheet.png', 'Khiên chống đạn sau lưng sẵn sàng che chắn cho cả đội hình tuyến đầu!'),
                ('Vault_234_CyanReconRailgunner', 'Trinh sát Súng Điện Từ', 48.0, 80.0, 'Vault_234_CyanReconRailgunnerSheet.png', 'Khẩu súng điện từ tầm xa đã khóa tọa độ — sẵn sàng yểm trợ chính xác tuyệt đối.'),
                ('Vault_235_DesertBeltMGHeavy', 'Trọng liên Giáp Cát', 56.0, 78.0, 'Vault_235_DesertBeltMGHeavySheet.png', 'Băng đạn súng máy đã nạp đầy — sẵn sàng áp chế hỏa lực mọi mặt trận!'),
            ]
            for go_name, dname, gx, gy, fn, dlg in batch12_defs:
                if go_name in existing_vault_names:
                    continue
                rel_sp = f'Assets/Sprites/FantasiaReserveVault/Residents/{fn}'
                abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
                cx, cy = gx - 88 * 0.5, gy - 88 * 0.5
                lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
                thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', f'pending_{go_name}') if os.path.exists(abs_sp) else None
                npcs.append({
                    'go_name': f'{go_name} (chờ Unity lưu)',
                    'name': dname,
                    'role': 'Người dân / Cư dân',
                    'map_key': 'FantasiaReserveVaultRoot',
                    'map': 'Điện Lưu Trữ (Kho Nhân Vật)',
                    'world': 'Fantasia',
                    'unlock': 'Mở sẵn',
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'note': f'{dname}: {dlg}',
                    'sprite': rel_sp,
                    'walk_sprite': rel_sp,
                    'attack_sprite': '—',
                    'thumb': thumb_p,
                })
                pending_vault_count += 1

        # Extra runtime Reserve Vault NPCs loaded from Assets/Resources/FantasiaReserveVault/extra_vault_manifest.json
        extra_vault_manifest_path = os.path.join(PROJECT_ROOT, 'Assets', 'Resources', 'FantasiaReserveVault', 'extra_vault_manifest.json')
        pending_extra_vault_count = 0
        if os.path.exists(extra_vault_manifest_path):
            import json as _json
            existing_all_vault = {r['go_name'].replace(' (chờ Unity lưu)', '').strip() for r in npcs if r['map_key'] == 'FantasiaReserveVaultRoot'}
            with open(extra_vault_manifest_path, 'r', encoding='utf-8') as _mf:
                _em = _json.load(_mf)
            for _e in _em.get('npcs', []):
                go_name = str(_e.get('objectName', '')).strip()
                if not go_name or go_name in existing_all_vault:
                    continue
                dname = str(_e.get('displayName', go_name)).strip()
                gx = float(_e.get('gridX', 44.0))
                gy = float(_e.get('gridY', 44.0))
                res_path = str(_e.get('resourcePath', '')).replace('\\', '/')
                rel_sp = f'Assets/Resources/{res_path}.png'
                abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
                cx, cy = gx - 88 * 0.5, gy - 88 * 0.5
                lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
                thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', f'extra_{go_name}') if os.path.exists(abs_sp) else None
                dlg_lines = _e.get('dialogueLines') or [f'{dname}: Xin chào!']
                npcs.append({
                    'go_name': go_name,
                    'name': dname,
                    'role': 'Người dân / Cư dân',
                    'map_key': 'FantasiaReserveVaultRoot',
                    'map': 'Điện Lưu Trữ (Kho Nhân Vật)',
                    'world': 'Fantasia',
                    'unlock': 'Mở sẵn',
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'note': dlg_lines[0],
                    'sprite': rel_sp,
                    'walk_sprite': rel_sp,
                    'attack_sprite': '—',
                    'thumb': thumb_p,
                })
                existing_all_vault.add(go_name)
                pending_extra_vault_count += 1

        # Apply runtime NPC reassignments from Assets/Resources/FantasiaReserveVault/assigned_npcs_manifest.json
        assigned_manifest_path = os.path.join(PROJECT_ROOT, 'Assets', 'Resources', 'FantasiaReserveVault', 'assigned_npcs_manifest.json')
        assigned_map_names = set()
        reassigned_npc_count = 0
        if os.path.exists(assigned_manifest_path):
            import json as _json
            with open(assigned_manifest_path, 'r', encoding='utf-8') as _af:
                _am = _json.load(_af)
            _am_by_name = {str(_e.get('objectName', '')).strip(): _e for _e in _am.get('npcs', []) if _e.get('objectName')}
            assigned_map_names = set(_am_by_name.keys())
            matched_assigned = set()
            for r in npcs:
                clean_go = r['go_name'].replace(' (chờ Unity lưu)', '').replace(' (runtime)', '').strip()
                if clean_go not in _am_by_name:
                    continue
                _e = _am_by_name[clean_go]
                matched_assigned.add(clean_go)
                t_root = str(_e.get('targetRootName', r['map_key']))
                mlabel, wlabel, ulabel, _ = MAP_INFO.get(t_root, (_e.get('targetMapName', t_root), 'Khác', 'Mở sẵn', None))
                gx = float(_e.get('gridX', 0.0))
                gy = float(_e.get('gridY', 0.0))
                lx = float(_e.get('localX', 0.0))
                ly = float(_e.get('localY', 0.0))
                r['go_name'] = clean_go
                r['map_key'] = t_root
                r['map'] = mlabel
                r['world'] = wlabel
                r['unlock'] = ulabel
                r['pos'] = f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})'
                dlg_lines = _e.get('dialogueLines') or []
                if dlg_lines:
                    r['note'] = dlg_lines[0]
                res_path = str(_e.get('resourcePath', '')).replace('\\', '/')
                if res_path:
                    rel_sp = f'Assets/Resources/{res_path}.png'
                    r['sprite'] = rel_sp
                    r['walk_sprite'] = rel_sp
                    abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
                    if os.path.exists(abs_sp):
                        r['thumb'] = make_thumbnail(abs_sp, 'spriteMode: 2', '0', f'assigned_{clean_go}')
                reassigned_npc_count += 1
            for go_name, _e in _am_by_name.items():
                if go_name in matched_assigned:
                    continue
                t_root = str(_e.get('targetRootName', 'FantasiaReserveVaultRoot'))
                mlabel, wlabel, ulabel, _ = MAP_INFO.get(t_root, (_e.get('targetMapName', t_root), 'Khác', 'Mở sẵn', None))
                dname = str(_e.get('displayName', go_name)).strip()
                role = str(_e.get('role', 'Người dân / Cư dân')).strip()
                gx = float(_e.get('gridX', 0.0))
                gy = float(_e.get('gridY', 0.0))
                lx = float(_e.get('localX', 0.0))
                ly = float(_e.get('localY', 0.0))
                res_path = str(_e.get('resourcePath', '')).replace('\\', '/')
                rel_sp = f'Assets/Resources/{res_path}.png' if res_path else ''
                abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep)) if rel_sp else ''
                thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', f'assigned_{go_name}') if (abs_sp and os.path.exists(abs_sp)) else None
                dlg_lines = _e.get('dialogueLines') or [f'{dname}: Chào mừng bạn!']
                npcs.append({
                    'go_name': go_name,
                    'name': dname,
                    'role': role,
                    'map_key': t_root,
                    'map': mlabel,
                    'world': wlabel,
                    'unlock': ulabel,
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'note': dlg_lines[0],
                    'sprite': rel_sp,
                    'walk_sprite': rel_sp or '—',
                    'attack_sprite': '—',
                    'thumb': thumb_p,
                })
                reassigned_npc_count += 1

        # Pending Forest Village Elf Archer NPC (skipped automatically once Unity saves ForestElfArcher_NPC into SampleScene.unity)
        pending_forest_elf = 0
        if not any(r['go_name'] == 'ForestElfArcher_NPC' for r in npcs):
            rel_sp = 'Assets/Sprites/FantasiaForest/ForestElfArcherSheet.png'
            abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
            cx, cy = 46.2 - 96 * 0.5, 34.4 - 72 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', 'pending_ForestElfArcher') if os.path.exists(abs_sp) else None
            npcs.append({
                'go_name': 'ForestElfArcher_NPC (chờ Unity lưu)',
                'name': 'Nữ Cung Thủ Elf',
                'role': 'Người dân / Cư dân',
                'map_key': 'FantasiaForestRoot',
                'map': 'Fantasia - Khu rừng & Làng',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (46.2, 34.4)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Nữ Cung Thủ Elf: Chào bạn! Làng rừng khởi đầu dạo này có khá nhiều sói hoang và goblin lảng vảng gần bìa rừng.',
                'sprite': rel_sp,
                'walk_sprite': rel_sp,
                'attack_sprite': '—',
                'thumb': thumb_p,
            })
            pending_forest_elf = 1

        # Pending Forest Cave Elf Archer Guard (runtime-spawned by FantasiaForestMap25D.EnsureCaveElfGuard or baked via SetupForestCaveElfGuard.cs)
        pending_forest_cave_guard = 0
        if not any(r['go_name'] == 'ForestCaveElfGuard_NPC' for r in npcs):
            rel_walk = 'Assets/Resources/FantasiaForest/ForestCaveElfGuard_WalkSheet.png'
            rel_atk = 'Assets/Resources/FantasiaForest/ForestCaveElfGuard_AttackSheet.png'
            abs_walk = os.path.join(PROJECT_ROOT, rel_walk.replace('/', os.sep))
            cx, cy = 68.4 - 96 * 0.5, 12.2 - 72 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            thumb_p = make_thumbnail(abs_walk, 'spriteMode: 2', '0', 'pending_ForestCaveElfGuard') if os.path.exists(abs_walk) else None
            npcs.append({
                'go_name': 'ForestCaveElfGuard_NPC (runtime)',
                'name': 'Thủ Vệ Cung Thủ Elf',
                'role': 'Lính gác / Vệ binh',
                'map_key': 'FantasiaForestRoot',
                'map': 'Fantasia - Khu rừng & Làng',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (68.4, 12.2)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Canh gác trước cửa Hang Tiên (grid 70, 9), tự động bắn tên gió tấn công quái lại gần trong tầm 5.4m.',
                'sprite': rel_walk,
                'walk_sprite': rel_walk,
                'attack_sprite': rel_atk,
                'thumb': thumb_p,
            })
            pending_forest_cave_guard = 1

        # Pending Village White Healer Companion (runtime-spawned by FantasiaForestMap25D.EnsurePriestessHealer or baked via SetupPriestessCompanion.cs)
        if not any(r['go_name'] == 'PriestessLyra_NPC' for r in npcs):
            rel_walk = 'Assets/Resources/FantasiaForest/PriestessWalkSheet.png'
            rel_heal = 'Assets/Resources/FantasiaForest/PriestessHealSheet.png'
            abs_walk = os.path.join(PROJECT_ROOT, rel_walk.replace('/', os.sep))
            cx, cy = 48.8 - 96 * 0.5, 44.2 - 72 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            thumb_p = make_thumbnail(abs_walk, 'spriteMode: 2', '0', 'pending_PriestessLyra') if os.path.exists(abs_walk) else None
            npcs.append({
                'go_name': 'PriestessLyra_NPC (runtime)',
                'name': 'Nữ Tu Sĩ Lyra',
                'role': 'Đồng hành hồi máu',
                'map_key': 'FantasiaForestRoot',
                'map': 'Fantasia - Khu rừng & Làng',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (48.8, 44.2)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Đồng hành hồi máu (đứng trước cây đa đầu làng, cách nhà thợ rèn 1.50m, không làm mờ nhà thợ rèn).',
                'sprite': rel_walk,
                'walk_sprite': rel_walk,
                'attack_sprite': rel_heal,
                'thumb': thumb_p,
            })

        # Pending Arena Paladin Companion (runtime-spawned by FantasiaArenaMap25D.EnsureArenaPaladinCompanion or baked via SetupArenaPaladin.cs)
        if not any(r['go_name'] == 'ArenaPaladin_NPC' for r in npcs):
            rel_walk = 'Assets/Resources/FantasiaArena/ArenaPaladin_WalkSheet.png'
            rel_atk = 'Assets/Resources/FantasiaArena/ArenaPaladin_AttackSheet.png'
            abs_walk = os.path.join(PROJECT_ROOT, rel_walk.replace('/', os.sep))
            cx, cy = 35.0 - 54 * 0.5, 24.2 - 54 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            thumb_p = make_thumbnail(abs_walk, 'spriteMode: 2', '0', 'pending_ArenaPaladin') if os.path.exists(abs_walk) else None
            npcs.append({
                'go_name': 'ArenaPaladin_NPC (runtime)',
                'name': 'Nữ Hiệp Sĩ Bạch Kim',
                'role': 'Đồng hành chiến đấu',
                'map_key': 'FantasiaArenaRoot',
                'map': 'Fantasia - Đấu trường',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (35.0, 24.2)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Có thể mời đồng hành trực tiếp (ATK 20, tối đa 4 đồng hành) — đứng đối xứng Darkness bên phải vòng đấu trường trung tâm.',
                'sprite': rel_walk,
                'walk_sprite': rel_walk,
                'attack_sprite': rel_atk,
                'thumb': thumb_p,
            })

        # Runtime-spawned Centaur Village NPCs (10 unique residents/travelers from FantasiaCentaurVillageMap25D.EnsureCentaurNPCs)
        if not any(r['map_key'] == 'FantasiaCentaurVillageRoot' for r in npcs):
            cv_defs = [
                ('CentaurGateGuard_L',          'Vệ Binh Xích Giáp',       'Lính gác / Vệ binh',    28.5, 11.2, 'Centaur_06_RedSpear.png',        'Canh giữ cổng Đông Bắc Làng Nhân Mã.'),
                ('CentaurGateGuard_R',          'Thủ Kỳ Nhân Mã',          'Lính gác / Vệ binh',    35.5, 11.2, 'Centaur_04_BannerKnight.png',    'Giương lá cờ xanh trấn giữ cổng Đông Bắc.'),
                ('CentaurGoldCommander_NPC',    'Thống Lĩnh Kim Giáp',     'Thủ lĩnh / Lãnh đạo',   22.5, 25.5, 'Centaur_08_GoldCommander.png',   'Chỉ huy đội cận vệ thảo nguyên trước Đại điện Tộc Trưởng.'),
                ('CentaurPrincess_NPC',         'Công Chúa Nhân Mã',       'Thủ lĩnh / Lãnh đạo',   25.8, 23.0, 'Centaur_02_RoyalPrincess.png',   'Hoàng tộc Nhân Mã cầm trường thương lam-đỏ.'),
                ('CentaurMerchant_NPC',         'Sứ Giả Thảo Nguyên',      'Thương nhân / Dịch vụ', 40.6, 27.6, 'Centaur_05_RedCourier.png',      'Bán bình máu & dược thảo thảo nguyên bằng Vàng Fantasia (G).'),
                ('CentaurJoustKnight_NPC',      'Kỵ Sĩ Giải Đấu',          'Lính gác / Vệ binh',    32.0, 38.5, 'Centaur_03_JoustKnight.png',     'Tuần tra phía Nam quảng trường, luyện thương giải đấu.'),
                ('CentaurVeteran_NPC',          'Hiệp Sĩ Thiết Giáp',      'Lính gác / Vệ binh',    43.2, 34.8, 'Centaur_07_SteelVeteran.png',    'Chiến binh giáp bạc trấn giữ khu chợ Đông Nam.'),
                ('CentaurSilverFlower_NPC',     'Tiểu Thư Hoa Tuyết',      'Người dân / Cư dân',    23.6, 35.0, 'Centaur_01_SilverFlower.png',    'Dạo quanh phía Tây quảng trường Lửa Thiêng.'),
                ('CentaurNobleMaid_NPC',        'Quý Cô Thảo Nguyên',      'Người dân / Cư dân',    39.2, 21.0, 'Centaur_09_NobleMaid.png',       'Chăm lo lều khách & máng nước khu Đông Bắc.'),
                ('CentaurBlueCapeTraveler_NPC', 'Lữ Khách Áo Choàng Lam',  'Người dân / Cư dân',    32.0, 34.4, 'Centaur_10_BlueCapeTraveler.png','Đi dạo 4 hướng quanh quảng trường bếp Lửa Thiêng.'),
            ]
            for go_n, d_name, role_lbl, gx, gy, sheet_fn, dlg in cv_defs:
                rel_cv_walk = f'Assets/Resources/FantasiaCentaur/Residents/{sheet_fn}'
                abs_cv_walk = os.path.join(PROJECT_ROOT, rel_cv_walk.replace('/', os.sep))
                cv_thumb = make_thumbnail(abs_cv_walk, 'spriteMode: 2', '0', f'runtime_{go_n}') if os.path.exists(abs_cv_walk) else None
                cx, cy = gx - 64 * 0.5, gy - 64 * 0.5
                lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
                npcs.append({
                    'go_name': f'{go_n} (runtime)',
                    'name': d_name,
                    'role': role_lbl,
                    'map_key': 'FantasiaCentaurVillageRoot',
                    'map': 'Làng Nhân Mã',
                    'world': 'Fantasia',
                    'unlock': 'Mở sẵn',
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'note': dlg,
                    'sprite': rel_cv_walk,
                    'walk_sprite': rel_cv_walk,
                    'attack_sprite': '—',
                    'thumb': cv_thumb,
                })

        # Runtime-spawned recruitable Centaur Companion (FantasiaCentaurVillageMap25D.EnsureCentaurCompanion)
        if not any(r['go_name'].startswith('CentaurCompanion_NPC') for r in npcs):
            rel_cc_walk = 'Assets/Resources/FantasiaCentaur/CentaurCompanion_WalkSheet.png'
            rel_cc_atk = 'Assets/Resources/FantasiaCentaur/CentaurCompanion_AttackSheet.png'
            abs_cc_walk = os.path.join(PROJECT_ROOT, rel_cc_walk.replace('/', os.sep))
            cx, cy = 34.0 - 64 * 0.5, 17.5 - 64 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            cc_thumb = make_thumbnail(abs_cc_walk, 'spriteMode: 2', '0', 'runtime_CentaurCompanion_NPC') if os.path.exists(abs_cc_walk) else None
            npcs.append({
                'go_name': 'CentaurCompanion_NPC (runtime)',
                'name': 'Nữ Kiếm Khách Nhân Mã',
                'role': 'Đồng hành chiến đấu',
                'map_key': 'FantasiaCentaurVillageRoot',
                'map': 'Làng Nhân Mã',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (34.0, 17.5)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Có thể mời đồng hành trực tiếp (ATK 22, SPD 2.25, tối đa 4 đồng hành) — đứng trên trục đường chính nối Cổng Đông Bắc với quảng trường Lửa Thiêng.',
                'sprite': rel_cc_walk,
                'walk_sprite': rel_cc_walk,
                'attack_sprite': rel_cc_atk,
                'thumb': cc_thumb,
            })

        # Runtime-spawned recruitable Grand Plains Witch Companion (FantasiaGrandPlainsMap25D.EnsureWitchCompanion)
        if not any(r['go_name'].startswith('GrandPlainsWitch_NPC') for r in npcs):
            rel_gw_walk = 'Assets/Resources/FantasiaGrandPlains/GrandPlainsWitch_WalkSheet.png'
            rel_gw_atk = 'Assets/Resources/FantasiaGrandPlains/GrandPlainsWitch_AttackSheet.png'
            abs_gw_walk = os.path.join(PROJECT_ROOT, rel_gw_walk.replace('/', os.sep))
            cx, cy = 62.2 - 128 * 0.5, 17.5 - 128 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            gw_thumb = make_thumbnail(abs_gw_walk, 'spriteMode: 2', '0', 'runtime_GrandPlainsWitch_NPC') if os.path.exists(abs_gw_walk) else None
            npcs.append({
                'go_name': 'GrandPlainsWitch_NPC (runtime)',
                'name': 'Nữ Phù Thủy Ánh Tím',
                'role': 'Đồng hành chiến đấu',
                'map_key': 'FantasiaGrandPlainsRoot',
                'map': 'Đại Đồng Bằng Fantasia',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (62.2, 17.5)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Có thể mời đồng hành trực tiếp (ATK 24, tầm phép 2.30, tối đa 4 đồng hành) — đứng thoáng cạnh trục đường chính ngay sau cổng từ Kinh thành.',
                'sprite': rel_gw_walk,
                'walk_sprite': rel_gw_walk,
                'attack_sprite': rel_gw_atk,
                'thumb': gw_thumb,
            })

        # Pending Miko Shrine Guardian (skipped automatically once Unity saves FantasiaMikoShrineRoot into SampleScene.unity)
        pending_miko_count = 0
        if not any(r['map_key'] == 'FantasiaMikoShrineRoot' for r in npcs):
            rel_sp = 'Assets/Sprites/FantasiaMikoShrine/MikoGuardian_WalkSheet.png'
            abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
            cx, cy = 26.0 - 52 * 0.5, 18.0 - 52 * 0.5
            lx, ly = (cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5)
            thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', 'pending_MikoGuardian') if os.path.exists(abs_sp) else None
            npcs.append({
                'go_name': 'MikoGuardian_NPC (chờ Unity lưu)',
                'name': 'Hộ Vệ Đền Miko',
                'role': 'Đồng hành chiến đấu',
                'map_key': 'FantasiaMikoShrineRoot',
                'map': 'Đền Thờ Miko',
                'world': 'Fantasia',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (26.0, 18.0)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Có thể mời đồng hành (tối đa 4 đồng hành) — Ta canh giữ bậc thềm chính điện Ngôi Đền Miko này suốt ngày đêm.',
                'sprite': rel_sp,
                'walk_sprite': rel_sp,
                'attack_sprite': 'Assets/Sprites/FantasiaMikoShrine/MikoGuardian_AttackSheet.png',
                'thumb': thumb_p,
            })
            pending_miko_count = 1

        # Hospital & BikeShop staff NPCs were removed completely per user request.
        # Pending Office Thảo NPC (skipped automatically once Unity saves OfficeThao_NPC into SampleScene.unity)
        pending_office_thao = 0
        if not any(r['map_key'] == 'CompanyOfficeRoot' and 'Thảo' in r['name'] for r in npcs):
            rel_sp = 'Assets/Sprites/OfficeThaoSheet.png'
            abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
            cx, cy = 6.8 - 24 * 0.5, 9.2 - 15 * 0.5
            lx, ly = (cx - cy) * (1.26 * 0.5), -(cx + cy) * (0.63 * 0.5)
            tp = None
            if os.path.exists(abs_sp):
                fake_meta = 'spriteMode: 2\n  rect:\n    x: 0\n    y: 567\n    width: 168\n    height: 189\n'
                tp = make_thumbnail(abs_sp, fake_meta, '0', 'pending_OfficeThao')
            npcs.append({
                'go_name': 'OfficeThao_NPC (chờ Unity lưu)',
                'name': 'Thảo',
                'role': 'Nhân viên văn phòng',
                'map_key': 'CompanyOfficeRoot',
                'map': 'Công ty',
                'world': 'Thế giới thực',
                'unlock': 'Mở sẵn',
                'pos': f'Grid (6.8, 9.2)\nLocal ({lx:.2f}, {ly:.2f})',
                'note': 'Tuần tra 4 hướng trong văn phòng — Hôm nay sprint có kịp deadline không đó?',
                'sprite': rel_sp,
                'walk_sprite': rel_sp,
                'attack_sprite': '—',
                'thumb': tp,
            })
            pending_office_thao = 1

        # If SetupSkeletonRealm.cs has not been executed/saved into SampleScene.unity yet,
        # append the 21 pending Skeleton Realm enemies so the catalog stays up-to-date.
        # Once SampleScene.unity contains FantasiaSkeletonRealmRoot, this block is skipped automatically.
        pending_skeleton_count = 0
        if not any(e['map_key'] == 'FantasiaSkeletonRealmRoot' for e in enemies):
            def sk_grid_to_local(gx, gy):
                cx = gx - 88 * 0.5
                cy = gy - 88 * 0.5
                return ((cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5))

            sk_defs = [
                ('SkeletonKing_Boss', 'Vua Xương', 'Boss', 44.0, 21.0, 520, 34, 420,
                 'Assets/Sprites/FantasiaSkeleton/Units/SkeletonKing_WalkSheet.png',
                 'Assets/Sprites/FantasiaSkeleton/Units/SkeletonKing_AttackSheet.png'),
            ]
            w_coords = [
                (39, 71), (49, 71), (44, 57), (39, 47), (49, 47),
                (16, 46), (24, 46), (64, 46), (72, 46), (44, 35),
                (35, 20), (53, 20),
            ]
            for i, (gx, gy) in enumerate(w_coords, 1):
                sk_defs.append((f'SkeletonWarrior_{i:02d}', 'Chiến binh Xương', 'Quái thường', float(gx), float(gy), 85, 16, 55,
                                'Assets/Sprites/FantasiaSkeleton/Units/SkeletonWarrior_WalkSheet.png',
                                'Assets/Sprites/FantasiaSkeleton/Units/SkeletonWarrior_AttackSheet.png'))
            a_coords = [
                (36, 74), (52, 74), (22, 32), (66, 32),
                (16, 54), (72, 54), (32, 16), (56, 16),
            ]
            for i, (gx, gy) in enumerate(a_coords, 1):
                sk_defs.append((f'SkeletonArcher_{i:02d}', 'Cung thủ Xương', 'Quái thường', float(gx), float(gy), 65, 20, 65,
                                'Assets/Sprites/FantasiaSkeleton/Units/SkeletonArcher_WalkSheet.png',
                                'Assets/Sprites/FantasiaSkeleton/Units/SkeletonArcher_AttackSheet.png'))

            for go_name, ename, etype, gx, gy, hp, atk, xp, rel_sp, rel_atk in sk_defs:
                abs_sp = os.path.join(PROJECT_ROOT, rel_sp.replace('/', os.sep))
                lx, ly = sk_grid_to_local(gx, gy)
                thumb_p = make_thumbnail(abs_sp, 'spriteMode: 2', '0', f'pending_{ename}') if os.path.exists(abs_sp) else None
                enemies.append({
                    'go_name': f'{go_name} (chờ Unity lưu)',
                    'name': ename,
                    'type': etype,
                    'map_key': 'FantasiaSkeletonRealmRoot',
                    'map': 'Lãnh địa Người Xương',
                    'world': 'Fantasia',
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'hp': hp,
                    'atk': atk,
                    'xp': xp,
                    'sprite': rel_sp,
                    'walk_sprite': rel_sp,
                    'attack_sprite': rel_atk,
                    'thumb': thumb_p,
                })
            pending_skeleton_count = len(sk_defs)

        # If SetupDesertMonsters.cs has not been executed/saved into SampleScene.unity yet,
        # append the 7 pending Sa Mạc Hoàng Kim Cactus Monsters so the Excel catalog stays complete.
        # Once SampleScene.unity contains CactusMonster_01..06 / CactusKing_Boss, this block skips automatically.
        pending_desert_count = 0
        if not any(e['map_key'] == 'FantasiaDesertRoot' for e in enemies):
            def ds_grid_to_local(gx, gy):
                cx = gx - 84 * 0.5
                cy = gy - 84 * 0.5
                return ((cx - cy) * (0.94 * 0.5), -(cx + cy) * (0.47 * 0.5))

            ds_walk = 'Assets/Sprites/FantasiaDesert/CactusMonsterWalkSheet.png'
            ds_atk = 'Assets/Sprites/FantasiaDesert/CactusMonsterAttackSheet.png'
            ds_defs = [
                ('CactusKing_Boss', 'Vua Xương Rồng', 'Boss', 72.0, 36.0, 280, 22, 240),
                ('CactusMonster_01', 'Quái Xương Rồng', 'Quái thường', 32.0, 22.0, 95, 15, 65),
                ('CactusMonster_02', 'Quái Xương Rồng', 'Quái thường', 48.0, 24.0, 95, 15, 65),
                ('CactusMonster_03', 'Quái Xương Rồng', 'Quái thường', 58.0, 52.0, 95, 15, 65),
                ('CactusMonster_04', 'Quái Xương Rồng', 'Quái thường', 68.0, 62.0, 95, 15, 65),
                ('CactusMonster_05', 'Quái Xương Rồng', 'Quái thường', 28.0, 70.0, 95, 15, 65),
                ('CactusMonster_06', 'Quái Xương Rồng', 'Quái thường', 44.0, 72.0, 95, 15, 65),
            ]
            abs_ds_walk = os.path.join(PROJECT_ROOT, ds_walk.replace('/', os.sep))
            for go_name, ename, etype, gx, gy, hp, atk, xp in ds_defs:
                lx, ly = ds_grid_to_local(gx, gy)
                thumb_p = make_thumbnail(abs_ds_walk, 'spriteMode: 2', '0', f'pending_{ename}') if os.path.exists(abs_ds_walk) else None
                enemies.append({
                    'go_name': f'{go_name} (chờ Unity lưu)',
                    'name': ename,
                    'type': etype,
                    'map_key': 'FantasiaDesertRoot',
                    'map': 'Sa Mạc Hoàng Kim',
                    'world': 'Fantasia',
                    'pos': f'Grid ({gx:.1f}, {gy:.1f})\nLocal ({lx:.2f}, {ly:.2f})',
                    'hp': hp,
                    'atk': atk,
                    'xp': xp,
                    'sprite': ds_walk,
                    'walk_sprite': ds_walk,
                    'attack_sprite': ds_atk,
                    'thumb': thumb_p,
                })
            pending_desert_count = len(ds_defs)

        role_priority = {
            'Thủ lĩnh / Lãnh đạo': 0, 'Đội trưởng / Luyện tập': 1, 'Đồng hành chiến đấu': 2,
            'Thương nhân / Dịch vụ': 3, 'Lính gác / Vệ binh': 4, 'Người dân / Cư dân': 5, 'Khán giả': 6,
        }
        map_idx = lambda mk: MAP_ORDER.index(mk) if mk in MAP_ORDER else 999
        npcs.sort(key=lambda r: (map_idx(r['map_key']), role_priority.get(r['role'], 5), r['name'].lower()))
        enemies.sort(key=lambda r: (map_idx(r['map_key']), 0 if r['type'] == 'Boss' else 1, r['name'].lower()))

        # Preserve any user-entered planning columns ("Địa điểm muốn gán", "Đường link Avatar",
        # "Tên muốn đổi") from the previous workbook so re-running this script never wipes out user work.
        saved_assignments = {}
        saved_avatars = {}
        saved_renames = {}
        UNASSIGNED_MAP_LABEL = 'Điện Lưu Trữ (Kho Nhân Vật)'
        ASSIGNED_PLACEHOLDER = '— (đã phân)'
        if os.path.exists(OUT_XLSX):
            try:
                prev_wb = openpyxl.load_workbook(OUT_XLSX, data_only=True)
                if 'Danh Sách NPC' in prev_wb.sheetnames:
                    prev_ws = prev_wb['Danh Sách NPC']
                    assign_col = avatar_col = rename_col = go_col = None
                    for ci in range(1, prev_ws.max_column + 1):
                        hv = str(prev_ws.cell(4, ci).value or '').strip()
                        if hv == 'Địa điểm muốn gán':
                            assign_col = ci
                        elif hv == 'Đường link Avatar':
                            avatar_col = ci
                        elif hv == 'Tên muốn đổi':
                            rename_col = ci
                        elif hv == 'Mã GameObject':
                            go_col = ci
                    if go_col:
                        for rr in range(5, prev_ws.max_row + 1):
                            go_v = str(prev_ws.cell(rr, go_col).value or '').strip()
                            if not go_v:
                                continue
                            if assign_col:
                                val = prev_ws.cell(rr, assign_col).value
                                if val is not None:
                                    s_val = str(val).strip()
                                    if s_val and s_val != ASSIGNED_PLACEHOLDER:
                                        saved_assignments[go_v] = s_val
                            if avatar_col:
                                val = prev_ws.cell(rr, avatar_col).value
                                if val is not None:
                                    s_val = str(val).strip()
                                    if s_val:
                                        saved_avatars[go_v] = s_val
                            if rename_col:
                                val = prev_ws.cell(rr, rename_col).value
                                if val is not None:
                                    s_val = str(val).strip()
                                    if s_val:
                                        saved_renames[go_v] = s_val
                prev_wb.close()
            except Exception as ex:
                print(f'WARN: Could not read previous planning columns from {OUT_XLSX}: {ex}')

        wb = openpyxl.Workbook()
        NAVY, SLATE_HDR, GOLD = '16213E', '223254', 'E2B857'
        ROW_ALT, BORDER_COL = 'F4F7FC', 'C9D3E6'
        REAL_FILL, FAN_FILL, LOCK_FILL, GREEN_FILL = 'EBF5FB', 'FEF9E7', 'FDEDEC', 'EAFAF1'
        TEXT_DARK, TEXT_MUTED = '1C2434', '5A667E'
        thin = Side(border_style='thin', color=BORDER_COL)
        med_gold = Side(border_style='medium', color=GOLD)
        border_cell = Border(left=thin, right=thin, top=thin, bottom=thin)
        border_hdr = Border(left=thin, right=thin, top=med_gold, bottom=med_gold)

        def style_banner(ws, max_col, title, subtitle):
            ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=max_col)
            c1 = ws.cell(1, 1, title)
            c1.font = Font(name='Segoe UI', size=16, bold=True, color=GOLD)
            c1.fill = PatternFill('solid', fgColor=NAVY)
            c1.alignment = Alignment(horizontal='center', vertical='center')
            ws.row_dimensions[1].height = 36
            ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=max_col)
            c2 = ws.cell(2, 1, subtitle)
            c2.font = Font(name='Segoe UI', size=10, italic=True, color='DCE4F5')
            c2.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c2.alignment = Alignment(horizontal='center', vertical='center')
            ws.row_dimensions[2].height = 22
            ws.row_dimensions[3].height = 8

        n_npc, n_en = len(npcs), len(enemies)
        uniq_pngs = len({r['sprite'] for r in npcs if r['sprite']})

        ws_sum = wb.active
        ws_sum.title = 'Tổng Quan'
        ws_sum.views.sheetView[0].showGridLines = False
        sum_sub = 'Dữ liệu trích xuất trực tiếp từ Assets/Scenes/SampleScene.unity (Tools/build_npc_excel.py)'
        pending_parts = []
        if pending_vault_count > 0:
            pending_parts.append(f'{pending_vault_count} NPC Điện Lưu Trữ từ SetupReserveVaultNPCs.cs')
        if pending_extra_vault_count > 0:
            pending_parts.append(f'{pending_extra_vault_count} NPC Điện Lưu Trữ mới từ extra_vault_manifest.json (runtime)')
        if reassigned_npc_count > 0:
            pending_parts.append(f'{reassigned_npc_count} NPC đã phân vào 34 map từ assigned_npcs_manifest.json')
        if pending_forest_elf > 0:
            pending_parts.append(f'{pending_forest_elf} NPC Làng rừng từ SetupForestElfArcher.cs')
        if pending_miko_count > 0:
            pending_parts.append(f'{pending_miko_count} NPC Đền Thờ Miko từ SetupMikoShrine.cs')
        if pending_office_thao > 0:
            pending_parts.append(f'{pending_office_thao} NPC Công ty từ SetupOfficeThao.cs')
        if pending_skeleton_count > 0:
            pending_parts.append(f'{pending_skeleton_count} quái Lãnh địa Người Xương từ SetupSkeletonRealm.cs')
        if pending_desert_count > 0:
            pending_parts.append(f'{pending_desert_count} quái Sa Mạc Hoàng Kim từ SetupDesertMonsters.cs')
        if pending_parts:
            sum_sub += ' — Bao gồm ' + ' & '.join(pending_parts) + ' (chờ Unity lưu scene)'
        style_banner(ws_sum, 8, 'FANTASIA CHRONICLES — DANH MỤC MAP, NPC, QUÁI & VẬT PHẨM', sum_sub)

        n_maps = len(MAP_ORDER)
        n_items = len(ITEM_CATALOG)
        kpis = [
            (1, 2, 'TỔNG NPC THÂN THIỆN', f"=COUNTA('Danh Sách NPC'!A5:A{4+n_npc})", NAVY, GOLD),
            (3, 4, 'TỔNG QUÁI VẬT / BOSS', f"=COUNTA('Quái Vật'!A5:A{4+n_en})", '5B2C2C', 'FFD6D6'),
            (5, 6, 'TỔNG SỐ BẢN ĐỒ', f"=COUNTA('Danh Sách Map'!A5:A{4+n_maps})", '1F4E5F', 'C8F4F9'),
            (7, 8, 'SPRITE NPC ĐỘC NHẤT', uniq_pngs, '2C4C3B', 'D4F5E2'),
        ]
        for cs, ce, lbl, val, bg, fg in kpis:
            ws_sum.merge_cells(start_row=4, start_column=cs, end_row=4, end_column=ce)
            cl = ws_sum.cell(4, cs, lbl)
            cl.font = Font(name='Segoe UI', size=9, bold=True, color='DCE4F5')
            cl.fill = PatternFill('solid', fgColor=bg)
            cl.alignment = Alignment(horizontal='center', vertical='center')
            ws_sum.merge_cells(start_row=5, start_column=cs, end_row=5, end_column=ce)
            cv = ws_sum.cell(5, cs, val)
            cv.font = Font(name='Segoe UI', size=18, bold=True, color=fg)
            cv.fill = PatternFill('solid', fgColor=bg)
            cv.alignment = Alignment(horizontal='center', vertical='center')
        ws_sum.row_dimensions[4].height = 20
        ws_sum.row_dimensions[5].height = 34
        ws_sum.row_dimensions[6].height = 6

        item_rng = f"'Vật Phẩm & Vũ Khí'!D5:D{4+n_items}"
        kpis_row2 = [
            (1, 2, 'TỔNG VẬT PHẨM & VŨ KHÍ', f"=COUNTA('Vật Phẩm & Vũ Khí'!A5:A{4+n_items})", '3B2F54', 'E9D8FD'),
            (3, 4, 'VŨ KHÍ', f'=COUNTIF({item_rng}, "Vũ khí")', '4A3728', 'FDEBD0'),
            (5, 6, 'TIÊU HAO & THUỐC',
             f'=COUNTIF({item_rng},"Thuốc (Fantasia)")+COUNTIF({item_rng},"Thuốc EXP (Dùng ngay)")'
             f'+COUNTIF({item_rng},"Lương thực (Fantasia)")+COUNTIF({item_rng},"Đồ ăn / Thức uống")'
             f'+COUNTIF({item_rng},"Dược phẩm / Đồ uống")',
             '1F4B3F', 'D4F5E2'),
            (7, 8, 'VẬT PHẨM QUAN TRỌNG', f'=COUNTIF({item_rng}, "Vật phẩm quan trọng")', '4A4024', GOLD),
        ]
        for cs, ce, lbl, val, bg, fg in kpis_row2:
            ws_sum.merge_cells(start_row=7, start_column=cs, end_row=7, end_column=ce)
            cl = ws_sum.cell(7, cs, lbl)
            cl.font = Font(name='Segoe UI', size=9, bold=True, color='DCE4F5')
            cl.fill = PatternFill('solid', fgColor=bg)
            cl.alignment = Alignment(horizontal='center', vertical='center')
            ws_sum.merge_cells(start_row=8, start_column=cs, end_row=8, end_column=ce)
            cv = ws_sum.cell(8, cs, val)
            cv.font = Font(name='Segoe UI', size=16, bold=True, color=fg)
            cv.fill = PatternFill('solid', fgColor=bg)
            cv.alignment = Alignment(horizontal='center', vertical='center')
        ws_sum.row_dimensions[7].height = 19
        ws_sum.row_dimensions[8].height = 30
        ws_sum.row_dimensions[9].height = 10

        sum_headers = ['STT', 'Bản đồ (Map)', 'Thế giới', 'Mở khóa', 'Số NPC', 'Đồng hành', 'Thương nhân / DV', 'Quái vật']
        ws_sum.row_dimensions[10].height = 28
        for ci, h in enumerate(sum_headers, 1):
            c = ws_sum.cell(10, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        present_maps = [k for k in MAP_ORDER if any(r['map_key'] == k for r in npcs) or any(e['map_key'] == k for e in enemies)]
        extra_maps = sorted({r['map_key'] for r in npcs}.union({e['map_key'] for e in enemies}) - set(present_maps))
        present_maps.extend(extra_maps)

        for ri, mk in enumerate(present_maps, 11):
            mlabel, wlabel, ulabel, _ = MAP_INFO.get(mk, (mk, 'Khác', 'Mở sẵn', None))
            fill_bg = LOCK_FILL if 'Allow' in ulabel else (REAL_FILL if wlabel == 'Thế giới thực' else FAN_FILL)
            row_vals = [
                ri - 10, mlabel, wlabel, ulabel,
                f"=COUNTIF('Danh Sách NPC'!E5:E{4+n_npc}, B{ri})",
                f"=COUNTIFS('Danh Sách NPC'!E5:E{4+n_npc}, B{ri}, 'Danh Sách NPC'!D5:D{4+n_npc}, \"Đồng hành chiến đấu\")",
                f"=COUNTIFS('Danh Sách NPC'!E5:E{4+n_npc}, B{ri}, 'Danh Sách NPC'!D5:D{4+n_npc}, \"Thương nhân / Dịch vụ\")",
                f"=COUNTIF('Quái Vật'!E5:E{4+n_en}, B{ri})",
            ]
            ws_sum.row_dimensions[ri].height = 23
            for ci, v in enumerate(row_vals, 1):
                c = ws_sum.cell(ri, ci, v)
                c.border = border_cell
                c.font = Font(name='Segoe UI', size=10, bold=(ci == 2), color=TEXT_DARK)
                c.fill = PatternFill('solid', fgColor=fill_bg if ci in (2, 3, 4) else ('FFFFFF' if ri % 2 == 0 else ROW_ALT))
                c.alignment = Alignment(horizontal='left' if ci == 2 else 'center', vertical='center')

        tot_row = 11 + len(present_maps)
        ws_sum.row_dimensions[tot_row].height = 26
        ws_sum.cell(tot_row, 2, 'TỔNG CỘNG')
        for ci in range(5, 9):
            cl = get_column_letter(ci)
            ws_sum.cell(tot_row, ci, f'=SUM({cl}11:{cl}{tot_row-1})')
        for ci in range(1, 9):
            c = ws_sum.cell(tot_row, ci)
            c.font = Font(name='Segoe UI', size=10, bold=True, color=GOLD)
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.border = border_hdr
            c.alignment = Alignment(horizontal='left' if ci == 2 else 'center', vertical='center')
        for ci, w in enumerate([7, 32, 16, 20, 11, 13, 18, 11], 1):
            ws_sum.column_dimensions[get_column_letter(ci)].width = w

        # New sheet: Danh Sách Map (all maps with real isometric diorama preview thumbnails!)
        ws_map = wb.create_sheet('Danh Sách Map')
        style_banner(ws_map, 12, f'DANH SÁCH TOÀN BỘ BẢN ĐỒ ({n_maps} KHU VỰC)',
                     'Ảnh minh hoạ isometric ghép trực tiếp từ tile nền & kiến trúc thực tế của từng bản đồ trong Assets/Sprites/')
        map_headers = [
            'STT', 'Hình ảnh Map', 'Tên bản đồ', 'Thế giới', 'Mở khóa', 'Kích thước',
            'Số NPC', 'Số Quái / Boss', 'Mã Root (GameObject)', 'Script Map', 'Thư mục Sprite',
            'NV muốn gán thêm'
        ]
        ws_map.row_dimensions[4].height = 30
        for ci, h in enumerate(map_headers, 1):
            c = ws_map.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor='1B5E3A' if ci == 12 else '1F4E5F')
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        map_thumb_count = 0
        for i, mk in enumerate(MAP_ORDER, 1):
            mr = 4 + i
            mlabel, wlabel, ulabel, map_script = MAP_INFO[mk]
            spec = MAP_SPECS.get(mk)
            size_lbl = spec[0] if spec else '—'
            sp_folder = spec[1] if spec else '—'
            script_lbl = f'{map_script}.cs' if map_script else '—'
            alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
            w_bg = LOCK_FILL if 'Allow' in ulabel else (REAL_FILL if wlabel == 'Thế giới thực' else FAN_FILL)

            vals = [
                i, '', mlabel, wlabel, ulabel, size_lbl,
                f"=COUNTIF('Danh Sách NPC'!E5:E{4+n_npc}, C{mr})",
                f"=COUNTIF('Quái Vật'!E5:E{4+n_en}, C{mr})",
                mk, script_lbl, sp_folder,
                f"=COUNTIF('Danh Sách NPC'!$L$5:$L${4+n_npc}, C{mr})"
            ]
            ws_map.row_dimensions[mr].height = 108
            for ci, v in enumerate(vals, 1):
                c = ws_map.cell(mr, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor=w_bg if ci in (3, 4, 5) else ('FFFBEB' if ci == 12 else alt_bg))
                c.font = Font(name='Segoe UI', size=10 if ci in (1, 2, 3, 4, 5, 6, 7, 8, 12) else 9,
                              bold=(ci in (1, 3, 7, 8, 12)),
                              color='196F3D' if ci == 12 else (TEXT_MUTED if ci in (9, 10, 11) else TEXT_DARK))
                c.alignment = Alignment(horizontal='center' if ci in (1, 2, 4, 5, 6, 7, 8, 12) else 'left',
                                        vertical='center', wrap_text=True)

            out_map_png = os.path.join(thumb_dir, f'map_{mk}.png')
            made = build_map_thumbnail(mk, SPRITES_DIR, out_map_png, size=(240, 135))
            if made and os.path.exists(made):
                mimg = XLImage(made)
                mimg.width, mimg.height = 240, 135
                ws_map.add_image(mimg, f'B{mr}')
                map_thumb_count += 1

        ws_map.conditional_formatting.add(
            f'L5:L{4+n_maps}',
            FormulaRule(
                formula=['L5>0'],
                fill=PatternFill('solid', fgColor='D4F5E2'),
                font=Font(name='Segoe UI', size=10, bold=True, color='145A32'),
            )
        )
        for ci, w in enumerate([6, 35, 29, 15, 20, 12, 10, 14, 28, 30, 36, 18], 1):
            ws_map.column_dimensions[get_column_letter(ci)].width = w
        ws_map.freeze_panes = 'A5'
        ws_map.auto_filter.ref = f'A4:L{4+n_maps}'

        unassigned_count = sum(1 for r in npcs if r['map'] == UNASSIGNED_MAP_LABEL)
        ws_npc = wb.create_sheet('Danh Sách NPC')
        style_banner(
            ws_npc, 14,
            f'DANH SÁCH TOÀN BỘ NPC TRONG GAME ({n_npc} NHÂN VẬT)',
            f'{unassigned_count} NV chưa phân có dropdown ở cột L ("Địa điểm muốn gán") • Cột M ("Đường link Avatar"): để trống dùng avatar mặc định • Cột N ("Tên muốn đổi"): nhập tên mới nếu cần'
        )
        npc_headers = ['STT', 'Hình ảnh', 'Tên NPC', 'Vai trò / Phân loại', 'Bản đồ (Map)',
                       'Thế giới', 'Vị trí (Grid / Local)', 'Tương tác / Thoại mẫu', 'Mã GameObject',
                       'Sprite Di Chuyển', 'Sprite Chiến Đấu', 'Địa điểm muốn gán',
                       'Đường link Avatar', 'Tên muốn đổi']
        ws_npc.row_dimensions[4].height = 30
        for ci, h in enumerate(npc_headers, 1):
            c = ws_npc.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color=GOLD if ci >= 12 else 'FFFFFF')
            hdr_bg = '1B5E3A' if ci == 12 else ('1F4E78' if ci == 13 else ('6C3483' if ci == 14 else SLATE_HDR))
            c.fill = PatternFill('solid', fgColor=hdr_bg)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        dv_assign = DataValidation(
            type='list',
            formula1=f"'Danh Sách Map'!$C$5:$C${4+n_maps}",
            allow_blank=True,
            showDropDown=False,
        )
        dv_assign.errorStyle = 'information'
        dv_assign.errorTitle = 'Tên địa điểm tự nhập'
        dv_assign.error = 'Bạn có thể chọn từ danh sách 48 bản đồ có sẵn hoặc giữ ghi chú tự nhập.'
        dv_assign.promptTitle = 'Địa điểm muốn gán'
        dv_assign.prompt = 'Chọn bản đồ đích từ danh sách thả xuống (hoặc nhập tên map mới).'
        ws_npc.add_data_validation(dv_assign)

        unassigned_rows = []
        preserved_count = preserved_avatar_count = preserved_rename_count = 0
        for i, r in enumerate(npcs, 1):
            er = 4 + i
            ws_npc.row_dimensions[er].height = 78
            alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
            map_bg = LOCK_FILL if 'Allow' in r['unlock'] else (REAL_FILL if r['world'] == 'Thế giới thực' else FAN_FILL)
            role_bg = 'FDEBD0' if r['role'] == 'Thủ lĩnh / Lãnh đạo' else (
                GREEN_FILL if r['role'] == 'Đồng hành chiến đấu' else (
                    'E8DAEF' if r['role'] == 'Thương nhân / Dịch vụ' else alt_bg
                )
            )
            is_unassigned = (r['map'] == UNASSIGNED_MAP_LABEL)
            if is_unassigned:
                assign_val = saved_assignments.get(r['go_name'], '')
                if assign_val:
                    preserved_count += 1
                unassigned_rows.append(er)
            elif r['go_name'] in assigned_map_names:
                assign_val = ASSIGNED_PLACEHOLDER
            else:
                assign_val = saved_assignments.get(r['go_name'], ASSIGNED_PLACEHOLDER)

            avatar_val = saved_avatars.get(r['go_name'], '')
            if avatar_val:
                preserved_avatar_count += 1
            rename_val = saved_renames.get(r['go_name'], '')
            if rename_val:
                preserved_rename_count += 1

            vals = [i, '', r['name'], r['role'], r['map'], r['world'], r['pos'], r['note'], r['go_name'], r['walk_sprite'], r['attack_sprite'], assign_val, avatar_val, rename_val]
            for ci, v in enumerate(vals, 1):
                c = ws_npc.cell(er, ci, v)
                c.border = border_cell
                if ci == 12:
                    if is_unassigned:
                        c.fill = PatternFill('solid', fgColor='D4F5E2' if v else 'FFF8DC')
                        c.font = Font(name='Segoe UI', size=10, bold=bool(v), color='145A32' if v else TEXT_DARK)
                        c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
                    else:
                        has_custom = (v and v != ASSIGNED_PLACEHOLDER)
                        c.fill = PatternFill('solid', fgColor='D4F5E2' if has_custom else 'F2F4F8')
                        c.font = Font(name='Segoe UI', size=9, bold=bool(has_custom), italic=not has_custom,
                                      color='145A32' if has_custom else '8A94A6')
                        c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
                elif ci == 13:
                    c.fill = PatternFill('solid', fgColor='D4F5E2' if v else 'F0F8FF')
                    c.font = Font(name='Segoe UI', size=9, color='1B4F72' if v else TEXT_MUTED)
                    c.alignment = Alignment(horizontal='left', vertical='center', wrap_text=True)
                elif ci == 14:
                    c.fill = PatternFill('solid', fgColor='D4F5E2' if v else 'FAF5FF')
                    c.font = Font(name='Segoe UI', size=10, bold=bool(v), color='145A32' if v else TEXT_DARK)
                    c.alignment = Alignment(horizontal='left', vertical='center', wrap_text=True)
                else:
                    c.fill = PatternFill('solid', fgColor=map_bg if ci == 5 else (role_bg if ci == 4 else alt_bg))
                    c.font = Font(name='Segoe UI', size=10 if ci in (1, 3, 4, 5, 6) else 9,
                                  bold=(ci in (1, 3)), color=TEXT_MUTED if ci in (9, 10, 11) else TEXT_DARK)
                    c.alignment = Alignment(horizontal='center' if (ci in (1, 2, 4, 6, 7) or (ci == 11 and v == '—')) else 'left',
                                            vertical='center', wrap_text=True)

            # Use custom avatar file if provided locally OR bundled in Assets/Resources/NpcAvatars/<go_name>.png
            thumb_to_use = r['thumb']
            cand = None
            if avatar_val and not avatar_val.lower().startswith(('http://', 'https://')):
                c_path = avatar_val if os.path.isabs(avatar_val) else os.path.join(PROJECT_ROOT, avatar_val)
                if os.path.isfile(c_path):
                    cand = c_path
            if cand is None and r.get('go_name'):
                res_av = os.path.join(PROJECT_ROOT, 'Assets', 'Resources', 'NpcAvatars', f"{r['go_name']}.png")
                if os.path.isfile(res_av):
                    cand = res_av
            if cand is not None:
                try:
                    av_im = Image.open(cand).convert('RGBA')
                    av_im.thumbnail((86, 90), Image.LANCZOS)
                    av_card = Image.new('RGBA', (90, 94), (38, 46, 62, 255))
                    av_card.alpha_composite(av_im, ((90 - av_im.width) // 2, (94 - av_im.height) // 2))
                    av_out = os.path.join(thumb_dir, f'custom_av_{i:04d}.png')
                    av_card.save(av_out)
                    thumb_to_use = av_out
                except Exception as ex:
                    print(f'WARN: Could not load custom avatar "{cand}" for {r["name"]}: {ex}')
            if thumb_to_use and os.path.exists(thumb_to_use):
                img = XLImage(thumb_to_use)
                img.width, img.height = 86, 90
                ws_npc.add_image(img, f'B{er}')

        # Attach dropdown validation to all unassigned NPC rows (grouped into contiguous ranges)
        if unassigned_rows:
            s_r = prev_r = unassigned_rows[0]
            for rr in unassigned_rows[1:] + [None]:
                if rr is not None and rr == prev_r + 1:
                    prev_r = rr
                    continue
                dv_assign.add(f'L{s_r}:L{prev_r}')
                if rr is not None:
                    s_r = prev_r = rr

            # Highlight newly filled cells green automatically in Excel/Calc
            ws_npc.conditional_formatting.add(
                f'L{min(unassigned_rows)}:L{max(unassigned_rows)}',
                FormulaRule(
                    formula=[f'AND(LEN(TRIM(L{min(unassigned_rows)}))>0, L{min(unassigned_rows)}<>"{ASSIGNED_PLACEHOLDER}")'],
                    fill=PatternFill('solid', fgColor='D4F5E2'),
                    font=Font(name='Segoe UI', size=10, bold=True, color='145A32'),
                )
            )

        # Highlight filled Avatar URL (M) & Rename (N) cells automatically in green
        if n_npc > 0:
            ws_npc.conditional_formatting.add(
                f'M5:M{4+n_npc}',
                FormulaRule(
                    formula=['LEN(TRIM(M5))>0'],
                    fill=PatternFill('solid', fgColor='D4F5E2'),
                    font=Font(name='Segoe UI', size=9, color='145A32'),
                )
            )
            ws_npc.conditional_formatting.add(
                f'N5:N{4+n_npc}',
                FormulaRule(
                    formula=['LEN(TRIM(N5))>0'],
                    fill=PatternFill('solid', fgColor='D4F5E2'),
                    font=Font(name='Segoe UI', size=10, bold=True, color='145A32'),
                )
            )

        for ci, w in enumerate([6, 14, 24, 22, 26, 15, 22, 36, 28, 40, 40, 30, 38, 26], 1):
            ws_npc.column_dimensions[get_column_letter(ci)].width = w
        ws_npc.freeze_panes = 'D5'
        ws_npc.auto_filter.ref = f'A4:N{4+n_npc}'
        if preserved_count > 0 or preserved_avatar_count > 0 or preserved_rename_count > 0:
            print(f'Preserved planning columns: {preserved_count} map assignment(s), {preserved_avatar_count} custom avatar(s), {preserved_rename_count} rename(s).')

        ws_en = wb.create_sheet('Quái Vật')
        en_sub = 'HP hiển thị theo chế độ Dễ (HP×2, ATK×1) | Vừa: HP×3, ATK×1.5 | Khó: HP×4.5, ATK×2 | Cực Khó: HP×7, ATK×3'
        pending_notes = []
        if pending_skeleton_count > 0:
            pending_notes.append(f'{pending_skeleton_count} quái Lãnh địa Người Xương từ SetupSkeletonRealm.cs')
        if pending_desert_count > 0:
            pending_notes.append(f'{pending_desert_count} quái Sa Mạc Hoàng Kim từ SetupDesertMonsters.cs')
        if pending_notes:
            en_sub += ' (' + '; '.join(pending_notes) + ' — chờ Unity lưu SampleScene.unity)'
        style_banner(ws_en, 12, f'DANH SÁCH QUÁI VẬT & BOSS ({n_en} MỤC TIÊU)', en_sub)
        en_headers = ['STT', 'Hình ảnh', 'Tên quái', 'Loại', 'Bản đồ (Map)', 'Thế giới', 'Vị trí (Grid / Local)', 'HP', 'ATK / XP', 'Mã GameObject', 'Sprite Di Chuyển', 'Sprite Chiến Đấu']
        ws_en.row_dimensions[4].height = 28
        for ci, h in enumerate(en_headers, 1):
            c = ws_en.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor='5B2C2C')
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        for i, e in enumerate(enemies, 1):
            er = 4 + i
            ws_en.row_dimensions[er].height = 78
            alt_bg = 'FFFFFF' if i % 2 == 1 else 'FDF2F2'
            base_hp = int(round(float(e['hp']))) if str(e['hp']).strip() != '' else 0
            base_atk = int(round(float(e['atk']))) if str(e['atk']).strip() != '' else 0
            hp_easy = base_hp * 2 if base_hp > 0 else e['hp']
            atk_easy = base_atk if base_atk > 0 else e['atk']
            hp_med = int(round(base_hp * 3.0)) if base_hp > 0 else ''
            hp_hard = int(round(base_hp * 4.5)) if base_hp > 0 else ''
            hp_ext = int(round(base_hp * 7.0)) if base_hp > 0 else ''
            atk_note = f"ATK {atk_easy}  |  XP {e['xp']}"
            if base_hp > 0:
                atk_note += f"\n(Vừa: {hp_med}/{int(round(base_atk*1.5))} • Khó: {hp_hard}/{int(round(base_atk*2.0))} • Cực Khó: {hp_ext}/{int(round(base_atk*3.0))})"
            vals = [i, '', e['name'], e['type'], e['map'], e['world'], e['pos'], hp_easy, atk_note, e['go_name'], e['walk_sprite'], e['attack_sprite']]
            for ci, v in enumerate(vals, 1):
                c = ws_en.cell(er, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor='FADBD8' if (ci == 4 and e['type'] == 'Boss') else alt_bg)
                c.font = Font(name='Segoe UI', size=10 if ci <= 8 else 9, bold=(ci in (1, 3, 4)), color=TEXT_MUTED if ci in (11, 12) else TEXT_DARK)
                c.alignment = Alignment(horizontal='center' if (ci in (1, 2, 4, 6, 7, 8, 9) or (ci == 12 and v == '—')) else 'left',
                                        vertical='center', wrap_text=True)
            if e['thumb'] and os.path.exists(e['thumb']):
                img = XLImage(e['thumb'])
                img.width, img.height = 86, 90
                ws_en.add_image(img, f'B{er}')

        for ci, w in enumerate([6, 14, 24, 15, 26, 14, 22, 10, 32, 22, 42, 42], 1):
            ws_en.column_dimensions[get_column_letter(ci)].width = w
        ws_en.freeze_panes = 'A5'
        ws_en.auto_filter.ref = f'A4:L{4+n_en}'

        # New sheet: Vật Phẩm & Vũ Khí (all verified weapons, potions, foods, services & key items)
        ws_item = wb.create_sheet('Vật Phẩm & Vũ Khí')
        style_banner(
            ws_item, 12,
            f'DANH SÁCH VẬT PHẨM & VŨ KHÍ ({n_items} MỤC)',
            'Trích xuất từ code & SampleScene.unity • Icon gốc lấy từ Assets/Resources & Assets/Sprites; mục chưa có PNG dùng ảnh minh hoạ tạm'
        )
        item_headers = [
            'STT', 'Hình ảnh', 'Tên vật phẩm', 'Phân loại', 'Độ hiếm / Ghi chú',
            'Chỉ số / Hiệu ứng', 'Giá mua', 'Nguồn lấy / NPC bán', 'Bản đồ (Map)',
            'Mô tả', 'Mã ID', 'Đường dẫn Sprite / Icon'
        ]
        ws_item.row_dimensions[4].height = 30
        for ci, h in enumerate(item_headers, 1):
            c = ws_item.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor='3B2F54')
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        cat_fills = {
            'Vũ khí': 'FDEBD0',
            'Thuốc (Fantasia)': 'FADBD8',
            'Thuốc EXP (Dùng ngay)': 'E8DAEF',
            'Lương thực (Fantasia)': 'FEF9E7',
            'Đồ ăn / Thức uống': 'EBF5FB',
            'Dược phẩm / Đồ uống': 'E8F8F5',
            'Vật phẩm quan trọng': 'FCF3CF',
        }
        item_real_icons = 0
        for i, it in enumerate(ITEM_CATALOG, 1):
            ir = 4 + i
            ws_item.row_dimensions[ir].height = 66
            alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
            c_bg = cat_fills.get(it['category'], alt_bg)
            icon_out = os.path.join(thumb_dir, f'item_{i:02d}.png')
            made_p, is_real = build_item_thumbnail(it, PROJECT_ROOT, icon_out, size=(76, 76))
            if is_real:
                item_real_icons += 1
                sp_label = it['icon_path']
            else:
                sp_label = '— (chưa có PNG; ảnh minh hoạ tạm)'

            vals = [
                i, '', it['name'], it['category'], it['tag'],
                it['stats'], it['price'], it['source'], it['map'],
                it['desc'], it['id'], sp_label
            ]
            for ci, v in enumerate(vals, 1):
                c = ws_item.cell(ir, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor=c_bg if ci == 4 else alt_bg)
                c.font = Font(
                    name='Segoe UI',
                    size=10 if ci <= 9 else 9,
                    bold=(ci in (1, 3, 6)),
                    color=TEXT_MUTED if ci in (11, 12) else TEXT_DARK
                )
                c.alignment = Alignment(
                    horizontal='center' if ci in (1, 2, 4, 5, 6, 7, 11) else 'left',
                    vertical='center',
                    wrap_text=True
                )
            if os.path.exists(made_p):
                iimg = XLImage(made_p)
                iimg.width, iimg.height = 70, 70
                ws_item.add_image(iimg, f'B{ir}')

        for ci, w in enumerate([6, 13, 24, 22, 22, 25, 25, 31, 26, 40, 22, 40], 1):
            ws_item.column_dimensions[get_column_letter(ci)].width = w
        ws_item.freeze_panes = 'A5'
        ws_item.auto_filter.ref = f'A4:L{4+n_items}'

        for ws in (ws_sum, ws_map, ws_npc, ws_en, ws_item):
            ws.page_setup.orientation = ws.ORIENTATION_LANDSCAPE
            ws.page_setup.paperSize = ws.PAPERSIZE_A4
            ws.sheet_properties.pageSetUpPr.fitToPage = True
            ws.page_setup.fitToWidth = 1
            ws.page_setup.fitToHeight = 0

        wb.save(OUT_XLSX)
        print(f'SAVED: {OUT_XLSX} ({n_maps} maps [{map_thumb_count} thumbs], {n_npc} NPCs, {n_en} enemies, {n_items} items [{item_real_icons} real icons], {len(thumb_cache)} unique NPC thumbs, {os.path.getsize(OUT_XLSX)/1024/1024:.2f} MB)')
    finally:
        shutil.rmtree(thumb_dir, ignore_errors=True)


if __name__ == '__main__':
    build_workbook()
