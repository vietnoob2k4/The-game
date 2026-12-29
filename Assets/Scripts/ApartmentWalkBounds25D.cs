using UnityEngine;

/// <summary>
/// Keeps the player inside walkable rooms/doorways while blocking furniture obstacles
/// on MainHouse_Full.png and Hallway_Full.png (exact image-pixel polygons).
/// </summary>
[DisallowMultipleComponent]
public class ApartmentWalkBounds25D : MonoBehaviour, IWalkableMap25D
{
    public enum ZoneType
    {
        MainHouse,
        Hallway,
        Rooftop,
        Street,
        Neighborhood,
        GroceryStore,
        GymStreet,
        GymInterior,
        Park,
        EastStreet,
        CompanyOffice,
        FantasiaHouse,
        GoldShop
    }

    [SerializeField] private ZoneType zoneType = ZoneType.MainHouse;
    [SerializeField] private float imageWidth = 1344f;
    [SerializeField] private float imageHeight = 756f;
    [SerializeField] private float pixelsPerUnit = 100f;
    [SerializeField] private PolygonCollider2D[] propColliders;
    [SerializeField] private bool usePropCollidersOnlyWhenPresent = true;

    private void Awake()
    {
        if (propColliders == null || propColliders.Length == 0)
        {
            RefreshPropColliders();
        }
    }

    public void RefreshPropColliders()
    {
        propColliders = GetComponentsInChildren<PolygonCollider2D>(true);
    }

    // Exact walkable room & doorway polygons in MainHouse_Full.png (100% connected from SPAWN).
    private static readonly Vector2[][] MainHousePolygonsPx =
    {
        // LivingRoom
        new[] { new Vector2(198, 482), new Vector2(355, 396), new Vector2(632, 548), new Vector2(528, 650), new Vector2(198, 505) },
        // FrontDoor doormat pad
        new[] { new Vector2(242, 424), new Vector2(302, 388), new Vector2(358, 420), new Vector2(298, 458) },
        // Doorway: LivingRoom <-> Bedroom
        new[] { new Vector2(392, 418), new Vector2(478, 368), new Vector2(568, 420), new Vector2(482, 472) },
        // Bedroom
        new[] { new Vector2(470, 368), new Vector2(645, 268), new Vector2(812, 336), new Vector2(605, 452) },
        // Doorway: Bedroom <-> StudyRoom
        new[] { new Vector2(570, 355), new Vector2(685, 290), new Vector2(748, 330), new Vector2(632, 398) },
        // Doorway: LivingRoom <-> StudyRoom
        new[] { new Vector2(545, 498), new Vector2(632, 434), new Vector2(722, 482), new Vector2(625, 552) },
        // StudyRoom
        new[] { new Vector2(595, 442), new Vector2(750, 348), new Vector2(878, 420), new Vector2(722, 520) },
        // Doorway: StudyRoom <-> Bathroom
        new[] { new Vector2(780, 378), new Vector2(865, 326), new Vector2(925, 362), new Vector2(838, 416) },
        // Bathroom
        new[] { new Vector2(830, 368), new Vector2(930, 310), new Vector2(1035, 370), new Vector2(935, 432) },
        // Doorway: StudyRoom <-> Balcony (open sliding glass door)
        new[] { new Vector2(760, 485), new Vector2(860, 425), new Vector2(945, 478), new Vector2(845, 545) },
        // Balcony
        new[] { new Vector2(805, 545), new Vector2(1040, 428), new Vector2(1180, 502), new Vector2(930, 632) },
    };

    // Tight furniture obstacles inside MainHouse_Full.png (player cannot walk on top of these).
    private static readonly Vector2[][] MainHouseObstaclesPx =
    {
        // Sofa
        new[] { new Vector2(392, 540), new Vector2(470, 495), new Vector2(512, 526), new Vector2(434, 574) },
        // CoffeeTable
        new[] { new Vector2(480, 586), new Vector2(534, 554), new Vector2(566, 576), new Vector2(514, 608) },
        // StandingFan
        new[] { new Vector2(560, 514), new Vector2(590, 514), new Vector2(590, 542), new Vector2(560, 542) },
        // TVStand
        new[] { new Vector2(568, 580), new Vector2(636, 542), new Vector2(656, 560), new Vector2(588, 600) },
        // ShoeRack
        new[] { new Vector2(168, 466), new Vector2(222, 438), new Vector2(242, 452), new Vector2(188, 480) },
        // Bed
        new[] { new Vector2(482, 315), new Vector2(576, 264), new Vector2(656, 310), new Vector2(562, 364) },
        // NightstandL
        new[] { new Vector2(422, 340), new Vector2(468, 314), new Vector2(492, 328), new Vector2(446, 354) },
        // DevDesk
        new[] { new Vector2(648, 424), new Vector2(758, 360), new Vector2(812, 392), new Vector2(756, 426), new Vector2(704, 456) },
        // Toilet & Bucket
        new[] { new Vector2(825, 344), new Vector2(918, 298), new Vector2(946, 326), new Vector2(855, 378) },
        // Sink
        new[] { new Vector2(910, 355), new Vector2(952, 336), new Vector2(968, 358), new Vector2(926, 378) },
        // ShowerTray
        new[] { new Vector2(958, 384), new Vector2(1020, 350), new Vector2(1052, 370), new Vector2(990, 405) },
        // WashingMachine
        new[] { new Vector2(962, 470), new Vector2(1026, 434), new Vector2(1066, 460), new Vector2(1002, 496) },
        // DryingRack
        new[] { new Vector2(1045, 456), new Vector2(1135, 408), new Vector2(1178, 434), new Vector2(1088, 482) },
        // BalconyPlants
        new[] { new Vector2(798, 534), new Vector2(885, 580), new Vector2(858, 602), new Vector2(772, 554) },
    };

    // Exact L-shaped walkable corridor polygon in Hallway_Full.png.
    private static readonly Vector2[][] HallwayPolygonsPx =
    {
        new[]
        {
            new Vector2(252, 286),
            new Vector2(342, 236),
            new Vector2(962, 540),
            new Vector2(1110, 442),
            new Vector2(1178, 476),
            new Vector2(912, 612),
        }
    };

    // Obstacles along the hallway walls (trash can, shoe racks, cardboard box, plants).
    private static readonly Vector2[][] HallwayObstaclesPx =
    {
        // Left plant
        new[] { new Vector2(315, 240), new Vector2(352, 224), new Vector2(372, 248), new Vector2(335, 266) },
        // Trash can & ShoeRack 1
        new[] { new Vector2(455, 300), new Vector2(548, 344), new Vector2(528, 368), new Vector2(436, 322) },
        // Cardboard box next to middle door
        new[] { new Vector2(616, 372), new Vector2(658, 392), new Vector2(638, 412), new Vector2(598, 392) },
        // Right apartment shoe rack
        new[] { new Vector2(912, 502), new Vector2(962, 526), new Vector2(944, 548), new Vector2(894, 524) },
        // Right plant near EXIT door
        new[] { new Vector2(1078, 464), new Vector2(1116, 446), new Vector2(1134, 468), new Vector2(1096, 488) },
    };

    // Walkable polygons in Rooftop_Full.png (terracotta deck + stair doorway + concrete garden/laundry).
    private static readonly Vector2[][] RooftopPolygonsPx =
    {
        // Terracotta deck
        new[] { new Vector2(215, 425), new Vector2(565, 255), new Vector2(840, 325), new Vector2(535, 622) },
        // Staircase doorway
        new[] { new Vector2(710, 340), new Vector2(775, 295), new Vector2(840, 330), new Vector2(775, 378) },
        // Concrete garden & laundry deck
        new[] { new Vector2(690, 415), new Vector2(900, 315), new Vector2(1205, 478), new Vector2(940, 625) },
        // Connecting middle strip
        new[] { new Vector2(540, 445), new Vector2(750, 315), new Vector2(905, 405), new Vector2(675, 535) },
    };

    // Furniture & garden obstacles in Rooftop_Full.png.
    private static readonly Vector2[][] RooftopObstaclesPx =
    {
        // SolarHeater
        new[] { new Vector2(325, 392), new Vector2(402, 355), new Vector2(470, 412), new Vector2(405, 445) },
        // WaterTank
        new[] { new Vector2(438, 328), new Vector2(528, 286), new Vector2(576, 325), new Vector2(492, 372) },
        // ACUnits
        new[] { new Vector2(575, 265), new Vector2(675, 232), new Vector2(715, 265), new Vector2(620, 315) },
        // TeaTable
        new[] { new Vector2(415, 515), new Vector2(485, 480), new Vector2(535, 512), new Vector2(465, 550) },
        // LeftPlants
        new[] { new Vector2(165, 410), new Vector2(265, 360), new Vector2(320, 420), new Vector2(225, 480) },
        // FrontPlants
        new[] { new Vector2(495, 588), new Vector2(715, 495), new Vector2(748, 522), new Vector2(535, 625) },
        // Crates
        new[] { new Vector2(852, 326), new Vector2(922, 300), new Vector2(946, 345), new Vector2(878, 372) },
        // VegBoxes
        new[] { new Vector2(738, 468), new Vector2(882, 408), new Vector2(1055, 505), new Vector2(918, 578) },
        // ClothesRack
        new[] { new Vector2(940, 385), new Vector2(1120, 338), new Vector2(1152, 362), new Vector2(968, 410) },
        // BroomCorner
        new[] { new Vector2(1130, 458), new Vector2(1195, 428), new Vector2(1215, 456), new Vector2(1150, 486) },
    };

    // Walkable polygons in Street_Full.png (Lobby steps/landing + red sidewalk + asphalt street).
    private static readonly Vector2[][] StreetPolygonsPx =
    {
        // Lobby steps & top landing
        new[] { new Vector2(485, 325), new Vector2(585, 275), new Vector2(655, 315), new Vector2(545, 388) },
        // Red brick sidewalk
        new[] { new Vector2(255, 505), new Vector2(860, 205), new Vector2(1062, 304), new Vector2(490, 595) },
        // Asphalt road & crosswalk (trimmed cleanly to road edge)
        new[] { new Vector2(490, 595), new Vector2(1062, 304), new Vector2(1188, 398), new Vector2(648, 705) },
    };

    // Tight obstacles in Street_Full.png.
    private static readonly Vector2[][] StreetObstaclesPx =
    {
        // GuardBooth
        new[] { new Vector2(388, 360), new Vector2(470, 318), new Vector2(495, 355), new Vector2(412, 405) },
        // LeftBikes & Crates (covers full wheels of bicycle & both scooters)
        new[] { new Vector2(285, 435), new Vector2(435, 365), new Vector2(495, 462), new Vector2(362, 536) },
        // LeftTree planter
        new[] { new Vector2(448, 558), new Vector2(508, 526), new Vector2(542, 556), new Vector2(482, 588) },
        // TeaStall table & all plastic stools
        new[] { new Vector2(512, 498), new Vector2(588, 462), new Vector2(634, 514), new Vector2(558, 554) },
        // Motorbike row (covers full front & rear tires of all 5 parked motorbikes)
        new[] { new Vector2(648, 286), new Vector2(848, 192), new Vector2(902, 266), new Vector2(706, 368) },
        // Green trash bin & electric pole
        new[] { new Vector2(820, 368), new Vector2(880, 344), new Vector2(912, 392), new Vector2(852, 422) },
        // RightTree planter
        new[] { new Vector2(932, 340), new Vector2(985, 312), new Vector2(1012, 340), new Vector2(960, 368) },
    };

    // Walkable L-shaped intersection roads in Neighborhood_Full.png.
    private static readonly Vector2[][] NeighborhoodPolygonsPx =
    {
        // Left road + crosswalk + intersection
        new[] { new Vector2(118, 412), new Vector2(225, 355), new Vector2(712, 588), new Vector2(642, 692) },
        // Right road + crosswalk + connection back to Street
        new[] { new Vector2(642, 692), new Vector2(1222, 412), new Vector2(1092, 342), new Vector2(558, 608) },
        // Lower-right sidewalk strip
        new[] { new Vector2(645, 692), new Vector2(1222, 412), new Vector2(1222, 438), new Vector2(672, 706) },
        // Grocery store awning sidewalk entrance (left side of Neighborhood intersection)
        new[] { new Vector2(398, 426), new Vector2(508, 392), new Vector2(558, 468), new Vector2(432, 505) },
        // 3-story Gold Shop sidewalk entrance
        new[] { new Vector2(288, 385), new Vector2(418, 405), new Vector2(422, 468), new Vector2(292, 450) },
    };

    // Exact obstacles on lower-right sidewalk in Neighborhood_Full.png.
    private static readonly Vector2[][] NeighborhoodObstaclesPx =
    {
        // Lower-right sidewalk tree planter
        new[] { new Vector2(752, 610), new Vector2(798, 584), new Vector2(822, 610), new Vector2(776, 638) },
        // 3 parked scooters along lower-right sidewalk
        new[] { new Vector2(948, 515), new Vector2(1042, 468), new Vector2(1062, 496), new Vector2(968, 542) },
    };

    // Walkable interior + entrance awning in GroceryStore_Full.png (exact tile floor & sidewalk).
    private static readonly Vector2[][] GroceryStorePolygonsPx =
    {
        // Red brick sidewalk in front of awning
        new[] { new Vector2(322, 502), new Vector2(382, 472), new Vector2(508, 538), new Vector2(446, 578) },
        // Inner tile floor under blue-striped awning
        new[] { new Vector2(378, 470), new Vector2(470, 418), new Vector2(562, 466), new Vector2(488, 526) },
        // Cutaway path connecting awning doorway to inner counter aisle
        new[] { new Vector2(505, 448), new Vector2(618, 418), new Vector2(642, 456), new Vector2(528, 488) },
        // Inner beige tile floor directly in front of shelves & wooden counter
        new[] { new Vector2(602, 455), new Vector2(692, 392), new Vector2(735, 422), new Vector2(632, 482) },
    };

    // Tight counter & rice-sack obstacles inside GroceryStore_Full.png.
    private static readonly Vector2[][] GroceryStoreObstaclesPx =
    {
        // Buckets inside awning left corner
        new[] { new Vector2(402, 434), new Vector2(458, 405), new Vector2(476, 432), new Vector2(420, 460) },
        // Blue plastic stool on sidewalk
        new[] { new Vector2(464, 525), new Vector2(502, 514), new Vector2(506, 558), new Vector2(468, 566) },
        // Red snack rack on sidewalk right of awning
        new[] { new Vector2(512, 495), new Vector2(558, 480), new Vector2(566, 540), new Vector2(520, 556) },
        // Wooden checkout counter & front rice sacks
        new[] { new Vector2(648, 462), new Vector2(732, 418), new Vector2(818, 448), new Vector2(722, 492) },
    };

    // Walkable polygons in GymStreet_Full.png (OUTSIDE ONLY: road + sidewalk + glass door steps -> enters GymInterior!).
    private static readonly Vector2[][] GymStreetPolygonsPx =
    {
        // Asphalt road & crosswalk (matches Street road!)
        new[] { new Vector2(505, 608), new Vector2(1062, 322), new Vector2(1186, 404), new Vector2(654, 702) },
        // Red brick sidewalk (left bicycle -> tea stall -> gym steps -> right tree)
        new[] { new Vector2(392, 512), new Vector2(885, 258), new Vector2(1062, 322), new Vector2(505, 608) },
        // Glass double door steps pad (transitions into GymInterior!)
        new[] { new Vector2(606, 404), new Vector2(685, 360), new Vector2(718, 396), new Vector2(640, 444) },
    };

    // Tight street obstacles in GymStreet_Full.png.
    private static readonly Vector2[][] GymStreetObstaclesPx =
    {
        // Sidewalk: left bicycle & wall edge
        new[] { new Vector2(388, 495), new Vector2(435, 466), new Vector2(465, 502), new Vector2(416, 535) },
        // Sidewalk: left tree planter
        new[] { new Vector2(468, 548), new Vector2(528, 518), new Vector2(558, 550), new Vector2(498, 582) },
        // Sidewalk: tea stall table & stools
        new[] { new Vector2(522, 492), new Vector2(595, 455), new Vector2(642, 508), new Vector2(568, 548) },
        // Sidewalk: parked scooters (3) & right bikes
        new[] { new Vector2(696, 352), new Vector2(820, 290), new Vector2(855, 342), new Vector2(735, 408) },
        // Sidewalk: green trash bin & electric pole
        new[] { new Vector2(820, 352), new Vector2(892, 320), new Vector2(918, 382), new Vector2(848, 418) },
        // Sidewalk: right tree planter
        new[] { new Vector2(925, 322), new Vector2(982, 292), new Vector2(1012, 324), new Vector2(955, 356) },
    };

    // Walkable polygons in GymInterior_Full.png (100% connected across main floor, reception, locker room & exit door).
    private static readonly Vector2[][] GymInteriorPolygonsPx =
    {
        // Main black rubber gym floor
        new[] { new Vector2(212, 486), new Vector2(802, 168), new Vector2(945, 245), new Vector2(822, 476), new Vector2(628, 592), new Vector2(370, 565) },
        // Glass double door mat area (exit back to GymStreet!)
        new[] { new Vector2(680, 445), new Vector2(795, 380), new Vector2(868, 455), new Vector2(762, 540) },
        // Reception wooden floor
        new[] { new Vector2(378, 588), new Vector2(578, 475), new Vector2(655, 568), new Vector2(495, 658) },
        // Locker room cutaway doorway & bench aisle
        new[] { new Vector2(875, 288), new Vector2(975, 232), new Vector2(1068, 286), new Vector2(968, 345) },
        // Corridor connecting main gym floor into locker room around partition wall
        new[] { new Vector2(820, 315), new Vector2(908, 265), new Vector2(975, 305), new Vector2(885, 355) },
    };

    // Tight equipment & partition obstacles inside GymInterior_Full.png.
    private static readonly Vector2[][] GymInteriorObstaclesPx =
    {
        // Yoga mats rack & punching bag
        new[] { new Vector2(176, 456), new Vector2(298, 392), new Vector2(340, 445), new Vector2(218, 512) },
        // Medicine ball rack & blue crate
        new[] { new Vector2(340, 395), new Vector2(412, 355), new Vector2(442, 395), new Vector2(370, 438) },
        // Dumbbell racks along upper-left mirror wall
        new[] { new Vector2(415, 348), new Vector2(602, 248), new Vector2(636, 285), new Vector2(448, 388) },
        // 3 center weight benches
        new[] { new Vector2(498, 395), new Vector2(680, 295), new Vector2(722, 345), new Vector2(540, 448) },
        // Squat rack
        new[] { new Vector2(630, 240), new Vector2(738, 180), new Vector2(772, 224), new Vector2(664, 286) },
        // Cable machine
        new[] { new Vector2(746, 175), new Vector2(855, 118), new Vector2(892, 165), new Vector2(784, 225) },
        // Weight plate rack & scale beside locker wall
        new[] { new Vector2(798, 302), new Vector2(875, 258), new Vector2(918, 308), new Vector2(840, 354) },
        // 4 treadmills along front-right glass wall
        new[] { new Vector2(818, 405), new Vector2(988, 312), new Vector2(1038, 365), new Vector2(868, 462) },
        // Reception desk & chair
        new[] { new Vector2(378, 568), new Vector2(498, 502), new Vector2(538, 540), new Vector2(418, 608) },
        // Reception water dispenser
        new[] { new Vector2(495, 488), new Vector2(540, 464), new Vector2(562, 488), new Vector2(518, 514) },
        // Reception waiting bench
        new[] { new Vector2(488, 612), new Vector2(558, 574), new Vector2(578, 598), new Vector2(508, 636) },
        // Reception dividing wall
        new[] { new Vector2(346, 520), new Vector2(505, 432), new Vector2(528, 456), new Vector2(368, 545) },
        // Locker room cabinets & laundry basket
        new[] { new Vector2(952, 220), new Vector2(1062, 162), new Vector2(1108, 200), new Vector2(998, 260) },
        // Locker room wooden bench
        new[] { new Vector2(948, 292), new Vector2(1005, 260), new Vector2(1026, 282), new Vector2(968, 314) },
        // Partition wall inside locker room doorway
        new[] { new Vector2(845, 275), new Vector2(924, 320), new Vector2(924, 344), new Vector2(845, 298) },
    };

    // Walkable polygons in Park_Full.png (road + sidewalk + right iron gate + brick loops + plaza + bridge).
    private static readonly Vector2[][] ParkPolygonsPx =
    {
        // Asphalt road along front-right edge (trimmed tightly to curb & right edge)
        new[] { new Vector2(782, 650), new Vector2(1218, 424), new Vector2(1265, 468), new Vector2(866, 716) },
        // Red brick sidewalk along park fence
        new[] { new Vector2(752, 636), new Vector2(1196, 405), new Vector2(1218, 424), new Vector2(782, 650) },
        // Front-right iron gate opening connecting sidewalk into park path
        new[] { new Vector2(958, 445), new Vector2(1035, 408), new Vector2(1085, 505), new Vector2(998, 550) },
        // Right inner brick walkway
        new[] { new Vector2(755, 385), new Vector2(1055, 355), new Vector2(1088, 395), new Vector2(788, 430) },
        // Right diagonal path from upper bench down to gate
        new[] { new Vector2(712, 200), new Vector2(1085, 385), new Vector2(1052, 418), new Vector2(682, 232) },
        // Central stone-tiled plaza & outdoor gym area
        new[] { new Vector2(578, 355), new Vector2(758, 260), new Vector2(918, 345), new Vector2(725, 448) },
        // Bridge across right side of lotus pond
        new[] { new Vector2(805, 405), new Vector2(898, 365), new Vector2(945, 418), new Vector2(848, 462) },
        // Path from central plaza -> lower-left gate -> gazebo steps
        new[] { new Vector2(460, 412), new Vector2(618, 330), new Vector2(672, 378), new Vector2(512, 460) },
        // Gazebo upper-left loop
        new[] { new Vector2(335, 352), new Vector2(578, 220), new Vector2(632, 258), new Vector2(390, 392) },
        // Top path connecting upper-left loop to upper-right bench path
        new[] { new Vector2(552, 240), new Vector2(748, 178), new Vector2(785, 220), new Vector2(585, 282) },
        // Left front walkway inside fence connecting gazebo corner to left loop
        new[] { new Vector2(330, 345), new Vector2(528, 435), new Vector2(502, 462), new Vector2(315, 372) },
    };

    // Tight obstacles inside Park_Full.png (lotus pond, gazebo, trees, fitness equipment, hedges).
    private static readonly Vector2[][] ParkObstaclesPx =
    {
        // Lotus pond (water + curved balustrade)
        new[] { new Vector2(628, 435), new Vector2(745, 398), new Vector2(858, 458), new Vector2(748, 535), new Vector2(625, 488) },
        // Red-roofed gazebo structure
        new[] { new Vector2(470, 290), new Vector2(558, 255), new Vector2(578, 322), new Vector2(492, 358) },
        // Lower-right sidewalk street tree planter
        new[] { new Vector2(875, 515), new Vector2(935, 488), new Vector2(960, 535), new Vector2(900, 565) },
        // Central plaza lamp/trash props
        new[] { new Vector2(602, 362), new Vector2(625, 352), new Vector2(628, 382), new Vector2(605, 392) },
        // Upper-right fitness machine row
        new[] { new Vector2(716, 296), new Vector2(798, 258), new Vector2(818, 288), new Vector2(736, 326) },
        // Lower-right fitness machine row
        new[] { new Vector2(798, 338), new Vector2(878, 300), new Vector2(896, 332), new Vector2(816, 370) },
        // Central lawn hedge
        new[] { new Vector2(648, 292), new Vector2(732, 248), new Vector2(748, 268), new Vector2(664, 312) },
        // Right lawn hedge
        new[] { new Vector2(785, 362), new Vector2(915, 305), new Vector2(945, 332), new Vector2(815, 390) },
    };

    // Walkable polygons in EastStreet_Full.png (road + front-right sidewalk + left office sidewalk + corner apron).
    private static readonly Vector2[][] EastStreetPolygonsPx =
    {
        // Asphalt road (left crosswalk -> right crosswalk)
        new[] { new Vector2(560, 650), new Vector2(1120, 365), new Vector2(1222, 438), new Vector2(675, 720) },
        // Front-right red brick sidewalk
        new[] { new Vector2(542, 622), new Vector2(1085, 345), new Vector2(1120, 365), new Vector2(560, 650) },
        // Left sidewalk past modern glass office lobby
        new[] { new Vector2(125, 438), new Vector2(195, 398), new Vector2(595, 602), new Vector2(542, 622) },
        // Corner apron linking left & right sidewalks around corner tree/pole
        new[] { new Vector2(465, 565), new Vector2(605, 505), new Vector2(655, 595), new Vector2(542, 628) },
    };

    // Tight obstacles in EastStreet_Full.png.
    private static readonly Vector2[][] EastStreetObstaclesPx =
    {
        // Corner tree & electric pole planter
        new[] { new Vector2(488, 566), new Vector2(558, 534), new Vector2(580, 596), new Vector2(512, 626) },
        // Parked scooter row (5 bikes)
        new[] { new Vector2(618, 515), new Vector2(728, 458), new Vector2(756, 495), new Vector2(646, 555) },
        // Green trash bin & electric pole & scooter
        new[] { new Vector2(768, 445), new Vector2(848, 402), new Vector2(875, 452), new Vector2(795, 496) },
        // Tea/coffee stall tables & stools & sign
        new[] { new Vector2(892, 395), new Vector2(998, 340), new Vector2(1026, 382), new Vector2(920, 438) },
        // Left sidewalk parked scooter
        new[] { new Vector2(226, 422), new Vector2(262, 402), new Vector2(274, 432), new Vector2(238, 452) },
    };

    // Walkable polygons in CompanyOffice_Full.png (100% connected: lobby, dev floor, pantry, server room, meeting corridor).
    private static readonly Vector2[][] CompanyOfficePolygonsPx =
    {
        // Wooden Reception Lobby (glass double doors -> desk -> sofa -> open dev floor)
        new[] { new Vector2(335, 588), new Vector2(538, 488), new Vector2(655, 568), new Vector2(488, 658) },
        // Main Open-Plan Dev Floor
        new[] { new Vector2(495, 505), new Vector2(680, 235), new Vector2(1062, 405), new Vector2(645, 625) },
        // Pantry / Kitchen wooden floor
        new[] { new Vector2(868, 325), new Vector2(1015, 245), new Vector2(1182, 345), new Vector2(1048, 425) },
        // Server room glass doorway & raised floor
        new[] { new Vector2(742, 232), new Vector2(825, 195), new Vector2(885, 242), new Vector2(795, 295) },
        // Bridge connecting Fire Exit corridor into Server Room glass door
        new[] { new Vector2(705, 295), new Vector2(792, 238), new Vector2(838, 282), new Vector2(755, 338) },
        // Meeting room glass corridor front
        new[] { new Vector2(560, 392), new Vector2(658, 335), new Vector2(695, 378), new Vector2(595, 435) },
    };

    // Tight furniture & equipment obstacles inside CompanyOffice_Full.png.
    private static readonly Vector2[][] CompanyOfficeObstaclesPx =
    {
        // Reception desk & chair
        new[] { new Vector2(402, 512), new Vector2(485, 468), new Vector2(508, 502), new Vector2(426, 548) },
        // Reception sofa & corner plant & water dispenser
        new[] { new Vector2(488, 608), new Vector2(602, 548), new Vector2(632, 598), new Vector2(512, 658) },
        // Rolling whiteboard
        new[] { new Vector2(588, 525), new Vector2(646, 558), new Vector2(646, 588), new Vector2(588, 555) },
        // Upper PC desk bank (wide aisles on both sides)
        new[] { new Vector2(568, 422), new Vector2(776, 312), new Vector2(818, 348), new Vector2(612, 462) },
        // Lower PC desk bank
        new[] { new Vector2(685, 485), new Vector2(910, 362), new Vector2(958, 402), new Vector2(732, 528) },
        // Pantry trash bins
        new[] { new Vector2(862, 315), new Vector2(938, 272), new Vector2(955, 298), new Vector2(878, 342) },
        // Pantry island counter & bar stools
        new[] { new Vector2(925, 332), new Vector2(988, 298), new Vector2(1062, 345), new Vector2(998, 382) },
        // Pantry back kitchen counter & fridge
        new[] { new Vector2(958, 250), new Vector2(1122, 165), new Vector2(1168, 235), new Vector2(1005, 322) },
        // Pantry lower-right counter
        new[] { new Vector2(1045, 385), new Vector2(1112, 348), new Vector2(1128, 372), new Vector2(1062, 410) },
        // Server racks (back wall)
        new[] { new Vector2(742, 195), new Vector2(855, 138), new Vector2(915, 185), new Vector2(802, 245) },
        // Meeting room conference table
        new[] { new Vector2(498, 322), new Vector2(595, 268), new Vector2(635, 305), new Vector2(538, 360) },
        // Reception dividing wall back corner
        new[] { new Vector2(375, 485), new Vector2(452, 442), new Vector2(468, 465), new Vector2(392, 508) },
    };

    private Vector2[] _dynamicObstaclePx;

    public void SetDynamicObstaclePx(Vector2[] polyPx)
    {
        _dynamicObstaclePx = polyPx;
    }

    public void ClearDynamicObstacle()
    {
        _dynamicObstaclePx = null;
    }

    public ZoneType Zone => zoneType;

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 candidate = currentLocal + deltaLocal;
        if (IsWalkableLocal(candidate))
        {
            return candidate;
        }

        Vector2 slideX = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (IsWalkableLocal(slideX))
        {
            return slideX;
        }

        Vector2 slideY = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (IsWalkableLocal(slideY))
        {
            return slideY;
        }

        return currentLocal;
    }

    // Walkable diamond floor & furniture obstacles in FantasiaHouse_Full.png (1344x756)
    private static readonly Vector2[][] FantasiaHousePolygonsPx =
    {
        new[] { new Vector2(672, 238), new Vector2(1106, 456), new Vector2(672, 672), new Vector2(240, 456) }
    };

    private static readonly Vector2[][] FantasiaHouseObstaclesPx =
    {
        // Wooden bed, nightstand & storage chest
        new[] { new Vector2(498, 344), new Vector2(664, 260), new Vector2(776, 316), new Vector2(696, 398) },
        // Stone hearth fireplace & firewood basket
        new[] { new Vector2(782, 294), new Vector2(924, 368), new Vector2(970, 344), new Vector2(828, 270) },
        // Bookshelf & writing/alchemy desk along right wall
        new[] { new Vector2(928, 378), new Vector2(1052, 444), new Vector2(1098, 418), new Vector2(974, 354) },
        // Low round tea table on woven green-gold rug
        new[] { new Vector2(746, 514), new Vector2(828, 474), new Vector2(886, 504), new Vector2(804, 544) }
    };

    // Walkable marble floor & display counter obstacles in GoldShop_Full.png (1344x756)
    private static readonly Vector2[][] GoldShopPolygonsPx =
    {
        new[] { new Vector2(316, 472), new Vector2(720, 668), new Vector2(1070, 488), new Vector2(675, 290) }
    };

    private static readonly Vector2[][] GoldShopObstaclesPx =
    {
        // L-shaped glass display counter + checkout counter & safe
        new[] { new Vector2(432, 434), new Vector2(624, 526), new Vector2(822, 426), new Vector2(638, 336) },
        // Tall wood display cabinets & Ong Dia altar along back-right wall
        new[] { new Vector2(870, 405), new Vector2(1042, 494), new Vector2(1088, 468), new Vector2(915, 382) },
        // Water cooler & red velvet waiting bench
        new[] { new Vector2(768, 578), new Vector2(936, 514), new Vector2(968, 548), new Vector2(800, 616) }
    };

    public bool IsWalkableLocal(Vector2 localPos)
    {
        Vector2 px = new Vector2(
            imageWidth * 0.5f + localPos.x * pixelsPerUnit,
            imageHeight * 0.5f - localPos.y * pixelsPerUnit
        );

        Vector2[][] walkPolys;
        Vector2[][] obsPolys;
        switch (zoneType)
        {
            case ZoneType.Hallway:
                walkPolys = HallwayPolygonsPx;
                obsPolys = HallwayObstaclesPx;
                break;
            case ZoneType.Rooftop:
                walkPolys = RooftopPolygonsPx;
                obsPolys = RooftopObstaclesPx;
                break;
            case ZoneType.Street:
                walkPolys = StreetPolygonsPx;
                obsPolys = StreetObstaclesPx;
                break;
            case ZoneType.Neighborhood:
                walkPolys = NeighborhoodPolygonsPx;
                obsPolys = NeighborhoodObstaclesPx;
                break;
            case ZoneType.GroceryStore:
                walkPolys = GroceryStorePolygonsPx;
                obsPolys = GroceryStoreObstaclesPx;
                break;
            case ZoneType.GymStreet:
                walkPolys = GymStreetPolygonsPx;
                obsPolys = GymStreetObstaclesPx;
                break;
            case ZoneType.GymInterior:
                walkPolys = GymInteriorPolygonsPx;
                obsPolys = GymInteriorObstaclesPx;
                break;
            case ZoneType.Park:
                walkPolys = ParkPolygonsPx;
                obsPolys = ParkObstaclesPx;
                break;
            case ZoneType.EastStreet:
                walkPolys = EastStreetPolygonsPx;
                obsPolys = EastStreetObstaclesPx;
                break;
            case ZoneType.CompanyOffice:
                walkPolys = CompanyOfficePolygonsPx;
                obsPolys = CompanyOfficeObstaclesPx;
                break;
            case ZoneType.FantasiaHouse:
                walkPolys = FantasiaHousePolygonsPx;
                obsPolys = FantasiaHouseObstaclesPx;
                break;
            case ZoneType.GoldShop:
                walkPolys = GoldShopPolygonsPx;
                obsPolys = GoldShopObstaclesPx;
                break;
            default:
                walkPolys = MainHousePolygonsPx;
                obsPolys = MainHouseObstaclesPx;
                break;
        }

        bool insideWalkable = false;
        for (int i = 0; i < walkPolys.Length; i++)
        {
            if (PointInPolygon(px, walkPolys[i]))
            {
                insideWalkable = true;
                break;
            }
        }
        if (!insideWalkable)
        {
            return false;
        }

        // Single source of truth: check each individual prop's PolygonCollider2D if wired!
        if (usePropCollidersOnlyWhenPresent && propColliders != null && propColliders.Length > 0)
        {
            Vector3 worldPos = transform.TransformPoint(new Vector3(localPos.x, localPos.y, 0f));
            for (int i = 0; i < propColliders.Length; i++)
            {
                PolygonCollider2D col = propColliders[i];
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
                Vector3 colLocal3 = col.transform.InverseTransformPoint(worldPos);
                Vector2 colPt = new Vector2(colLocal3.x, colLocal3.y) - col.offset;
                int pathCount = col.pathCount;
                for (int p = 0; p < pathCount; p++)
                {
                    if (PointInPolygon(colPt, col.GetPath(p)))
                    {
                        return false;
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < obsPolys.Length; i++)
            {
                if (PointInPolygon(px, obsPolys[i]))
                {
                    return false;
                }
            }
        }
        if (_dynamicObstaclePx != null && _dynamicObstaclePx.Length >= 3 && PointInPolygon(px, _dynamicObstaclePx))
        {
            return false;
        }
        return true;
    }

    public Vector3 PixelToLocal(float px, float py)
    {
        return new Vector3(
            (px - imageWidth * 0.5f) / pixelsPerUnit,
            (imageHeight * 0.5f - py) / pixelsPerUnit,
            0f
        );
    }

    private static bool PointInPolygon(Vector2 point, Vector2[] poly)
    {
        bool inside = false;
        int n = poly.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            Vector2 pi = poly[i];
            Vector2 pj = poly[j];
            bool intersect = ((pi.y > point.y) != (pj.y > point.y)) &&
                             (point.x < (pj.x - pi.x) * (point.y - pi.y) / (pj.y - pi.y) + pi.x);
            if (intersect)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
