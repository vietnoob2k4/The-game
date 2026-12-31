"""Builds crisp 240x135 isometric diorama preview thumbnails for all 33 maps
in Fantasia Chronicles using each map's REAL floor tiles and landmark sprites.
"""
import os
from PIL import Image, ImageDraw

# Per-map spec:
# (size_label, sprite_folder, bg_top_rgb, bg_bot_rgb, tile_main, tile_alt, props_list)
# Each prop entry: (rel_path_from_sprites_dir, gx_norm_0_1, gy_norm_0_1, target_height_px)
MAP_SPECS = {
    'MainHouseRoot': (
        '16×10', 'Assets/Sprites/MainHouseTiles', (48, 42, 38), (28, 24, 22),
        'MainHouseTiles/floor_wood_0.png', 'MainHouseTiles/floor_living_0.png',
        [('MainHouseTiles/prop_bed.png', 0.30, 0.42, 62), ('MainHouseTiles/prop_coffee_table.png', 0.64, 0.56, 46)],
    ),
    'HallwayRoot': (
        '20×6', 'Assets/Sprites/HallwayTiles', (50, 52, 62), (30, 32, 40),
        'HallwayTiles/hw_floor_marble.png', 'HallwayTiles/hw_floor_runner.png',
        [('HallwayTiles/hw_elevator_sw.png', 0.36, 0.36, 74), ('HallwayTiles/hw_door_apt_sw.png', 0.68, 0.44, 68), ('HallwayTiles/hw_bench.png', 0.52, 0.68, 30)],
    ),
    'RooftopRoot': (
        '16×10', 'Assets/Sprites/CityStreetTiles', (86, 134, 198), (192, 214, 238),
        'CityStreetTiles/roof_concrete.png', 'CityStreetTiles/city_sidewalk.png',
        [('CityStreetTiles/roof_pergola.png', 0.38, 0.42, 72), ('CityStreetTiles/roof_tall_tree.png', 0.72, 0.40, 74), ('CityStreetTiles/roof_solar_heater.png', 0.66, 0.72, 44)],
    ),
    'StreetRoot': (
        '20×10', 'Assets/Sprites/CityStreetTiles', (112, 162, 214), (212, 228, 242),
        'CityStreetTiles/city_asphalt_0.png', 'CityStreetTiles/city_sidewalk.png',
        [('CityStreetTiles/city_bldg_lobby_sw.png', 0.32, 0.40, 84), ('CityStreetTiles/city_bldg_apt_sw.png', 0.66, 0.36, 86), ('CityStreetTiles/city_tree.png', 0.76, 0.68, 52)],
    ),
    'BikeShopInteriorRoot': (
        '20×13', 'Assets/Sprites/BikeShopTiles', (54, 56, 62), (34, 34, 38),
        'BikeShopTiles/bikeshop_floor_concrete.png', 'BikeShopTiles/bikeshop_floor_bay.png',
        [('BikeShopTiles/bikeshop_lift_cruiser.png', 0.38, 0.52, 62), ('BikeShopTiles/bikeshop_counter.png', 0.68, 0.42, 58), ('BikeShopTiles/bikeshop_tire_stack.png', 0.76, 0.72, 40)],
    ),
    'NeighborhoodRoot': (
        '20×11', 'Assets/Sprites/CityStreetTiles', (118, 168, 218), (214, 228, 240),
        'CityStreetTiles/city_sidewalk.png', 'CityStreetTiles/city_asphalt_0.png',
        [('CityStreetTiles/city_bldg_cafe_sw.png', 0.34, 0.42, 82), ('CityStreetTiles/city_bldg_apt_sw.png', 0.68, 0.40, 84), ('CityStreetTiles/city_boba_cart.png', 0.52, 0.72, 46)],
    ),
    'GroceryStoreRoot': (
        '14×10', 'Assets/Sprites/GroceryStoreTiles', (68, 62, 54), (42, 38, 32),
        'GroceryStoreTiles/gs_floor_shop_0.png', 'GroceryStoreTiles/gs_floor_shop_1.png',
        [('GroceryStoreTiles/gs_drink_fridge.png', 0.32, 0.38, 68), ('GroceryStoreTiles/gs_shelf_tall.png', 0.58, 0.38, 68), ('GroceryStoreTiles/gs_checkout_counter.png', 0.66, 0.68, 50)],
    ),
    'GoldShopRoot': (
        '14×10', 'Assets/Sprites/GoldShopTiles', (78, 52, 36), (46, 28, 20),
        'MainHouseTiles/floor_living_0.png', 'GoldShopTiles/gold_bench_red.png',
        [('GoldShopTiles/gold_cabinet_1.png', 0.34, 0.42, 68), ('GoldShopTiles/gold_altar.png', 0.58, 0.36, 70), ('GoldShopTiles/gold_counter.png', 0.66, 0.68, 52)],
    ),
    'GymStreetRoot': (
        '20×10', 'Assets/Sprites/CityStreetTiles', (110, 162, 212), (212, 228, 240),
        'CityStreetTiles/city_asphalt_0.png', 'CityStreetTiles/city_sidewalk.png',
        [('CityStreetTiles/city_bldg_gym_sw.png', 0.36, 0.40, 86), ('CityStreetTiles/city_bldg_store_sw.png', 0.70, 0.42, 80), ('CityStreetTiles/city_lamp.png', 0.52, 0.72, 48)],
    ),
    'GymInteriorRoot': (
        '22×14', 'Assets/Sprites/GymInteriorTiles', (48, 52, 62), (28, 30, 38),
        'GymInteriorTiles/gym_floor_dark.png', 'GymInteriorTiles/gym_floor_slate.png',
        [('GymInteriorTiles/gym_cable_machine.png', 0.34, 0.44, 68), ('GymInteriorTiles/gym_dumbbell_rack.png', 0.64, 0.44, 58), ('GymInteriorTiles/gym_lockers.png', 0.74, 0.68, 60)],
    ),
    'HospitalInteriorRoot': (
        '22×14', 'Assets/Sprites/HospitalInteriorTiles', (178, 212, 210), (132, 174, 172),
        'HospitalInteriorTiles/hospital_floor_mint.png', 'HospitalInteriorTiles/hospital_floor_white.png',
        [('HospitalInteriorTiles/hospital_reception_desk.png', 0.38, 0.44, 62), ('HospitalInteriorTiles/hospital_bed.png', 0.70, 0.46, 56), ('HospitalInteriorTiles/hospital_cross_sign.png', 0.54, 0.30, 40)],
    ),
    'ParkRoot': (
        '22×13', 'Assets/Sprites/CityStreetTiles', (118, 176, 220), (208, 232, 210),
        'CityStreetTiles/city_grass_0.png', 'CityStreetTiles/city_park_path.png',
        [('CityStreetTiles/park_gazebo.png', 0.44, 0.42, 74), ('CityStreetTiles/park_fountain.png', 0.66, 0.60, 56), ('CityStreetTiles/city_tree.png', 0.24, 0.58, 62)],
    ),
    'EastStreetRoot': (
        '20×10', 'Assets/Sprites/CityStreetTiles', (104, 146, 200), (208, 218, 236),
        'CityStreetTiles/city_asphalt_1.png', 'CityStreetTiles/city_sidewalk.png',
        [('CityStreetTiles/city_bldg_office_sw.png', 0.32, 0.38, 86), ('CityStreetTiles/city_bldg_hospital_sw.png', 0.68, 0.38, 84), ('CityStreetTiles/city_bldg_nightclub_sw.png', 0.52, 0.70, 56)],
    ),
    'CompanyOfficeRoot': (
        '24×15', 'Assets/Sprites/CompanyOfficeTiles', (68, 78, 98), (44, 50, 64),
        'CompanyOfficeTiles/office_floor_carpet_0.png', 'CompanyOfficeTiles/office_floor_wood_0.png',
        [('CompanyOfficeTiles/office_desk_pod.png', 0.34, 0.46, 60), ('CompanyOfficeTiles/office_conference_table.png', 0.66, 0.48, 56), ('CompanyOfficeTiles/office_reception_desk.png', 0.52, 0.72, 48)],
    ),
    'NightclubInteriorRoot': (
        '32×22', 'Assets/Sprites/NightclubTiles', (38, 18, 68), (18, 10, 36),
        'NightclubTiles/club_floor_dark.png', 'NightclubTiles/club_floor_pink.png',
        [('NightclubTiles/club_dj_booth.png', 0.46, 0.40, 68), ('NightclubTiles/club_bar_counter.png', 0.72, 0.62, 54), ('NightclubTiles/club_speaker_tower.png', 0.24, 0.50, 68)],
    ),
    'FantasiaForestRoot': (
        '96×72', 'Assets/Sprites/FantasiaForest', (120, 180, 198), (196, 224, 186),
        'FantasiaCity/city_tile_grass.png', 'FantasiaCity/city_tile_cobble.png',
        [('FantasiaForest/FantasiaHouse_Full.png', 0.36, 0.48, 78), ('FantasiaForest/cottage_00.png', 0.70, 0.46, 70)],
    ),
    'FantasiaHouseRoot': (
        '14×10', 'Assets/Sprites/FantasiaHouseTiles', (68, 48, 34), (40, 28, 20),
        'FantasiaHouseTiles/fh_floor_oak_0.png', 'FantasiaHouseTiles/fh_floor_oak_1.png',
        [('FantasiaHouseTiles/fh_bed.png', 0.34, 0.46, 56), ('FantasiaHouseTiles/fh_fireplace.png', 0.62, 0.40, 68), ('FantasiaHouseTiles/fh_bookshelf.png', 0.74, 0.66, 56)],
    ),
    'FantasiaCityRoot': (
        '52×52', 'Assets/Sprites/FantasiaCity', (128, 174, 226), (222, 226, 236),
        'FantasiaCity/city_tile_cobble.png', 'FantasiaCity/city_tile_plaza.png',
        [('FantasiaCity/city_castle_00.png', 0.48, 0.40, 92), ('FantasiaCity/city_townhouse_00.png', 0.22, 0.62, 66), ('FantasiaCity/city_fountain_00.png', 0.74, 0.64, 52)],
    ),
    'FantasiaCastleInteriorRoot': (
        '32×22', 'Assets/Sprites/FantasiaCastle', (62, 48, 66), (34, 24, 38),
        'FantasiaCastle/castle_floor_marble.png', 'FantasiaCastle/castle_carpet_royal.png',
        [('FantasiaCastle/castle_throne.png', 0.50, 0.44, 78), ('FantasiaCastle/castle_window_sw.png', 0.28, 0.34, 62), ('FantasiaCastle/castle_window_se.png', 0.72, 0.34, 62)],
    ),
    'FantasiaPrisonRoot': (
        '20×14', 'Assets/Resources/FantasiaPrison', (40, 44, 52), (20, 22, 28),
        'FantasiaPrison/prison_floor_stone.png', 'FantasiaPrison/prison_floor_cell.png',
        [('FantasiaPrison/prison_exterior.png', 0.50, 0.46, 92), ('FantasiaPrison/prison_bars_sw.png', 0.22, 0.62, 62), ('FantasiaPrison/prison_torch.png', 0.76, 0.64, 52)],
    ),
    'FantasiaPrisonB1Root': (
        '20×14', 'Assets/Resources/FantasiaPrison', (34, 42, 58), (16, 20, 30),
        'FantasiaPrison/prison_floor_stone.png', 'FantasiaPrison/prison_floor_cell.png',
        [('FantasiaPrison/prison_stairs_up.png', 0.24, 0.56, 62), ('FantasiaPrison/prison_bars_sw.png', 0.54, 0.44, 62), ('FantasiaPrison/prison_stairs_down.png', 0.78, 0.66, 56)],
    ),
    'FantasiaPrisonB2Root': (
        '20×14', 'Assets/Resources/FantasiaPrison', (54, 40, 30), (26, 18, 14),
        'FantasiaPrison/prison_floor_stone.png', 'FantasiaPrison/prison_floor_cell.png',
        [('FantasiaPrison/prison_desk.png', 0.34, 0.56, 60), ('FantasiaPrison/prison_desk.png', 0.68, 0.56, 60), ('FantasiaPrison/prison_torch.png', 0.50, 0.42, 48)],
    ),
    'FantasiaPrisonB3Root': (
        '22×16', 'Assets/Resources/FantasiaPrison', (28, 46, 40), (14, 24, 20),
        'FantasiaPrison/prison_floor_stone.png', 'FantasiaPrison/prison_floor_cell.png',
        [('FantasiaPrison/prison_bars_sw.png', 0.32, 0.46, 62), ('FantasiaPrison/prison_bars_sw.png', 0.68, 0.46, 62), ('FantasiaPrison/prison_stairs_down.png', 0.78, 0.68, 54)],
    ),
    'FantasiaPrisonB4Root': (
        '22×16', 'Assets/Resources/FantasiaPrison', (54, 30, 30), (26, 14, 14),
        'FantasiaPrison/prison_floor_stone.png', 'FantasiaPrison/prison_floor_cell.png',
        [('FantasiaPrison/prison_cot.png', 0.26, 0.50, 56), ('FantasiaPrison/prison_desk.png', 0.50, 0.54, 62), ('FantasiaPrison/prison_cot.png', 0.74, 0.50, 56)],
    ),
    'FantasiaPrisonB5Root': (
        '24×16', 'Assets/Resources/FantasiaPrison', (38, 28, 58), (18, 12, 30),
        'FantasiaPrison/prison_floor_stone.png', 'FantasiaPrison/prison_floor_cell.png',
        [('FantasiaPrison/prison_stairs_up.png', 0.22, 0.58, 60), ('FantasiaPrison/prison_torch.png', 0.50, 0.44, 52), ('FantasiaPrison/prison_bars_se.png', 0.76, 0.54, 64)],
    ),
    'FantasiaArenaRoot': (
        '54×54', 'Assets/Sprites/FantasiaArena', (198, 168, 128), (236, 212, 168),
        'FantasiaArena/arena_tile_sand.png', 'FantasiaArena/arena_tile_marble.png',
        [('FantasiaArena/arena_royal_box.png', 0.44, 0.38, 78), ('FantasiaArena/arena_gate_00.png', 0.72, 0.56, 70), ('FantasiaArena/arena_prop_brazier.png', 0.28, 0.66, 48)],
    ),
    'FantasiaArenaKeepRoot': (
        '32×22', 'Assets/Sprites/FantasiaArenaKeep', (78, 34, 34), (44, 18, 20),
        'FantasiaArenaKeep/keep_floor_border.png', 'FantasiaArenaKeep/keep_carpet_crimson.png',
        [('FantasiaArenaKeep/keep_throne.png', 0.50, 0.44, 80), ('FantasiaArenaKeep/keep_window_sw.png', 0.28, 0.34, 62), ('FantasiaArenaKeep/keep_window_se.png', 0.72, 0.34, 62)],
    ),
    'FantasiaArenaBasementRoot': (
        '22×16', 'Assets/Sprites/FantasiaArenaBasement', (44, 38, 36), (22, 18, 18),
        'FantasiaArenaBasement/bsm_floor_stone.png', 'FantasiaArenaBasement/bsm_carpet_dark.png',
        [('FantasiaArenaBasement/bsm_wall_grate_se.png', 0.34, 0.38, 66), ('FantasiaArenaBasement/bsm_wall_grate_sw.png', 0.66, 0.38, 66), ('FantasiaArenaBasement/bsm_pillar.png', 0.50, 0.56, 62)],
    ),
    'FantasiaVanXuanRoot': (
        '108×108', 'Assets/Sprites/FantasiaVanXuan', (196, 132, 148), (242, 210, 188),
        'FantasiaVanXuan/vx_ground_00.png', 'FantasiaVanXuan/vx_path_00.png',
        [('FantasiaVanXuan/vx_tree_dao_bich.png', 0.26, 0.44, 82), ('FantasiaVanXuan/vx_tree_mai_vang.png', 0.74, 0.46, 80), ('FantasiaVanXuan/vx_tree_quat.png', 0.50, 0.68, 56)],
    ),
    'FantasiaDragonCaveRoot': (
        '56×56', 'Assets/Sprites/FantasiaDragonCave', (56, 20, 18), (24, 8, 8),
        'FantasiaDemonRealm/demon_floor_00.png', 'FantasiaDemonRealm/demon_lava_00.png',
        [('FantasiaDragonCave/dragon_cave_entrance.png', 0.32, 0.48, 84), ('FantasiaDemonRealm/demon_prop_crystal.png', 0.74, 0.56, 60), ('FantasiaDemonRealm/demon_prop_brazier.png', 0.54, 0.70, 48)],
    ),
    'FantasiaAmazonRoot': (
        '108×108', 'Assets/Sprites/FantasiaAmazon', (48, 108, 62), (24, 58, 34),
        'FantasiaAmazon/amazon_floor_00.png', 'FantasiaAmazon/amazon_river_00.png',
        [('FantasiaAmazon/amazon_ziggurat.png', 0.48, 0.40, 82), ('FantasiaAmazon/amazon_kapok_tree.png', 0.20, 0.50, 84), ('FantasiaAmazon/amazon_totem.png', 0.74, 0.64, 58)],
    ),
    'FantasiaAmazonPyramidRoot': (
        '26×18', 'Assets/Resources/FantasiaAmazonPyramid', (38, 64, 42), (18, 30, 22),
        'FantasiaAmazonPyramid/amz_floor_moss.png', 'FantasiaAmazonPyramid/amz_carpet_jade.png',
        [('FantasiaAmazonPyramid/amz_sun_altar.png', 0.50, 0.38, 82), ('FantasiaAmazonPyramid/amz_jaguar_statue.png', 0.26, 0.52, 62), ('FantasiaAmazonPyramid/amz_jaguar_statue.png', 0.74, 0.52, 62), ('FantasiaAmazonPyramid/amz_brazier.png', 0.50, 0.72, 46)],
    ),
    'FantasiaMinotaurCaveRoot': (
        '56×56', 'Assets/Sprites/FantasiaMinotaurCave', (42, 36, 32), (20, 18, 16),
        'FantasiaMinotaurCave/minotaur_cave_floor_00.png', 'FantasiaMinotaurCave/minotaur_cave_path.png',
        [('FantasiaMinotaurCave/minotaur_cave_entrance.png', 0.46, 0.44, 82), ('FantasiaMinotaurCave/minotaur_cave_pillar.png', 0.24, 0.58, 68), ('FantasiaMinotaurCave/minotaur_cave_pillar.png', 0.76, 0.58, 68)],
    ),
    'FantasiaGrandPlainsRoot': (
        '128×128', 'Assets/Resources/FantasiaGarden', (118, 188, 114), (218, 240, 184),
        'FantasiaGarden/garden_grass_00.png', 'FantasiaGarden/garden_path_00.png',
        [('FantasiaCity/city_wall_tower.png', 0.74, 0.40, 82), ('FantasiaGarden/garden_tree_oak.png', 0.26, 0.46, 78), ('FantasiaGarden/garden_lantern.png', 0.52, 0.66, 48)],
    ),
    'FantasiaCentaurVillageRoot': (
        '64×64', 'Assets/Resources/FantasiaCentaur', (110, 166, 80), (206, 178, 134),
        'FantasiaCentaur/centaur_grass_00.png', 'FantasiaCentaur/centaur_path_00.png',
        [('FantasiaCentaur/centaur_chief_hall.png', 0.44, 0.36, 92), ('FantasiaCentaur/centaur_yurt_00.png', 0.75, 0.56, 68), ('FantasiaCentaur/centaur_totem_00.png', 0.22, 0.56, 66), ('FantasiaCentaur/centaur_campfire_00.png', 0.50, 0.66, 46)],
    ),
    'FantasiaJapanRoot': (
        '56×56', 'Assets/Sprites/FantasiaJapan', (216, 174, 194), (246, 224, 228),
        'FantasiaJapan/japan_ground_00.png', 'FantasiaJapan/japan_path_00.png',
        [('FantasiaJapan/japan_shrine.png', 0.42, 0.38, 78), ('FantasiaJapan/japan_torii_gate.png', 0.68, 0.60, 68), ('FantasiaJapan/japan_tree_00.png', 0.22, 0.54, 68)],
    ),
    'FantasiaMikoShrineRoot': (
        '52×52', 'Assets/Sprites/FantasiaMikoShrine', (224, 178, 188), (248, 226, 220),
        'FantasiaJapan/japan_ground_00.png', 'FantasiaJapan/japan_path_00.png',
        [('FantasiaMikoShrine/miko_shrine_hall.png', 0.46, 0.40, 88), ('FantasiaMikoShrine/miko_gate.png', 0.70, 0.64, 66), ('FantasiaJapan/japan_tree_00.png', 0.20, 0.56, 62)],
    ),
    'FantasiaCaveRoot': (
        '64×64', 'Assets/Sprites/FantasiaCave', (26, 40, 66), (18, 26, 46),
        'FantasiaCave/cave_floor_01.png', 'FantasiaCave/cave_floor_01.png',
        [('FantasiaCave/ElfCity/elf_cave_citadel.png', 0.46, 0.42, 86), ('FantasiaCave/ElfCity/elf_cave_house.png', 0.74, 0.60, 62), ('FantasiaCave/ElfCity/elf_cave_tree_01.png', 0.22, 0.58, 66)],
    ),
    'FantasiaDemonRealmRoot': (
        '64×64', 'Assets/Sprites/FantasiaDemonRealm', (78, 24, 34), (34, 12, 20),
        'FantasiaDemonRealm/demon_floor_00.png', 'FantasiaDemonRealm/demon_lava_00.png',
        [('FantasiaDemonRealm/demon_citadel.png', 0.48, 0.42, 88), ('FantasiaDemonRealm/demon_portal_arch.png', 0.24, 0.62, 62), ('FantasiaDemonRealm/demon_house.png', 0.76, 0.60, 60)],
    ),
    'FantasiaNinjaRoot': (
        '84×84', 'Assets/Sprites/FantasiaNinja', (46, 68, 72), (28, 42, 46),
        'FantasiaNinja/ninja_ground_00.png', 'FantasiaNinja/ninja_ground_01.png',
        [('FantasiaNinja/ninja_dojo.png', 0.46, 0.42, 84), ('FantasiaNinja/ninja_gate.png', 0.74, 0.62, 66), ('FantasiaNinja/ninja_bridge.png', 0.24, 0.64, 48)],
    ),
    'FantasiaNinjaCastleRoot': (
        '32×22', 'Assets/Resources/FantasiaNinjaCastle', (52, 44, 54), (26, 22, 30),
        'FantasiaNinjaCastle/ninja_floor_tatami.png', 'FantasiaNinjaCastle/ninja_carpet_crimson.png',
        [('FantasiaNinjaCastle/ninja_kage_throne.png', 0.50, 0.40, 82), ('FantasiaNinjaCastle/ninja_pillar.png', 0.22, 0.50, 70), ('FantasiaNinjaCastle/ninja_pillar.png', 0.78, 0.50, 70), ('FantasiaNinjaCastle/ninja_lantern.png', 0.34, 0.68, 48), ('FantasiaNinjaCastle/ninja_weapon_rack.png', 0.70, 0.68, 46)],
    ),
    'FantasiaMikoHallRoot': (
        '32×22', 'Assets/Resources/FantasiaMikoHall', (184, 72, 64), (82, 36, 32),
        'FantasiaMikoHall/miko_floor_hinoki.png', 'FantasiaMikoHall/miko_carpet_vermilion.png',
        [('FantasiaMikoHall/miko_sacred_altar.png', 0.50, 0.40, 82), ('FantasiaMikoHall/miko_pillar.png', 0.22, 0.50, 70), ('FantasiaMikoHall/miko_pillar.png', 0.78, 0.50, 70), ('FantasiaMikoHall/miko_taiko_drum.png', 0.32, 0.68, 48), ('FantasiaMikoHall/miko_offering_box.png', 0.68, 0.70, 44)],
    ),
    'FantasiaJapanCastleRoot': (
        '32×22', 'Assets/Resources/FantasiaJapanCastle', (158, 66, 62), (62, 32, 34),
        'FantasiaJapanCastle/jp_floor_cedar.png', 'FantasiaJapanCastle/jp_carpet_sakura.png',
        [('FantasiaJapanCastle/jp_shogun_throne.png', 0.50, 0.40, 82), ('FantasiaJapanCastle/jp_pillar.png', 0.22, 0.50, 70), ('FantasiaJapanCastle/jp_pillar.png', 0.78, 0.50, 70), ('FantasiaJapanCastle/jp_bonsai_stand.png', 0.32, 0.68, 48), ('FantasiaJapanCastle/jp_armor_stand.png', 0.70, 0.68, 48)],
    ),
    'FantasiaSkeletonRealmRoot': (
        '88×88', 'Assets/Sprites/FantasiaSkeleton', (48, 42, 66), (26, 22, 40),
        'FantasiaSkeleton/skeleton_ground_00.png', 'FantasiaSkeleton/skeleton_path_00.png',
        [('FantasiaSkeleton/skeleton_citadel.png', 0.48, 0.40, 88), ('FantasiaSkeleton/skeleton_gate.png', 0.24, 0.64, 62), ('FantasiaSkeleton/skeleton_tomb.png', 0.76, 0.62, 54)],
    ),
    'FantasiaSkeletonCastleRoot': (
        '32×22', 'Assets/Resources/FantasiaSkeletonCastle', (36, 40, 54), (16, 18, 28),
        'FantasiaSkeletonCastle/skel_floor_stone.png', 'FantasiaSkeletonCastle/skel_carpet_crimson.png',
        [('FantasiaSkeletonCastle/skel_throne.png', 0.50, 0.40, 82), ('FantasiaSkeletonCastle/skel_pillar.png', 0.22, 0.50, 70), ('FantasiaSkeletonCastle/skel_pillar.png', 0.78, 0.50, 70), ('FantasiaSkeletonCastle/skel_brazier.png', 0.34, 0.68, 48), ('FantasiaSkeletonCastle/skel_sarcophagus.png', 0.68, 0.70, 44)],
    ),
    'FantasiaIceForestRoot': (
        '76×76', 'Assets/Sprites/FantasiaIceForest', (168, 208, 236), (222, 238, 250),
        'FantasiaIceForest/ice_ground_00.png', 'FantasiaIceForest/ice_ground_01.png',
        [('FantasiaIceForest/ice_cabin.png', 0.44, 0.46, 78), ('FantasiaIceForest/ice_gate.png', 0.74, 0.60, 66), ('FantasiaIceForest/ice_crystal.png', 0.24, 0.62, 58)],
    ),
    'FantasiaIceCityRoot': (
        '72×72', 'Assets/Sprites/FantasiaIceCity', (158, 200, 234), (218, 234, 248),
        'FantasiaIceCity/ice_plaza.png', 'FantasiaIceForest/ice_ground_00.png',
        [('FantasiaIceCity/ice_castle.png', 0.48, 0.40, 92), ('FantasiaIceCity/ice_townhouse.png', 0.22, 0.62, 66), ('FantasiaIceCity/ice_fountain.png', 0.74, 0.64, 52)],
    ),
    'FantasiaBrutalCityRoot': (
        '72×72', 'Assets/Resources/FantasiaBrutalCity', (52, 56, 66), (118, 124, 134),
        'FantasiaBrutalCity/brutal_plaza_00.png', 'FantasiaBrutalCity/brutal_path_00.png',
        [('FantasiaBrutalCity/brutal_citadel.png', 0.48, 0.40, 90), ('FantasiaBrutalCity/brutal_tower_a.png', 0.20, 0.56, 74), ('FantasiaBrutalCity/brutal_tower_b.png', 0.78, 0.58, 68), ('FantasiaBrutalCity/brutal_monument.png', 0.52, 0.72, 48)],
    ),
    'FantasiaBeachRoot': (
        '76×76', 'Assets/Sprites/FantasiaBeach', (112, 198, 232), (222, 242, 246),
        'FantasiaBeach/beach_sand_00.png', 'FantasiaBeach/beach_ocean_00.png',
        [('FantasiaBeach/beach_house.png', 0.44, 0.42, 78), ('FantasiaBeach/beach_palm_00.png', 0.24, 0.56, 72), ('FantasiaBeach/beach_umbrella_00.png', 0.70, 0.64, 48)],
    ),
    'FantasiaChinaRoot': (
        '80×80', 'Assets/Sprites/FantasiaChina', (214, 176, 152), (242, 224, 198),
        'FantasiaChina/china_ground_00.png', 'FantasiaChina/china_path_00.png',
        [('FantasiaChina/china_palace.png', 0.48, 0.40, 88), ('FantasiaChina/china_gate.png', 0.74, 0.64, 62), ('FantasiaChina/china_tree_00.png', 0.22, 0.56, 68)],
    ),
    'FantasiaDesertRoot': (
        '84×84', 'Assets/Sprites/FantasiaDesert', (232, 194, 128), (246, 224, 174),
        'FantasiaDesert/desert_sand_00.png', 'FantasiaDesert/desert_stone_path.png',
        [('FantasiaDesert/desert_pyramid.png', 0.52, 0.42, 92), ('FantasiaDesert/desert_gate.png', 0.22, 0.54, 68), ('FantasiaDesert/desert_tent.png', 0.66, 0.74, 46), ('FantasiaDesert/desert_obelisk.png', 0.80, 0.50, 56)],
    ),
    'FantasiaPyramidInteriorRoot': (
        '22×16', 'Assets/Resources/FantasiaPyramidInterior', (98, 72, 38), (44, 30, 18),
        'FantasiaPyramidInterior/pyr_floor_sandstone.png', 'FantasiaPyramidInterior/pyr_carpet_royal.png',
        [('FantasiaPyramidInterior/pyr_sarcophagus.png', 0.50, 0.40, 80), ('FantasiaPyramidInterior/pyr_anubis.png', 0.28, 0.50, 62), ('FantasiaPyramidInterior/pyr_anubis.png', 0.72, 0.50, 62), ('FantasiaPyramidInterior/pyr_pillar.png', 0.16, 0.58, 68), ('FantasiaPyramidInterior/pyr_brazier.png', 0.50, 0.72, 46)],
    ),
    'FantasiaReserveVaultRoot': (
        '88×88', 'Assets/Sprites/FantasiaReserveVault', (28, 38, 68), (18, 22, 44),
        'FantasiaReserveVault/vault_floor_main.png', 'FantasiaReserveVault/vault_floor_main.png',
        [('FantasiaReserveVault/vault_bay_gold.png', 0.34, 0.44, 72), ('FantasiaReserveVault/vault_bay_blue.png', 0.64, 0.44, 72), ('FantasiaReserveVault/vault_bay_violet.png', 0.50, 0.68, 62)],
    ),
    'FantasiaGardenRoot': (
        '36×36', 'Assets/Resources/FantasiaGarden', (134, 206, 128), (222, 244, 198),
        'FantasiaGarden/garden_grass_00.png', 'FantasiaGarden/garden_path_00.png',
        [('FantasiaGarden/garden_shed.png', 0.72, 0.42, 76), ('FantasiaGarden/garden_tree_apple.png', 0.20, 0.48, 72), ('FantasiaGarden/garden_well.png', 0.38, 0.60, 52), ('FantasiaGarden/garden_crop_carrot.png', 0.50, 0.74, 42), ('FantasiaGarden/garden_crop_strawberry.png', 0.62, 0.76, 40)],
    ),
}


def build_map_thumbnail(map_key, sprites_dir, out_path, size=(240, 135)):
    spec = MAP_SPECS.get(map_key)
    w, h = size
    if not spec:
        return None
    _, _, bg_top, bg_bot, tile_main, tile_alt, props = spec

    # Smooth biome sky/backdrop gradient
    canvas = Image.new('RGBA', (w, h), (*bg_top, 255))
    draw = ImageDraw.Draw(canvas)
    for y in range(h):
        t = y / max(1, h - 1)
        col = (
            int(bg_top[0] + (bg_bot[0] - bg_top[0]) * t),
            int(bg_top[1] + (bg_bot[1] - bg_top[1]) * t),
            int(bg_top[2] + (bg_bot[2] - bg_top[2]) * t),
            255,
        )
        draw.line((0, y, w, y), fill=col)

    def load_sp(rel):
        if not rel:
            return None
        p = os.path.join(sprites_dir, rel.replace('/', os.sep))
        if not os.path.exists(p):
            p = os.path.join(os.path.dirname(sprites_dir), 'Resources', rel.replace('/', os.sep))
        if not os.path.exists(p):
            return None
        return Image.open(p).convert('RGBA')

    t0 = load_sp(tile_main)
    t1 = load_sp(tile_alt) or t0
    if t0 is not None:
        tw = 48
        th = max(20, int(round(t0.height * (tw / max(1, t0.width)))))
        t0_s = t0.resize((tw, th), Image.LANCZOS)
        t1_s = t1.resize((tw, max(20, int(round(t1.height * (tw / max(1, t1.width)))))), Image.LANCZOS)
        ox = w // 2
        oy = int(h * 0.38)
        for s in range(9):
            for gx in range(5):
                gy = s - gx
                if not (0 <= gy < 5):
                    continue
                px = int(ox + (gx - gy) * (tw * 0.49) - tw * 0.5)
                py = int(oy + (gx + gy) * (tw * 0.245) - th * 0.38)
                use_alt = (gx == 2 or gy == 2) or (map_key == 'FantasiaBeachRoot' and gx >= 3) or (map_key == 'FantasiaDemonRealmRoot' and gx == 0)
                tile_im = t1_s if use_alt else t0_s
                canvas.alpha_composite(tile_im, (px, py))

    # Draw iconic landmark sprites sorted bottom-to-top
    for rel, nx, ny, th_px in sorted(props, key=lambda item: item[2]):
        sp = load_sp(rel)
        if sp is None:
            continue
        nw = max(1, int(round(sp.width * (th_px / max(1, sp.height)))))
        sp_s = sp.resize((nw, int(th_px)), Image.LANCZOS)
        px = int(nx * w - nw * 0.5)
        py = int(ny * h - th_px * 0.52)
        canvas.alpha_composite(sp_s, (px, py))

    # Crisp subtle frame border
    draw = ImageDraw.Draw(canvas)
    draw.rectangle((0, 0, w - 1, h - 1), outline=(226, 184, 87, 160), width=1)
    canvas.convert('RGB').save(out_path, 'PNG', optimize=True)
    return out_path
