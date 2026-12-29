import os
from PIL import Image, ImageDraw

# Complete verified item & weapon catalog from live scripts & SampleScene.unity.
# Real icon paths are relative to PROJECT_ROOT; None triggers a crisp procedural
# category badge thumbnail (explicitly labeled as temporary illustration in Excel).
ITEM_CATALOG = [
    # --- Vũ khí (5) ---
    {
        'id': 'iron_sword',
        'name': 'Kiếm Sắt',
        'category': 'Vũ khí',
        'tag': 'PHỔ THÔNG',
        'stats': '+8 ATK',
        'price': '80 G',
        'source': 'Thợ rèn (BlacksmithNPC25D)',
        'map': 'Fantasia - Khu rừng & Làng',
        'desc': 'Thanh kiếm sắt chắc chắn do thợ rèn làng đúc.',
        'icon_path': 'Assets/Resources/Weapons/IronSword_Icon.png',
        'pixel_art': True,
        'border': (173, 191, 217, 255),
        'fallback': 'iron_sword',
    },
    {
        'id': 'steel_longsword',
        'name': 'Trường Kiếm Thép',
        'category': 'Vũ khí',
        'tag': 'TINH XẢO',
        'stats': '+14 ATK',
        'price': '180 G',
        'source': 'Thợ rèn (BlacksmithNPC25D)',
        'map': 'Fantasia - Khu rừng & Làng',
        'desc': 'Lưỡi thép sắc bén rèn từ lửa than hồng.',
        'icon_path': 'Assets/Resources/Weapons/SteelLongsword_Icon.png',
        'pixel_art': True,
        'border': (92, 214, 245, 255),
        'fallback': 'steel_longsword',
    },
    {
        'id': 'wolfking_greatsword',
        'name': 'Đại Kiếm Vua Sói',
        'category': 'Vũ khí',
        'tag': 'HUYỀN THOẠI',
        'stats': '+24 ATK',
        'price': '400 G',
        'source': 'Thợ rèn (BlacksmithNPC25D)',
        'map': 'Fantasia - Khu rừng & Làng',
        'desc': 'Trọng kiếm huyền thoại khắc dấu sói hoang băng giá.',
        'icon_path': 'Assets/Resources/Weapons/WolfKingGreatsword_Icon.png',
        'pixel_art': True,
        'border': (235, 189, 87, 255),
        'fallback': 'wolfking_greatsword',
    },
    {
        'id': 'knife',
        'name': 'Dao bếp',
        'category': 'Vũ khí',
        'tag': 'Nhặt / Khởi đầu',
        'stats': '+12 ATK (builtin: +4 ATK)',
        'price': 'Miễn phí (Nhặt)',
        'source': 'Nhặt trên bàn (KnifePickup25D)',
        'map': 'Trong nhà (Căn hộ)',
        'desc': 'Con dao sắc lấy từ trong nhà. Trang bị trong túi đồ [I] để tăng sát thương và chém quái.',
        'icon_path': 'Assets/Sprites/Items/Knife_Icon.png',
        'pixel_art': False,
        'border': (160, 178, 204, 255),
        'fallback': 'knife',
    },
    {
        'id': 'heavy_wrench',
        'name': 'Cờ-lê hạng nặng',
        'category': 'Vũ khí',
        'tag': 'Thế giới thực',
        'stats': '+12 ATK',
        'price': '180,000đ',
        'source': 'Thợ máy Hùng (BikeMechanicNPC25D)',
        'map': 'Tiệm sửa xe',
        'desc': 'Vũ khí thép tôi đặc chế từ Tiệm sửa xe. Tăng +12 ATK khi trang bị.',
        'icon_path': None,
        'pixel_art': True,
        'border': (184, 152, 114, 255),
        'fallback': 'wrench',
    },
    # --- Thuốc hồi phục Fantasia (4) ---
    {
        'id': 'hp_potion_small',
        'name': 'Bình Máu Nhỏ',
        'category': 'Thuốc (Fantasia)',
        'tag': 'Gán nhanh [Z]',
        'stats': '+40 HP',
        'price': '25 G',
        'source': 'Thương nhân Thuốc (PotionMerchantNPC25D)',
        'map': 'Fantasia - Kinh thành',
        'desc': 'Hồi phục 40 HP ngay lập tức. Gọn nhẹ cho những chuyến đi đầu.',
        'icon_path': 'Assets/Resources/Items/Potion_Small_Icon.png',
        'pixel_art': True,
        'border': (232, 94, 94, 255),
        'fallback': 'hp_potion',
    },
    {
        'id': 'hp_potion_medium',
        'name': 'Bình Máu Trung',
        'category': 'Thuốc (Fantasia)',
        'tag': 'Gán nhanh [Z]',
        'stats': '+90 HP',
        'price': '55 G',
        'source': 'Thương nhân Thuốc (PotionMerchantNPC25D)',
        'map': 'Fantasia - Kinh thành',
        'desc': 'Hồi phục 90 HP. Tinh chất thảo dược cô đặc của kinh thành.',
        'icon_path': 'Assets/Resources/Items/Potion_Medium_Icon.png',
        'pixel_art': True,
        'border': (232, 94, 94, 255),
        'fallback': 'hp_potion',
    },
    {
        'id': 'hp_potion_large',
        'name': 'Bình Máu Đại',
        'category': 'Thuốc (Fantasia)',
        'tag': 'Gán nhanh [Z]',
        'stats': '+180 HP',
        'price': '110 G',
        'source': 'Thương nhân Thuốc (PotionMerchantNPC25D)',
        'map': 'Fantasia - Kinh thành',
        'desc': 'Hồi phục 180 HP. Thần dược đỏ quý hiếm cứu nguy trước Boss.',
        'icon_path': 'Assets/Resources/Items/Potion_Large_Icon.png',
        'pixel_art': True,
        'border': (245, 130, 110, 255),
        'fallback': 'hp_potion',
    },
    {
        'id': 'stamina_potion',
        'name': 'Bình Thể Lực',
        'category': 'Thuốc (Fantasia)',
        'tag': 'Gán nhanh [Z]',
        'stats': '+60 TL',
        'price': '35 G',
        'source': 'Thương nhân Thuốc (PotionMerchantNPC25D)',
        'map': 'Fantasia - Kinh thành',
        'desc': 'Hồi phục 60 Thể lực (TL). Tiếp sức liên tục khi chiến đấu dài.',
        'icon_path': 'Assets/Resources/Items/Potion_Stamina_Icon.png',
        'pixel_art': True,
        'border': (76, 196, 128, 255),
        'fallback': 'stam_potion',
    },
    # --- Thuốc EXP dùng ngay (3) ---
    {
        'id': '— (dùng ngay)',
        'name': 'Thuốc EXP Nhỏ',
        'category': 'Thuốc EXP (Dùng ngay)',
        'tag': 'Không vào túi đồ',
        'stats': '+50 EXP',
        'price': '30 G',
        'source': 'Nữ kiếm sĩ Elf (CaveExpMerchantNPC25D)',
        'map': 'Hang Làng Elf',
        'desc': 'Uống vào hấp thụ kinh nghiệm ngay lập tức tại Hang Làng Elf.',
        'icon_path': None,
        'pixel_art': True,
        'border': (100, 180, 245, 255),
        'fallback': 'exp_small',
    },
    {
        'id': '— (dùng ngay)',
        'name': 'Thuốc EXP Trung',
        'category': 'Thuốc EXP (Dùng ngay)',
        'tag': 'Không vào túi đồ',
        'stats': '+150 EXP',
        'price': '75 G',
        'source': 'Nữ kiếm sĩ Elf (CaveExpMerchantNPC25D)',
        'map': 'Hang Làng Elf',
        'desc': 'Uống vào hấp thụ kinh nghiệm ngay lập tức tại Hang Làng Elf.',
        'icon_path': None,
        'pixel_art': True,
        'border': (176, 120, 245, 255),
        'fallback': 'exp_medium',
    },
    {
        'id': '— (dùng ngay)',
        'name': 'Thuốc EXP Cổ Đại',
        'category': 'Thuốc EXP (Dùng ngay)',
        'tag': 'Không vào túi đồ',
        'stats': '+400 EXP',
        'price': '180 G',
        'source': 'Nữ kiếm sĩ Elf (CaveExpMerchantNPC25D)',
        'map': 'Hang Làng Elf',
        'desc': 'Tinh chất pha lê cổ đại, hấp thụ EXP ngay lập tức.',
        'icon_path': None,
        'pixel_art': True,
        'border': (235, 195, 92, 255),
        'fallback': 'exp_ancient',
    },
    # --- Lương thực Fantasia (3) ---
    {
        'id': 'wheat_bread',
        'name': 'Cơm nắm muối vừng',
        'category': 'Lương thực (Fantasia)',
        'tag': 'Tiêu hao',
        'stats': '+15 HP • +35 Đói',
        'price': '15 G',
        'source': 'Bác nông dân (FarmerNPC25D)',
        'map': 'Fantasia - Khu rừng & Làng',
        'desc': 'Cơm nắm dẻo thơm hương lúa mới.',
        'icon_path': None,
        'pixel_art': True,
        'border': (218, 190, 118, 255),
        'fallback': 'onigiri',
    },
    {
        'id': 'fresh_wheat_ration',
        'name': 'Xôi nếp làng',
        'category': 'Lương thực (Fantasia)',
        'tag': 'Tiêu hao',
        'stats': '+25 TL • +50 Đói',
        'price': '25 G',
        'source': 'Bác nông dân (FarmerNPC25D)',
        'map': 'Fantasia - Khu rừng & Làng',
        'desc': 'Xôi nếp gạo mới giúp hồi sức nhanh.',
        'icon_path': None,
        'pixel_art': True,
        'border': (138, 198, 108, 255),
        'fallback': 'xoi',
    },
    {
        'id': 'village_food_basket',
        'name': 'Giỏ lương thực làng',
        'category': 'Lương thực (Fantasia)',
        'tag': 'Tiêu hao',
        'stats': '+50 HP • +40 TL • +80 Đói',
        'price': '45 G',
        'source': 'Bác nông dân (FarmerNPC25D)',
        'map': 'Fantasia - Khu rừng & Làng',
        'desc': 'Đầy đủ bánh mì, trái cây và nước suối.',
        'icon_path': None,
        'pixel_art': True,
        'border': (225, 168, 76, 255),
        'fallback': 'basket',
    },
    # --- Đồ ăn / Thức uống Thế giới thực (6) ---
    {
        'id': 'banh_mi',
        'name': 'Bánh mì thịt',
        'category': 'Đồ ăn / Thức uống',
        'tag': 'Tiêu hao',
        'stats': '+30 HP • +50 Đói',
        'price': '25,000đ (Tủ lạnh: miễn phí x2)',
        'source': 'Chủ tiệm tạp hoá (ShopNPC25D) / Tủ lạnh',
        'map': 'Tiệm tạp hoá / Trong nhà',
        'desc': 'Bánh mì thịt giòn nóng hổi, hồi no và máu.',
        'icon_path': 'Assets/Sprites/Items/BanhMi_Icon.png',
        'pixel_art': False,
        'border': (218, 168, 92, 255),
        'fallback': 'basket',
    },
    {
        'id': 'cup_noodles',
        'name': 'Mì ly',
        'category': 'Đồ ăn / Thức uống',
        'tag': 'Tiêu hao',
        'stats': '+25 HP • +35 Đói',
        'price': '15,000đ (Tủ lạnh: miễn phí x2)',
        'source': 'Chủ tiệm tạp hoá (ShopNPC25D) / Tủ lạnh',
        'map': 'Tiệm tạp hoá / Trong nhà',
        'desc': 'Mì ly tiện lợi ăn liền khi đói.',
        'icon_path': 'Assets/Sprites/Items/CupNoodles_Icon.png',
        'pixel_art': False,
        'border': (228, 118, 92, 255),
        'fallback': 'basket',
    },
    {
        'id': 'noodle_pack',
        'name': 'Mì gói Hảo Hảo',
        'category': 'Đồ ăn / Thức uống',
        'tag': 'Tiêu hao',
        'stats': '+20 Đói',
        'price': '8,000đ (Tủ lạnh: miễn phí x3)',
        'source': 'Chủ tiệm tạp hoá (ShopNPC25D) / Tủ lạnh',
        'map': 'Tiệm tạp hoá / Trong nhà',
        'desc': 'Gói mì quốc dân chống đói nhanh.',
        'icon_path': 'Assets/Sprites/Items/NoodlePack_Icon.png',
        'pixel_art': False,
        'border': (228, 128, 148, 255),
        'fallback': 'basket',
    },
    {
        'id': 'coffee',
        'name': 'Cà phê sữa đá',
        'category': 'Đồ ăn / Thức uống',
        'tag': 'Khởi đầu x1 / Tặng NPC',
        'stats': '+40 TL • +10 Đói (Khởi đầu: +30 TL)',
        'price': '20,000đ (Tủ lạnh: miễn phí x2)',
        'source': 'Khởi đầu / Chủ tiệm tạp hoá / Tủ lạnh',
        'map': 'Tiệm tạp hoá / Trong nhà',
        'desc': 'Hồi Thể lực và Đói. Rất hợp cho dân code thức khuya; có thể tặng Y tá / Bartender.',
        'icon_path': 'Assets/Sprites/Apartment/IcedCoffee.png',
        'pixel_art': False,
        'border': (184, 134, 92, 255),
        'fallback': 'basket',
    },
    {
        'id': 'phin_coffee',
        'name': 'Cà phê phin',
        'category': 'Đồ ăn / Thức uống',
        'tag': 'Tiêu hao',
        'stats': '+35 TL',
        'price': '18,000đ (Tủ lạnh: miễn phí x2)',
        'source': 'Chủ tiệm tạp hoá (ShopNPC25D) / Tủ lạnh',
        'map': 'Tiệm tạp hoá / Trong nhà',
        'desc': 'Cà phê phin đậm vị giúp tỉnh táo.',
        'icon_path': 'Assets/Sprites/Apartment/PhinCoffee.png',
        'pixel_art': False,
        'border': (158, 118, 86, 255),
        'fallback': 'basket',
    },
    {
        'id': 'water_bottle',
        'name': 'Nước suối',
        'category': 'Đồ ăn / Thức uống',
        'tag': 'Tiêu hao',
        'stats': '+20 HP • +25 TL',
        'price': '10,000đ (Tủ lạnh: miễn phí x4)',
        'source': 'Chủ tiệm tạp hoá (ShopNPC25D) / Tủ lạnh',
        'map': 'Tiệm tạp hoá / Trong nhà',
        'desc': 'Chai nước mát hồi nhẹ HP và Thể lực.',
        'icon_path': 'Assets/Sprites/Items/WaterBottle_Icon.png',
        'pixel_art': False,
        'border': (92, 192, 232, 255),
        'fallback': 'stam_potion',
    },
    # --- Dược phẩm / Đồ uống dịch vụ Thế giới thực (5) ---
    {
        'id': 'first_aid_kit',
        'name': 'Túi sơ cứu',
        'category': 'Dược phẩm / Đồ uống',
        'tag': 'Tiêu hao',
        'stats': '+60 HP',
        'price': '40,000đ',
        'source': 'Bác sĩ Minh (HospitalDoctorNPC25D)',
        'map': 'Bệnh viện',
        'desc': 'Dụng cụ y tế từ Bệnh viện. Dùng để hồi phục 60 HP tức thì.',
        'icon_path': None,
        'pixel_art': True,
        'border': (232, 102, 102, 255),
        'fallback': 'first_aid',
    },
    {
        'id': 'clinic_tonic',
        'name': 'Thuốc bổ phòng khám',
        'category': 'Dược phẩm / Đồ uống',
        'tag': 'Tiêu hao',
        'stats': '+35 HP • +25 TL',
        'price': '25,000đ',
        'source': 'Y tá Linh (HospitalDoctorNPC25D)',
        'map': 'Bệnh viện',
        'desc': 'Hồi phục 35 HP và 25 Thể lực.',
        'icon_path': None,
        'pixel_art': True,
        'border': (92, 212, 178, 255),
        'fallback': 'clinic_tonic',
    },
    {
        'id': 'garage_energy_pack',
        'name': 'Nước bổ gara',
        'category': 'Dược phẩm / Đồ uống',
        'tag': 'Tiêu hao',
        'stats': '+20 HP • +40 TL',
        'price': '30,000đ',
        'source': 'Vy phụ tùng (BikeMechanicNPC25D)',
        'map': 'Tiệm sửa xe',
        'desc': 'Nước giải khát & băng dán cá nhân của tiệm sửa xe. Hồi +20 HP và +40 Thể lực.',
        'icon_path': None,
        'pixel_art': True,
        'border': (76, 168, 232, 255),
        'fallback': 'energy_can',
    },
    {
        'id': 'neon_cocktail_instant',
        'name': 'Cocktail Neon',
        'category': 'Dược phẩm / Đồ uống',
        'tag': 'Tiêu hao',
        'stats': '+35 HP • +80 TL',
        'price': '60,000đ',
        'source': 'Bartender Luna (NightclubNPC25D)',
        'map': 'Quán Bar Vũ Trường',
        'desc': 'Đồ uống đặc trưng tại Quán Bar Vũ Trường. Hồi +35 HP và +80 Thể lực.',
        'icon_path': None,
        'pixel_art': True,
        'border': (218, 92, 238, 255),
        'fallback': 'cocktail',
    },
    {
        'id': 'vip_champagne',
        'name': 'Champagne VIP',
        'category': 'Dược phẩm / Đồ uống',
        'tag': 'Cao cấp',
        'stats': '+70 HP • +100 TL • +20 Đói',
        'price': '200,000đ',
        'source': 'Bartender Luna (NightclubNPC25D)',
        'map': 'Quán Bar Vũ Trường',
        'desc': 'Rượu thượng hạng khu VIP. Hồi +70 HP, +100 Thể lực và +20 Đói.',
        'icon_path': None,
        'pixel_art': True,
        'border': (238, 196, 86, 255),
        'fallback': 'champagne',
    },
    # --- Vật phẩm quan trọng / Nhiệm vụ (2) ---
    {
        'id': 'room_key',
        'name': 'Chìa khoá căn hộ',
        'category': 'Vật phẩm quan trọng',
        'tag': 'Khởi đầu',
        'stats': 'Mở cửa chính căn hộ',
        'price': 'Khởi đầu',
        'source': 'PlayerInventoryStatus25D',
        'map': 'Trong nhà (Căn hộ)',
        'desc': 'Chìa khoá mở cửa chính căn hộ ra hành lang chung cư.',
        'icon_path': None,
        'pixel_art': True,
        'border': (235, 192, 92, 255),
        'fallback': 'key',
    },
    {
        'id': 'yuna_warning_note',
        'name': 'Lời Nhắc Của Yuna',
        'category': 'Vật phẩm quan trọng',
        'tag': 'Phần thưởng Chương 1',
        'stats': 'Vật phẩm cốt truyện',
        'price': 'Nhiệm vụ MQ_CH1',
        'source': 'StoryQuestManager25D',
        'map': 'Thế giới thực',
        'desc': 'Mẩu ghi chú cẩn thận Yuna gửi trước lúc rời chung cư: luôn giữ vũ khí trong tay và cảnh giác trước mọi lời mời ở Fantasia.',
        'icon_path': None,
        'pixel_art': True,
        'border': (238, 206, 148, 255),
        'fallback': 'note',
    },
    # --- Nông sản & Hái lượm Vườn Cây (7) ---
    {
        'id': 'carrot',
        'name': 'Cà rốt',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Trồng trọt (20s)',
        'stats': '+10 HP, +20 Đói (tặng +12 ♥)',
        'price': 'Hạt 5G / Bán 12G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Cà rốt tươi giòn thu hoạch tại luống đất Vườn Cây. Có thể ăn, bán lấy Vàng (G) hoặc tặng bạn bè.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_carrot.png',
        'pixel_art': False,
        'border': (235, 138, 52, 255),
    },
    {
        'id': 'strawberry',
        'name': 'Dâu tây',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Trồng trọt (35s)',
        'stats': '+25 HP, +20 Đói (tặng +12 ♥)',
        'price': 'Hạt 10G / Bán 22G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Dâu tây đỏ mọng trồng trong Vườn Cây. Món quà rất được các NPC yêu thích.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_strawberry.png',
        'pixel_art': False,
        'border': (232, 74, 96, 255),
    },
    {
        'id': 'golden_wheat',
        'name': 'Lúa vàng',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Trồng trọt (45s)',
        'stats': '+30 Thể lực, +25 Đói (tặng +12 ♥)',
        'price': 'Hạt 12G / Bán 30G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Bó lúa vàng óng ả thu hoạch từ Vườn Cây, hồi thể lực tốt và bán được giá cao.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_golden_wheat.png',
        'pixel_art': False,
        'border': (238, 198, 72, 255),
    },
    {
        'id': 'crystal_herb',
        'name': 'Thảo dược Pha lê',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Trồng trọt (60s)',
        'stats': '+65 HP, +35 Thể lực (tặng +12 ♥)',
        'price': 'Hạt 20G / Bán 50G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Thảo dược phát sáng quý hiếm trồng tại Vườn Cây. Hồi mạnh HP và thể lực.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_crystal_herb.png',
        'pixel_art': False,
        'border': (92, 218, 224, 255),
    },
    {
        'id': 'red_berry',
        'name': 'Quả mọng đỏ',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Hái lượm (60s hồi)',
        'stats': '+18 HP, +12 Thể lực, +18 Đói',
        'price': 'Bán 14G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Quả mọng dại hái từ bụi cây trong Vườn Cây, mọc lại sau 60 giây.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_red_berry.png',
        'pixel_art': False,
        'border': (218, 62, 84, 255),
    },
    {
        'id': 'garden_apple',
        'name': 'Táo ngọt vườn',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Hái lượm (60s hồi)',
        'stats': '+28 HP, +10 Thể lực, +24 Đói',
        'price': 'Bán 18G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Táo đỏ chín mọng hái từ cây táo trong Vườn Cây, mọc lại sau 60 giây.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_garden_apple.png',
        'pixel_art': False,
        'border': (224, 78, 64, 255),
    },
    {
        'id': 'lotus_dew',
        'name': 'Hoa sen sương mai',
        'category': 'Nông sản Vườn Cây',
        'tag': 'Hái lượm hồ (60s hồi)',
        'stats': '+40 HP, +35 Thể lực (tặng +12 ♥)',
        'price': 'Bán 32G',
        'source': 'FantasiaGardenMap25D',
        'map': 'Vườn Cây (Nông trại)',
        'desc': 'Đóa sen tinh khiết hái bên hồ cá koi trong Vườn Cây, mọc lại sau 60 giây.',
        'icon_path': 'Assets/Resources/FantasiaGarden/icon_lotus_dew.png',
        'pixel_art': False,
        'border': (236, 134, 184, 255),
    },
]


def _draw_fallback_icon(kind, size=32):
    """Draws crisp pixel-style placeholder icons on a 32x32 RGBA grid."""
    im = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    ol = (22, 28, 40, 255)

    if kind == 'wrench':
        # Diagonal heavy steel wrench
        d.line([(9, 23), (21, 11)], fill=ol, width=8)
        d.line([(9, 23), (21, 11)], fill=(148, 162, 180, 255), width=5)
        d.line([(9, 22), (20, 11)], fill=(208, 220, 236, 255), width=2)
        d.ellipse([16, 4, 28, 16], fill=(148, 162, 180, 255), outline=ol, width=2)
        d.polygon([(22, 10), (29, 3), (29, 8), (24, 12)], fill=(0, 0, 0, 0))
        d.rectangle([22, 5, 28, 8], fill=(0, 0, 0, 0))
        d.ellipse([4, 19, 12, 27], fill=(130, 146, 164, 255), outline=ol, width=2)
        d.ellipse([6, 21, 10, 25], fill=(44, 52, 68, 255))
        d.rectangle([10, 17, 17, 20], fill=(214, 152, 58, 255))

    elif kind in ('exp_small', 'exp_medium', 'exp_ancient'):
        pal = {
            'exp_small': ((70, 162, 240, 255), (150, 218, 255, 255), (38, 104, 184, 255)),
            'exp_medium': ((158, 96, 238, 255), (214, 174, 255, 255), (102, 50, 176, 255)),
            'exp_ancient': ((240, 184, 62, 255), (255, 238, 158, 255), (188, 120, 28, 255)),
        }[kind]
        main_c, hi_c, sh_c = pal
        # Cork + neck
        d.rectangle([13, 3, 19, 6], fill=(176, 126, 76, 255), outline=ol, width=1)
        d.rectangle([12, 6, 20, 11], fill=(208, 224, 240, 255), outline=ol, width=1)
        # Flask body
        if kind == 'exp_ancient':
            d.polygon([(12, 11), (20, 11), (27, 20), (24, 28), (8, 28), (5, 20)], fill=main_c, outline=ol)
            d.polygon([(12, 12), (16, 12), (10, 20), (11, 26), (7, 20)], fill=hi_c)
            d.polygon([(20, 12), (25, 20), (22, 26), (17, 26)], fill=sh_c)
            # Crown star gleam
            d.point([(16, 17), (16, 18), (15, 19), (16, 19), (17, 19), (16, 20), (16, 21)], fill=(255, 255, 240, 255))
        else:
            r_x = 8 if kind == 'exp_small' else 10
            d.ellipse([16 - r_x, 11, 16 + r_x, 28], fill=main_c, outline=ol, width=2)
            d.arc([16 - r_x + 3, 14, 16 + r_x - 3, 25], 180, 260, fill=hi_c, width=2)
            d.point([(13, 18), (14, 18), (13, 19)], fill=(255, 255, 255, 255))
            d.rectangle([16 - r_x + 4, 22, 16 + r_x - 4, 24], fill=sh_c)
        # Sparkle
        d.line([(24, 7), (28, 7)], fill=(255, 244, 176, 255), width=1)
        d.line([(26, 5), (26, 9)], fill=(255, 244, 176, 255), width=1)

    elif kind == 'onigiri':
        d.polygon([(16, 5), (27, 25), (5, 25)], fill=(246, 244, 236, 255), outline=ol)
        d.polygon([(16, 6), (26, 24), (6, 24)], fill=(246, 244, 236, 255), outline=(210, 204, 190, 255))
        # Nori wrap
        d.rectangle([11, 18, 21, 25], fill=(38, 64, 48, 255), outline=ol, width=1)
        # Sesame dots
        for px, py in [(15, 11), (18, 13), (13, 14), (16, 15)]:
            d.point((px, py), fill=(68, 56, 40, 255))

    elif kind == 'xoi':
        # Banana leaf wrap
        d.ellipse([4, 12, 28, 27], fill=(64, 138, 70, 255), outline=ol, width=2)
        d.ellipse([7, 8, 25, 21], fill=(246, 228, 142, 255), outline=ol, width=2)
        d.ellipse([9, 10, 22, 17], fill=(255, 244, 190, 255))
        # Mung bean & fried shallot specks
        for px, py in [(12, 13), (16, 12), (19, 14), (14, 15), (17, 15)]:
            d.rectangle([px, py, px + 1, py + 1], fill=(168, 104, 42, 255))

    elif kind == 'basket':
        # Handle
        d.arc([7, 4, 25, 22], 180, 360, fill=(176, 122, 62, 255), width=3)
        # Goods peeking out
        d.ellipse([8, 10, 17, 19], fill=(224, 156, 72, 255), outline=ol, width=1)
        d.ellipse([16, 11, 24, 19], fill=(220, 74, 72, 255), outline=ol, width=1)
        d.rectangle([13, 9, 17, 15], fill=(92, 184, 96, 255), outline=ol, width=1)
        # Woven basket body
        d.polygon([(4, 16), (28, 16), (24, 27), (8, 27)], fill=(192, 134, 68, 255), outline=ol)
        for wy in (20, 23):
            d.line([(6, wy), (26, wy)], fill=(138, 92, 42, 255), width=1)
        for wx in (11, 16, 21):
            d.line([(wx, 17), (wx, 26)], fill=(138, 92, 42, 255), width=1)

    elif kind == 'first_aid':
        d.rectangle([12, 6, 20, 10], fill=(116, 124, 138, 255), outline=ol, width=1)
        d.rounded_rectangle([4, 9, 28, 26], radius=3, fill=(244, 246, 250, 255), outline=ol, width=2)
        d.rectangle([14, 12, 18, 23], fill=(222, 56, 58, 255))
        d.rectangle([10, 15, 22, 20], fill=(222, 56, 58, 255))

    elif kind == 'clinic_tonic':
        d.rectangle([12, 4, 20, 8], fill=(238, 242, 248, 255), outline=ol, width=1)
        d.rounded_rectangle([9, 8, 23, 27], radius=3, fill=(68, 198, 176, 255), outline=ol, width=2)
        d.rectangle([10, 14, 22, 21], fill=(242, 248, 252, 255))
        d.rectangle([15, 15, 17, 20], fill=(222, 72, 72, 255))
        d.rectangle([13, 17, 19, 18], fill=(222, 72, 72, 255))
        d.line([(11, 10), (11, 24)], fill=(168, 244, 232, 255), width=1)

    elif kind == 'energy_can':
        d.rounded_rectangle([9, 5, 23, 27], radius=2, fill=(48, 142, 226, 255), outline=ol, width=2)
        d.rectangle([10, 5, 22, 8], fill=(204, 214, 226, 255))
        d.rectangle([10, 24, 22, 26], fill=(180, 192, 208, 255))
        # Lightning bolt
        d.polygon([(17, 10), (12, 17), (16, 17), (14, 23), (20, 15), (16, 15)], fill=(250, 222, 78, 255))

    elif kind == 'cocktail':
        # Martini glass
        d.polygon([(6, 8), (26, 8), (16, 19)], fill=(226, 74, 232, 255), outline=ol)
        d.polygon([(8, 9), (24, 9), (16, 17)], fill=(86, 224, 248, 255))
        d.polygon([(11, 12), (21, 12), (16, 17)], fill=(238, 86, 230, 255))
        d.line([(16, 19), (16, 26)], fill=(224, 236, 248, 255), width=2)
        d.line([(10, 26), (22, 26)], fill=(224, 236, 248, 255), width=2)
        # Lime slice + straw
        d.line([(19, 13), (25, 4)], fill=(255, 240, 118, 255), width=2)
        d.ellipse([21, 5, 27, 11], fill=(116, 226, 98, 255), outline=ol, width=1)

    elif kind == 'champagne':
        # Gold foil neck & green/gold VIP bottle
        d.rectangle([13, 3, 19, 7], fill=(242, 198, 72, 255), outline=ol, width=1)
        d.rectangle([13, 7, 19, 12], fill=(240, 206, 92, 255), outline=ol, width=1)
        d.polygon([(13, 12), (19, 12), (22, 16), (22, 27), (10, 27), (10, 16)], fill=(48, 102, 58, 255), outline=ol)
        d.rectangle([11, 18, 21, 24], fill=(244, 202, 84, 255))
        d.line([(13, 21), (19, 21)], fill=(120, 76, 18, 255), width=1)
        d.line([(12, 16), (12, 25)], fill=(112, 178, 116, 255), width=1)

    elif kind == 'key':
        d.ellipse([5, 10, 16, 21], fill=(242, 196, 78, 255), outline=ol, width=2)
        d.ellipse([8, 13, 13, 18], fill=(44, 52, 68, 255))
        d.rectangle([15, 14, 27, 17], fill=(242, 196, 78, 255), outline=ol, width=1)
        d.rectangle([22, 17, 24, 22], fill=(224, 168, 52, 255), outline=ol, width=1)
        d.rectangle([25, 17, 27, 20], fill=(224, 168, 52, 255), outline=ol, width=1)

    elif kind == 'note':
        # Folded cream letter with red wax seal
        d.rounded_rectangle([5, 6, 27, 26], radius=2, fill=(244, 232, 204, 255), outline=ol, width=2)
        for ly in (11, 15, 19):
            d.line([(9, ly), (22, ly)], fill=(154, 128, 96, 255), width=1)
        d.ellipse([18, 18, 25, 25], fill=(214, 62, 72, 255), outline=ol, width=1)
        d.point((21, 21), fill=(252, 178, 182, 255))

    return im


def build_item_thumbnail(item, project_root, out_path, size=(76, 76)):
    """Renders a crisp centered square icon card for Excel embedding."""
    cw, ch = size
    card = Image.new('RGBA', (cw, ch), (255, 255, 255, 0))
    dr = ImageDraw.Draw(card)
    bcol = item.get('border', (92, 108, 138, 255))
    dr.rounded_rectangle([1, 1, cw - 2, ch - 2], radius=10, fill=(32, 39, 54, 255), outline=bcol, width=2)

    icon_rel = item.get('icon_path')
    im = None
    is_real = False
    if icon_rel:
        abs_p = os.path.join(project_root, icon_rel.replace('/', os.sep))
        if os.path.exists(abs_p):
            im = Image.open(abs_p).convert('RGBA')
            a = im.split()[3]
            bbox = a.getbbox()
            if bbox:
                l, t, r, b = bbox
                im = im.crop((max(0, l - 2), max(0, t - 2), min(im.width, r + 2), min(im.height, b + 2)))
            is_real = True

    if im is None:
        im = _draw_fallback_icon(item.get('fallback', 'basket'), size=32)

    pad = 10
    max_w, max_h = cw - pad * 2, ch - pad * 2
    scale = min(max_w / max(1, im.width), max_h / max(1, im.height))
    nw = max(1, int(round(im.width * scale)))
    nh = max(1, int(round(im.height * scale)))

    # Keep pixel-art crisp; smooth-resample illustrated assets
    resample = Image.NEAREST if (item.get('pixel_art') or not is_real) else Image.LANCZOS
    im_rs = im.resize((nw, nh), resample)
    card.alpha_composite(im_rs, ((cw - nw) // 2, (ch - nh) // 2))
    card.save(out_path)
    return out_path, is_real
