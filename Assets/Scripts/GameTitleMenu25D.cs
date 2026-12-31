using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Full-screen minimalist pixel-art parallax JRPG Title Screen & In-Game Pause Menu:
/// - Horizontally scrolling multi-layer pixel-art world (sky, drifting stars, huge stepped moon, clouds,
///   far mountains, Fantasia/Real-World landmark loop, foreground trees & grass)
/// - Crisp chiseled pixel-serif title logo ("FANTASIA CHRONICLES — Giữa Thực Tại & Dị Giới")
/// - Centered narrow stacked buttons: Tiếp tục, Chơi mới, Tải game, Cài đặt, Thoát game
/// - Rich 6-slot Save/Load browser displaying real game progress bar, %, zone, Lv, wallet, companions, playtime
/// - Live Settings panel (volume, zoom sensitivity, UI scale, camera smooth, fullscreen, hotkeys hint)
/// </summary>
[DisallowMultipleComponent]
public class GameTitleMenu25D : MonoBehaviour
{
    public enum MenuState
    {
        Closed,
        Title,
        Pause,
        SaveBrowser,
        LoadBrowser,
        Archive,
        Settings,
        ConfirmNewGame,
        NewGameSetup,
        Online,
        ConfirmReturnTitle,
        ConfirmDeleteSlot,
        Achievements
    }

    public enum TitleTheme
    {
        Default = 0,
        Tet = 1,
        Christmas = 2,
        Halloween = 3,
        NewYear = 4
    }

    private struct ThemeAssets
    {
        public string key;
        public string label;
        public Color swatch;
        public Color barColor;
        public Color diamondColor;
        public Color ridgeTint;
        public float starAlpha;
        public Texture2D sky;
        public Texture2D moon;
        public Texture2D clouds;
        public Texture2D midWorld;
        public Texture2D fgFrame;
    }

    private const string ThemePrefsKey = "Fantasia_TitleTheme";

    private struct Ember
    {
        public float x;
        public float y;
        public float speedY;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
        public bool cyan;
    }

    public static GameTitleMenu25D Instance { get; private set; }
    public static bool IsOverlayOpen => Instance != null && Instance._state != MenuState.Closed;
    public static TitleTheme ActiveTitleTheme => Instance != null ? Instance._activeTheme : TitleTheme.Default;
    public static bool IsShowingTitleBackdrop => Instance != null && (
        Instance._state == MenuState.Title ||
        (Instance._returnState == MenuState.Title &&
         (Instance._state == MenuState.LoadBrowser || Instance._state == MenuState.Archive ||
          Instance._state == MenuState.Achievements ||
          Instance._state == MenuState.Settings || Instance._state == MenuState.ConfirmNewGame ||
          Instance._state == MenuState.NewGameSetup || Instance._state == MenuState.Online ||
          Instance._state == MenuState.ConfirmDeleteSlot)));

    [Header("System References")]
    [SerializeField] private GameSaveSystem25D saveSystem;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private CameraFollow25D cameraFollow;

    [Header("Legacy Artwork (Fallback)")]
    [SerializeField] private Texture2D titleBackground;
    [SerializeField] private Texture2D titleCrest;
    [SerializeField] private bool openTitleOnStart = true;

    [Header("Pixel Parallax Title Artwork (Auto-loaded from Resources/TitlePixel if unassigned)")]
    [SerializeField] private Texture2D pxSky;
    [SerializeField] private Texture2D pxStars;
    [SerializeField] private Texture2D pxMoon;
    [SerializeField] private Texture2D pxClouds;
    [SerializeField] private Texture2D pxFarRidge;
    [SerializeField] private Texture2D pxMidWorld;
    [SerializeField] private Texture2D pxFgTrees;
    [SerializeField] private Texture2D pxLogoFantasia;
    [SerializeField] private Texture2D pxLogoChronicles;

    [Header("Pixel Parallax Scroll Speeds (UV/sec)")]
    [SerializeField] private float scrollStarsSpeed = 0.0022f;
    [SerializeField] private float scrollCloudsSpeed = 0.0085f;
    [SerializeField] private float scrollFarRidgeSpeed = 0.0055f;
    [SerializeField] private float scrollMidWorldSpeed = 0.0145f;
    [SerializeField] private float scrollFgTreesSpeed = 0.0310f;

    private MenuState _state = MenuState.Closed;
    private MenuState _returnState = MenuState.Title;
    private int _selectedTitleBtn;
    private int _pendingDeleteSlot = -1;
    private TitleTheme _activeTheme = TitleTheme.Default;
    private bool _themePickerOpen;
    private ThemeAssets[] _themes;
    private Ember[] _embers;
    private float _animTime;
    private float _savedTimeScale = 1f;
    private GameArchiveUI25D _archiveUI;

    // Reusable textures
    private Texture2D _texObsidian;
    private Texture2D _texPanel;
    private Texture2D _texCard;
    private Texture2D _texCardHover;
    private Texture2D _texBtnNormal;
    private Texture2D _texBtnHover;
    private Texture2D _texBtnPrimary;
    private Texture2D _texBtnDanger;
    private Texture2D _texGold;
    private Texture2D _texGoldDim;
    private Texture2D _texCyan;
    private Texture2D _texBarTrack;
    private Texture2D _texBarFill;
    private Texture2D _texSoftGlowGold;
    private Texture2D _texSoftGlowCyan;
    private Texture2D _texDimOverlay;
    private Texture2D _texBorderSlate;
    private Texture2D _texWhite;
    private Texture2D _texCenterScrim;
    private Texture2D _texPxBtnNormal;
    private Texture2D _texPxBtnActive;
    private Texture2D _texPxBtnBorder;
    private Texture2D _texPxBarGold;
    private Texture2D _texPxSakura;
    private Texture2D _texPxGoldBright;

    // Styles
    private GUIStyle _eyebrowStyle;
    private GUIStyle _logoMainStyle;
    private GUIStyle _logoShadowStyle;
    private GUIStyle _subtitleStyle;
    private GUIStyle _menuBtnStyle;
    private GUIStyle _menuBtnSelStyle;
    private GUIStyle _menuSubStyle;
    private GUIStyle _pxBtnLabelStyle;
    private GUIStyle _pxBtnLabelSelStyle;
    private GUIStyle _pxHintCenterStyle;
    private GUIStyle _pxHintLeftStyle;
    private GUIStyle _themeBtnStyle;
    private GUIStyle _themeItemStyle;
    private GUIStyle _themeItemSelStyle;
    private GUIStyle _modalTitleStyle;
    private GUIStyle _cardTitleStyle;
    private GUIStyle _cardTextStyle;
    private GUIStyle _cardMutedStyle;
    private GUIStyle _badgeGoldStyle;
    private GUIStyle _badgeCyanStyle;
    private GUIStyle _actionBtnStyle;
    private GUIStyle _primaryBtnStyle;
    private GUIStyle _dangerBtnStyle;
    private GUIStyle _barPctStyle;
    private GUIStyle _versionStyle;
    private GUIStyle _settingLabelStyle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveReferences();
        LoadParallaxTexturesIfNeeded();
        LoadThemeAssets();
        _activeTheme = (TitleTheme)Mathf.Clamp(PlayerPrefs.GetInt(ThemePrefsKey, 0), 0, 4);
        BuildTextures();
        BuildEmbers();

        if (hud != null) hud.OnMenuButtonPressed += OpenPauseMenu;
    }

    private void Start()
    {
        if (openTitleOnStart)
        {
            SetState(MenuState.Title);
        }
        else
        {
            SetState(MenuState.Closed);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (hud != null) hud.OnMenuButtonPressed -= OpenPauseMenu;
        if (Time.timeScale == 0f) Time.timeScale = 1f;

        DestroyTex(_texObsidian);
        DestroyTex(_texPanel);
        DestroyTex(_texCard);
        DestroyTex(_texCardHover);
        DestroyTex(_texBtnNormal);
        DestroyTex(_texBtnHover);
        DestroyTex(_texBtnPrimary);
        DestroyTex(_texBtnDanger);
        DestroyTex(_texGold);
        DestroyTex(_texGoldDim);
        DestroyTex(_texCyan);
        DestroyTex(_texBarTrack);
        DestroyTex(_texBarFill);
        DestroyTex(_texSoftGlowGold);
        DestroyTex(_texSoftGlowCyan);
        DestroyTex(_texDimOverlay);
        DestroyTex(_texBorderSlate);
        DestroyTex(_texWhite);
        DestroyTex(_texCenterScrim);
        DestroyTex(_texPxBtnNormal);
        DestroyTex(_texPxBtnActive);
        DestroyTex(_texPxBtnBorder);
        DestroyTex(_texPxBarGold);
        DestroyTex(_texPxSakura);
        DestroyTex(_texPxGoldBright);
        _archiveUI?.Dispose();
        _archiveUI = null;
    }

    private void LoadParallaxTexturesIfNeeded()
    {
        if (pxSky == null) pxSky = Resources.Load<Texture2D>("TitlePixel/title_px_sky");
        if (pxStars == null) pxStars = Resources.Load<Texture2D>("TitlePixel/title_px_stars");
        if (pxMoon == null) pxMoon = Resources.Load<Texture2D>("TitlePixel/title_px_moon");
        if (pxClouds == null) pxClouds = Resources.Load<Texture2D>("TitlePixel/title_px_clouds");
        if (pxFarRidge == null) pxFarRidge = Resources.Load<Texture2D>("TitlePixel/title_px_far_ridge");
        if (pxMidWorld == null) pxMidWorld = Resources.Load<Texture2D>("TitlePixel/title_px_mid_world");
        if (pxFgTrees == null) pxFgTrees = Resources.Load<Texture2D>("TitlePixel/title_px_fg_trees");
        if (pxLogoFantasia == null) pxLogoFantasia = Resources.Load<Texture2D>("TitlePixel/title_logo_fantasia");
        if (pxLogoChronicles == null) pxLogoChronicles = Resources.Load<Texture2D>("TitlePixel/title_logo_chronicles");

        ConfigureRuntimeTexture(pxSky, repeatU: false);
        ConfigureRuntimeTexture(pxMoon, repeatU: false);
        ConfigureRuntimeTexture(pxLogoFantasia, repeatU: false);
        ConfigureRuntimeTexture(pxLogoChronicles, repeatU: false);
        ConfigureRuntimeTexture(pxStars, repeatU: true);
        ConfigureRuntimeTexture(pxClouds, repeatU: true);
        ConfigureRuntimeTexture(pxFarRidge, repeatU: true);
        ConfigureRuntimeTexture(pxMidWorld, repeatU: true);
        ConfigureRuntimeTexture(pxFgTrees, repeatU: true);
    }

    private void LoadThemeAssets()
    {
        _themes = new ThemeAssets[5];
        _themes[0] = new ThemeAssets
        {
            key = "default",
            label = "Mặc định",
            swatch = new Color(0.38f, 0.84f, 0.94f, 1f),
            barColor = new Color(0.957f, 0.847f, 0.525f, 0.98f),
            diamondColor = new Color(0.38f, 0.84f, 0.94f, 1f),
            ridgeTint = Color.white,
            starAlpha = 1f
        };
        _themes[1] = CreateThemePack("tet", "Tết",
            new Color(0.90f, 0.24f, 0.24f, 1f),
            new Color(0.98f, 0.82f, 0.30f, 0.98f),
            new Color(0.96f, 0.28f, 0.28f, 1f),
            new Color(0.76f, 0.42f, 0.44f, 0.55f),
            0.35f);
        _themes[2] = CreateThemePack("christmas", "Giáng Sinh",
            new Color(0.88f, 0.28f, 0.30f, 1f),
            new Color(0.92f, 0.30f, 0.32f, 0.98f),
            new Color(0.72f, 0.94f, 1.00f, 1f),
            new Color(0.62f, 0.78f, 0.94f, 0.55f),
            0.78f);
        _themes[3] = CreateThemePack("halloween", "Halloween",
            new Color(1.00f, 0.56f, 0.16f, 1f),
            new Color(1.00f, 0.58f, 0.18f, 0.98f),
            new Color(0.66f, 0.96f, 0.38f, 1f),
            new Color(0.58f, 0.36f, 0.62f, 0.60f),
            0.48f);
        _themes[4] = CreateThemePack("newyear", "Năm Mới",
            new Color(1.00f, 0.88f, 0.36f, 1f),
            new Color(1.00f, 0.88f, 0.38f, 0.98f),
            new Color(0.36f, 0.88f, 1.00f, 1f),
            new Color(0.58f, 0.66f, 0.92f, 0.42f),
            0.95f);
    }

    private static ThemeAssets CreateThemePack(string key, string label, Color swatch, Color bar, Color diamond, Color ridgeTint, float starAlpha)
    {
        string p = $"TitlePixel/Themes/{key}/";
        ThemeAssets t = new ThemeAssets
        {
            key = key,
            label = label,
            swatch = swatch,
            barColor = bar,
            diamondColor = diamond,
            ridgeTint = ridgeTint,
            starAlpha = starAlpha,
            sky = Resources.Load<Texture2D>(p + "sky"),
            moon = Resources.Load<Texture2D>(p + "moon"),
            clouds = Resources.Load<Texture2D>(p + "clouds"),
            midWorld = Resources.Load<Texture2D>(p + "mid_world"),
            fgFrame = Resources.Load<Texture2D>(p + "fg_frame"),
        };
        ConfigureRuntimeTexture(t.sky, repeatU: false);
        ConfigureRuntimeTexture(t.moon, repeatU: false);
        ConfigureRuntimeTexture(t.clouds, repeatU: true);
        ConfigureRuntimeTexture(t.midWorld, repeatU: true);
        ConfigureRuntimeTexture(t.fgFrame, repeatU: false);
        return t;
    }

    public void SetTitleTheme(TitleTheme theme)
    {
        _activeTheme = theme;
        PlayerPrefs.SetInt(ThemePrefsKey, (int)theme);
        PlayerPrefs.Save();
    }

    private ThemeAssets CurrentThemeAssets
    {
        get
        {
            int idx = Mathf.Clamp((int)_activeTheme, 0, (_themes != null ? _themes.Length - 1 : 0));
            return _themes != null && _themes.Length > idx ? _themes[idx] : default;
        }
    }

    private static void ConfigureRuntimeTexture(Texture2D tex, bool repeatU)
    {
        if (tex == null) return;
        tex.filterMode = FilterMode.Point;
        tex.wrapModeU = repeatU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        tex.wrapModeV = TextureWrapMode.Clamp;
    }

    private void ResolveReferences()
    {
        if (saveSystem == null) saveSystem = GetComponent<GameSaveSystem25D>();
        if (saveSystem == null) saveSystem = FindAnyObjectByType<GameSaveSystem25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (cameraFollow == null) cameraFollow = FindAnyObjectByType<CameraFollow25D>(FindObjectsInactive.Include);
    }

    private void BuildTextures()
    {
        _texObsidian = MakeTex(new Color(0.05f, 0.06f, 0.11f, 0.88f));
        _texPanel = MakeTex(new Color(0.07f, 0.09f, 0.15f, 0.96f));
        _texCard = MakeTex(new Color(0.11f, 0.13f, 0.20f, 0.95f));
        _texCardHover = MakeTex(new Color(0.15f, 0.19f, 0.28f, 0.98f));
        _texBtnNormal = MakeTex(new Color(0.08f, 0.10f, 0.17f, 0.78f));
        _texBtnHover = MakeTex(new Color(0.18f, 0.22f, 0.34f, 0.92f));
        _texBtnPrimary = MakeTex(new Color(0.56f, 0.42f, 0.14f, 0.95f));
        _texBtnDanger = MakeTex(new Color(0.48f, 0.15f, 0.18f, 0.95f));
        _texGold = MakeTex(new Color(0.93f, 0.77f, 0.38f, 1f));
        _texGoldDim = MakeTex(new Color(0.68f, 0.54f, 0.25f, 0.85f));
        _texCyan = MakeTex(new Color(0.38f, 0.84f, 0.94f, 1f));
        _texBarTrack = MakeTex(new Color(0.04f, 0.05f, 0.08f, 1f));
        _texBarFill = MakeTex(new Color(0.28f, 0.64f, 0.94f, 1f));
        _texDimOverlay = MakeTex(new Color(0.03f, 0.04f, 0.08f, 0.72f));
        _texBorderSlate = MakeTex(new Color(0.26f, 0.30f, 0.42f, 0.95f));
        _texWhite = MakeTex(Color.white);
        _texSoftGlowGold = MakeRadialDot(new Color(1.0f, 0.87f, 0.48f, 1f));
        _texSoftGlowCyan = MakeRadialDot(new Color(0.50f, 0.90f, 1.0f, 1f));
        _texCenterScrim = MakeCenterScrim(new Color(0.035f, 0.047f, 0.094f, 0.46f));
        _texPxBtnNormal = MakeTex(new Color(0.063f, 0.082f, 0.149f, 0.88f));
        _texPxBtnActive = MakeTex(new Color(0.173f, 0.141f, 0.086f, 0.94f));
        _texPxBtnBorder = MakeTex(new Color(0.769f, 0.808f, 0.894f, 0.82f));
        _texPxBarGold = MakeTex(new Color(0.957f, 0.847f, 0.525f, 0.98f));
        _texPxSakura = MakeTex(new Color(0.949f, 0.698f, 0.792f, 1f));
        _texPxGoldBright = MakeTex(new Color(1.0f, 0.871f, 0.361f, 1f));
    }

    private void BuildEmbers()
    {
        _embers = new Ember[42];
        for (int i = 0; i < _embers.Length; i++)
        {
            _embers[i] = new Ember
            {
                x = Random.value,
                y = Random.value,
                speedY = Random.Range(0.018f, 0.055f),
                swayAmp = Random.Range(0.008f, 0.026f),
                swayFreq = Random.Range(0.6f, 1.6f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(4f, 13f),
                cyan = Random.value > 0.62f
            };
        }
    }

    public void OpenPauseMenu()
    {
        if (_state != MenuState.Closed) return;
        if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen) return;
        SetState(MenuState.Pause);
    }

    public void OpenTitleFromExternal()
    {
        SetState(MenuState.Title);
    }

    private void SetState(MenuState next)
    {
        MenuState prevState = _state;
        _state = next;
        bool open = next != MenuState.Closed;
        if (prevState != next && Time.frameCount > 2)
        {
            if (prevState == MenuState.Closed && next == MenuState.Pause) GameAudioManager25D.PlayUiOpen();
            else if (next == MenuState.Closed && prevState == MenuState.Pause) GameAudioManager25D.PlayUiClose();
            else if (next != MenuState.Title) GameAudioManager25D.PlayUiClick();
        }

        if (open)
        {
            if (Time.timeScale > 0f) _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen)
            {
                NPCDrawer25D.Instance.Close();
            }
            if (next == MenuState.Title || next == MenuState.SaveBrowser || next == MenuState.LoadBrowser)
            {
                if (saveSystem != null) saveSystem.RefreshSlotCache();
            }
        }
        else
        {
            Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
        }

        if (hud != null)
        {
            hud.IsHiddenForTitle = (next == MenuState.Title) ||
                ((next == MenuState.LoadBrowser || next == MenuState.Archive || next == MenuState.Achievements || next == MenuState.Settings || next == MenuState.ConfirmNewGame || next == MenuState.NewGameSetup || next == MenuState.Online || next == MenuState.ConfirmDeleteSlot) &&
                 (_returnState == MenuState.Title));
        }
        if (cameraFollow != null)
        {
            cameraFollow.InputEnabled = !open;
        }
    }

    private void Update()
    {
        _animTime += Time.unscaledDeltaTime;

        if (_embers != null && (_state == MenuState.Title || _returnState == MenuState.Title && _state != MenuState.Closed))
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _embers.Length; i++)
            {
                _embers[i].y -= _embers[i].speedY * dt;
                if (_embers[i].y < -0.05f)
                {
                    _embers[i].y = 1.05f;
                    _embers[i].x = Random.value;
                }
            }
        }

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (_state == MenuState.Closed)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                bool blocked = (hud != null && hud.IsAnyPanelOpen) || (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen);
                if (!blocked) SetState(MenuState.Pause);
            }
            return;
        }

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (_state == MenuState.Title && _themePickerOpen)
            {
                _themePickerOpen = false;
                return;
            }
            if (_state == MenuState.Archive && _archiveUI != null && _archiveUI.TryCloseMapViewer())
            {
                return;
            }
            if (_state == MenuState.Pause)
            {
                SetState(MenuState.Closed);
            }
            else if (_state == MenuState.SaveBrowser || _state == MenuState.LoadBrowser || _state == MenuState.Archive || _state == MenuState.Achievements || _state == MenuState.Settings ||
                     _state == MenuState.ConfirmNewGame || _state == MenuState.NewGameSetup || _state == MenuState.Online || _state == MenuState.ConfirmReturnTitle)
            {
                SetState(_returnState);
            }
            else if (_state == MenuState.ConfirmDeleteSlot)
            {
                SetState(MenuState.LoadBrowser);
            }
            return;
        }

        if (_state == MenuState.Title)
        {
            if (_themePickerOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame) { _themePickerOpen = false; }
                return;
            }
            bool hasSave = saveSystem != null && saveSystem.GetMostRecentSlotIndex() >= 0;
            int minIdx = hasSave ? 0 : 1;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                _selectedTitleBtn--;
                if (_selectedTitleBtn < minIdx) _selectedTitleBtn = 6;
            }
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            {
                _selectedTitleBtn++;
                if (_selectedTitleBtn > 6) _selectedTitleBtn = minIdx;
            }
            else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                ActivateTitleOption(_selectedTitleBtn);
            }
        }
    }

    private void ActivateTitleOption(int idx)
    {
        if (idx == 0)
        {
            int latest = saveSystem != null ? saveSystem.GetMostRecentSlotIndex() : -1;
            if (latest >= 0 && saveSystem.LoadFromSlot(latest))
            {
                SetState(MenuState.Closed);
            }
        }
        else if (idx == 1)
        {
            _returnState = MenuState.Title;
            if (saveSystem != null && saveSystem.HasActiveSession)
            {
                SetState(MenuState.ConfirmNewGame);
            }
            else
            {
                OpenNewGameSetup();
            }
        }
        else if (idx == 2)
        {
            _returnState = MenuState.Title;
            SetState(MenuState.Online);
        }
        else if (idx == 3)
        {
            _returnState = MenuState.Title;
            SetState(MenuState.LoadBrowser);
        }
        else if (idx == 4)
        {
            _returnState = MenuState.Title;
            SetState(MenuState.Archive);
        }
        else if (idx == 5)
        {
            _returnState = MenuState.Title;
            SetState(MenuState.Settings);
        }
        else if (idx == 6)
        {
            QuitGame();
        }
    }

    private void InitStyles()
    {
        if (_logoMainStyle != null) return;

        _eyebrowStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.84f, 0.72f, 0.44f, 0.92f) }
        };
        _logoMainStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 54,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.99f, 0.90f, 0.62f, 1f) }
        };
        _logoShadowStyle = new GUIStyle(_logoMainStyle)
        {
            normal = { textColor = new Color(0.05f, 0.04f, 0.08f, 0.92f) }
        };
        _subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            fontStyle = FontStyle.Italic,
            normal = { textColor = new Color(0.86f, 0.90f, 0.98f, 0.94f) }
        };
        _menuBtnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(22, 16, 0, 0),
            normal = { textColor = new Color(0.92f, 0.93f, 0.97f), background = _texBtnNormal },
            hover = { textColor = new Color(1f, 0.91f, 0.62f), background = _texBtnHover },
            active = { textColor = Color.white, background = _texBtnHover }
        };
        _menuBtnSelStyle = new GUIStyle(_menuBtnStyle)
        {
            normal = { textColor = new Color(1f, 0.92f, 0.60f), background = _texBtnHover }
        };
        _menuSubStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.76f, 0.84f, 0.96f, 0.88f) }
        };
        _modalTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.98f, 0.84f, 0.45f) }
        };
        _cardTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.98f, 0.92f, 0.72f) }
        };
        _cardTextStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = false,
            normal = { textColor = new Color(0.90f, 0.93f, 0.98f) }
        };
        _cardMutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            normal = { textColor = new Color(0.66f, 0.72f, 0.84f) }
        };
        _badgeGoldStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.10f, 0.08f, 0.04f), background = _texGold }
        };
        _badgeCyanStyle = new GUIStyle(_badgeGoldStyle)
        {
            normal = { textColor = new Color(0.04f, 0.12f, 0.16f), background = _texCyan }
        };
        _actionBtnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.95f, 0.96f, 1f), background = _texBtnHover },
            hover = { textColor = new Color(1f, 0.92f, 0.62f), background = _texCardHover }
        };
        _primaryBtnStyle = new GUIStyle(_actionBtnStyle)
        {
            normal = { textColor = new Color(1f, 0.96f, 0.84f), background = _texBtnPrimary },
            hover = { textColor = Color.white, background = _texGoldDim }
        };
        _dangerBtnStyle = new GUIStyle(_actionBtnStyle)
        {
            normal = { textColor = new Color(1f, 0.88f, 0.88f), background = _texBtnDanger }
        };
        _barPctStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        _versionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.LowerRight,
            normal = { textColor = new Color(0.75f, 0.78f, 0.88f, 0.72f) }
        };
        _settingLabelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.92f, 0.94f, 0.98f) }
        };
        _pxBtnLabelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.957f, 0.965f, 0.988f, 1f) }
        };
        _pxBtnLabelSelStyle = new GUIStyle(_pxBtnLabelStyle)
        {
            normal = { textColor = new Color(1.0f, 0.871f, 0.361f, 1f) }
        };
        _pxHintCenterStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.855f, 0.894f, 0.973f, 0.82f) }
        };
        _pxHintLeftStyle = new GUIStyle(_pxHintCenterStyle)
        {
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.855f, 0.894f, 0.973f, 0.74f) }
        };
        _themeBtnStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.98f, 0.94f, 0.80f, 1f) }
        };
        _themeItemStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.90f, 0.92f, 0.97f, 1f) }
        };
        _themeItemSelStyle = new GUIStyle(_themeItemStyle)
        {
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.871f, 0.361f, 1f) }
        };
    }

    private void OnGUI()
    {
        if (_state == MenuState.Closed) return;

        InitStyles();
        int prevDepth = GUI.depth;
        GUI.depth = -1000;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        bool onTitleBackdrop = _state == MenuState.Title || (_returnState == MenuState.Title &&
            (_state == MenuState.LoadBrowser || _state == MenuState.Archive || _state == MenuState.Achievements || _state == MenuState.Settings || _state == MenuState.ConfirmNewGame || _state == MenuState.NewGameSetup || _state == MenuState.Online || _state == MenuState.ConfirmDeleteSlot));

        bool fullMapViewer = _state == MenuState.Archive && _archiveUI != null && _archiveUI.IsMapViewerOpen;
        if (!fullMapViewer)
        {
            if (onTitleBackdrop)
            {
                DrawTitleBackdrop(vw, vh);
            }
            else
            {
                GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _texDimOverlay);
            }
        }

        switch (_state)
        {
            case MenuState.Title:
                DrawTitleMenu(vw, vh);
                break;
            case MenuState.Pause:
                DrawPauseMenu(vw, vh);
                break;
            case MenuState.SaveBrowser:
                DrawSlotBrowser(vw, vh, saveMode: true);
                break;
            case MenuState.LoadBrowser:
                DrawSlotBrowser(vw, vh, saveMode: false);
                break;
            case MenuState.Archive:
                if (_archiveUI == null) _archiveUI = new GameArchiveUI25D();
                _archiveUI.Draw(vw, vh, saveSystem, () => SetState(_returnState));
                break;
            case MenuState.Achievements:
                AchievementManager25D.EnsureInstance().DrawModalFromMenu(vw, vh, () => SetState(_returnState));
                break;
            case MenuState.Settings:
                DrawSettingsModal(vw, vh);
                break;
            case MenuState.ConfirmNewGame:
                DrawConfirmModal(vw, vh,
                    GameLocalization25D.T("BẮT ĐẦU TRÒ CHƠI MỚI?", "START A NEW GAME?"),
                    GameLocalization25D.T(
                        "Mọi tiến độ chưa lưu ở phiên hiện tại sẽ được đặt lại về đầu game (Nhà chính, Lv.1, 5,000,000đ).\nCác ô đã lưu trước đó vẫn được giữ nguyên.",
                        "Any unsaved progress in this session will reset to the beginning (Apartment, Lv.1, 5,000,000 VND).\nExisting save slots will be kept."),
                    GameLocalization25D.T("Tiếp tục", "Continue"), () => OpenNewGameSetup(), () => SetState(_returnState));
                break;
            case MenuState.NewGameSetup:
                DrawNewGameSetupModal(vw, vh);
                break;
            case MenuState.Online:
                OnlineMenuUI25D.DrawFromTitleMenu(vw, vh, () => SetState(_returnState), () => SetState(MenuState.Closed));
                break;
            case MenuState.ConfirmReturnTitle:
                DrawConfirmModal(vw, vh,
                    GameLocalization25D.T("VỀ MÀN HÌNH CHÍNH?", "RETURN TO TITLE?"),
                    GameLocalization25D.T(
                        "Bạn có muốn quay lại màn hình mở đầu? Hãy chắc chắn bạn đã lưu tiến độ hiện tại.",
                        "Return to the title screen? Make sure you saved your current progress."),
                    GameLocalization25D.T("Về Trang Chủ", "Title Screen"), () => SetState(MenuState.Title), () => SetState(MenuState.Pause));
                break;
            case MenuState.ConfirmDeleteSlot:
                string slLabel = _pendingDeleteSlot == GameSaveSystem25D.AutoSaveSlotIndex
                    ? GameLocalization25D.T("Ô TỰ ĐỘNG LƯU", "AUTO-SAVE SLOT")
                    : GameLocalization25D.T($"Ô LƯU {_pendingDeleteSlot}", $"SLOT {_pendingDeleteSlot}");
                DrawConfirmModal(vw, vh,
                    GameLocalization25D.T($"XOÁ {slLabel}?", $"DELETE {slLabel}?"),
                    GameLocalization25D.T(
                        "Dữ liệu lưu ở ô này sẽ bị xoá vĩnh viễn và không thể khôi phục.",
                        "Data stored in this slot will be permanently deleted and cannot be recovered."),
                    GameLocalization25D.T("Xoá", "Delete"), () =>
                    {
                        saveSystem?.DeleteSlot(_pendingDeleteSlot);
                        _pendingDeleteSlot = -1;
                        SetState(_returnState == MenuState.Pause ? MenuState.SaveBrowser : MenuState.LoadBrowser);
                    }, () => SetState(_returnState == MenuState.Pause ? MenuState.SaveBrowser : MenuState.LoadBrowser));
                break;
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private bool HasPixelParallaxAssets =>
        pxSky != null && pxMidWorld != null && pxLogoFantasia != null && pxLogoChronicles != null;

    private bool HasActiveThemeAssets()
    {
        if (_activeTheme == TitleTheme.Default) return false;
        ThemeAssets t = CurrentThemeAssets;
        return t.sky != null && t.midWorld != null;
    }

    private void DrawTitleBackdrop(float vw, float vh)
    {
        if (HasPixelParallaxAssets)
        {
            bool useCustomTheme = HasActiveThemeAssets();
            ThemeAssets t = CurrentThemeAssets;

            // Preserve crisp square pixels at any aspect ratio (16:9 native = 480x270)
            float screenAspect = vw / Mathf.Max(1f, vh);
            const float nativeAspect = 480f / 270f;
            float baseUvWidth = 480f / 1440f; // 1/3 of seamless 3-screen loop
            float uvWidth = baseUvWidth * (screenAspect / nativeAspect);

            // 1. Sky
            GUI.DrawTexture(new Rect(0f, 0f, vw, vh), useCustomTheme ? t.sky : pxSky, ScaleMode.StretchToFill);

            // 2. Stars drifting slowly BEHIND moon
            if (pxStars != null)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, useCustomTheme ? t.starAlpha : 1f);
                DrawSeamlessLayer(vw, vh, pxStars, Mathf.Repeat(_animTime * scrollStarsSpeed, 1f), uvWidth);
                GUI.color = prev;
            }

            // 3. Celestial centerpiece (NewYear stretches full screen for left+right firework bursts)
            Texture2D moonTex = useCustomTheme && t.moon != null ? t.moon : pxMoon;
            if (moonTex != null)
            {
                if (useCustomTheme && _activeTheme == TitleTheme.NewYear)
                {
                    GUI.DrawTexture(new Rect(0f, 0f, vw, vh), moonTex, ScaleMode.StretchToFill, true);
                }
                else
                {
                    float moonW = vh * nativeAspect;
                    float moonX = vw - moonW;
                    GUI.DrawTexture(new Rect(moonX, 0f, moonW, vh), moonTex, ScaleMode.StretchToFill, true);
                }
            }

            // 4. Drifting pixel clouds
            Texture2D cloudTex = useCustomTheme && t.clouds != null ? t.clouds : pxClouds;
            if (cloudTex != null)
            {
                DrawSeamlessLayer(vw, vh, cloudTex, Mathf.Repeat(_animTime * scrollCloudsSpeed, 1f), uvWidth);
            }

            // 5. Distant mountain ridge silhouette (theme-tinted)
            if (pxFarRidge != null)
            {
                Color prev = GUI.color;
                GUI.color = useCustomTheme ? t.ridgeTint : Color.white;
                DrawSeamlessLayer(vw, vh, pxFarRidge, Mathf.Repeat(_animTime * scrollFarRidgeSpeed, 1f), uvWidth);
                GUI.color = prev;
            }

            // 6. Mid-world seamless landmark loop
            DrawSeamlessLayer(vw, vh, useCustomTheme ? t.midWorld : pxMidWorld, Mathf.Repeat(_animTime * scrollMidWorldSpeed, 1f), uvWidth);

            // 7. Foreground silhouetted trees (Default Twilight only — holiday themes use custom edge decorations!)
            if (!useCustomTheme && pxFgTrees != null)
            {
                DrawSeamlessLayer(vw, vh, pxFgTrees, Mathf.Repeat(_animTime * scrollFgTreesSpeed, 1f), uvWidth);
            }

            // 8. Live theme-specific animated particles & effects
            DrawThemeParticles(vw, vh);

            // 9. Static corner/edge holiday decorations (drawn behind logo & buttons)
            if (useCustomTheme && t.fgFrame != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, vw, vh), t.fgFrame, ScaleMode.StretchToFill, true);
                DrawThemeFrameLights(vw, vh);
            }

            // 10. Subtle elliptical dark scrim around center so logo & narrow buttons stay crisp
            if (_texCenterScrim != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _texCenterScrim, ScaleMode.StretchToFill, true);
            }
            return;
        }

        // Legacy fallback if TitlePixel textures are unavailable
        if (titleBackground != null)
        {
            float zoom = 1.035f + 0.028f * Mathf.Sin(_animTime * 0.16f);
            float imgAspect = (float)titleBackground.width / Mathf.Max(1, titleBackground.height);
            float screenAspect = vw / Mathf.Max(1f, vh);
            float drawW = screenAspect > imgAspect ? vw * zoom : vh * imgAspect * zoom;
            float drawH = drawW / imgAspect;
            float panX = Mathf.Sin(_animTime * 0.11f) * (drawW - vw) * 0.30f;
            float panY = Mathf.Cos(_animTime * 0.09f) * (drawH - vh) * 0.25f;
            Rect bgRect = new Rect((vw - drawW) * 0.5f + panX, (vh - drawH) * 0.5f + panY, drawW, drawH);
            GUI.DrawTexture(bgRect, titleBackground, ScaleMode.StretchToFill);
        }
        else
        {
            GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _texObsidian);
        }
    }

    private static void DrawSeamlessLayer(float vw, float vh, Texture2D tex, float uStart, float uvWidth)
    {
        if (tex == null) return;
        GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, vw, vh), tex, new Rect(uStart, 0f, uvWidth, 1f), true);
    }

    private void DrawTitleMenu(float vw, float vh)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        float cx = safe.center.x;
        float k = Mathf.Clamp(Mathf.Min(safe.width / 1280f, safe.height / 720f), 0.56f, 1.35f);

        // Centered horizontal pixel-aligned antique-gold bars with stepped cyan diamond end-caps
        float barW = Mathf.Min(586f * k, safe.width - 44f);
        float barH = Mathf.Max(4f, Mathf.Round(8f * k));
        float barX = cx - barW * 0.5f;
        float topBarY = safe.y + safe.height * (160f / 1080f);
        float botBarY = safe.y + safe.height * (565f / 1080f);

        // Eyebrow above top bar
        GUIStyle ey = _eyebrowStyle;
        ey.alignment = TextAnchor.MiddleCenter;
        ey.fontSize = Mathf.Max(9, Mathf.RoundToInt(10.5f * k));
        GUI.Label(new Rect(cx - 260f * k, topBarY - 24f * k, 520f * k, 18f * k), "BIÊN NIÊN SỬ HAI THẾ GIỚI", ey);

        // Top & bottom rule bars + theme-matched pixel diamond end-caps
        ThemeAssets theme = CurrentThemeAssets;
        Color prevBarCol = GUI.color;
        GUI.color = theme.barColor;
        GUI.DrawTexture(new Rect(barX, topBarY, barW, barH), _texWhite);
        GUI.color = prevBarCol;
        DrawPixelDiamond(barX, topBarY + barH * 0.5f, 3f * k, theme.diamondColor);
        DrawPixelDiamond(barX + barW, topBarY + barH * 0.5f, 3f * k, theme.diamondColor);

        GUI.color = theme.barColor;
        GUI.DrawTexture(new Rect(barX, botBarY, barW, barH), _texWhite);
        GUI.color = prevBarCol;
        DrawPixelDiamond(barX, botBarY + barH * 0.5f, 3f * k, theme.diamondColor);
        DrawPixelDiamond(barX + barW, botBarY + barH * 0.5f, 3f * k, theme.diamondColor);

        // Chiseled pixel-serif logo stack centered harmoniously between the two bars
        float bandTop = topBarY + barH;
        float bandBot = botBarY;
        float bandH = bandBot - bandTop;

        if (pxLogoFantasia != null && pxLogoChronicles != null)
        {
            float l1W = 630f * k;
            float l1H = l1W * (pxLogoFantasia.height / Mathf.Max(1f, pxLogoFantasia.width));
            float l2W = 531f * k;
            float l2H = l2W * (pxLogoChronicles.height / Mathf.Max(1f, pxLogoChronicles.width));
            float lineGap = 17f * k;
            float stackH = l1H + lineGap + l2H;
            float maxStack = bandH * 0.90f;
            if (stackH > maxStack && stackH > 1f)
            {
                float shrink = maxStack / stackH;
                l1W *= shrink; l1H *= shrink;
                l2W *= shrink; l2H *= shrink;
                lineGap *= shrink;
                stackH = l1H + lineGap + l2H;
            }
            float y1 = bandTop + (bandH - stackH) * 0.5f + 2f * k;
            float y2 = y1 + l1H + lineGap;
            GUI.DrawTexture(new Rect(cx - l1W * 0.5f, y1, l1W, l1H), pxLogoFantasia, ScaleMode.StretchToFill, true);
            GUI.DrawTexture(new Rect(cx - l2W * 0.5f, y2, l2W, l2H), pxLogoChronicles, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.Label(new Rect(cx - 260f, bandTop + 18f, 520f, 66f), "FANTASIA", _logoMainStyle);
            GUI.Label(new Rect(cx - 260f, bandTop + 76f, 520f, 66f), "CHRONICLES", _logoMainStyle);
        }

        // Subtitle beneath bottom bar
        GUIStyle sub = _subtitleStyle;
        sub.alignment = TextAnchor.MiddleCenter;
        sub.fontSize = Mathf.Max(12, Mathf.RoundToInt(15f * k));
        GUI.Label(new Rect(cx - 240f * k, botBarY + barH + 8f * k, 480f * k, 24f * k), "Giữa Thực Tại & Dị Giới", sub);

        // Centered narrow stacked buttons (matching minimalist layout)
        int latestSlot = saveSystem != null ? saveSystem.GetMostRecentSlotIndex() : -1;
        bool hasSave = latestSlot >= 0;
        GameSaveSystem25D.SaveSlotData latestData = hasSave ? saveSystem.GetSlotSummary(latestSlot) : null;
        int occupied = saveSystem != null ? saveSystem.CountOccupiedSlots() : 0;

        float maxBtnAreaH = Mathf.Max(140f, (safe.yMax - 54f) - (botBarY + barH + 34f * k));
        int totalBtnCount = (hasSave && latestData != null) ? 7 : 6;
        float gap = Mathf.Max(4f, Mathf.Round(6f * k));
        float btnH = Mathf.Clamp(Mathf.Floor((maxBtnAreaH - gap * (totalBtnCount - 1)) / totalBtnCount), 22f, Mathf.Max(26f, Mathf.Round(30f * k)));
        float curY = botBarY + barH + 32f * k;
        float baseBtnW = Mathf.Min(385f * k, safe.width - 48f);
        float activeBtnW = Mathf.Min(410f * k, safe.width - 36f);

        if (!hasSave && _selectedTitleBtn == 0)
        {
            _selectedTitleBtn = 1;
        }

        _pxBtnLabelStyle.fontSize = Mathf.Max(13, Mathf.RoundToInt(16.5f * k));
        _pxBtnLabelSelStyle.fontSize = _pxBtnLabelStyle.fontSize;

        if (hasSave && latestData != null)
        {
            DrawTitleButton(new Rect(cx - activeBtnW * 0.5f, curY, activeBtnW, btnH), 0, GameLocalization25D.T("TIẾP TỤC", "CONTINUE"), k);
            curY += btnH + gap;
        }

        float wNew = !hasSave ? activeBtnW : baseBtnW;
        DrawTitleButton(new Rect(cx - wNew * 0.5f, curY, wNew, btnH), 1, GameLocalization25D.T("CHƠI MỚI", "NEW GAME"), k);
        curY += btnH + gap;

        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 2, GameLocalization25D.T("CHƠI ONLINE", "ONLINE"), k);
        curY += btnH + gap;

        string loadWord = GameLocalization25D.T("TẢI GAME", "LOAD GAME");
        string loadLabel = occupied > 0 ? $"{loadWord}  ({occupied}/{GameSaveSystem25D.TotalSlots})" : loadWord;
        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 3, loadLabel, k);
        curY += btnH + gap;

        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 4, GameLocalization25D.T("ARCHIVE  (BÁCH KHOA)", "ARCHIVE"), k);
        curY += btnH + gap;

        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 5, GameLocalization25D.T("CÀI ĐẶT", "SETTINGS"), k);
        curY += btnH + gap;

        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 6, GameLocalization25D.T("THOÁT GAME", "QUIT"), k);
        curY += btnH;

        // Quiet save summary line right below buttons
        if (hasSave && latestData != null)
        {
            _pxHintCenterStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10.5f * k));
            string sum = GameLocalization25D.T(
                $"Bản lưu gần nhất: Lv.{latestData.stats?.level ?? 1}  •  {latestData.progressPercent}%  •  {latestData.zoneLabel}",
                $"Latest Save: Lv.{latestData.stats?.level ?? 1}  •  {latestData.progressPercent}%  •  {latestData.zoneLabel}");
            GUI.Label(new Rect(cx - 280f * k, curY + 5f * k, 560f * k, 18f * k), sum, _pxHintCenterStyle);
        }

        // Minimal footer corner hints + bottom-right theme switcher (strictly inside safe area!)
        _pxHintLeftStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10.5f * k));
        _versionStyle.fontSize = _pxHintLeftStyle.fontSize;
        if (safe.width >= 600f)
            GUI.Label(new Rect(safe.x + 24f, safe.yMax - 26f, Mathf.Min(320f, safe.width * 0.45f), 18f),
                GameLocalization25D.T("↑/↓ Chọn  •  Enter Xác nhận", "↑/↓ Select  •  Enter Confirm"), _pxHintLeftStyle);
        GUI.Label(new Rect(safe.xMax - 248f, safe.yMax - 26f, 224f, 18f), "v1.0  •  © 2026 Fantasia Project", _versionStyle);

        DrawThemeSelector(safe, k);
    }

    private void DrawThemeSelector(Rect safe, float k)
    {
        if (_themes == null || _themes.Length == 0) return;

        float btnW = Mathf.Round(186f * Mathf.Clamp(k, 0.78f, 1.15f));
        float btnH = Mathf.Round(28f * Mathf.Clamp(k, 0.80f, 1.15f));
        Rect pill = new Rect(safe.xMax - 24f - btnW, safe.yMax - 32f - btnH, btnW, btnH);
        ThemeAssets cur = CurrentThemeAssets;

        // Close popup if clicking outside both pill and popup
        float itemH = 26f;
        float popH = _themes.Length * itemH + 10f;
        Rect popup = new Rect(pill.x, pill.y - popH - 6f, btnW, popH);
        if (_themePickerOpen && Event.current != null && Event.current.type == EventType.MouseDown)
        {
            if (!pill.Contains(Event.current.mousePosition) && !popup.Contains(Event.current.mousePosition))
            {
                _themePickerOpen = false;
                Event.current.Use();
            }
        }

        // Toggle pill button
        bool hoverPill = Event.current != null && pill.Contains(Event.current.mousePosition);
        Color prev = GUI.color;
        GUI.color = (_themePickerOpen || hoverPill) ? cur.barColor : new Color(0.769f, 0.808f, 0.894f, 0.82f);
        GUI.DrawTexture(pill, _texWhite);
        GUI.color = prev;
        GUI.DrawTexture(new Rect(pill.x + 1.5f, pill.y + 1.5f, pill.width - 3f, pill.height - 3f),
            _themePickerOpen ? _texPxBtnActive : _texPxBtnNormal);

        // Color swatch dot
        float sw = 10f;
        GUI.color = cur.swatch;
        GUI.DrawTexture(new Rect(pill.x + 9f, pill.y + (pill.height - sw) * 0.5f, sw, sw), _texWhite);
        GUI.color = prev;

        string arrow = _themePickerOpen ? "▼" : "▲";
        GUI.Label(new Rect(pill.x + 25f, pill.y, pill.width - 42f, pill.height), $"Chủ đề: {cur.label}", _themeBtnStyle);
        _pxHintCenterStyle.fontSize = 10;
        GUI.Label(new Rect(pill.xMax - 20f, pill.y, 16f, pill.height), arrow, _pxHintCenterStyle);

        if (GUI.Button(pill, GUIContent.none, GUIStyle.none))
        {
            _themePickerOpen = !_themePickerOpen;
            GameAudioManager25D.PlayUiClick();
        }

        // Popup list directly above the toggle pill
        if (!_themePickerOpen) return;

        DrawFrame(popup, _texPanel, _texGold, 1.5f);
        for (int i = 0; i < _themes.Length; i++)
        {
            ThemeAssets opt = _themes[i];
            Rect ir = new Rect(popup.x + 5f, popup.y + 5f + i * itemH, popup.width - 10f, itemH - 2f);
            bool isSel = (int)_activeTheme == i;
            bool isHov = Event.current != null && ir.Contains(Event.current.mousePosition);
            if (isSel || isHov)
            {
                GUI.DrawTexture(ir, isSel ? _texPxBtnActive : _texBtnHover);
            }

            GUI.color = opt.swatch;
            GUI.DrawTexture(new Rect(ir.x + 7f, ir.y + (ir.height - 10f) * 0.5f, 10f, 10f), _texWhite);
            GUI.color = prev;

            string lbl = isSel ? $"• {opt.label}" : opt.label;
            GUI.Label(new Rect(ir.x + 24f, ir.y, ir.width - 28f, ir.height), lbl, isSel ? _themeItemSelStyle : _themeItemStyle);

            if (GUI.Button(ir, GUIContent.none, GUIStyle.none))
            {
                SetTitleTheme((TitleTheme)i);
                _themePickerOpen = false;
                GameAudioManager25D.PlayUiClick();
            }
        }
    }

    private void DrawThemeParticles(float vw, float vh)
    {
        if (_embers == null) return;
        Color prev = GUI.color;

        if (_activeTheme == TitleTheme.Default)
        {
            for (int i = 0; i < _embers.Length; i++)
            {
                Ember e = _embers[i];
                float ex = Mathf.Repeat(e.x - _animTime * 0.012f + Mathf.Sin(_animTime * e.swayFreq + e.phase) * e.swayAmp, 1f) * vw;
                float ey = e.y * vh;
                float pulse = 0.45f + 0.50f * Mathf.Sin(_animTime * 1.9f + e.phase);
                float pxSz = e.size >= 9f ? 4f : 2.5f;
                int mod = i % 3;
                GUI.color = new Color(1f, 1f, 1f, pulse * 0.85f);
                Texture2D tex = mod == 0 ? _texCyan : (mod == 1 ? _texGold : _texPxSakura);
                GUI.DrawTexture(new Rect(ex, ey, pxSz, pxSz), tex);
            }
        }
        else if (_activeTheme == TitleTheme.Tet)
        {
            // Falling pink hoa đào & golden hoa mai petals
            for (int i = 0; i < _embers.Length; i++)
            {
                Ember e = _embers[i];
                float ex = Mathf.Repeat(e.x - _animTime * 0.022f + Mathf.Sin(_animTime * e.swayFreq * 1.4f + e.phase) * 0.028f, 1f) * vw;
                float ey = Mathf.Repeat(1f - e.y + _animTime * (e.speedY * 1.35f), 1f) * vh;
                float sz = e.size >= 9f ? 5f : 3.5f;
                bool isMai = (i % 2 == 0);
                GUI.color = isMai ? new Color(1f, 0.86f, 0.24f, 0.92f) : new Color(1f, 0.56f, 0.72f, 0.92f);
                GUI.DrawTexture(new Rect(ex, ey, sz, sz), _texWhite);
            }
            // 4 softly rising glowing sky lanterns (đèn trời)
            for (int l = 0; l < 4; l++)
            {
                float lx = (0.14f + l * 0.24f + Mathf.Sin(_animTime * 0.5f + l * 2.1f) * 0.03f) * vw;
                float ly = Mathf.Repeat(0.92f - _animTime * (0.025f + l * 0.005f) - l * 0.25f, 1f) * vh;
                GUI.color = new Color(1f, 0.52f, 0.16f, 0.28f);
                GUI.DrawTexture(new Rect(lx - 10f, ly - 10f, 20f, 20f), _texSoftGlowGold);
                GUI.color = new Color(0.94f, 0.24f, 0.22f, 0.90f);
                GUI.DrawTexture(new Rect(lx - 4f, ly - 5f, 8f, 10f), _texWhite);
                GUI.color = new Color(1f, 0.88f, 0.42f, 0.95f);
                GUI.DrawTexture(new Rect(lx - 2f, ly - 2f, 4f, 5f), _texWhite);
            }
        }
        else if (_activeTheme == TitleTheme.Christmas)
        {
            // Softly drifting crisp pixel snowflakes across full sky
            for (int i = 0; i < _embers.Length; i++)
            {
                Ember e = _embers[i];
                float ex = Mathf.Repeat(e.x - _animTime * 0.015f + Mathf.Sin(_animTime * e.swayFreq + e.phase) * 0.020f, 1f) * vw;
                float ey = Mathf.Repeat((1f - e.y) + _animTime * (e.speedY * 1.45f), 1f) * vh;
                float sz = e.size >= 9.5f ? 5f : (e.size >= 6.5f ? 3.5f : 2.5f);
                float alpha = 0.60f + 0.35f * Mathf.Sin(_animTime * 1.5f + e.phase);
                GUI.color = new Color(0.92f, 0.97f, 1f, alpha);
                GUI.DrawTexture(new Rect(ex, ey, sz, sz), _texWhite);
            }
        }
        else if (_activeTheme == TitleTheme.Halloween)
        {
            // Rising eerie spectral green & pumpkin-amber ember wisps
            for (int i = 0; i < 28; i++)
            {
                Ember e = _embers[i];
                float ex = Mathf.Repeat(e.x + Mathf.Sin(_animTime * e.swayFreq + e.phase) * 0.022f, 1f) * vw;
                float ey = e.y * vh;
                float pulse = 0.38f + 0.52f * Mathf.Sin(_animTime * 2.2f + e.phase);
                float sz = e.size >= 8.5f ? 4.5f : 3f;
                GUI.color = (i % 3 == 0) ? new Color(0.56f, 0.98f, 0.38f, pulse * 0.80f) : new Color(1f, 0.58f, 0.16f, pulse * 0.85f);
                GUI.DrawTexture(new Rect(ex, ey, sz, sz), _texWhite);
            }
            // 5 animated tiny pixel bats flapping across the sky
            GUI.color = new Color(0.08f, 0.04f, 0.12f, 0.94f);
            for (int b = 0; b < 5; b++)
            {
                float bx = Mathf.Repeat(0.10f + b * 0.21f + _animTime * (0.045f + b * 0.008f), 1.16f) * vw - 0.08f * vw;
                float by = (0.16f + (b % 3) * 0.11f + Mathf.Sin(_animTime * 2.6f + b * 1.9f) * 0.025f) * vh;
                float flap = Mathf.Sin(_animTime * 11f + b * 2.3f) > 0f ? -4f : 3f;
                GUI.DrawTexture(new Rect(bx - 3f, by - 2f, 6f, 4f), _texWhite);
                GUI.DrawTexture(new Rect(bx - 10f, by + flap, 8f, 3f), _texWhite);
                GUI.DrawTexture(new Rect(bx + 2f, by + flap, 8f, 3f), _texWhite);
            }
        }
        else if (_activeTheme == TitleTheme.NewYear)
        {
            // 4 looping live pixel firework bursts
            Color[] fwColors = {
                new Color(1f, 0.86f, 0.32f, 1f),
                new Color(0.36f, 0.90f, 1f, 1f),
                new Color(1f, 0.44f, 0.80f, 1f),
                new Color(1f, 0.54f, 0.32f, 1f),
            };
            float[] fwX = { 0.14f, 0.86f, 0.22f, 0.78f };
            float[] fwY = { 0.26f, 0.34f, 0.44f, 0.22f };
            for (int f = 0; f < 4; f++)
            {
                float phase = Mathf.Repeat(_animTime * 0.45f + f * 0.27f, 1f);
                float cx = fwX[f] * vw;
                float cy = fwY[f] * vh;
                if (phase < 0.72f)
                {
                    float t = phase / 0.72f;
                    float rad = (10f + t * 58f) * (vh / 720f);
                    float a = Mathf.Clamp01(1f - t * t);
                    Color c = fwColors[f];
                    GUI.color = new Color(c.r, c.g, c.b, a);
                    const int rays = 12;
                    for (int r = 0; r < rays; r++)
                    {
                        float ang = r * (Mathf.PI * 2f / rays);
                        float px = cx + Mathf.Cos(ang) * rad;
                        float py = cy + Mathf.Sin(ang) * rad + t * t * 14f;
                        GUI.DrawTexture(new Rect(px - 2f, py - 2f, 4f, 4f), _texWhite);
                        GUI.DrawTexture(new Rect(cx + Mathf.Cos(ang) * rad * 0.62f - 1.5f, cy + Mathf.Sin(ang) * rad * 0.62f + t * t * 8f - 1.5f, 3f, 3f), _texWhite);
                    }
                }
            }
            // Falling metallic celebration confetti
            for (int i = 0; i < 30; i++)
            {
                Ember e = _embers[i];
                float ex = Mathf.Repeat(e.x + Mathf.Sin(_animTime * e.swayFreq * 1.5f + e.phase) * 0.02f, 1f) * vw;
                float ey = Mathf.Repeat((1f - e.y) + _animTime * (e.speedY * 1.6f), 1f) * vh;
                Color c = fwColors[i % fwColors.Length];
                GUI.color = new Color(c.r, c.g, c.b, 0.85f);
                GUI.DrawTexture(new Rect(ex, ey, 3.5f, 2.5f), _texWhite);
            }
        }

        GUI.color = prev;
    }

    private void DrawThemeFrameLights(float vw, float vh)
    {
        if (_activeTheme != TitleTheme.Christmas) return;
        // Twinkling multi-color fairy lights along top pine garlands (outer left & right edges)
        Color prev = GUI.color;
        Color[] bulbs = {
            new Color(1f, 0.30f, 0.32f, 1f),
            new Color(1f, 0.88f, 0.28f, 1f),
            new Color(0.36f, 0.90f, 1f, 1f),
            new Color(0.46f, 1f, 0.56f, 1f),
        };
        float[] xs = { 0.04f, 0.09f, 0.14f, 0.19f, 0.24f, 0.76f, 0.81f, 0.86f, 0.91f, 0.96f };
        for (int i = 0; i < xs.Length; i++)
        {
            float bx = xs[i] * vw;
            float by = (0.048f + Mathf.Abs(Mathf.Sin(i * 1.4f)) * 0.032f) * vh;
            float tw = 0.50f + 0.50f * Mathf.Sin(_animTime * 3.8f + i * 1.3f);
            Color c = bulbs[i % bulbs.Length];
            GUI.color = new Color(c.r, c.g, c.b, tw * 0.45f);
            GUI.DrawTexture(new Rect(bx - 9f, by - 9f, 18f, 18f), _texSoftGlowGold);
            GUI.color = new Color(c.r, c.g, c.b, 0.65f + tw * 0.35f);
            GUI.DrawTexture(new Rect(bx - 3f, by - 3f, 6f, 6f), _texWhite);
        }
        GUI.color = prev;
    }

    private void DrawPixelDiamond(float cx, float cy, float unit, Color color)
    {
        float u = Mathf.Max(1.5f, Mathf.Round(unit));
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(cx - u * 0.5f, cy - u * 3.5f, u, u * 7f), _texWhite);
        GUI.DrawTexture(new Rect(cx - u * 1.5f, cy - u * 2.5f, u * 3f, u * 5f), _texWhite);
        GUI.DrawTexture(new Rect(cx - u * 2.5f, cy - u * 1.5f, u * 5f, u * 3f), _texWhite);
        GUI.DrawTexture(new Rect(cx - u * 3.5f, cy - u * 0.5f, u * 7f, u), _texWhite);
        GUI.color = prev;
        // Bright highlight center
        GUI.DrawTexture(new Rect(cx - u * 0.7f, cy - u * 0.7f, u * 1.4f, u * 1.4f), _texWhite);
    }

    private void DrawTitleButton(Rect r, int idx, string label, float k)
    {
        if (Event.current != null && r.Contains(Event.current.mousePosition))
        {
            _selectedTitleBtn = idx;
        }
        bool selected = (_selectedTitleBtn == idx);

        float border = Mathf.Max(1f, Mathf.Round(1.5f * k));
        GUI.DrawTexture(r, selected ? _texPxGoldBright : _texPxBtnBorder);
        GUI.DrawTexture(new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f),
            selected ? _texPxBtnActive : _texPxBtnNormal);

        if (selected)
        {
            float dSz = Mathf.Max(2f, 2f * k);
            float my = r.y + r.height * 0.5f;
            float inset = 14f * k;
            DrawSmallGoldDiamond(r.x + inset, my, dSz);
            DrawSmallGoldDiamond(r.xMax - inset, my, dSz);
        }

        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            ActivateTitleOption(idx);
        }
        GUI.Label(r, label, selected ? _pxBtnLabelSelStyle : _pxBtnLabelStyle);
    }

    private void DrawSmallGoldDiamond(float cx, float cy, float u)
    {
        GUI.DrawTexture(new Rect(cx - u * 0.5f, cy - u * 1.5f, u, u * 3f), _texPxGoldBright);
        GUI.DrawTexture(new Rect(cx - u * 1.5f, cy - u * 0.5f, u * 3f, u), _texPxGoldBright);
    }

    private void DrawPauseMenu(float vw, float vh)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 400f, 520f, 14f);
        float pw = panel.width;
        float ph = panel.height;
        DrawFrame(panel, _texPanel, _texGold, 2f);

        GUI.Label(new Rect(panel.x + 22f, panel.y + 14f, pw - 44f, 30f), GameLocalization25D.T("TẠM DỪNG", "PAUSED"), _modalTitleStyle);
        GUI.DrawTexture(new Rect(panel.x + 22f, panel.y + 48f, pw - 44f, 1.5f), _texGoldDim);

        // Live session progress mini-card
        float infoH = ph < 430f ? 56f : 68f;
        Rect infoBox = new Rect(panel.x + 22f, panel.y + 56f, pw - 44f, infoH);
        DrawFrame(infoBox, _texCard, _texBorderSlate, 1f);
        int pct = saveSystem != null ? saveSystem.CalculateLiveProgressPercent() : 0;
        string playStr = saveSystem != null ? GameSaveSystem25D.FormatPlaytime(saveSystem.PlaytimeSeconds) : "00:00:00";
        GUI.Label(new Rect(infoBox.x + 10f, infoBox.y + 6f, infoBox.width - 20f, 20f),
            GameLocalization25D.T($"Tiến độ hiện tại: {pct}%  •  Chơi: {playStr}", $"Progress: {pct}%  •  Playtime: {playStr}"), _cardTitleStyle);
        DrawProgressBar(new Rect(infoBox.x + 10f, infoBox.yMax - 24f, infoBox.width - 20f, 18f), pct,
            GameLocalization25D.T($"{pct}% hoàn thành", $"{pct}% complete"));

        float bx = panel.x + 22f;
        float bw = pw - 44f;
        float by = infoBox.yMax + 12f;
        float gap = ph < 430f ? 6f : 10f;
        float availBtns = Mathf.Max(210f, panel.yMax - 14f - by);
        float bh = Mathf.Clamp(Mathf.Floor((availBtns - gap * 6f) / 7f), 28f, 40f);

        if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.T("✦   Tiếp tục chơi", "✦   Resume"), _primaryBtnStyle)) SetState(MenuState.Closed);
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.T("Lưu game (Save)", "Save Game"), _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.SaveBrowser);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.T("Tải game (Load)", "Load Game"), _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.LoadBrowser);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.T("Archive (Bách khoa)", "Archive"), _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.Archive);
        }
        by += bh + gap;
        var achMgr = AchievementManager25D.EnsureInstance();
        int achUnclaimed = achMgr.UnclaimedCount;
        string achLbl = achUnclaimed > 0
            ? GameLocalization25D.T(
                $"★ Thành tựu ({achMgr.UnlockedCount}/{achMgr.TotalCount})  •  +{achUnclaimed} quà!",
                $"★ Achievements ({achMgr.UnlockedCount}/{achMgr.TotalCount})  •  +{achUnclaimed} gift!")
            : GameLocalization25D.T(
                $"Thành tựu ({achMgr.UnlockedCount}/{achMgr.TotalCount}) [U]",
                $"Achievements ({achMgr.UnlockedCount}/{achMgr.TotalCount}) [U]");
        if (GUI.Button(new Rect(bx, by, bw, bh), achLbl, achUnclaimed > 0 ? _primaryBtnStyle : _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.Achievements);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.T("Cài đặt", "Settings"), _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.Settings);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.T("Về màn hình chính", "Return to Title"), _dangerBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.ConfirmReturnTitle);
        }
    }

    private Vector2 _slotBrowserScroll;
    private Vector2 _settingsScroll;

    private void DrawSlotBrowser(float vw, float vh, bool saveMode)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 960f, 600f, safe.width < 680f ? 8f : 18f);
        float pw = panel.width;
        float ph = panel.height;
        DrawFrame(panel, _texPanel, _texGold, 2f);

        string header = saveMode
            ? GameLocalization25D.T("LƯU GAME  —  CHỌN Ô LƯU", "SAVE GAME  —  SELECT A SLOT")
            : GameLocalization25D.T("TẢI GAME  —  TIẾN ĐỘ ĐÃ LƯU", "LOAD GAME  —  SAVED PROGRESS");
        GUI.Label(new Rect(panel.x + 20f, panel.y + 14f, Mathf.Max(140f, pw - 134f), 32f), header, _modalTitleStyle);

        if (GUI.Button(new Rect(panel.xMax - 104f, panel.y + 16f, 84f, 30f), GameLocalization25D.T("Quay lại", "Back"), _actionBtnStyle))
        {
            SetState(_returnState);
            return;
        }
        GUI.DrawTexture(new Rect(panel.x + 20f, panel.y + 54f, pw - 40f, 1.5f), _texGoldDim);

        int cols = pw >= 680f ? 2 : 1;
        int rows = Mathf.CeilToInt(GameSaveSystem25D.TotalSlots / (float)cols);
        float padX = 18f;
        float padTop = 64f;
        float padBot = 16f;
        float gap = 12f;
        Rect outer = new Rect(panel.x + padX, panel.y + padTop, pw - padX * 2f, ph - padTop - padBot);
        float minCardH = 152f;
        float fitCardH = (outer.height - gap * (rows - 1)) / rows;
        float cardH = Mathf.Max(minCardH, fitCardH);
        float contentH = rows * cardH + Mathf.Max(0, rows - 1) * gap;
        bool needScroll = contentH > outer.height + 1f;
        float innerW = outer.width - (needScroll ? 18f : 0f);
        float cardW = (innerW - gap * (cols - 1)) / cols;

        if (needScroll)
            _slotBrowserScroll = TouchScrollView25D.BeginScrollView(outer, _slotBrowserScroll, new Rect(0f, 0f, innerW, contentH));
        else
            GUI.BeginGroup(outer);

        for (int i = 0; i < GameSaveSystem25D.TotalSlots; i++)
        {
            int r = i / cols;
            int c = i % cols;
            Rect cr = new Rect(c * (cardW + gap), r * (cardH + gap), cardW, cardH);
            GameSaveSystem25D.SaveSlotData data = saveSystem != null ? saveSystem.GetSlotSummary(i) : null;
            DrawSaveSlotCard(cr, i, data, saveMode);
        }

        if (needScroll) GUI.EndScrollView();
        else GUI.EndGroup();
    }

    private void DrawSaveSlotCard(Rect r, int slotIndex, GameSaveSystem25D.SaveSlotData data, bool saveMode)
    {
        bool isAuto = slotIndex == GameSaveSystem25D.AutoSaveSlotIndex;
        bool hover = r.Contains(Event.current.mousePosition);
        DrawFrame(r, hover ? _texCardHover : _texCard, data != null ? (isAuto ? _texCyan : _texGoldDim) : _texBorderSlate, data != null ? 1.5f : 1f);

        // Header badge & timestamp
        Rect badge = new Rect(r.x + 12f, r.y + 10f, isAuto ? 104f : 72f, 22f);
        GUI.Box(badge, isAuto ? GameLocalization25D.T("TỰ ĐỘNG", "AUTO") : GameLocalization25D.T($"Ô LƯU {slotIndex}", $"SLOT {slotIndex}"), isAuto ? _badgeCyanStyle : _badgeGoldStyle);

        if (data == null)
        {
            GUI.Label(new Rect(r.x + 12f, r.y + r.height * 0.42f, r.width - 24f, 26f), GameLocalization25D.T("—  Ô lưu trống  —", "—  Empty slot  —"), _cardMutedStyle);
            if (saveMode && !isAuto)
            {
                if (GUI.Button(new Rect(r.xMax - 128f, r.yMax - 40f, 114f, 28f), GameLocalization25D.T("Lưu vào ô này", "Save Here"), _primaryBtnStyle))
                {
                    saveSystem?.SaveToSlot(slotIndex);
                }
            }
            return;
        }

        GUI.Label(new Rect(badge.xMax + 10f, r.y + 10f, r.width - badge.width - 34f, 22f),
            $"{data.savedAtDisplay}  •  {GameSaveSystem25D.FormatPlaytime(data.playtimeSeconds)}", _cardMutedStyle);

        // Progress bar prominently displaying game completion %
        int pct = Mathf.Clamp(data.progressPercent, 0, 100);
        DrawProgressBar(new Rect(r.x + 12f, r.y + 39f, r.width - 24f, 18f), pct, GameLocalization25D.T($"Tiến độ game: {pct}%", $"Progress: {pct}%"));

        int lv = data.stats != null ? data.stats.level : 1;
        int hp = data.stats != null ? data.stats.hp : 100;
        int mhp = data.stats != null ? data.stats.maxHp : 100;
        int atk = data.stats != null ? data.stats.baseAttack : 5;
        int vnd = data.stats != null ? data.stats.money : 0;
        int gold = data.stats != null ? data.stats.fantasiaGold : 0;

        string slotPlayerName = GameSaveSystem25D.SanitizePlayerName(data.playerName);
        string slotModeLabel = GameSaveSystem25D.GetGameModeLabel((GameSaveSystem25D.GameMode)Mathf.Clamp(data.gameMode, 0, 1));
        string slotDiffLabel = data.difficulty >= 0 && data.difficulty <= 3
            ? $"  •  {GameSaveSystem25D.GetDifficultyLabel((GameSaveSystem25D.GameDifficulty)data.difficulty)}"
            : "";
        GUI.Label(new Rect(r.x + 12f, r.y + 63f, r.width - 24f, 20f),
            $"{slotPlayerName}  •  {slotModeLabel}{slotDiffLabel}  •  {data.zoneLabel}", _cardTitleStyle);
        GUI.Label(new Rect(r.x + 12f, r.y + 84f, r.width - 24f, 18f),
            GameLocalization25D.T(
                $"Lv.{lv}  •  HP {hp}/{mhp}  •  ATK {atk}  •  Đồng hành {data.recruitedCount}/4  •  Đấu thắng {data.defeatedDuelistsCount}",
                $"Lv.{lv}  •  HP {hp}/{mhp}  •  ATK {atk}  •  Party {data.recruitedCount}/4  •  Duels {data.defeatedDuelistsCount}"), _cardTextStyle);
        GUI.Label(new Rect(r.x + 12f, r.y + 104f, r.width - 24f, 18f),
            GameLocalization25D.T(
                $"VNĐ: {vnd:N0}đ   •   Fantasia: {gold:N0} G   •   Đã khám phá: {data.visitedZones?.Count ?? 1} vùng",
                $"VND: {vnd:N0}   •   Fantasia: {gold:N0} G   •   Visited: {data.visitedZones?.Count ?? 1} zones"), _cardMutedStyle);

        float btnY = r.yMax - 36f;
        if (saveMode)
        {
            if (!isAuto && GUI.Button(new Rect(r.x + 12f, btnY, 92f, 26f), GameLocalization25D.T("Ghi đè", "Overwrite"), _primaryBtnStyle))
            {
                saveSystem?.SaveToSlot(slotIndex);
            }
            float loadX = isAuto ? (r.x + 12f) : (r.x + 112f);
            if (GUI.Button(new Rect(loadX, btnY, isAuto ? 116f : 80f, 26f),
                isAuto ? GameLocalization25D.T("✦  Tải AUTO", "✦  Load AUTO") : GameLocalization25D.T("Tải", "Load"), _actionBtnStyle))
            {
                if (saveSystem != null && saveSystem.LoadFromSlot(slotIndex)) SetState(MenuState.Closed);
            }
            if (GUI.Button(new Rect(r.xMax - 82f, btnY, 70f, 26f), GameLocalization25D.T("Xoá", "Delete"), _dangerBtnStyle))
            {
                _pendingDeleteSlot = slotIndex;
                SetState(MenuState.ConfirmDeleteSlot);
            }
        }
        else
        {
            if (GUI.Button(new Rect(r.x + 12f, btnY, 126f, 26f), GameLocalization25D.T("✦  Tải tiến độ", "✦  Load Save"), _primaryBtnStyle))
            {
                if (saveSystem != null && saveSystem.LoadFromSlot(slotIndex)) SetState(MenuState.Closed);
            }
            if (GUI.Button(new Rect(r.xMax - 82f, btnY, 70f, 26f), GameLocalization25D.T("Xoá", "Delete"), _dangerBtnStyle))
            {
                _pendingDeleteSlot = slotIndex;
                SetState(MenuState.ConfirmDeleteSlot);
            }
        }
    }

    private void DrawSettingsModal(float vw, float vh)
    {
        if (saveSystem == null) return;
        GameSaveSystem25D.GameSettingsData s = saveSystem.Settings;

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 610f, 650f, 12f);
        float pw = panel.width;
        float ph = panel.height;
        DrawFrame(panel, _texPanel, _texGold, 2f);

        GUI.Label(new Rect(panel.x + 22f, panel.y + 14f, pw - 44f, 30f), GameLocalization25D.T("CÀI ĐẶT  (SETTINGS)", "SETTINGS"), _modalTitleStyle);
        GUI.DrawTexture(new Rect(panel.x + 22f, panel.y + 48f, pw - 44f, 1.5f), _texGoldDim);

        Rect viewOuter = new Rect(panel.x + 18f, panel.y + 56f, pw - 36f, ph - 122f);
        const float contentH = 716f;
        bool needScroll = contentH > viewOuter.height + 1f;
        float cw = viewOuter.width - (needScroll ? 18f : 0f);
        if (needScroll)
            _settingsScroll = TouchScrollView25D.BeginScrollView(viewOuter, _settingsScroll, new Rect(0f, 0f, cw, contentH));
        else
            GUI.BeginGroup(viewOuter);

        float lx = 6f;
        float lblW = cw < 460f ? Mathf.Floor(cw * 0.44f) : 206f;
        float sx = lx + lblW + 10f;
        float sw = Mathf.Max(80f, cw - sx - 64f);
        float btnCtrlW = Mathf.Clamp(cw - sx - 6f, 110f, 210f);
        float y = 8f;
        float rowH = 44f;

        // Language selector (instant Vietnamese / English toggle!)
        GUI.Label(new Rect(lx, y + 2f, lblW, 26f), GameLocalization25D.T("Ngôn ngữ (Language)", "Language"), _settingLabelStyle);
        float langAreaW = Mathf.Max(180f, cw - sx - 6f);
        float lGap = 8f;
        float lBtnW = (langAreaW - lGap) * 0.5f;
        int curLang = Mathf.Clamp(s.language, 0, 1);
        for (int li = 0; li < 2; li++)
        {
            var gl = (GameLocalization25D.GameLanguage)li;
            bool selected = curLang == li;
            if (GUI.Button(new Rect(sx + li * (lBtnW + lGap), y - 2f, lBtnW, 30f),
                GameLocalization25D.GetLanguageLabel(gl), selected ? _primaryBtnStyle : _actionBtnStyle))
            {
                if (s.language != li)
                {
                    s.language = li;
                    GameLocalization25D.SetLanguage(gl, savePrefs: true);
                    GameAudioManager25D.PlayUiClick();
                    saveSystem.SaveSettings();
                }
            }
        }
        GUI.Label(new Rect(lx, y + 29f, cw - 12f, 20f),
            GameLocalization25D.T(
                "Chuyển đổi ngay giữa Tiếng Việt và English cho giao diện chính & menu.",
                "Instantly switch between Vietnamese and English for menus, HUD & quest UI."),
            _cardMutedStyle);
        y += rowH + 18f;

        // Difficulty selector (live scaling for all monsters, bosses & arena duels!)
        GUI.Label(new Rect(lx, y + 2f, lblW, 26f), GameLocalization25D.T("Độ khó quái", "Enemy Difficulty"), _settingLabelStyle);
        float diffAreaW = Mathf.Max(200f, cw - sx - 6f);
        float dGap = 6f;
        float dBtnW = (diffAreaW - dGap * 3f) / 4f;
        int curDiff = Mathf.Clamp(s.difficulty, 0, 3);
        Color prevBg = GUI.backgroundColor;
        for (int di = 0; di < 4; di++)
        {
            var gd = (GameSaveSystem25D.GameDifficulty)di;
            bool selected = curDiff == di;
            if (selected)
            {
                GUI.backgroundColor = di == 0 ? new Color(0.50f, 0.96f, 0.58f)
                    : di == 1 ? new Color(0.98f, 0.88f, 0.44f)
                    : di == 2 ? new Color(1.00f, 0.62f, 0.34f)
                    : new Color(1.00f, 0.36f, 0.36f);
            }
            else
            {
                GUI.backgroundColor = Color.white;
            }
            if (GUI.Button(new Rect(sx + di * (dBtnW + dGap), y - 2f, dBtnW, 30f), GameSaveSystem25D.GetDifficultyLabel(gd), selected ? _primaryBtnStyle : _actionBtnStyle))
            {
                if (s.difficulty != di)
                {
                    s.difficulty = di;
                    GameAudioManager25D.PlayUiClick();
                    saveSystem.SaveSettings();
                }
            }
        }
        GUI.backgroundColor = prevBg;
        var activeGd = (GameSaveSystem25D.GameDifficulty)curDiff;
        GUI.Label(new Rect(lx, y + 29f, cw - 12f, 20f),
            GameLocalization25D.T(
                $"Hiện tại: {GameSaveSystem25D.GetDifficultyLabel(activeGd)} ({GameSaveSystem25D.GetDifficultySummary(activeGd)}) — Dễ: ×2 HP gốc • Áp dụng ngay cho quái & Boss",
                $"Current: {GameSaveSystem25D.GetDifficultyLabel(activeGd)} ({GameSaveSystem25D.GetDifficultySummary(activeGd)}) — Applies live to enemies & Bosses"),
            _cardMutedStyle);
        y += rowH + 18f;

        // Audio Volumes (live!)
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Âm lượng tổng", "Master Volume"), _settingLabelStyle);
        float newMaster = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.masterVolume, 0f, 1f);
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{Mathf.RoundToInt(newMaster * 100f)}%", _cardTitleStyle);
        y += rowH;

        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Nhạc nền (BGM)", "Music (BGM)"), _settingLabelStyle);
        float newMusic = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.musicVolume, 0f, 1f);
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{Mathf.RoundToInt(newMusic * 100f)}%", _cardTitleStyle);
        y += rowH;

        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Hiệu ứng (SFX)", "Sound Effects (SFX)"), _settingLabelStyle);
        float newSfx = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.sfxVolume, 0f, 1f);
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{Mathf.RoundToInt(newSfx * 100f)}%", _cardTitleStyle);
        y += rowH;

        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Âm thanh môi trường", "Ambient Audio"), _settingLabelStyle);
        float newAmb = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.ambientVolume, 0f, 1f);
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{Mathf.RoundToInt(newAmb * 100f)}%", _cardTitleStyle);
        y += rowH;

        if (Mathf.Abs(newMaster - s.masterVolume) > 0.002f ||
            Mathf.Abs(newMusic - s.musicVolume) > 0.002f ||
            Mathf.Abs(newSfx - s.sfxVolume) > 0.002f ||
            Mathf.Abs(newAmb - s.ambientVolume) > 0.002f)
        {
            s.masterVolume = newMaster;
            s.musicVolume = newMusic;
            s.sfxVolume = newSfx;
            s.ambientVolume = newAmb;
            GameAudioManager25D.SetBusVolumes(s.masterVolume, s.musicVolume, s.sfxVolume, s.ambientVolume);
        }

        // Camera zoom sensitivity
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Độ nhạy Zoom Camera", "Camera Zoom Speed"), _settingLabelStyle);
        s.zoomSensitivity = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.zoomSensitivity, 0.15f, 1.25f);
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{s.zoomSensitivity:0.00}", _cardTitleStyle);
        y += rowH;

        // UI Scale (live!)
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Tỉ lệ giao diện (HUD)", "UI Scale (HUD)"), _settingLabelStyle);
        float newScale = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.uiScale, 0.85f, 1.20f);
        if (Mathf.Abs(newScale - s.uiScale) > 0.005f)
        {
            s.uiScale = newScale;
            ResponsiveGUI25D.UserScaleMultiplier = s.uiScale;
        }
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{Mathf.RoundToInt(s.uiScale * 100f)}%", _cardTitleStyle);
        y += rowH;

        // Camera Smoothness
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Độ mượt Camera", "Camera Smoothness"), _settingLabelStyle);
        s.cameraSmooth = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.cameraSmooth, 0f, 0.35f);
        GUI.Label(new Rect(sx + sw + 8f, y, 52f, 24f), $"{s.cameraSmooth:0.00}s", _cardTitleStyle);
        y += rowH;

        // Fullscreen toggle
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Chế độ màn hình", "Display Mode"), _settingLabelStyle);
        if (GUI.Button(new Rect(sx, y - 2f, btnCtrlW, 30f),
            s.fullscreen ? GameLocalization25D.T("Toàn màn hình", "Fullscreen") : GameLocalization25D.T("Cửa sổ", "Windowed"), _actionBtnStyle))
        {
            s.fullscreen = !s.fullscreen;
        }
        y += rowH;

        // Hotkeys toggle
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Hiện gợi ý phím tắt", "Show Hotkey Hints"), _settingLabelStyle);
        if (GUI.Button(new Rect(sx, y - 2f, btnCtrlW, 30f),
            s.showHotkeys ? GameLocalization25D.T("Đang bật", "On") : GameLocalization25D.T("Đang tắt", "Off"), _actionBtnStyle))
        {
            s.showHotkeys = !s.showHotkeys;
        }
        y += rowH;

        // Touch controls mode (Auto / Always On / Off)
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Điều khiển cảm ứng", "Touch Controls"), _settingLabelStyle);
        string touchLabel = s.touchControlMode == 1
            ? GameLocalization25D.T("Luôn bật (Test PC)", "Always On (Test)")
            : (s.touchControlMode == 2 ? GameLocalization25D.T("Tắt", "Off") : GameLocalization25D.T("Tự động (Di động)", "Auto (Mobile)"));
        if (GUI.Button(new Rect(sx, y - 2f, btnCtrlW, 30f), touchLabel, _actionBtnStyle))
        {
            s.touchControlMode = (s.touchControlMode + 1) % 3;
            MobileControls25D.CurrentMode = (MobileControls25D.TouchMode)s.touchControlMode;
        }
        y += rowH;

        // Auto-select nearest target on attack/skill
        GUI.Label(new Rect(lx, y, lblW, 26f), GameLocalization25D.T("Tự động chọn mục tiêu", "Auto-Target Nearest"), _settingLabelStyle);
        string autoTgtLabel = s.autoSelectTarget ? GameLocalization25D.T("Đang bật", "On") : GameLocalization25D.T("Đang tắt", "Off");
        if (GUI.Button(new Rect(sx, y - 2f, btnCtrlW, 30f), autoTgtLabel, s.autoSelectTarget ? _primaryBtnStyle : _actionBtnStyle))
        {
            s.autoSelectTarget = !s.autoSelectTarget;
            saveSystem.SaveSettings();
        }
        GUI.Label(new Rect(lx, y + 27f, cw - 12f, 20f),
            GameLocalization25D.T(
                "Bật: đánh/dùng skill tự chọn quái gần nhất (ưu tiên mục tiêu đã khoá)",
                "On: attacks/skills automatically target the nearest enemy (locked target first)"), _cardMutedStyle);
        y += rowH + 14f;

        // Allow Contents gate (Elf Cave, Demon Realm, Ninja Village)
        GUI.Label(new Rect(lx, y, lblW, 26f), "Allow Contents", _settingLabelStyle);
        string acLabel = s.allowContents ? GameLocalization25D.T("Đã bật (Mở khóa)", "Enabled (Unlocked)") : GameLocalization25D.T("Đang tắt (Khóa)", "Disabled (Locked)");
        if (GUI.Button(new Rect(sx, y - 2f, btnCtrlW, 30f), acLabel, s.allowContents ? _primaryBtnStyle : _actionBtnStyle))
        {
            s.allowContents = !s.allowContents;
            saveSystem.SaveSettings();
        }
        GUI.Label(new Rect(lx, y + 27f, cw - 12f, 20f),
            GameLocalization25D.T(
                "Mở khóa: Hang Làng Elf, Quỷ Giới và Làng Ninja",
                "Unlocks: Elf Cave, Demon Realm, and Ninja Village"), _cardMutedStyle);

        if (needScroll) GUI.EndScrollView();
        else GUI.EndGroup();

        // Action row (always visible & anchored at bottom of modal!)
        float actGap = 10f;
        float resetW = Mathf.Min(176f, (pw - 44f - actGap) * 0.52f);
        float saveW = Mathf.Min(150f, (pw - 44f - actGap) * 0.48f);
        if (GUI.Button(new Rect(panel.x + 22f, panel.yMax - 50f, resetW, 34f), GameLocalization25D.T("Khôi phục mặc định", "Reset Defaults"), _actionBtnStyle))
        {
            saveSystem.ResetSettingsDefaults();
        }
        if (GUI.Button(new Rect(panel.xMax - 22f - saveW, panel.yMax - 50f, saveW, 34f), GameLocalization25D.T("✦  Lưu & Đóng", "✦  Save & Close"), _primaryBtnStyle))
        {
            saveSystem.SaveSettings();
            SetState(_returnState);
        }
    }

    private string _newPlayerName = "";
    private GameSaveSystem25D.GameMode _newGameMode = GameSaveSystem25D.GameMode.Story;
    private GameSaveSystem25D.GameDifficulty _newDifficulty = GameSaveSystem25D.GameDifficulty.Easy;
    private bool _focusNewNameField;
    private GUIStyle _nameInputStyle;
    private GUIStyle _modeTitleStyle;
    private GUIStyle _modeDescStyle;

    private void OpenNewGameSetup()
    {
        _newPlayerName = GameSaveSystem25D.HasCustomPlayerName ? GameSaveSystem25D.PlayerName : "";
        _newGameMode = GameSaveSystem25D.CurrentGameMode;
        _newDifficulty = GameSaveSystem25D.CurrentDifficulty;
        _focusNewNameField = true;
        SetState(MenuState.NewGameSetup);
    }

    private void DrawNewGameSetupModal(float vw, float vh)
    {
        if (_nameInputStyle == null)
        {
            _nameInputStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 6, 6),
                normal = { textColor = new Color(1.0f, 0.94f, 0.72f), background = _texCard },
                focused = { textColor = Color.white, background = _texCardHover },
                hover = { textColor = Color.white, background = _texCardHover }
            };
            _modeTitleStyle = new GUIStyle(_cardTitleStyle)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _modeDescStyle = new GUIStyle(_cardMutedStyle)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
        }

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        bool compact = safe.width < 580f || safe.height < 460f;
        Rect panel = ResponsiveGUI25D.FitModal(safe, 620f, compact ? 458f : 430f, safe.width < 680f ? 10f : 18f);
        float pw = panel.width;
        DrawFrame(panel, _texPanel, _texGold, 2f);

        float pad = 22f;
        float cw = pw - pad * 2f;
        float y = panel.y + 16f;

        GUI.Label(new Rect(panel.x + pad, y, cw, 30f), GameLocalization25D.T("THIẾT LẬP HÀNH TRÌNH MỚI", "NEW JOURNEY SETUP"), _modalTitleStyle);
        y += 36f;
        GUI.DrawTexture(new Rect(panel.x + pad, y, cw, 1.5f), _texGoldDim);
        y += 14f;

        // 1. Player Name input
        GUI.Label(new Rect(panel.x + pad, y, cw, 22f), GameLocalization25D.T("1. Tên nhân vật (NPC sẽ gọi theo tên này)", "1. Character Name (NPCs will use this name)"), _settingLabelStyle);
        y += 26f;
        Rect fieldRect = new Rect(panel.x + pad, y, cw, 34f);
        GUI.DrawTexture(new Rect(fieldRect.x - 1.5f, fieldRect.y - 1.5f, fieldRect.width + 3f, fieldRect.height + 3f), _texGoldDim);
        GUI.SetNextControlName("NewGamePlayerName");
        string edited = GUI.TextField(fieldRect, _newPlayerName ?? "", GameSaveSystem25D.MaxPlayerNameLength, _nameInputStyle);
        if (edited != _newPlayerName)
        {
            _newPlayerName = edited.Replace("\r", "").Replace("\n", "").Replace("\t", " ");
        }
        if (_focusNewNameField && Event.current != null && Event.current.type == EventType.Repaint)
        {
            GUI.FocusControl("NewGamePlayerName");
            _focusNewNameField = false;
        }
        y += 38f;
        string previewName = GameSaveSystem25D.SanitizePlayerName(_newPlayerName);
        string nameHint = !string.IsNullOrWhiteSpace(_newPlayerName)
            ? GameLocalization25D.T($"Xem trước thoại: \"Chào {previewName}! Hôm nay thế nào?\"", $"Preview: \"Hi {previewName}! How's it going?\"")
            : GameLocalization25D.T(
                $"Để trống sẽ dùng tên mặc định \"{GameSaveSystem25D.DefaultPlayerName}\" (tối đa {GameSaveSystem25D.MaxPlayerNameLength} ký tự).",
                $"Leave blank for default name (max {GameSaveSystem25D.MaxPlayerNameLength} characters).");
        GUI.Label(new Rect(panel.x + pad, y, cw, 20f), nameHint, _cardMutedStyle);
        y += 28f;

        // 2. Game Mode selector (Story vs Exploration)
        GUI.Label(new Rect(panel.x + pad, y, cw, 22f), GameLocalization25D.T("2. Chế độ chơi", "2. Game Mode"), _settingLabelStyle);
        y += 26f;
        float mGap = 12f;
        float mW = (cw - mGap) * 0.5f;
        float mH = compact ? 92f : 86f;
        for (int mi = 0; mi < 2; mi++)
        {
            var mode = (GameSaveSystem25D.GameMode)mi;
            bool selected = _newGameMode == mode;
            Rect card = new Rect(panel.x + pad + mi * (mW + mGap), y, mW, mH);
            DrawFrame(card, selected ? _texCardHover : _texCard, selected ? (mi == 0 ? _texGold : _texCyan) : _texBorderSlate, selected ? 2f : 1f);
            string tag = mi == 0
                ? (selected ? GameLocalization25D.T("● ✦ Cốt truyện", "● ✦ Story Mode") : GameLocalization25D.T("○ ✦ Cốt truyện", "○ ✦ Story Mode"))
                : (selected ? GameLocalization25D.T("● Khám phá", "● Exploration") : GameLocalization25D.T("○ Khám phá", "○ Exploration"));
            GUI.Label(new Rect(card.x + 12f, card.y + 8f, card.width - 24f, 22f), tag, _modeTitleStyle);
            GUI.Label(new Rect(card.x + 12f, card.y + 32f, card.width - 24f, card.height - 38f),
                GameSaveSystem25D.GetGameModeDescription(mode), _modeDescStyle);
            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                _newGameMode = mode;
                GameAudioManager25D.PlayUiClick();
            }
        }
        y += mH + 14f;

        // 3. Difficulty selector
        GUI.Label(new Rect(panel.x + pad, y, cw, 22f), GameLocalization25D.T("3. Độ khó quái & Boss", "3. Enemy & Boss Difficulty"), _settingLabelStyle);
        y += 26f;
        float dGap = 8f;
        float dBtnW = (cw - dGap * 3f) / 4f;
        Color prevBg = GUI.backgroundColor;
        for (int di = 0; di < 4; di++)
        {
            var gd = (GameSaveSystem25D.GameDifficulty)di;
            bool selected = _newDifficulty == gd;
            GUI.backgroundColor = selected
                ? (di == 0 ? new Color(0.50f, 0.96f, 0.58f)
                    : di == 1 ? new Color(0.98f, 0.88f, 0.44f)
                    : di == 2 ? new Color(1.00f, 0.62f, 0.34f)
                    : new Color(1.00f, 0.36f, 0.36f))
                : Color.white;
            if (GUI.Button(new Rect(panel.x + pad + di * (dBtnW + dGap), y, dBtnW, 32f),
                GameSaveSystem25D.GetDifficultyLabel(gd), selected ? _primaryBtnStyle : _actionBtnStyle))
            {
                _newDifficulty = gd;
                GameAudioManager25D.PlayUiClick();
            }
        }
        GUI.backgroundColor = prevBg;
        y += 36f;
        GUI.Label(new Rect(panel.x + pad, y, cw, 20f),
            GameLocalization25D.T(
                $"Hiện chọn: {GameSaveSystem25D.GetDifficultyLabel(_newDifficulty)} ({GameSaveSystem25D.GetDifficultySummary(_newDifficulty)}) — có thể chỉnh lại sau trong Cài đặt.",
                $"Selected: {GameSaveSystem25D.GetDifficultyLabel(_newDifficulty)} ({GameSaveSystem25D.GetDifficultySummary(_newDifficulty)}) — changeable in Settings."),
            _cardMutedStyle);

        // Footer buttons
        float bw = Mathf.Min(176f, (cw - 14f) * 0.48f);
        if (GUI.Button(new Rect(panel.x + pad, panel.yMax - 50f, bw, 36f), GameLocalization25D.T("Quay lại", "Back"), _actionBtnStyle))
        {
            SetState(_returnState);
        }
        if (GUI.Button(new Rect(panel.xMax - pad - bw, panel.yMax - 50f, bw, 36f), GameLocalization25D.T("✦ Bắt đầu chơi", "✦ Start Game"), _primaryBtnStyle))
        {
            GameAudioManager25D.PlayUiClick();
            saveSystem?.StartNewGame(_newPlayerName, _newGameMode, _newDifficulty);
            SetState(MenuState.Closed);
        }
    }

    private void DrawConfirmModal(float vw, float vh, string title, string body, string confirmLabel, System.Action onYes, System.Action onNo)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 480f, 220f, 16f);
        float pw = panel.width;
        DrawFrame(panel, _texPanel, _texGold, 2f);

        GUI.Label(new Rect(panel.x + 22f, panel.y + 18f, pw - 44f, 30f), title, _modalTitleStyle);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 56f, pw - 44f, panel.height - 118f), body, _cardMutedStyle);

        float bw = Mathf.Min(140f, (pw - 56f) * 0.48f);
        if (GUI.Button(new Rect(panel.x + 22f, panel.yMax - 48f, bw, 34f), GameLocalization25D.T("Huỷ", "Cancel"), _actionBtnStyle))
        {
            onNo?.Invoke();
        }
        if (GUI.Button(new Rect(panel.xMax - 22f - bw, panel.yMax - 48f, bw, 34f), confirmLabel, _primaryBtnStyle))
        {
            onYes?.Invoke();
        }
    }

    private void DrawProgressBar(Rect r, int percent, string label)
    {
        GUI.DrawTexture(r, _texBarTrack);
        float pct = Mathf.Clamp01(percent / 100f);
        if (pct > 0f)
        {
            Rect fillR = new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * pct, r.height - 2f);
            GUI.DrawTexture(fillR, pct >= 0.99f ? _texGold : _texBarFill);
        }
        GUI.Label(r, label, _barPctStyle);
    }

    private void DrawFrame(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f), bg);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static Texture2D MakeCenterScrim(Color col)
    {
        const int sz = 128;
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < sz; y++)
        {
            float yn = y / (float)(sz - 1);
            for (int x = 0; x < sz; x++)
            {
                float xn = x / (float)(sz - 1);
                float dx = (xn - 0.5f) / 0.28f;
                float dy = (yn - 0.5f) / 0.42f;
                float a = Mathf.Exp(-(dx * dx + dy * dy)) * col.a;
                t.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
            }
        }
        t.Apply();
        return t;
    }

    private static Texture2D MakeRadialDot(Color col)
    {
        const int sz = 32;
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float mid = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(mid, mid)) / mid;
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                t.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
            }
        }
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
