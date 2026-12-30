#!/usr/bin/env python3
"""
Tạo file Excel thống kê toàn bộ nhân vật có style sprite KHÔNG CHUẨN
so với style chuẩn của Nhân vật chính (MainCharacterSheet.png / MainCharacterMeleeSheet.png),
kèm ảnh sprite trích xuất thực tế nhúng trực tiếp vào từng dòng, đồng thời theo dõi:
  - 55 sprite mới ĐẠT CHUẨN đã áp dụng trực tiếp vào game
  - 4 sprite mới CHƯA PHÙ HỢP được ghi chú & giữ nguyên sprite cũ (kèm ảnh so sánh Cũ vs Mới)
  - Các nhân vật CÒN THIẾU sprite mới (cần bổ sung tiếp)
  - Đã xóa bỏ hoàn toàn DJ Kai khỏi dự án.

Output: Thong_Ke_Nhan_Vat_Style_Khong_Chuan.xlsx (tại thư mục gốc dự án)
"""

import collections
import os
import re
import shutil
import tempfile
from collections import Counter
from PIL import Image, ImageDraw
import openpyxl
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
from openpyxl.drawing.image import Image as XLImage

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC_CATALOG_XLSX = os.path.join(PROJECT_ROOT, 'Danh_Sach_NPC_Fantasia_Chronicles.xlsx')
OUT_XLSX = os.path.join(PROJECT_ROOT, 'Thong_Ke_Nhan_Vat_Style_Khong_Chuan.xlsx')
NEW_SPRITES_DIR = '/home/pc/Downloads/sprite_sheets_chuan_59_nhan_vat'

# =============================================================================
# PHÂN LOẠI LỖI STYLE (đã kiểm duyệt trực quan từng sprite đối chiếu Main Character)
# Lưu ý: KHÔNG dùng ký tự '~' trong tên nhóm để Excel COUNTIF/COUNTIFS khớp 100%.
# =============================================================================
CAT_CHIBI_HEAVY = 'Chibi nặng (SD 2.0–2.8 đầu)'
CAT_CHIBI_MED = 'Chibi vừa / Đầu to (2.9–3.5 đầu)'
CAT_STYLE_DIFF = 'Lệch nét vẽ (Painterly mềm / Mờ)'

CAT_ORDER = [
    CAT_CHIBI_HEAVY,
    CAT_CHIBI_MED,
    CAT_STYLE_DIFF,
]

CAT_PRIORITY = {
    CAT_CHIBI_HEAVY: 'CAO',
    CAT_CHIBI_MED: 'TRUNG BÌNH',
    CAT_STYLE_DIFF: 'THẤP',
}

STATUS_MISSING = 'Còn thiếu sprite mới'
STATUS_REJECTED = 'Chưa phù hợp (để lại sprite cũ)'

# Mapping: relative walk_sprite path -> (category, ratio_label, detail_reason)
# Chỉ gồm những sprite ĐANG CÒN KHÔNG KHỚP style chuẩn Nhân vật chính
# (55 nhân vật mới đạt chuẩn đã được áp dụng vào game và loại khỏi danh sách lỗi; DJ Kai đã xóa bỏ).
NONSTANDARD_SPRITES = {

    # -------------------------------------------------------------------------
    # 2. THẾ GIỚI THỰC — CHIBI PIXEL (Đầu to, chân ngắn, mắt quá lớn)
    # -------------------------------------------------------------------------

    # -------------------------------------------------------------------------
    # 3. FANTASIA — CÁC MAP CHÍNH (Rừng, Kinh thành, Đấu trường, Hang Elf, Đồng Bằng, Nhân Mã, Ninja)
    # -------------------------------------------------------------------------
    'Assets/Sprites/FantasiaCave/ElfCity/ElfCity_NightElfSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu',
        'Đầu to mắt to kiểu chibi, chất liệu vẽ mịn kiểu illustration thay vì pixel-art sắc nét.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfCity_HighElfWalkSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu',
        'Đầu to mắt to hơi chibi, vẽ airbrush mịn không phải pixel-art sắc nét.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfCity_RedCapeElfSheet.png': (
        CAT_STYLE_DIFF, '~3.5 đầu',
        'Nét vẽ airbrush/painterly mềm mờ (không có viền pixel sắc nét) và đầu hơi to.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_01_SteelBlondeSheet.png': (
        CAT_STYLE_DIFF, '~4.3 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm (da bóng mịn kiểu illustration), không khớp pixel-art sắc nét.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_02_MintCapeSheet.png': (
        CAT_STYLE_DIFF, '~4.3 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_03_SunEmpressSheet.png': (
        CAT_STYLE_DIFF, '~4.3 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_04_MintGoldSheet.png': (
        CAT_STYLE_DIFF, '~4.3 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_05_WhiteTwinSheet.png': (
        CAT_STYLE_DIFF, '~4.2 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_06_GoldKnightSheet.png': (
        CAT_STYLE_DIFF, '~4.2 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_07_OliveKnightSheet.png': (
        CAT_STYLE_DIFF, '~4.3 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_09_MagentaGoldSheet.png': (
        CAT_STYLE_DIFF, '~4.3 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_10_BlueWitchSheet.png': (
        CAT_STYLE_DIFF, '~4.2 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_11_BlackKnightSheet.png': (
        CAT_STYLE_DIFF, '~4.2 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_12_TanBrawlerSheet.png': (
        CAT_STYLE_DIFF, '~4.2 đầu',
        'Bộ ElfPack vẽ painterly/airbrush mềm, thiếu viền pixel sắc nét kiểu nhân vật chính.'
    ),

    # Làng Ninja (9 nhân vật đầu to chibi trong bộ 35 ninja)

    # Đại Đồng Bằng Fantasia

    # Làng Nhân Mã (10 cư dân chibi — đối lập rõ với Nữ Kiếm Khách Nhân Mã & Nhân Mã Thủ Vệ đạt chuẩn!)

    # -------------------------------------------------------------------------
    # 4. ĐIỆN LƯU TRỮ (KHO NHÂN VẬT) — Vault_01..Vault_235 (Assets/Sprites)
    # -------------------------------------------------------------------------
    # --- Chibi nặng (SD / Đầu cực to ~2.2–2.8 đầu) trong Vault_01..235 ---
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_76_CrimsonDaggerDemonSheet.png': (
        CAT_CHIBI_HEAVY, '~2.8 đầu', 'Chibi nặng: đầu cực to so với thân ngắn.'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_196_CrimsonCapWhipOfficerSheet.png': (
        CAT_CHIBI_HEAVY, '~2.7 đầu', 'Chibi nặng: đầu cực to, thân ngắn.'
    ),
    # Bộ SD Chibi Vault_213..Vault_235 (trừ 223, 224 đã phân loại riêng)

    # --- Chibi vừa / Đầu to (~2.9–3.4 đầu) trong Vault_01..235 ---
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_03_BeachShawlGirlSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to, mắt anime lớn, dáng chibi rõ.'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_12_WhiteRibbonSwimmerSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to tròn, tỷ lệ ~3 đầu kiểu chibi.'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_55_JellyfishBeachGirlSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to tròn, dáng hơi chibi.'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_184_WhiteBobRedJacketBunnySheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to tròn, dáng hơi chibi.'
    ),

    # -------------------------------------------------------------------------
    # 5. ĐIỆN LƯU TRỮ (RUNTIME EXTRA MANIFEST) — Vault_236..Vault_288 (53 nhân vật)
    # -------------------------------------------------------------------------
    'Assets/Resources/FantasiaReserveVault/Residents/Vault_281_MintBunnyBlackSuitSheet.png': (
        CAT_CHIBI_HEAVY, '~2.4 đầu', 'Siêu chibi SD: đầu rất to, chân ngắn, nét anime mượt.'
    ),
    'Assets/Resources/FantasiaReserveVault/Residents/Vault_282_PinkBunnyTwinTailSheet.png': (
        CAT_CHIBI_HEAVY, '~2.3 đầu', 'Siêu chibi SD: đầu cực to, chân ngắn tũn, nét anime mượt.'
    ),
    'Assets/Resources/FantasiaReserveVault/Residents/Vault_284_SplitHairStrapDancerSheet.png': (
        CAT_CHIBI_HEAVY, '~2.4 đầu', 'Siêu chibi SD: đầu rất to, chân ngắn, nét anime mượt.'
    ),
    'Assets/Resources/FantasiaReserveVault/Residents/Vault_288_WhiteTwinTailShieldsSheet.png': (
        CAT_CHIBI_HEAVY, '~2.4 đầu', 'Siêu chibi SD: đầu rất to, chân ngắn, nét anime mượt.'
    ),
    # -------------------------------------------------------------------------
    # 6. BỔ SUNG SAU ĐỢT QUÉT LẠI TOÀN BỘ 210 NHÂN VẬT CÒN LẠI (15 MAP CHÍNH + 46 ĐIỆN LƯU TRỮ)
    # -------------------------------------------------------------------------
    # --- Thế giới thực (8 NPC mới phát hiện) ---
    'Assets/Sprites/StreetGirlSheet.png': (
        CAT_CHIBI_HEAVY, '~2.8 đầu',
        'Chibi nặng (quét bổ sung): đầu & mũ siêu to, mắt anime lớn, chân ngắn tũn so với Nhân vật chính.'
    ),
    'Assets/Sprites/NeighborSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu',
        'Đầu to tròn, mắt anime lớn, thân hơi ngắn kiểu chibi so với Nhân vật chính.'
    ),
    'Assets/Sprites/HallwayNeighbor2Sheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu',
        'Đầu to tròn, mắt lớn, tỷ lệ hơi chibi so với Nhân vật chính.'
    ),
    'Assets/Sprites/ShopkeeperSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu',
        'Đầu to, mắt lớn, dáng hơi thấp kiểu chibi so với chuẩn ~4.5 đầu.'
    ),

    # --- Fantasia Map chính (7 NPC mới phát hiện) ---
    'Assets/Sprites/FantasiaArena/DarknessWalkSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu',
        'Đầu hơi to tròn, mắt anime lớn, nét bóng mềm hơn Rebecca & Nhân vật chính. Cần sửa đồng bộ cả DarknessAttackSheet.png.'
    ),
    'Assets/Sprites/FantasiaMikoShrine/MikoGuardian_WalkSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu',
        'Đầu to tròn kiểu chibi, dáng ngắn. Cần sửa đồng bộ cả MikoGuardian_AttackSheet.png.'
    ),
    'Assets/Sprites/FantasiaCave/ElfCity/LucieSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu',
        'Đầu to tròn kiểu chibi, mắt rất lớn và dáng đứng chính diện (front-view) thay vì isometric 3/4.'
    ),
    'Assets/Sprites/FantasiaDemonRealm/DemonCrownKnightSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu',
        'Đầu to kiểu chibi, góc nhìn chính diện (front-view) và nét vẽ khác hoàn toàn bộ 28 cư dân Quỷ Giới isometric.'
    ),
    'Assets/Sprites/FantasiaDemonRealm/DemonQueenSheet.png': (
        CAT_STYLE_DIFF, '~3.9 đầu',
        'Góc đứng chính diện (front-view) và nét vẽ painterly/mềm, không đồng bộ góc isometric 3/4 với bộ cư dân Quỷ Giới.'
    ),
    'Assets/Sprites/FantasiaDemonRealm/DemonResidentSheet.png': (
        CAT_STYLE_DIFF, '~3.9 đầu',
        'Góc đứng chính diện (front-view) và nét vẽ painterly/mềm, không đồng bộ góc isometric 3/4 với bộ cư dân Quỷ Giới.'
    ),

    # --- Điện Lưu Trữ — 6 Ninja đầu to chibi vừa (quét bổ sung) ---
    'Assets/Sprites/FantasiaNinja/Residents/Ninja_06_BlueBunnyMageSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to tròn kiểu chibi (quét bổ sung), dáng ngắn hơn chuẩn.'
    ),
    'Assets/Sprites/FantasiaNinja/Residents/Ninja_18_AngelHaloStaffSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to tròn, mắt lớn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaNinja/Residents/Ninja_22_BlueWitchGlassesSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu & mũ to, chân ngắn hơn chuẩn ~4.5 đầu (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaNinja/Residents/Ninja_29_PinkMechaBrownHairSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu anime to tròn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaNinja/Residents/Ninja_30_PinkHaloMechaWingSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to tròn kiểu chibi, góc nhìn chính diện (quét bổ sung).'
    ),

    # --- Điện Lưu Trữ — 40 Vault chibi vừa / đầu to (quét bổ sung) ---
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_38_BlondeCapCommanderSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu', 'Đầu to quá khổ, chân ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_50_DragonTavernMaidSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to, mắt lớn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_52_MaskedRibbonHeroSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to, chân ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_60_OliveGlaiveKnightSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu', 'Đầu to rõ, thân và chân ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_70_SilverRedRibbonSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to tròn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_73_CyberBladeGunnerSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to kiểu chibi, chân hơi ngắn (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_82_IceHairKatanaLadySheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to, dáng hơi ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_83_SantaGunnerBikiniSheet.png': (
        CAT_CHIBI_MED, '~2.9 đầu', 'Đầu tròn rất to, chân ngắn kiểu chibi rõ (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_86_BioLabInjectorSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to, mắt lớn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_91_FireScarfBrawlerSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu', 'Đầu to tròn, chân ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_93_PinkCapTwinSickleSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu hơi to tròn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_98_SageKimonoLadySheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to tròn, dáng ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_109_ChakramBeachDancerSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to, mắt anime lớn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_127_PinkBunnyElfSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_128_RedDemonHeartSpearSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to, dáng hơi ngắn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_136_SilverBunTattooSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu', 'Đầu & tóc búi quá khổ, mắt siêu to kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_158_PinkMechaGauntletSheet.png': (
        CAT_CHIBI_MED, '~3.1 đầu', 'Đầu to, thân ngắn giữa 2 găng cơ giáp (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_164_MintHairMaidSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu', 'Đầu to tròn kiểu chibi, thân ngắn (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_169_PurpleEyepatchButlerSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu to, nét vẽ anime mượt kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_171_OrangeGlowBatGirlSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu hơi to kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_179_BlondeWhiteArmorKatanaSheet.png': (
        CAT_CHIBI_MED, '~3.2 đầu', 'Đầu hơi to, mắt lớn kiểu chibi (quét bổ sung).'
    ),
    'Assets/Sprites/FantasiaReserveVault/Residents/Vault_182_TanCyberGreenSuitSheet.png': (
        CAT_CHIBI_MED, '~3.0 đầu', 'Đầu to tròn, thân ngắn kiểu chibi (quét bổ sung).'
    ),

}

APPLIED_NEW_SPRITES = [
    ('01_nu_kiem_si_toc_xanh_la_vay_tim.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_137_MintTwinSwordSheet.png'),
    ('02_nu_cung_thu_toc_xanh_duong_cung_cyan.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_72_PurpleFlameArcherSheet.png'),
    ('03_nu_mecha_toc_xanh_riu_doi.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_78_MechaWingAxeGirlSheet.png'),
    ('04_nu_hiep_si_toc_vang_ao_choang_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_79_GreenArmorRedSwordSheet.png'),
    ('05_nu_chien_binh_giap_trang_xanh_dai_kiem.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_119_WhiteArmorGreatswordSheet.png'),
    ('06_nu_hiep_si_bong_toi_kiem_khien_tim.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_21_DarkShieldKnightSheet.png'),
    ('07_nu_hau_ban_tai_tho_den_khay_nuoc.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_41_BunnyWaitressSheet.png'),
    ('08_nu_tien_nhan_toc_tim_dai_lua_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_19_VioletRibbonMageSheet.png'),
    ('09_co_gai_tuan_loc_toc_hong_gay_noel.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_56_ReindeerTreeGirlSheet.png'),
    ('10_nu_samurai_toc_hong_do_katana.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_11_CrimsonSamuraiSheet.png'),
    ('11_nu_chi_huy_toc_vang_vest_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_09_MafiaLadySheet.png'),
    ('12_nu_kiem_si_mac_vest_dai_kiem_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_01_SuitSwordGirlSheet.png'),
    ('13_nu_chien_binh_elf_dai_kiem_tim_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_20_BlondeGreatswordElfSheet.png'),
    ('14_nu_phuc_vu_vay_xanh_cocktail.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_147_BlueDressWaitressSheet.png'),
    ('15_nu_mecha_toc_nau_giap_trang_hong.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_13_HornedPinkKatanaSheet.png'),
    ('16_nu_than_tuong_tai_tho_guitar.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_145_AngelBunnyGuitarSheet.png'),
    ('17_nu_tho_may_da_ngam_kinh_phi_cong.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_58_GogglesDesertGirlSheet.png'),
    ('18_nu_vo_su_toc_cam_hong_con_dai.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_143_BlondeBoStaffSheet.png'),
    ('19_nu_vu_cong_sa_mac_song_luan.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_140_DarkBraidChakramSheet.png'),
    ('20_nu_linh_tai_cao_sung_ten_lua.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_148_FoxCyberLauncherSheet.png'),
    ('21_nu_si_quan_toc_bac_katana_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_23_SilverDragonCoatSheet.png'),
    ('22_nu_co_vu_toc_vang.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_110_BlondeCheerPomPomSheet.png'),
    ('23_nu_quy_canh_doi.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_49_PinkWingPistolDemonSheet.png'),
    ('24_nu_chien_binh_kinh_giap_do_bac.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_62_RedCyberGlassesSheet.png'),
    ('26_nu_samurai_sung_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_28_SilverBlueHornSamuraiSheet.png'),
    ('27_nu_cung_thu_tai_soi.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_44_WhiteFoxArcherSheet.png'),
    ('28_nu_dac_vu_toc_xanh_dam_kinh_giap_nau.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_07_AgentGlassesSheet.png'),
    ('29_nu_sat_thu_toc_hong_vay_den.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_209_PinkSunsetRuffleSkirtSheet.png'),
    ('30_nu_chien_binh_ao_choang_trang_vuot.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_16_BlondeClawElfSheet.png'),
    ('31_co_gai_giang_sinh_toc_cam_gay_keo.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_53_SantaCandyCaneGirlSheet.png'),
    ('32_nu_tai_tho_toc_tim_xanh_no_hong.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_05_BunnyGirlSheet.png'),
    ('33_nu_tai_tho_toc_cam_do_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_192_OrangeRedBunnySheet.png'),
    ('34_nu_si_quan_tai_tho_trang_toc_bac.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_208_SilverGreenBunnyMechaSheet.png'),
    ('35_nu_kiem_si_toc_cam_ao_khoac_hong.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_150_PinkCardiganDaggerSheet.png'),
    ('36_nu_song_kiem_ao_choang_trang_kiem_hong.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_195_TealCoatCrimsonSwordSheet.png'),
    ('37_nu_samurai_toc_trang_ao_den_vien_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_151_WhiteSamuraiKunoichiSheet.png'),
    ('39_nu_valkyrie_toc_trang_giap_xanh_trang.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_193_SnowDualSwordKnightSheet.png'),
    ('40_nu_kiem_si_toc_vang_giap_xanh_la.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_212_BlondeGreenArmorKatanaSheet.png'),
    ('41_nu_long_toc_toc_do_giap_den.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_280_CrimsonDragonMechaSheet.png'),
    ('42_nu_chien_binh_toc_vang_sung_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_155_BlueHornBlondeSheet.png'),
    ('43_co_gai_truong_dua_bang_69.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_149_RaceSignGirlSheet.png'),
    ('44_nu_chien_binh_toc_do_ngan_khan_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_139_RedScarfBrawlerSheet.png'),
    ('45_nu_co_dong_truong_dua_co_caro.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_141_RaceFlagQueenSheet.png'),
    ('46_nu_quy_sung_den_toc_do_kich_riu.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_63_RedDemonHalberdSheet.png'),
    ('47_nu_sinh_toc_vang_thuy_thu_cua_may.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_51_SailorChainsawGirlSheet.png'),
    ('48_nu_quy_sung_tim_suon_xam_quat.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_186_PurpleFurFanDemonSheet.png'),
    ('49_quy_co_toc_tim_vay_da_hoi_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_205_BlueBunGalaDressSheet.png'),
    ('51_nu_xa_thu_toc_xanh_ngoc_ao_trang.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_66_TealDualPistolSheet.png'),
    ('52_nu_tham_tu_toc_vang_mang_to_nau.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_97_TrenchCoffeeMedicSheet.png'),
    ('53_nu_chien_binh_toc_vang_xu_kinh_xanh.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_18_BlondeGogglesHornSheet.png'),
    ('54_nu_kiem_si_toc_cam_giap_den_tim.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_199_OrangeElfRapierSheet.png'),
    ('55_nu_hau_gai_toc_xanh_den_song_sung.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_197_NavyBraidPistolMaidSheet.png'),
    ('56_nu_xa_thu_toc_vang_giap_xanh_trang_vang.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_270_BlondeTwinTailRailgunSheet.png'),
    ('58_nu_sinh_toc_cam_vest_xanh_ca_vat_do.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_189_BlondeUniformGirlSheet.png'),
    ('59_co_gai_toc_vang_hong_ao_trang_vay_hong.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_04_BlondeCheerGirlSheet.png'),
    ('01_Sua_4_NV_Chua_Phu_Hop/Vault_02_DarkBobNinjaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_02_DarkBobNinjaSheet.png'),
    ('01_Sua_4_NV_Chua_Phu_Hop/Vault_144_StarMoonIdolSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_144_StarMoonIdolSheet.png'),
    ('01_Sua_4_NV_Chua_Phu_Hop/Vault_188_RedHornDualGunnerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_188_RedHornDualGunnerSheet.png'),
    ('01_Sua_4_NV_Chua_Phu_Hop/Vault_85_PinkBeretScytheSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_85_PinkBeretScytheSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/ArenaPaladin_WalkSheet.png', 'Assets/Resources/FantasiaArena/ArenaPaladin_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/CatGirlSheet.png', 'Assets/Sprites/CatGirlSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/CaveWarriorWalkSheet.png', 'Assets/Sprites/FantasiaCave/CaveWarriorWalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/Centaur_02_RoyalPrincess.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_02_RoyalPrincess.png'),
    ('02_Map_Chinh_CAO_21_Sheet/Centaur_05_RedCourier.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_05_RedCourier.png'),
    ('02_Map_Chinh_CAO_21_Sheet/Centaur_07_SteelVeteran.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_07_SteelVeteran.png'),
    ('02_Map_Chinh_CAO_21_Sheet/Centaur_10_BlueCapeTraveler.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_10_BlueCapeTraveler.png'),
    ('02_Map_Chinh_CAO_21_Sheet/CityVillager_Female_WalkSheet.png', 'Assets/Resources/FantasiaCity/CityVillager_Female_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/CityVillager_Male_WalkSheet.png', 'Assets/Resources/FantasiaCity/CityVillager_Male_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/ForestCaveElfGuard_WalkSheet.png', 'Assets/Resources/FantasiaForest/ForestCaveElfGuard_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/ForestElfArcherSheet.png', 'Assets/Sprites/FantasiaForest/ForestElfArcherSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/GrandPlainsWitch_WalkSheet.png', 'Assets/Resources/FantasiaGrandPlains/GrandPlainsWitch_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/HibariSheet.png', 'Assets/Sprites/HibariSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/HorseMerchant_WalkSheet.png', 'Assets/Resources/FantasiaCity/HorseMerchant_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/OfficeInternSheet.png', 'Assets/Sprites/OfficeInternSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/ParkGirlLollipopSheet.png', 'Assets/Sprites/Park/ParkGirlLollipopSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/PhyllisSheet.png', 'Assets/Sprites/FantasiaCave/ElfCity/PhyllisSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/PotionMerchant_WalkSheet.png', 'Assets/Sprites/FantasiaCity/PotionMerchant_WalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/PriestessWalkSheet.png', 'Assets/Resources/FantasiaForest/PriestessWalkSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/StreetSchoolgirlSheet.png', 'Assets/Sprites/StreetSchoolgirlSheet.png'),
    ('02_Map_Chinh_CAO_21_Sheet/SwordMaidenWalkSheet.png', 'Assets/Resources/FantasiaCity/SwordMaidenWalkSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/CaveResident_RedMageSheet.png', 'Assets/Sprites/FantasiaCave/CaveResident_RedMageSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/Centaur_01_SilverFlower.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_01_SilverFlower.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/Centaur_03_JoustKnight.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_03_JoustKnight.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/Centaur_04_BannerKnight.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_04_BannerKnight.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/Centaur_06_RedSpear.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_06_RedSpear.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/Centaur_08_GoldCommander.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_08_GoldCommander.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/Centaur_09_NobleMaid.png', 'Assets/Resources/FantasiaCentaur/Residents/Centaur_09_NobleMaid.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/CityGuardCaptainSheet.png', 'Assets/Sprites/FantasiaCity/CityGuardCaptainSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/ElfCity_SpearElfSheet.png', 'Assets/Sprites/FantasiaCave/ElfCity/ElfCity_SpearElfSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/EvelynSheet.png', 'Assets/Sprites/FantasiaCave/ElfCity/EvelynSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/GymGirlBlondeSheet.png', 'Assets/Sprites/GymGirlBlondeSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/ParkGirlFanSheet.png', 'Assets/Sprites/Park/ParkGirlFanSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/RoyalQueenSheet.png', 'Assets/Sprites/FantasiaCastle/RoyalQueenSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/SagiriSheet.png', 'Assets/Sprites/SagiriSheet.png'),
    ('Map_Chinh_TRUNG_BINH_15_Sheet/YunaSheet.png', 'Assets/Sprites/YunaSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_14_SilverFanKimonoSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_14_SilverFanKimonoSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_176_DarkElfSwordSuitSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_176_DarkElfSwordSuitSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_191_BlondeTeacherWandSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_191_BlondeTeacherWandSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_194_OrangeFireOrbBladeSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_194_OrangeFireOrbBladeSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_200_NavyBobDualKunaiSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_200_NavyBobDualKunaiSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_202_BrownMaskHoodieSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_202_BrownMaskHoodieSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_203_BlueCapCheckeredFlagSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_203_BlueCapCheckeredFlagSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_204_OrangeCapYellowJacketSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_204_OrangeCapYellowJacketSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_206_OrangeFireArmorOrbSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_206_OrangeFireArmorOrbSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_211_BlondeFlowerSwordCoatSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_211_BlondeFlowerSwordCoatSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_219_SilverDualPistolOfficerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_219_SilverDualPistolOfficerSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_226_NavyCapTwinTailOfficerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_226_NavyCapTwinTailOfficerSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_228_OliveVisorShotgunnerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_228_OliveVisorShotgunnerSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_229_DualAntennaCommandoSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_229_DualAntennaCommandoSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_230_PinkGoldArmorTrooperSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_230_PinkGoldArmorTrooperSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_239_PinkBunnyKnightSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_239_PinkBunnyKnightSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_253_WhiteShakoGuardSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_253_WhiteShakoGuardSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_255_EyepatchBlondeCommandoSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_255_EyepatchBlondeCommandoSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_256_SilverBackpackCadetSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_256_SilverBackpackCadetSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_267_SilverRedCapeGunnerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_267_SilverRedCapeGunnerSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_272_PolarBearHoodieGirlSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_272_PolarBearHoodieGirlSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_273_SilverWingedGunnerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_273_SilverWingedGunnerSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_277_PinkBlueStreetIdolSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_277_PinkBlueStreetIdolSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_279_BlondeMaidMopSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_279_BlondeMaidMopSheet.png'),
    ('Dien_Luu_Tru_CAO_Dot1_25_Sheet/Vault_283_BlondeElfCheerleaderSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_283_BlondeElfCheerleaderSheet.png'),
    ('Vault_10_SilverEyepatchKatanaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_10_SilverEyepatchKatanaSheet.png'),
    ('Vault_190_MagentaClawSuitSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_190_MagentaClawSuitSheet.png'),
    ('Vault_207_SilverPurpleNobleWandSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_207_SilverPurpleNobleWandSheet.png'),
    ('Vault_210_PinkVisorCheckeredFlagSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_210_PinkVisorCheckeredFlagSheet.png'),
    ('Vault_214_SilverBeretBazookaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_214_SilverBeretBazookaSheet.png'),
    ('Vault_215_BeigeBeretOfficerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_215_BeigeBeretOfficerSheet.png'),
    ('Vault_216_HardhatRoboHoundSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_216_HardhatRoboHoundSheet.png'),
    ('Vault_221_RedHelmetRocketeerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_221_RedHelmetRocketeerSheet.png'),
    ('Vault_231_TacticalSupplyMedicSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_231_TacticalSupplyMedicSheet.png'),
    ('Vault_233_GoldVisorShieldTrooperSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_233_GoldVisorShieldTrooperSheet.png'),
    ('Vault_236_PurpleLabCoatDoctorSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_236_PurpleLabCoatDoctorSheet.png'),
    ('Vault_238_TealVREngineerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_238_TealVREngineerSheet.png'),
    ('Vault_242_SilverRoninKasaSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_242_SilverRoninKasaSheet.png'),
    ('Vault_254_GothicRoseAssassinSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_254_GothicRoseAssassinSheet.png'),
    ('Vault_257_SilverLabLauncherSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_257_SilverLabLauncherSheet.png'),
    ('Vault_261_WhiteVeilViolinistSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_261_WhiteVeilViolinistSheet.png'),
    ('Vault_264_SilverLeatherAgentSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_264_SilverLeatherAgentSheet.png'),
    ('Vault_265_GoldBeretRifleSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_265_GoldBeretRifleSheet.png'),
    ('Vault_266_OrangeCapRailDroneSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_266_OrangeCapRailDroneSheet.png'),
    ('Vault_268_BrownBeretSoldierSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_268_BrownBeretSoldierSheet.png'),
    ('Vault_276_GreenHighlightPrisonerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_276_GreenHighlightPrisonerSheet.png'),
    ('Vault_286_BlackCatLatexAgentSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_286_BlackCatLatexAgentSheet.png'),
    ('Vault_287_PurpleTopHatPhantomSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_287_PurpleTopHatPhantomSheet.png'),
    ('Vault_33_BlackKunaiNinjaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_33_BlackKunaiNinjaSheet.png'),
    ('Vault_65_PurpleOniPipeSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_65_PurpleOniPipeSheet.png'),
    ('Vault_15_OrangeFurKimonoSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_15_OrangeFurKimonoSheet.png'),
    ('Vault_181_PinkFestivalUmbrellaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_181_PinkFestivalUmbrellaSheet.png'),
    ('Vault_201_WhiteElfOrbStaffSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_201_WhiteElfOrbStaffSheet.png'),
    ('Vault_217_CapMechanicDroneSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_217_CapMechanicDroneSheet.png'),
    ('Vault_225_BlueStageIdolMicSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_225_BlueStageIdolMicSheet.png'),
    ('Vault_237_SilverDetectiveSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_237_SilverDetectiveSheet.png'),
    ('Vault_240_PurpleGoldValkyrieSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_240_PurpleGoldValkyrieSheet.png'),
    ('Vault_243_GoldenHaloPaladinSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_243_GoldenHaloPaladinSheet.png'),
    ('Vault_246_PlaidCapDetectiveSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_246_PlaidCapDetectiveSheet.png'),
    ('Vault_247_NavyHeadphoneHackerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_247_NavyHeadphoneHackerSheet.png'),
    ('Vault_250_BlondeShopperGirlSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_250_BlondeShopperGirlSheet.png'),
    ('Vault_258_CyanCaptainGunnerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_258_CyanCaptainGunnerSheet.png'),
    ('Vault_263_BlackCapOfficerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_263_BlackCapOfficerSheet.png'),
    ('Vault_278_SmallHornPinkPhoneSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_278_SmallHornPinkPhoneSheet.png'),
    ('Vault_06_KimonoGunnerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_06_KimonoGunnerSheet.png'),
    ('Vault_121_SantaSackGlassesSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_121_SantaSackGlassesSheet.png'),
    ('Vault_187_OrangeDualBlasterSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_187_OrangeDualBlasterSheet.png'),
    ('Vault_198_BrunetteGreenSuitSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_198_BrunetteGreenSuitSheet.png'),
    ('Vault_213_BlackBeretSniperSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_213_BlackBeretSniperSheet.png'),
    ('Vault_218_BlueCapCapeOfficerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_218_BlueCapCapeOfficerSheet.png'),
    ('Vault_220_SilverBlueConductorSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_220_SilverBlueConductorSheet.png'),
    ('Vault_222_SilverTwinTailCannonSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_222_SilverTwinTailCannonSheet.png'),
    ('Vault_227_GoldVisorCatRifleSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_227_GoldVisorCatRifleSheet.png'),
    ('Vault_232_SharkMaskNVGTrooperSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_232_SharkMaskNVGTrooperSheet.png'),
    ('Vault_234_CyanReconRailgunnerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_234_CyanReconRailgunnerSheet.png'),
    ('Vault_235_DesertBeltMGHeavySheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_235_DesertBeltMGHeavySheet.png'),
    ('Vault_241_MagentaCyberReaperSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_241_MagentaCyberReaperSheet.png'),
    ('Vault_244_WhiteTwinCannonMechSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_244_WhiteTwinCannonMechSheet.png'),
    ('Vault_245_GreenRadioSpotterSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_245_GreenRadioSpotterSheet.png'),
    ('Vault_248_CrimsonSuitSniperSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_248_CrimsonSuitSniperSheet.png'),
    ('Vault_249_CrimsonFanDancerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_249_CrimsonFanDancerSheet.png'),
    ('Vault_251_OliveRoboDogScoutSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_251_OliveRoboDogScoutSheet.png'),
    ('Vault_252_PinkCatEarGunnerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_252_PinkCatEarGunnerSheet.png'),
    ('Vault_259_DarkLabCoatAgentSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_259_DarkLabCoatAgentSheet.png'),
    ('Vault_260_PinkTwinTailBazookaSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_260_PinkTwinTailBazookaSheet.png'),
    ('Vault_262_CrimsonJacketCourierSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_262_CrimsonJacketCourierSheet.png'),
    ('Vault_269_AzureAdmiralSwordSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_269_AzureAdmiralSwordSheet.png'),
    ('Vault_271_MintCatWinterGunnerSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_271_MintCatWinterGunnerSheet.png'),
    ('Vault_274_PrisonerPinkHairSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_274_PrisonerPinkHairSheet.png'),
    ('Vault_275_CyberRabbitMaskSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_275_CyberRabbitMaskSheet.png'),
    ('Vault_285_CrimsonVestSniperSheet.png', 'Assets/Resources/FantasiaReserveVault/Residents/Vault_285_CrimsonVestSniperSheet.png'),
    ('Ninja_03_PurpleStaffTwinSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_03_PurpleStaffTwinSheet.png'),
    ('Ninja_04_PinkArmorStaffSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_04_PinkArmorStaffSheet.png'),
    ('Ninja_07_HornedPuffArmorSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_07_HornedPuffArmorSheet.png'),
    ('Ninja_11_PinkCheerMegaSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_11_PinkCheerMegaSheet.png'),
    ('Ninja_12_PinkCyberHairSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_12_PinkCyberHairSheet.png'),
    ('Ninja_20_ShrineMaidenPinkSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_20_ShrineMaidenPinkSheet.png'),
    ('Ninja_23_RedBlazerTwinSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_23_RedBlazerTwinSheet.png'),
    ('Ninja_32_SantaBraidGlassesSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_32_SantaBraidGlassesSheet.png'),
    ('Ninja_34_SnowKimonoHornedSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_34_SnowKimonoHornedSheet.png'),
    ('Vault_08_TwinBladeGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_08_TwinBladeGirlSheet.png'),
    ('Vault_104_CatEarDJGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_104_CatEarDJGirlSheet.png'),
    ('Vault_138_HeteroDaggerGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_138_HeteroDaggerGirlSheet.png'),
    ('Vault_170_BlondeBlueBrideSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_170_BlondeBlueBrideSheet.png'),
    ('Vault_17_OrangeHornDemonSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_17_OrangeHornDemonSheet.png'),
    ('Vault_224_PinkPopDivaMicSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_224_PinkPopDivaMicSheet.png'),
    ('Vault_29_SantaCapeGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_29_SantaCapeGirlSheet.png'),
    ('Vault_46_PurpleScytheGlassesSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_46_PurpleScytheGlassesSheet.png'),
    ('Vault_47_FoxFisherGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_47_FoxFisherGirlSheet.png'),
    ('Vault_64_BlondeGoldCapeLadySheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_64_BlondeGoldCapeLadySheet.png'),
    ('Vault_67_BlondeRedCapeHeroSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_67_BlondeRedCapeHeroSheet.png'),
    ('Vault_75_NavyWhiteAxeGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_75_NavyWhiteAxeGirlSheet.png'),
    ('Vault_88_CyberMaskTwinTailSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_88_CyberMaskTwinTailSheet.png'),
    ('goi8/CentaurCompanion_WalkSheet.png', 'Assets/Resources/FantasiaCentaur/CentaurCompanion_WalkSheet.png'),
    ('goi8/ElfCity_PinkElfSheet.png', 'Assets/Sprites/FantasiaCave/ElfCity/ElfCity_PinkElfSheet.png'),
    ('goi8/ElfPack_08_RedMaskSheet.png', 'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_08_RedMaskSheet.png'),
    ('goi8/HallwayNeighbor3Sheet.png', 'Assets/Sprites/HallwayNeighbor3Sheet.png'),
    ('goi8/OfficeThaoSheet.png', 'Assets/Sprites/OfficeThaoSheet.png'),
    ('goi8/ParkBoySidewalkSheet.png', 'Assets/Sprites/Park/ParkBoySidewalkSheet.png'),
    ('goi8/RooftopFoxGirlSheet.png', 'Assets/Sprites/RooftopFoxGirlSheet.png'),
    ('goi9/Ninja_14_DualBladePurpleSheet.png', 'Assets/Sprites/FantasiaNinja/Residents/Ninja_14_DualBladePurpleSheet.png'),
    ('goi9/Vault_111_CyborgBrownBrawlerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_111_CyborgBrownBrawlerSheet.png'),
    ('goi9/Vault_114_SkyBlueCyberSuitSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_114_SkyBlueCyberSuitSheet.png'),
    ('goi9/Vault_116_IceRibbonElfSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_116_IceRibbonElfSheet.png'),
    ('goi9/Vault_118_BrownHairFighterSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_118_BrownHairFighterSheet.png'),
    ('goi9/Vault_122_PurpleShortDaggerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_122_PurpleShortDaggerSheet.png'),
    ('goi9/Vault_125_PastelBladeCyberSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_125_PastelBladeCyberSheet.png'),
    ('goi9/Vault_134_OrangeYellowPufferSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_134_OrangeYellowPufferSheet.png'),
    ('goi9/Vault_142_OrangeVampireLadySheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_142_OrangeVampireLadySheet.png'),
    ('goi9/Vault_166_OrangeRapierCaptainSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_166_OrangeRapierCaptainSheet.png'),
    ('goi9/Vault_177_RedCloakHoodDaggerSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_177_RedCloakHoodDaggerSheet.png'),
    ('goi9/Vault_223_StarryCrownDivaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_223_StarryCrownDivaSheet.png'),
    ('goi9/Vault_37_PurpleCyberSuitSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_37_PurpleCyberSuitSheet.png'),
    ('goi9/Vault_42_CentipedeBeastGirlSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_42_CentipedeBeastGirlSheet.png'),
    ('goi9/Vault_59_SproutSpiritNinjaSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_59_SproutSpiritNinjaSheet.png'),
    ('goi9/Vault_74_CrimsonBatNobleSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_74_CrimsonBatNobleSheet.png'),
    ('goi9/Vault_77_OrangeCyberAgentSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_77_OrangeCyberAgentSheet.png'),
    ('goi9/Vault_94_PinkNunTomeSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_94_PinkNunTomeSheet.png'),
    ('goi9/Vault_96_GoldPistolDetectiveSheet.png', 'Assets/Sprites/FantasiaReserveVault/Residents/Vault_96_GoldPistolDetectiveSheet.png'),
]

REJECTED_NEW_SPRITES = {}

# =============================================================================
# DANH SÁCH ĐỒNG HÀNH / LÍNH GÁC CÓ FILE SPRITE TẤN CÔNG / HỖ TRỢ CẦN CẬP NHẬT
# (Gồm 6 NV ĐÃ SỬA WalkSheet sang chuẩn nhưng file Attack/HealSheet VẪN LÀ CHIBI CŨ — KHẨN CẤP!
#  và 3 NV mới phát hiện chibi vừa cần sửa đồng bộ cả WalkSheet lẫn AttackSheet.)
# Ghi chú: Hibari (Khu phố) không có file AttackSheet riêng — dùng chung HibariSheet.png đã sửa chuẩn.
# =============================================================================
COMPANION_COMBAT_SHEETS_PENDING = [
    {
        'name': 'Darkness',
        'role': 'Đồng hành chiến đấu (Cận chiến)',
        'map': 'Fantasia - Đấu trường',
        'sync_status': 'Cần sửa đồng bộ cả Di Chuyển & Tấn Công',
        'priority': 'TRUNG BÌNH',
        'walk_sprite': 'Assets/Sprites/FantasiaArena/DarknessWalkSheet.png',
        'combat_sprite': 'Assets/Sprites/FantasiaArena/DarknessAttackSheet.png',
        'specs': '1344×756 | 8×4 (168×189/ô) | Hàng 0:SE, 1:SW, 2:NE, 3:NW | Pivot (0.5, 0.037)',
        'action_desc': 'File TẤN CÔNG ĐẠI KIẾM (DarknessAttackSheet.png — dùng trong SampleScene & SetupArenaLeaderRebecca.cs): 8 frame giơ đại kiếm hai tay qua vai → chém bổ mạnh tạo vòng cung ánh sáng vàng-trắng (đỉnh điểm cột 3–5) → thu kiếm (cột 6–7). Vừa phát hiện Darkness hơi chibi (~3.2 đầu), cần vẽ đồng bộ cả DarknessWalkSheet.png lẫn DarknessAttackSheet.png.',
    },
    {
        'name': 'Hộ Vệ Đền Miko',
        'role': 'Đồng hành chiến đấu (Cận chiến)',
        'map': 'Đền Thờ Miko',
        'sync_status': 'Cần sửa đồng bộ cả Di Chuyển & Tấn Công',
        'priority': 'TRUNG BÌNH',
        'walk_sprite': 'Assets/Sprites/FantasiaMikoShrine/MikoGuardian_WalkSheet.png',
        'combat_sprite': 'Assets/Sprites/FantasiaMikoShrine/MikoGuardian_AttackSheet.png',
        'specs': '1344×756 | 8×4 (168×189/ô) | Hàng 0:SE, 1:SW, 2:NE, 3:NW | Pivot (0.5, 0.08)',
        'action_desc': 'File TẤN CÔNG CHÙY SẮT KANABO (MikoGuardian_AttackSheet.png — dùng tại Đền Thờ Miko): 8 frame vác chùy sắt kanabo đen lên vai → vung đập ngang/bổ mạnh tạo hiệu ứng xung kích (đỉnh điểm cột 3–5) → vác lại lên vai (cột 6–7). Vừa phát hiện chibi vừa (~3.0 đầu), cần vẽ đồng bộ cả MikoGuardian_WalkSheet.png lẫn MikoGuardian_AttackSheet.png.',
    },
]

# 9 NPC sinh tự động (runtime) đang hoạt động trong code nhưng chưa có trong Danh_Sach_NPC_Fantasia_Chronicles.xlsx
LIVE_RUNTIME_NPCS = [
    ('HorseMerchant_NPC (runtime)', 'Thương nhân Ngựa', 'Thương nhân / Dịch vụ', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (15.2, 24.8)', 'Assets/Resources/FantasiaCity/HorseMerchant_WalkSheet.png', '—'),
    ('CityVillager_Male_1 (runtime)', 'Ông Hans (Dân kinh thành)', 'Người dân / Cư dân', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (22.8, 25.0)', 'Assets/Resources/FantasiaCity/CityVillager_Male_WalkSheet.png', '—'),
    ('CityVillager_Male_2 (runtime)', 'Bác Martin (Thương khách)', 'Người dân / Cư dân', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (24.0, 29.2)', 'Assets/Resources/FantasiaCity/CityVillager_Male_WalkSheet.png', '—'),
    ('CityVillager_Male_3 (runtime)', 'Chú Thomas (Thợ thủ công)', 'Người dân / Cư dân', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (35.2, 25.6)', 'Assets/Resources/FantasiaCity/CityVillager_Male_WalkSheet.png', '—'),
    ('CityVillager_Female_1 (runtime)', 'Cô Elena (Dân kinh thành)', 'Người dân / Cư dân', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (29.2, 25.0)', 'Assets/Resources/FantasiaCity/CityVillager_Female_WalkSheet.png', '—'),
    ('CityVillager_Female_2 (runtime)', 'Bà Clara (Người đi chợ)', 'Người dân / Cư dân', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (28.0, 29.2)', 'Assets/Resources/FantasiaCity/CityVillager_Female_WalkSheet.png', '—'),
    ('CityVillager_Female_3 (runtime)', 'Chị Anna (Khách dạo phố)', 'Người dân / Cư dân', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (26.0, 35.8)', 'Assets/Resources/FantasiaCity/CityVillager_Female_WalkSheet.png', '—'),
    ('SwordMaiden_NPC (runtime)', 'Kiếm Thánh Nữ', 'Đồng hành hồi máu', 'Fantasia - Kinh thành', 'Fantasia',
     'Grid (26.0, 30.8)', 'Assets/Resources/FantasiaCity/SwordMaidenWalkSheet.png', 'Assets/Resources/FantasiaCity/SwordMaidenHealSheet.png'),
    ('PriestessLyra_NPC (runtime)', 'Nữ Tu Sĩ Lyra', 'Đồng hành hồi máu', 'Fantasia - Khu rừng & Làng', 'Fantasia',
     'Grid (48.8, 44.2)', 'Assets/Resources/FantasiaForest/PriestessWalkSheet.png', 'Assets/Resources/FantasiaForest/PriestessHealSheet.png'),
]



def extract_first_frame(img_path, strip_black_bg=False, col_idx=0):
    im = Image.open(img_path).convert('RGBA')
    iw, ih = im.size
    meta_path = img_path + '.meta'
    box = None
    if not strip_black_bg and os.path.exists(meta_path):
        with open(meta_path, 'r', encoding='utf-8', errors='ignore') as f:
            meta_txt = f.read()
        sm = re.search(r'spriteMode:\s*(\d+)', meta_txt)
        if sm and sm.group(1) == '1':
            box = (0, 0, iw, ih)
        else:
            rects = re.findall(
                r'rect:\s*\n\s*serializedVersion:\s*\d+\s*\n\s*x:\s*([\d.]+)\s*\n\s*y:\s*([\d.]+)\s*\n\s*width:\s*([\d.]+)\s*\n\s*height:\s*([\d.]+)',
                meta_txt
            )
            valid = [(float(x), float(y), float(w), float(h)) for x, y, w, h in rects if float(w) > 16 and float(h) > 16]
            if valid:
                valid.sort(key=lambda r: (-r[1], r[0]))
                ux, uy, uw, uh = valid[0]
                top = max(0, int(round(ih - uy - uh)))
                left = max(0, int(round(ux)))
                box = (left, top, min(iw, left + int(round(uw))), min(ih, top + int(round(uh))))
    if col_idx > 0 and iw == 1344 and ih == 756:
        box = (col_idx * 168, 0, (col_idx + 1) * 168, 189)
    if box is None:
        if iw == 1344 and ih == 756:
            box = (col_idx * 168, 0, (col_idx + 1) * 168, 189)
        elif iw == 1493 and ih == 640:
            box = (0, 0, int(round(iw / 8.0)), int(round(ih / 4.0)))
        elif iw == 640 and ih == 224:
            box = (0, 0, 160, 224)
        elif iw % 8 == 0 and ih % 4 == 0 and iw >= 512:
            box = (0, 0, iw // 8, ih // 4)
        elif iw % 6 == 0 and ih % 4 == 0 and iw >= 384:
            box = (0, 0, iw // 6, ih // 4)
        else:
            box = (0, 0, iw, ih)

    crop = im.crop(box)
    if strip_black_bg:
        w, h = crop.size
        px = crop.load()
        vis = [[False] * w for _ in range(h)]
        q = collections.deque()
        for x in range(w):
            for y in (0, h - 1):
                r, g, b, _ = px[x, y]
                if not vis[y][x] and r <= 14 and g <= 14 and b <= 14:
                    vis[y][x] = True; q.append((x, y))
        for y in range(h):
            for x in (0, w - 1):
                r, g, b, _ = px[x, y]
                if not vis[y][x] and r <= 14 and g <= 14 and b <= 14:
                    vis[y][x] = True; q.append((x, y))
        while q:
            x, y = q.popleft()
            px[x, y] = (0, 0, 0, 0)
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < w and 0 <= ny < h and not vis[ny][nx]:
                    r, g, b, _ = px[nx, ny]
                    if r <= 14 and g <= 14 and b <= 14:
                        vis[ny][nx] = True; q.append((nx, ny))
    if crop.split()[3].getbbox() is None and iw == 1344 and ih == 756:
        crop = im.crop((168, 0, 336, 189))
    bbox = crop.split()[3].getbbox()
    if bbox:
        l, t, r, b = bbox
        crop = crop.crop((max(0, l - 3), max(0, t - 3), min(crop.width, r + 3), min(crop.height, b + 3)))
    return crop


def make_card_thumbnail(img_path, out_path, border_rgba=(92, 108, 138, 255), cw=94, ch=98, strip_black_bg=False, col_idx=0):
    crop = extract_first_frame(img_path, strip_black_bg=strip_black_bg, col_idx=col_idx)
    scale = min((cw - 12) / max(1, crop.width), (ch - 12) / max(1, crop.height))
    nw = max(1, int(round(crop.width * scale)))
    nh = max(1, int(round(crop.height * scale)))
    crop_rs = crop.resize((nw, nh), Image.LANCZOS)

    card = Image.new('RGBA', (cw, ch), (255, 255, 255, 0))
    dr = ImageDraw.Draw(card)
    dr.rounded_rectangle(
        [1, 1, cw - 2, ch - 2], radius=10,
        fill=(38, 46, 62, 255), outline=border_rgba, width=2
    )
    card.alpha_composite(crop_rs, ((cw - nw) // 2, (ch - nh) // 2))
    card.save(out_path)
    return out_path


def build_report():
    thumb_dir = tempfile.mkdtemp(prefix='fantasia_style_audit_')
    try:
        wb_src = openpyxl.load_workbook(SRC_CATALOG_XLSX, data_only=True)
        ws_src = wb_src['Danh Sách NPC']

        all_npcs = []
        map_order_seen = []
        npc_by_sprite = {}
        for r in range(5, ws_src.max_row + 1):
            if ws_src.cell(r, 1).value is None:
                continue
            mp = str(ws_src.cell(r, 5).value or '').strip()
            if mp not in map_order_seen:
                map_order_seen.append(mp)
            entry = {
                'name': str(ws_src.cell(r, 3).value or '').strip(),
                'role': str(ws_src.cell(r, 4).value or '').strip(),
                'map': mp,
                'world': str(ws_src.cell(r, 6).value or '').strip(),
                'pos': str(ws_src.cell(r, 7).value or '').strip(),
                'go_name': str(ws_src.cell(r, 9).value or '').strip(),
                'walk_sprite': str(ws_src.cell(r, 10).value or '').strip(),
                'attack_sprite': str(ws_src.cell(r, 11).value or '—').strip(),
                'source': 'Scene / Danh mục',
            }
            all_npcs.append(entry)
            npc_by_sprite.setdefault(entry['walk_sprite'], []).append(entry)

        existing_go_sp = {(e['go_name'], e['walk_sprite']) for e in all_npcs}
        existing_nm_sp = {(e['name'], e['walk_sprite']) for e in all_npcs}
        added_runtime_count = 0
        for go_n, nm, rl, mp, wd, pos, wk, ak in LIVE_RUNTIME_NPCS:
            if (go_n, wk) in existing_go_sp or (nm, wk) in existing_nm_sp:
                continue
            if mp not in map_order_seen:
                map_order_seen.append(mp)
            entry = {
                'name': nm, 'role': rl, 'map': mp, 'world': wd, 'pos': pos,
                'go_name': go_n, 'walk_sprite': wk, 'attack_sprite': ak,
                'source': 'Sinh tự động (Runtime)',
            }
            all_npcs.append(entry)
            npc_by_sprite.setdefault(entry['walk_sprite'], []).append(entry)
            added_runtime_count += 1

        # Verify all NONSTANDARD_SPRITES & APPLIED_NEW_SPRITES exist on disk
        applied_map = {rel: fn for fn, rel in APPLIED_NEW_SPRITES}
        assert set(NONSTANDARD_SPRITES).isdisjoint(applied_map.keys()), 'Overlap between NONSTANDARD and APPLIED!'
        missing_keys = [k for k in NONSTANDARD_SPRITES if not os.path.exists(os.path.join(PROJECT_ROOT, k))]
        if missing_keys:
            raise FileNotFoundError(f'Missing non-standard sprite files: {missing_keys}')
        missing_app = [rel for _, rel in APPLIED_NEW_SPRITES if not os.path.exists(os.path.join(PROJECT_ROOT, rel))]
        if missing_app:
            raise FileNotFoundError(f'Missing applied sprite files: {missing_app}')

        # Filter remaining non-standard NPCs
        nonstd_npcs = []
        rejected_rows = []
        for npc in all_npcs:
            sp = npc['walk_sprite']
            if sp in NONSTANDARD_SPRITES:
                cat, ratio_lbl, reason = NONSTANDARD_SPRITES[sp]
                is_vault = ('Điện Lưu Trữ' in npc['map'])
                entry = dict(npc)
                entry['category'] = cat
                entry['priority'] = CAT_PRIORITY[cat]
                entry['ratio'] = ratio_lbl
                entry['reason'] = reason
                entry['zone_group'] = 'Điện Lưu Trữ (Kho)' if is_vault else 'Map chính'
                if sp in REJECTED_NEW_SPRITES:
                    rej_fn, rej_reason = REJECTED_NEW_SPRITES[sp]
                    entry['update_status'] = STATUS_REJECTED
                    entry['update_note'] = f'File chưa đạt: {rej_fn} — {rej_reason}'
                    entry['rejected_file'] = rej_fn
                    entry['rejected_reason'] = rej_reason
                    rejected_rows.append(entry)
                else:
                    entry['update_status'] = STATUS_MISSING
                    entry['update_note'] = 'Còn thiếu — chưa có sprite mới.'
                nonstd_npcs.append(entry)

        # Build applied rows in source file order (includes all NPCs using each updated sprite)
        applied_rows = []
        for src_fn, rel_sp in APPLIED_NEW_SPRITES:
            matches = npc_by_sprite.get(rel_sp, [])
            for npc in matches:
                applied_rows.append({
                    'src_file': src_fn,
                    'name': npc['name'],
                    'role': npc['role'],
                    'map': npc['map'],
                    'go_name': npc['go_name'],
                    'walk_sprite': rel_sp,
                    'status': 'Đã áp dụng vào game (1344×756 8×4 RGBA)',
                })

        # Sort non-standard: Map chính first, then Điện Lưu Trữ; inside Điện Lưu Trữ put 4 Rejected first, then Priority -> Category -> Map -> Name
        prio_rank = {'CAO': 0, 'TRUNG BÌNH': 1, 'THẤP': 2}
        cat_rank = {c: i for i, c in enumerate(CAT_ORDER)}
        map_rank = {m: i for i, m in enumerate(map_order_seen)}
        nonstd_npcs.sort(key=lambda r: (
            0 if r['zone_group'] == 'Map chính' else 1,
            0 if r['update_status'] == STATUS_REJECTED else 1,
            prio_rank[r['priority']],
            cat_rank[r['category']],
            map_rank.get(r['map'], 999),
            r['name'].lower(),
        ))
        rejected_rows.sort(key=lambda r: r['rejected_file'])

        main_map_nonstd = [r for r in nonstd_npcs if r['zone_group'] == 'Map chính']
        vault_nonstd = [r for r in nonstd_npcs if r['zone_group'] == 'Điện Lưu Trữ (Kho)']

        total_npcs = len(all_npcs)
        total_nonstd = len(nonstd_npcs)
        total_missing = sum(1 for r in nonstd_npcs if r['update_status'] == STATUS_MISSING)
        total_rejected = len(rejected_rows)
        total_applied = len(applied_rows)
        total_std = total_npcs - total_nonstd

        border_by_cat = {
            CAT_CHIBI_HEAVY: (240, 115, 80, 255),
            CAT_CHIBI_MED: (238, 192, 72, 255),
            CAT_STYLE_DIFF: (130, 165, 235, 255),
        }
        thumb_cache = {}

        def get_thumb(rel_sprite, border_rgba, is_abs=False, strip_black_bg=False, col_idx=0):
            key = (rel_sprite, border_rgba, is_abs, strip_black_bg, col_idx)
            if key in thumb_cache:
                return thumb_cache[key]
            abs_p = rel_sprite if is_abs else os.path.join(PROJECT_ROOT, rel_sprite)
            if not os.path.exists(abs_p):
                return None
            out_p = os.path.join(thumb_dir, f'th_{len(thumb_cache):04d}.png')
            make_card_thumbnail(abs_p, out_p, border_rgba=border_rgba, cw=94, ch=98, strip_black_bg=strip_black_bg, col_idx=col_idx)
            thumb_cache[key] = out_p
            return out_p

        # Reference thumbnails for Overview sheet
        ref_walk_png = os.path.join(thumb_dir, 'ref_main_walk.png')
        ref_melee_png = os.path.join(thumb_dir, 'ref_main_melee.png')
        make_card_thumbnail(os.path.join(PROJECT_ROOT, 'Assets/Sprites/MainCharacterSheet.png'),
                            ref_walk_png, border_rgba=(72, 215, 130, 255), cw=104, ch=110)
        make_card_thumbnail(os.path.join(PROJECT_ROOT, 'Assets/Sprites/MainCharacterMeleeSheet.png'),
                            ref_melee_png, border_rgba=(72, 215, 130, 255), cw=104, ch=110)

        ex_chibi_h_png = os.path.join(thumb_dir, 'ex_chibi_h.png')
        ex_chibi_m_png = os.path.join(thumb_dir, 'ex_chibi_m.png')
        ex_style_png = os.path.join(thumb_dir, 'ex_style.png')
        make_card_thumbnail(os.path.join(PROJECT_ROOT, 'Assets/Resources/FantasiaReserveVault/Residents/Vault_282_PinkBunnyTwinTailSheet.png'),
                            ex_chibi_h_png, border_rgba=border_by_cat[CAT_CHIBI_HEAVY], cw=92, ch=98)
        make_card_thumbnail(os.path.join(PROJECT_ROOT, 'Assets/Sprites/FantasiaCave/ElfCity/ElfCity_NightElfSheet.png'),
                            ex_chibi_m_png, border_rgba=border_by_cat[CAT_CHIBI_MED], cw=92, ch=98)
        make_card_thumbnail(os.path.join(PROJECT_ROOT, 'Assets/Sprites/FantasiaCave/ElfCity/ElfPack_04_MintGoldSheet.png'),
                            ex_style_png, border_rgba=border_by_cat[CAT_STYLE_DIFF], cw=92, ch=98)

        # =====================================================================
        # BUILD WORKBOOK
        # =====================================================================
        wb = openpyxl.Workbook()

        NAVY = '16213E'
        SLATE_HDR = '223254'
        CRIMSON_HDR = '6B242B'
        GREEN_HDR = '1B5E3A'
        AMBER_HDR = '8A4B08'
        GOLD = 'E2B857'
        ROW_ALT = 'F5F7FC'
        BORDER_COL = 'C9D3E6'
        TEXT_DARK = '1C2434'
        TEXT_MUTED = '5A667E'

        FILL_HIGH = 'FADBD8'
        FILL_MED = 'FEF5E7'
        FILL_LOW = 'EBF5FB'
        FILL_MAINMAP = 'E8F8F5'
        FILL_VAULT = 'F4ECF7'
        FILL_STD = 'E9F7EF'
        FILL_REJECT = 'FDEBD0'
        FILL_MISSING = 'F8ECEC'

        thin = Side(border_style='thin', color=BORDER_COL)
        med_gold = Side(border_style='medium', color=GOLD)
        border_cell = Border(left=thin, right=thin, top=thin, bottom=thin)
        border_hdr = Border(left=thin, right=thin, top=med_gold, bottom=med_gold)

        def style_banner(ws, max_col, title, subtitle, bg_hdr=NAVY):
            ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=max_col)
            c1 = ws.cell(1, 1, title)
            c1.font = Font(name='Segoe UI', size=15, bold=True, color=GOLD)
            c1.fill = PatternFill('solid', fgColor=bg_hdr)
            c1.alignment = Alignment(horizontal='center', vertical='center')
            ws.row_dimensions[1].height = 36

            ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=max_col)
            c2 = ws.cell(2, 1, subtitle)
            c2.font = Font(name='Segoe UI', size=10, italic=True, color='DCE4F5')
            c2.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c2.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            ws.row_dimensions[2].height = 24
            ws.row_dimensions[3].height = 8

        # ---------------------------------------------------------------------
        # SHEET 1: TỔNG QUAN & ĐỐI CHIẾU
        # ---------------------------------------------------------------------
        ws_sum = wb.active
        ws_sum.title = 'Tổng Quan'
        ws_sum.views.sheetView[0].showGridLines = False

        style_banner(
            ws_sum, 9,
            'FANTASIA CHRONICLES — THỐNG KÊ NHÂN VẬT STYLE KHÔNG CHUẨN & TIẾN ĐỘ CẬP NHẬT SPRITE',
            f'Quét kỹ toàn bộ {total_npcs} NPC ({total_npcs - added_runtime_count} danh mục + {added_runtime_count} runtime) — Đã áp dụng {total_applied} NPC (234 Walk + 7 Attack/Heal = 241 sheet), đã xong 6/6 Attack/Heal khẩn cấp!'
        )

        # KPI Row (rows 4-5)
        kpis = [
            (1, 2, 'TỔNG NPC ĐÃ RÀ SOÁT', total_npcs, NAVY, GOLD),
            (3, 4, 'CÒN KHÔNG ĐẠT CHUẨN', f"=COUNTA('NV Style Không Chuẩn'!A5:A{4+total_nonstd})", '7B241C', 'FFD6D6'),
            (5, 6, 'CÒN THIẾU SPRITE MỚI', f'=COUNTIF(\'NV Style Không Chuẩn\'!H5:H{4+total_nonstd},"{STATUS_MISSING}")', '935116', 'FDEBD0'),
            (7, 7, 'FILE TẤN CÔNG / HỖ TRỢ', f"=COUNTA('Đồng Hành - Sprite Tấn Công'!A5:A{4+len(COMPANION_COMBAT_SHEETS_PENDING)})", AMBER_HDR, 'FFF0CC'),
            (8, 9, f'ĐẠT CHUẨN (GỒM {total_applied} MỚI)', '=A5-C5', '1E5631', 'D4F5E2'),
        ]
        ws_sum.row_dimensions[4].height = 20
        ws_sum.row_dimensions[5].height = 34
        for cs, ce, lbl, val, bg, fg in kpis:
            if ce > cs:
                ws_sum.merge_cells(start_row=4, start_column=cs, end_row=4, end_column=ce)
                ws_sum.merge_cells(start_row=5, start_column=cs, end_row=5, end_column=ce)
            cl = ws_sum.cell(4, cs, lbl)
            cl.font = Font(name='Segoe UI', size=9, bold=True, color='DCE4F5')
            cl.fill = PatternFill('solid', fgColor=bg)
            cl.alignment = Alignment(horizontal='center', vertical='center')
            cv = ws_sum.cell(5, cs, val)
            cv.font = Font(name='Segoe UI', size=18, bold=True, color=fg)
            cv.fill = PatternFill('solid', fgColor=bg)
            cv.alignment = Alignment(horizontal='center', vertical='center')

        ws_sum.row_dimensions[6].height = 10

        # Reference Visual Comparison Panel (rows 7-9)
        ws_sum.merge_cells('A7:I7')
        r7 = ws_sum.cell(7, 1, 'MẪU ĐỐI CHIẾU TRỰC QUAN: STYLE CHUẨN (NHÂN VẬT CHÍNH) VS. 3 NHÓM STYLE KHÔNG CHUẨN HIỆN CÒN')
        r7.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
        r7.fill = PatternFill('solid', fgColor=SLATE_HDR)
        r7.alignment = Alignment(horizontal='center', vertical='center')
        ws_sum.row_dimensions[7].height = 24

        ref_headers = [
            ('A8', 'CHUẨN: Đi bộ', FILL_STD, '196F3D'),
            ('B8', 'CHUẨN: Chiến đấu', FILL_STD, '196F3D'),
            ('C8:F8', 'TIÊU CHÍ STYLE CHUẨN (MAIN CHARACTER)', FILL_STD, '196F3D'),
            ('G8', 'Lỗi 1: Chibi nặng SD', FILL_HIGH, '922B21'),
            ('H8', 'Lỗi 2: Chibi vừa', FILL_MED, '9A7D0A'),
            ('I8', 'Lỗi 3: Painterly mềm', FILL_LOW, '1F618D'),
        ]
        ws_sum.row_dimensions[8].height = 22
        for rng, txt, bg, fg in ref_headers:
            if ':' in rng:
                ws_sum.merge_cells(rng)
                cell = ws_sum[rng.split(':')[0]]
            else:
                cell = ws_sum[rng]
            cell.value = txt
            cell.font = Font(name='Segoe UI', size=9, bold=True, color=fg)
            cell.fill = PatternFill('solid', fgColor=bg)
            cell.alignment = Alignment(horizontal='center', vertical='center')
            cell.border = border_cell

        ws_sum.row_dimensions[9].height = 90
        for col_i in range(1, 10):
            c = ws_sum.cell(9, col_i)
            c.border = border_cell
            c.fill = PatternFill('solid', fgColor=FILL_STD if col_i <= 6 else 'FFFFFF')
        ws_sum.merge_cells('C9:F9')
        desc_cell = ws_sum['C9']
        desc_cell.value = (
            "• Tỷ lệ cơ thể: ~4.2–5.0 đầu (đầu nhỏ gọn ~20–23% chiều cao, chân dài cân đối).\n"
            "• Nét vẽ: Pixel-art 2.5D isometric sắc nét, viền tối rõ, mảng bóng gọn.\n"
            "• Góc nhìn & Sheet: 4 hướng isometric 3/4 (SE/SW/NE/NW), chuẩn 8×4 (1344×756).\n"
            "• Nguồn chuẩn: MainCharacterSheet.png & MainCharacterMeleeSheet.png."
        )
        desc_cell.font = Font(name='Segoe UI', size=9, color=TEXT_DARK)
        desc_cell.alignment = Alignment(horizontal='left', vertical='center', wrap_text=True)

        for img_path, anchor, (w_px, h_px) in [
            (ref_walk_png, 'A9', (98, 104)),
            (ref_melee_png, 'B9', (98, 104)),
            (ex_chibi_h_png, 'G9', (88, 94)),
            (ex_chibi_m_png, 'H9', (88, 94)),
            (ex_style_png, 'I9', (88, 94)),
        ]:
            im_xl = XLImage(img_path)
            im_xl.width, im_xl.height = w_px, h_px
            ws_sum.add_image(im_xl, anchor)

        ws_sum.row_dimensions[10].height = 10

        # Table 1: Batch Processing Summary (rows 11-16)
        ws_sum.merge_cells('A11:I11')
        t0 = ws_sum.cell(11, 1, '1. TỔNG HỢP KẾT QUẢ CẬP NHẬT SPRITE MỚI (10 ĐỢT: 234 WALK + 7 ATTACK/HEAL = 241 SHEET) & XÓA DJ KAI')
        t0.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
        t0.fill = PatternFill('solid', fgColor=GREEN_HDR)
        t0.alignment = Alignment(horizontal='left', vertical='center')
        ws_sum.row_dimensions[11].height = 24

        b_hdrs = ['STT', 'Hạng mục xử lý', 'Trạng thái', 'Số lượng', 'Map chính', 'Điện Lưu Trữ', 'Sheet chi tiết', 'Ghi chú xử lý']
        ws_sum.row_dimensions[12].height = 26
        ws_sum.merge_cells('H12:I12')
        for ci, h in enumerate(b_hdrs, 1):
            c = ws_sum.cell(12, ci, h)
            c.font = Font(name='Segoe UI', size=9, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr
        ws_sum.cell(12, 9).border = border_hdr

        full_rng_stat = f"'NV Style Không Chuẩn'!H5:H{4+total_nonstd}"
        full_rng_zone = f"'NV Style Không Chuẩn'!J5:J{4+total_nonstd}"
        full_rng_cat = f"'NV Style Không Chuẩn'!D5:D{4+total_nonstd}"
        full_rng_map = f"'NV Style Không Chuẩn'!K5:K{4+total_nonstd}"
        full_rng_prio = f"'NV Style Không Chuẩn'!E5:E{4+total_nonstd}"

        batch_rows = [
            (1, 'Sprite Di Chuyển ĐẠT CHUẨN (10 đợt — 234 sheet)', 'Đã áp dụng vào game', f"=COUNTA('Đã Áp Dụng ({total_applied} NV)'!A5:A{4+total_applied})", f"=COUNTIF('Đã Áp Dụng ({total_applied} NV)'!D5:D{4+total_applied}, \"<>Điện Lưu Trữ (Kho Nhân Vật)\")", f"=COUNTIF('Đã Áp Dụng ({total_applied} NV)'!D5:D{4+total_applied}, \"Điện Lưu Trữ (Kho Nhân Vật)\")", f'Đã Áp Dụng ({total_applied} NV)',
             'Chuyển đổi chuẩn 1344×756 (8×4, 168×189/ô) RGBA trong suốt, xóa watermark, áp dụng trực tiếp vào Assets/ & cập nhật Danh_Sach_NPC.', FILL_STD),
            (2, 'File Tấn Công / Hỗ Trợ của Đồng Hành', '0 khẩn cấp + 2 đồng bộ', f"=COUNTA('Đồng Hành - Sprite Tấn Công'!A5:A{4+len(COMPANION_COMBAT_SHEETS_PENDING)})", f"=COUNTA('Đồng Hành - Sprite Tấn Công'!A5:A{4+len(COMPANION_COMBAT_SHEETS_PENDING)})", 0, 'Đồng Hành - Sprite Tấn Công',
             'Đã hoàn tất 6/6 file Attack/Heal khẩn cấp + CentaurCompanion (7 file)! Chỉ còn 2 đồng hành (Darkness & Hộ Vệ Đền Miko) cần sửa đồng bộ cả WalkSheet lẫn AttackSheet.', FILL_REJECT),
            (3, 'Nhân vật CÒN THIẾU sprite mới', 'Chờ bổ sung sprite mới', f'=COUNTIF({full_rng_stat}, "{STATUS_MISSING}")',
             f'=COUNTIFS({full_rng_stat}, "{STATUS_MISSING}", {full_rng_zone}, "Map chính")',
             f'=COUNTIFS({full_rng_stat}, "{STATUS_MISSING}", {full_rng_zone}, "Điện Lưu Trữ (Kho)")',
             'NV Style Không Chuẩn',
             'Chưa có sprite mới — ưu tiên bổ sung nhóm Map chính trước (xem sheet Ưu Tiên Map Chính).', FILL_MISSING),
            (4, 'Nhân vật DJ Kai (Quán Bar Vũ Trường)', 'Đã xóa bỏ hoàn toàn', 1, 1, 0, '—',
             'Đã xóa DJKai_Sheet.png, NightclubNPC25D.cs và gỡ sạch khỏi SetupNightclub.cs, GameMiniMap25D.cs & Danh_Sach_NPC.', 'EAECEE'),
        ]
        for idx_b, (stt, title_b, st_b, cnt_b, mc_b, vc_b, sh_b, note_b, bg_b) in enumerate(batch_rows):
            rb = 13 + idx_b
            ws_sum.row_dimensions[rb].height = 34
            ws_sum.merge_cells(start_row=rb, start_column=8, end_row=rb, end_column=9)
            for ci, v in enumerate([stt, title_b, st_b, cnt_b, mc_b, vc_b, sh_b, note_b], 1):
                c = ws_sum.cell(rb, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor=bg_b if ci in (2, 3, 4) else ('FFFFFF' if idx_b % 2 == 0 else ROW_ALT))
                c.font = Font(name='Segoe UI', size=9, bold=(ci in (1, 2, 3, 4)), color=TEXT_DARK)
                c.alignment = Alignment(horizontal='center' if ci in (1, 3, 4, 5, 6, 7) else 'left',
                                        vertical='center', wrap_text=True)
            ws_sum.cell(rb, 9).border = border_cell

        ws_sum.row_dimensions[17].height = 10

        # Table 2: Breakdown by Error Category (rows 18-23)
        ws_sum.merge_cells('A18:I18')
        t1 = ws_sum.cell(18, 1, '2. THỐNG KÊ NHÂN VẬT CÒN SAI STYLE THEO NHÓM LỖI')
        t1.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
        t1.fill = PatternFill('solid', fgColor=SLATE_HDR)
        t1.alignment = Alignment(horizontal='left', vertical='center')
        ws_sum.row_dimensions[18].height = 24

        cat_hdrs = ['STT', 'Nhóm lỗi Style', 'Ưu tiên', 'Tổng số NV', 'Map chính', 'Điện Lưu Trữ', 'Tỷ trọng / Lỗi', 'Mô tả đặc điểm lệch style', 'Hướng xử lý đề xuất']
        ws_sum.row_dimensions[19].height = 26
        for ci, h in enumerate(cat_hdrs, 1):
            c = ws_sum.cell(19, ci, h)
            c.font = Font(name='Segoe UI', size=9, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        cat_meta = {
            CAT_CHIBI_HEAVY: (
                'Siêu chibi SD (2.0–2.8 đầu), đầu chiếm 36–45% chiều cao, chân ngắn tũn, mắt quá to.',
                'Ưu tiên vẽ lại / thay sprite tỷ lệ người lớn ~4.5 đầu (sửa map chính trước).'
            ),
            CAT_CHIBI_MED: (
                'Đầu hơi to (2.9–3.5 đầu), thân ngắn hơn nhân vật chính khi đứng cạnh nhau.',
                'Điều chỉnh lại tỷ lệ đầu-thân hoặc bổ sung sprite chuẩn ở đợt tiếp theo.'
            ),
            CAT_STYLE_DIFF: (
                'Tỷ lệ cơ thể gần chuẩn (~3.8–4.5 đầu) nhưng nét vẽ airbrush/painterly mềm mờ, không pixel-art.',
                'Áp dụng pixel-art pass / vẽ lại viền pixel sắc nét ở đợt hoàn thiện cuối.'
            ),
        }

        cat_start_row = 20
        cat_tot_row = cat_start_row + len(CAT_ORDER)  # row 23
        for idx_c, cat in enumerate(CAT_ORDER, 1):
            rr = cat_start_row - 1 + idx_c
            ws_sum.row_dimensions[rr].height = 34
            prio = CAT_PRIORITY[cat]
            p_fill = FILL_HIGH if prio == 'CAO' else (FILL_MED if prio == 'TRUNG BÌNH' else FILL_LOW)
            desc_m, fix_m = cat_meta[cat]
            vals = [
                idx_c, cat, prio,
                f'=COUNTIF({full_rng_cat}, B{rr})',
                f'=COUNTIFS({full_rng_cat}, B{rr}, {full_rng_zone}, "Map chính")',
                f'=COUNTIFS({full_rng_cat}, B{rr}, {full_rng_zone}, "Điện Lưu Trữ (Kho)")',
                f'=D{rr}/$D${cat_tot_row}',
                desc_m, fix_m,
            ]
            for ci, v in enumerate(vals, 1):
                c = ws_sum.cell(rr, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor=p_fill if ci in (2, 3) else ('FFFFFF' if idx_c % 2 == 1 else ROW_ALT))
                c.font = Font(name='Segoe UI', size=9, bold=(ci in (1, 2, 3, 4)), color=TEXT_DARK)
                c.alignment = Alignment(horizontal='center' if ci in (1, 3, 4, 5, 6, 7) else 'left',
                                        vertical='center', wrap_text=True)
                if ci == 7:
                    c.number_format = '0.0%'

        ws_sum.row_dimensions[cat_tot_row].height = 28
        ws_sum.merge_cells(start_row=cat_tot_row, start_column=1, end_row=cat_tot_row, end_column=3)
        ws_sum.cell(cat_tot_row, 1, 'TỔNG CỘNG NHÂN VẬT CÒN KHÔNG ĐẠT CHUẨN')
        ws_sum.cell(cat_tot_row, 4, f'=SUM(D{cat_start_row}:D{cat_tot_row-1})')
        ws_sum.cell(cat_tot_row, 5, f'=SUM(E{cat_start_row}:E{cat_tot_row-1})')
        ws_sum.cell(cat_tot_row, 6, f'=SUM(F{cat_start_row}:F{cat_tot_row-1})')
        ws_sum.cell(cat_tot_row, 7, f'=SUM(G{cat_start_row}:G{cat_tot_row-1})')
        ws_sum.cell(cat_tot_row, 7).number_format = '0.0%'
        for ci in range(1, 10):
            c = ws_sum.cell(cat_tot_row, ci)
            c.font = Font(name='Segoe UI', size=9, bold=True, color=GOLD)
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.border = border_hdr
            c.alignment = Alignment(horizontal='center', vertical='center')

        ws_sum.row_dimensions[cat_tot_row + 1].height = 12

        # Table 3: Breakdown by Map
        m_hdr_title_row = cat_tot_row + 2  # row 25
        ws_sum.merge_cells(start_row=m_hdr_title_row, start_column=1, end_row=m_hdr_title_row, end_column=9)
        t2 = ws_sum.cell(m_hdr_title_row, 1, '3. THỐNG KÊ NHÂN VẬT CÒN SAI STYLE THEO BẢN ĐỒ (MAP)')
        t2.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
        t2.fill = PatternFill('solid', fgColor=SLATE_HDR)
        t2.alignment = Alignment(horizontal='left', vertical='center')
        ws_sum.row_dimensions[m_hdr_title_row].height = 24

        m_col_hdr_row = m_hdr_title_row + 1  # row 26
        map_hdrs = ['STT', 'Bản đồ (Map)', 'Khu vực', 'Tổng NPC của Map', 'Còn sai style', 'Còn thiếu sprite', 'Chưa phù hợp', 'Ưu tiên CAO', 'TB / THẤP']
        ws_sum.row_dimensions[m_col_hdr_row].height = 28
        for ci, h in enumerate(map_hdrs, 1):
            c = ws_sum.cell(m_col_hdr_row, ci, h)
            c.font = Font(name='Segoe UI', size=9, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        total_by_map = Counter(n['map'] for n in all_npcs)
        affected_maps = [m for m in map_order_seen if any(r['map'] == m for r in nonstd_npcs)]
        affected_maps.sort(key=lambda m: (1 if 'Điện Lưu Trữ' in m else 0, map_rank.get(m, 999)))

        m_data_start = m_col_hdr_row + 1
        for i_m, m_name in enumerate(affected_maps, 1):
            rm = m_col_hdr_row + i_m
            ws_sum.row_dimensions[rm].height = 23
            is_v = ('Điện Lưu Trữ' in m_name)
            zone_lbl = 'Điện Lưu Trữ (Kho)' if is_v else 'Map chính'
            row_vals = [
                i_m, m_name, zone_lbl, total_by_map[m_name],
                f'=COUNTIF({full_rng_map}, B{rm})',
                f'=COUNTIFS({full_rng_map}, B{rm}, {full_rng_stat}, "{STATUS_MISSING}")',
                f'=COUNTIFS({full_rng_map}, B{rm}, {full_rng_stat}, "{STATUS_REJECTED}")',
                f'=COUNTIFS({full_rng_map}, B{rm}, {full_rng_prio}, "CAO")',
                f'=COUNTIFS({full_rng_map}, B{rm}, {full_rng_prio}, "TRUNG BÌNH")+COUNTIFS({full_rng_map}, B{rm}, {full_rng_prio}, "THẤP")',
            ]
            for ci, v in enumerate(row_vals, 1):
                c = ws_sum.cell(rm, ci, v)
                c.border = border_cell
                bg = (FILL_VAULT if is_v else FILL_MAINMAP) if ci in (2, 3) else ('FFFFFF' if i_m % 2 == 1 else ROW_ALT)
                c.fill = PatternFill('solid', fgColor=bg)
                c.font = Font(name='Segoe UI', size=9, bold=(ci in (2, 5)), color=TEXT_DARK)
                c.alignment = Alignment(horizontal='left' if ci == 2 else 'center', vertical='center')

        tot_m_row = m_col_hdr_row + len(affected_maps) + 1
        ws_sum.row_dimensions[tot_m_row].height = 28
        ws_sum.merge_cells(start_row=tot_m_row, start_column=1, end_row=tot_m_row, end_column=3)
        ws_sum.cell(tot_m_row, 1, 'TỔNG CỘNG (CÁC MAP CÒN NHÂN VẬT SAI STYLE)')
        for ci, col_l in [(4, 'D'), (5, 'E'), (6, 'F'), (7, 'G'), (8, 'H'), (9, 'I')]:
            ws_sum.cell(tot_m_row, ci, f'=SUM({col_l}{m_data_start}:{col_l}{tot_m_row-1})')
        for ci in range(1, 10):
            c = ws_sum.cell(tot_m_row, ci)
            c.font = Font(name='Segoe UI', size=9, bold=True, color=GOLD)
            c.fill = PatternFill('solid', fgColor=NAVY)
            c.border = border_hdr
            c.alignment = Alignment(horizontal='center', vertical='center')

        for ci, w in enumerate([16, 33, 21, 16, 15, 17, 20, 34, 34], 1):
            ws_sum.column_dimensions[get_column_letter(ci)].width = w

        # ---------------------------------------------------------------------
        # HELPER: CHARACTER TABLE SHEETS (Sheet 2 & Sheet 3)
        # ---------------------------------------------------------------------
        def write_npc_sheet(ws, title, subtitle, rows, banner_bg):
            style_banner(ws, 15, title, subtitle, bg_hdr=banner_bg)
            headers = [
                'STT', 'Hình ảnh Sprite', 'Tên nhân vật', 'Nhóm lỗi Style',
                'Mức ưu tiên', 'Tỷ lệ ước lượng', 'Chi tiết lệch so với Style chuẩn',
                'Trạng thái cập nhật', 'Ghi chú kiểm duyệt / File mới',
                'Khu vực', 'Bản đồ (Map)', 'Vai trò / Phân loại',
                'Mã GameObject', 'Sprite Di Chuyển', 'Sprite Chiến Đấu / Hồi Máu'
            ]
            ws.row_dimensions[4].height = 36
            for ci, h in enumerate(headers, 1):
                c = ws.cell(4, ci, h)
                c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
                c.fill = PatternFill('solid', fgColor=SLATE_HDR)
                c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
                c.border = border_hdr

            img_count = 0
            for i, r in enumerate(rows, 1):
                er = 4 + i
                ws.row_dimensions[er].height = 82
                alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
                p_bg = FILL_HIGH if r['priority'] == 'CAO' else (FILL_MED if r['priority'] == 'TRUNG BÌNH' else FILL_LOW)
                s_bg = FILL_REJECT if r['update_status'] == STATUS_REJECTED else FILL_MISSING
                z_bg = FILL_MAINMAP if r['zone_group'] == 'Map chính' else FILL_VAULT

                vals = [
                    i, '', r['name'], r['category'], r['priority'], r['ratio'],
                    r['reason'], r['update_status'], r['update_note'],
                    r['zone_group'], r['map'], r['role'],
                    r['go_name'], r['walk_sprite'], r['attack_sprite']
                ]
                for ci, v in enumerate(vals, 1):
                    c = ws.cell(er, ci, v)
                    c.border = border_cell
                    if ci in (4, 5):
                        fg_fill = p_bg
                    elif ci in (8, 9):
                        fg_fill = s_bg
                    elif ci in (10, 11):
                        fg_fill = z_bg
                    else:
                        fg_fill = alt_bg
                    c.fill = PatternFill('solid', fgColor=fg_fill)
                    if ci == 5:
                        font_col = '922B21' if r['priority'] == 'CAO' else ('9A7D0A' if r['priority'] == 'TRUNG BÌNH' else '1F618D')
                    elif ci == 8:
                        font_col = '9A5B00' if r['update_status'] == STATUS_REJECTED else '8E2424'
                    elif ci >= 13:
                        font_col = TEXT_MUTED
                    else:
                        font_col = TEXT_DARK
                    c.font = Font(
                        name='Segoe UI',
                        size=10 if ci in (1, 3, 5, 8) else 9,
                        bold=(ci in (1, 3, 5, 8)),
                        color=font_col
                    )
                    c.alignment = Alignment(
                        horizontal='center' if ci in (1, 2, 5, 6, 8, 10) or (ci == 15 and v == '—') else 'left',
                        vertical='center',
                        wrap_text=True
                    )

                tp = get_thumb(r['walk_sprite'], border_by_cat[r['category']])
                if tp and os.path.exists(tp):
                    img = XLImage(tp)
                    img.width, img.height = 88, 92
                    ws.add_image(img, f'B{er}')
                    img_count += 1

            col_widths = [8, 18, 24, 29, 15, 16, 40, 26, 42, 19, 25, 22, 28, 48, 42]
            for ci, w in enumerate(col_widths, 1):
                ws.column_dimensions[get_column_letter(ci)].width = w
            ws.freeze_panes = 'A5'
            ws.auto_filter.ref = f'A4:O{4+len(rows)}'
            return img_count

        # SHEET 2: TOÀN BỘ NHÂN VẬT CÒN STYLE KHÔNG CHUẨN
        ws_all = wb.create_sheet('NV Style Không Chuẩn')
        cnt_all_imgs = write_npc_sheet(
            ws_all,
            f'NHÂN VẬT CÒN STYLE KHÔNG CHUẨN ({total_nonstd}/{total_npcs} NV — {total_missing} CÒN THIẾU + {total_rejected} CHƯA PHÙ HỢP)',
            'Map chính xếp trước (toàn bộ còn thiếu sprite mới) → Điện Lưu Trữ xếp sau (4 NV chưa phù hợp đưa lên đầu kèm ghi chú, tiếp theo là nhóm còn thiếu)',
            nonstd_npcs,
            banner_bg=CRIMSON_HDR,
        )

        # SHEET 3: ƯU TIÊN MAP CHÍNH
        ws_main = wb.create_sheet('Ưu Tiên Map Chính')
        cnt_main_imgs = write_npc_sheet(
            ws_main,
            f'ƯU TIÊN BỔ SUNG TRƯỚC: MAP CHÍNH CÒN THIẾU SPRITE CHUẨN ({len(main_map_nonstd)} NHÂN VẬT)',
            'Tách riêng toàn bộ NPC đang đứng trên các bản đồ chơi chính (chưa có trong bộ 59 sprite mới) để ưu tiên hoàn thiện trước',
            main_map_nonstd,
            banner_bg='7D3C12',
        )

        cnt_rej_imgs = 0
        if total_rejected > 0:
            # ---------------------------------------------------------------------
            # SHEET 4: CHƯA PHÙ HỢP (4 NV) — ĐỐI CHIẾU TRỰC QUAN CŨ VS MỚI
            # ---------------------------------------------------------------------
            ws_rej = wb.create_sheet(f'Chưa Phù Hợp ({total_rejected} NV)')
            style_banner(
                ws_rej, 9,
                f'4 SPRITE MỚI CHƯA PHÙ HỢP — ĐÃ GHI CHÚ & GIỮ NGUYÊN SPRITE CŨ TRONG GAME',
                'Các file này thuộc bộ 59 sprite mới nhưng bị lệch vũ khí, mất đạo cụ đặc trưng hoặc sai vai trò nhân vật so với thiết kế & thoại trong game',
                bg_hdr=AMBER_HDR,
            )
            rej_hdrs = [
                'STT', 'Sprite CŨ (đang giữ)', 'Sprite MỚI (chưa đạt)', 'Tên nhân vật',
                'Bản đồ (Map)', 'Mã GameObject', 'File mới chưa áp dụng',
                'Lý do chưa phù hợp (cần sửa lại)', 'Đường dẫn sprite gốc trong dự án'
            ]
            ws_rej.row_dimensions[4].height = 34
            for ci, h in enumerate(rej_hdrs, 1):
                c = ws_rej.cell(4, ci, h)
                c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
                c.fill = PatternFill('solid', fgColor=SLATE_HDR)
                c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
                c.border = border_hdr

            cnt_rej_imgs = 0
            for i, r in enumerate(rejected_rows, 1):
                er = 4 + i
                ws_rej.row_dimensions[er].height = 88
                alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
                vals = [
                    i, '', '', r['name'], r['map'], r['go_name'],
                    r['rejected_file'], r['rejected_reason'], r['walk_sprite']
                ]
                for ci, v in enumerate(vals, 1):
                    c = ws_rej.cell(er, ci, v)
                    c.border = border_cell
                    c.fill = PatternFill('solid', fgColor=FILL_REJECT if ci in (7, 8) else alt_bg)
                    c.font = Font(name='Segoe UI', size=10 if ci in (1, 4) else 9, bold=(ci in (1, 4, 7)), color=TEXT_MUTED if ci == 9 else TEXT_DARK)
                    c.alignment = Alignment(horizontal='center' if ci in (1, 2, 3) else 'left', vertical='center', wrap_text=True)

                tp_old = get_thumb(r['walk_sprite'], (225, 160, 60, 255))
                if tp_old and os.path.exists(tp_old):
                    im_o = XLImage(tp_old)
                    im_o.width, im_o.height = 88, 92
                    ws_rej.add_image(im_o, f'B{er}')
                    cnt_rej_imgs += 1

                new_abs = os.path.join(NEW_SPRITES_DIR, r['rejected_file'])
                tp_new = get_thumb(new_abs, (235, 90, 90, 255), is_abs=True, strip_black_bg=True)
                if tp_new and os.path.exists(tp_new):
                    im_n = XLImage(tp_new)
                    im_n.width, im_n.height = 88, 92
                    ws_rej.add_image(im_n, f'C{er}')
                    cnt_rej_imgs += 1

            for ci, w in enumerate([8, 18, 18, 25, 24, 29, 44, 50, 48], 1):
                ws_rej.column_dimensions[get_column_letter(ci)].width = w
            ws_rej.freeze_panes = 'A5'



        # ---------------------------------------------------------------------
        # SHEET: ĐỒNG HÀNH — SPRITE TẤN CÔNG / HỖ TRỢ CẦN CẬP NHẬT
        # ---------------------------------------------------------------------
        ws_atk = wb.create_sheet('Đồng Hành - Sprite Tấn Công')
        n_atk_urg = sum(1 for x in COMPANION_COMBAT_SHEETS_PENDING if x['priority'] == 'KHẨN CẤP')
        n_atk_sync = len(COMPANION_COMBAT_SHEETS_PENDING) - n_atk_urg
        style_banner(
            ws_atk, 12,
            f'ĐỒNG HÀNH & LÍNH GÁC — FILE SPRITE TẤN CÔNG / HỖ TRỢ CẦN SỬA ({len(COMPANION_COMBAT_SHEETS_PENDING)} FILE: {n_atk_urg} KHẨN CẤP + {n_atk_sync} ĐỒNG BỘ)',
            'Đã hoàn tất toàn bộ 6 file khẩn cấp + Nữ Kiếm Khách Nhân Mã! Chỉ còn 2 đồng hành cuối cùng cần sửa đồng bộ cả Di Chuyển lẫn Tấn Công (Darkness & Hộ Vệ Đền Miko).',
            bg_hdr=AMBER_HDR,
        )
        atk_hdrs = [
            'STT', 'Sprite Di Chuyển (hiện tại)', 'Sprite Tấn Công / Hỗ Trợ (chưa sửa)',
            'Tên nhân vật', 'Vai trò', 'Bản đồ (Map)', 'Tình trạng đồng bộ',
            'Mức ưu tiên', 'Thông số kỹ thuật file (Size / Grid / Hướng)',
            'Mô tả file Tấn Công / Hỗ Trợ (hành động, vũ khí, hiệu ứng & yêu cầu vẽ lại)',
            'Đường dẫn file Di Chuyển', 'Đường dẫn file Tấn Công / Hỗ Trợ cần sửa'
        ]
        ws_atk.row_dimensions[4].height = 36
        for ci, h in enumerate(atk_hdrs, 1):
            c = ws_atk.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        cnt_atk_imgs = 0
        for i, item in enumerate(COMPANION_COMBAT_SHEETS_PENDING, 1):
            er = 4 + i
            ws_atk.row_dimensions[er].height = 96
            alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
            is_urg = (item['priority'] == 'KHẨN CẤP')
            st_bg = FILL_HIGH if is_urg else FILL_MED
            st_col = '922B21' if is_urg else '9A5B00'

            vals = [
                i, '', '', item['name'], item['role'], item['map'],
                item['sync_status'], item['priority'], item['specs'],
                item['action_desc'], item['walk_sprite'], item['combat_sprite']
            ]
            for ci, v in enumerate(vals, 1):
                c = ws_atk.cell(er, ci, v)
                c.border = border_cell
                if ci in (7, 8):
                    fg_fill = st_bg
                elif ci == 12:
                    fg_fill = 'FFF8DC'
                else:
                    fg_fill = alt_bg
                c.fill = PatternFill('solid', fgColor=fg_fill)
                c.font = Font(
                    name='Segoe UI',
                    size=10 if ci in (1, 4, 8) else 9,
                    bold=(ci in (1, 4, 7, 8, 12)),
                    color=st_col if ci in (7, 8) else (TEXT_MUTED if ci == 11 else TEXT_DARK)
                )
                c.alignment = Alignment(
                    horizontal='center' if ci in (1, 2, 3, 5, 7, 8) else 'left',
                    vertical='center',
                    wrap_text=True
                )

            tp_wk = get_thumb(item['walk_sprite'], (72, 200, 125, 255) if is_urg else (238, 192, 72, 255), col_idx=0)
            if tp_wk and os.path.exists(tp_wk):
                im_w = XLImage(tp_wk)
                im_w.width, im_w.height = 88, 92
                ws_atk.add_image(im_w, f'B{er}')
                cnt_atk_imgs += 1

            # Pick col_idx=4 (peak strike / heal glow frame!) for the Attack/Heal thumbnail
            tp_ak = get_thumb(item['combat_sprite'], (235, 90, 90, 255), col_idx=4)
            if tp_ak and os.path.exists(tp_ak):
                im_a = XLImage(tp_ak)
                im_a.width, im_a.height = 88, 92
                ws_atk.add_image(im_a, f'C{er}')
                cnt_atk_imgs += 1

        for ci, w in enumerate([7, 18, 18, 24, 24, 25, 30, 14, 30, 58, 44, 48], 1):
            ws_atk.column_dimensions[get_column_letter(ci)].width = w
        ws_atk.freeze_panes = 'A5'
        ws_atk.auto_filter.ref = f'A4:L{4+len(COMPANION_COMBAT_SHEETS_PENDING)}'
        print(f'  - Companion Attack/Heal sheet: {len(COMPANION_COMBAT_SHEETS_PENDING)} files ({n_atk_urg} KHẨN CẤP, {n_atk_sync} ĐỒNG BỘ, {cnt_atk_imgs} embedded imgs)')

        # ---------------------------------------------------------------------
        # SHEET 5: ĐÃ ÁP DỤNG (55 NV)
        # ---------------------------------------------------------------------
        ws_app = wb.create_sheet(f'Đã Áp Dụng ({total_applied} NV)')
        style_banner(
            ws_app, 8,
            f'{total_applied} SPRITE MỚI ĐẠT CHUẨN — ĐÃ ÁP DỤNG TRỰC TIẾP VÀO GAME',
            'Toàn bộ sprite mới đã được tách nền đen, xóa watermark, căn chân chuẩn 1344×756 (8×4, 168×189/ô) RGBA trong suốt và ghi đè giữ nguyên .meta GUID',
            bg_hdr=GREEN_HDR,
        )
        app_hdrs = [
            'STT', 'Ảnh Sprite Mới (trong game)', 'Tên nhân vật', 'Bản đồ (Map)',
            'Mã GameObject', 'File nguồn (đợt cập nhật)', 'File đích đã cập nhật trong dự án', 'Trạng thái'
        ]
        ws_app.row_dimensions[4].height = 34
        for ci, h in enumerate(app_hdrs, 1):
            c = ws_app.cell(4, ci, h)
            c.font = Font(name='Segoe UI', size=10, bold=True, color='FFFFFF')
            c.fill = PatternFill('solid', fgColor=SLATE_HDR)
            c.alignment = Alignment(horizontal='center', vertical='center', wrap_text=True)
            c.border = border_hdr

        cnt_app_imgs = 0
        for i, r in enumerate(applied_rows, 1):
            er = 4 + i
            ws_app.row_dimensions[er].height = 82
            alt_bg = 'FFFFFF' if i % 2 == 1 else ROW_ALT
            vals = [i, '', r['name'], r['map'], r['go_name'], r['src_file'], r['walk_sprite'], r['status']]
            for ci, v in enumerate(vals, 1):
                c = ws_app.cell(er, ci, v)
                c.border = border_cell
                c.fill = PatternFill('solid', fgColor=FILL_STD if ci == 8 else alt_bg)
                c.font = Font(name='Segoe UI', size=10 if ci in (1, 3) else 9, bold=(ci in (1, 3, 8)),
                              color='196F3D' if ci == 8 else (TEXT_MUTED if ci in (5, 7) else TEXT_DARK))
                c.alignment = Alignment(horizontal='center' if ci in (1, 2, 8) else 'left', vertical='center', wrap_text=True)

            tp = get_thumb(r['walk_sprite'], (72, 200, 125, 255))
            if tp and os.path.exists(tp):
                im_a = XLImage(tp)
                im_a.width, im_a.height = 88, 92
                ws_app.add_image(im_a, f'B{er}')
                cnt_app_imgs += 1

        for ci, w in enumerate([8, 19, 25, 24, 28, 44, 52, 30], 1):
            ws_app.column_dimensions[get_column_letter(ci)].width = w
        ws_app.freeze_panes = 'A5'
        ws_app.auto_filter.ref = f'A4:H{4+len(applied_rows)}'

        wb.save(OUT_XLSX)

        print(f'Saved: {OUT_XLSX}')
        print(f'Total NPCs audited: {total_npcs} (Standard OK: {total_std}, Still Non-standard: {total_nonstd})')
        print(f'  - Applied new sprites (now standard): {total_applied} (embedded imgs: {cnt_app_imgs})')
        print(f'  - Rejected new sprites (kept old):    {total_rejected} (embedded imgs: {cnt_rej_imgs})')
        print(f'  - Still missing new sprites:          {total_missing} ({len(main_map_nonstd)} Map chính, {total_missing - len(main_map_nonstd)} Điện Lưu Trữ)')
        print(f'  - Sheet2 all nonstd embedded imgs:    {cnt_all_imgs} | Sheet3 Map chính imgs: {cnt_main_imgs}')
        cat_counts = Counter(r['category'] for r in nonstd_npcs)
        for c in CAT_ORDER:
            mc = sum(1 for r in main_map_nonstd if r['category'] == c)
            vc = sum(1 for r in vault_nonstd if r['category'] == c)
            print(f'  [{CAT_PRIORITY[c]:10s}] {c:35s}: {cat_counts[c]:3d} total ({mc:2d} Map chính, {vc:3d} Kho)')
    finally:
        shutil.rmtree(thumb_dir, ignore_errors=True)


if __name__ == '__main__':
    build_report()
