#!/usr/bin/env python3
"""
Draws a high-resolution (3040x2048) cartographic World Tree Map for Fantasia Chronicles
matching the navy/gold reference style and updated to ALL 55 live maps
(15 Real World + 40 Fantasia) and 56 routes from GameMiniMap25D.cs.
"""
import math
import os
import shutil
from PIL import Image, ImageDraw, ImageFont

ROOT = "/home/pc/My project"
OUT_MAIN = os.path.join(ROOT, "Ban_Do_Cay_The_Gioi_Fantasia_Chronicles.png")
OUT_ART = "/home/pc/.gemini/antigravity/brain/1d40625e-a635-4475-91bb-099c2e19022b/Ban_Do_Cay_The_Gioi_Fantasia_Chronicles.png"

FONT_BOLD = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
FONT_REG = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"

W, H = 3040, 2048


def load_font(path, size):
    return ImageFont.truetype(path, size)


def draw_rounded_rect(draw, box, radius, fill, outline=None, width=2):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def draw_compass_rose(draw, cx, cy, r):
    draw.ellipse([cx - r - 18, cy - r - 18, cx + r + 18, cy + r + 18], fill=(16, 22, 36, 235), outline=(218, 178, 86, 255), width=3)
    draw.ellipse([cx - r - 8, cy - r - 8, cx + r + 8, cy + r + 8], outline=(135, 112, 66, 200), width=2)
    draw.ellipse([cx - int(r * 0.52), cy - int(r * 0.52), cx + int(r * 0.52), cy + int(r * 0.52)], outline=(95, 108, 134, 150), width=1)

    diag_r = int(r * 0.72)
    inner_d = int(r * 0.16)
    for ang_deg in [45, 135, 225, 315]:
        a = math.radians(ang_deg)
        a_l = math.radians(ang_deg - 45)
        a_r = math.radians(ang_deg + 45)
        tip = (cx + math.cos(a) * diag_r, cy + math.sin(a) * diag_r)
        left = (cx + math.cos(a_l) * inner_d, cy + math.sin(a_l) * inner_d)
        right = (cx + math.cos(a_r) * inner_d, cy + math.sin(a_r) * inner_d)
        draw.polygon([(cx, cy), tip, left], fill=(120, 150, 195, 220), outline=(40, 52, 74, 255))
        draw.polygon([(cx, cy), tip, right], fill=(64, 86, 124, 220), outline=(40, 52, 74, 255))

    inner_c = int(r * 0.21)
    cardinals = [
        (-90, (248, 204, 88, 255), (186, 128, 42, 255)),
        (0,   (212, 224, 242, 255), (118, 138, 168, 255)),
        (90,  (212, 224, 242, 255), (118, 138, 168, 255)),
        (180, (212, 224, 242, 255), (118, 138, 168, 255)),
    ]
    for ang_deg, c_light, c_dark in cardinals:
        a = math.radians(ang_deg)
        a_l = math.radians(ang_deg - 45)
        a_r = math.radians(ang_deg + 45)
        tip = (cx + math.cos(a) * r, cy + math.sin(a) * r)
        left = (cx + math.cos(a_l) * inner_c, cy + math.sin(a_l) * inner_c)
        right = (cx + math.cos(a_r) * inner_c, cy + math.sin(a_r) * inner_c)
        draw.polygon([(cx, cy), tip, left], fill=c_light, outline=(22, 26, 36, 255))
        draw.polygon([(cx, cy), tip, right], fill=c_dark, outline=(22, 26, 36, 255))

    draw.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], fill=(252, 224, 126, 255), outline=(42, 30, 14, 255), width=2)

    f_card = load_font(FONT_BOLD, 22)
    f_sub = load_font(FONT_BOLD, 15)
    labels = [
        (cx, cy - r - 35, "BẮC", f_card, (255, 224, 118, 255)),
        (cx, cy + r + 35, "NAM", f_card, (226, 236, 250, 255)),
        (cx + r + 48, cy, "ĐÔNG", f_card, (226, 236, 250, 255)),
        (cx - r - 44, cy, "TÂY", f_card, (226, 236, 250, 255)),
        (cx + int(r * 0.88), cy - int(r * 0.88), "ĐB", f_sub, (158, 198, 240, 255)),
        (cx - int(r * 0.88), cy - int(r * 0.88), "TB", f_sub, (158, 198, 240, 255)),
        (cx + int(r * 0.88), cy + int(r * 0.88), "ĐN", f_sub, (158, 198, 240, 255)),
        (cx - int(r * 0.88), cy + int(r * 0.88), "TN", f_sub, (158, 198, 240, 255)),
    ]
    for lx, ly, txt, fnt, col in labels:
        bb = draw.textbbox((0, 0), txt, font=fnt)
        tw, th = bb[2] - bb[0], bb[3] - bb[1]
        draw.text((lx - tw / 2, ly - th / 2 - 2), txt, font=fnt, fill=col)


# Style palette: (fill, border, title_col, sub_col, badge_mode)
STYLES = {
    "real_outdoor":   ((30, 62, 102, 245),  (112, 186, 245, 255), (242, 248, 255, 255), (174, 214, 248, 255), None),
    "real_indoor":    ((36, 48, 76, 245),   (130, 158, 206, 255), (232, 240, 252, 255), (168, 186, 216, 255), None),
    "hub":            ((88, 62, 20, 250),   (255, 214, 92, 255),  (255, 244, 196, 255), (245, 206, 128, 255), "HUB"),
    "fan_green":      ((24, 72, 54, 245),   (92, 214, 148, 255),  (236, 255, 242, 255), (162, 228, 188, 255), None),
    "fan_ice":        ((32, 68, 96, 245),   (140, 222, 255, 255), (238, 250, 255, 255), (176, 226, 248, 255), None),
    "fan_east":       ((78, 42, 64, 245),   (244, 156, 192, 255), (255, 240, 246, 255), (238, 188, 208, 255), None),
    "fan_sand":       ((86, 62, 28, 245),   (242, 192, 92, 255),  (255, 245, 214, 255), (236, 202, 138, 255), None),
    "fan_dark":       ((52, 34, 62, 245),   (174, 132, 224, 255), (244, 234, 255, 255), (198, 174, 226, 255), None),
    "fan_locked":     ((74, 28, 44, 245),   (242, 108, 132, 255), (255, 232, 238, 255), (242, 168, 180, 255), "LOCK"),
    "fan_indoor":     ((46, 44, 60, 245),   (168, 164, 196, 255), (238, 238, 248, 255), (186, 184, 210, 255), None),
    "fan_prison":     ((38, 42, 58, 245),   (132, 152, 196, 255), (228, 236, 252, 255), (168, 184, 216, 255), None),
    "fan_new":        ((92, 52, 16, 255),   (255, 218, 72, 255),  (255, 248, 204, 255), (255, 214, 118, 255), "NEW"),
    "fan_new_locked": ((88, 36, 32, 255),   (255, 214, 72, 255),  (255, 246, 206, 255), (255, 210, 146, 255), "NEW_LOCK"),
    "fan_tp":         ((28, 56, 86, 245),   (92, 226, 246, 255),  (226, 252, 255, 255), (150, 224, 238, 255), "TP"),
}

NODES = {
    # ===================== THẾ GIỚI THỰC (15 bản đồ, x: 42..722) =====================
    "Rooftop":          (182,  260, 208, 72, "Tầng thượng",            "16×10 • Sân thượng",              "real_outdoor"),
    "Hallway":          (182,  405, 208, 72, "Hành lang",              "20×6 • Căn hộ",                   "real_indoor"),
    "MainHouse":        (182,  550, 208, 72, "Trong nhà",              "16×10 • Nhà chính",               "real_indoor"),
    "BikeShop":         (492,  405, 208, 72, "Tiệm sửa xe",            "20×13 • Nội thất",                "real_indoor"),
    "Street":           (492,  550, 228, 82, "Sảnh & Đường phố",       "30×14 • Trục chính",              "real_outdoor"),
    "Neighborhood":     (224,  765, 218, 74, "Khu phố (Tây)",          "30×15 • Phố Tây",                 "real_outdoor"),
    "Grocery":          (138,  935, 170, 68, "Tiệm tạp hoá",           "14×10 • Nội thất",                "real_indoor"),
    "GoldShop":         (330,  935, 170, 68, "Tiệm Vàng",              "14×10 • Đổi vàng G",              "real_indoor"),
    "GymStreet":        (492, 1110, 228, 76, "Phố Phòng Gym",          "30×14 • Hướng Đông",              "real_outdoor"),
    "GymInterior":      (188, 1110, 196, 68, "Phòng Gym",              "22×14 • Nội thất",                "real_indoor"),
    "Hospital":         (188, 1250, 196, 68, "Bệnh viện",              "22×14 • Nội thất",                "real_indoor"),
    "Park":             (492, 1300, 228, 76, "Công viên",              "34×34 • Đã mở rộng",              "real_outdoor"),
    "EastStreet":       (492, 1495, 228, 76, "Phố Đông",               "30×14 • Cuối phố Đông",           "real_outdoor"),
    "Company":          (204, 1665, 206, 68, "Công ty",                "24×15 • Văn phòng",               "real_indoor"),
    "Nightclub":        (492, 1665, 228, 70, "Bar Vũ Trường",          "32×22 • Đèn Neon",                "real_indoor"),

    # ===================== THẾ GIỚI FANTASIA (40 bản đồ, x: 786..2998) =====================
    # --- Trung tâm (Hub) ---
    "Forest":           (1715,  860, 272, 92, "Rừng Khởi Đầu",          "96×72 • TRUNG TÂM FANTASIA",      "hub"),
    "FanHouse":         (1390,  955, 194, 68, "Nhà gỗ",                 "22×16 • Nội thất làng",           "fan_indoor"),

    # --- Nhánh TÂY BẮC (↖): Băng Giá -> Bê Tông / Bãi Biển -> Trung Nguyên ---
    "BrutalCity":       (1035,  285, 224, 72, "TP Bê Tông",             "72×72 • Bắc TP Băng Giá",         "fan_dark"),
    "IceCity":          (1035,  450, 224, 72, "TP Băng Giá",            "72×72 • Tây Bắc Rừng Băng",       "fan_ice"),
    "Beach":            (1360,  365, 248, 72, "Bãi Biển Thiên Đường",   "76×76 • Đông TP Băng Giá",        "fan_ice"),
    "IceForest":        (1320,  615, 224, 72, "Rừng Băng Giá",          "76×76 • Tây Bắc Rừng",            "fan_ice"),
    "China":            (1640,  575, 248, 72, "Trung Nguyên Cổ Đại",    "80×80 • Đông Nam Bãi Biển",       "fan_east"),

    # --- Nhánh BẮC / ĐÔNG BẮC (↗): Đền Miko (+Chính Điện), Nhật Bản (+Thành), Làng Ninja (+Thành) ---
    "MikoHall":         (1775,  265, 234, 70, "Chính Điện Miko",        "32×22 • 5 gian • Honden",         "fan_new"),
    "MikoShrine":       (1775,  410, 218, 68, "Đền Thờ Miko",           "52×52 • Tây Bắc Nhật Bản",        "fan_east"),
    "JapanCastle":      (2100,  265, 254, 70, "Thành Hoa Anh Đào",      "32×22 • 5 phòng • Tướng Quân",    "fan_new"),
    "Japan":            (2100,  465, 236, 72, "Xứ Hoa Anh Đào",         "56×56 • Đông Bắc Rừng",           "fan_east"),
    "NinjaCastle":      (2425,  265, 238, 70, "Thành Ninja",            "32×22 • 5 phòng • Phủ Ảnh",       "fan_new"),
    "NinjaVillage":     (2425,  465, 224, 70, "Làng Ninja",             "84×84 • Đông Bắc Nhật Bản",       "fan_locked"),

    # --- Nhánh ĐÔNG BẮC & ĐÔNG (↗ / →): Hang Elf (+Tầng 2), Quỷ Giới, Hang Rồng ---
    "ElfCave":          (2220,  635, 222, 70, "Hang Làng Elf",          "64×64 • Đông Bắc Rừng",           "fan_locked"),
    "CaveFloor2":       (2535,  635, 248, 72, "Hang Elf Tầng 2",        "48×48 • Nguyệt Tinh • Tầng 2",    "fan_new_locked"),
    "DemonRealm":       (2420,  770, 218, 68, "Quỷ Giới",               "64×64 • Cổng Đông Bắc",           "fan_locked"),
    "DragonCave":       (2285,  910, 226, 70, "Hang Rồng",              "56×56 • Cực Đông Rừng",           "fan_dark"),

    # --- Nhánh TÂY (←): Lãnh địa Người Xương -> Bên trong Lâu Đài Xương ---
    "SkeletonRealm":    (1025,  860, 258, 76, "Lãnh địa Người Xương",   "88×88 • Cực Tây Rừng",            "fan_dark"),
    "SkeletonCastle":   (1025, 1035, 282, 76, "Bên trong Lâu Đài Xương","32×22 • 5 phòng • Vua Xương",     "fan_dark"),

    # --- Nhánh TÂY NAM (↙): Vạn Xuân Thành ---
    "VanXuan":          (1380, 1125, 240, 74, "Vạn Xuân Thành",         "108×108 • Tây Nam Rừng",          "fan_east"),

    # --- Nhánh ĐÔNG NAM (↘): Kinh Thành -> Lâu Đài / Nhà Tù (B1..B5) / Đại Đồng Bằng / Đấu Trường ---
    "City":             (1895, 1125, 248, 78, "Kinh thành Fantasia",    "52×52 • Đông Nam Rừng",           "fan_sand"),
    "Prison":           (2260, 1065, 228, 68, "Nhà tù Kinh thành",      "20×14 • Đông Bắc Kinh thành",     "fan_prison"),
    "Castle":           (1825, 1295, 224, 70, "Lâu đài Hoàng gia",      "32×22 • 5 phòng",                 "fan_indoor"),

    # --- Nhánh TÂY NAM từ Kinh Thành / Vạn Xuân: Đại Đồng Bằng -> Làng Nhân Mã / Amazon ---
    "GrandPlains":      (1380, 1345, 244, 76, "Đại Đồng Bằng",          "128×128 • Tây Nam Kinh thành",    "fan_green"),
    "CentaurVillage":   (1040, 1495, 236, 74, "Làng Nhân Mã",           "64×64 • Tây Nam Đồng Bằng",       "fan_green"),

    # --- Nhánh ĐÔNG NAM từ Kinh Thành: Đấu Trường -> Điện/Hầm, Amazon (+KTT, Minotaur), Sa Mạc (+KTT) ---
    "Arena":            (2150, 1345, 254, 78, "Đấu trường Hoàng gia",   "54×54 • Đông Nam Kinh thành",     "fan_sand"),
    "ArenaKeep":        (2465, 1245, 234, 70, "Đại điện Đấu trường",    "32×22 • 5 phòng",                 "fan_indoor"),
    "ArenaBasement":    (2805, 1245, 232, 70, "Hầm Đấu trường",         "22×16 • Tầng hầm Đấu trường",     "fan_indoor"),

    "Amazon":           (1830, 1525, 242, 76, "Rừng Rậm Amazon",        "108×108 • Tây Nam Đấu trường",    "fan_green"),
    "MinotaurCave":     (1470, 1585, 224, 70, "Hang Minotaur",          "56×56 • Tây Nam Amazon",          "fan_dark"),
    "AmazonPyramid":    (1830, 1662, 258, 74, "Kim Tự Tháp Amazon",     "26×18 • Bẫy & Đền Mặt Trời",      "fan_new"),

    "Desert":           (2350, 1525, 238, 76, "Sa Mạc Hoàng Kim",       "84×84 • Đông Nam Đấu trường",     "fan_sand"),
    "PyramidInterior":  (2745, 1525, 266, 76, "Bên trong Kim Tự Tháp",  "22×16 • Lăng Mộ Pharaoh",         "fan_sand"),

    # --- 5 Tầng Hầm Ngầm Nhà Tù Kinh Thành (B1 -> B5) ---
    "PrisonB1":         (1115, 1830, 186, 64, "Hầm tù B1",              "20×14 • Giam thường",             "fan_prison"),
    "PrisonB2":         (1415, 1830, 186, 64, "Hầm tù B2",              "20×14 • Thẩm vấn",                "fan_prison"),
    "PrisonB3":         (1715, 1830, 186, 64, "Hầm tù B3",              "22×16 • Cấm kỵ",                  "fan_prison"),
    "PrisonB4":         (2015, 1830, 186, 64, "Hầm tù B4",              "22×16 • Biệt giam cổ",            "fan_prison"),
    "PrisonB5":         (2315, 1830, 200, 64, "Hầm tù B5",              "24×16 • Ngục tối tối cao",        "fan_prison"),

    # --- Khu vực chỉ đến bằng Trụ Dịch Chuyển [TP] ---
    "ReserveVault":     (2835,  560, 224, 74, "Điện Lưu Trữ",           "88×88 • Kho NPC dự bị",           "fan_tp"),
    "Garden":           (2835,  995, 224, 74, "Vườn Cây",               "36×36 • Nông trại trồng cây",     "fan_tp"),
}

# Edges: (src, dst, label, kind)
# 55 drawn edges + Prison -> PrisonB1 stair badge = ALL 56 routes from GameMiniMap25D.WorldEdges
EDGES = [
    # Real World (14)
    ("Rooftop", "Hallway", "Cầu thang", "indoor"),
    ("Hallway", "MainHouse", "Cửa nhà", "indoor"),
    ("Hallway", "Street", "Thang máy", "indoor"),
    ("Street", "BikeShop", "Cửa", "indoor"),
    ("Street", "Neighborhood", "TÂY ←", "street"),
    ("Neighborhood", "Grocery", "Cửa", "indoor"),
    ("Neighborhood", "GoldShop", "Cửa", "indoor"),
    ("Street", "GymStreet", "ĐÔNG →", "street"),
    ("GymStreet", "GymInterior", "Cửa", "indoor"),
    ("GymStreet", "Hospital", "Cửa", "indoor"),
    ("GymStreet", "Park", "ĐÔNG →", "street"),
    ("Park", "EastStreet", "ĐÔNG →", "street"),
    ("EastStreet", "Company", "Cửa", "indoor"),
    ("EastStreet", "Nightclub", "Cửa", "indoor"),

    # Cross-world portal (1)
    ("Street", "Forest", "TRỤ DỊCH CHUYỂN FANTASIA", "portal"),

    # Fantasia from Forest Hub & NW/N/NE (20)
    ("Forest", "FanHouse", "Nội thất", "indoor"),
    ("Forest", "IceForest", "TB ↖", "gate"),
    ("IceForest", "IceCity", "TB ↖", "gate"),
    ("IceForest", "China", "ĐB ↗", "gate_extra"),
    ("IceCity", "BrutalCity", "BẮC ↑", "gate"),
    ("IceCity", "Beach", "ĐÔNG →", "gate"),
    ("Beach", "China", "ĐN ↘", "gate"),

    ("Forest", "Japan", "ĐB ↗", "gate"),
    ("Japan", "JapanCastle", "Cổng Thành ★", "new"),
    ("Japan", "MikoShrine", "TB ↖", "gate"),
    ("MikoShrine", "MikoHall", "Chính Điện ★", "new"),
    ("MikoShrine", "China", "NAM ↓", "gate_extra"),
    ("Japan", "NinjaVillage", "ĐB ↗", "gate"),
    ("NinjaVillage", "NinjaCastle", "Cổng Phủ ★", "new"),

    ("Forest", "ElfCave", "ĐB ↗", "gate"),
    ("ElfCave", "CaveFloor2", "Xuống T2 ★", "new"),
    ("Forest", "DemonRealm", "ĐB ↗", "gate"),
    ("Forest", "DragonCave", "ĐÔNG →", "gate"),

    # West & SW (3)
    ("Forest", "SkeletonRealm", "TÂY ←", "gate"),
    ("SkeletonRealm", "SkeletonCastle", "Cổng Lâu Đài", "indoor"),
    ("Forest", "VanXuan", "TN ↙", "gate"),

    # South & SE (13)
    ("VanXuan", "GrandPlains", "ĐÔNG →", "gate_extra"),
    ("Forest", "City", "ĐN ↘", "gate"),
    ("City", "Castle", "Nội thất", "indoor"),
    ("City", "Prison", "Nội thất", "indoor"),
    ("City", "GrandPlains", "TN ↙", "gate"),
    ("GrandPlains", "CentaurVillage", "TN ↙", "gate"),
    ("GrandPlains", "Amazon", "ĐÔNG →", "gate_extra"),

    ("City", "Arena", "ĐN ↘", "gate"),
    ("Arena", "ArenaKeep", "Nội thất", "indoor"),
    ("ArenaKeep", "ArenaBasement", "Tầng hầm", "indoor"),
    ("Arena", "Amazon", "TN ↙", "gate"),
    ("Amazon", "MinotaurCave", "TN ↙", "gate"),
    ("Amazon", "AmazonPyramid", "Cửa Đền ★", "new"),
    ("Arena", "Desert", "ĐN ↘", "gate"),
    ("Desert", "PyramidInterior", "Cửa Kim Tự Tháp", "indoor"),

    # Prison Basement chain (4)
    ("PrisonB1", "PrisonB2", "Xuống ↓", "prison_chain"),
    ("PrisonB2", "PrisonB3", "Xuống ↓", "prison_chain"),
    ("PrisonB3", "PrisonB4", "Xuống ↓", "prison_chain"),
    ("PrisonB4", "PrisonB5", "Xuống ↓", "prison_chain"),
]


def rect_edge_point(cx, cy, w, h, tx, ty):
    dx, dy = tx - cx, ty - cy
    if abs(dx) < 1e-6 and abs(dy) < 1e-6:
        return cx, cy
    hw, hh = w / 2.0 + 3, h / 2.0 + 3
    sx = hw / abs(dx) if abs(dx) > 1e-6 else 1e9
    sy = hh / abs(dy) if abs(dy) > 1e-6 else 1e9
    t = min(sx, sy)
    return cx + dx * t, cy + dy * t


def draw_arrow_head(draw, x1, y1, x2, y2, col, size=12):
    ang = math.atan2(y2 - y1, x2 - x1)
    p1 = (x2, y2)
    p2 = (x2 - size * math.cos(ang - 0.42), y2 - size * math.sin(ang - 0.42))
    p3 = (x2 - size * math.cos(ang + 0.42), y2 - size * math.sin(ang + 0.42))
    draw.polygon([p1, p2, p3], fill=col)


def draw_dashed_line(draw, p1, p2, col, width=3, dash=12, gap=8):
    x1, y1 = p1
    x2, y2 = p2
    dist = math.hypot(x2 - x1, y2 - y1)
    if dist < 1:
        return
    ux, uy = (x2 - x1) / dist, (y2 - y1) / dist
    pos = 0.0
    while pos < dist:
        e = min(dist, pos + dash)
        draw.line([(x1 + ux * pos, y1 + uy * pos), (x1 + ux * e, y1 + uy * e)], fill=col, width=width)
        pos += dash + gap


def draw_label_pill(draw, mx, my, text, font, bg, border, fg):
    bb = draw.textbbox((0, 0), text, font=font)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    pad_x, pad_y = 8, 4
    box = [mx - tw / 2 - pad_x, my - th / 2 - pad_y, mx + tw / 2 + pad_x, my + th / 2 + pad_y]
    draw.rounded_rectangle(box, radius=8, fill=bg, outline=border, width=1)
    draw.text((mx - tw / 2 - bb[0], my - th / 2 - bb[1]), text, font=font, fill=fg)


def draw_centered_text(draw, cx, y, text, font, fill):
    bb = draw.textbbox((0, 0), text, font=font)
    tw = bb[2] - bb[0]
    draw.text((cx - tw / 2 - bb[0], y), text, font=font, fill=fill)


def build():
    real_count = sum(1 for v in NODES.values() if v[6].startswith("real_"))
    fan_count = len(NODES) - real_count
    new_count = sum(1 for v in NODES.values() if v[6] in ("fan_new", "fan_new_locked"))
    assert len(NODES) == 55, f"Expected 55 nodes, got {len(NODES)}"
    assert real_count == 15 and fan_count == 40, f"Expected 15/40, got {real_count}/{fan_count}"
    assert new_count == 5, f"Expected 5 new nodes, got {new_count}"
    assert len(EDGES) == 55, f"Expected 55 drawn edges (+1 Prison->B1 badge = 56), got {len(EDGES)}"

    img = Image.new("RGBA", (W, H), (12, 16, 26, 255))
    draw = ImageDraw.Draw(img, "RGBA")

    # Atmospheric vertical gradient
    for y in range(0, H, 4):
        t = y / H
        r = int(12 + 8 * math.sin(t * math.pi))
        g = int(17 + 9 * math.sin(t * math.pi))
        b = int(28 + 14 * math.sin(t * math.pi))
        draw.rectangle([0, y, W, y + 4], fill=(r, g, b, 255))

    # Subtle cartographic grid
    for gx in range(80, W, 120):
        draw.line([(gx, 118), (gx, H - 122)], fill=(30, 40, 60, 70), width=1)
    for gy in range(160, H - 120, 120):
        draw.line([(36, gy), (W - 36, gy)], fill=(30, 40, 60, 70), width=1)

    # Outer ornate double border
    draw.rounded_rectangle([18, 18, W - 18, H - 18], radius=22, outline=(198, 160, 78, 220), width=3)
    draw.rounded_rectangle([26, 26, W - 26, H - 26], radius=18, outline=(92, 112, 148, 140), width=1)

    # Header banner
    draw_rounded_rect(draw, [40, 36, W - 40, 118], 14, (20, 28, 46, 245), (218, 178, 86, 230), 2)
    f_title = load_font(FONT_BOLD, 34)
    f_sub = load_font(FONT_REG, 19)
    title = "BẢN ĐỒ CÂY THẾ GIỚI — FANTASIA CHRONICLES (55 BẢN ĐỒ)"
    sub = "15 bản đồ Thế Giới Thực  •  40 bản đồ Thế Giới Fantasia  •  56 kết nối & Hướng Đông / Tây / Nam / Bắc theo tọa độ cổng thực tế"
    draw_centered_text(draw, W / 2, 43, title, f_title, (255, 226, 134, 255))
    draw_centered_text(draw, W / 2, 85, sub, f_sub, (186, 210, 240, 255))

    # Left panel: Real World
    draw_rounded_rect(draw, [42, 136, 722, 1908], 18, (18, 26, 44, 190), (88, 142, 206, 210), 2)
    f_sec = load_font(FONT_BOLD, 21)
    draw_rounded_rect(draw, [62, 150, 702, 196], 10, (28, 52, 86, 235), (112, 186, 245, 220), 2)
    draw.text((80, 158), "THẾ GIỚI THỰC (15 BẢN ĐỒ)", font=f_sec, fill=(235, 246, 255, 255))
    f_hint = load_font(FONT_BOLD, 14)
    h_txt = "TÂY ◄──► ĐÔNG"
    hbb = draw.textbbox((0, 0), h_txt, font=f_hint)
    draw.text((684 - (hbb[2] - hbb[0]), 164), h_txt, font=f_hint, fill=(166, 216, 255, 255))

    # Right panel: Fantasia
    draw_rounded_rect(draw, [786, 136, 2998, 1908], 18, (18, 22, 38, 190), (206, 164, 78, 210), 2)
    draw_rounded_rect(draw, [806, 150, 1748, 196], 10, (76, 54, 22, 235), (242, 198, 92, 220), 2)
    draw.text((828, 160), "THẾ GIỚI FANTASIA (40 BẢN ĐỒ — TỎA TỪ RỪNG KHỞI ĐẦU)", font=f_sec, fill=(255, 238, 186, 255))

    # Directional crosshair & rings centered on Rừng Khởi Đầu
    hx, hy = NODES["Forest"][0], NODES["Forest"][1]
    draw.line([(816, hy), (2968, hy)], fill=(214, 178, 92, 46), width=2)
    draw.line([(hx, 206), (hx, 1732)], fill=(214, 178, 92, 46), width=2)
    draw.ellipse([hx - 390, hy - 270, hx + 390, hy + 270], outline=(214, 178, 92, 42), width=2)
    draw.ellipse([hx - 790, hy - 540, hx + 790, hy + 540], outline=(140, 164, 206, 32), width=2)

    # Edge directional markers around Fantasia panel
    f_dir = load_font(FONT_BOLD, 17)
    edge_dirs = [
        (878,  216, "↖ TÂY BẮC"),
        (1610, 216, "↑ BẮC"),
        (2628, 216, "↗ ĐÔNG BẮC"),
        (854,  860, "← TÂY"),
        (2918, 860, "ĐÔNG →"),
        (878, 1712, "↙ TÂY NAM"),
        (1715, 1726, "↓ NAM"),
        (2896, 1712, "ĐÔNG NAM ↘"),
    ]
    for dx, dy, txt in edge_dirs:
        bb = draw.textbbox((0, 0), txt, font=f_dir)
        tw, th = bb[2] - bb[0], bb[3] - bb[1]
        draw.text((dx - tw / 2, dy - th / 2), txt, font=f_dir, fill=(235, 198, 108, 175))

    # Sub-box for Prison Basement B1..B5
    draw_rounded_rect(draw, [940, 1762, 2495, 1888], 14, (24, 30, 48, 215), (118, 146, 202, 200), 2)
    f_tiny_b = load_font(FONT_BOLD, 15)
    draw.text((962, 1770), "5 TẦNG HẦM NGẦM NHÀ TÙ KINH THÀNH (Đi xuống từ Nhà tù Kinh thành):", font=f_tiny_b, fill=(168, 196, 245, 255))

    # Sub-boxes for Teleport-Only Realms
    draw_rounded_rect(draw, [2698, 488, 2972, 622], 14, (20, 42, 66, 175), (92, 226, 246, 195), 2)
    draw.text((2724, 496), "CHỈ ĐẾN BẰNG TRỤ [TP]", font=f_tiny_b, fill=(138, 236, 252, 255))
    draw_rounded_rect(draw, [2698, 923, 2972, 1057], 14, (20, 42, 66, 175), (92, 226, 246, 195), 2)
    draw.text((2724, 931), "CHỈ ĐẾN BẰNG TRỤ [TP]", font=f_tiny_b, fill=(138, 236, 252, 255))

    # Compass Rose (Top-right corner of Fantasia panel)
    draw_compass_rose(draw, 2832, 292, 82)

    # Draw all edges underneath nodes; collect pills to render on top
    f_edge = load_font(FONT_BOLD, 13)
    f_edge_in = load_font(FONT_REG, 12)
    f_edge_pt = load_font(FONT_BOLD, 15)
    edge_labels = []

    for src, dst, label, kind in EDGES:
        sx, sy, sw, sh = NODES[src][:4]
        tx, ty, tw, th = NODES[dst][:4]

        if kind == "portal":
            # Clean bridge from Street right edge through gap into Forest top-left side
            pts = [
                (sx + sw / 2 + 4, sy + 12),
                (754, sy + 12),
                (754, 728),
                (1560, 728),
                (tx - 64, ty - sh / 2 - 4),
            ]
            for i in range(len(pts) - 1):
                draw.line([pts[i], pts[i + 1]], fill=(68, 216, 255, 85), width=11)
                draw.line([pts[i], pts[i + 1]], fill=(122, 236, 255, 245), width=4)
            draw_arrow_head(draw, pts[-2][0], pts[-2][1], pts[-1][0], pts[-1][1], (156, 244, 255, 255), 14)
            edge_labels.append((965, 728, "★ TRỤ DỊCH CHUYỂN LIÊN THẾ GIỚI", "portal"))
            continue

        x1, y1 = rect_edge_point(sx, sy, sw, sh, tx, ty)
        x2, y2 = rect_edge_point(tx, ty, tw, th, sx, sy)

        if kind == "new":
            col = (255, 214, 72, 255)
            draw.line([(x1, y1), (x2, y2)], fill=(255, 198, 48, 95), width=10)
            draw.line([(x1, y1), (x2, y2)], fill=col, width=4)
            draw_arrow_head(draw, x1, y1, x2, y2, col, 13)
        elif kind == "street":
            col = (118, 196, 255, 245)
            draw.line([(x1, y1), (x2, y2)], fill=col, width=4)
            draw_arrow_head(draw, x1, y1, x2, y2, col, 11)
        elif kind == "indoor":
            col = (158, 174, 206, 215)
            draw_dashed_line(draw, (x1, y1), (x2, y2), col, width=3, dash=10, gap=7)
            draw_arrow_head(draw, x1, y1, x2, y2, col, 10)
        elif kind == "prison_chain":
            col = (138, 170, 236, 235)
            draw.line([(x1, y1), (x2, y2)], fill=col, width=3)
            draw_arrow_head(draw, x1, y1, x2, y2, col, 11)
        elif kind == "gate_extra":
            col = (128, 224, 196, 235)
            draw_dashed_line(draw, (x1, y1), (x2, y2), col, width=3, dash=11, gap=7)
            draw_arrow_head(draw, x1, y1, x2, y2, col, 11)
        else:
            col = (234, 196, 104, 235)
            draw.line([(x1, y1), (x2, y2)], fill=col, width=3)
            draw_arrow_head(draw, x1, y1, x2, y2, col, 11)

        if label:
            mx, my = (x1 + x2) / 2, (y1 + y2) / 2
            # Careful label nudging to guarantee zero overlap with lines, nodes, or sibling pills
            if (src, dst) == ("Street", "Neighborhood"):
                mx, my = mx - 10, my - 6
            elif (src, dst) == ("Street", "GymStreet"):
                mx, my = mx + 44, my + 8
            elif (src, dst) == ("Forest", "IceForest"):
                mx, my = mx - 8, my - 10
            elif (src, dst) == ("Forest", "Japan"):
                mx, my = mx + 22, my - 18
            elif (src, dst) == ("Forest", "ElfCave"):
                mx, my = mx + 22, my - 12
            elif (src, dst) == ("Forest", "DemonRealm"):
                mx, my = mx + 52, my - 12
            elif (src, dst) == ("Forest", "DragonCave"):
                mx, my = mx + 24, my + 6
            elif (src, dst) == ("Forest", "City"):
                mx, my = mx + 18, my + 6
            elif (src, dst) == ("Forest", "VanXuan"):
                mx, my = mx - 12, my + 8
            elif (src, dst) == ("IceForest", "China"):
                mx, my = mx, my - 2
            elif (src, dst) == ("MikoShrine", "China"):
                mx, my = mx - 4, my + 4
            elif (src, dst) == ("Japan", "MikoShrine"):
                mx, my = mx + 2, my + 12
            elif (src, dst) == ("Japan", "NinjaVillage"):
                mx, my = mx, my - 22
            elif (src, dst) == ("Japan", "JapanCastle"):
                mx, my = mx, my - 12
            elif (src, dst) == ("MikoShrine", "MikoHall"):
                mx, my = mx, my - 8
            elif (src, dst) == ("NinjaVillage", "NinjaCastle"):
                mx, my = mx, my - 12
            elif (src, dst) == ("ElfCave", "CaveFloor2"):
                mx, my = mx, my - 24
            elif (src, dst) == ("City", "Prison"):
                mx, my = mx + 6, my - 12
            elif (src, dst) == ("City", "GrandPlains"):
                mx, my = mx - 38, my + 2
            elif (src, dst) == ("VanXuan", "GrandPlains"):
                mx, my = mx, my - 2
            elif (src, dst) == ("GrandPlains", "Amazon"):
                mx, my = mx - 12, my + 2
            elif (src, dst) == ("ArenaKeep", "ArenaBasement"):
                mx, my = (x1 + x2) / 2, y1 - 24
            elif (src, dst) == ("Desert", "PyramidInterior"):
                mx, my = (x1 + x2) / 2, y1 - 26
            elif (src, dst) == ("SkeletonRealm", "SkeletonCastle"):
                mx, my = x1, (y1 + y2) / 2
            elif (src, dst) == ("Amazon", "AmazonPyramid"):
                mx, my = x1, (y1 + y2) / 2
            edge_labels.append((mx, my, label, kind))

    # Draw all 55 nodes
    f_node_t = load_font(FONT_BOLD, 17)
    f_node_s = load_font(FONT_REG, 12)
    f_hub_t = load_font(FONT_BOLD, 21)
    f_badge = load_font(FONT_BOLD, 11)

    for nid, (cx, cy, nw, nh, title, subtitle, skey) in NODES.items():
        fill, border, tcol, scol, badge_mode = STYLES[skey]
        x0, y0, x1, y1 = cx - nw / 2, cy - nh / 2, cx + nw / 2, cy + nh / 2

        if skey in ("hub", "fan_new", "fan_new_locked"):
            draw_rounded_rect(draw, [x0 - 6, y0 - 6, x1 + 6, y1 + 6], 16, (255, 208, 72, 54), (255, 222, 92, 125), 2)

        draw_rounded_rect(draw, [x0 + 4, y0 + 5, x1 + 4, y1 + 5], 12, (4, 6, 12, 170))
        bw = 3 if skey in ("hub", "fan_new", "fan_new_locked") else 2
        draw_rounded_rect(draw, [x0, y0, x1, y1], 12, fill, border, bw)
        draw.rounded_rectangle([x0 + 2, y0 + 2, x1 - 2, y0 + 7], radius=3, fill=border)

        ft = f_hub_t if skey == "hub" else f_node_t
        draw_centered_text(draw, cx, y0 + (17 if skey == "hub" else 13), title, ft, tcol)
        draw_centered_text(draw, cx, y1 - 24, subtitle, f_node_s, scol)

        # Badges
        badges = []
        if badge_mode == "NEW":
            badges.append(((255, 204, 48, 255), (36, 20, 4, 255), "★ MỚI"))
        elif badge_mode == "LOCK":
            badges.append(((218, 66, 94, 255), (255, 245, 248, 255), "[KHÓA]"))
        elif badge_mode == "NEW_LOCK":
            badges.append(((255, 204, 48, 255), (36, 20, 4, 255), "★ MỚI"))
            badges.append(((218, 66, 94, 255), (255, 245, 248, 255), "[KHÓA]"))
        elif badge_mode == "TP":
            badges.append(((42, 194, 224, 255), (10, 24, 34, 255), "TP"))
        elif badge_mode == "HUB":
            badges.append(((255, 214, 82, 255), (38, 22, 6, 255), "★ TRUNG TÂM"))

        bx_right = x1 - 6
        for bg_b, fg_b, txt_b in badges:
            bbb = draw.textbbox((0, 0), txt_b, font=f_badge)
            bw_t, bh_t = bbb[2] - bbb[0], bbb[3] - bbb[1]
            bx0 = bx_right - bw_t - 14
            by0 = y0 - 12
            by1 = by0 + bh_t + 9
            draw_rounded_rect(draw, [bx0, by0, bx_right, by1], 7, bg_b, (24, 18, 12, 240), 1)
            draw.text((bx0 + 7 - bbb[0], by0 + 4 - bbb[1]), txt_b, font=f_badge, fill=fg_b)
            bx_right = bx0 - 5

    # Clean Prison -> B1..B5 indicator pill underneath Prison card
    px, py = NODES["Prison"][0], NODES["Prison"][1]
    draw_label_pill(
        draw, px, py + 52,
        "↓ Cầu thang xuống Hầm tù B1..B5",
        load_font(FONT_BOLD, 11),
        (28, 36, 58, 245), (132, 166, 228, 230), (190, 214, 255, 255),
    )

    # Render edge pills on top
    for mx, my, label, kind in edge_labels:
        if kind == "portal":
            draw_label_pill(draw, mx, my, label, f_edge_pt, (18, 52, 74, 250), (112, 232, 255, 255), (210, 250, 255, 255))
        elif kind == "new":
            draw_label_pill(draw, mx, my, label, f_edge, (76, 48, 12, 250), (255, 218, 86, 255), (255, 240, 174, 255))
        elif kind == "street":
            draw_label_pill(draw, mx, my, label, f_edge, (20, 44, 78, 245), (112, 188, 248, 230), (218, 242, 255, 255))
        elif kind == "indoor":
            draw_label_pill(draw, mx, my, label, f_edge_in, (26, 32, 48, 235), (120, 136, 172, 200), (206, 216, 236, 255))
        elif kind == "gate_extra":
            draw_label_pill(draw, mx, my, label, f_edge, (20, 52, 46, 245), (118, 218, 188, 225), (206, 250, 236, 255))
        else:
            draw_label_pill(draw, mx, my, label, f_edge, (32, 28, 22, 245), (214, 176, 86, 225), (255, 232, 166, 255))

    # Bottom Legend Bar
    draw_rounded_rect(draw, [42, 1926, W - 42, 2012], 14, (18, 24, 40, 245), (168, 146, 94, 210), 2)
    f_leg = load_font(FONT_BOLD, 16)
    f_leg_s = load_font(FONT_REG, 15)
    draw.text((66, 1958), "CHÚ GIẢI:", font=f_leg, fill=(255, 224, 126, 255))

    legend_items = [
        ((30, 62, 102, 255), (112, 186, 245, 255), "Thế giới thực (15)"),
        ((88, 62, 20, 255),  (255, 214, 92, 255),  "Trung tâm Fantasia"),
        ((24, 72, 54, 255),  (92, 214, 148, 255),  "Thảo nguyên / Rừng"),
        ((32, 68, 96, 255),  (140, 222, 255, 255), "Băng giá / Biển"),
        ((78, 42, 64, 255),  (244, 156, 192, 255), "Á Đông / Tết Cổ"),
        ((86, 62, 28, 255),  (242, 192, 92, 255),  "Kinh thành / Sa Mạc"),
        ((52, 34, 62, 255),  (174, 132, 224, 255), "Tối / Hầm ngục"),
        ((92, 52, 16, 255),  (255, 218, 72, 255),  "★ 5 Map MỚI"),
        ((74, 28, 44, 255),  (242, 108, 132, 255), "[KHÓA] Cần Allow Contents"),
        ((28, 56, 86, 255),  (92, 226, 246, 255),  "Chỉ đến bằng Trụ [TP]"),
    ]
    lx = 192
    for fill_c, brd_c, txt in legend_items:
        draw_rounded_rect(draw, [lx, 1955, lx + 24, 1981], 6, fill_c, brd_c, 2)
        draw.text((lx + 32, 1959), txt, font=f_leg_s, fill=(228, 238, 252, 255))
        bb = draw.textbbox((0, 0), txt, font=f_leg_s)
        lx += (bb[2] - bb[0]) + 66

    # Extra legend tag on far right for dashed portal links
    draw_dashed_line(draw, (lx + 4, 1968), (lx + 42, 1968), (128, 224, 196, 235), width=3, dash=9, gap=5)
    extra_lbl = "Cổng phụ nối chéo (4)"
    draw.text((lx + 50, 1959), extra_lbl, font=f_leg_s, fill=(196, 244, 228, 255))
    ebb = draw.textbbox((0, 0), extra_lbl, font=f_leg_s)
    assert lx + 50 + (ebb[2] - ebb[0]) < W - 54, f"Legend overflow: {lx + 50 + (ebb[2] - ebb[0])}"

    os.makedirs(os.path.dirname(OUT_ART), exist_ok=True)
    img.convert("RGB").save(OUT_MAIN, "PNG", optimize=True)
    shutil.copy2(OUT_MAIN, OUT_ART)
    print(f"SAVED: {OUT_MAIN} ({W}x{H}), nodes={len(NODES)} (real={real_count}, fantasia={fan_count}, new={new_count}), drawn_edges={len(EDGES)} (+1 badge=56)")
    print(f"COPIED TO ARTIFACT: {OUT_ART}")


if __name__ == "__main__":
    build()
