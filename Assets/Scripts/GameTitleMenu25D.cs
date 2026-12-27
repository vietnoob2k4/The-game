using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Full-screen cinematic JRPG Title Screen & In-Game Pause Menu:
/// - Animated key-art background (Ken Burns drift + rising magic embers)
/// - Title logo crest ("FANTASIA CHRONICLES — Giữa Thực Tại & Dị Giới")
/// - Main options: Tiếp tục, Chơi mới, Tải game, Cài đặt, Thoát game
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

    [Header("Artwork")]
    [SerializeField] private Texture2D titleBackground;
    [SerializeField] private Texture2D titleCrest;
    [SerializeField] private bool openTitleOnStart = true;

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

    // Styles
    private GUIStyle _eyebrowStyle;
    private GUIStyle _logoMainStyle;
    private GUIStyle _logoShadowStyle;
    private GUIStyle _subtitleStyle;
    private GUIStyle _menuBtnStyle;
    private GUIStyle _menuBtnSelStyle;
    private GUIStyle _menuSubStyle;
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

    private void DrawTitleBackdrop(float vw, float vh)
    {
        if (titleBackground != null)
        {
            // Subtle cinematic Ken Burns slow drift/zoom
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

        // Floating animated golden & cyan magic embers
        if (_embers != null)
        {
            Color prev = GUI.color;
            for (int i = 0; i < _embers.Length; i++)
            {
                Ember e = _embers[i];
                float ex = (e.x + Mathf.Sin(_animTime * e.swayFreq + e.phase) * e.swayAmp) * vw;
                float ey = e.y * vh;
                float pulse = 0.42f + 0.50f * Mathf.Sin(_animTime * 1.9f + e.phase);
                GUI.color = new Color(1f, 1f, 1f, pulse * 0.85f);
                GUI.DrawTexture(new Rect(ex - e.size * 0.5f, ey - e.size * 0.5f, e.size, e.size),
                    e.cyan ? _texSoftGlowCyan : _texSoftGlowGold);
            }
            GUI.color = prev;
        }
    }

    private void DrawTitleMenu(float vw, float vh)
    {
        float leftX = Mathf.Max(42f, vw * 0.055f);
        float topY = Mathf.Max(54f, vh * 0.13f);

        // Delicate top eyebrow
        GUI.Label(new Rect(leftX + 4f, topY, 380f, 22f), "✦  BIÊN NIÊN SỬ HAI THẾ GIỚI", _eyebrowStyle);

        // Shadowed metallic gold Title Logo
        GUI.Label(new Rect(leftX + 3f, topY + 25f, 520f, 66f), "FANTASIA", _logoShadowStyle);
        GUI.Label(new Rect(leftX, topY + 22f, 520f, 66f), "FANTASIA", _logoMainStyle);
        GUI.Label(new Rect(leftX + 3f, topY + 79f, 520f, 66f), "CHRONICLES", _logoShadowStyle);
        GUI.Label(new Rect(leftX, topY + 76f, 520f, 66f), "CHRONICLES", _logoMainStyle);

        // Ornate divider crest
        if (titleCrest != null)
        {
            GUI.DrawTexture(new Rect(leftX - 8f, topY + 136f, 340f, 50f), titleCrest, ScaleMode.ScaleToFit);
        }
        else
        {
            GUI.DrawTexture(new Rect(leftX, topY + 150f, 300f, 2f), _texGold);
        }

        GUI.Label(new Rect(leftX + 4f, topY + 178f, 400f, 28f), "Giữa Thực Tại & Dị Giới", _subtitleStyle);

        // Main menu column
        int latestSlot = saveSystem != null ? saveSystem.GetMostRecentSlotIndex() : -1;
        bool hasSave = latestSlot >= 0;
        GameSaveSystem25D.SaveSlotData latestData = hasSave ? saveSystem.GetSlotSummary(latestSlot) : null;
        int occupied = saveSystem != null ? saveSystem.CountOccupiedSlots() : 0;

        float btnX = leftX + 2f;
        float btnW = 304f;
        float btnH = 48f;
        float gap = 11f;
        float curY = topY + 226f;

        if (hasSave && latestData != null)
        {
            string contSub = $"Lv.{latestData.stats?.level ?? 1}  •  {latestData.progressPercent}%  •  {latestData.zoneLabel}";
            DrawTitleButton(new Rect(btnX, curY, btnW, btnH + 14f), 0, "TIẾP TỤC", contSub, primaryAccent: true);
            curY += btnH + 14f + gap;
        }
        else if (_selectedTitleBtn == 0)
        {
            _selectedTitleBtn = 1;
        }

        DrawTitleButton(new Rect(btnX, curY, btnW, btnH), 1, "CHƠI MỚI", null, primaryAccent: !hasSave);
        curY += btnH + gap;

        string loadLabel = occupied > 0 ? $"TẢI GAME   ({occupied}/{GameSaveSystem25D.TotalSlots})" : "TẢI GAME";
        DrawTitleButton(new Rect(btnX, curY, btnW, btnH), 2, loadLabel, null, primaryAccent: false);
        curY += btnH + gap;

        DrawTitleButton(new Rect(btnX, curY, btnW, btnH), 3, "CÀI ĐẶT", null, primaryAccent: false);
        curY += btnH + gap;

        DrawTitleButton(new Rect(btnX, curY, btnW, btnH), 4, "THOÁT GAME", null, primaryAccent: false);

        // Footer version & controls hint
        GUI.Label(new Rect(leftX + 2f, vh - 34f, 440f, 22f), "↑/↓ Chọn  •  Enter Xác nhận  •  Nhấn chuột để bắt đầu", _menuSubStyle);
        GUI.Label(new Rect(vw - 320f, vh - 34f, 298f, 22f), "v1.0  •  © 2026 Fantasia Project", _versionStyle);
    }

    private void DrawTitleButton(Rect r, int idx, string label, string subLabel, bool primaryAccent)
    {
        bool isMouseOver = r.Contains(Event.current.mousePosition);
        if (isMouseOver) _selectedTitleBtn = idx;
        bool selected = (_selectedTitleBtn == idx);

        // Left antique-gold ribbon indicator
        Rect border = new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f);
        GUI.DrawTexture(border, selected ? _texGold : (primaryAccent ? _texGoldDim : _texBorderSlate));
        GUI.DrawTexture(r, selected ? _texBtnHover : _texBtnNormal);

        if (selected || primaryAccent)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, 5f, r.height), selected ? _texGold : _texGoldDim);
        }

        string display = selected ? $"✦  {label}" : $"    {label}";
        GUIStyle st = selected ? _menuBtnSelStyle : _menuBtnStyle;
        if (!string.IsNullOrEmpty(subLabel))
        {
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                ActivateTitleOption(idx);
            }
            GUIStyle topLabel = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(22, 16, 0, 0),
                normal = { textColor = selected ? new Color(1f, 0.92f, 0.60f) : new Color(0.92f, 0.93f, 0.97f) }
            };
            GUI.Label(new Rect(r.x, r.y + 4f, r.width, r.height * 0.54f), display, topLabel);
            GUI.Label(new Rect(r.x + 26f, r.y + r.height * 0.55f, r.width - 34f, 20f), subLabel, _menuSubStyle);
        }
        else
        {
            if (GUI.Button(r, display, st))
            {
                ActivateTitleOption(idx);
            }
        }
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
