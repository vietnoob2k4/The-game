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
        Settings,
        ConfirmNewGame,
        ConfirmReturnTitle,
        ConfirmDeleteSlot
    }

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
    private Ember[] _embers;
    private float _animTime;
    private float _savedTimeScale = 1f;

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

    private void SetState(MenuState next)
    {
        _state = next;
        bool open = next != MenuState.Closed;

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
                ((next == MenuState.LoadBrowser || next == MenuState.Settings || next == MenuState.ConfirmNewGame || next == MenuState.ConfirmDeleteSlot) &&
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
            if (_state == MenuState.Pause)
            {
                SetState(MenuState.Closed);
            }
            else if (_state == MenuState.SaveBrowser || _state == MenuState.LoadBrowser || _state == MenuState.Settings ||
                     _state == MenuState.ConfirmNewGame || _state == MenuState.ConfirmReturnTitle)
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
            bool hasSave = saveSystem != null && saveSystem.GetMostRecentSlotIndex() >= 0;
            int minIdx = hasSave ? 0 : 1;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                _selectedTitleBtn--;
                if (_selectedTitleBtn < minIdx) _selectedTitleBtn = 4;
            }
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            {
                _selectedTitleBtn++;
                if (_selectedTitleBtn > 4) _selectedTitleBtn = minIdx;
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
            if (saveSystem != null && saveSystem.HasActiveSession)
            {
                _returnState = MenuState.Title;
                SetState(MenuState.ConfirmNewGame);
            }
            else
            {
                saveSystem?.StartNewGame();
                SetState(MenuState.Closed);
            }
        }
        else if (idx == 2)
        {
            _returnState = MenuState.Title;
            SetState(MenuState.LoadBrowser);
        }
        else if (idx == 3)
        {
            _returnState = MenuState.Title;
            SetState(MenuState.Settings);
        }
        else if (idx == 4)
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
    }

    private void OnGUI()
    {
        if (_state == MenuState.Closed) return;

        InitStyles();
        int prevDepth = GUI.depth;
        GUI.depth = -1000;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        bool onTitleBackdrop = _state == MenuState.Title || (_returnState == MenuState.Title &&
            (_state == MenuState.LoadBrowser || _state == MenuState.Settings || _state == MenuState.ConfirmNewGame || _state == MenuState.ConfirmDeleteSlot));

        if (onTitleBackdrop)
        {
            DrawTitleBackdrop(vw, vh);
        }
        else
        {
            GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _texDimOverlay);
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
            case MenuState.Settings:
                DrawSettingsModal(vw, vh);
                break;
            case MenuState.ConfirmNewGame:
                DrawConfirmModal(vw, vh, "BẮT ĐẦU TRÒ CHƠI MỚI?",
                    "Mọi tiến độ chưa lưu ở phiên hiện tại sẽ được đặt lại về đầu game (Nhà chính, Lv.1, 5,000,000đ).\nCác ô đã lưu trước đó vẫn được giữ nguyên.",
                    "Chơi mới", () =>
                    {
                        saveSystem?.StartNewGame();
                        SetState(MenuState.Closed);
                    }, () => SetState(_returnState));
                break;
            case MenuState.ConfirmReturnTitle:
                DrawConfirmModal(vw, vh, "VỀ MÀN HÌNH CHÍNH?",
                    "Bạn có muốn quay lại màn hình mở đầu? Hãy chắc chắn bạn đã lưu tiến độ hiện tại.",
                    "Về Trang Chủ", () => SetState(MenuState.Title), () => SetState(MenuState.Pause));
                break;
            case MenuState.ConfirmDeleteSlot:
                string slLabel = _pendingDeleteSlot == GameSaveSystem25D.AutoSaveSlotIndex ? "Ô TỰ ĐỘNG LƯU" : $"Ô LƯU {_pendingDeleteSlot}";
                DrawConfirmModal(vw, vh, $"XOÁ {slLabel}?",
                    "Dữ liệu lưu ở ô này sẽ bị xoá vĩnh viễn và không thể khôi phục.",
                    "Xoá", () =>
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

    private void DrawTitleBackdrop(float vw, float vh)
    {
        if (HasPixelParallaxAssets)
        {
            // 1. Static deep twilight sky covering full screen
            GUI.DrawTexture(new Rect(0f, 0f, vw, vh), pxSky, ScaleMode.StretchToFill);

            // Preserve crisp square pixels at any aspect ratio (16:9 native = 480x270)
            float screenAspect = vw / Mathf.Max(1f, vh);
            const float nativeAspect = 480f / 270f;
            float baseUvWidth = 480f / 1440f; // 1/3 of seamless 3-screen loop
            float uvWidth = baseUvWidth * (screenAspect / nativeAspect);

            // 2. Stars drifting slowly BEHIND the giant stepped moon
            if (pxStars != null)
            {
                DrawSeamlessLayer(vw, vh, pxStars, Mathf.Repeat(_animTime * scrollStarsSpeed, 1f), uvWidth);
            }

            // 3. Giant stepped pixel moon anchored upper-right (true square aspect ratio)
            if (pxMoon != null)
            {
                float moonW = vh * nativeAspect;
                float moonX = vw - moonW;
                GUI.DrawTexture(new Rect(moonX, 0f, moonW, vh), pxMoon, ScaleMode.StretchToFill, true);
            }

            // 4. Drifting blocky pixel clouds passing in front of stars & moon
            if (pxClouds != null)
            {
                DrawSeamlessLayer(vw, vh, pxClouds, Mathf.Repeat(_animTime * scrollCloudsSpeed, 1f), uvWidth);
            }

            // 5. Distant mountain ridge silhouette
            if (pxFarRidge != null)
            {
                DrawSeamlessLayer(vw, vh, pxFarRidge, Mathf.Repeat(_animTime * scrollFarRidgeSpeed, 1f), uvWidth);
            }

            // 6. Mid-world seamless landmark loop (Pillar + Hero, Castle, Torii, Sakura, City, Elf, Demon)
            DrawSeamlessLayer(vw, vh, pxMidWorld, Mathf.Repeat(_animTime * scrollMidWorldSpeed, 1f), uvWidth);

            // 7. Foreground tall silhouetted trees + grass blade floor
            if (pxFgTrees != null)
            {
                DrawSeamlessLayer(vw, vh, pxFgTrees, Mathf.Repeat(_animTime * scrollFgTreesSpeed, 1f), uvWidth);
            }

            // 8. Crisp square drifting pixel embers / sakura petals / magic motes
            if (_embers != null)
            {
                Color prev = GUI.color;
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
                GUI.color = prev;
            }

            // 9. Subtle elliptical dark scrim around center so logo & narrow buttons pop over the moon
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
        float cx = vw * 0.5f;
        float k = Mathf.Clamp(Mathf.Min(vw / 1280f, vh / 720f), 0.72f, 1.35f);

        // Centered horizontal pixel-aligned antique-gold bars with stepped cyan diamond end-caps
        float barW = 586f * k;
        float barH = Mathf.Max(4f, Mathf.Round(8f * k));
        float barX = cx - barW * 0.5f;
        float topBarY = vh * (188f / 1080f);
        float botBarY = vh * (628f / 1080f);

        // Eyebrow above top bar
        GUIStyle ey = _eyebrowStyle;
        ey.alignment = TextAnchor.MiddleCenter;
        ey.fontSize = Mathf.Max(9, Mathf.RoundToInt(10.5f * k));
        GUI.Label(new Rect(cx - 260f * k, topBarY - 24f * k, 520f * k, 18f * k), "BIÊN NIÊN SỬ HAI THẾ GIỚI", ey);

        // Top & bottom rule bars + cyan pixel diamond end-caps
        GUI.DrawTexture(new Rect(barX, topBarY, barW, barH), _texPxBarGold);
        DrawPixelDiamond(barX, topBarY + barH * 0.5f, 3f * k);
        DrawPixelDiamond(barX + barW, topBarY + barH * 0.5f, 3f * k);

        GUI.DrawTexture(new Rect(barX, botBarY, barW, barH), _texPxBarGold);
        DrawPixelDiamond(barX, botBarY + barH * 0.5f, 3f * k);
        DrawPixelDiamond(barX + barW, botBarY + barH * 0.5f, 3f * k);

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

        float btnH = Mathf.Round(30f * k);
        float gap = Mathf.Round(8f * k);
        float curY = botBarY + barH + 40f * k;
        float baseBtnW = 385f * k;
        float activeBtnW = 410f * k;

        if (!hasSave && _selectedTitleBtn == 0)
        {
            _selectedTitleBtn = 1;
        }

        _pxBtnLabelStyle.fontSize = Mathf.Max(13, Mathf.RoundToInt(17.5f * k));
        _pxBtnLabelSelStyle.fontSize = _pxBtnLabelStyle.fontSize;

        if (hasSave && latestData != null)
        {
            DrawTitleButton(new Rect(cx - activeBtnW * 0.5f, curY, activeBtnW, btnH), 0, "TIẾP TỤC", k);
            curY += btnH + gap;
        }

        float wNew = !hasSave ? activeBtnW : baseBtnW;
        DrawTitleButton(new Rect(cx - wNew * 0.5f, curY, wNew, btnH), 1, "CHƠI MỚI", k);
        curY += btnH + gap;

        string loadLabel = occupied > 0 ? $"TẢI GAME  ({occupied}/{GameSaveSystem25D.TotalSlots})" : "TẢI GAME";
        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 2, loadLabel, k);
        curY += btnH + gap;

        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 3, "CÀI ĐẶT", k);
        curY += btnH + gap;

        DrawTitleButton(new Rect(cx - baseBtnW * 0.5f, curY, baseBtnW, btnH), 4, "THOÁT GAME", k);
        curY += btnH;

        // Quiet save summary line right below buttons
        if (hasSave && latestData != null)
        {
            _pxHintCenterStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10.5f * k));
            string sum = $"Bản lưu gần nhất: Lv.{latestData.stats?.level ?? 1}  •  {latestData.progressPercent}%  •  {latestData.zoneLabel}";
            GUI.Label(new Rect(cx - 280f * k, curY + 5f * k, 560f * k, 18f * k), sum, _pxHintCenterStyle);
        }

        // Minimal footer corner hints
        _pxHintLeftStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10.5f * k));
        _versionStyle.fontSize = _pxHintLeftStyle.fontSize;
        GUI.Label(new Rect(28f, vh - 28f, 340f, 18f), "↑/↓ Chọn  •  Enter Xác nhận", _pxHintLeftStyle);
        GUI.Label(new Rect(vw - 320f, vh - 28f, 292f, 18f), "v1.0  •  © 2026 Fantasia Project", _versionStyle);
    }

    private void DrawPixelDiamond(float cx, float cy, float unit)
    {
        float u = Mathf.Max(1.5f, Mathf.Round(unit));
        // Stepped pixel cyan diamond matching the approved Twilight artwork
        GUI.DrawTexture(new Rect(cx - u * 0.5f, cy - u * 3.5f, u, u * 7f), _texCyan);
        GUI.DrawTexture(new Rect(cx - u * 1.5f, cy - u * 2.5f, u * 3f, u * 5f), _texCyan);
        GUI.DrawTexture(new Rect(cx - u * 2.5f, cy - u * 1.5f, u * 5f, u * 3f), _texCyan);
        GUI.DrawTexture(new Rect(cx - u * 3.5f, cy - u * 0.5f, u * 7f, u), _texCyan);
        // Bright icy center highlight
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
        float pw = 400f;
        float ph = 420f;
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawFrame(panel, _texPanel, _texGold, 2f);

        GUI.Label(new Rect(panel.x + 26f, panel.y + 20f, pw - 52f, 32f), "TẠM DỪNG", _modalTitleStyle);
        GUI.DrawTexture(new Rect(panel.x + 26f, panel.y + 56f, pw - 52f, 1.5f), _texGoldDim);

        // Live session progress mini-card
        Rect infoBox = new Rect(panel.x + 26f, panel.y + 68f, pw - 52f, 68f);
        DrawFrame(infoBox, _texCard, _texBorderSlate, 1f);
        int pct = saveSystem != null ? saveSystem.CalculateLiveProgressPercent() : 0;
        string playStr = saveSystem != null ? GameSaveSystem25D.FormatPlaytime(saveSystem.PlaytimeSeconds) : "00:00:00";
        GUI.Label(new Rect(infoBox.x + 12f, infoBox.y + 8f, infoBox.width - 24f, 20f), $"Tiến độ hiện tại: {pct}%  •  Chơi: {playStr}", _cardTitleStyle);
        DrawProgressBar(new Rect(infoBox.x + 12f, infoBox.y + 34f, infoBox.width - 24f, 20f), pct, $"{pct}% hoàn thành");

        float bx = panel.x + 26f;
        float bw = pw - 52f;
        float bh = 42f;
        float by = panel.y + 154f;
        float gap = 10f;

        if (GUI.Button(new Rect(bx, by, bw, bh), "✦   Tiếp tục chơi", _primaryBtnStyle)) SetState(MenuState.Closed);
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "Lưu game (Save)", _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.SaveBrowser);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "Tải game (Load)", _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.LoadBrowser);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "Cài đặt", _actionBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.Settings);
        }
        by += bh + gap;
        if (GUI.Button(new Rect(bx, by, bw, bh), "Về màn hình chính", _dangerBtnStyle))
        {
            _returnState = MenuState.Pause;
            SetState(MenuState.ConfirmReturnTitle);
        }
    }

    private void DrawSlotBrowser(float vw, float vh, bool saveMode)
    {
        float pw = Mathf.Min(960f, vw - 40f);
        float ph = Mathf.Min(600f, vh - 40f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawFrame(panel, _texPanel, _texGold, 2f);

        string header = saveMode ? "LƯU GAME  —  CHỌN Ô LƯU" : "TẢI GAME  —  TIẾN ĐỘ ĐÃ LƯU";
        GUI.Label(new Rect(panel.x + 24f, panel.y + 16f, 520f, 32f), header, _modalTitleStyle);

        if (GUI.Button(new Rect(panel.xMax - 110f, panel.y + 18f, 86f, 30f), "Quay lại", _actionBtnStyle))
        {
            SetState(_returnState);
            return;
        }
        GUI.DrawTexture(new Rect(panel.x + 24f, panel.y + 56f, pw - 48f, 1.5f), _texGoldDim);

        // 2 cols x 3 rows grid of 6 rich save cards
        const int cols = 2;
        const int rows = 3;
        float padX = 24f;
        float padTop = 72f;
        float padBot = 24f;
        float gap = 14f;
        float cardW = (pw - padX * 2f - gap * (cols - 1)) / cols;
        float cardH = (ph - padTop - padBot - gap * (rows - 1)) / rows;

        for (int i = 0; i < GameSaveSystem25D.TotalSlots; i++)
        {
            int r = i / cols;
            int c = i % cols;
            Rect cr = new Rect(panel.x + padX + c * (cardW + gap), panel.y + padTop + r * (cardH + gap), cardW, cardH);
            GameSaveSystem25D.SaveSlotData data = saveSystem != null ? saveSystem.GetSlotSummary(i) : null;
            DrawSaveSlotCard(cr, i, data, saveMode);
        }
    }

    private void DrawSaveSlotCard(Rect r, int slotIndex, GameSaveSystem25D.SaveSlotData data, bool saveMode)
    {
        bool isAuto = slotIndex == GameSaveSystem25D.AutoSaveSlotIndex;
        bool hover = r.Contains(Event.current.mousePosition);
        DrawFrame(r, hover ? _texCardHover : _texCard, data != null ? (isAuto ? _texCyan : _texGoldDim) : _texBorderSlate, data != null ? 1.5f : 1f);

        // Header badge & timestamp
        Rect badge = new Rect(r.x + 12f, r.y + 10f, isAuto ? 104f : 72f, 22f);
        GUI.Box(badge, isAuto ? "TỰ ĐỘNG" : $"Ô LƯU {slotIndex}", isAuto ? _badgeCyanStyle : _badgeGoldStyle);

        if (data == null)
        {
            GUI.Label(new Rect(r.x + 12f, r.y + r.height * 0.42f, r.width - 24f, 26f), "—  Ô lưu trống  —", _cardMutedStyle);
            if (saveMode && !isAuto)
            {
                if (GUI.Button(new Rect(r.xMax - 128f, r.yMax - 40f, 114f, 28f), "Lưu vào ô này", _primaryBtnStyle))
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
        DrawProgressBar(new Rect(r.x + 12f, r.y + 39f, r.width - 24f, 18f), pct, $"Tiến độ game: {pct}%");

        int lv = data.stats != null ? data.stats.level : 1;
        int hp = data.stats != null ? data.stats.hp : 100;
        int mhp = data.stats != null ? data.stats.maxHp : 100;
        int atk = data.stats != null ? data.stats.baseAttack : 5;
        int vnd = data.stats != null ? data.stats.money : 0;
        int gold = data.stats != null ? data.stats.fantasiaGold : 0;

        GUI.Label(new Rect(r.x + 12f, r.y + 63f, r.width - 24f, 20f),
            $"Khu vực: {data.zoneLabel}", _cardTitleStyle);
        GUI.Label(new Rect(r.x + 12f, r.y + 84f, r.width - 24f, 18f),
            $"Lv.{lv}  •  HP {hp}/{mhp}  •  ATK {atk}  •  Đồng hành {data.recruitedCount}/4  •  Đấu thắng {data.defeatedDuelistsCount}", _cardTextStyle);
        GUI.Label(new Rect(r.x + 12f, r.y + 104f, r.width - 24f, 18f),
            $"VNĐ: {vnd:N0}đ   •   Fantasia: {gold:N0} G   •   Đã khám phá: {data.visitedZones?.Count ?? 1} vùng", _cardMutedStyle);

        float btnY = r.yMax - 36f;
        if (saveMode)
        {
            if (!isAuto && GUI.Button(new Rect(r.x + 12f, btnY, 92f, 26f), "Ghi đè", _primaryBtnStyle))
            {
                saveSystem?.SaveToSlot(slotIndex);
            }
            float loadX = isAuto ? (r.x + 12f) : (r.x + 112f);
            if (GUI.Button(new Rect(loadX, btnY, isAuto ? 116f : 80f, 26f), isAuto ? "✦  Tải AUTO" : "Tải", _actionBtnStyle))
            {
                if (saveSystem != null && saveSystem.LoadFromSlot(slotIndex)) SetState(MenuState.Closed);
            }
            if (GUI.Button(new Rect(r.xMax - 82f, btnY, 70f, 26f), "Xoá", _dangerBtnStyle))
            {
                _pendingDeleteSlot = slotIndex;
                SetState(MenuState.ConfirmDeleteSlot);
            }
        }
        else
        {
            if (GUI.Button(new Rect(r.x + 12f, btnY, 126f, 26f), "✦  Tải tiến độ", _primaryBtnStyle))
            {
                if (saveSystem != null && saveSystem.LoadFromSlot(slotIndex)) SetState(MenuState.Closed);
            }
            if (GUI.Button(new Rect(r.xMax - 82f, btnY, 70f, 26f), "Xoá", _dangerBtnStyle))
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

        float pw = Mathf.Min(590f, vw - 36f);
        float ph = Mathf.Min(552f, vh - 36f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawFrame(panel, _texPanel, _texGold, 2f);

        GUI.Label(new Rect(panel.x + 26f, panel.y + 18f, 360f, 32f), "CÀI ĐẶT  (SETTINGS)", _modalTitleStyle);
        GUI.DrawTexture(new Rect(panel.x + 26f, panel.y + 56f, pw - 52f, 1.5f), _texGoldDim);

        float lx = panel.x + 28f;
        float sx = panel.x + 250f;
        float sw = pw - 332f;
        float y = panel.y + 76f;
        float rowH = 48f;

        // Volume
        GUI.Label(new Rect(lx, y, 210f, 26f), "Âm lượng tổng", _settingLabelStyle);
        s.masterVolume = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.masterVolume, 0f, 1f);
        GUI.Label(new Rect(sx + sw + 10f, y, 60f, 24f), $"{Mathf.RoundToInt(s.masterVolume * 100f)}%", _cardTitleStyle);
        y += rowH;

        // Camera zoom sensitivity
        GUI.Label(new Rect(lx, y, 210f, 26f), "Độ nhạy Zoom Camera", _settingLabelStyle);
        s.zoomSensitivity = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.zoomSensitivity, 0.15f, 1.25f);
        GUI.Label(new Rect(sx + sw + 10f, y, 60f, 24f), $"{s.zoomSensitivity:0.00}", _cardTitleStyle);
        y += rowH;

        // UI Scale (live!)
        GUI.Label(new Rect(lx, y, 210f, 26f), "Tỉ lệ giao diện (HUD)", _settingLabelStyle);
        float newScale = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.uiScale, 0.85f, 1.20f);
        if (Mathf.Abs(newScale - s.uiScale) > 0.005f)
        {
            s.uiScale = newScale;
            ResponsiveGUI25D.UserScaleMultiplier = s.uiScale;
        }
        GUI.Label(new Rect(sx + sw + 10f, y, 60f, 24f), $"{Mathf.RoundToInt(s.uiScale * 100f)}%", _cardTitleStyle);
        y += rowH;

        // Camera Smoothness
        GUI.Label(new Rect(lx, y, 210f, 26f), "Độ mượt Camera", _settingLabelStyle);
        s.cameraSmooth = GUI.HorizontalSlider(new Rect(sx, y + 6f, sw, 18f), s.cameraSmooth, 0f, 0.35f);
        GUI.Label(new Rect(sx + sw + 10f, y, 60f, 24f), $"{s.cameraSmooth:0.00}s", _cardTitleStyle);
        y += rowH;

        // Fullscreen toggle
        GUI.Label(new Rect(lx, y, 210f, 26f), "Chế độ màn hình", _settingLabelStyle);
        if (GUI.Button(new Rect(sx, y - 2f, 180f, 30f), s.fullscreen ? "Toàn màn hình" : "Cửa sổ", _actionBtnStyle))
        {
            s.fullscreen = !s.fullscreen;
        }
        y += rowH;

        // Hotkeys toggle
        GUI.Label(new Rect(lx, y, 210f, 26f), "Hiện gợi ý phím tắt", _settingLabelStyle);
        if (GUI.Button(new Rect(sx, y - 2f, 180f, 30f), s.showHotkeys ? "Đang bật" : "Đang tắt", _actionBtnStyle))
        {
            s.showHotkeys = !s.showHotkeys;
        }
        y += rowH;

        // Touch controls mode (Auto / Always On / Off)
        GUI.Label(new Rect(lx, y, 210f, 26f), "Điều khiển cảm ứng", _settingLabelStyle);
        string touchLabel = s.touchControlMode == 1 ? "Luôn bật (Test PC)" : (s.touchControlMode == 2 ? "Tắt" : "Tự động (Di động)");
        if (GUI.Button(new Rect(sx, y - 2f, 210f, 30f), touchLabel, _actionBtnStyle))
        {
            s.touchControlMode = (s.touchControlMode + 1) % 3;
            MobileControls25D.CurrentMode = (MobileControls25D.TouchMode)s.touchControlMode;
        }
        y += rowH;

        // Allow Contents gate (Elf Cave, Demon Realm, Ninja Village)
        GUI.Label(new Rect(lx, y, 210f, 26f), "Allow Contents", _settingLabelStyle);
        string acLabel = s.allowContents ? "Đã bật (Mở khóa)" : "Đang tắt (Khóa)";
        if (GUI.Button(new Rect(sx, y - 2f, 210f, 30f), acLabel, s.allowContents ? _primaryBtnStyle : _actionBtnStyle))
        {
            s.allowContents = !s.allowContents;
            saveSystem.SaveSettings();
        }
        GUI.Label(new Rect(lx, y + 29f, pw - 56f, 20f), "Mở khóa: Hang Làng Elf, Quỷ Giới và Làng Ninja", _cardMutedStyle);

        // Action row
        if (GUI.Button(new Rect(panel.x + 28f, panel.yMax - 54f, 176f, 34f), "Khôi phục mặc định", _actionBtnStyle))
        {
            saveSystem.ResetSettingsDefaults();
        }
        if (GUI.Button(new Rect(panel.xMax - 178f, panel.yMax - 54f, 150f, 34f), "✦  Lưu & Đóng", _primaryBtnStyle))
        {
            saveSystem.SaveSettings();
            SetState(_returnState);
        }
    }

    private void DrawConfirmModal(float vw, float vh, string title, string body, string confirmLabel, System.Action onYes, System.Action onNo)
    {
        float pw = Mathf.Min(480f, vw - 40f);
        float ph = 220f;
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawFrame(panel, _texPanel, _texGold, 2f);

        GUI.Label(new Rect(panel.x + 24f, panel.y + 20f, pw - 48f, 30f), title, _modalTitleStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 62f, pw - 48f, 76f), body, _cardMutedStyle);

        if (GUI.Button(new Rect(panel.x + 24f, panel.yMax - 52f, 130f, 34f), "Huỷ", _actionBtnStyle))
        {
            onNo?.Invoke();
        }
        if (GUI.Button(new Rect(panel.xMax - 174f, panel.yMax - 52f, 150f, 34f), confirmLabel, _primaryBtnStyle))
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
