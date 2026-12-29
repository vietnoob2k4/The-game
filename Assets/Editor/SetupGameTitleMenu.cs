using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Configures the widescreen Title Screen key art & crest textures,
/// creates GameSystemRoot in SampleScene.unity with GameSaveSystem25D and GameTitleMenu25D,
/// and wires all scene references automatically so the game boots cleanly onto the opening screen.
/// </summary>
// [InitializeOnLoad] disabled to speed up Unity Editor startup & prevent fresh-clone freezes; run via Tools/ menu when needed.
public static class SetupGameTitleMenu
{
    private const string MarkerPath = "Library/SetupGameTitleMenu_v1.done";
    private const string TargetScenePath = "Assets/Scenes/SampleScene.unity";
    private const string RootName = "GameSystemRoot";
    private const string BgPath = "Assets/Sprites/UI/title_bg_fantasia.png";
    private const string CrestPath = "Assets/Sprites/UI/title_crest.png";
    private const string PixelDir = "Assets/Resources/TitlePixel/";

    static SetupGameTitleMenu()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (File.Exists(MarkerPath)) return;
            RunSetup(silent: true);
        };
    }

    [MenuItem("Tools/Setup Game Title Menu & Save System")]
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

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Texture2D bgTex = ConfigureUITexture(BgPath, isAlpha: false);
        Texture2D crestTex = ConfigureUITexture(CrestPath, isAlpha: true);

        Texture2D pxSky = ConfigurePixelTexture(PixelDir + "title_px_sky.png", isAlpha: false, repeatU: false);
        Texture2D pxStars = ConfigurePixelTexture(PixelDir + "title_px_stars.png", isAlpha: true, repeatU: true);
        Texture2D pxMoon = ConfigurePixelTexture(PixelDir + "title_px_moon.png", isAlpha: true, repeatU: false);
        Texture2D pxClouds = ConfigurePixelTexture(PixelDir + "title_px_clouds.png", isAlpha: true, repeatU: true);
        Texture2D pxFarRidge = ConfigurePixelTexture(PixelDir + "title_px_far_ridge.png", isAlpha: true, repeatU: true);
        Texture2D pxMidWorld = ConfigurePixelTexture(PixelDir + "title_px_mid_world.png", isAlpha: true, repeatU: true);
        Texture2D pxFgTrees = ConfigurePixelTexture(PixelDir + "title_px_fg_trees.png", isAlpha: true, repeatU: true);
        Texture2D pxLogoFantasia = ConfigurePixelTexture(PixelDir + "title_logo_fantasia.png", isAlpha: true, repeatU: false);
        Texture2D pxLogoChronicles = ConfigurePixelTexture(PixelDir + "title_logo_chronicles.png", isAlpha: true, repeatU: false);

        ZoneTransitionManager25D zm = Object.FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        PlayerMover25D player = Object.FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = Object.FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        PlayerSpriteAnimator25D anim = Object.FindAnyObjectByType<PlayerSpriteAnimator25D>(FindObjectsInactive.Include);
        CameraFollow25D camFollow = Object.FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
        GameHUD25D hud = Object.FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        GameObject oldRoot = FindRoot(RootName);
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject root = new GameObject(RootName);
        GameSaveSystem25D saveSys = root.AddComponent<GameSaveSystem25D>();
        GameTitleMenu25D titleMenu = root.AddComponent<GameTitleMenu25D>();
        MobileControls25D mobileControls = root.AddComponent<MobileControls25D>();

        SerializedObject mSo = new SerializedObject(mobileControls);
        mSo.FindProperty("hud").objectReferenceValue = hud;
        mSo.FindProperty("inventory").objectReferenceValue = inv;
        mSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject sSo = new SerializedObject(saveSys);
        sSo.FindProperty("zoneManager").objectReferenceValue = zm;
        sSo.FindProperty("playerMover").objectReferenceValue = player;
        sSo.FindProperty("inventory").objectReferenceValue = inv;
        sSo.FindProperty("playerAnimator").objectReferenceValue = anim;
        sSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
        sSo.FindProperty("hud").objectReferenceValue = hud;
        sSo.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject tSo = new SerializedObject(titleMenu);
        tSo.FindProperty("saveSystem").objectReferenceValue = saveSys;
        tSo.FindProperty("hud").objectReferenceValue = hud;
        tSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
        tSo.FindProperty("titleBackground").objectReferenceValue = bgTex;
        tSo.FindProperty("titleCrest").objectReferenceValue = crestTex;
        tSo.FindProperty("pxSky").objectReferenceValue = pxSky;
        tSo.FindProperty("pxStars").objectReferenceValue = pxStars;
        tSo.FindProperty("pxMoon").objectReferenceValue = pxMoon;
        tSo.FindProperty("pxClouds").objectReferenceValue = pxClouds;
        tSo.FindProperty("pxFarRidge").objectReferenceValue = pxFarRidge;
        tSo.FindProperty("pxMidWorld").objectReferenceValue = pxMidWorld;
        tSo.FindProperty("pxFgTrees").objectReferenceValue = pxFgTrees;
        tSo.FindProperty("pxLogoFantasia").objectReferenceValue = pxLogoFantasia;
        tSo.FindProperty("pxLogoChronicles").objectReferenceValue = pxLogoChronicles;
        tSo.FindProperty("openTitleOnStart").boolValue = true;
        tSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Directory.CreateDirectory(Path.GetDirectoryName(MarkerPath));
        File.WriteAllText(MarkerPath, "ok");

        Debug.Log("[SetupGameTitleMenu] Created GameSystemRoot with Pixel Parallax Title Screen, pixel-serif logo, 6-slot Save/Load system, and Settings panel.");
    }

    private static Texture2D ConfigurePixelTexture(string assetPath, bool isAlpha, bool repeatU)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapModeU = repeatU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 2048;
            imp.alphaIsTransparency = isAlpha;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    private static Texture2D ConfigureUITexture(string assetPath, bool isAlpha)
    {
        if (!File.Exists(assetPath)) return null;
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 2048;
            imp.alphaIsTransparency = isAlpha;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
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
