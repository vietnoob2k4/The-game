import os
import re
import glob
import shutil
import tempfile
from PIL import Image, ImageDraw
import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
from openpyxl.drawing.image import Image as XLImage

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
    'NeighborhoodRoot':           ('Khu phố',                      'Thế giới thực', 'Mở sẵn',             None),
    'GroceryStoreRoot':           ('Tiệm tạp hoá',                 'Thế giới thực', 'Mở sẵn',             None),
    'GoldShopRoot':               ('Tiệm Vàng',                    'Thế giới thực', 'Mở sẵn',             None),
    'GymStreetRoot':              ('Phố Phòng Gym',                'Thế giới thực', 'Mở sẵn',             None),
    'GymInteriorRoot':            ('Phòng Gym',                    'Thế giới thực', 'Mở sẵn',             None),
    'ParkRoot':                   ('Công viên',                    'Thế giới thực', 'Mở sẵn',             None),
    'EastStreetRoot':             ('Khu phố Đông',                 'Thế giới thực', 'Mở sẵn',             None),
    'CompanyOfficeRoot':          ('Công ty',                      'Thế giới thực', 'Mở sẵn',             None),
    'FantasiaForestRoot':         ('Fantasia - Khu rừng & Làng',   'Fantasia',      'Mở sẵn',             'FantasiaForestMap25D'),
    'FantasiaHouseRoot':          ('Fantasia - Trong nhà gỗ',      'Fantasia',      'Mở sẵn',             None),
    'FantasiaCityRoot':           ('Fantasia - Kinh thành',        'Fantasia',      'Mở sẵn',             'FantasiaCityMap25D'),
    'FantasiaCastleInteriorRoot': ('Fantasia - Bên trong Lâu đài', 'Fantasia',      'Mở sẵn',             'FantasiaCastleInteriorMap25D'),
    'FantasiaArenaRoot':          ('Fantasia - Đấu trường',        'Fantasia',      'Mở sẵn',             'FantasiaArenaMap25D'),
    'FantasiaJapanRoot':          ('Nhật Bản - Xứ Hoa Anh Đào',    'Fantasia',      'Mở sẵn',             'FantasiaJapanMap25D'),
    'FantasiaMikoShrineRoot':     ('Đền Thờ Miko',                 'Fantasia',      'Mở sẵn',             'FantasiaMikoShrineMap25D'),
    'FantasiaCaveRoot':           ('Hang Làng Elf',                'Fantasia',      'Cần Allow Contents', 'FantasiaCaveMap25D'),
    'FantasiaDemonRealmRoot':     ('Quỷ Giới',                     'Fantasia',      'Cần Allow Contents', 'FantasiaDemonRealmMap25D'),
    'FantasiaNinjaRoot':          ('Làng Ninja - Mật Ẩn Thôn',     'Fantasia',      'Cần Allow Contents', 'FantasiaNinjaVillageMap25D'),
    'FantasiaSkeletonRealmRoot':  ('Lãnh địa Người Xương',         'Fantasia',      'Mở sẵn',             'FantasiaSkeletonRealmMap25D'),
    'FantasiaIceForestRoot':      ('Rừng Băng Giá',                'Fantasia',      'Mở sẵn',             'FantasiaIceForestMap25D'),
    'FantasiaIceCityRoot':        ('Thành phố Băng Giá',           'Fantasia',      'Mở sẵn',             'FantasiaIceCityMap25D'),
    'FantasiaBeachRoot':          ('Bãi Biển Thiên Đường',         'Fantasia',      'Mở sẵn',             'FantasiaBeachMap25D'),
    'FantasiaChinaRoot':          ('Trung Nguyên Cổ Đại',          'Fantasia',      'Mở sẵn',             'FantasiaChinaMap25D'),
    'FantasiaReserveVaultRoot':   ('Điện Lưu Trữ (Kho Nhân Vật)',  'Fantasia',      'Mở sẵn',             'FantasiaReserveVaultMap25D'),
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

        role_priority = {
            'Thủ lĩnh / Lãnh đạo': 0, 'Đội trưởng / Luyện tập': 1, 'Đồng hành chiến đấu': 2,
            'Thương nhân / Dịch vụ': 3, 'Lính gác / Vệ binh': 4, 'Người dân / Cư dân': 5, 'Khán giả': 6,
        }
        map_idx = lambda mk: MAP_ORDER.index(mk) if mk in MAP_ORDER else 999
        npcs.sort(key=lambda r: (map_idx(r['map_key']), role_priority.get(r['role'], 5), r['name'].lower()))
        enemies.sort(key=lambda r: (map_idx(r['map_key']), 0 if r['type'] == 'Boss' else 1, r['name'].lower()))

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
        if pending_forest_elf > 0:
            pending_parts.append(f'{pending_forest_elf} NPC Làng rừng từ SetupForestElfArcher.cs')
        if pending_miko_count > 0:
            pending_parts.append(f'{pending_miko_count} NPC Đền Thờ Miko từ SetupMikoShrine.cs')
        if pending_skeleton_count > 0:
            pending_parts.append(f'{pending_skeleton_count} quái Lãnh địa Người Xương từ SetupSkeletonRealm.cs')
        if pending_parts:
            sum_sub += ' — Bao gồm ' + ' & '.join(pending_parts) + ' (chờ Unity lưu scene)'
        style_banner(ws_sum, 8, 'FANTASIA CHRONICLES — DANH MỤC NPC & QUÁI VẬT', sum_sub)

        kpis = [
            (1, 2, 'TỔNG NPC THÂN THIỆN', f"=COUNTA('Danh Sách NPC'!A5:A{4+n_npc})", NAVY, GOLD),
            (3, 4, 'TỔNG QUÁI VẬT / BOSS', f"=COUNTA('Quái Vật'!A5:A{4+n_en})", '5B2C2C', 'FFD6D6'),
            (5, 6, 'SỐ BẢN ĐỒ CÓ NPC', len({r['map_key'] for r in npcs}), '1F4E5F', 'C8F4F9'),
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
        ws_sum.row_dimensions[6].height = 10

        sum_headers = ['STT', 'Bản đồ (Map)', 'Thế giới', 'Mở khóa', 'Số NPC', 'Đồng hành', 'Thương nhân / DV', 'Quái vật']
        ws_sum.row_dimensions[7].height = 28
        for ci, h in enumerate(sum_headers, 1):
            c = ws_sum.cell(7, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        present_maps = [k for k in MAP_ORDER if any(r['map_key'] == k for r in npcs) or any(e['map_key'] == k for e in enemies)]
        extra_maps = sorted({r['map_key'] for r in npcs}.union({e['map_key'] for e in enemies}) - set(present_maps))
        present_maps.extend(extra_maps)

        for ri, mk in enumerate(present_maps, 8):
            mlabel, wlabel, ulabel, _ = MAP_INFO.get(mk, (mk, 'Khác', 'Mở sẵn', None))
            fill_bg = LOCK_FILL if 'Allow' in ulabel else (REAL_FILL if wlabel == 'Thế giới thực' else FAN_FILL)
            row_vals = [
                ri - 7, mlabel, wlabel, ulabel,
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

        tot_row = 8 + len(present_maps)
        ws_sum.row_dimensions[tot_row].height = 26
        ws_sum.cell(tot_row, 2, 'TỔNG CỘNG')
        for ci in range(5, 9):
            cl = get_column_letter(ci)
            ws_sum.cell(tot_row, ci, f'=SUM({cl}8:{cl}{tot_row-1})')
        for ci in range(1, 9):
            c = ws_sum.cell(tot_row, ci)
            c.font = Font(name='Segoe UI', size=10, bold=True, color=GOLD)
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.border = border_hdr
            c.alignment = Alignment(horizontal='left' if ci == 2 else 'center', vertical='center')
        for ci, w in enumerate([7, 32, 16, 20, 11, 13, 18, 11], 1):
            ws_sum.column_dimensions[get_column_letter(ci)].width = w

        ws_npc = wb.create_sheet('Danh Sách NPC')
        style_banner(ws_npc, 11, f'DANH SÁCH TOÀN BỘ NPC TRONG GAME ({n_npc} NHÂN VẬT)',
                     'Bao gồm ảnh trích xuất thực tế, tên, vai trò, bản đồ, tọa độ (Grid/Local), Sprite Di Chuyển và Sprite Chiến Đấu')
        npc_headers = ['STT', 'Hình ảnh', 'Tên NPC', 'Vai trò / Phân loại', 'Bản đồ (Map)',
                       'Thế giới', 'Vị trí (Grid / Local)', 'Tương tác / Thoại mẫu', 'Mã GameObject',
                       'Sprite Di Chuyển', 'Sprite Chiến Đấu']
        ws_npc.row_dimensions[4].height = 30
        for ci, h in enumerate(npc_headers, 1):
            c = ws_npc.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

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
            vals = [i, '', r['name'], r['role'], r['map'], r['world'], r['pos'], r['note'], r['go_name'], r['walk_sprite'], r['attack_sprite']]
            for ci, v in enumerate(vals, 1):
                c = ws_npc.cell(er, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor=map_bg if ci == 5 else (role_bg if ci == 4 else alt_bg))
                c.font = Font(name='Segoe UI', size=10 if ci in (1, 3, 4, 5, 6) else 9,
                              bold=(ci in (1, 3)), color=TEXT_MUTED if ci in (9, 10, 11) else TEXT_DARK)
                c.alignment = Alignment(horizontal='center' if (ci in (1, 2, 4, 6, 7) or (ci == 11 and v == '—')) else 'left',
                                        vertical='center', wrap_text=True)
            if r['thumb'] and os.path.exists(r['thumb']):
                img = XLImage(r['thumb'])
                img.width, img.height = 86, 90
                ws_npc.add_image(img, f'B{er}')

        for ci, w in enumerate([6, 14, 24, 22, 26, 15, 22, 36, 28, 42, 42], 1):
            ws_npc.column_dimensions[get_column_letter(ci)].width = w
        ws_npc.freeze_panes = 'A5'
        ws_npc.auto_filter.ref = f'A4:K{4+n_npc}'

        ws_en = wb.create_sheet('Quái Vật')
        en_sub = 'Các thực thể WolfEnemy25D có thể chiến đấu trong game'
        if pending_skeleton_count > 0:
            en_sub += f' ({pending_skeleton_count} quái Lãnh địa Người Xương mới thêm từ SetupSkeletonRealm.cs — chờ Unity lưu SampleScene.unity)'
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
            vals = [i, '', e['name'], e['type'], e['map'], e['world'], e['pos'], e['hp'], f"ATK {e['atk']}  |  XP {e['xp']}", e['go_name'], e['walk_sprite'], e['attack_sprite']]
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

        for ci, w in enumerate([6, 14, 24, 15, 26, 14, 22, 10, 18, 22, 42, 42], 1):
            ws_en.column_dimensions[get_column_letter(ci)].width = w
        ws_en.freeze_panes = 'A5'
        ws_en.auto_filter.ref = f'A4:L{4+n_en}'

        for ws in (ws_sum, ws_npc, ws_en):
            ws.page_setup.orientation = ws.ORIENTATION_LANDSCAPE
            ws.page_setup.paperSize = ws.PAPERSIZE_A4
            ws.sheet_properties.pageSetUpPr.fitToPage = True
            ws.page_setup.fitToWidth = 1
            ws.page_setup.fitToHeight = 0

        wb.save(OUT_XLSX)
        print(f'SAVED: {OUT_XLSX} ({n_npc} NPCs, {n_en} enemies, {len(thumb_cache)} unique thumbs, {os.path.getsize(OUT_XLSX)/1024/1024:.2f} MB)')
    finally:
        shutil.rmtree(thumb_dir, ignore_errors=True)


if __name__ == '__main__':
    build_workbook()
