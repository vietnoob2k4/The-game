using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ensures EVERY resident inside FantasiaDemonRealmRoot (64x64 Quỷ Giới) has a UNIQUE sprite sheet:
/// - Removes duplicate DemonResident_2, DemonResident_3, DemonResident_4
/// - Keeps DemonResident_1 (DemonResidentSheet.png), DemonCrownKnight_NPC (DemonCrownKnightSheet.png),
///   and DemonQueen_NPC (DemonQueenSheet.png)
/// - Slices and places all 28 new unique Demon Realm residents from Assets/Sprites/FantasiaDemonRealm/Residents/
///   with distinct names, dialogues, exact foot pivots, and clear obstacle-free patrol routes.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupDemonRealmResidents
{
    private const string MarkerPath = "Library/SetupDemonRealmResidents_v5.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string DemonRootName = "FantasiaDemonRealmRoot";
    private const string SheetPath = "Assets/Sprites/FantasiaDemonRealm/DemonResidentSheet.png";
    private const string CrownKnightSheetPath = "Assets/Sprites/FantasiaDemonRealm/DemonCrownKnightSheet.png";
    private const string PackFolder = "Assets/Sprites/FantasiaDemonRealm/Residents";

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

    static SetupDemonRealmResidents()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Demon Realm Residents (28 Unique)")]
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

        GameObject demonRoot = FindRoot(DemonRootName);
        if (demonRoot == null)
        {
            if (!silent) Debug.LogError($"[SetupDemonRealmResidents] Missing {DemonRootName} in scene. Run Tools/Setup Demon Realm first.");
            return;
        }

        FantasiaDemonRealmMap25D demonMap = demonRoot.GetComponent<FantasiaDemonRealmMap25D>();
        if (demonMap == null)
        {
            if (!silent) Debug.LogError($"[SetupDemonRealmResidents] Missing FantasiaDemonRealmMap25D on {DemonRootName}.");
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Sprite25D_Unlit.mat");

        // 1. Remove duplicate residents sharing DemonResidentSheet.png (keep ONLY DemonResident_1!)
        foreach (string dup in new[] { "DemonResident_2", "DemonResident_3", "DemonResident_4" })
        {
            Transform oldDup = demonRoot.transform.Find(dup);
            if (oldDup != null) Object.DestroyImmediate(oldDup.gameObject);
        }

        if (File.Exists(SheetPath))
        {
            Sprite[][] frames = SliceSheet(SheetPath, "DemonResident", 8f);
            if (frames != null && frames[0][0] != null)
            {
                CreateResident(
                    demonRoot.transform, demonMap, player, hud, spriteMat,
                    "DemonResident_1", "[E] Vệ binh Quỷ tộc", frames,
                    new[] { new Vector2(27.5f, 27.5f), new Vector2(36.5f, 27.5f), new Vector2(36.5f, 36.5f), new Vector2(27.5f, 36.5f) },
                    0.88f, 9f, 0.44f,
                    new[]
                    {
                        "Vệ binh Quỷ tộc: Đài phun Dung Nham ở trung tâm này là trái tim của kinh thành Quỷ Giới.",
                        "Vệ binh Quỷ tộc: Bốn hồ dung nham nuôi dưỡng cả những hàng cây Tro Tàn Huyết Quang lẫn cây Bóng Đêm Hắc Ám."
                    });
            }
        }

        if (File.Exists(CrownKnightSheetPath))
        {
            Sprite[][] crownFrames = SliceSheet(CrownKnightSheetPath, "DemonCrownKnight", 8f);
            if (crownFrames != null && crownFrames[0][0] != null)
            {
                CreateResident(
                    demonRoot.transform, demonMap, player, hud, spriteMat,
                    "DemonCrownKnight_NPC", "[E] Kỵ sĩ Quỷ Giới", crownFrames,
                    new[] { new Vector2(27.0f, 44.5f), new Vector2(37.0f, 44.5f), new Vector2(37.0f, 52.5f), new Vector2(27.0f, 52.5f) },
                    0.86f, 9f, 0.46f,
                    new[]
                    {
                        "Kỵ sĩ Quỷ Giới: Đại sảnh phía nam này là nơi quân đoàn hắc diện thạch tập hợp dưới trướng Nữ Chúa.",
                        "Kỵ sĩ Quỷ Giới: Cứ tự nhiên tham quan, miễn là ngươi tôn trọng luật của Quỷ Giới!"
                    });
            }
        }

        // 2. Add 28 brand-new unique Demon Realm residents (each has its OWN sprite sheet!)
        ResidentDef[] defs =
        {
            new ResidentDef
            {
                objName = "DemonPack_01_RedWingWarrior",
                fileBase = "DemonPack_01_RedWingWarrior",
                prompt = "[E] Ignis (Chiến binh cánh dơi)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(25.0f, 19.5f), new Vector2(39.0f, 19.5f), new Vector2(39.0f, 21.8f), new Vector2(25.0f, 21.8f) },
                speed = 0.88f, scale = 0.45f,
                lines = new[] { "Ignis: Đôi cánh này sinh ra để lượn trên những dòng sông dung nham phía bắc Thành lũy!", "Ignis: Nữ Chúa luôn thưởng hậu hĩnh cho kẻ dám chinh phục vùng tro tàn." }
            },
            new ResidentDef
            {
                objName = "DemonPack_02_MaskedCape",
                fileBase = "DemonPack_02_MaskedCape",
                prompt = "[E] Nyx (Sứ giả mặt nạ)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(27.5f, 21.5f), new Vector2(36.5f, 21.5f), new Vector2(36.5f, 23.5f), new Vector2(27.5f, 23.5f) },
                speed = 0.82f, scale = 0.45f,
                lines = new[] { "Nyx: Chiếc mặt nạ đỏ này chỉ dành cho người canh giữ thánh đường trước điện Nữ Chúa.", "Nyx: Ánh mắt nhân loại ngươi thật lạ... chẳng chút run sợ trước Quỷ Giới." }
            },
            new ResidentDef
            {
                objName = "DemonPack_03_WhiteBunny",
                fileBase = "DemonPack_03_WhiteBunny",
                prompt = "[E] Ruby (Thỏ Quỷ tóc bạc)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(13.5f, 30.0f), new Vector2(20.5f, 30.0f), new Vector2(20.5f, 34.0f), new Vector2(13.5f, 34.0f) },
                speed = 0.92f, scale = 0.44f,
                lines = new[] { "Ruby: Lâu lắm rồi mới thấy khách từ cổng tây! Hôm nay ngươi ghé dạo chợ đêm à?", "Ruby: Nếu thấy nóng quá thì mua nước ướp băng ở sảnh nam nhé~" }
            },
            new ResidentDef
            {
                objName = "DemonPack_04_PunkSuccubus",
                fileBase = "DemonPack_04_PunkSuccubus",
                prompt = "[E] Vex (Ác ma nổi loạn)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(15.0f, 27.6f), new Vector2(20.8f, 27.6f), new Vector2(20.8f, 29.5f), new Vector2(15.0f, 29.5f) },
                speed = 0.90f, scale = 0.44f,
                lines = new[] { "Vex: Đừng nhìn chằm chằm vào đôi sừng của tôi đấy nhé~", "Vex: Quỷ Giới về đêm náo nhiệt hơn cả Kinh thành loài người!" }
            },
            new ResidentDef
            {
                objName = "DemonPack_05_PurpleKnight",
                fileBase = "DemonPack_05_PurpleKnight",
                prompt = "[E] Carmilla (Hiệp sĩ Huyết Giáp)",
                pivotPadPx = 5f,
                route = new[] { new Vector2(26.5f, 15.5f), new Vector2(28.5f, 15.5f), new Vector2(28.5f, 19.0f), new Vector2(26.5f, 19.0f) },
                speed = 0.80f, scale = 0.46f,
                lines = new[] { "Carmilla: Bên trái Thành lũy là khu vực ta phụ trách canh phòng. Mọi kẻ khả nghi đều phải dừng bước.", "Carmilla: Giáp hắc thiết rèn từ lõi núi lửa sẽ không bao giờ tan chảy." }
            },
            new ResidentDef
            {
                objName = "DemonPack_06_FireEyeTail",
                fileBase = "DemonPack_06_FireEyeTail",
                prompt = "[E] Ember (Ác ma mắt lửa)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(15.0f, 34.5f), new Vector2(20.8f, 34.5f), new Vector2(20.8f, 36.4f), new Vector2(15.0f, 36.4f) },
                speed = 0.86f, scale = 0.44f,
                lines = new[] { "Ember: Đừng đụng vào ngọn lửa trên mắt ta nếu không muốn bị bỏng tay!", "Ember: Kể cả ban đêm, phố tây này vẫn rực sáng như ban ngày." }
            },
            new ResidentDef
            {
                objName = "DemonPack_07_CandleScholar",
                fileBase = "DemonPack_07_CandleScholar",
                prompt = "[E] Baphy (Học giả ma thư)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(43.5f, 30.2f), new Vector2(49.5f, 30.2f), new Vector2(49.5f, 33.8f), new Vector2(43.5f, 33.8f) },
                speed = 0.78f, scale = 0.45f,
                lines = new[] { "Baphy: Suỵt! Ta đang ghi chép lại cổ ngữ trên Bia Huyết Ấn phía đông đấy.", "Baphy: Mấy cây nến trên sừng giúp ta đọc ma thư rõ ngay cả trong hang tối." }
            },
            new ResidentDef
            {
                objName = "DemonPack_08_SportyImp",
                fileBase = "DemonPack_08_SportyImp",
                prompt = "[E] Blaze (Tiểu quỷ năng động)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(24.5f, 43.0f), new Vector2(30.5f, 43.0f), new Vector2(30.5f, 46.0f), new Vector2(24.5f, 46.0f) },
                speed = 0.98f, scale = 0.43f,
                lines = new[] { "Blaze: Này! Chạy bộ quanh quảng trường nam với tôi một vòng đi!", "Blaze: Tôi tập thể lực mỗi ngày để sớm gia nhập đội cận vệ của Nữ Chúa!" }
            },
            new ResidentDef
            {
                objName = "DemonPack_09_WhiteHairHorn",
                fileBase = "DemonPack_09_WhiteHairHorn",
                prompt = "[E] Lilith (Quý tộc tóc trắng)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(33.5f, 43.0f), new Vector2(39.5f, 43.0f), new Vector2(39.5f, 46.0f), new Vector2(33.5f, 46.0f) },
                speed = 0.80f, scale = 0.45f,
                lines = new[] { "Lilith: Cứ tự nhiên chiêm ngưỡng vẻ đẹp của Quỷ Giới, nhưng đừng chạm vào vật tế lễ.", "Lilith: Nghe nói bên kia khe nứt là khu rừng ngập tràn hoa cỏ xanh tươi?" }
            },
            new ResidentDef
            {
                objName = "DemonPack_10_DualSwordWing",
                fileBase = "DemonPack_10_DualSwordWing",
                prompt = "[E] Valeria (Song kiếm cánh đỏ)",
                pivotPadPx = 5f,
                route = new[] { new Vector2(35.5f, 15.5f), new Vector2(37.5f, 15.5f), new Vector2(37.5f, 19.0f), new Vector2(35.5f, 19.0f) },
                speed = 0.86f, scale = 0.45f,
                lines = new[] { "Valeria: Cặp song kiếm này đã chém gục không biết bao nhiêu quái thú tro tàn!", "Valeria: Nếu muốn tỷ thí, hãy tìm Rebecca ở Đấu trường bên thế giới con người." }
            },
            new ResidentDef
            {
                objName = "DemonPack_11_StreetCropImp",
                fileBase = "DemonPack_11_StreetCropImp",
                prompt = "[E] Kira (Tiểu quỷ phố nam)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(24.5f, 47.5f), new Vector2(29.0f, 47.5f), new Vector2(29.0f, 52.0f), new Vector2(24.5f, 52.0f) },
                speed = 0.90f, scale = 0.43f,
                lines = new[] { "Kira: Đồ thời trang ở thế giới thực trông hay ghê, mình đặt may một bộ áo đỏ đấy!", "Kira: Cẩn thận cái đuôi của mình khi đi ngang qua nhé~" }
            },
            new ResidentDef
            {
                objName = "DemonPack_12_TridentNoble",
                fileBase = "DemonPack_12_TridentNoble",
                prompt = "[E] Scarlet (Quỷ nữ đinh ba)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(47.5f, 27.0f), new Vector2(51.5f, 27.0f), new Vector2(51.5f, 30.0f), new Vector2(47.5f, 30.0f) },
                speed = 0.82f, scale = 0.45f,
                lines = new[] { "Scarlet: Đừng để ánh sáng của Bia Cổ Ngữ Huyết Ấn đánh lừa — ma lực của nó rất mạnh.", "Scarlet: Cây đinh ba này chỉ lên tiếng khi có kẻ phá rối lãnh thổ." }
            },
            new ResidentDef
            {
                objName = "DemonPack_13_BunnyWaitress",
                fileBase = "DemonPack_13_BunnyWaitress",
                prompt = "[E] Clara (Phục vụ quán rượu)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(35.0f, 47.5f), new Vector2(39.5f, 47.5f), new Vector2(39.5f, 52.0f), new Vector2(35.0f, 52.0f) },
                speed = 0.84f, scale = 0.43f,
                lines = new[] { "Clara: Quý khách có muốn thưởng thức cocktail dung nham mát lạnh không ạ?", "Clara: Em đang mang khay bánh ngọt lên phục vụ các kỵ sĩ trực ca!" }
            },
            new ResidentDef
            {
                objName = "DemonPack_14_GoldHornBunny",
                fileBase = "DemonPack_14_GoldHornBunny",
                prompt = "[E] Noir (Thỏ sừng vàng)",
                pivotPadPx = 5f,
                route = new[] { new Vector2(47.5f, 34.0f), new Vector2(51.5f, 34.0f), new Vector2(51.5f, 37.0f), new Vector2(47.5f, 37.0f) },
                speed = 0.86f, scale = 0.43f,
                lines = new[] { "Noir: Rừng cây Bóng Đêm phía đông yên tĩnh lắm, rất thích hợp đi dạo.", "Noir: Cặp sừng vàng này là dấu ấn của gia tộc mình đấy." }
            },
            new ResidentDef
            {
                objName = "DemonPack_15_CapGymDemon",
                fileBase = "DemonPack_15_CapGymDemon",
                prompt = "[E] Roxy (Huấn luyện viên Quỷ)",
                pivotPadPx = 3f,
                route = new[] { new Vector2(29.5f, 37.0f), new Vector2(34.5f, 37.0f), new Vector2(34.5f, 41.0f), new Vector2(29.5f, 41.0f) },
                speed = 0.94f, scale = 0.44f,
                lines = new[] { "Roxy: Này cậu em, dáng người cũng ổn đấy — hay qua phòng gym Quỷ Giới tập vài hiệp!", "Roxy: Muốn trụ vững trước Nữ Chúa thì thể lực phải dẻo dai mới được!" }
            },
            new ResidentDef
            {
                objName = "DemonPack_16_CheerImp",
                fileBase = "DemonPack_16_CheerImp",
                prompt = "[E] Trixie (Hoạt náo viên Quỷ)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(10.2f, 30.0f), new Vector2(12.6f, 30.0f), new Vector2(12.6f, 34.0f), new Vector2(10.2f, 34.0f) },
                speed = 0.95f, scale = 0.43f,
                lines = new[] { "Trixie: Chào mừng đến Quỷ Giới! Cố lên nhé, đi thẳng là tới đài phun dung nham trung tâm đấy!", "Trixie: Đội cổ vũ bọn mình tập ở cổng tây mỗi tối để đón khách từ thế giới bên kia~" }
            },
            new ResidentDef
            {
                objName = "DemonPack_17_GreatswordDemon",
                fileBase = "DemonPack_17_GreatswordDemon",
                prompt = "[E] Ravina (Nữ quỷ Đại Kiếm)",
                pivotPadPx = 4f,
                route = new[] { new Vector2(22.8f, 14.2f), new Vector2(25.4f, 14.2f), new Vector2(25.4f, 18.2f), new Vector2(22.8f, 18.2f) },
                speed = 0.80f, scale = 0.46f,
                lines = new[] { "Ravina: Thanh huyết kiếm này nặng bằng cả tảng đá bazan, chỉ người của Quỷ Giới mới vung nổi.", "Ravina: Có gan thì lên thềm phía bắc diện kiến Nữ Chúa đi." }
            },
            new ResidentDef
            {
                objName = "DemonPack_18_RedBunnyImp",
                fileBase = "DemonPack_18_RedBunnyImp",
                prompt = "[E] Pippa (Thỏ Đỏ tinh nghịch)",
                pivotPadPx = 5f,
                route = new[] { new Vector2(26.8f, 25.0f), new Vector2(30.2f, 25.0f), new Vector2(30.2f, 27.6f), new Vector2(26.8f, 27.6f) },
                speed = 0.92f, scale = 0.44f,
                lines = new[] { "Pippa: Hehe, bộ đồ thỏ đỏ này hợp với ánh lửa dung nham quá trời luôn đúng không?", "Pippa: Nếu thấy đói thì nhớ ghé phố nam nhé!" }
            },
            new ResidentDef
            {
                objName = "DemonPack_19_AerobicsSuccubus",
                fileBase = "DemonPack_19_AerobicsSuccubus",
                prompt = "[E] Moxi (Succubus năng động)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(33.8f, 25.0f), new Vector2(37.2f, 25.0f), new Vector2(37.2f, 27.6f), new Vector2(33.8f, 27.6f) },
                speed = 0.94f, scale = 0.44f,
                lines = new[] { "Moxi: Một, hai, ba, bốn! Khởi động nóng người lên trước khi đi săn ở Quỷ Giới nào!", "Moxi: Nhịp điệu sôi động giúp bọn mình quên đi cái nóng của núi lửa đấy~" }
            },
            new ResidentDef
            {
                objName = "DemonPack_20_GreenWingSuccubus",
                fileBase = "DemonPack_20_GreenWingSuccubus",
                prompt = "[E] Morriga (Succubus cánh đêm)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(26.8f, 36.2f), new Vector2(30.2f, 36.2f), new Vector2(30.2f, 39.2f), new Vector2(26.8f, 39.2f) },
                speed = 0.84f, scale = 0.45f,
                lines = new[] { "Morriga: Đêm ở Quỷ Giới không bao giờ tàn — rất hợp cho những cuộc gặp gỡ thú vị.", "Morriga: Ánh mắt ngươi thật bình tĩnh giữa biển lửa này... ta thích đấy." }
            },
            new ResidentDef
            {
                objName = "DemonPack_21_FlameCrownDemon",
                fileBase = "DemonPack_21_FlameCrownDemon",
                prompt = "[E] Pyra (Nữ quỷ Vương Miện Lửa)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(38.6f, 14.2f), new Vector2(41.2f, 14.2f), new Vector2(41.2f, 18.2f), new Vector2(38.6f, 18.2f) },
                speed = 0.82f, scale = 0.46f,
                lines = new[] { "Pyra: Ngọn lửa giữa cặp sừng ta không bao giờ tắt, kể cả trong bóng tối sâu nhất.", "Pyra: Cẩn thận đừng lại gần đôi bàn tay rực cháy này nếu ngươi sợ bỏng." }
            },
            new ResidentDef
            {
                objName = "DemonPack_22_PonytailLeotard",
                fileBase = "DemonPack_22_PonytailLeotard",
                prompt = "[E] Vespera (Quỷ nữ tóc bạc)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(29.0f, 6.2f), new Vector2(35.0f, 6.2f), new Vector2(35.0f, 8.2f), new Vector2(29.0f, 8.2f) },
                speed = 0.84f, scale = 0.45f,
                lines = new[] { "Vespera: Phía sau Thành lũy là khu vực yên tĩnh nhất để ngắm dung nham chảy.", "Vespera: Không phải ai cũng đủ dũng khí vòng ra tận đại lộ bắc này đâu." }
            },
            new ResidentDef
            {
                objName = "DemonPack_23_ChainTailDemon",
                fileBase = "DemonPack_23_ChainTailDemon",
                prompt = "[E] Malice (Quỷ nữ Xích Vĩ)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(14.6f, 23.0f), new Vector2(19.6f, 23.0f), new Vector2(19.6f, 24.6f), new Vector2(14.6f, 24.6f) },
                speed = 0.82f, scale = 0.45f,
                lines = new[] { "Malice: Sợi xích bạc trên đuôi là kỷ vật của gia tộc Hắc Thạch nhà ta.", "Malice: Khu dân cư phía tây tuy tối nhưng luôn ấm áp nhờ ánh đèn địa ngục." }
            },
            new ResidentDef
            {
                objName = "DemonPack_24_ShortHairBikini",
                fileBase = "DemonPack_24_ShortHairBikini",
                prompt = "[E] Ashra (Quỷ nữ Tro Trắng)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(14.6f, 39.4f), new Vector2(19.6f, 39.4f), new Vector2(19.6f, 41.2f), new Vector2(14.6f, 41.2f) },
                speed = 0.88f, scale = 0.44f,
                lines = new[] { "Ashra: Trời ở Quỷ Giới nóng quanh năm, mặc gọn gàng thế này mới thoải mái chứ!", "Ashra: Lúc nào rảnh qua hồ dung nham phía nam hóng gió với tôi nhé~" }
            },
            new ResidentDef
            {
                objName = "DemonPack_25_CrimsonArmorWing",
                fileBase = "DemonPack_25_CrimsonArmorWing",
                prompt = "[E] Seraphis (Hộ vệ Huyết Dực)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(53.8f, 29.8f), new Vector2(56.8f, 29.8f), new Vector2(56.8f, 34.2f), new Vector2(53.8f, 34.2f) },
                speed = 0.80f, scale = 0.46f,
                lines = new[] { "Seraphis: Ta canh giữ mặt sau Bia Cổ Ngữ Huyết Ấn phía đông này.", "Seraphis: Đôi cánh và giáp vàng của ta được rèn từ ngọn lửa bất diệt của kinh thành." }
            },
            new ResidentDef
            {
                objName = "DemonPack_26_EyepatchClubDemon",
                fileBase = "DemonPack_26_EyepatchClubDemon",
                prompt = "[E] Kuroha (Đấu sĩ Bịt Mắt)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(26.8f, 54.0f), new Vector2(37.2f, 54.0f), new Vector2(37.2f, 56.2f), new Vector2(26.8f, 56.2f) },
                speed = 0.86f, scale = 0.45f,
                lines = new[] { "Kuroha: Chùy gai hay trường kiếm? Cứ chọn một món rồi bước vào đại lộ nam tỷ thí với ta!", "Kuroha: Con mắt bị che không phải yếu điểm đâu — đừng chủ quan đấy!" }
            },
            new ResidentDef
            {
                objName = "DemonPack_27_WingedStreetDemon",
                fileBase = "DemonPack_27_WingedStreetDemon",
                prompt = "[E] Zora (Ác ma Phố Đêm)",
                pivotPadPx = 6f,
                route = new[] { new Vector2(33.8f, 36.2f), new Vector2(37.2f, 36.2f), new Vector2(37.2f, 39.2f), new Vector2(33.8f, 39.2f) },
                speed = 0.90f, scale = 0.44f,
                lines = new[] { "Zora: Thấy quảng trường trung tâm đông vui chưa? Giờ Quỷ Giới náo nhiệt nhất từ trước tới nay!", "Zora: Áo phông kiểu nhân loại mặc phối với cánh dơi chất lắm đúng không~" }
            },
            new ResidentDef
            {
                objName = "DemonPack_28_WhiteBobSuitDemon",
                fileBase = "DemonPack_28_WhiteBobSuitDemon",
                prompt = "[E] Selina (Quản sự Hắc Vest)",
                pivotPadPx = 7f,
                route = new[] { new Vector2(40.2f, 22.0f), new Vector2(43.0f, 22.0f), new Vector2(43.0f, 26.2f), new Vector2(40.2f, 26.2f) },
                speed = 0.85f, scale = 0.45f,
                lines = new[] { "Selina: Công việc sổ sách ở khu phố đông lúc nào cũng chất đống, nhưng vẫn phải ăn mặc thật bảnh chứ.", "Selina: Nếu muốn gặp Nữ Chúa hoặc tra thông tin Quỷ Giới, cứ hỏi ta bất cứ lúc nào." }
            },
        };

        int added = 0;
        for (int i = 0; i < defs.Length; i++)
        {
            ResidentDef d = defs[i];
            string path = $"{PackFolder}/{d.fileBase}Sheet.png";
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[SetupDemonRealmResidents] Missing sheet: {path}");
                continue;
            }
            Sprite[][] f = SliceSheet(path, d.fileBase, d.pivotPadPx);
            if (f == null || f[0][0] == null) continue;

            CreateResident(
                demonRoot.transform, demonMap, player, hud, spriteMat,
                d.objName, d.prompt, f, d.route, d.speed, 9f, d.scale, d.lines);
            added++;
        }

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log($"[SetupDemonRealmResidents] Cleaned duplicates (kept DemonResident_1 only) and added {added} unique Demon Realm residents!");
    }

    private static void CreateResident(
        Transform demonRoot,
        FantasiaDemonRealmMap25D demonMap,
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
        Transform existing = demonRoot.Find(objName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject go = new GameObject(objName);
        go.transform.SetParent(demonRoot, false);
        Vector2 startLocal = demonMap.GridToLocal(gridRoute[0].x, gridRoute[0].y);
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
            wp.GetArrayElementAtIndex(i).vector2Value = demonMap.GridToLocal(gridRoute[i].x, gridRoute[i].y);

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
