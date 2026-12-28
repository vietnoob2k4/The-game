using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Slices and places all 35 unique residents inside FantasiaNinjaRoot (84x84 Hidden Ninja Village):
///  - Distributed across all districts (South Gate, Kage Sanctuary, Central Market, Training Grounds, West Clan, SE Merchant & Outer Groves).
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupNinjaVillageResidents
{
    private const string MarkerPath = "Library/SetupNinjaVillageResidents_v4.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string NinjaRootName = "FantasiaNinjaRoot";
    private const string SheetFolder = "Assets/Sprites/FantasiaNinja/Residents";

    private struct ResidentDef
    {
        public string objName;
        public string fileBase;
        public string prompt;
        public float pivotPadPx;
        public Vector2[] route;
        public float speed;
        public float scale;
        public string[] lines;
    }

    static SetupNinjaVillageResidents()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Ninja Village Residents (35 Unique)")]
    public static void MenuRunSetup() => RunSetup(silent: false);

    private static void RunSetup(bool silent)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != TargetScenePath)
        {
            if (silent) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
        }

        GameObject ninjaRoot = FindRoot(NinjaRootName);
        if (ninjaRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupNinjaVillageResidents] Missing {NinjaRootName} in scene. Run Tools/Setup Ninja Village first.");
            return;
        }

        FantasiaNinjaVillageMap25D ninjaMap = ninjaRoot.GetComponent<FantasiaNinjaVillageMap25D>();
        if (ninjaMap == null)
        {
            if (!silent) Debug.LogError($"[SetupNinjaVillageResidents] Missing FantasiaNinjaVillageMap25D on {NinjaRootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        ResidentDef[] defs =
        {
            new ResidentDef
            {
                objName = "Ninja_01_PurpleKunoichi",
                fileBase = "Ninja_01_PurpleKunoichi",
                prompt = "[E] Asagi (Kunoichi Tử Đao)",
                pivotPadPx = 8f,
                route = new[] { new Vector2(36.2f, 18.2f), new Vector2(47.8f, 18.2f), new Vector2(47.8f, 21.0f), new Vector2(36.2f, 21.0f) },
                speed = 0.88f, scale = 0.45f,
                lines = new[]
                {
                    "Asagi: Ngươi đã băng qua hai cây cầu gỗ để đến tận Võ đường Kage phía bắc này sao?",
                    "Asagi: Ở Mật Ẩn Thôn, lưỡi katana sắc nhất luôn thuộc về kẻ kiên nhẫn và tĩnh lặng nhất."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_02_DualPistolKunoichi",
                fileBase = "Ninja_02_DualPistolKunoichi",
                prompt = "[E] Mei (Song Súng Mật Ẩn)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(39.6f, 46.2f), new Vector2(44.4f, 46.2f), new Vector2(44.4f, 50.0f), new Vector2(39.6f, 50.0f) },
                speed = 0.92f, scale = 0.44f,
                lines = new[]
                {
                    "Mei: Khẩu đôi này bắn nhanh hơn cả phi tiêu shuriken đấy, tin không nào?",
                    "Mei: Quảng trường chợ nhẫn thuật trung tâm có đủ cuộn bí kíp lẫn ramen nóng, cậu cứ dạo quanh nhé!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_03_PurpleStaffTwin",
                fileBase = "Ninja_03_PurpleStaffTwin",
                prompt = "[E] Sakura (Côn Thủ Hầu Nữ)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(39.8f, 63.8f), new Vector2(44.2f, 63.8f), new Vector2(44.2f, 68.2f), new Vector2(39.8f, 68.2f) },
                speed = 0.90f, scale = 0.45f,
                lines = new[]
                {
                    "Sakura: Chào mừng đến Mật Ẩn Thôn! Cứ đi thẳng qua cây cầu nam để vào quảng trường chợ nhé.",
                    "Sakura: Cây như ý côn này từng đánh lui cả đội quân cướp đường trước cổng làng đấy!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_04_PinkArmorStaff",
                fileBase = "Ninja_04_PinkArmorStaff",
                prompt = "[E] Akane (Hồng Giáp Trường Côn)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(31.5f, 19.2f), new Vector2(35.2f, 19.2f), new Vector2(35.2f, 22.8f), new Vector2(31.5f, 22.8f) },
                speed = 0.88f, scale = 0.45f,
                lines = new[]
                {
                    "Akane: Bên trái Võ đường Kage là chốt gác do tôi phụ trách. Giữ trật tự nhé!",
                    "Akane: Cặp tóc dài trắng này không hề vướng víu khi xoay côn chút nào đâu~"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_05_RoseWhipKnight",
                fileBase = "Ninja_05_RoseWhipKnight",
                prompt = "[E] Bara (Sát thủ Roi Hồng)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(48.8f, 12.2f), new Vector2(52.0f, 12.2f), new Vector2(52.0f, 14.2f), new Vector2(48.8f, 14.2f) },
                speed = 0.84f, scale = 0.45f,
                lines = new[]
                {
                    "Bara: Đừng để những cánh hoa hồng quanh đây đánh lừa — roi gai này sắc không kém katana đâu.",
                    "Bara: Mùa lá phong đỏ sau Võ đường năm nay đẹp đến nao lòng."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_06_BlueBunnyMage",
                fileBase = "Ninja_06_BlueBunnyMage",
                prompt = "[E] Yuki (Pháp sư Thỏ Xanh)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(56.0f, 19.0f), new Vector2(61.5f, 19.0f), new Vector2(61.5f, 22.6f), new Vector2(56.0f, 22.6f) },
                speed = 0.86f, scale = 0.44f,
                lines = new[]
                {
                    "Yuki: Nhìn bé thỏ tinh linh bên cạnh mình đi — nó giúp mình do thám khắp rặng trúc phía đông đấy!",
                    "Yuki: Viên tinh thể băng này luôn giữ mát cho trà matcha trong làng."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_07_HornedPuffArmor",
                fileBase = "Ninja_07_HornedPuffArmor",
                prompt = "[E] Mizuki (Thuỷ Giáp Song Giác)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(22.5f, 19.0f), new Vector2(28.0f, 19.0f), new Vector2(28.0f, 22.6f), new Vector2(22.5f, 22.6f) },
                speed = 0.82f, scale = 0.45f,
                lines = new[]
                {
                    "Mizuki: Bộ giáp nước này dùng ảo thuật sương mù để che giấu tung tích quanh dòng sông bắc.",
                    "Mizuki: Khách lạ từ phương nam tới? Cứ dạo quanh thoải mái nhé."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_08_BunnyHalberd",
                fileBase = "Ninja_08_BunnyHalberd",
                prompt = "[E] Ren (Kích Thủ Tai Thỏ)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(55.2f, 33.4f), new Vector2(71.0f, 33.4f), new Vector2(71.0f, 34.8f), new Vector2(55.2f, 34.8f) },
                speed = 0.90f, scale = 0.45f,
                lines = new[]
                {
                    "Ren: Mười hai bù nhìn gỗ ở bãi tập phía đông này ngày nào cũng ăn trọn trăm nhát kích của ta!",
                    "Ren: Muốn rèn phản xạ thì cứ chạy quanh thao trường này mỗi sáng."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_09_CrescentGeneral",
                fileBase = "Ninja_09_CrescentGeneral",
                prompt = "[E] Kuroe (Chỉ huy Trăng Khuyết)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(39.8f, 30.8f), new Vector2(44.2f, 30.8f), new Vector2(44.2f, 37.2f), new Vector2(39.8f, 37.2f) },
                speed = 0.82f, scale = 0.46f,
                lines = new[]
                {
                    "Kuroe: Ta chịu trách nhiệm điều phối toàn bộ tuyến tuần tra giữa hai cây cầu bắc và nam.",
                    "Kuroe: Song đao Trăng Khuyết không bao giờ rút ra nếu không có lệnh của Kage."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_10_GlassesBunny",
                fileBase = "Ninja_10_GlassesBunny",
                prompt = "[E] Rin (Quân sư Mật Ẩn)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(39.8f, 41.2f), new Vector2(44.2f, 41.2f), new Vector2(44.2f, 44.2f), new Vector2(39.8f, 44.2f) },
                speed = 0.84f, scale = 0.44f,
                lines = new[]
                {
                    "Rin: Mọi cuộn mật thư gửi về từ Kinh thành đều qua tay mình phân loại trước.",
                    "Rin: Đừng xem thường người đeo kính — tính toán tầm ném kunai là sở trường của mình đấy!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_11_PinkCheerMega",
                fileBase = "Ninja_11_PinkCheerMega",
                prompt = "[E] Momo (Cổ vũ Thao trường)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(39.8f, 51.6f), new Vector2(44.2f, 51.6f), new Vector2(44.2f, 55.0f), new Vector2(39.8f, 55.0f) },
                speed = 0.96f, scale = 0.43f,
                lines = new[]
                {
                    "Momo: Mật Ẩn Thôn cố lên! Mọi người vất vả tuần tra cả ngày rồi, nghe Momo hô vang lấy tinh thần nào!",
                    "Momo: Hôm nay quầy ramen cuối chợ giảm giá đấy, ghé qua nhanh kẻo hết!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_12_PinkCyberHair",
                fileBase = "Ninja_12_PinkCyberHair",
                prompt = "[E] Hana (Kunoichi Tây Thôn)",
                pivotPadPx = 8f,
                route = new[] { new Vector2(13.5f, 41.2f), new Vector2(17.8f, 41.2f), new Vector2(17.8f, 42.8f), new Vector2(13.5f, 42.8f) },
                speed = 0.86f, scale = 0.44f,
                lines = new[]
                {
                    "Hana: Khu nhà gia tộc phía tây này yên bình lắm, gió thổi qua hàng trúc nghe êm tai thật.",
                    "Hana: Mái tóc dài nâu này được mình chải gọn mỗi sáng trước khi làm nhiệm vụ."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_13_GothicBrideVeil",
                fileBase = "Ninja_13_GothicBrideVeil",
                prompt = "[E] Shizuka (Cô dâu Hắc Ảnh)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(22.4f, 41.2f), new Vector2(27.6f, 41.2f), new Vector2(27.6f, 42.8f), new Vector2(22.4f, 42.8f) },
                speed = 0.78f, scale = 0.45f,
                lines = new[]
                {
                    "Shizuka: Bó hoa đêm này được hái từ sườn núi sương mù bên ngoài làng.",
                    "Shizuka: Chiếc khăn voan đen giữ cho lòng tĩnh lặng giữa buổi chiều tà ở Mật Ẩn Thôn."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_14_DualBladePurple",
                fileBase = "Ninja_14_DualBladePurple",
                prompt = "[E] Kaori (Song Đao Gia Tộc)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(15.5f, 48.2f), new Vector2(28.5f, 48.2f), new Vector2(28.5f, 50.8f), new Vector2(15.5f, 50.8f) },
                speed = 0.88f, scale = 0.44f,
                lines = new[]
                {
                    "Kaori: Con đường tây này nối thẳng từ khu gia tộc ra quảng trường chợ trung tâm.",
                    "Kaori: Cặp song đao huyết sắc này luôn sẵn sàng bảo vệ từng mái nhà trong thôn."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_15_TanBunnyWhiteHair",
                fileBase = "Ninja_15_TanBunnyWhiteHair",
                prompt = "[E] Koharu (Thỏ Bạch Tuyết)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(27.5f, 65.0f), new Vector2(33.5f, 65.0f), new Vector2(33.5f, 68.5f), new Vector2(27.5f, 68.5f) },
                speed = 0.88f, scale = 0.44f,
                lines = new[]
                {
                    "Koharu: Gió từ rặng trúc tây nam thổi vào mát rượi luôn đấy!",
                    "Koharu: Bạn muốn tìm quán trà nghỉ chân trước khi qua cầu không?"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_16_DemonArmKatana",
                fileBase = "Ninja_16_DemonArmKatana",
                prompt = "[E] Setsuna (Huyết Thủ Kunoichi)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(60.2f, 30.2f), new Vector2(63.8f, 30.2f), new Vector2(63.8f, 32.5f), new Vector2(60.2f, 32.5f) },
                speed = 0.84f, scale = 0.45f,
                lines = new[]
                {
                    "Setsuna: Cây cầu đông bắc này dẫn thẳng từ bãi tập lên khu đông Võ đường Kage.",
                    "Setsuna: Cánh tay quỷ ấn này giúp ta vung katana nhanh gấp đôi người thường."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_17_WhiteCoatHalberd",
                fileBase = "Ninja_17_WhiteCoatHalberd",
                prompt = "[E] Natsume (Bạch Bào Trường Kích)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(20.2f, 30.2f), new Vector2(23.8f, 30.2f), new Vector2(23.8f, 32.5f), new Vector2(20.2f, 32.5f) },
                speed = 0.82f, scale = 0.45f,
                lines = new[]
                {
                    "Natsume: Chốt cầu tây bắc luôn yên bình — chỉ cần nghe tiếng nước chảy cũng đủ thấy thư thái.",
                    "Natsume: Không kẻ đột nhập nào vượt qua được mũi kích của ta!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_18_AngelHaloStaff",
                fileBase = "Ninja_18_AngelHaloStaff",
                prompt = "[E] Sera (Thiên Sứ Tinh Hào)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(26.5f, 10.5f), new Vector2(34.0f, 10.5f), new Vector2(34.0f, 13.0f), new Vector2(26.5f, 13.0f) },
                speed = 0.80f, scale = 0.45f,
                lines = new[]
                {
                    "Sera: Hào quang phía trên đầu mình soi sáng cho con đường phía sau Võ đường Kage.",
                    "Sera: Chúc chuyến hành trình qua Mật Ẩn Thôn của bạn thật bình an!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_19_GothicNunCross",
                fileBase = "Ninja_19_GothicNunCross",
                prompt = "[E] Sister Veronica (Thánh Giá Đêm)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(50.0f, 10.5f), new Vector2(57.5f, 10.5f), new Vector2(57.5f, 13.0f), new Vector2(50.0f, 13.0f) },
                speed = 0.78f, scale = 0.45f,
                lines = new[]
                {
                    "Veronica: Ta cầu nguyện mỗi tối bên hàng phong đỏ cho những chiến binh canh gác ngoài biên ải.",
                    "Veronica: Ngay cả giữa bóng tối nhẫn giả, ánh sáng đức tin vẫn luôn soi đường."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_20_ShrineMaidenPink",
                fileBase = "Ninja_20_ShrineMaidenPink",
                prompt = "[E] Himari (Vu Nữ Thôn Ẩn)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(46.5f, 34.0f), new Vector2(52.5f, 34.0f), new Vector2(52.5f, 36.8f), new Vector2(46.5f, 36.8f) },
                speed = 0.82f, scale = 0.44f,
                lines = new[]
                {
                    "Himari: Con đường đá này nối thẳng sang thao trường lớn phía đông đấy.",
                    "Himari: Nếu cảm thấy mệt, hãy hít thở hương thông và lá phong đỏ quanh đây nhé!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_21_GlassesRedBunny",
                fileBase = "Ninja_21_GlassesRedBunny",
                prompt = "[E] Ayumi (Thư ký Hồng Thỏ)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(50.5f, 48.2f), new Vector2(55.2f, 48.2f), new Vector2(55.2f, 50.8f), new Vector2(50.5f, 50.8f) },
                speed = 0.84f, scale = 0.44f,
                lines = new[]
                {
                    "Ayumi: Mình đang kiểm kê lô kunai và cuộn giấy mới về ở khu thương nhân phía đông.",
                    "Ayumi: Mọi giao dịch trong làng đều được ghi chép kỹ lưỡng không sót một đồng!"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_22_BlueWitchGlasses",
                fileBase = "Ninja_22_BlueWitchGlasses",
                prompt = "[E] Lumine (Phù thủy Tinh Tú)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(60.2f, 45.2f), new Vector2(66.8f, 45.2f), new Vector2(66.8f, 47.4f), new Vector2(60.2f, 47.4f) },
                speed = 0.80f, scale = 0.45f,
                lines = new[]
                {
                    "Lumine: Ma thuật kết hợp với nhẫn thuật có thể tạo ra kết giới bảo vệ cả ngôi làng!",
                    "Lumine: Cậu đang đi dạo quanh các sạp hàng thao trường à?"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_23_RedBlazerTwin",
                fileBase = "Ninja_23_RedBlazerTwin",
                prompt = "[E] Erika (Quản lý Khu Đông)",
                pivotPadPx = 5f,
                route = new[] { new Vector2(61.2f, 52.8f), new Vector2(64.2f, 52.8f), new Vector2(64.2f, 56.2f), new Vector2(61.2f, 56.2f) },
                speed = 0.86f, scale = 0.44f,
                lines = new[]
                {
                    "Erika: Hai dãy nhà thương gia đông nam này luôn nhộn nhịp khách từ Xứ Hoa Anh Đào sang!",
                    "Erika: Có muốn đặt hàng trang bị hay trà thượng hạng không?"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_24_FurNaginataLady",
                fileBase = "Ninja_24_FurNaginataLady",
                prompt = "[E] Kiyomi (Nữ Tướng Trường Đao)",
                pivotPadPx = 8f,
                route = new[] { new Vector2(49.8f, 65.0f), new Vector2(57.5f, 65.0f), new Vector2(57.5f, 68.5f), new Vector2(49.8f, 68.5f) },
                speed = 0.82f, scale = 0.46f,
                lines = new[]
                {
                    "Kiyomi: Bờ sông nam là lá chắn tự nhiên bảo vệ cổng Mật Ẩn Thôn.",
                    "Kiyomi: Chiếc trường đao naginata này đã đi cùng ta qua hàng chục trận chiến."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_25_IceBladeValkyrie",
                fileBase = "Ninja_25_IceBladeValkyrie",
                prompt = "[E] Freya (Chiến thần Băng Kiếm)",
                pivotPadPx = 10f,
                route = new[] { new Vector2(28.5f, 53.0f), new Vector2(32.5f, 53.0f), new Vector2(32.5f, 56.5f), new Vector2(28.5f, 56.5f) },
                speed = 0.84f, scale = 0.46f,
                lines = new[]
                {
                    "Freya: Thanh kiếm băng này không bao giờ tan chảy ngay cả giữa mùa hạ.",
                    "Freya: Gần đây ta rất thích dạo qua những dãy nhà mái ngói tối ở phía tây này."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_26_MaskedScarfKunoichi",
                fileBase = "Ninja_26_MaskedScarfKunoichi",
                prompt = "[E] Tsubaki (Ám Ảnh Khăn Đỏ)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(24.8f, 33.8f), new Vector2(34.5f, 33.8f), new Vector2(34.5f, 36.2f), new Vector2(24.8f, 36.2f) },
                speed = 0.94f, scale = 0.45f,
                lines = new[]
                {
                    "Tsubaki: Im lặng, nhanh gọn và không để lại dấu vết — đó là quy tắc của đội ám bộ.",
                    "Tsubaki: Cậu đi đứng nhẹ chân thế này, hẳn cũng từng qua huấn luyện nhẫn thuật?"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_27_WhiteBridePrincess",
                fileBase = "Ninja_27_WhiteBridePrincess",
                prompt = "[E] Celestia (Công chúa Bạch Sa)",
                pivotPadPx = 2f,
                route = new[] { new Vector2(14.0f, 11.2f), new Vector2(20.2f, 11.2f), new Vector2(20.2f, 12.6f), new Vector2(14.0f, 12.6f) },
                speed = 0.78f, scale = 0.45f,
                lines = new[]
                {
                    "Celestia: Bầu trời lá phong đỏ ở phía tây bắc Võ đường yên bình đến lạ.",
                    "Celestia: Ta đến từ vương quốc phương xa để cầu phúc cho toàn cõi Mật Ẩn Thôn."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_28_CyberLimePistol",
                fileBase = "Ninja_28_CyberLimePistol",
                prompt = "[E] Kira-09 (Thợ săn Dạ Quang)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(64.8f, 11.2f), new Vector2(71.5f, 11.2f), new Vector2(71.5f, 13.8f), new Vector2(64.8f, 13.8f) },
                speed = 0.92f, scale = 0.44f,
                lines = new[]
                {
                    "Kira-09: Thiết bị dò tìm phía đông bắc báo hiệu không có kẻ xâm nhập nào hôm nay!",
                    "Kira-09: Nhẫn thuật cổ truyền kết hợp vũ khí công nghệ cao — sự phối hợp hoàn hảo."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_29_PinkMechaBrownHair",
                fileBase = "Ninja_29_PinkMechaBrownHair",
                prompt = "[E] Haruka (Hồng Giáp Tuần Tra)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(12.5f, 21.0f), new Vector2(18.0f, 21.0f), new Vector2(18.0f, 23.2f), new Vector2(12.5f, 23.2f) },
                speed = 0.88f, scale = 0.44f,
                lines = new[]
                {
                    "Haruka: Bộ giáp cơ giới này giúp mình nhảy vọt qua cả bờ sông bắc chỉ trong một bước!",
                    "Haruka: Phía trước có cây cầu gỗ dẫn xuống khu nhà gia tộc tây đấy."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_30_PinkHaloMechaWing",
                fileBase = "Ninja_30_PinkHaloMechaWing",
                prompt = "[E] Aina (Thiên Dực Hồng Quang)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(65.0f, 21.0f), new Vector2(71.5f, 21.0f), new Vector2(71.5f, 23.2f), new Vector2(65.0f, 23.2f) },
                speed = 0.86f, scale = 0.45f,
                lines = new[]
                {
                    "Aina: Đôi cánh ánh sáng này tuần tra khắp bầu trời phía đông Mật Ẩn Thôn.",
                    "Aina: Dù ngôi làng ẩn mình giữa rừng sâu, chúng mình vẫn luôn bảo vệ nơi đây từng ngày."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_31_PinkWingBunny",
                fileBase = "Ninja_31_PinkWingBunny",
                prompt = "[E] Yumi (Thỏ Dực Cấm Vệ)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(73.2f, 37.5f), new Vector2(76.2f, 37.5f), new Vector2(76.2f, 43.8f), new Vector2(73.2f, 43.8f) },
                speed = 0.90f, scale = 0.44f,
                lines = new[]
                {
                    "Yumi: Ở mép đông thao trường này thoáng gió lắm, mình hay nghỉ ở đây sau giờ luyện tập.",
                    "Yumi: Cậu có dám so tốc độ với mình qua dãy bù nhìn gỗ kia không?"
                }
            },
            new ResidentDef
            {
                objName = "Ninja_32_SantaBraidGlasses",
                fileBase = "Ninja_32_SantaBraidGlasses",
                prompt = "[E] Noelle (Tiểu Thư Áo Choàng Đỏ)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(70.8f, 51.8f), new Vector2(74.8f, 51.8f), new Vector2(74.8f, 56.0f), new Vector2(70.8f, 56.0f) },
                speed = 0.82f, scale = 0.44f,
                lines = new[]
                {
                    "Noelle: Mùa lễ hội năm nay mình mang theo cả giỏ quà từ thế giới thực sang tặng bọn trẻ trong làng!",
                    "Noelle: Khu đông nam này yên tĩnh mà ấm áp ghê."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_33_BlackRoseVampire",
                fileBase = "Ninja_33_BlackRoseVampire",
                prompt = "[E] Carmela (Quý Tộc Hoa Hồng Đen)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(60.5f, 65.0f), new Vector2(68.5f, 65.0f), new Vector2(68.5f, 68.5f), new Vector2(60.5f, 68.5f) },
                speed = 0.80f, scale = 0.45f,
                lines = new[]
                {
                    "Carmela: Dòng sông nam phản chiếu ánh đèn lồng đỏ trông đẹp như một bức tranh thủy mặc.",
                    "Carmela: Đêm ở Mật Ẩn Thôn thật dễ chịu đối với ta."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_34_SnowKimonoHorned",
                fileBase = "Ninja_34_SnowKimonoHorned",
                prompt = "[E] Fuyumi (Tuyết Giác Kimono)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(15.5f, 65.0f), new Vector2(24.0f, 65.0f), new Vector2(24.0f, 68.5f), new Vector2(15.5f, 68.5f) },
                speed = 0.82f, scale = 0.45f,
                lines = new[]
                {
                    "Fuyumi: Bộ kimono tuyết này giữ ấm rất tốt khi sương chiều buông xuống trên bờ sông nam.",
                    "Fuyumi: Rặng trúc phía tây nam là chốn yêu thích nhất của ta để dạo bộ."
                }
            },
            new ResidentDef
            {
                objName = "Ninja_35_DarkElfMaid",
                fileBase = "Ninja_35_DarkElfMaid",
                prompt = "[E] Sylvania (Hầu Gái Tinh Linh Đêm)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(14.0f, 33.4f), new Vector2(18.4f, 33.4f), new Vector2(18.4f, 36.2f), new Vector2(14.0f, 36.2f) },
                speed = 0.86f, scale = 0.44f,
                lines = new[]
                {
                    "Sylvania: Chà, mình rời hang thành phố Elf đến đây học thêm nghệ thuật pha trà đạo đấy!",
                    "Sylvania: Chủ nhân muốn dùng trà matcha hay bánh dango nóng ạ?"
                }
            },
        };

        int added = 0;
        for (int i = 0; i < defs.Length; i++)
        {
            ResidentDef d = defs[i];
            string path = $"{SheetFolder}/{d.fileBase}Sheet.png";
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[SetupNinjaVillageResidents] Missing sheet: {path}");
                continue;
            }
            Sprite[][] f = SliceSheet(path, d.fileBase, d.pivotPadPx);
            if (f == null || f[0][0] == null) continue;

            CreateResident(
                ninjaRoot.transform, ninjaMap, player, hud, spriteMat,
                d.objName, d.prompt, f, d.route, d.speed, 9f, d.scale, d.lines);
            added++;
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupNinjaVillageResidents] Added {added} unique kunoichi residents to {NinjaRootName}.");
    }

    private static void CreateResident(
        Transform ninjaRoot,
        FantasiaNinjaVillageMap25D ninjaMap,
        PlayerMover25D player,
        GameHUD25D hud,
        Material spriteMat,
        string objName,
        string prompt,
        Sprite[][] frames,
        Vector2[] gridRoute,
        float moveSpeed,
        float fps,
        float scale,
        string[] dialogue)
    {
        Transform existing = ninjaRoot.Find(objName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(ninjaRoot, false);
        Vector2 startLocal = ninjaMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
        go.transform.localPosition = new Vector3(startLocal.x, startLocal.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0][0];
        if (spriteMat != null) sr.sharedMaterial = spriteMat;

        GymPatrolNPC25D patrol = go.AddComponent<GymPatrolNPC25D>();
        SerializedObject so = new SerializedObject(patrol);
        so.FindProperty("spriteRenderer").objectReferenceValue = sr;
        if (player != null) so.FindProperty("playerTransform").objectReferenceValue = player.transform;
        if (hud != null) so.FindProperty("hud").objectReferenceValue = hud;

        AssignSpriteArray(so.FindProperty("walkSE"), frames[0]);
        AssignSpriteArray(so.FindProperty("walkSW"), frames[1]);
        AssignSpriteArray(so.FindProperty("walkNE"), frames[2]);
        AssignSpriteArray(so.FindProperty("walkNW"), frames[3]);

        SerializedProperty wp = so.FindProperty("waypointsLocal");
        wp.arraySize = gridRoute.Length;
        for (int i = 0; i < gridRoute.Length; i++)
            wp.GetArrayElementAtIndex(i).vector2Value = ninjaMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);

        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("frameRate").floatValue = fps;
        so.FindProperty("pauseMin").floatValue = 1.0f;
        so.FindProperty("pauseMax").floatValue = 2.4f;
        so.FindProperty("interactRadius").floatValue = 1.25f;
        so.FindProperty("promptLabel").stringValue = prompt;

        SerializedProperty lines = so.FindProperty("dialogueLines");
        lines.arraySize = dialogue.Length;
        for (int i = 0; i < dialogue.Length; i++)
            lines.GetArrayElementAtIndex(i).stringValue = dialogue[i];

        so.ApplyModifiedPropertiesWithoutUndo();
        patrol.UpdateDepthSort();
    }

    private static Sprite[][] SliceSheet(string assetPath, string namePrefix, float pivotPadPx)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 120f;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        float cellW = 168f;
        float cellH = 189f;
        float[] rowRectY = { 567f, 378f, 189f, 0f };
        float pivotY = pivotPadPx / 189f;
        string[] dirNames = { "SE", "SW", "NE", "NW" };

        List<SpriteRect> rects = new List<SpriteRect>(32);
        for (int r = 0; r < 4; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{namePrefix}_{dirNames[r]}_{f}",
                    rect = new Rect(f * cellW, rowRectY[r], cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, pivotY)
                });
            }
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
        importer.SaveAndReimport();

        Dictionary<string, Sprite> byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name, s => s);

        Sprite[][] result = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            result[r] = new Sprite[8];
            for (int f = 0; f < 8; f++)
                byName.TryGetValue($"{namePrefix}_{dirNames[r]}_{f}", out result[r][f]);
        }
        return result;
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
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
