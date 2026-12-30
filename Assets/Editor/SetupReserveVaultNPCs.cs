using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices all 235 reserve NPC 8x4 sprite sheets in Assets/Sprites/FantasiaReserveVault/Residents/
/// and places them neatly in wide, uncluttered bays & outer wings inside the 88x88 FantasiaReserveVaultRoot ("Điện Lưu Trữ").
/// Note: Entries #1..#71 keep original 64x64 bay coordinates and are shifted (+12, +12) at placement;
/// entries #72+ set isOuter88 = true and use direct 88x88 wing coordinates.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupReserveVaultNPCs
{
    private const string MarkerPath = "Library/SetupReserveVaultNPCs_v21.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string Folder = "Assets/Sprites/FantasiaReserveVault/Residents";
    private const string VaultRootName = "FantasiaReserveVaultRoot";
    private const float CoreOffset88 = 12f;

    private struct Entry
    {
        public string goName;
        public string displayName;
        public string fileName;
        public string prefix;
        public Vector2 grid;
        public float padFront;
        public float padBack;
        public bool isOuter88;
        public string dialogue;
    }

    private static readonly Entry[] Entries =
    {
        // North Violet Bay (5 slots evenly spaced)
        new Entry { goName = "Vault_01_SuitSwordGirl", displayName = "Kiếm sĩ Vest Đen", fileName = "Vault_01_SuitSwordGirlSheet.png", prefix = "Vault01", grid = new Vector2(20f, 14f), padBack = 10f, dialogue = "Đang tạm nghỉ tại Điện Lưu Trữ — sẵn sàng chuyển sang bản đồ mới bất cứ lúc nào." },
        new Entry { goName = "Vault_02_DarkBobNinja", displayName = "Kunoichi Tóc Ngắn", fileName = "Vault_02_DarkBobNinjaSheet.png", prefix = "Vault02", grid = new Vector2(26f, 14f), padBack = 10f, dialogue = "Đang ẩn mình chờ lệnh tại Kho Nhân Vật." },
        new Entry { goName = "Vault_03_BeachShawlGirl", displayName = "Cô gái Khăn Biển", fileName = "Vault_03_BeachShawlGirlSheet.png", prefix = "Vault03", grid = new Vector2(32f, 14f), padBack = 10f, dialogue = "Chờ ngày được chuyển ra Bãi Biển Thiên Đường ngắm sóng!" },
        new Entry { goName = "Vault_04_BlondeCheerGirl", displayName = "Nữ sinh Tóc Vàng", fileName = "Vault_04_BlondeCheerGirlSheet.png", prefix = "Vault04", grid = new Vector2(38f, 14f), padBack = 9f, dialogue = "Xin chào! Tớ đang đứng chờ ở Điện Lưu Trữ nhé." },
        new Entry { goName = "Vault_05_BunnyGirl", displayName = "Cô gái Tai Thỏ", fileName = "Vault_05_BunnyGirlSheet.png", prefix = "Vault05", grid = new Vector2(44f, 14f), padBack = 9f, dialogue = "Nơi này rộng rãi và yên tĩnh thật đấy!" },
        // West Blue Bay (2x2 showcase)
        new Entry { goName = "Vault_06_KimonoGunner", displayName = "Xạ thủ Kimono", fileName = "Vault_06_KimonoGunnerSheet.png", prefix = "Vault06", grid = new Vector2(13f, 29f), padBack = 9f, dialogue = "Khẩu súng này lúc nào cũng sẵn sàng nếu cậu cần thêm hỏa lực." },
        new Entry { goName = "Vault_07_AgentGlasses", displayName = "Đặc vụ Đeo Kính", fileName = "Vault_07_AgentGlassesSheet.png", prefix = "Vault07", grid = new Vector2(21f, 29f), padBack = 9f, dialogue = "Đang chờ nhiệm vụ mới tại khu lưu trữ phía tây." },
        new Entry { goName = "Vault_08_TwinBladeGirl", displayName = "Song kiếm Tóc Vàng", fileName = "Vault_08_TwinBladeGirlSheet.png", prefix = "Vault08", grid = new Vector2(13f, 39f), padBack = 10f, dialogue = "Cứ gọi bất cứ khi nào cậu muốn đưa tớ vào map nào nhé!" },
        new Entry { goName = "Vault_09_MafiaLady", displayName = "Nữ tướng Vest Đỏ", fileName = "Vault_09_MafiaLadySheet.png", prefix = "Vault09", grid = new Vector2(21f, 39f), padBack = 9f, dialogue = "Không gian này khá tiện để tập hợp toàn bộ nhân sự dự bị." },
        // East Gold Bay (3x3 grid = 9 slots)
        new Entry { goName = "Vault_10_SilverEyepatchKatana", displayName = "Nữ tướng Bịt Mắt", fileName = "Vault_10_SilverEyepatchKatanaSheet.png", prefix = "Vault10", grid = new Vector2(42f, 28f), padBack = 9f, dialogue = "Thanh katana này luôn chờ ngày được ra trận." },
        new Entry { goName = "Vault_11_CrimsonSamurai", displayName = "Nữ Samurai Tóc Đỏ", fileName = "Vault_11_CrimsonSamuraiSheet.png", prefix = "Vault11", grid = new Vector2(47f, 28f), padBack = 9f, dialogue = "Khi nào có việc cần đến kiếm khách, cứ gọi ta." },
        new Entry { goName = "Vault_12_WhiteRibbonSwimmer", displayName = "Cô gái Nơ Đỏ", fileName = "Vault_12_WhiteRibbonSwimmerSheet.png", prefix = "Vault12", grid = new Vector2(52f, 28f), padBack = 9f, dialogue = "Hôm nay trời đẹp thật, khi nào mình ra bãi biển chơi?" },
        new Entry { goName = "Vault_13_HornedPinkKatana", displayName = "Song kiếm Sừng Hồng", fileName = "Vault_13_HornedPinkKatanaSheet.png", prefix = "Vault13", grid = new Vector2(42f, 34f), padBack = 9f, dialogue = "Hai thanh kiếm của tôi đang nóng lòng muốn thử sức đấy." },
        new Entry { goName = "Vault_14_SilverFanKimono", displayName = "Ca kỹ Cầm Quạt", fileName = "Vault_14_SilverFanKimonoSheet.png", prefix = "Vault14", grid = new Vector2(47f, 34f), padBack = 9f, dialogue = "Gió thổi nhẹ qua điện đá cẩm thạch này thật dễ chịu." },
        new Entry { goName = "Vault_15_OrangeFurKimono", displayName = "Tiểu thư Tóc Cam", fileName = "Vault_15_OrangeFurKimonoSheet.png", prefix = "Vault15", grid = new Vector2(52f, 34f), padBack = 10f, dialogue = "Xin chào~ Chỗ này rộng rãi thoải mái ghê!" },
        new Entry { goName = "Vault_16_BlondeClawElf", displayName = "Chiến binh Móng Vuốt", fileName = "Vault_16_BlondeClawElfSheet.png", prefix = "Vault16", grid = new Vector2(42f, 40f), padBack = 10f, dialogue = "Cặp vuốt thép này luôn sẵn sàng ở khu dự bị phía đông." },
        new Entry { goName = "Vault_17_OrangeHornDemon", displayName = "Nữ Quỷ Giáp Đỏ", fileName = "Vault_17_OrangeHornDemonSheet.png", prefix = "Vault17", grid = new Vector2(47f, 40f), padBack = 10f, dialogue = "Đang tạm dừng chân tại Điện Lưu Trữ." },
        new Entry { goName = "Vault_18_BlondeGogglesHorn", displayName = "Nữ chiến binh Kính Gió", fileName = "Vault_18_BlondeGogglesHornSheet.png", prefix = "Vault18", grid = new Vector2(52f, 40f), padBack = 10f, dialogue = "Cần một chiến binh xung phong thì đừng quên gọi tớ nhé!" },
        // South Jade Bay (3 slots flanking Teleport Pillar at (32, 50))
        new Entry { goName = "Vault_19_VioletRibbonMage", displayName = "Tiên nữ Dải Lụa", fileName = "Vault_19_VioletRibbonMageSheet.png", prefix = "Vault19", grid = new Vector2(22f, 51f), padBack = 9f, dialogue = "Dải lụa ánh trăng này dẫn lối về mọi vùng đất trong Fantasia." },
        new Entry { goName = "Vault_20_BlondeGreatswordElf", displayName = "Kỵ sĩ Đại Kiếm", fileName = "Vault_20_BlondeGreatswordElfSheet.png", prefix = "Vault20", grid = new Vector2(27f, 53f), padBack = 9f, dialogue = "Thanh đại kiếm băng lam luôn trực chiến bên trụ dịch chuyển." },
        new Entry { goName = "Vault_21_DarkShieldKnight", displayName = "Nữ hiệp Khiên Tím", fileName = "Vault_21_DarkShieldKnightSheet.png", prefix = "Vault21", grid = new Vector2(42f, 51f), padBack = 9f, dialogue = "Chiếc khiên pha lê này sẽ che chở mọi nhân sự nơi đây." },
        // Batch 3 — North Violet Bay row 2 (gy = 18.5) & flanks (gy = 10)
        new Entry { goName = "Vault_22_RedBlueGlassesCoat", displayName = "Nữ đặc vụ Kính Đỏ", fileName = "Vault_22_RedBlueGlassesCoatSheet.png", prefix = "Vault22", grid = new Vector2(20f, 18.5f), padFront = 5.5f, padBack = 7f, dialogue = "Hồ sơ nhân sự dự bị đã sẵn sàng, cứ điều động bất cứ khi nào cần." },
        new Entry { goName = "Vault_23_SilverDragonCoat", displayName = "Đội trưởng Rồng Vàng", fileName = "Vault_23_SilverDragonCoatSheet.png", prefix = "Vault23", grid = new Vector2(26f, 18.5f), padFront = 5.5f, padBack = 8f, dialogue = "Thanh huyết đao và áo khoác rồng vàng này luôn chờ lệnh xuất kích." },
        new Entry { goName = "Vault_24_ElfFlowerSwimmer", displayName = "Tiên nữ Bãi Biển", fileName = "Vault_24_ElfFlowerSwimmerSheet.png", prefix = "Vault24", grid = new Vector2(32f, 18.5f), padFront = 4.5f, padBack = 6f, dialogue = "Đang giữ chỗ ở đây, khi nào cần người ra bãi biển thì gọi nhé~" },
        new Entry { goName = "Vault_25_PinkCapeKnight", displayName = "Nữ kỵ sĩ Áo Choàng Đỏ", fileName = "Vault_25_PinkCapeKnightSheet.png", prefix = "Vault25", grid = new Vector2(38f, 18.5f), padFront = 6f, padBack = 7.5f, dialogue = "Thanh kiếm vàng của ta luôn sáng bóng chờ ngày ra trận." },
        new Entry { goName = "Vault_26_PinkWingDemon", displayName = "Nữ quỷ Cánh Hồng", fileName = "Vault_26_PinkWingDemonSheet.png", prefix = "Vault26", grid = new Vector2(44f, 18.5f), padFront = 5.5f, padBack = 6.5f, dialogue = "Đôi cánh dơi này hơi mỏi vì đợi lệnh rồi đấy nhé." },
        new Entry { goName = "Vault_27_MagentaHornFighter", displayName = "Nữ đấu sĩ Sừng Tím", fileName = "Vault_27_MagentaHornFighterSheet.png", prefix = "Vault27", grid = new Vector2(23f, 10f), padFront = 5.5f, padBack = 7f, dialogue = "Nếu cần một đấu sĩ cận chiến khỏe khoắn thì nhớ đến ta!" },
        new Entry { goName = "Vault_28_SilverBlueHornSamurai", displayName = "Samurai Sừng Xanh", fileName = "Vault_28_SilverBlueHornSamuraiSheet.png", prefix = "Vault28", grid = new Vector2(41f, 10f), padFront = 5.5f, padBack = 6f, dialogue = "Lưỡi kiếm băng sương luôn tĩnh lặng chờ một trận đấu xứng tầm." },
        // Batch 3 — South Jade Bay outer slots (clear of pillar (32,50), spawn (32,52), lanterns & urns)
        new Entry { goName = "Vault_29_SantaCapeGirl", displayName = "Thiếu nữ Giáng Sinh", fileName = "Vault_29_SantaCapeGirlSheet.png", prefix = "Vault29", grid = new Vector2(18f, 49f), padFront = 4.5f, padBack = 7f, dialogue = "Không khí ở Điện Lưu Trữ lúc nào cũng mát mẻ như mùa đông vậy!" },
        new Entry { goName = "Vault_30_VioletHornKnight", displayName = "Hiệp sĩ Sừng Đỏ", fileName = "Vault_30_VioletHornKnightSheet.png", prefix = "Vault30", grid = new Vector2(18f, 54.5f), padFront = 5.5f, padBack = 7f, dialogue = "Đại kiếm hắc thiết luôn sẵn sàng chém tan mọi chướng ngại." },
        new Entry { goName = "Vault_31_BlondeWrestler", displayName = "Đô vật Tóc Vàng", fileName = "Vault_31_BlondeWrestlerSheet.png", prefix = "Vault31", grid = new Vector2(23f, 55f), padFront = 5.5f, padBack = 7f, dialogue = "Muốn so găng ở Đấu trường? Gọi tôi bất cứ lúc nào!" },
        new Entry { goName = "Vault_32_BlueElfTrident", displayName = "Nữ elf Đinh Ba", fileName = "Vault_32_BlueElfTridentSheet.png", prefix = "Vault32", grid = new Vector2(37f, 54.5f), padFront = 5.5f, padBack = 8f, dialogue = "Cây đinh ba biển sâu này đang chờ ngày rời khỏi kho lưu trữ." },
        new Entry { goName = "Vault_33_BlackKunaiNinja", displayName = "Nữ ninja Kunai", fileName = "Vault_33_BlackKunaiNinjaSheet.png", prefix = "Vault33", grid = new Vector2(46f, 49f), padFront = 1f, padBack = 2.5f, dialogue = "Kunai trong tay luôn sẵn sàng trở về Mật Ẩn Thôn khi được gọi." },
        new Entry { goName = "Vault_34_BlondeDroneTech", displayName = "Kỹ sư Drone", fileName = "Vault_34_BlondeDroneTechSheet.png", prefix = "Vault34", grid = new Vector2(46f, 54.5f), padFront = 4.5f, padBack = 7f, dialogue = "Hệ thống drone hộ vệ đã nạp đầy pin, chờ nhiệm vụ mới!" },
        // Batch 4 — West Blue Bay (2x3 aligned rows with existing #6..#9)
        new Entry { goName = "Vault_35_RamHornMage", displayName = "Pháp sư Sừng Cừu", fileName = "Vault_35_RamHornMageSheet.png", prefix = "Vault35", grid = new Vector2(13f, 25f), padFront = 5.5f, padBack = 7f, dialogue = "Quyền trượng tử tinh này đang giữ gìn ma lực chờ ngày xuất hiện." },
        new Entry { goName = "Vault_36_IceTwinSwordDemon", displayName = "Song kiếm Băng Lam", fileName = "Vault_36_IceTwinSwordDemonSheet.png", prefix = "Vault36", grid = new Vector2(21f, 25f), padFront = 6f, padBack = 7f, dialogue = "Cặp trọng kiếm này nặng lắm đấy, nhớ gọi ta khi gặp đối thủ xứng tầm!" },
        new Entry { goName = "Vault_37_PurpleCyberSuit", displayName = "Chiến binh Áo Tím", fileName = "Vault_37_PurpleCyberSuitSheet.png", prefix = "Vault37", grid = new Vector2(13f, 34f), padFront = 5.5f, padBack = 7.5f, dialogue = "Giáp cơ động đã sẵn sàng, đang chờ lệnh phân công bản đồ." },
        new Entry { goName = "Vault_38_BlondeCapCommander", displayName = "Chỉ huy Đao Đỏ", fileName = "Vault_38_BlondeCapCommanderSheet.png", prefix = "Vault38", grid = new Vector2(21f, 34f), padFront = 5f, padBack = 7f, dialogue = "Sẵn sàng chỉ huy tuyến đầu ngay khi cậu mở khóa nhiệm vụ mới!" },
        new Entry { goName = "Vault_39_DragonTailAxe", displayName = "Chiến binh Đuôi Rồng", fileName = "Vault_39_DragonTailAxeSheet.png", prefix = "Vault39", grid = new Vector2(13f, 43f), padFront = 5f, padBack = 7f, dialogue = "Rìu chiến và chiếc đuôi rồng này hơi nóng tính đấy, cẩn thận nhé." },
        new Entry { goName = "Vault_40_WolfGirlTank", displayName = "Nữ Sói Hoang", fileName = "Vault_40_WolfGirlTankSheet.png", prefix = "Vault40", grid = new Vector2(21f, 43f), padFront = 3.5f, padBack = 7f, dialogue = "Gừ... Khi nào ra khỏi đây cho tôi chạy nhảy trong rừng với nhé!" },
        // Batch 4 — North Violet Bay back row (gy = 10, flanking #27 at 23 & #28 at 41)
        new Entry { goName = "Vault_41_BunnyWaitress", displayName = "Phục vụ Tai Thỏ", fileName = "Vault_41_BunnyWaitressSheet.png", prefix = "Vault41", grid = new Vector2(17f, 10f), padFront = 2.5f, padBack = 2.5f, dialogue = "Quý khách có muốn dùng một ly giải khát trong lúc duyệt nhân sự không?" },
        new Entry { goName = "Vault_42_CentipedeBeastGirl", displayName = "Nữ chủ Rết Khổng Lồ", fileName = "Vault_42_CentipedeBeastGirlSheet.png", prefix = "Vault42", grid = new Vector2(29f, 10f), padFront = 2.5f, padBack = 3.5f, dialogue = "Đừng ngại bạn đồng hành nhiều chân của ta, nó ngoan lắm đấy." },
        new Entry { goName = "Vault_43_RedDemonSpearQueen", displayName = "Nữ vương Thương Đỏ", fileName = "Vault_43_RedDemonSpearQueenSheet.png", prefix = "Vault43", grid = new Vector2(32f, 10f), padFront = 3f, padBack = 4.5f, dialogue = "Ta tạm ngự tại chính bắc Điện Lưu Trữ cho đến khi Quỷ Giới gọi tên." },
        new Entry { goName = "Vault_44_WhiteFoxArcher", displayName = "Xạ thủ Cáo Tuyết", fileName = "Vault_44_WhiteFoxArcherSheet.png", prefix = "Vault44", grid = new Vector2(35f, 10f), padFront = 3.5f, padBack = 9.5f, dialogue = "Mũi tên lông vũ này sẽ bảo vệ đội hình từ xa ngay khi có lệnh." },
        new Entry { goName = "Vault_45_NavyMikoArcher", displayName = "Miko Cung Thủ", fileName = "Vault_45_NavyMikoArcherSheet.png", prefix = "Vault45", grid = new Vector2(47f, 10f), padFront = 4.5f, padBack = 10.5f, dialogue = "Nếu Đền Thờ Miko cần thêm người canh giữ, tôi luôn sẵn lòng đến ngay." },
        // Batch 5 — Outer North Marble Terrace (gy = 5.5, clear of crystals at (14,6) & (50,6))
        new Entry { goName = "Vault_46_PurpleScytheGlasses", displayName = "Sát thủ Lưỡi Liềm", fileName = "Vault_46_PurpleScytheGlassesSheet.png", prefix = "Vault46", grid = new Vector2(20f, 5.5f), padFront = 4.5f, padBack = 10f, dialogue = "Lưỡi liềm này luôn bén sẵn sàng chờ mệnh lệnh mới tại khu lưu trữ." },
        new Entry { goName = "Vault_47_FoxFisherGirl", displayName = "Ngư phủ Hồ Ly", fileName = "Vault_47_FoxFisherGirlSheet.png", prefix = "Vault47", grid = new Vector2(26f, 5.5f), padFront = 4.5f, padBack = 9.5f, dialogue = "Hôm nay câu được cả xô bạch tuộc đây, khi nào ra biển chơi nào?" },
        new Entry { goName = "Vault_48_CheckeredFlagQueen", displayName = "Nữ hoàng Cờ Đua", fileName = "Vault_48_CheckeredFlagQueenSheet.png", prefix = "Vault48", grid = new Vector2(32f, 5.5f), padFront = 4f, padBack = 10.5f, dialogue = "Khi nào mở đường đua mới trong Fantasia nhớ gọi tôi phất cờ xuất phát nhé!" },
        new Entry { goName = "Vault_49_PinkWingPistolDemon", displayName = "Nữ quỷ Xạ Thủ", fileName = "Vault_49_PinkWingPistolDemonSheet.png", prefix = "Vault49", grid = new Vector2(38f, 5.5f), padFront = 3.5f, padBack = 10f, dialogue = "Đạn đã lên nòng rồi đây, khi nào cần chi viện ở Quỷ Giới cứ gọi!" },
        new Entry { goName = "Vault_50_DragonTavernMaid", displayName = "Quản quán Đuôi Rồng", fileName = "Vault_50_DragonTavernMaidSheet.png", prefix = "Vault50", grid = new Vector2(44f, 5.5f), padFront = 5.5f, padBack = 10.5f, dialogue = "Làm một vại bia lạnh rồi chọn nhân sự cho bản đồ tiếp theo nhé!" },
        // Batch 5 — Outer East Marble Gallery (gx = 59.5, clear of lanterns & East Gold Bay)
        new Entry { goName = "Vault_51_SailorChainsawGirl", displayName = "Nữ sinh Cưa Máy", fileName = "Vault_51_SailorChainsawGirlSheet.png", prefix = "Vault51", grid = new Vector2(59.5f, 28f), padFront = 6.5f, padBack = 10f, dialogue = "Đồ nghề dọn dẹp rừng rậm của tớ nổ máy sẵn rồi đấy!" },
        new Entry { goName = "Vault_52_MaskedRibbonHero", displayName = "Nữ hiệp Dải Băng", fileName = "Vault_52_MaskedRibbonHeroSheet.png", prefix = "Vault52", grid = new Vector2(59.5f, 34f), padFront = 4f, padBack = 10f, dialogue = "Công lý luôn chờ đợi ở hành lang phía đông Điện Lưu Trữ!" },
        new Entry { goName = "Vault_53_SantaCandyCaneGirl", displayName = "Cô gái Kẹo Giáng Sinh", fileName = "Vault_53_SantaCandyCaneGirlSheet.png", prefix = "Vault53", grid = new Vector2(59.5f, 40f), padFront = 3.5f, padBack = 9.5f, dialogue = "Gậy kẹo ngọt này hợp với Rừng Băng Giá lắm đúng không?" },
        new Entry { goName = "Vault_54_CrimsonLabCoat", displayName = "Nhà khoa học Tóc Đỏ", fileName = "Vault_54_CrimsonLabCoatSheet.png", prefix = "Vault54", grid = new Vector2(59.5f, 46f), padFront = 4f, padBack = 9.5f, dialogue = "Đang thống kê lại dữ liệu toàn bộ nhân vật dự bị trong đại sảnh." },
        // Batch 5 — Outer South Marble Terrace (gy = 59.5, below Teleport Pillar)
        new Entry { goName = "Vault_55_JellyfishBeachGirl", displayName = "Tiên nữ Sứa Biển", fileName = "Vault_55_JellyfishBeachGirlSheet.png", prefix = "Vault55", grid = new Vector2(20f, 59.5f), padFront = 3f, padBack = 9.5f, dialogue = "Đôi sứa phát sáng của em rất nhớ làn nước ấm của Bãi Biển Thiên Đường." },
        new Entry { goName = "Vault_56_ReindeerTreeGirl", displayName = "Tuần lộc Noel", fileName = "Vault_56_ReindeerTreeGirlSheet.png", prefix = "Vault56", grid = new Vector2(28f, 59.5f), padFront = 3.5f, padBack = 9f, dialogue = "Cây thông Noel đã sẵn sàng mang không khí lễ hội đến bất cứ map nào!" },
        new Entry { goName = "Vault_57_OiranKimonoLady", displayName = "Kỹ nữ Kimono Tím", fileName = "Vault_57_OiranKimonoLadySheet.png", prefix = "Vault57", grid = new Vector2(36f, 59.5f), padFront = 3.5f, padBack = 8.5f, dialogue = "Ánh hoa anh đào nơi xứ Nhật hẳn sẽ rất hợp với bộ kimono này." },
        new Entry { goName = "Vault_58_GogglesDesertGirl", displayName = "Thợ săn Sa Mạc", fileName = "Vault_58_GogglesDesertGirlSheet.png", prefix = "Vault58", grid = new Vector2(44f, 59.5f), padFront = 5f, padBack = 9.5f, dialogue = "Kính chống cát đã sẵn sàng — khi nào mở vùng đất mới cứ dẫn đường nhé!" },
        // Batch 6 — Outer West Marble Gallery (gx = 4.5, clear of lanterns & West Blue Bay)
        new Entry { goName = "Vault_59_SproutSpiritNinja", displayName = "Ninja Tinh Linh Mầm", fileName = "Vault_59_SproutSpiritNinjaSheet.png", prefix = "Vault59", grid = new Vector2(4.5f, 16f), padFront = 5.5f, padBack = 10f, dialogue = "Hai bé tinh linh mầm này sẽ canh chừng quanh hành lang phía tây." },
        new Entry { goName = "Vault_60_OliveGlaiveKnight", displayName = "Chiến binh Trường Đao", fileName = "Vault_60_OliveGlaiveKnightSheet.png", prefix = "Vault60", grid = new Vector2(4.5f, 22f), padFront = 4.5f, padBack = 10f, dialogue = "Trường đao đã mài sắc, khi nào cần giữ cửa cứ gọi ta." },
        new Entry { goName = "Vault_61_DualCannonMaid", displayName = "Pháo thủ Súng Đôi", fileName = "Vault_61_DualCannonMaidSheet.png", prefix = "Vault61", grid = new Vector2(4.5f, 28f), padFront = 4.5f, padBack = 10f, dialogue = "Hai khẩu pháo vai đã nạp năng lượng đầy đủ rồi đấy!" },
        new Entry { goName = "Vault_62_RedCyberGlasses", displayName = "Đặc vụ Giáp Đỏ", fileName = "Vault_62_RedCyberGlassesSheet.png", prefix = "Vault62", grid = new Vector2(4.5f, 34f), padFront = 4f, padBack = 9.5f, dialogue = "Cảm biến chiến thuật hoạt động ổn định tại Điện Lưu Trữ." },
        new Entry { goName = "Vault_63_RedDemonHalberd", displayName = "Nữ quỷ Đại Phủ", fileName = "Vault_63_RedDemonHalberdSheet.png", prefix = "Vault63", grid = new Vector2(4.5f, 40f), padFront = 6.5f, padBack = 9f, dialogue = "Thanh đại phủ này nóng lòng muốn trở về Quỷ Giới lắm rồi!" },
        new Entry { goName = "Vault_64_BlondeGoldCapeLady", displayName = "Nữ tước Áo Choàng Đen", fileName = "Vault_64_BlondeGoldCapeLadySheet.png", prefix = "Vault64", grid = new Vector2(4.5f, 46f), padFront = 7f, padBack = 8f, dialogue = "Thật thanh lịch khi dừng chân ở đại sảnh đá cẩm thạch này." },
        new Entry { goName = "Vault_65_PurpleOniPipe", displayName = "Oni Tẩu Thuốc", fileName = "Vault_65_PurpleOniPipeSheet.png", prefix = "Vault65", grid = new Vector2(4.5f, 52f), padFront = 8f, padBack = 10f, dialogue = "Làm một hơi tẩu ngắm bầu trời lưu trữ cũng thư thái ghê chứ~" },
        // Batch 6 — Outer East Gallery remaining slots (gx = 59.5)
        new Entry { goName = "Vault_66_TealDualPistol", displayName = "Xạ thủ Song Súng", fileName = "Vault_66_TealDualPistolSheet.png", prefix = "Vault66", grid = new Vector2(59.5f, 16f), padFront = 8.5f, padBack = 10f, dialogue = "Hai khẩu súng bạc này luôn theo sát lệnh điều động của cậu." },
        new Entry { goName = "Vault_67_BlondeRedCapeHero", displayName = "Nữ siêu nhân Áo Đỏ", fileName = "Vault_67_BlondeRedCapeHeroSheet.png", prefix = "Vault67", grid = new Vector2(59.5f, 22f), padFront = 11f, padBack = 10.5f, dialogue = "Bất cứ khi nào thế giới cần người giải cứu, cứ bấm chuông gọi nhé!" },
        new Entry { goName = "Vault_68_NavyClawTailcoat", displayName = "Sát thủ Vuốt Thép", fileName = "Vault_68_NavyClawTailcoatSheet.png", prefix = "Vault68", grid = new Vector2(59.5f, 52f), padFront = 5f, padBack = 6f, dialogue = "Móng vuốt bạc lặng lẽ trực chiến tại góc đông nam." },
        // Batch 6 — Outer Marble Corner Courts
        new Entry { goName = "Vault_69_PinkRoninHat", displayName = "Lãng khách Nón Lá", fileName = "Vault_69_PinkRoninHatSheet.png", prefix = "Vault69", grid = new Vector2(11f, 13f), padFront = 5f, padBack = 6f, dialogue = "Dưới vành nón lá này là kiếm khí chờ ngày du ngoạn xứ hoa anh đào." },
        new Entry { goName = "Vault_70_SilverRedRibbon", displayName = "Chiến cơ Tóc Bạc", fileName = "Vault_70_SilverRedRibbonSheet.png", prefix = "Vault70", grid = new Vector2(53f, 13f), padFront = 5f, padBack = 6f, dialogue = "Tôi luôn giữ vị trí sẵn sàng ở tiền sảnh đông bắc." },
        new Entry { goName = "Vault_71_BrownTwinSword", displayName = "Song kiếm Xích Bích", fileName = "Vault_71_BrownTwinSwordSheet.png", prefix = "Vault71", grid = new Vector2(11f, 53f), padFront = 5f, padBack = 6f, dialogue = "Hai lưỡi kiếm đỏ và bạc đã chuẩn bị xong, chờ xuất phát!" },
        // Batch 7 — Expanded 88x88 North Grand Marble Wing (gy = 9, direct 88x88 coords)
        new Entry { goName = "Vault_72_PurpleFlameArcher", displayName = "Cung thủ Ma Hỏa", fileName = "Vault_72_PurpleFlameArcherSheet.png", prefix = "Vault72", grid = new Vector2(18f, 9f), padFront = 7f, padBack = 9.5f, isOuter88 = true, dialogue = "Ngọn lửa tím này luôn sẵn sàng dẫn đường cho mũi tên đêm." },
        new Entry { goName = "Vault_73_CyberBladeGunner", displayName = "Kiếm Xạ Cơ Giáp", fileName = "Vault_73_CyberBladeGunnerSheet.png", prefix = "Vault73", grid = new Vector2(25f, 9f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Cả kiếm katana lẫn súng năng lượng đều đang ở trạng thái tốt nhất." },
        new Entry { goName = "Vault_74_CrimsonBatNoble", displayName = "Quý tộc Dơi Đỏ", fileName = "Vault_74_CrimsonBatNobleSheet.png", prefix = "Vault74", grid = new Vector2(32f, 9f), padFront = 7f, padBack = 8f, isOuter88 = true, dialogue = "Đại sảnh mở rộng này thật xứng tầm làm nơi nghỉ ngơi cho quý tộc." },
        new Entry { goName = "Vault_75_NavyWhiteAxeGirl", displayName = "Nữ chiến rìu Bạch Y", fileName = "Vault_75_NavyWhiteAxeGirlSheet.png", prefix = "Vault75", grid = new Vector2(39f, 9f), padFront = 10f, padBack = 12f, isOuter88 = true, dialogue = "Cây chiến rìu này có thể chẻ đôi mọi chướng ngại khi cần!" },
        new Entry { goName = "Vault_76_CrimsonDaggerDemon", displayName = "Thích khách Sừng Đỏ", fileName = "Vault_76_CrimsonDaggerDemonSheet.png", prefix = "Vault76", grid = new Vector2(46f, 9f), padFront = 7.5f, padBack = 8.5f, isOuter88 = true, dialogue = "Cặp dao găm đã tẩm sẵn ma lực tại hành lang phía bắc." },
        new Entry { goName = "Vault_77_OrangeCyberAgent", displayName = "Đặc vụ Tóc Cam", fileName = "Vault_77_OrangeCyberAgentSheet.png", prefix = "Vault77", grid = new Vector2(53f, 9f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Đang giữ liên lạc sẵn sàng với mọi cổng dịch chuyển trong đại sảnh." },
        new Entry { goName = "Vault_78_MechaWingAxeGirl", displayName = "Cơ giáp Cánh Băng", fileName = "Vault_78_MechaWingAxeGirlSheet.png", prefix = "Vault78", grid = new Vector2(60f, 9f), padFront = 10f, padBack = 12.5f, isOuter88 = true, dialogue = "Bộ cánh đẩy và đại phủ băng lam sẵn sàng cất cánh!" },
        new Entry { goName = "Vault_79_GreenArmorRedSword", displayName = "Kỵ sĩ Kiếm Đỏ", fileName = "Vault_79_GreenArmorRedSwordSheet.png", prefix = "Vault79", grid = new Vector2(67f, 9f), padFront = 12f, padBack = 13.5f, isOuter88 = true, dialogue = "Lưỡi kiếm đỏ rực này luôn hướng về phía vinh quang." },
        // Batch 7 — Expanded 88x88 South Grand Marble Wing (gy = 79, direct 88x88 coords)
        new Entry { goName = "Vault_80_PinkDrillSpearGirl", displayName = "Kỵ binh Thương Xoáy", fileName = "Vault_80_PinkDrillSpearGirlSheet.png", prefix = "Vault80", grid = new Vector2(20f, 79f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Cây thương bạc này sẵn sàng xung phong mở đường!" },
        new Entry { goName = "Vault_81_MechaJetPilot", displayName = "Phi công Phản Lực", fileName = "Vault_81_MechaJetPilotSheet.png", prefix = "Vault81", grid = new Vector2(28f, 79f), padFront = 3.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Động cơ phản lực đã kiểm tra xong, xin mời cấp lệnh bay!" },
        new Entry { goName = "Vault_82_IceHairKatanaLady", displayName = "Kiếm sĩ Tóc Lam", fileName = "Vault_82_IceHairKatanaLadySheet.png", prefix = "Vault82", grid = new Vector2(36f, 79f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Lặng lẽ đứng gác phía nam điện đá cẩm thạch." },
        new Entry { goName = "Vault_83_SantaGunnerBikini", displayName = "Xạ thủ Giáng Sinh", fileName = "Vault_83_SantaGunnerBikiniSheet.png", prefix = "Vault83", grid = new Vector2(44f, 79f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Khẩu pháo quà tặng đã nạp đầy pháo hoa mừng lễ hội!" },
        new Entry { goName = "Vault_84_CrimsonAdmiralSword", displayName = "Đô đốc Kiếm Đỏ", fileName = "Vault_84_CrimsonAdmiralSwordSheet.png", prefix = "Vault84", grid = new Vector2(52f, 79f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Hạm đội lưu trữ luôn giữ đội hình nghiêm chỉnh chờ lệnh tổng tư lệnh." },
        new Entry { goName = "Vault_85_PinkBeretScythe", displayName = "Nữ họa sĩ Lưỡi Liềm", fileName = "Vault_85_PinkBeretScytheSheet.png", prefix = "Vault85", grid = new Vector2(60f, 79f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Không gian mới rộng mênh mông thế này tha hồ phác thảo bản đồ!" },
        new Entry { goName = "Vault_86_BioLabInjector", displayName = "Bác sĩ Sinh Hóa", fileName = "Vault_86_BioLabInjectorSheet.png", prefix = "Vault86", grid = new Vector2(68f, 79f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Cần thuốc tăng lực hay hồi phục cho cả đội thì cứ ghé quầy của tôi nhé~" },
        // Batch 8 — Expanded 88x88 West Grand Marble Wing (gx = 8, direct 88x88 coords)
        new Entry { goName = "Vault_87_PurpleOniKanabo", displayName = "Nữ Oni Trùy Tím", fileName = "Vault_87_PurpleOniKanaboSheet.png", prefix = "Vault87", grid = new Vector2(8f, 22f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Cây trùy tím này nặng phết đấy, cẩn thận đừng đụng vào!" },
        new Entry { goName = "Vault_88_CyberMaskTwinTail", displayName = "Nữ hacker Khẩu Trang", fileName = "Vault_88_CyberMaskTwinTailSheet.png", prefix = "Vault88", grid = new Vector2(8f, 30f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Hệ thống tường lửa quanh kho lưu trữ vẫn an toàn tuyệt đối." },
        new Entry { goName = "Vault_89_CyanMechaKnight", displayName = "Chiến cơ Thanh Lam", fileName = "Vault_89_CyanMechaKnightSheet.png", prefix = "Vault89", grid = new Vector2(8f, 38f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Giáp thanh lam đã hiệu chuẩn xong, sẵn sàng hộ tống!" },
        new Entry { goName = "Vault_90_FloatingSwordMaid", displayName = "Nữ hầu Song Kiếm Hoa", fileName = "Vault_90_FloatingSwordMaidSheet.png", prefix = "Vault90", grid = new Vector2(8f, 46f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Hai thanh kiếm hoa bay quanh giúp tôi dọn dẹp lẫn bảo vệ chủ nhân." },
        new Entry { goName = "Vault_91_FireScarfBrawler", displayName = "Hỏa quyền Khăn Đỏ", fileName = "Vault_91_FireScarfBrawlerSheet.png", prefix = "Vault91", grid = new Vector2(8f, 54f), padFront = 4.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Nắm đấm lửa luôn nóng hổi chờ ngày ra đấu trường!" },
        new Entry { goName = "Vault_92_GiantShurikenGirl", displayName = "Kunoichi Đại Phi Tiêu", fileName = "Vault_92_GiantShurikenGirlSheet.png", prefix = "Vault92", grid = new Vector2(8f, 62f), padFront = 5.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Phi tiêu bốn cánh sau lưng sẵn sàng phóng đi bất cứ lúc nào." },
        // Batch 8 — Expanded 88x88 East Grand Marble Wing (gx = 80, direct 88x88 coords)
        new Entry { goName = "Vault_93_PinkCapTwinSickle", displayName = "Thích khách Song Liềm", fileName = "Vault_93_PinkCapTwinSickleSheet.png", prefix = "Vault93", grid = new Vector2(80f, 22f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Cặp liềm đỏ này nhanh lắm, có việc gì gấp cứ ới nhé~" },
        new Entry { goName = "Vault_94_PinkNunTome", displayName = "Nữ tu Sách Thánh", fileName = "Vault_94_PinkNunTomeSheet.png", prefix = "Vault94", grid = new Vector2(80f, 30f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Cầu chúc bình an cho toàn bộ những người bạn đang nghỉ nơi Điện Lưu Trữ." },
        new Entry { goName = "Vault_95_BikerJacketKatana", displayName = "Kiếm khách Áo Da", fileName = "Vault_95_BikerJacketKatanaSheet.png", prefix = "Vault95", grid = new Vector2(80f, 38f), padFront = 4.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Đang đợi kèo tỉ thí mới ở khu hành lang đông đây." },
        new Entry { goName = "Vault_96_GoldPistolDetective", displayName = "Thám tử Súng Vàng", fileName = "Vault_96_GoldPistolDetectiveSheet.png", prefix = "Vault96", grid = new Vector2(80f, 46f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Hồ sơ của cả 98 nhân sự dự bị đều nằm gọn trong tay tôi rồi." },
        new Entry { goName = "Vault_97_TrenchCoffeeMedic", displayName = "Điều tra viên Cà Phê", fileName = "Vault_97_TrenchCoffeeMedicSheet.png", prefix = "Vault97", grid = new Vector2(80f, 54f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Cà phê nóng và ống tiêm hồi sức luôn mang theo bên mình nhé!" },
        new Entry { goName = "Vault_98_SageKimonoLady", displayName = "Mỹ nhân Kimono Trắng", fileName = "Vault_98_SageKimonoLadySheet.png", prefix = "Vault98", grid = new Vector2(80f, 62f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Không khí thanh tịnh ở đây khiến lòng người nhẹ nhõm thật." },
        // Batch 9 — Expanded 88x88 North Grand Wing Row 2 (gy = 13.5, direct 88x88 coords)
        new Entry { goName = "Vault_99_CrystalGolemFighter", displayName = "Chiến binh Tinh Thạch", fileName = "Vault_99_CrystalGolemFighterSheet.png", prefix = "Vault99", grid = new Vector2(18f, 13.5f), padFront = 5f, padBack = 7f, isOuter88 = true, dialogue = "Nắm đấm tinh thạch băng và lưỡi kiếm pha lê đã sẵn sàng xung trận!" },
        new Entry { goName = "Vault_100_BlueAlienDroneQueen", displayName = "Chỉ huy Drone Bọ", fileName = "Vault_100_BlueAlienDroneQueenSheet.png", prefix = "Vault100", grid = new Vector2(25f, 13.5f), padFront = 6.5f, padBack = 7f, isOuter88 = true, dialogue = "Đàn drone cơ giới luôn lượn quanh bảo vệ toàn bộ Điện Lưu Trữ." },
        new Entry { goName = "Vault_101_DualSaberValkyrie", displayName = "Song kiếm Ánh Sáng", fileName = "Vault_101_DualSaberValkyrieSheet.png", prefix = "Vault101", grid = new Vector2(32f, 13.5f), padFront = 5.5f, padBack = 6f, isOuter88 = true, dialogue = "Cặp kiếm năng lượng lam sáng sẵn sàng chẻ đôi bóng tối." },
        new Entry { goName = "Vault_102_BlueScouterGunner", displayName = "Xạ thủ Kính Đơn", fileName = "Vault_102_BlueScouterGunnerSheet.png", prefix = "Vault102", grid = new Vector2(39f, 13.5f), padFront = 6.5f, padBack = 8f, isOuter88 = true, dialogue = "Kính ngắm điện tử đã khóa mục tiêu ở khoảng cách 500 mét." },
        new Entry { goName = "Vault_103_BlondeOniBiker", displayName = "Nữ Oni Chùy Sắt", fileName = "Vault_103_BlondeOniBikerSheet.png", prefix = "Vault103", grid = new Vector2(46f, 13.5f), padFront = 5.5f, padBack = 7f, isOuter88 = true, dialogue = "Muốn thử xem cây chùy gai này nặng bao nhiêu không?" },
        new Entry { goName = "Vault_104_CatEarDJGirl", displayName = "Cô gái Tai Mèo DJ", fileName = "Vault_104_CatEarDJGirlSheet.png", prefix = "Vault104", grid = new Vector2(53f, 13.5f), padFront = 6.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Tai nghe sẵn nhạc sôi động rồi — khi nào mở tiệc nhớ gọi tớ nha!" },
        new Entry { goName = "Vault_105_CrimsonStaffWarrior", displayName = "Nữ tướng Trường Côn", fileName = "Vault_105_CrimsonStaffWarriorSheet.png", prefix = "Vault105", grid = new Vector2(60f, 13.5f), padFront = 6.5f, padBack = 6f, isOuter88 = true, dialogue = "Trường côn bọc vàng này là vũ khí ưa thích nhất của ta." },
        new Entry { goName = "Vault_106_TigerTailOniSamurai", displayName = "Oni Hổ Bạch Y", fileName = "Vault_106_TigerTailOniSamuraiSheet.png", prefix = "Vault106", grid = new Vector2(67f, 13.5f), padFront = 5.5f, padBack = 6f, isOuter88 = true, dialogue = "Đuôi hổ trắng và giáp sừng đỏ đang chờ dịp trổ tài ở xứ Anh Đào!" },
        // Batch 9 — Expanded 88x88 South Grand Wing Row 2 (gy = 75.2, direct 88x88 coords)
        new Entry { goName = "Vault_107_PurpleTentacleHammer", displayName = "Nữ quỷ Búa Tạ", fileName = "Vault_107_PurpleTentacleHammerSheet.png", prefix = "Vault107", grid = new Vector2(20f, 75.2f), padFront = 8.5f, padBack = 6.5f, isOuter88 = true, dialogue = "Đừng lo mấy luồng năng lượng tím này nhé, chúng chỉ phụ ta giữ chiếc búa khổng lồ thôi." },
        new Entry { goName = "Vault_108_SportyTowelGirl", displayName = "Vận động viên Tóc Đỏ", fileName = "Vault_108_SportyTowelGirlSheet.png", prefix = "Vault108", grid = new Vector2(28f, 75.2f), padFront = 5f, padBack = 5.5f, isOuter88 = true, dialogue = "Tập luyện xong ra Bãi Biển Thiên Đường thư giãn thì tuyệt vời!" },
        new Entry { goName = "Vault_109_ChakramBeachDancer", displayName = "Vũ nữ Song Luân", fileName = "Vault_109_ChakramBeachDancerSheet.png", prefix = "Vault109", grid = new Vector2(36f, 75.2f), padFront = 7.5f, padBack = 6.5f, isOuter88 = true, dialogue = "Hai chiếc vòng lửa này xoay nhanh theo từng bước nhảy mùa hè." },
        new Entry { goName = "Vault_110_BlondeCheerPomPom", displayName = "Cổ động viên Tóc Vàng", fileName = "Vault_110_BlondeCheerPomPomSheet.png", prefix = "Vault110", grid = new Vector2(44f, 75.2f), padFront = 4f, padBack = 4.5f, isOuter88 = true, dialogue = "Cố lên nào! Đội quân Điện Lưu Trữ luôn ủng hộ cậu!" },
        new Entry { goName = "Vault_111_CyborgBrownBrawler", displayName = "Nữ đấu sĩ Cơ Giới", fileName = "Vault_111_CyborgBrownBrawlerSheet.png", prefix = "Vault111", grid = new Vector2(52f, 75.2f), padFront = 7.5f, padBack = 6.5f, isOuter88 = true, dialogue = "Đôi găng thép đã chỉnh lực xong, sẵn sàng so tài!" },
        new Entry { goName = "Vault_112_WhiteScarfKunoichi", displayName = "Kunoichi Khăn Tím", fileName = "Vault_112_WhiteScarfKunoichiSheet.png", prefix = "Vault112", grid = new Vector2(60f, 75.2f), padFront = 7.5f, padBack = 8.5f, isOuter88 = true, dialogue = "Nhẫn thuật bạch y nhanh như gió — chờ lệnh từ Làng Ninja!" },
        new Entry { goName = "Vault_113_BlueFlameDarkElf", displayName = "Tiên nữ Hỏa Lam", fileName = "Vault_113_BlueFlameDarkElfSheet.png", prefix = "Vault113", grid = new Vector2(68f, 75.2f), padFront = 4.5f, padBack = 4.5f, isOuter88 = true, dialogue = "Ngọn lửa xanh lam quanh ta không đốt cháy đồng đội đâu, yên tâm nhé." },
        // Batch 10 — Expanded 88x88 North Outer Promenade (gy = 4.5, clear of crystals at x=18,70)
        new Entry { goName = "Vault_114_SkyBlueCyberSuit", displayName = "Tiên nữ Lam Bướm", fileName = "Vault_114_SkyBlueCyberSuitSheet.png", prefix = "Vault114", grid = new Vector2(23f, 4.5f), padFront = 7.5f, padBack = 8f, isOuter88 = true, dialogue = "Đôi cánh bướm trắng trên tóc giúp tôi giữ thăng bằng cực tốt!" },
        new Entry { goName = "Vault_115_DarkGreenAdmiral", displayName = "Nữ chỉ huy Bạch Bào", fileName = "Vault_115_DarkGreenAdmiralSheet.png", prefix = "Vault115", grid = new Vector2(29f, 4.5f), padFront = 5f, padBack = 5f, isOuter88 = true, dialogue = "Đứng tại hàng đầu phía bắc để điểm danh toàn bộ quân đoàn lưu trữ." },
        new Entry { goName = "Vault_116_IceRibbonElf", displayName = "Tinh linh Nơ Băng", fileName = "Vault_116_IceRibbonElfSheet.png", prefix = "Vault116", grid = new Vector2(35f, 4.5f), padFront = 4.5f, padBack = 4f, isOuter88 = true, dialogue = "Hơi lạnh băng sương quanh sảnh đá cẩm thạch này hợp với tôi quá!" },
        new Entry { goName = "Vault_117_CrimsonSpearMonk", displayName = "Thương thủ Tóc Đỏ", fileName = "Vault_117_CrimsonSpearMonkSheet.png", prefix = "Vault117", grid = new Vector2(41f, 4.5f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Khi nào mở cửa sang Trung Nguyên Cổ Đại nhớ cho tôi đi cùng nhé." },
        new Entry { goName = "Vault_118_BrownHairFighter", displayName = "Chiến binh Nâu Bạch", fileName = "Vault_118_BrownHairFighterSheet.png", prefix = "Vault118", grid = new Vector2(47f, 4.5f), padFront = 5f, padBack = 4.5f, isOuter88 = true, dialogue = "Giáp nhẹ linh hoạt, sẵn sàng làm tiên phong mọi lúc." },
        new Entry { goName = "Vault_119_WhiteArmorGreatsword", displayName = "Kỵ sĩ Trọng Kiếm", fileName = "Vault_119_WhiteArmorGreatswordSheet.png", prefix = "Vault119", grid = new Vector2(53f, 4.5f), padFront = 8f, padBack = 8f, isOuter88 = true, dialogue = "Lưỡi trọng kiếm lam ánh thép này đã bảo vệ bao nhiêu trận chiến." },
        new Entry { goName = "Vault_120_BlondeRedMace", displayName = "Đấu sĩ Chùy Nặng", fileName = "Vault_120_BlondeRedMaceSheet.png", prefix = "Vault120", grid = new Vector2(59f, 4.5f), padFront = 6f, padBack = 6.5f, isOuter88 = true, dialogue = "Chiếc chùy cơ khí này đập nát giáp nặng chỉ bằng một cú!" },
        new Entry { goName = "Vault_121_SantaSackGlasses", displayName = "Tuần lộc Túi Quà", fileName = "Vault_121_SantaSackGlassesSheet.png", prefix = "Vault121", grid = new Vector2(65f, 4.5f), padFront = 8.5f, padBack = 7.5f, isOuter88 = true, dialogue = "Trong túi quà lớn này đầy ắp trang bị dự phòng cho cả đội đấy~" },
        // Batch 10 — Expanded 88x88 South Outer Promenade (gy = 83.5, clear of crystals at x=18,70)
        new Entry { goName = "Vault_122_PurpleShortDagger", displayName = "Sát thủ Tóc Tím", fileName = "Vault_122_PurpleShortDaggerSheet.png", prefix = "Vault122", grid = new Vector2(23f, 83.5f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Dao găm nhỏ nhưng ra đòn nhanh và chính xác lắm đấy." },
        new Entry { goName = "Vault_123_SilverGoldKatana", displayName = "Kiếm sĩ Giáp Vàng", fileName = "Vault_123_SilverGoldKatanaSheet.png", prefix = "Vault123", grid = new Vector2(30f, 83.5f), padFront = 4.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Dải khăn xanh ngọc và đôi găng vàng là dấu ấn của riêng tôi." },
        new Entry { goName = "Vault_124_NavyWhipOfficer", displayName = "Sĩ quan Roi Da", fileName = "Vault_124_NavyWhipOfficerSheet.png", prefix = "Vault124", grid = new Vector2(37f, 83.5f), padFront = 4f, padBack = 6f, isOuter88 = true, dialogue = "Tất cả nhân sự dự bị giữ đúng hàng lối nhé!" },
        new Entry { goName = "Vault_125_PastelBladeCyber", displayName = "Đặc vụ Cầu Vồng", fileName = "Vault_125_PastelBladeCyberSheet.png", prefix = "Vault125", grid = new Vector2(44f, 83.5f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Thanh đao ánh hồng này vừa đẹp mắt vừa cực kỳ sắc bén." },
        new Entry { goName = "Vault_126_BlondeBlueKatana", displayName = "Kiếm khách Lam Bạch", fileName = "Vault_126_BlondeBlueKatanaSheet.png", prefix = "Vault126", grid = new Vector2(51f, 83.5f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Song kiếm luôn tĩnh lặng chờ ngày được triệu hồi ra trận." },
        new Entry { goName = "Vault_127_PinkBunnyElf", displayName = "Thỏ ngọc Tai Hồng", fileName = "Vault_127_PinkBunnyElfSheet.png", prefix = "Vault127", grid = new Vector2(58f, 83.5f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Đôi tai hồng này nghe thấy hết tiếng bước chân từ phía trụ dịch chuyển!" },
        new Entry { goName = "Vault_128_RedDemonHeartSpear", displayName = "Nữ hầu Quỷ Đỏ", fileName = "Vault_128_RedDemonHeartSpearSheet.png", prefix = "Vault128", grid = new Vector2(65f, 83.5f), padFront = 4f, padBack = 6f, isOuter88 = true, dialogue = "Cây thương hình trái tim này sẵn sàng phục vụ ở Quỷ Giới bất cứ lúc nào." },
        // Batch 11 — Expanded 88x88 West Outer Inner Column (gx = 12.5, direct 88x88 coords; 6 Ninja Village duplicates skipped)
        new Entry { goName = "Vault_129_BunnyHelmetRifle", displayName = "Xạ thủ Tai Thỏ", fileName = "Vault_129_BunnyHelmetRifleSheet.png", prefix = "Vault129", grid = new Vector2(12.5f, 22f), padFront = 4.5f, padBack = 5.5f, isOuter88 = true, dialogue = "Khẩu súng trường năng lượng lam đã hiệu chỉnh tầm bắn." },
        new Entry { goName = "Vault_130_PurpleSuitKatana", displayName = "Kunoichi Áo Tím", fileName = "Vault_130_PurpleSuitKatanaSheet.png", prefix = "Vault130", grid = new Vector2(12.5f, 29f), padFront = 5f, padBack = 5f, isOuter88 = true, dialogue = "Bộ giáp tím này nhẹ nhàng và rất dễ di chuyển trong đêm." },
        new Entry { goName = "Vault_131_BlackWhiteHairKatana", displayName = "Song sắc Kiếm Sĩ", fileName = "Vault_131_BlackWhiteHairKatanaSheet.png", prefix = "Vault131", grid = new Vector2(12.5f, 36f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Một nửa tóc đen, một nửa bạch kim — cân bằng giữa ngày và đêm." },
        new Entry { goName = "Vault_132_BlondeChainOfficer", displayName = "Đội trưởng Roi Xích", fileName = "Vault_132_BlondeChainOfficerSheet.png", prefix = "Vault132", grid = new Vector2(12.5f, 43f), padFront = 5f, padBack = 6f, isOuter88 = true, dialogue = "Roi xích bạc sẵn sàng giữ trật tự cho cả khu Tây!" },
        new Entry { goName = "Vault_133_DarkSheerAgent", displayName = "Mỹ nữ Bóng Đêm", fileName = "Vault_133_DarkSheerAgentSheet.png", prefix = "Vault133", grid = new Vector2(12.5f, 50f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Nhiệm vụ mật nào cần thực hiện cứ giao cho tôi." },
        new Entry { goName = "Vault_134_OrangeYellowPuffer", displayName = "Đấu sĩ Áo Vàng", fileName = "Vault_134_OrangeYellowPufferSheet.png", prefix = "Vault134", grid = new Vector2(12.5f, 57f), padFront = 4f, padBack = 5.5f, isOuter88 = true, dialogue = "Áo khoác vàng này ấm áp lắm, đi Rừng Băng Giá cũng chẳng ngại!" },
        new Entry { goName = "Vault_135_SilverBobRifle", displayName = "Lính đặc nhiệm Bạch Y", fileName = "Vault_135_SilverBobRifleSheet.png", prefix = "Vault135", grid = new Vector2(12.5f, 64f), padFront = 4.5f, padBack = 6f, isOuter88 = true, dialogue = "Súng trường tiêu chuẩn sẵn sàng yểm trợ mọi đội hình." },
        // Batch 12 — Expanded 88x88 East Outer Inner Columns (gx = 75.5 & gx = 70.5, direct 88x88 coords)
        new Entry { goName = "Vault_136_SilverBunTattoo", displayName = "Tiên nữ Búi Bạc", fileName = "Vault_136_SilverBunTattooSheet.png", prefix = "Vault136", grid = new Vector2(75.5f, 22f), padFront = 5.0f, padBack = 7.5f, isOuter88 = true, dialogue = "Đang tạm dừng chân ở hành lang đông Điện Lưu Trữ nhé." },
        new Entry { goName = "Vault_137_MintTwinSword", displayName = "Song kiếm Tóc Ngọc", fileName = "Vault_137_MintTwinSwordSheet.png", prefix = "Vault137", grid = new Vector2(75.5f, 29f), padFront = 8.5f, padBack = 7.0f, isOuter88 = true, dialogue = "Cặp song kiếm sau lưng luôn sẵn sàng theo cậu ra trận." },
        new Entry { goName = "Vault_138_HeteroDaggerGirl", displayName = "Sát thủ Dị Sắc", fileName = "Vault_138_HeteroDaggerGirlSheet.png", prefix = "Vault138", grid = new Vector2(75.5f, 36f), padFront = 8.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Ánh mắt hai màu nhìn xuyên cả màn sương đêm đấy." },
        new Entry { goName = "Vault_139_RedScarfBrawler", displayName = "Nữ hiệp Khăn Đỏ", fileName = "Vault_139_RedScarfBrawlerSheet.png", prefix = "Vault139", grid = new Vector2(75.5f, 43f), padFront = 5.0f, padBack = 6.5f, isOuter88 = true, dialogue = "Chiếc khăn đỏ này luôn tung bay mỗi khi tớ xung phong!" },
        new Entry { goName = "Vault_140_DarkBraidChakram", displayName = "Vũ nữ Song Luân Lam", fileName = "Vault_140_DarkBraidChakramSheet.png", prefix = "Vault140", grid = new Vector2(75.5f, 50f), padFront = 8.0f, padBack = 6.5f, isOuter88 = true, dialogue = "Khi nào mở cửa sang Sa Mạc Hoàng Kim nhớ gọi tớ nha~" },
        new Entry { goName = "Vault_141_RaceFlagQueen", displayName = "Nữ hoàng Cờ Đua", fileName = "Vault_141_RaceFlagQueenSheet.png", prefix = "Vault141", grid = new Vector2(75.5f, 57f), padFront = 5.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Sẵn sàng phất cờ xuất phát cho cả đội hình!" },
        new Entry { goName = "Vault_142_OrangeVampireLady", displayName = "Nữ quý tộc Huyết Y", fileName = "Vault_142_OrangeVampireLadySheet.png", prefix = "Vault142", grid = new Vector2(75.5f, 64f), padFront = 8.0f, padBack = 9.5f, isOuter88 = true, dialogue = "Không khí ở khu dự trữ này rất hợp với ta đấy." },
        new Entry { goName = "Vault_143_BlondeBoStaff", displayName = "Võ sư Trường Côn", fileName = "Vault_143_BlondeBoStaffSheet.png", prefix = "Vault143", grid = new Vector2(70.5f, 26f), padFront = 8.0f, padBack = 6.0f, isOuter88 = true, dialogue = "Đường côn của tớ lúc nào cũng dứt khoát và gọn gàng!" },
        new Entry { goName = "Vault_144_StarMoonIdol", displayName = "Thần tượng Ánh Sao", fileName = "Vault_144_StarMoonIdolSheet.png", prefix = "Vault144", grid = new Vector2(70.5f, 36f), padFront = 8.5f, padBack = 4.0f, isOuter88 = true, dialogue = "Cần một ca sĩ khuấy động Quán Bar Vũ Trường thì cứ gọi em nhé~" },
        new Entry { goName = "Vault_145_AngelBunnyGuitar", displayName = "Thiên thần Tai Thỏ", fileName = "Vault_145_AngelBunnyGuitarSheet.png", prefix = "Vault145", grid = new Vector2(70.5f, 46f), padFront = 9.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Để tôi đệm một khúc guitar thánh ca thật êm cho cả sảnh nhé!" },
        new Entry { goName = "Vault_146_SpikyCapeBaton", displayName = "Hiệp khách Áo Choàng", fileName = "Vault_146_SpikyCapeBatonSheet.png", prefix = "Vault146", grid = new Vector2(70.5f, 56f), padFront = 8.5f, padBack = 7.0f, isOuter88 = true, dialogue = "Chiếc gậy gỗ này tuy đơn giản nhưng đánh rất chắc tay!" },
        // Batch 13 — Expanded 88x88 West & East Outer Promenades (gx = 3.5 & gx = 84.5, direct 88x88 coords)
        new Entry { goName = "Vault_147_BlueDressWaitress", displayName = "Phục vụ Tóc Vàng", fileName = "Vault_147_BlueDressWaitressSheet.png", prefix = "Vault147", grid = new Vector2(3.5f, 18f), padFront = 5.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Quý khách có muốn dùng một ly cocktail xanh mát lạnh không ạ?" },
        new Entry { goName = "Vault_148_FoxCyberLauncher", displayName = "Xạ thủ Cáo Cơ Giới", fileName = "Vault_148_FoxCyberLauncherSheet.png", prefix = "Vault148", grid = new Vector2(3.5f, 26f), padFront = 9.5f, padBack = 5.0f, isOuter88 = true, dialogue = "Pháo phóng tên lửa đã khóa mục tiêu, sẵn sàng yểm trợ cả đội!" },
        new Entry { goName = "Vault_149_RaceSignGirl", displayName = "Người mẫu Đường Đua", fileName = "Vault_149_RaceSignGirlSheet.png", prefix = "Vault149", grid = new Vector2(3.5f, 34f), padFront = 8.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Biển số 69 đã sẵn sàng — khi nào khai mạc đường đua nhớ gọi em nha!" },
        new Entry { goName = "Vault_150_PinkCardiganDagger", displayName = "Kiếm khách Áo Hồng", fileName = "Vault_150_PinkCardiganDaggerSheet.png", prefix = "Vault150", grid = new Vector2(3.5f, 42f), padFront = 8.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Con dao găm bạc này trông nhẹ vậy thôi chứ sắc lắm đấy." },
        new Entry { goName = "Vault_151_WhiteSamuraiKunoichi", displayName = "Kunoichi Bạch Phát", fileName = "Vault_151_WhiteSamuraiKunoichiSheet.png", prefix = "Vault151", grid = new Vector2(3.5f, 50f), padFront = 9.0f, padBack = 6.5f, isOuter88 = true, dialogue = "Cặp song đao huyết anh luôn sẵn sàng xuất kích khi có lệnh." },
        new Entry { goName = "Vault_152_BlueDemonSpear", displayName = "Ma nữ Lam Sừng", fileName = "Vault_152_BlueDemonSpearSheet.png", prefix = "Vault152", grid = new Vector2(3.5f, 58f), padFront = 8.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Ngọn lửa xanh trên mắt ta soi thấu cả bóng tối của Quỷ Giới." },
        new Entry { goName = "Vault_153_DualPistolAgent", displayName = "Đặc vụ Song Súng", fileName = "Vault_153_DualPistolAgentSheet.png", prefix = "Vault153", grid = new Vector2(3.5f, 66f), padFront = 8.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Hai khẩu súng bạc đã lên đạn, chờ lệnh điều động tiếp theo!" },
        new Entry { goName = "Vault_154_GreenKimonoRifle", displayName = "Nữ hiệp Kimono Lục", fileName = "Vault_154_GreenKimonoRifleSheet.png", prefix = "Vault154", grid = new Vector2(84.5f, 18f), padFront = 8.5f, padBack = 6.0f, isOuter88 = true, dialogue = "Vừa cầm súng trường vừa đeo đoản đao thì chẳng ngán đối thủ nào." },
        new Entry { goName = "Vault_155_BlueHornBlonde", displayName = "Long nữ Sừng Lam", fileName = "Vault_155_BlueHornBlondeSheet.png", prefix = "Vault155", grid = new Vector2(84.5f, 26f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Cặp sừng lam này là dấu ấn của gia tộc rồng cổ đại đấy." },
        // Batch 14 — Expanded 88x88 East Outer Promenade, South Wing Row 3 & West Corners (direct 88x88 coords)
        new Entry { goName = "Vault_156_HoodedCloakSpear", displayName = "Thương thủ Áo Choàng", fileName = "Vault_156_HoodedCloakSpearSheet.png", prefix = "Vault156", grid = new Vector2(84.5f, 34f), padFront = 9.0f, padBack = 11.0f, isOuter88 = true, dialogue = "Chiếc áo choàng tím này giúp tôi ẩn mình lặng lẽ giữa hành lang đá." },
        new Entry { goName = "Vault_157_GreenSniperRadar", displayName = "Xạ thủ Bắn Tỉa", fileName = "Vault_157_GreenSniperRadarSheet.png", prefix = "Vault157", grid = new Vector2(84.5f, 42f), padFront = 6.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Khẩu súng bắn tỉa gắn radar đã quét sạch toàn bộ vùng trời quanh đây." },
        new Entry { goName = "Vault_158_PinkMechaGauntlet", displayName = "Cơ giáp Cự Quyền", fileName = "Vault_158_PinkMechaGauntletSheet.png", prefix = "Vault158", grid = new Vector2(84.5f, 50f), padFront = 8.0f, padBack = 13.0f, isOuter88 = true, dialogue = "Đôi găng cơ giáp lam quang này đủ sức nghiền nát cả tường thành!" },
        new Entry { goName = "Vault_159_FireOrbKatana", displayName = "Kiếm sĩ Hỏa Cầu", fileName = "Vault_159_FireOrbKatanaSheet.png", prefix = "Vault159", grid = new Vector2(84.5f, 58f), padFront = 8.0f, padBack = 10.5f, isOuter88 = true, dialogue = "Ngọn lửa trên tay trái và thanh katana tay phải luôn hòa làm một." },
        new Entry { goName = "Vault_160_PinkStaffCrossMage", displayName = "Pháp sư Thánh Thập", fileName = "Vault_160_PinkStaffCrossMageSheet.png", prefix = "Vault160", grid = new Vector2(84.5f, 66f), padFront = 8.0f, padBack = 9.5f, isOuter88 = true, dialogue = "Những thập tự bay quanh sẽ bảo vệ đồng đội khi chúng ta xuất kích." },
        new Entry { goName = "Vault_161_IceWhipCoatGirl", displayName = "Nữ hiệp Roi Băng", fileName = "Vault_161_IceWhipCoatGirlSheet.png", prefix = "Vault161", grid = new Vector2(14.0f, 70.5f), padFront = 6.0f, padBack = 6.5f, isOuter88 = true, dialogue = "Cây roi sương giá này linh hoạt lắm, đối thủ không kịp trở tay đâu!" },
        new Entry { goName = "Vault_162_VioletArmorKatana", displayName = "Kiếm sĩ Giáp Lam", fileName = "Vault_162_VioletArmorKatanaSheet.png", prefix = "Vault162", grid = new Vector2(19.0f, 70.5f), padFront = 7.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Đang rèn lại kiếm thuật tại khu sảnh nam Điện Lưu Trữ." },
        new Entry { goName = "Vault_163_SuitPistolDagger", displayName = "Đặc vụ Hắc Y", fileName = "Vault_163_SuitPistolDaggerSheet.png", prefix = "Vault163", grid = new Vector2(24.0f, 70.5f), padFront = 5.0f, padBack = 6.0f, isOuter88 = true, dialogue = "Súng ngắn và dao găm — đủ cho mọi nhiệm vụ mật!" },
        new Entry { goName = "Vault_164_MintHairMaid", displayName = "Nữ hầu Tóc Ngọc", fileName = "Vault_164_MintHairMaidSheet.png", prefix = "Vault164", grid = new Vector2(64.0f, 70.5f), padFront = 6.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Chủ nhân cần dọn dẹp hay pha trà ở sảnh lưu trữ cứ gọi em nhé~" },
        new Entry { goName = "Vault_165_PurpleHoodRedDagger", displayName = "Sát thủ Song Đao Đỏ", fileName = "Vault_165_PurpleHoodRedDaggerSheet.png", prefix = "Vault165", grid = new Vector2(69.0f, 70.5f), padFront = 7.0f, padBack = 10.0f, isOuter88 = true, dialogue = "Hai lưỡi dao huyết ngọc luôn lặng lẽ chờ hiệu lệnh." },
        new Entry { goName = "Vault_166_OrangeRapierCaptain", displayName = "Nữ đội trưởng Kiếm Tây", fileName = "Vault_166_OrangeRapierCaptainSheet.png", prefix = "Vault166", grid = new Vector2(74.0f, 70.5f), padFront = 5.0f, padBack = 8.5f, isOuter88 = true, dialogue = "Thanh kiếm lễ phục này luôn hướng về phía công lý và danh dự!" },
        new Entry { goName = "Vault_167_RedPonytailTwinKatana", displayName = "Song kiếm Xích Phát", fileName = "Vault_167_RedPonytailTwinKatanaSheet.png", prefix = "Vault167", grid = new Vector2(3.5f, 10.0f), padFront = 6.0f, padBack = 9.5f, isOuter88 = true, dialogue = "Trực canh góc tây bắc để chào đón bất cứ ai ghé thăm Điện Lưu Trữ!" },
        new Entry { goName = "Vault_168_TealBunLabCoat", displayName = "Nữ bác sĩ Bạch Y", fileName = "Vault_168_TealBunLabCoatSheet.png", prefix = "Vault168", grid = new Vector2(3.5f, 74.0f), padFront = 6.0f, padBack = 10.0f, isOuter88 = true, dialogue = "Nếu bệnh viện thiếu nhân sự trực ca thì cứ chuyển tôi sang nhé!" },
        // Batch 15 — Expanded 88x88 North Wing Row 3 & Outer Corner Promenades (direct 88x88 coords)
        new Entry { goName = "Vault_169_PurpleEyepatchButler", displayName = "Quản gia Bịt Mắt", fileName = "Vault_169_PurpleEyepatchButlerSheet.png", prefix = "Vault169", grid = new Vector2(18.0f, 18.0f), padFront = 3.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Quản gia luôn sẵn sàng phụng sự và bảo vệ toàn bộ Điện Lưu Trữ." },
        new Entry { goName = "Vault_170_BlondeBlueBride", displayName = "Cô dâu Hoa Lam", fileName = "Vault_170_BlondeBlueBrideSheet.png", prefix = "Vault170", grid = new Vector2(23.0f, 18.0f), padFront = 6.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Bó hoa lam này giữ sắc tươi lâu thật đấy, cả trong đại sảnh đá cẩm thạch!" },
        new Entry { goName = "Vault_171_OrangeGlowBatGirl", displayName = "Nữ quái Gậy Lam", fileName = "Vault_171_OrangeGlowBatGirlSheet.png", prefix = "Vault171", grid = new Vector2(62.5f, 18.0f), padFront = 4.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Chiếc gậy phát sáng này gõ một phát là tỉnh ngủ ngay đấy nhé~" },
        new Entry { goName = "Vault_172_OrangeStrawHatRonin", displayName = "Lãng khách Nón Đen", fileName = "Vault_172_OrangeStrawHatRoninSheet.png", prefix = "Vault172", grid = new Vector2(67.5f, 18.0f), padFront = 6.0f, padBack = 12.0f, isOuter88 = true, dialogue = "Đang tạm nghỉ chân dưới vành nón lá chờ ngày về xứ hoa anh đào." },
        new Entry { goName = "Vault_173_WhiteRedSamurai", displayName = "Samurai Bạch Vũ", fileName = "Vault_173_WhiteRedSamuraiSheet.png", prefix = "Vault173", grid = new Vector2(84.5f, 10.0f), padFront = 4.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Bộ giáp trắng viền đỏ này luôn giữ danh dự của gia tộc nơi góc đông bắc." },
        new Entry { goName = "Vault_174_PurpleRedClawKatana", displayName = "Hắc kiếm Vuốt Đỏ", fileName = "Vault_174_PurpleRedClawKatanaSheet.png", prefix = "Vault174", grid = new Vector2(84.5f, 74.0f), padFront = 7.0f, padBack = 7.5f, isOuter88 = true, dialogue = "Bàn tay vuốt huyết và thanh katana luôn sẵn sàng canh gác khu đông nam." },
        new Entry { goName = "Vault_175_PinkBunnySantaSword", displayName = "Thỏ Giáng Sinh Kiếm Sĩ", fileName = "Vault_175_PinkBunnySantaSwordSheet.png", prefix = "Vault175", grid = new Vector2(10.0f, 74.0f), padFront = 5.0f, padBack = 9.0f, isOuter88 = true, dialogue = "Đôi tai thỏ đỏ luôn trực chiến chào đón mùa tuyết ở Rừng Băng Giá!" },
        // Batch 16 — Expanded 88x88 NW & NE Marble Gallery Courts (direct 88x88 coords)
        new Entry { goName = "Vault_176_DarkElfSwordSuit", displayName = "Hắc tiên Kiếm Sĩ", fileName = "Vault_176_DarkElfSwordSuitSheet.png", prefix = "Vault176", grid = new Vector2(10.0f, 8.0f), padFront = 5.0f, padBack = 7.5f, isOuter88 = true, dialogue = "Đứng canh khu tây bắc Điện Lưu Trữ — khi nào cần hộ vệ cứ gọi." },
        new Entry { goName = "Vault_177_RedCloakHoodDagger", displayName = "Thích khách Mũ Trùm", fileName = "Vault_177_RedCloakHoodDaggerSheet.png", prefix = "Vault177", grid = new Vector2(74.0f, 8.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Chiếc áo choàng lót đỏ này luôn ẩn hiện giữa góc đông bắc đại sảnh." },
        new Entry { goName = "Vault_178_CowboyMaskRevolver", displayName = "Xạ thủ Cao Bồi", fileName = "Vault_178_CowboyMaskRevolverSheet.png", prefix = "Vault178", grid = new Vector2(78.0f, 10.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Khẩu súng lục bạc đã nạp đầy đạn, chờ lệnh xuất phát sang miền sa mạc!" },
        new Entry { goName = "Vault_179_BlondeWhiteArmorKatana", displayName = "Kỵ sĩ Bạch Giáp", fileName = "Vault_179_BlondeWhiteArmorKatanaSheet.png", prefix = "Vault179", grid = new Vector2(8.0f, 12.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Bộ giáp trắng viền lam này luôn giữ vững lời thề hiệp sĩ." },
        new Entry { goName = "Vault_180_CyclopsMechaCrescentAxe", displayName = "Cơ giáp Nguyệt Phủ", fileName = "Vault_180_CyclopsMechaCrescentAxeSheet.png", prefix = "Vault180", grid = new Vector2(72.0f, 12.0f), padFront = 2.0f, padBack = 5.5f, isOuter88 = true, dialogue = "Cảm biến quang học hoạt động 100%, đại phủ nguyệt luân đã sẵn sàng." },
        new Entry { goName = "Vault_181_PinkFestivalUmbrella", displayName = "Thiếu nữ Lễ Hội", fileName = "Vault_181_PinkFestivalUmbrellaSheet.png", prefix = "Vault181", grid = new Vector2(12.0f, 14.0f), padFront = 2.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Chiếc ô lễ hội khổng lồ này luôn sẵn sàng đi trẩy hội ở xứ Nhật!" },
        new Entry { goName = "Vault_182_TanCyberGreenSuit", displayName = "Chiến binh Thanh Lục", fileName = "Vault_182_TanCyberGreenSuitSheet.png", prefix = "Vault182", grid = new Vector2(76.0f, 14.0f), padFront = 4.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Trang phục cơ động nhẹ nhàng giúp tôi chạy quanh sảnh cực nhanh." },
        new Entry { goName = "Vault_183_WhitePonytailCrimsonKatana", displayName = "Kiếm nữ Huyết Anh", fileName = "Vault_183_WhitePonytailCrimsonKatanaSheet.png", prefix = "Vault183", grid = new Vector2(82.0f, 14.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Thanh kiếm đỏ này luôn lặng lẽ chờ một đối thủ xứng tầm." },
        new Entry { goName = "Vault_184_WhiteBobRedJacketBunny", displayName = "Cô thỏ Áo Đỏ", fileName = "Vault_184_WhiteBobRedJacketBunnySheet.png", prefix = "Vault184", grid = new Vector2(10.0f, 18.0f), padFront = 0.0f, padBack = 0.0f, isOuter88 = true, dialogue = "Đang tạm nghỉ chân ở khu tây bắc — tối ghé quán bar vũ trường chơi nhé!" },
        new Entry { goName = "Vault_185_BlondeGlassesRoseBunny", displayName = "Thỏ hồng Đeo Kính", fileName = "Vault_185_BlondeGlassesRoseBunnySheet.png", prefix = "Vault185", grid = new Vector2(72.0f, 18.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Bông hồng đỏ trên tóc và đôi kính này hợp với không khí quý phái ở đây quá!" },
        // Batch 17 — Expanded 88x88 Open Outer & Mid Gallery Slots (direct 88x88 coords)
        new Entry { goName = "Vault_186_PurpleFurFanDemon", displayName = "Nữ yêu Quạt Tím", fileName = "Vault_186_PurpleFurFanDemonSheet.png", prefix = "Vault186", grid = new Vector2(78.0f, 18.0f), padFront = 6.0f, padBack = 6.5f, isOuter88 = true, dialogue = "Chiếc quạt gấm này phẩy nhẹ là tan hết mệt mỏi rồi." },
        new Entry { goName = "Vault_187_OrangeDualBlaster", displayName = "Xạ thủ Trọng Pháo Cam", fileName = "Vault_187_OrangeDualBlasterSheet.png", prefix = "Vault187", grid = new Vector2(28.0f, 28.0f), padFront = 5.0f, padBack = 6.0f, isOuter88 = true, dialogue = "Cặp trọng pháo cầm tay vẫn còn bốc khói từ trận tập luyện vừa rồi!" },
        new Entry { goName = "Vault_188_RedHornDualGunner", displayName = "Nữ quỷ Sừng Đen", fileName = "Vault_188_RedHornDualGunnerSheet.png", prefix = "Vault188", grid = new Vector2(60.0f, 28.0f), padFront = 6.0f, padBack = 8.5f, isOuter88 = true, dialogue = "Đạn đã lên nòng — cần hỏa lực chi viện cứ gọi tôi!" },
        new Entry { goName = "Vault_189_BlondeUniformGirl", displayName = "Nữ sinh Tóc Vàng", fileName = "Vault_189_BlondeUniformGirlSheet.png", prefix = "Vault189", grid = new Vector2(22.0f, 30.0f), padFront = 7.5f, padBack = 8.0f, isOuter88 = true, dialogue = "Xin chào! Tớ đang đứng chờ ở khu sảnh tây Điện Lưu Trữ." },
        new Entry { goName = "Vault_190_MagentaClawSuit", displayName = "Sát thủ Vuốt Tím", fileName = "Vault_190_MagentaClawSuitSheet.png", prefix = "Vault190", grid = new Vector2(64.0f, 30.0f), padFront = 8.0f, padBack = 9.0f, isOuter88 = true, dialogue = "Bộ vuốt thép sáng bóng này chưa từng biết trượt mục tiêu." },
        new Entry { goName = "Vault_191_BlondeTeacherWand", displayName = "Cô giáo Tóc Vàng", fileName = "Vault_191_BlondeTeacherWandSheet.png", prefix = "Vault191", grid = new Vector2(26.0f, 32.0f), padFront = 8.0f, padBack = 9.0f, isOuter88 = true, dialogue = "Mọi người trong Điện Lưu Trữ giữ trật tự và ngay ngắn nhé!" },
        new Entry { goName = "Vault_192_OrangeRedBunny", displayName = "Cô thỏ Tóc Cam", fileName = "Vault_192_OrangeRedBunnySheet.png", prefix = "Vault192", grid = new Vector2(60.0f, 34.0f), padFront = 8.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Cần một gương mặt tươi tắn đón khách thì nhớ gọi em nha~" },
        new Entry { goName = "Vault_193_SnowDualSwordKnight", displayName = "Kỵ sĩ Băng Tuyết", fileName = "Vault_193_SnowDualSwordKnightSheet.png", prefix = "Vault193", grid = new Vector2(66.0f, 34.0f), padFront = 8.0f, padBack = 7.5f, isOuter88 = true, dialogue = "Song kiếm và giáp trắng băng lam đã sẵn sàng trở về Rừng Băng Giá." },
        new Entry { goName = "Vault_194_OrangeFireOrbBlade", displayName = "Hỏa kiếm Tóc Cam", fileName = "Vault_194_OrangeFireOrbBladeSheet.png", prefix = "Vault194", grid = new Vector2(62.0f, 56.0f), padFront = 7.5f, padBack = 10.0f, isOuter88 = true, dialogue = "Quả cầu ánh sáng này luôn dẫn lối qua những hang động tối." },
        new Entry { goName = "Vault_195_TealCoatCrimsonSword", displayName = "Kiếm sĩ Huyết Nhận", fileName = "Vault_195_TealCoatCrimsonSwordSheet.png", prefix = "Vault195", grid = new Vector2(66.0f, 58.0f), padFront = 6.0f, padBack = 10.0f, isOuter88 = true, dialogue = "Cặp trọng kiếm đỏ rực này luôn sẵn sàng chờ nhiệm vụ mới." },
        new Entry { goName = "Vault_196_CrimsonCapWhipOfficer", displayName = "Nữ sĩ quan Roi Da", fileName = "Vault_196_CrimsonCapWhipOfficerSheet.png", prefix = "Vault196", grid = new Vector2(22.0f, 60.0f), padFront = 9.5f, padBack = 10.5f, isOuter88 = true, dialogue = "Khu sảnh nam này do tôi phụ trách giữ kỷ luật!" },
        new Entry { goName = "Vault_197_NavyBraidPistolMaid", displayName = "Nữ hầu Xạ Thủ", fileName = "Vault_197_NavyBraidPistolMaidSheet.png", prefix = "Vault197", grid = new Vector2(64.0f, 62.0f), padFront = 9.5f, padBack = 10.5f, isOuter88 = true, dialogue = "Dọn dẹp và bảo vệ chủ nhân đều nằm trong phạm vi phục vụ của em." },
        new Entry { goName = "Vault_198_BrunetteGreenSuit", displayName = "Đặc vụ Áo Lục", fileName = "Vault_198_BrunetteGreenSuitSheet.png", prefix = "Vault198", grid = new Vector2(66.0f, 66.0f), padFront = 10.0f, padBack = 10.5f, isOuter88 = true, dialogue = "Trang bị gọn nhẹ, sẵn sàng nhận lệnh bất cứ lúc nào." },
        // Batch 18 — Expanded 88x88 Open Outer & Wing Slots (direct 88x88 coords)
        new Entry { goName = "Vault_199_OrangeElfRapier", displayName = "Nữ elf Kiếm Tây", fileName = "Vault_199_OrangeElfRapierSheet.png", prefix = "Vault199", grid = new Vector2(10.0f, 4.0f), padFront = 10.0f, padBack = 10.5f, isOuter88 = true, dialogue = "Thanh kiếm mảnh và bộ giáp tím hoàng gia đã sẵn sàng hộ tống!" },
        new Entry { goName = "Vault_200_NavyBobDualKunai", displayName = "Kunoichi Song Kunai", fileName = "Vault_200_NavyBobDualKunaiSheet.png", prefix = "Vault200", grid = new Vector2(74.0f, 4.0f), padFront = 10.0f, padBack = 10.5f, isOuter88 = true, dialogue = "Song kunai thép luôn lặng lẽ trực chiến phía đông bắc đại sảnh." },
        new Entry { goName = "Vault_201_WhiteElfOrbStaff", displayName = "Tiên nữ Trượng Cầu", fileName = "Vault_201_WhiteElfOrbStaffSheet.png", prefix = "Vault201", grid = new Vector2(14.0f, 6.0f), padFront = 9.5f, padBack = 10.5f, isOuter88 = true, dialogue = "Quả cầu thủy tinh lam này cảm ứng được mọi dòng ma lực quanh đây." },
        new Entry { goName = "Vault_202_BrownMaskHoodie", displayName = "Hacker Áo Khoác Đen", fileName = "Vault_202_BrownMaskHoodieSheet.png", prefix = "Vault202", grid = new Vector2(78.0f, 6.0f), padFront = 9.0f, padBack = 10.5f, isOuter88 = true, dialogue = "Thiết bị liên lạc đỏ trong tay luôn kết nối thẳng đến trụ dịch chuyển." },
        new Entry { goName = "Vault_203_BlueCapCheckeredFlag", displayName = "Cổ động Cờ Tím", fileName = "Vault_203_BlueCapCheckeredFlagSheet.png", prefix = "Vault203", grid = new Vector2(4.0f, 14.0f), padFront = 7.0f, padBack = 9.0f, isOuter88 = true, dialogue = "Cờ ca-rô tím sẵn sàng phất hiệu lệnh xuất phát!" },
        new Entry { goName = "Vault_204_OrangeCapYellowJacket", displayName = "Cô gái Áo Vàng", fileName = "Vault_204_OrangeCapYellowJacketSheet.png", prefix = "Vault204", grid = new Vector2(14.0f, 18.0f), padFront = 7.5f, padBack = 8.0f, isOuter88 = true, dialogue = "Hôm nay nắng đẹp quá, dạo quanh Điện Lưu Trữ thư giãn thôi~" },
        new Entry { goName = "Vault_205_BlueBunGalaDress", displayName = "Quý cô Dạ Hội Lam", fileName = "Vault_205_BlueBunGalaDressSheet.png", prefix = "Vault205", grid = new Vector2(28.0f, 18.0f), padFront = 8.0f, padBack = 8.0f, isOuter88 = true, dialogue = "Bộ đầm dạ hội xanh này hợp với buổi tiệc ở Quán Bar Vũ Trường lắm đấy." },
        new Entry { goName = "Vault_206_OrangeFireArmorOrb", displayName = "Hỏa vệ Song Cầu", fileName = "Vault_206_OrangeFireArmorOrbSheet.png", prefix = "Vault206", grid = new Vector2(4.0f, 22.0f), padFront = 8.0f, padBack = 8.0f, isOuter88 = true, dialogue = "Đôi cầu lửa luôn quay quanh hộ vệ người giữ cổng!" },
        new Entry { goName = "Vault_207_SilverPurpleNobleWand", displayName = "Nữ tước Quyền Trượng", fileName = "Vault_207_SilverPurpleNobleWandSheet.png", prefix = "Vault207", grid = new Vector2(18.0f, 22.0f), padFront = 8.0f, padBack = 8.0f, isOuter88 = true, dialogue = "Đại sảnh đá cẩm thạch này thật xứng tầm làm nơi tụ họp." },
        new Entry { goName = "Vault_208_SilverGreenBunnyMecha", displayName = "Cơ giáp Thỏ Lục", fileName = "Vault_208_SilverGreenBunnyMechaSheet.png", prefix = "Vault208", grid = new Vector2(68.0f, 22.0f), padFront = 4.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Cánh năng lượng xanh ngọc giúp tôi di chuyển nhẹ như lông hồng!" },
        new Entry { goName = "Vault_209_PinkSunsetRuffleSkirt", displayName = "Ca sĩ Hoàng Hôn", fileName = "Vault_209_PinkSunsetRuffleSkirtSheet.png", prefix = "Vault209", grid = new Vector2(84.0f, 22.0f), padFront = 4.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Mái tóc ánh hoàng hôn này rất hợp với ánh đèn sân khấu!" },
        new Entry { goName = "Vault_210_PinkVisorCheckeredFlag", displayName = "Người dẫn Cờ Đỏ", fileName = "Vault_210_PinkVisorCheckeredFlagSheet.png", prefix = "Vault210", grid = new Vector2(8.0f, 26.0f), padFront = 12.0f, padBack = 13.0f, isOuter88 = true, dialogue = "Sẵn sàng vẫy cờ mở màn mọi giải đấu tại Đấu Trường!" },
        new Entry { goName = "Vault_211_BlondeFlowerSwordCoat", displayName = "Kiếm hoa Bạch Y", fileName = "Vault_211_BlondeFlowerSwordCoatSheet.png", prefix = "Vault211", grid = new Vector2(80.0f, 26.0f), padFront = 12.0f, padBack = 13.0f, isOuter88 = true, dialogue = "Nhành hoa vàng luôn tỏa hương nhẹ quanh hành lang phía đông." },
        new Entry { goName = "Vault_212_BlondeGreenArmorKatana", displayName = "Kỵ sĩ Giáp Lục", fileName = "Vault_212_BlondeGreenArmorKatanaSheet.png", prefix = "Vault212", grid = new Vector2(4.0f, 30.0f), padFront = 6.0f, padBack = 8.0f, isOuter88 = true, dialogue = "Bộ giáp lục bảo và thanh kiếm bạc luôn sẵn sàng xuất trận!" },
        // Batch 19 — Expanded 88x88 Central Courtyard, South Plaza & Outer Corner Galleries (direct 88x88 coords; 1 broken-direction duplicate skipped)
        new Entry { goName = "Vault_213_BlackBeretSniper", displayName = "Xạ thủ Mũ Nồi Đen", fileName = "Vault_213_BlackBeretSniperSheet.png", prefix = "Vault213", grid = new Vector2(38.0f, 38.0f), padFront = 4.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Khẩu súng bắn tỉa đã căn chỉnh xong — mục tiêu ở đâu cứ chỉ tọa độ." },
        new Entry { goName = "Vault_214_SilverBeretBazooka", displayName = "Pháo thủ Mũ Nồi Bạc", fileName = "Vault_214_SilverBeretBazookaSheet.png", prefix = "Vault214", grid = new Vector2(43.0f, 38.0f), padFront = 4.5f, padBack = 7.0f, isOuter88 = true, dialogue = "Khẩu đại pháo này hơi nặng một chút, nhưng nổ cực kỳ uy lực đấy!" },
        new Entry { goName = "Vault_215_BeigeBeretOfficer", displayName = "Nữ sĩ quan Mũ Nồi", fileName = "Vault_215_BeigeBeretOfficerSheet.png", prefix = "Vault215", grid = new Vector2(48.0f, 38.0f), padFront = 5.0f, padBack = 6.0f, isOuter88 = true, dialogue = "Để tôi chăm sóc và giữ tinh thần cho cả đội ở Điện Lưu Trữ nhé~" },
        new Entry { goName = "Vault_216_HardhatRoboHound", displayName = "Kỹ sư Chó Cơ Giới", fileName = "Vault_216_HardhatRoboHoundSheet.png", prefix = "Vault216", grid = new Vector2(8.0f, 68.0f), padFront = 2.5f, padBack = 3.0f, isOuter88 = true, dialogue = "Công trình nào cần xây hay sửa chữa, tôi và bé chó máy sẵn sàng nhận thầu!" },
        new Entry { goName = "Vault_217_CapMechanicDrone", displayName = "Thợ máy Drone Bạc", fileName = "Vault_217_CapMechanicDroneSheet.png", prefix = "Vault217", grid = new Vector2(12.0f, 82.0f), padFront = 7.0f, padBack = 8.0f, isOuter88 = true, dialogue = "Cần dựng căn cứ hay bảo trì trang bị? Giao hết cho tôi và chiếc drone này!" },
        new Entry { goName = "Vault_218_BlueCapCapeOfficer", displayName = "Trưởng tàu Áo Choàng Lam", fileName = "Vault_218_BlueCapCapeOfficerSheet.png", prefix = "Vault218", grid = new Vector2(40.0f, 53.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Xin chào! Bạn có muốn dùng một viên kẹo dâu trong lúc dạo quanh đại sảnh không?" },
        new Entry { goName = "Vault_219_SilverDualPistolOfficer", displayName = "Cảnh vệ Song Súng Bạc", fileName = "Vault_219_SilverDualPistolOfficerSheet.png", prefix = "Vault219", grid = new Vector2(45.0f, 53.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Đừng coi thường tôi nha — tôi giữ an ninh tuyến tuần tra cực kỳ chuyên nghiệp đấy!" },
        new Entry { goName = "Vault_220_SilverBlueConductor", displayName = "Điều phối viên Áo Lam", fileName = "Vault_220_SilverBlueConductorSheet.png", prefix = "Vault220", grid = new Vector2(50.0f, 53.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Lịch trình điều động nhân sự hôm nay đã được tôi kiểm tra đầy đủ trong sổ tay." },
        new Entry { goName = "Vault_221_RedHelmetRocketeer", displayName = "Pháo thủ Mũ Đỏ", fileName = "Vault_221_RedHelmetRocketeerSheet.png", prefix = "Vault221", grid = new Vector2(53.0f, 58.0f), padFront = 4.0f, padBack = 8.0f, isOuter88 = true, dialogue = "Hộp đạn và ống phóng hỏa tiễn đã nạp đầy — sẵn sàng chi viện hỏa lực hạng nặng!" },
        new Entry { goName = "Vault_222_SilverTwinTailCannon", displayName = "Trọng pháo Tóc Bạc", fileName = "Vault_222_SilverTwinTailCannonSheet.png", prefix = "Vault222", grid = new Vector2(80.0f, 70.0f), padFront = 5.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Khẩu trọng pháo này bắn một phát là rung chuyển cả chiến trường đấy nhé!" },
        new Entry { goName = "Vault_223_StarryCrownDiva", displayName = "Nữ thần Vương Miện Sao", fileName = "Vault_223_StarryCrownDivaSheet.png", prefix = "Vault223", grid = new Vector2(75.0f, 76.0f), padFront = 5.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Xin hãy lắng nghe khúc ca ngân vang giữa đại sảnh ánh sao này." },
        new Entry { goName = "Vault_224_PinkPopDivaMic", displayName = "Ca sĩ Tóc Hồng", fileName = "Vault_224_PinkPopDivaMicSheet.png", prefix = "Vault224", grid = new Vector2(77.0f, 84.0f), padFront = 4.0f, padBack = 6.0f, isOuter88 = true, dialogue = "Micro đã sẵn sàng — khi nào mở sân khấu âm nhạc lớn thì gọi tôi đầu tiên nhé!" },
        new Entry { goName = "Vault_225_BlueStageIdolMic", displayName = "Thần tượng Sân Khấu Lam", fileName = "Vault_225_BlueStageIdolMicSheet.png", prefix = "Vault225", grid = new Vector2(44.0f, 68.0f), padFront = 4.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Một bản tình ca dịu êm sẽ khiến cả Điện Lưu Trữ rạng rỡ hơn nhiều đấy~" },
        // Batch 20 — Expanded 88x88 Tactical Squad & Support Troopers (direct 88x88 coords)
        new Entry { goName = "Vault_226_NavyCapTwinTailOfficer", displayName = "Cảnh sát Mũ Xanh", fileName = "Vault_226_NavyCapTwinTailOfficerSheet.png", prefix = "Vault226", grid = new Vector2(52.0f, 36.0f), padFront = 4.5f, padBack = 6.0f, isOuter88 = true, dialogue = "Cảnh sát tuần tra có mặt! Đường đi trong Điện Lưu Trữ hôm nay thông thoáng tuyệt đối!" },
        new Entry { goName = "Vault_227_GoldVisorCatRifle", displayName = "Xạ thủ Tai Mèo Vàng", fileName = "Vault_227_GoldVisorCatRifleSheet.png", prefix = "Vault227", grid = new Vector2(56.0f, 36.0f), padFront = 5.0f, padBack = 6.0f, isOuter88 = true, dialogue = "Kính ngắm quang học đã kích hoạt — cần yểm trợ tầm xa cứ gọi tôi." },
        new Entry { goName = "Vault_228_OliveVisorShotgunner", displayName = "Chiến binh Kính Bạc", fileName = "Vault_228_OliveVisorShotgunnerSheet.png", prefix = "Vault228", grid = new Vector2(50.0f, 42.0f), padFront = 4.0f, padBack = 5.0f, isOuter88 = true, dialogue = "Khẩu súng trường chiến thuật này luôn sẵn sàng mở đường trong mọi địa hình." },
        new Entry { goName = "Vault_229_DualAntennaCommando", displayName = "Biệt kích Ăng-ten Đôi", fileName = "Vault_229_DualAntennaCommandoSheet.png", prefix = "Vault229", grid = new Vector2(52.0f, 70.0f), padFront = 4.0f, padBack = 5.5f, isOuter88 = true, dialogue = "Tín hiệu liên lạc ổn định — tiểu đội biệt kích chờ lệnh điều động." },
        new Entry { goName = "Vault_230_PinkGoldArmorTrooper", displayName = "Giáp binh Tóc Hồng Vàng", fileName = "Vault_230_PinkGoldArmorTrooperSheet.png", prefix = "Vault230", grid = new Vector2(8.0f, 78.0f), padFront = 2.0f, padBack = 4.0f, isOuter88 = true, dialogue = "Bộ giáp vàng đen tăng cường này chống chịu hỏa lực tốt lắm đấy!" },
        new Entry { goName = "Vault_231_TacticalSupplyMedic", displayName = "Quân y Hộp Tiếp Tế", fileName = "Vault_231_TacticalSupplyMedicSheet.png", prefix = "Vault231", grid = new Vector2(80.0f, 76.0f), padFront = 7.0f, padBack = 9.0f, isOuter88 = true, dialogue = "Hai vali thuốc men và vật tư tiếp tế luôn sẵn sàng hỗ trợ cả đội hình!" },
        // Batch 21 — Expanded 88x88 South Gallery Heavy & Night-Ops Squad (direct 88x88 coords)
        new Entry { goName = "Vault_232_SharkMaskNVGTrooper", displayName = "Đặc nhiệm Kính Đêm", fileName = "Vault_232_SharkMaskNVGTrooperSheet.png", prefix = "Vault232", grid = new Vector2(32.0f, 78.0f), padFront = 6.0f, padBack = 7.0f, isOuter88 = true, dialogue = "Kính nhìn đêm đã bật chế độ tác chiến — bóng tối chẳng thể che giấu mục tiêu nào." },
        new Entry { goName = "Vault_233_GoldVisorShieldTrooper", displayName = "Lính Khiên Kính Vàng", fileName = "Vault_233_GoldVisorShieldTrooperSheet.png", prefix = "Vault233", grid = new Vector2(40.0f, 80.0f), padFront = 5.5f, padBack = 8.0f, isOuter88 = true, dialogue = "Khiên chống đạn sau lưng sẵn sàng che chắn cho cả đội hình tuyến đầu!" },
        new Entry { goName = "Vault_234_CyanReconRailgunner", displayName = "Trinh sát Súng Điện Từ", fileName = "Vault_234_CyanReconRailgunnerSheet.png", prefix = "Vault234", grid = new Vector2(48.0f, 80.0f), padFront = 7.0f, padBack = 9.5f, isOuter88 = true, dialogue = "Khẩu súng điện từ tầm xa đã khóa tọa độ — sẵn sàng yểm trợ chính xác tuyệt đối." },
        new Entry { goName = "Vault_235_DesertBeltMGHeavy", displayName = "Trọng liên Giáp Cát", fileName = "Vault_235_DesertBeltMGHeavySheet.png", prefix = "Vault235", grid = new Vector2(56.0f, 78.0f), padFront = 6.0f, padBack = 7.5f, isOuter88 = true, dialogue = "Băng đạn súng máy đã nạp đầy — sẵn sàng áp chế hỏa lực mọi mặt trận!" },
    };

    static SetupReserveVaultNPCs()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Reserve Vault NPCs (235)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    public static void RunSetup(bool silent)
    {
        if (!Directory.Exists(Folder))
        {
            if (!silent) Debug.LogError($"[SetupReserveVaultNPCs] Missing folder: {Folder}");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject vaultRoot = FindRoot(VaultRootName);
        if (vaultRoot == null)
        {
            if (!silent) Debug.LogWarning($"[SetupReserveVaultNPCs] Missing {VaultRootName}; run Setup Reserve NPC Vault first.");
            return;
        }

        FantasiaReserveVaultMap25D vaultMap = vaultRoot.GetComponent<FantasiaReserveVaultMap25D>();
        if (vaultMap == null)
        {
            if (!silent) Debug.LogError($"[SetupReserveVaultNPCs] Missing FantasiaReserveVaultMap25D on {VaultRootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        System.Collections.Generic.HashSet<string> reassigned = LoadReassignedNpcNames();
        int placed = 0;
        for (int i = 0; i < Entries.Length; i++)
        {
            Entry e = Entries[i];
            if (reassigned.Contains(e.goName))
            {
                Transform stale = vaultRoot.transform.Find(e.goName);
                if (stale != null) Object.DestroyImmediate(stale.gameObject);
                continue;
            }
            string path = $"{Folder}/{e.fileName}";
            if (!File.Exists(path)) continue;

            float padFront = e.padFront > 0f ? e.padFront : 6f;
            Sprite[][] frames = SliceSheet(path, e.prefix, padFront, e.padBack);
            if (frames == null || frames[0][0] == null) continue;

            Transform old = vaultRoot.transform.Find(e.goName);
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject go = new GameObject(e.goName);
            go.transform.SetParent(vaultRoot.transform, false);
            float gx = e.isOuter88 ? e.grid.x : e.grid.x + CoreOffset88;
            float gy = e.isOuter88 ? e.grid.y : e.grid.y + CoreOffset88;
            Vector2 pos = vaultMap.GridToLocal(gx, gy);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * 0.42f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0][0];
            if (spriteMat != null) sr.sharedMaterial = spriteMat;

            NeighborNPC25D npc = go.AddComponent<NeighborNPC25D>();
            SerializedObject so = new SerializedObject(npc);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
            if (inv != null) so.FindProperty("inventory").objectReferenceValue = inv;
            if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;
            so.FindProperty("interactRadius").floatValue = 1.25f;
            so.FindProperty("defaultFacing").enumValueIndex = (int)NeighborNPC25D.DefaultFacing.SE;
            so.FindProperty("idleSE").objectReferenceValue = frames[0][0];
            so.FindProperty("idleSW").objectReferenceValue = frames[1][0];
            so.FindProperty("idleNE").objectReferenceValue = frames[2][0];
            so.FindProperty("idleNW").objectReferenceValue = frames[3][0];
            so.FindProperty("promptLabel").stringValue = $"[E] {e.displayName}";
            so.FindProperty("actionMode").enumValueIndex = (int)NeighborNPC25D.ActionMode.TalkOnly;

            SerializedProperty lines = so.FindProperty("dialogueLines");
            lines.arraySize = 1;
            lines.GetArrayElementAtIndex(0).stringValue = $"{e.displayName}: {e.dialogue}";
            so.ApplyModifiedPropertiesWithoutUndo();
            npc.UpdateDepthSort();
            placed++;
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupReserveVaultNPCs] Placed {placed}/{Entries.Length} reserve NPCs neatly in Điện Lưu Trữ.");
    }

    private static System.Collections.Generic.HashSet<string> LoadReassignedNpcNames()
    {
        var set = new System.Collections.Generic.HashSet<string>();
        TextAsset asset = Resources.Load<TextAsset>("FantasiaReserveVault/assigned_npcs_manifest");
        if (asset == null || string.IsNullOrEmpty(asset.text)) return set;
        var parsed = JsonUtility.FromJson<ReassignedManifestLite>(asset.text);
        if (parsed != null && parsed.npcs != null)
        {
            for (int i = 0; i < parsed.npcs.Length; i++)
            {
                if (parsed.npcs[i] != null && !string.IsNullOrEmpty(parsed.npcs[i].objectName))
                    set.Add(parsed.npcs[i].objectName);
            }
        }
        return set;
    }

    [System.Serializable]
    private class ReassignedEntryLite { public string objectName; }

    [System.Serializable]
    private class ReassignedManifestLite { public ReassignedEntryLite[] npcs; }

    private static Sprite[][] SliceSheet(string assetPath, string prefix, float padFront, float padBack)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return null;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 120f;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        provider.InitSpriteEditorDataProvider();

        float cellW = 168f;
        float cellH = 189f;
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float[] pads = { padFront, padFront, padBack, padBack };
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pads[r] / 189f)
                });
            }
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        imp.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
                byName.TryGetValue($"{prefix}_{dirNames[r]}_{f}", out result[r][f]);
        }
        return result;
    }

    private static GameObject FindRoot(string name)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
        }
        return null;
    }
}
