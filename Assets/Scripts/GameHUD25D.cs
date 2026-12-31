using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Responsive dark-slate & warm-gold RPG HUD (scales cleanly across any resolution/aspect):
/// - Top-left compact status card (live portrait matching equipped outfit + HP/Stamina/Hunger/EXP/Currency)
/// - [I] / [Tab] / [C]: Unified Status & Inventory modal (left: full character status & stats;
///   right: 12-slot inventory grid + item details & Equip/Use updating stats live side-by-side).
/// </summary>
[DisallowMultipleComponent]
public class GameHUD25D : MonoBehaviour
{
    [SerializeField] private PlayerInventoryStatus25D stats;
    [SerializeField] private PlayerSpriteAnimator25D animator;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private Texture2D portraitBlack;
    [SerializeField] private Texture2D portraitBrown;

    private bool _showCharacterMenu;
    private int _characterMenuTab; // 0 = Trang bị & Kho đồ, 1 = Điểm cộng, 2 = Kỹ năng
    private bool _externalPanelOpen;
    private int _selectedSlot = 0;
    private string _toastMsg;
    private float _toastTimer;
    private Vector2 _menuScroll;
    private Vector2 _skillScroll;
    private Rect _topLeftCardRect;
    private Rect _menuButtonRect;
    private Rect _quickSlotRect;
    private float _lastGuiScale = 1f;
    private float _quickUseCooldownTimer;
    private const float QuickUseCooldownDuration = 0.75f;

    private Texture2D _backdropTex;
    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _slotBg;
    private Texture2D _slotSelBg;
    private Texture2D _cardBg;
    private Texture2D _borderCol;
    private Texture2D _barTrack;
    private Texture2D _hpFill;
    private Texture2D _mpFill;
    private Texture2D _stamFill;
    private Texture2D _hungerFill;
    private Texture2D _expFill;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _btnGoldBg;
    private Texture2D _btnGoldHoverBg;
    private Texture2D _goldBorder;
    private Texture2D _cyanBorder;
    private Texture2D _cooldownTex;
    private Texture2D _badgeBg;

    private GUIStyle _titleStyle;
    private GUIStyle _headerTitleStyle;
    private GUIStyle _sectionStyle;
    private GUIStyle _textStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _barLabelStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnGoldStyle;
    private GUIStyle _toastStyle;
    private GUIStyle _statValueStyle;
    private GUIStyle _statLabelStyle;
    private GUIStyle _qtyStyle;
    private GUIStyle _equippedBadgeStyle;
    private GUIStyle _quickBadgeStyle;
    private GUIStyle _itemTitleStyle;
    private GUIStyle _keyFallbackStyle;

    public bool IsAnyPanelOpen => _showCharacterMenu || _externalPanelOpen;
    public bool IsHiddenForTitle { get; set; }
    public bool ShowHotkeysHint { get; set; } = true;
    public System.Action OnMenuButtonPressed;
    public float QuickUseCooldownRatio => QuickUseCooldownDuration > 0f ? Mathf.Clamp01(_quickUseCooldownTimer / QuickUseCooldownDuration) : 0f;

    public bool IsScreenPointOverHudControls(Vector2 screenPos)
    {
        if (_showCharacterMenu || IsHiddenForTitle || _lastGuiScale <= 0.001f) return false;
        Vector2 vp = new Vector2(screenPos.x / _lastGuiScale, (Screen.height - screenPos.y) / _lastGuiScale);
        if (_topLeftCardRect.Contains(vp)) return true;
        if (!_externalPanelOpen && _menuButtonRect.Contains(vp)) return true;
        if (!_externalPanelOpen && !MobileControls25D.IsVisible && _quickSlotRect.Contains(vp)) return true;
        return false;
    }

    public void TriggerQuickUse()
    {
        if (stats == null || IsHiddenForTitle || GameTitleMenu25D.IsOverlayOpen) return;
        if (_quickUseCooldownTimer > 0f) return;
        string msg = stats.UseQuickItem(out bool consumed);
        if (consumed) _quickUseCooldownTimer = QuickUseCooldownDuration;
        if (!string.IsNullOrEmpty(msg)) ShowToast(msg, 2.2f);
    }

    public void ToggleCharacterMenu()
    {
        if (_externalPanelOpen || IsHiddenForTitle) return;
        _showCharacterMenu = !_showCharacterMenu;
    }

    // Backward-compatible aliases — both open the unified Status & Inventory modal
    public void ToggleInventory() => ToggleCharacterMenu();
    public void ToggleStatus() => ToggleCharacterMenu();

    public void SetExternalPanelOpen(bool open)
    {
        _externalPanelOpen = open;
        if (open)
        {
            _showCharacterMenu = false;
        }
    }

    private void Awake()
    {
        _backdropTex = MakeTex(new Color(0.02f, 0.03f, 0.05f, 0.62f));
        _panelBg = MakeTex(new Color(0.09f, 0.11f, 0.15f, 0.96f));
        _headerBg = MakeTex(new Color(0.12f, 0.15f, 0.21f, 1f));
        _slotBg = MakeTex(new Color(0.15f, 0.18f, 0.24f, 0.98f));
        _slotSelBg = MakeTex(new Color(0.22f, 0.26f, 0.35f, 1f));
        _cardBg = MakeTex(new Color(0.12f, 0.15f, 0.20f, 0.98f));
        _borderCol = MakeTex(new Color(0.30f, 0.34f, 0.42f, 1f));
        _goldBorder = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _cyanBorder = MakeTex(new Color(0.38f, 0.84f, 0.96f, 1f));
        _cooldownTex = MakeTex(new Color(0.03f, 0.05f, 0.09f, 0.68f));
        _barTrack = MakeTex(new Color(0.06f, 0.07f, 0.09f, 1f));
        _hpFill = MakeTex(new Color(0.88f, 0.29f, 0.29f, 1f));
        _mpFill = MakeTex(new Color(0.24f, 0.56f, 0.94f, 1f));
        _stamFill = MakeTex(new Color(0.28f, 0.72f, 0.42f, 1f));
        _hungerFill = MakeTex(new Color(0.91f, 0.66f, 0.22f, 1f));
        _expFill = MakeTex(new Color(0.36f, 0.64f, 0.96f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.28f, 0.38f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.38f, 0.50f, 1f));
        _btnGoldBg = MakeTex(new Color(0.84f, 0.64f, 0.22f, 1f));
        _btnGoldHoverBg = MakeTex(new Color(0.95f, 0.76f, 0.32f, 1f));
        _badgeBg = MakeTex(new Color(0.06f, 0.08f, 0.12f, 0.88f));
    }

    private void OnDestroy()
    {
        DestroyTex(_backdropTex);
        DestroyTex(_panelBg);
        DestroyTex(_headerBg);
        DestroyTex(_slotBg);
        DestroyTex(_slotSelBg);
        DestroyTex(_cardBg);
        DestroyTex(_borderCol);
        DestroyTex(_goldBorder);
        DestroyTex(_cyanBorder);
        DestroyTex(_cooldownTex);
        DestroyTex(_barTrack);
        DestroyTex(_hpFill);
        DestroyTex(_mpFill);
        DestroyTex(_stamFill);
        DestroyTex(_hungerFill);
        DestroyTex(_expFill);
        DestroyTex(_btnBg);
        DestroyTex(_btnHoverBg);
        DestroyTex(_btnGoldBg);
        DestroyTex(_btnGoldHoverBg);
        DestroyTex(_badgeBg);
    }

    public void ShowToast(string message, float duration = 2.6f)
    {
        _toastMsg = message;
        _toastTimer = duration;
    }

    private void Update()
    {
        if (_toastTimer > 0f)
        {
            _toastTimer -= Time.deltaTime;
        }
        if (_quickUseCooldownTimer > 0f)
        {
            _quickUseCooldownTimer = Mathf.Max(0f, _quickUseCooldownTimer - Time.deltaTime);
        }

        Keyboard kb = Keyboard.current;
        if (kb == null || _externalPanelOpen || IsHiddenForTitle || GameTitleMenu25D.IsOverlayOpen) return;

        if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame)
        {
            if (!_showCharacterMenu) _characterMenuTab = 0;
            _showCharacterMenu = !_showCharacterMenu;
            if (_showCharacterMenu) GameAudioManager25D.PlayUiOpen(); else GameAudioManager25D.PlayUiClose();
        }
        else if (kb.vKey.wasPressedThisFrame)
        {
            if (_showCharacterMenu && _characterMenuTab == 2) { _showCharacterMenu = false; GameAudioManager25D.PlayUiClose(); }
            else { _showCharacterMenu = true; _characterMenuTab = 2; GameAudioManager25D.PlayUiOpen(); }
        }
        else if (kb.escapeKey.wasPressedThisFrame && _showCharacterMenu)
        {
            _showCharacterMenu = false;
            GameAudioManager25D.PlayUiClose();
        }
        else if (!_showCharacterMenu && kb.zKey.wasPressedThisFrame)
        {
            TriggerQuickUse();
        }
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.96f, 0.82f, 0.44f) }
        };
        _headerTitleStyle = new GUIStyle(_titleStyle)
        {
            fontSize = 19,
            alignment = TextAnchor.MiddleLeft
        };
        _sectionStyle = new GUIStyle(_titleStyle)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleLeft
        };
        _itemTitleStyle = new GUIStyle(_titleStyle)
        {
            fontSize = 14,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft
        };
        _textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            normal = { textColor = new Color(0.92f, 0.94f, 0.97f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            normal = { textColor = new Color(0.68f, 0.72f, 0.80f) }
        };
        _barLabelStyle = new GUIStyle(_textStyle)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            alignment = TextAnchor.MiddleCenter
        };
        _statLabelStyle = new GUIStyle(_mutedStyle)
        {
            fontSize = 10,
            wordWrap = false,
            alignment = TextAnchor.MiddleCenter
        };
        _statValueStyle = new GUIStyle(_titleStyle)
        {
            fontSize = 14,
            wordWrap = false,
            alignment = TextAnchor.MiddleCenter
        };
        _qtyStyle = new GUIStyle(_textStyle)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(0.98f, 0.98f, 1f) }
        };
        _equippedBadgeStyle = new GUIStyle(_titleStyle)
        {
            fontSize = 10,
            wordWrap = false,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.54f, 0.96f, 0.72f) }
        };
        _quickBadgeStyle = new GUIStyle(_titleStyle)
        {
            fontSize = 10,
            wordWrap = false,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.46f, 0.90f, 1f) }
        };
        _keyFallbackStyle = new GUIStyle(_mutedStyle)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.86f, 0.88f, 0.94f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _btnHoverBg },
            active = { textColor = Color.white, background = _btnHoverBg }
        };
        _btnGoldStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(0.08f, 0.09f, 0.12f), background = _btnGoldBg },
            hover = { textColor = Color.black, background = _btnGoldHoverBg },
            active = { textColor = Color.black, background = _btnGoldHoverBg }
        };
        _toastStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            normal = { textColor = new Color(1f, 0.92f, 0.60f), background = _panelBg }
        };
    }

    public static Rect LastTopLeftCardRect { get; private set; }
    public static Rect LastMenuButtonRect { get; private set; }
    public static float LastLegendBottomReserve { get; private set; }
    public static float LastQuickSlotRightX { get; private set; }

    private void OnGUI()
    {
        if (stats == null || IsHiddenForTitle)
        {
            LastMenuButtonRect = Rect.zero;
            LastLegendBottomReserve = 0f;
            return;
        }
        GUI.depth = _showCharacterMenu ? -300 : -120;
        InitStyles();

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        if (!_showCharacterMenu)
        {
            _lastGuiScale = ResponsiveGUI25D.LastScale;
            DrawTopLeftHUD(safe);
            if (ShowHotkeysHint && !MobileControls25D.ShouldShowForPlatform() && !_externalPanelOpen && !GameTitleMenu25D.IsOverlayOpen)
            {
                DrawHotkeyLegend(safe, vh);
            }
            else
            {
                LastLegendBottomReserve = (vh - safe.yMax) + 12f;
            }
            if (!MobileControls25D.IsVisible && !_externalPanelOpen && !GameTitleMenu25D.IsOverlayOpen)
            {
                DrawQuickUseBubble(safe, vh);
            }
            else
            {
                _quickSlotRect = Rect.zero;
                LastQuickSlotRightX = 0f;
            }
            if (!_externalPanelOpen && !GameTitleMenu25D.IsOverlayOpen)
            {
                float menuW = safe.width < 680f ? 84f : 104f;
                _menuButtonRect = new Rect(safe.xMax - menuW - 14f, safe.y + 14f, menuW, 34f);
                LastMenuButtonRect = _menuButtonRect;
                int unclaimedAch = AchievementManager25D.Instance != null ? AchievementManager25D.Instance.UnclaimedCount : 0;
                DrawBorderedPanel(_menuButtonRect, _panelBg, unclaimedAch > 0 ? _cyanBorder : _goldBorder, 1.5f);
                if (GUI.Button(_menuButtonRect, safe.width < 680f ? "≡ Menu" : "≡  Menu", _btnStyle))
                {
                    OnMenuButtonPressed?.Invoke();
                }
                if (unclaimedAch > 0)
                {
                    Rect dotR = new Rect(_menuButtonRect.xMax - 18f, _menuButtonRect.y - 5f, 22f, 16f);
                    DrawBorderedPanel(dotR, _btnGoldBg, _panelBg, 1f);
                    Color prevBadgeCol = _quickBadgeStyle.normal.textColor;
                    _quickBadgeStyle.normal.textColor = new Color(0.08f, 0.08f, 0.12f, 1f);
                    GUI.Label(dotR, unclaimedAch > 9 ? "9+" : unclaimedAch.ToString(), _quickBadgeStyle);
                    _quickBadgeStyle.normal.textColor = prevBadgeCol;
                }
            }
            else
            {
                _menuButtonRect = Rect.zero;
                LastMenuButtonRect = Rect.zero;
            }
        }
        else
        {
            LastMenuButtonRect = Rect.zero;
            DrawCharacterMenuModal(vw, vh, safe);
        }

        if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastMsg))
        {
            float tw = Mathf.Min(500f, safe.width - 32f);
            float th = 40f;
            Rect tr = new Rect(safe.x + (safe.width - tw) * 0.5f, safe.y + 16f, tw, th);
            DrawBorderedPanel(tr, _panelBg, _goldBorder, 2f);
            GUI.Label(tr, _toastMsg, _toastStyle);
        }

        ResponsiveGUI25D.End(prevMatrix);
    }

    private void DrawTopLeftHUD(Rect safe)
    {
        bool compactCard = safe.width < 760f;
        float cardW = Mathf.Clamp(safe.width * 0.25f, compactCard ? 228f : 276f, 352f);
        float cardH = compactCard ? 132f : 148f;
        Rect card = new Rect(safe.x + 14f, safe.y + 14f, cardW, cardH);
        _topLeftCardRect = card;
        LastTopLeftCardRect = card;

        bool canClick = !_externalPanelOpen && !GameTitleMenu25D.IsOverlayOpen;
        bool hovering = canClick && Event.current != null && card.Contains(Event.current.mousePosition);
        DrawBorderedPanel(card, hovering ? _cardBg : _panelBg, hovering ? _goldBorder : _borderCol, 2f);

        // Portrait matching active outfit with prominent golden Level badge
        float pSz = compactCard ? 64f : 86f;
        Rect pRect = new Rect(card.x + 8f, card.y + 10f, pSz, pSz);
        DrawBorderedPanel(pRect, _slotBg, _goldBorder, 1.5f);
        DrawCharacterPortrait(new Rect(pRect.x + 3f, pRect.y + 3f, pRect.width - 6f, pRect.height - 6f));

        // Golden Lv. badge pill pinned below the portrait frame
        Rect lvRect = new Rect(pRect.x, pRect.yMax + 6f, pRect.width, 22f);
        DrawBorderedPanel(lvRect, _panelBg, _goldBorder, 1.5f);
        GUIStyle lvStyle = new GUIStyle(_barLabelStyle)
        {
            fontSize = compactCard ? 10 : 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Clip,
            wordWrap = false,
            normal = { textColor = new Color(1f, 0.88f, 0.44f, 1f) }
        };
        string lvLabel = GameSaveSystem25D.HasCustomPlayerName
            ? $"{GameSaveSystem25D.PlayerName} • Lv.{stats.Level}"
            : $"Lv. {stats.Level}";
        GUI.Label(lvRect, lvLabel, lvStyle);

        float bx = pRect.xMax + 8f;
        float bw = card.xMax - bx - 10f;
        float barH = compactCard ? 14f : 16f;
        float barStep = compactCard ? 16f : 18f;
        DrawMiniBar(new Rect(bx, card.y + 8f, bw, barH), stats.Hp, stats.MaxHp, _hpFill, $"HP {stats.Hp}/{stats.MaxHp}");
        DrawMiniBar(new Rect(bx, card.y + 8f + barStep, bw, barH), stats.Mp, stats.MaxMp, _mpFill, $"MP {stats.Mp}/{stats.MaxMp}");
        DrawMiniBar(new Rect(bx, card.y + 8f + barStep * 2f, bw, barH), stats.Stamina, stats.MaxStamina, _stamFill,
            $"{GameLocalization25D.T("TL", "STA")} {stats.Stamina}/{stats.MaxStamina}");
        DrawMiniBar(new Rect(bx, card.y + 8f + barStep * 3f, bw, barH), stats.Hunger, stats.MaxHunger, _hungerFill,
            $"{GameLocalization25D.T("Đói", "HUN")} {stats.Hunger}/{stats.MaxHunger}");
        DrawMiniBar(new Rect(bx, card.y + 8f + barStep * 4f, bw, barH), stats.Exp, stats.ExpToNext, _expFill, $"EXP {stats.Exp}/{stats.ExpToNext}");

        float statY = card.y + 10f + barStep * 5f;
        GUIStyle vndStyle = new GUIStyle(_mutedStyle)
        {
            fontSize = compactCard ? 10 : 11,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            normal = { textColor = new Color(0.78f, 0.94f, 0.82f, 1f) }
        };
        GUIStyle goldStyle = new GUIStyle(_mutedStyle)
        {
            fontSize = compactCard ? 10 : 11,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            normal = { textColor = new Color(1f, 0.84f, 0.36f, 1f) }
        };
        GUI.Label(new Rect(bx, statY, bw, 17f),
            $"ATK {stats.TotalAttack} • DEF {stats.TotalDefense} • {GameLocalization25D.T("Đỡ", "BLK")} {stats.TotalBlockChance}%", vndStyle);
        GUI.Label(new Rect(bx, statY + 16f, bw, 17f), $"{stats.FantasiaGold:N0} G  •  {stats.Money:N0}đ", goldStyle);

        // Subtle clickable cue on bottom-right corner
        if (canClick)
        {
            PlayerSkillSystem25D sk = stats.GetComponent<PlayerSkillSystem25D>();
            int spAvail = sk != null ? sk.SkillPoints : 0;
            bool hasPts = stats.StatPoints > 0 || spAvail > 0;
            GUIStyle cueStyle = new GUIStyle(_statLabelStyle)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = (hovering || hasPts) ? new Color(1f, 0.88f, 0.44f, 1f) : new Color(0.66f, 0.72f, 0.82f, 0.78f) }
            };
            string cueTxt = hasPts ? $"+{stats.StatPoints}Đ • +{spAvail}SP" : "[I/C/V]";
            GUI.Label(new Rect(card.xMax - 92f, card.yMax - 20f, 82f, 16f), cueTxt, cueStyle);

            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                ToggleCharacterMenu();
            }
        }
    }

    private void DrawHotkeyLegend(Rect safe, float vh)
    {
        // Leave space on bottom-right for [P] Tổ đội + [F] Bạn bè pills so they never overlap the legend!
        float rightReserve = safe.width >= 900f ? 304f : 14f;
        float w = Mathf.Min(920f, Mathf.Max(200f, safe.width - 14f - rightReserve));
        PlayerSkillSystem25D sk = stats != null ? stats.GetComponent<PlayerSkillSystem25D>() : null;
        string skillHint = (sk != null && sk.HasVisitedFantasia) ? "[1-6] Skill  " : "";
        bool compact = w < 720f;
        string text = compact
            ? GameLocalization25D.T(
                $"[WASD] Đi  [E] Tương tác  [M] Bản đồ  [Q] NV  [U] Thành tựu  [F] Bạn  [Z] Thuốc\n{skillHint}[I/C] Trang bị & Túi  [V] Kỹ năng  [J] Đấm  [K] Chém",
                $"[WASD] Move  [E] Interact  [M] Map  [Q] Quest  [U] Achiev.  [F] Friends  [Z] Item\n{skillHint}[I/C] Gear & Bag  [V] Skills  [J] Punch  [K] Slash")
            : GameLocalization25D.T(
                $"[WASD] Đi  [E] Tương tác  [M] Bản đồ  [Q] Nhiệm vụ  [U] Thành tựu  [Z] Dùng nhanh  {skillHint}[V] Kỹ năng  [I/C] Túi  [J/K] Đánh",
                $"[WASD] Move  [E] Interact  [M] Map  [Q] Quests  [U] Achievements  [Z] Quick Use  {skillHint}[V] Skills  [I/C] Bag  [J/K] Attack");
        float h = Mathf.Max(compact ? 40f : 28f, _mutedStyle.CalcHeight(new GUIContent(text), w - 20f) + 10f);
        Rect r = new Rect(safe.x + 14f, safe.yMax - h - 10f, w, h);
        LastLegendBottomReserve = (vh - r.y) + 8f;
        DrawBorderedPanel(r, _panelBg, _borderCol, 1f);
        GUI.Label(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, h - 8f), text, _mutedStyle);
    }

    private void DrawQuickUseBubble(Rect safe, float vh)
    {
        float legendReserve = LastLegendBottomReserve > 0f ? LastLegendBottomReserve : ((vh - safe.yMax) + 12f);
        float sz = safe.width < 680f ? 56f : 66f;
        Rect r = new Rect(safe.x + 14f, vh - legendReserve - sz, sz, sz);
        _quickSlotRect = r;
        LastQuickSlotRightX = r.xMax;

        bool hasAssigned = stats.HasQuickUseItem;
        int qty = stats.QuickUseQuantity;
        bool hovering = Event.current != null && r.Contains(Event.current.mousePosition);
        Texture2D border = (hasAssigned && qty > 0) ? (hovering ? _cyanBorder : _goldBorder) : (hovering ? _goldBorder : _borderCol);
        DrawBorderedPanel(r, hovering ? _slotSelBg : _panelBg, border, 2f);

        Texture2D icon = hasAssigned ? stats.QuickUseDisplayIcon : null;
        if (icon != null)
        {
            Color prev = GUI.color;
            GUI.color = qty > 0 ? Color.white : new Color(1f, 1f, 1f, 0.34f);
            GUI.DrawTexture(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 20f), icon, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
        }
        else
        {
            GUI.Label(new Rect(r.x + 4f, r.y + 10f, r.width - 8f, 36f),
                hasAssigned ? GameLocalization25D.T("HẾT", "EMPTY") : GameLocalization25D.T("GÁN\n[I]", "SET\n[I]"), _keyFallbackStyle);
        }

        // Cooldown sweep overlay
        float cd = QuickUseCooldownRatio;
        if (cd > 0f)
        {
            float ch = (r.height - 4f) * cd;
            GUI.DrawTexture(new Rect(r.x + 2f, r.yMax - 2f - ch, r.width - 4f, ch), _cooldownTex);
        }

        // Bottom-left [Z] keycap pill
        Rect keyPill = new Rect(r.x + 4f, r.yMax - 20f, 19f, 16f);
        DrawBorderedPanel(keyPill, _headerBg, _cyanBorder, 1f);
        GUI.Label(keyPill, "Z", _quickBadgeStyle);

        // Bottom-right quantity pill when assigned
        if (hasAssigned)
        {
            Rect qtyPill = new Rect(r.xMax - 30f, r.yMax - 20f, 26f, 16f);
            GUI.DrawTexture(qtyPill, _badgeBg);
            Color prevQtyCol = _qtyStyle.normal.textColor;
            _qtyStyle.normal.textColor = qty > 0 ? new Color(0.98f, 0.98f, 1f) : new Color(1f, 0.44f, 0.44f);
            GUI.Label(qtyPill, qty > 0 ? $"x{qty}" : "0", _qtyStyle);
            _qtyStyle.normal.textColor = prevQtyCol;
        }

        if (hovering || !hasAssigned)
        {
            string tip = hasAssigned ? $"{stats.QuickUseDisplayName}  (×{qty})" : "Ô dùng nhanh [Z] — chọn thuốc trong [I] / cửa hàng";
            float tipW = Mathf.Min(300f, safe.xMax - r.xMax - 16f);
            if (tipW > 90f && hovering)
            {
                Rect tipR = new Rect(r.xMax + 8f, r.y + (r.height - 28f) * 0.5f, tipW, 28f);
                DrawBorderedPanel(tipR, _panelBg, _goldBorder, 1f);
                GUI.Label(new Rect(tipR.x + 8f, tipR.y + 4f, tipR.width - 16f, 20f), tip, _textStyle);
            }
        }

        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            TriggerQuickUse();
        }
    }

    private void DrawCharacterMenuModal(float vw, float vh, Rect safe)
    {
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _backdropTex);

        Rect panel = ResponsiveGUI25D.FitModal(safe, 1140f, 640f, safe.width < 680f ? 8f : 16f);
        DrawBorderedPanel(panel, _panelBg, _goldBorder, 2f);

        // Header
        float headerH = 58f;
        Rect header = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, headerH);
        GUI.DrawTexture(header, _headerBg);
        GUI.DrawTexture(new Rect(header.x, header.yMax - 1f, header.width, 1f), _borderCol);

        PlayerSkillSystem25D skillSys = stats.GetComponent<PlayerSkillSystem25D>();
        int sp = skillSys != null ? skillSys.SkillPoints : 0;

        float closeW = panel.width < 620f ? 78f : 96f;
        float achW = panel.width < 620f ? 96f : 132f;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 8f, panel.width - closeW - achW - 50f, 26f),
            panel.width < 620f
                ? GameLocalization25D.T("TRANG BỊ • KHO ĐỒ • KỸ NĂNG", "GEAR • BAG • SKILLS")
                : GameLocalization25D.T("TRANG BỊ • ĐIỂM CỘNG • KHO ĐỒ • KỸ NĂNG", "GEAR • STATS • INVENTORY • SKILLS"), _headerTitleStyle);
        string activeTitleHdr = AchievementManager25D.Instance != null ? AchievementManager25D.Instance.EquippedTitleLabel : "";
        string titleHdrPart = string.IsNullOrEmpty(activeTitleHdr) ? "" : GameLocalization25D.T($"  •  Danh hiệu: [{activeTitleHdr}]", $"  •  Title: [{activeTitleHdr}]");
        string sub = GameLocalization25D.T(
            $"{stats.CharacterName}  •  Lv.{stats.Level}  •  Túi: {stats.Items.Count}/{stats.MaxSlots}  •  ĐC: {stats.StatPoints}  •  SP: {sp}{titleHdrPart}",
            $"{stats.CharacterName}  •  Lv.{stats.Level}  •  Bag: {stats.Items.Count}/{stats.MaxSlots}  •  PTS: {stats.StatPoints}  •  SP: {sp}{titleHdrPart}");
        GUI.Label(new Rect(panel.x + 16f, panel.y + 34f, panel.width - closeW - achW - 50f, 18f), sub, _mutedStyle);

        int achUnclaimed = AchievementManager25D.Instance != null ? AchievementManager25D.Instance.UnclaimedCount : 0;
        string achBtnLabel = achUnclaimed > 0
            ? GameLocalization25D.T($"★ Thành tựu ({achUnclaimed})", $"★ Achiev. ({achUnclaimed})")
            : GameLocalization25D.T("★ Thành tựu [U]", "★ Achiev. [U]");
        Rect achBtnR = new Rect(panel.xMax - closeW - achW - 22f, panel.y + 15f, achW, 28f);
        DrawBorderedPanel(achBtnR, achUnclaimed > 0 ? _btnGoldBg : _btnBg, achUnclaimed > 0 ? _goldBorder : _borderCol, 1.2f);
        if (GUI.Button(achBtnR, achBtnLabel, achUnclaimed > 0 ? _btnGoldStyle : _btnStyle))
        {
            _showCharacterMenu = false;
            AchievementManager25D.EnsureInstance().OpenPanel();
            return;
        }

        if (GUI.Button(new Rect(panel.xMax - closeW - 14f, panel.y + 15f, closeW, 28f),
            panel.width < 620f ? GameLocalization25D.T("Đóng", "Close") : GameLocalization25D.T("Đóng (ESC)", "Close (ESC)"), _btnStyle))
        {
            _showCharacterMenu = false;
            return;
        }

        // Responsive tab switcher strip (never overflows narrow screens!)
        float pad = 16f;
        float tabY = panel.y + headerH + 8f;
        float tabH = 30f;
        float tabGap = 8f;
        float availTabsW = panel.width - pad * 2f;
        float tabW = Mathf.Min(186f, (availTabsW - tabGap * 2f) / 3f);
        Rect tab0 = new Rect(panel.x + pad, tabY, tabW, tabH);
        Rect tab1 = new Rect(tab0.xMax + tabGap, tabY, tabW, tabH);
        Rect tab2 = new Rect(tab1.xMax + tabGap, tabY, tabW, tabH);
        DrawBorderedPanel(tab0, _characterMenuTab == 0 ? _slotSelBg : _panelBg, _characterMenuTab == 0 ? _goldBorder : _borderCol, 1.4f);
        DrawBorderedPanel(tab1, _characterMenuTab == 1 ? _slotSelBg : _panelBg, (_characterMenuTab == 1 || stats.StatPoints > 0) ? _goldBorder : _borderCol, 1.4f);
        DrawBorderedPanel(tab2, _characterMenuTab == 2 ? _slotSelBg : _panelBg, _characterMenuTab == 2 ? _cyanBorder : _borderCol, 1.4f);
        if (GUI.Button(tab0, tabW < 130f ? GameLocalization25D.T("Kho đồ", "Bag") : GameLocalization25D.T("Trang bị & Kho đồ", "Gear & Bag"), _characterMenuTab == 0 ? _btnGoldStyle : _btnStyle))
            _characterMenuTab = 0;
        if (GUI.Button(tab1, tabW < 130f ? GameLocalization25D.T($"Điểm ({stats.StatPoints})", $"Pts ({stats.StatPoints})") : GameLocalization25D.T($"Điểm cộng ({stats.StatPoints})", $"Stat Points ({stats.StatPoints})"), _characterMenuTab == 1 ? _btnGoldStyle : _btnStyle))
            _characterMenuTab = 1;
        if (GUI.Button(tab2, tabW < 130f ? $"Skill ({sp})" : GameLocalization25D.T($"Kỹ năng (SP: {sp})", $"Skills (SP: {sp})"), _characterMenuTab == 2 ? _btnGoldStyle : _btnStyle))
            _characterMenuTab = 2;

        float bodyY = tabY + tabH + 10f;
        float bodyH = panel.yMax - bodyY - 14f;

        if (_characterMenuTab == 1)
        {
            DrawStatPointsTab(new Rect(panel.x + pad, bodyY, panel.width - pad * 2f, bodyH));
        }
        else if (_characterMenuTab == 2)
        {
            DrawSkillsTab(new Rect(panel.x + pad, bodyY, panel.width - pad * 2f, bodyH), skillSys);
        }
        else
        {
            bool sideBySide = panel.width >= 740f;
            if (sideBySide)
            {
                float leftW = Mathf.Clamp(panel.width * 0.35f, 300f, 376f);
                Rect leftCol = new Rect(panel.x + pad, bodyY, leftW, bodyH);
                Rect rightCol = new Rect(leftCol.xMax + 14f, bodyY, panel.xMax - pad - (leftCol.xMax + 14f), bodyH);
                DrawStatusColumn(leftCol);
                DrawInventoryColumn(rightCol);
            }
            else
            {
                Rect outer = new Rect(panel.x + pad, bodyY, panel.width - pad * 2f, bodyH);
                float innerW = outer.width - 18f;
                float statusH = 490f;
                float invH = EstimateInventoryColumnHeight(innerW);
                float totalH = statusH + 14f + invH;
                _menuScroll = TouchScrollView25D.BeginScrollView(outer, _menuScroll, new Rect(0f, 0f, innerW, totalH));
                DrawStatusColumn(new Rect(0f, 0f, innerW, statusH));
                DrawInventoryColumn(new Rect(0f, statusH + 14f, innerW, invH));
                GUI.EndScrollView();
            }
        }

        // Click outside the modal to close
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && !panel.Contains(ev.mousePosition))
        {
            _showCharacterMenu = false;
            ev.Use();
        }
    }

    private Vector2 _statPointsScroll;

    private void DrawStatPointsTab(Rect area)
    {
        DrawBorderedPanel(area, _cardBg, _borderCol, 1.4f);

        bool narrowHead = area.width < 600f;
        GUI.Label(new Rect(area.x + 16f, area.y + 10f, Mathf.Max(120f, area.width - (narrowHead ? 164f : 206f)), narrowHead ? 36f : 24f),
            $"PHÂN PHỐI ĐIỂM CỘNG  •  Còn lại: {stats.StatPoints} điểm   (+{PlayerInventoryStatus25D.StatPointsPerLevel} ĐC & +{PlayerSkillSystem25D.SkillPointsPerLevel} SP/cấp)",
            _sectionStyle);

        // Reset / Refund button
        float resetW = narrowHead ? 132f : 160f;
        Rect resetR = new Rect(area.xMax - resetW - 14f, area.y + 10f, resetW, 28f);
        if (GUI.Button(resetR, $"Tẩy điểm ({PlayerInventoryStatus25D.ResetStatsGoldCost} G)", _btnStyle))
        {
            stats.ResetAllocatedStats(PlayerInventoryStatus25D.ResetStatsGoldCost, out string rMsg);
            if (!string.IsNullOrEmpty(rMsg)) ShowToast(rMsg);
        }

        // Live summary strip
        float sumY = area.y + (narrowHead ? 50f : 44f);
        float sumH = area.width < 620f ? 42f : 34f;
        Rect sumR = new Rect(area.x + 16f, sumY, area.width - 32f, sumH);
        DrawBorderedPanel(sumR, _slotBg, _goldBorder, 1.2f);
        string summary = $"ATK: {stats.TotalAttack}   •   MaxHP: {stats.MaxHp}   •   MaxMP: {stats.MaxMp}   •   Chí mạng: {stats.TotalCritChance}%   •   Né đòn: {stats.TotalDodgeChance}%   •   DEF: {stats.TotalDefense}   •   Đỡ đòn: {stats.TotalBlockChance}%";
        GUI.Label(sumR, summary, _barLabelStyle);

        var rows = new (PlayerInventoryStatus25D.StatType type, string title, string perPt, string totalBonus, string desc, Color col)[]
        {
            (
                PlayerInventoryStatus25D.StatType.Attack,
                "TẤN CÔNG (Sức mạnh)",
                $"+{PlayerInventoryStatus25D.AtkPerStatPoint} ATK / điểm",
                $"Đang cộng: {stats.AllocatedAtk} điểm  →  +{stats.AllocatedAtk * PlayerInventoryStatus25D.AtkPerStatPoint} ATK",
                "Tăng trực tiếp sát thương đòn đánh thường và toàn bộ 6 kỹ năng.",
                new Color(1f, 0.78f, 0.36f)
            ),
            (
                PlayerInventoryStatus25D.StatType.Health,
                "MÁU (Sinh lực)",
                $"+{PlayerInventoryStatus25D.HpPerStatPoint} MaxHP / điểm",
                $"Đang cộng: {stats.AllocatedHp} điểm  →  +{stats.AllocatedHp * PlayerInventoryStatus25D.HpPerStatPoint} MaxHP",
                "Tăng giới hạn máu tối đa và hồi ngay lượng máu tương ứng khi cộng.",
                new Color(0.96f, 0.42f, 0.42f)
            ),
            (
                PlayerInventoryStatus25D.StatType.Mana,
                "MANA (Nội lực)",
                $"+{PlayerInventoryStatus25D.MpPerStatPoint} MaxMP / điểm",
                $"Đang cộng: {stats.AllocatedMp} điểm  →  +{stats.AllocatedMp * PlayerInventoryStatus25D.MpPerStatPoint} MaxMP",
                "Tăng giới hạn mana tối đa để tung kỹ năng liên tục hơn.",
                new Color(0.42f, 0.72f, 1f)
            ),
            (
                PlayerInventoryStatus25D.StatType.Dexterity,
                "KHÉO LÉO (Chí mạng & Né đòn)",
                $"+{PlayerInventoryStatus25D.CritPerDexPoint}% CM  •  +{PlayerInventoryStatus25D.DodgePerDexPoint}% Né / điểm",
                $"Đang cộng: {stats.AllocatedDex} điểm  →  +{stats.AllocatedDex * PlayerInventoryStatus25D.CritPerDexPoint}% CM, +{stats.AllocatedDex * PlayerInventoryStatus25D.DodgePerDexPoint}% Né",
                "Tăng tỷ lệ đòn đánh Chí mạng (×1.65 sát thương) và Né đòn (0 sát thương).",
                new Color(0.48f, 0.96f, 0.70f)
            ),
        };

        float startY = sumR.yMax + 12f;
        float gap = 10f;
        bool stackRowBtns = area.width < 520f;
        float availRowsH = Mathf.Max(120f, area.yMax - startY - 12f);
        float cardH = stackRowBtns ? 106f : Mathf.Clamp((availRowsH - gap * (rows.Length - 1)) / rows.Length, 72f, 92f);
        float totalRowsH = rows.Length * cardH + (rows.Length - 1) * gap;
        bool needScroll = totalRowsH > availRowsH + 1f;
        Rect listOuter = new Rect(area.x + 14f, startY, area.width - 28f, availRowsH);
        float innerW = listOuter.width - (needScroll ? 18f : 0f);
        if (needScroll)
            _statPointsScroll = TouchScrollView25D.BeginScrollView(listOuter, _statPointsScroll, new Rect(0f, 0f, innerW, totalRowsH));
        else
            GUI.BeginGroup(listOuter);

        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            Rect cr = new Rect(0f, i * (cardH + gap), innerW, cardH);
            DrawBorderedPanel(cr, _slotBg, _borderCol, 1.3f);

            // Color accent stripe
            GUI.DrawTexture(new Rect(cr.x + 2f, cr.y + 2f, 5f, cr.height - 4f), MakeStatAccentTemp(r.col));

            float tx = cr.x + 16f;
            float tw = stackRowBtns ? (cr.width - 26f) : (cr.width - 204f);
            Color prevC = _itemTitleStyle.normal.textColor;
            _itemTitleStyle.normal.textColor = r.col;
            GUI.Label(new Rect(tx, cr.y + 6f, tw, 22f), $"{r.title}   ({r.perPt})", _itemTitleStyle);
            _itemTitleStyle.normal.textColor = prevC;

            GUI.Label(new Rect(tx, cr.y + 28f, tw, 18f), r.totalBonus, _textStyle);
            GUI.Label(new Rect(tx, cr.y + 47f, tw, 20f), r.desc, _mutedStyle);

            bool canSpend = stats.StatPoints > 0;
            if (stackRowBtns)
            {
                float bw = (cr.width - 32f) * 0.5f;
                if (GUI.Button(new Rect(tx, cr.yMax - 34f, bw, 28f), "+1 điểm", canSpend ? _btnGoldStyle : _btnStyle))
                {
                    stats.AllocateStatPoint(r.type, 1, out string msg);
                    if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                }
                if (GUI.Button(new Rect(tx + bw + 8f, cr.yMax - 34f, bw, 28f), "+5 điểm", stats.StatPoints >= 5 ? _btnGoldStyle : _btnStyle))
                {
                    stats.AllocateStatPoint(r.type, 5, out string msg);
                    if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                }
            }
            else
            {
                float btnY = cr.y + (cr.height - 34f) * 0.5f;
                Rect b1 = new Rect(cr.xMax - 178f, btnY, 78f, 34f);
                Rect b5 = new Rect(cr.xMax - 92f, btnY, 78f, 34f);
                if (GUI.Button(b1, "+1 điểm", canSpend ? _btnGoldStyle : _btnStyle))
                {
                    stats.AllocateStatPoint(r.type, 1, out string msg);
                    if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                }
                if (GUI.Button(b5, "+5 điểm", stats.StatPoints >= 5 ? _btnGoldStyle : _btnStyle))
                {
                    stats.AllocateStatPoint(r.type, 5, out string msg);
                    if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                }
            }
        }

        if (needScroll) GUI.EndScrollView();
        else GUI.EndGroup();
    }

    private Texture2D MakeStatAccentTemp(Color c)
    {
        if (Mathf.Approximately(c.r, 1f)) return _goldBorder;
        if (c.r > 0.9f) return _hpFill;
        if (c.b > 0.9f) return _mpFill;
        return _stamFill;
    }

    private void DrawSkillsTab(Rect area, PlayerSkillSystem25D skillSys)
    {
        DrawBorderedPanel(area, _cardBg, _borderCol, 1.4f);
        if (skillSys == null)
        {
            GUI.Label(new Rect(area.x + 16f, area.y + 16f, area.width - 32f, 24f), "Hệ thống kỹ năng chưa sẵn sàng.", _mutedStyle);
            return;
        }

        GUI.Label(new Rect(area.x + 16f, area.y + 10f, area.width - 32f, 20f),
            $"KỸ NĂNG CHỦ ĐỘNG (phím [1]–[6])  •  Điểm kỹ năng (SP): {skillSys.SkillPoints}  •  MP: {stats.Mp}/{stats.MaxMp}  •  Vàng: {stats.FantasiaGold:N0} G",
            _sectionStyle);

        bool fantasiaUnlocked = skillSys.HasVisitedFantasia;
        float outerTop = area.y + 36f;
        if (!fantasiaUnlocked)
        {
            float warnH = area.width < 680f ? 36f : 26f;
            Rect warnRect = new Rect(area.x + 12f, area.y + 34f, area.width - 24f, warnH);
            DrawBorderedPanel(warnRect, _slotBg, _goldBorder, 1.2f);
            GUIStyle warnStyle = new GUIStyle(_barLabelStyle)
            {
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.86f, 0.42f) }
            };
            GUI.Label(new Rect(warnRect.x + 10f, warnRect.y + 2f, warnRect.width - 20f, warnH - 4f),
                "⚠ Chưa thể dùng kỹ năng — Hãy đến vùng đất Fantasia ít nhất 1 lần để đánh thức sức mạnh [1]–[6]!",
                warnStyle);
            outerTop = warnRect.yMax + 8f;
        }

        Rect outer = new Rect(area.x + 12f, outerTop, area.width - 24f, area.yMax - outerTop - 12f);
        int cols = outer.width >= 660f ? 2 : 1;
        float gap = 12f;
        float innerW = outer.width - 18f;
        float cardW = (innerW - gap * (cols - 1)) / cols;
        float cardH = 126f;
        int rows = Mathf.CeilToInt(PlayerSkillSystem25D.SkillDefs.Length / (float)cols);
        float totalH = rows * (cardH + gap);

        _skillScroll = TouchScrollView25D.BeginScrollView(outer, _skillScroll, new Rect(0f, 0f, innerW, Mathf.Max(totalH, outer.height)));
        for (int i = 0; i < PlayerSkillSystem25D.SkillDefs.Length; i++)
        {
            var d = PlayerSkillSystem25D.SkillDefs[i];
            int lv = skillSys.GetSkillLevel(d.id);
            bool unlocked = lv > 0;
            bool maxed = lv >= PlayerSkillSystem25D.MaxSkillLevel;
            int r = i / cols;
            int c = i % cols;
            Rect cr = new Rect(c * (cardW + gap), r * (cardH + gap), cardW, cardH);
            DrawBorderedPanel(cr, _slotBg, unlocked ? _goldBorder : _borderCol, unlocked ? 1.5f : 1f);

            Rect ir = new Rect(cr.x + 10f, cr.y + 10f, 58f, 58f);
            DrawBorderedPanel(ir, _panelBg, unlocked ? _cyanBorder : _borderCol, 1.4f);
            Texture2D icon = skillSys.GetIcon(d.id);
            if (icon != null)
            {
                Color pc = GUI.color;
                GUI.color = unlocked ? Color.white : new Color(0.5f, 0.5f, 0.56f, 0.72f);
                GUI.DrawTexture(new Rect(ir.x + 4f, ir.y + 4f, ir.width - 8f, ir.height - 8f), icon, ScaleMode.ScaleToFit, true);
                GUI.color = pc;
            }

            float tx = ir.xMax + 12f;
            float tw = cr.width - tx - 10f + cr.x;
            GUI.Label(new Rect(tx, cr.y + 8f, tw, 22f),
                unlocked ? $"[{d.hotkeyNum}] {d.name}  •  Lv.{lv}/{PlayerSkillSystem25D.MaxSkillLevel}" : $"[{d.hotkeyNum}] {d.name}  (Chưa mở khóa)",
                _itemTitleStyle);
            GUI.Label(new Rect(tx, cr.y + 31f, tw, 16f),
                $"Hiệu ứng: {skillSys.GetScaledEffectLabel(d, lv)}  •  {d.mpCost} MP  •  {d.cooldown:F1}s CD",
                _quickBadgeStyle);
            GUI.Label(new Rect(tx, cr.y + 49f, tw, 34f), d.shortDesc, _mutedStyle);

            float by = cr.yMax - 36f;
            if (!unlocked)
            {
                Rect bSp = new Rect(cr.x + 10f, by, (cr.width - 28f) * 0.5f, 26f);
                Rect bGold = new Rect(bSp.xMax + 8f, by, (cr.width - 28f) * 0.5f, 26f);
                if (GUI.Button(bSp, "Mở bằng 1 SP", skillSys.SkillPoints > 0 ? _btnGoldStyle : _btnStyle))
                {
                    if (skillSys.TryUnlockOrUpgrade(d.id, false, out string msg)) ShowToast(msg);
                    else ShowToast(msg);
                }
                if (GUI.Button(bGold, $"Mở ({d.unlockGoldCost} G)", _btnStyle))
                {
                    if (skillSys.TryUnlockOrUpgrade(d.id, true, out string msg)) ShowToast(msg);
                    else ShowToast(msg);
                }
            }
            else
            {
                Rect bUp = new Rect(cr.x + 10f, by, (cr.width - 28f) * 0.56f, 26f);
                Rect bCast = new Rect(bUp.xMax + 8f, by, (cr.width - 28f) * 0.44f, 26f);
                if (GUI.Button(bUp, maxed ? "ĐÃ TỐI ĐA" : "Nâng cấp (1 SP)", (!maxed && skillSys.SkillPoints > 0) ? _btnGoldStyle : _btnStyle))
                {
                    if (skillSys.TryUnlockOrUpgrade(d.id, false, out string msg)) ShowToast(msg);
                    else ShowToast(msg);
                }
                if (GUI.Button(bCast, fantasiaUnlocked ? $"Dùng [{d.hotkeyNum}]" : "Cần Fantasia", _btnStyle))
                {
                    if (fantasiaUnlocked) _showCharacterMenu = false;
                    skillSys.CastSkillByIndex(i);
                }
            }
        }
        GUI.EndScrollView();
    }

    private void DrawStatusColumn(Rect col)
    {
        DrawBorderedPanel(col, _cardBg, _borderCol, 1.4f);

        GUI.Label(new Rect(col.x + 14f, col.y + 8f, col.width - 28f, 18f), "TRẠNG THÁI & 5 Ô TRANG BỊ", _sectionStyle);

        // Identity + Portrait card
        float topY = col.y + 30f;
        Rect pRect = new Rect(col.x + 14f, topY, 68f, 68f);
        DrawBorderedPanel(pRect, _slotBg, _goldBorder, 1.5f);
        DrawCharacterPortrait(new Rect(pRect.x + 3f, pRect.y + 3f, pRect.width - 6f, pRect.height - 6f));

        float infoX = pRect.xMax + 10f;
        float infoW = col.xMax - infoX - 10f;
        GUI.Label(new Rect(infoX, topY, infoW, 20f), $"{stats.CharacterName}  •  Lv.{stats.Level}", _titleStyle);

        string outfitName = animator == null ? "Đồ chiến thuật đen" : animator.ActiveOutfitDisplayName;
        string zoneLabel = zoneManager != null ? zoneManager.CurrentZoneLabel : "Trong nhà";
        string eqTitle = AchievementManager25D.Instance != null ? AchievementManager25D.Instance.EquippedTitleLabel : "";
        string outfitLine = string.IsNullOrEmpty(eqTitle) ? $"Trang phục: {outfitName}" : $"Danh hiệu: [{eqTitle}]";
        GUI.Label(new Rect(infoX, topY + 21f, infoW, 16f), outfitLine, _mutedStyle);
        GUI.Label(new Rect(infoX, topY + 37f, infoW, 16f), $"Tiền mặt: {stats.Money:N0}đ", _mutedStyle);
        GUI.Label(new Rect(infoX, topY + 53f, infoW, 16f), $"Tốc chạy: {Mathf.RoundToInt(stats.MoveSpeedMultiplier * 100f)}% • {zoneLabel}", _mutedStyle);

        // 5 Paper-Doll Equipment Slots (click equipped slot to unequip!)
        float eqY = pRect.yMax + 10f;
        PlayerInventoryStatus25D.ItemCategory[] eqCats =
        {
            PlayerInventoryStatus25D.ItemCategory.Weapon,
            PlayerInventoryStatus25D.ItemCategory.Armor,
            PlayerInventoryStatus25D.ItemCategory.Shield,
            PlayerInventoryStatus25D.ItemCategory.Helmet,
            PlayerInventoryStatus25D.ItemCategory.Accessory
        };
        string[] eqLabels = { "Vũ khí", "Giáp", "Khiên", "Mũ", "Nhẫn" };
        float eqGap = 6f;
        float eqW = col.width - 28f;
        float eqSlotSz = Mathf.Floor((eqW - eqGap * 4f) / 5f);
        eqSlotSz = Mathf.Clamp(eqSlotSz, 46f, 60f);
        float eqStartX = col.x + (col.width - (eqSlotSz * 5f + eqGap * 4f)) * 0.5f;

        for (int s = 0; s < 5; s++)
        {
            Rect er = new Rect(eqStartX + s * (eqSlotSz + eqGap), eqY, eqSlotSz, eqSlotSz);
            string eqId = stats.GetEquippedId(eqCats[s]);
            var eqItem = stats.FindItem(eqId);
            bool hasEq = eqItem != null;
            DrawBorderedPanel(er, _slotBg, hasEq ? _goldBorder : _borderCol, hasEq ? 1.6f : 1f);
            if (hasEq && eqItem.icon != null)
            {
                GUI.DrawTexture(new Rect(er.x + 6f, er.y + 6f, er.width - 12f, er.height - 12f), eqItem.icon, ScaleMode.ScaleToFit, true);
            }
            else
            {
                GUI.Label(er, eqLabels[s], _statLabelStyle);
            }
            GUI.Label(new Rect(er.x - 2f, er.yMax + 1f, er.width + 4f, 13f), eqLabels[s], _statLabelStyle);
            if (hasEq && GUI.Button(er, GUIContent.none, GUIStyle.none))
            {
                string msg = stats.UnequipSlot(eqCats[s]);
                if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
            }
        }

        // Vital bars
        float bx = col.x + 14f;
        float bw = col.width - 28f;
        float barY = eqY + eqSlotSz + 20f;
        GUI.Label(new Rect(bx, barY, bw, 16f), "CHỈ SỐ SINH TỒN", _sectionStyle);
        barY += 18f;

        DrawMiniBar(new Rect(bx, barY, bw, 19f), stats.Hp, stats.MaxHp, _hpFill, $"HP: {stats.Hp} / {stats.MaxHp}");
        DrawMiniBar(new Rect(bx, barY + 23f, bw, 19f), stats.Mp, stats.MaxMp, _mpFill, $"MP: {stats.Mp} / {stats.MaxMp}");
        DrawMiniBar(new Rect(bx, barY + 46f, bw, 19f), stats.Stamina, stats.MaxStamina, _stamFill, $"TL: {stats.Stamina} / {stats.MaxStamina}");
        DrawMiniBar(new Rect(bx, barY + 69f, bw, 19f), stats.Hunger, stats.MaxHunger, _hungerFill, $"Đói: {stats.Hunger} / {stats.MaxHunger}");
        DrawMiniBar(new Rect(bx, barY + 92f, bw, 19f), stats.Exp, stats.ExpToNext, _expFill, $"EXP: {stats.Exp} / {stats.ExpToNext}");

        // 6 Compact Stat Cells (3x2 grid)
        float boxY = barY + 120f;
        float gap = 7f;
        int statCols = 2;
        int statRows = 3;
        float cellW = (bw - gap) / statCols;
        float cellH = Mathf.Clamp((col.yMax - boxY - 12f - gap * (statRows - 1)) / statRows, 36f, 48f);

        DrawStatCell(new Rect(bx, boxY, cellW, cellH), "TẤN CÔNG (ATK)", $"{stats.TotalAttack}", new Color(1f, 0.80f, 0.42f));
        DrawStatCell(new Rect(bx + cellW + gap, boxY, cellW, cellH), "PHÒNG THỦ (DEF)", $"{stats.TotalDefense}", new Color(0.68f, 0.86f, 1f));
        DrawStatCell(new Rect(bx, boxY + cellH + gap, cellW, cellH), "ĐỠ ĐÒN (KHIÊN)", $"{stats.TotalBlockChance}%", new Color(0.46f, 0.94f, 0.66f));
        DrawStatCell(new Rect(bx + cellW + gap, boxY + cellH + gap, cellW, cellH), "CHÍ MẠNG (CRIT)", $"{stats.TotalCritChance}%", new Color(1f, 0.56f, 0.40f));
        DrawStatCell(new Rect(bx, boxY + (cellH + gap) * 2f, cellW, cellH), "NÉ ĐÒN (DODGE)", $"{stats.TotalDodgeChance}%", new Color(0.48f, 0.92f, 1f));
        DrawStatCell(new Rect(bx + cellW + gap, boxY + (cellH + gap) * 2f, cellW, cellH), "VÀNG FANTASIA", $"{stats.FantasiaGold:N0} G", new Color(1f, 0.86f, 0.36f));
    }

    private void DrawStatCell(Rect rect, string label, string value, Color valueColor)
    {
        DrawBorderedPanel(rect, _slotBg, _borderCol, 1f);
        GUI.Label(new Rect(rect.x + 6f, rect.y + 6f, rect.width - 12f, 14f), label, _statLabelStyle);
        Color prev = _statValueStyle.normal.textColor;
        _statValueStyle.normal.textColor = valueColor;
        GUI.Label(new Rect(rect.x + 6f, rect.y + rect.height - 26f, rect.width - 12f, 20f), value, _statValueStyle);
        _statValueStyle.normal.textColor = prev;
    }

    private int ComputeInventoryCols(float availW)
    {
        if (availW >= 620f) return 6;
        if (availW >= 400f) return 4;
        if (availW >= 260f) return 3;
        return 2;
    }

    private float EstimateInventoryColumnHeight(float colW)
    {
        float availW = colW - 28f;
        int cols = ComputeInventoryCols(availW);
        int rows = Mathf.CeilToInt(Mathf.Max(1, stats.MaxSlots) / (float)cols);
        float gap = 9f;
        float slotSize = Mathf.Clamp(Mathf.Floor((availW - gap * (cols - 1)) / cols), 54f, 82f);
        float gridH = rows * slotSize + Mathf.Max(0, rows - 1) * gap;
        return 36f + gridH + 14f + 132f + 14f;
    }

    private void DrawInventoryColumn(Rect col)
    {
        DrawBorderedPanel(col, _cardBg, _borderCol, 1.4f);

        GUI.Label(new Rect(col.x + 14f, col.y + 10f, col.width - 28f, 20f),
            $"KHO ĐỒ ({stats.Items.Count}/{stats.MaxSlots} Ô)", _sectionStyle);

        float pad = 14f;
        float gap = 9f;
        float detailH = 128f;
        float gridTop = col.y + 36f;
        float availW = col.width - pad * 2f;
        float availH = col.height - 36f - pad - detailH - 12f;

        // Responsive column count: 6 cols on wide/ultrawide, 4 on standard, 3 on narrow, 2 on tiny screens
        int cols = ComputeInventoryCols(availW);
        int totalSlots = Mathf.Max(1, stats.MaxSlots);
        int rows = Mathf.CeilToInt(totalSlots / (float)cols);

        float slotSize = Mathf.Floor(Mathf.Min((availW - gap * (cols - 1)) / cols, (availH - gap * Mathf.Max(0, rows - 1)) / rows));
        slotSize = Mathf.Clamp(slotSize, 52f, 92f);
        float gridW = cols * slotSize + (cols - 1) * gap;
        float gridH = rows * slotSize + (rows - 1) * gap;
        float gridX = col.x + (col.width - gridW) * 0.5f;
        float gridY = gridTop + Mathf.Max(0f, (availH - gridH) * 0.5f);

        for (int i = 0; i < totalSlots; i++)
        {
            int r = i / cols;
            int c = i % cols;
            Rect sr = new Rect(gridX + c * (slotSize + gap), gridY + r * (slotSize + gap), slotSize, slotSize);
            bool selected = (i == _selectedSlot);
            bool hasItem = i < stats.Items.Count;

            DrawBorderedPanel(sr, selected ? _slotSelBg : _slotBg, selected ? _goldBorder : _borderCol, selected ? 2f : 1f);

            if (hasItem)
            {
                PlayerInventoryStatus25D.InventoryItem item = stats.Items[i];
                if (item.icon != null)
                {
                    float ipad = slotSize * 0.14f;
                    GUI.DrawTexture(new Rect(sr.x + ipad, sr.y + ipad, sr.width - ipad * 2f, sr.height - ipad * 2f), item.icon, ScaleMode.ScaleToFit, true);
                }
                else
                {
                    GUI.Label(new Rect(sr.x + 4f, sr.y + (sr.height - 26f) * 0.5f, sr.width - 8f, 26f),
                        item.id == "room_key" ? "KEY" : item.displayName, _keyFallbackStyle);
                }

                bool isEquipped = stats.IsItemEquipped(item);
                if (isEquipped)
                {
                    Rect eb = new Rect(sr.x + 4f, sr.y + 4f, 18f, 16f);
                    GUI.DrawTexture(eb, _badgeBg);
                    GUI.Label(eb, "E", _equippedBadgeStyle);
                }
                if (!string.IsNullOrEmpty(stats.QuickUseItemId) && item.id == stats.QuickUseItemId)
                {
                    Rect zb = new Rect(sr.xMax - 22f, sr.y + 4f, 18f, 16f);
                    DrawBorderedPanel(zb, _badgeBg, _cyanBorder, 1f);
                    GUI.Label(zb, "Z", _quickBadgeStyle);
                }
                if (item.quantity > 1)
                {
                    Rect qb = new Rect(sr.xMax - 28f, sr.yMax - 20f, 24f, 16f);
                    GUI.DrawTexture(qb, _badgeBg);
                    GUI.Label(qb, $"x{item.quantity}", _qtyStyle);
                }
            }

            if (GUI.Button(sr, GUIContent.none, GUIStyle.none))
            {
                _selectedSlot = i;
            }
        }

        // Selected item detail card docked cleanly below the grid
        Rect detail = new Rect(col.x + pad, col.yMax - pad - detailH, col.width - pad * 2f, detailH);
        DrawBorderedPanel(detail, _slotBg, _borderCol, 1.2f);

        if (_selectedSlot >= 0 && _selectedSlot < stats.Items.Count)
        {
            PlayerInventoryStatus25D.InventoryItem item = stats.Items[_selectedSlot];
            float iconSize = 76f;
            Rect iconRect = new Rect(detail.x + 14f, detail.y + (detail.height - iconSize) * 0.5f, iconSize, iconSize);
            DrawBorderedPanel(iconRect, _panelBg, _goldBorder, 1.2f);
            if (item.icon != null)
            {
                GUI.DrawTexture(new Rect(iconRect.x + 7f, iconRect.y + 7f, iconSize - 14f, iconSize - 14f), item.icon, ScaleMode.ScaleToFit, true);
            }
            else
            {
                GUI.Label(iconRect, item.id == "room_key" ? "KEY" : item.displayName, _keyFallbackStyle);
            }

            bool hasAction = item.category != PlayerInventoryStatus25D.ItemCategory.KeyItem;
            float btnW = 114f;
            float tx = iconRect.xMax + 14f;
            float tw = detail.xMax - tx - (hasAction ? (btnW + 24f) : 14f);

            GUI.Label(new Rect(tx, detail.y + 12f, tw, 24f),
                item.quantity > 1 ? $"{item.displayName} (×{item.quantity})" : item.displayName, _itemTitleStyle);

            string catStats = EquipmentCatalog25D.FormatStatSummary(
                item.attackBonus, item.defenseBonus, item.maxHpBonus, item.maxMpBonus,
                item.blockChanceBonus, item.critChanceBonus, item.moveSpeedBonus);
            string catLabel = item.category == PlayerInventoryStatus25D.ItemCategory.Consumable
                ? "Vật phẩm tiêu hao"
                : (item.category == PlayerInventoryStatus25D.ItemCategory.KeyItem
                    ? "Vật phẩm quan trọng"
                    : (string.IsNullOrEmpty(catStats)
                        ? EquipmentCatalog25D.GetCategoryLabel(item.category)
                        : $"{EquipmentCatalog25D.GetCategoryLabel(item.category)}  •  {catStats}"));
            GUI.Label(new Rect(tx, detail.y + 37f, tw, 18f), catLabel, _mutedStyle);
            GUI.Label(new Rect(tx, detail.y + 58f, tw, detail.height - 68f), item.description, _textStyle);

            if (hasAction)
            {
                bool isConsumable = item.category == PlayerInventoryStatus25D.ItemCategory.Consumable;
                bool isEquipped = stats.IsItemEquipped(item);
                string btnLabel = isConsumable
                    ? "Sử dụng"
                    : (isEquipped ? "Tháo ra" : "Trang bị");

                if (isConsumable)
                {
                    bool isQuick = stats.QuickUseItemId == item.id;
                    Rect useR = new Rect(detail.xMax - btnW - 14f, detail.y + (detail.height - 76f) * 0.5f, btnW, 34f);
                    Rect qR = new Rect(detail.xMax - btnW - 14f, useR.yMax + 8f, btnW, 34f);
                    if (GUI.Button(useR, btnLabel, _btnGoldStyle))
                    {
                        string msg = stats.UseOrEquipItem(_selectedSlot);
                        if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                        if (_selectedSlot >= stats.Items.Count) _selectedSlot = Mathf.Max(0, stats.Items.Count - 1);
                    }
                    if (GUI.Button(qR, isQuick ? "Bỏ gán [Z]" : "Gán nhanh [Z]", _btnStyle))
                    {
                        if (isQuick)
                        {
                            stats.SetQuickUseItem("");
                            ShowToast("Đã bỏ gán ô dùng nhanh [Z].");
                        }
                        else if (stats.SetQuickUseItem(item.id))
                        {
                            ShowToast($"Đã gán nhanh [Z]: {item.displayName}");
                        }
                    }
                }
                else
                {
                    Rect actR = new Rect(detail.xMax - btnW - 14f, detail.y + (detail.height - 36f) * 0.5f, btnW, 36f);
                    if (GUI.Button(actR, btnLabel, isEquipped ? _btnStyle : _btnGoldStyle))
                    {
                        string msg = stats.UseOrEquipItem(_selectedSlot);
                        if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                        if (_selectedSlot >= stats.Items.Count) _selectedSlot = Mathf.Max(0, stats.Items.Count - 1);
                    }
                }
            }
        }
        else
        {
            GUI.Label(new Rect(detail.x + 16f, detail.y + (detail.height - 24f) * 0.5f, detail.width - 32f, 24f),
                "Chọn một ô có vật phẩm để xem chi tiết.", _mutedStyle);
        }
    }

    private void DrawCharacterPortrait(Rect area)
    {
        if (animator != null)
        {
            string activeId = animator.CurrentOutfitId;
            OutfitDefinition25D def = animator.ActiveOutfitDef;

            // 1. Custom portrait texture assigned on the active outfit/armor definition
            if (def != null && def.portrait != null)
            {
                GUI.DrawTexture(area, def.portrait, ScaleMode.ScaleToFit, true);
                return;
            }

            // 2. Built-in high-detail bust portraits matched by active outfit ID (handles armor overrides too!)
            if (activeId == "brown_jacket" && portraitBrown != null)
            {
                GUI.DrawTexture(area, portraitBrown, ScaleMode.ScaleToFit, true);
                return;
            }
            if (activeId == "black_tactical" && portraitBlack != null)
            {
                GUI.DrawTexture(area, portraitBlack, ScaleMode.ScaleToFit, true);
                return;
            }

            // 3. Automatic zoomed bust crop (upper 58%) from the active outfit/armor's real sprite (CodeHoodie & future outfits!)
            Sprite sp = animator.GetOutfitPreviewSprite(activeId, PlayerSpriteAnimator25D.FacingDirection.SE, 0);
            if (sp != null && sp.texture != null)
            {
                Texture2D tex = sp.texture;
                Rect tr = sp.textureRect;
                if (tex.width > 0 && tex.height > 0 && tr.width > 0f && tr.height > 0f)
                {
                    float bustH = tr.height * 0.58f;
                    float bustY = tr.y + (tr.height - bustH);
                    Rect uv = new Rect(tr.x / tex.width, bustY / tex.height, tr.width / tex.width, bustH / tex.height);
                    float aspect = tr.width / Mathf.Max(1f, bustH);
                    float dw = area.width;
                    float dh = dw / Mathf.Max(0.01f, aspect);
                    if (dh > area.height)
                    {
                        dh = area.height;
                        dw = dh * aspect;
                    }
                    Rect dst = new Rect(area.x + (area.width - dw) * 0.5f, area.y + area.height - dh, dw, dh);
                    GUI.DrawTextureWithTexCoords(dst, tex, uv, true);
                    return;
                }
            }
        }
        if (portraitBlack != null)
        {
            GUI.DrawTexture(area, portraitBlack, ScaleMode.ScaleToFit, true);
        }
    }

    private void DrawMiniBar(Rect rect, int value, int max, Texture2D fill, string label)
    {
        GUI.DrawTexture(rect, _barTrack);
        float pct = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
        if (pct > 0f)
        {
            GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * pct, rect.height - 2f), fill);
        }
        GUI.Label(rect, label, _barLabelStyle);
    }

    private void DrawBorderedPanel(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
