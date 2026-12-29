using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Opens a responsive dark-slate & warm-gold Wardrobe Modal when interacting with
/// the bedroom wardrobe:
/// - Left column: live full-body showcase of the currently previewed / worn character,
///   with 4-direction spin buttons (SW/SE/NE/NW) and Idle / Walk animation toggle.
/// - Right column: scrollable card grid of all available wardrobe outfits, each with
///   its own crisp full-body sprite preview image, description, equipped badge, and
///   one-click "Mặc ngay" button.
/// Automatically supports built-in outfits AND future outfits registered in EquipmentDatabase25D.
/// </summary>
[DisallowMultipleComponent]
public class WardrobeInteract25D : MonoBehaviour
{
    [SerializeField] private ApartmentWalkBounds25D houseBounds;
    [SerializeField] private MainHouseMap25D houseTileMap;
    [SerializeField] private FantasiaHouseMap25D fantasiaHouseTileMap;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private Vector2 wardrobePointPx = new Vector2(655f, 290f);
    [SerializeField, Min(0.2f)] private float interactRadius = 1.15f;
    [SerializeField] private string promptLabel = "Mở tủ quần áo";

    private bool _inRange;
    private bool _isOpen;
    private string _previewOutfitId = "";
    private PlayerSpriteAnimator25D.FacingDirection _previewFacing = PlayerSpriteAnimator25D.FacingDirection.SE;
    private bool _animatePreview;
    private float _previewAnimTimer;
    private int _previewFrame;
    private Vector2 _scroll;
    private bool _isDraggingScroll;
    private bool _dragMoved;
    private float _dragStartY;
    private float _dragStartScrollY;
    private float _lastDragY;
    private float _lastDragTime;
    private float _scrollVelocityY;

    private string _toastText;
    private float _toastTimer;

    // Reusable UI textures (matching GameHUD25D dark-slate & warm-gold RPG theme)
    private Texture2D _backdropTex;
    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _cardBg;
    private Texture2D _cardHoverBg;
    private Texture2D _cardSelectedBg;
    private Texture2D _cardEquippedBg;
    private Texture2D _showcaseBg;
    private Texture2D _borderSlate;
    private Texture2D _borderGold;
    private Texture2D _borderGreen;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _btnGoldBg;
    private Texture2D _btnGoldHoverBg;
    private Texture2D _btnGreenBg;
    private Texture2D _badgeBgDark;
    private Texture2D _pedestalTex;
    private Texture2D _pillBg;

    // Cached styles
    private GUIStyle _titleStyle;
    private GUIStyle _subtitleStyle;
    private GUIStyle _sectionStyle;
    private GUIStyle _cardTitleStyle;
    private GUIStyle _descStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _warnStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnGoldStyle;
    private GUIStyle _btnEquippedStyle;
    private GUIStyle _btnDirStyle;
    private GUIStyle _btnDirActiveStyle;
    private GUIStyle _badgeEquippedStyle;
    private GUIStyle _badgePreviewStyle;
    private GUIStyle _toastStyle;

    private static readonly PlayerSpriteAnimator25D.FacingDirection[] SpinOrder =
    {
        PlayerSpriteAnimator25D.FacingDirection.SW,
        PlayerSpriteAnimator25D.FacingDirection.SE,
        PlayerSpriteAnimator25D.FacingDirection.NE,
        PlayerSpriteAnimator25D.FacingDirection.NW
    };

    private static readonly string[] SpinLabels = { "Trước T", "Trước P", "Sau P", "Sau T" };

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        CreateTextures();
    }

    private void Start()
    {
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (inventory == null && playerTransform != null)
            inventory = playerTransform.GetComponent<PlayerInventoryStatus25D>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
    }

    private void OnDisable()
    {
        if (_isOpen) CloseModal();
    }

    private void OnDestroy()
    {
        if (_isOpen && hud != null) hud.SetExternalPanelOpen(false);
        DestroyTex(_backdropTex);
        DestroyTex(_panelBg);
        DestroyTex(_headerBg);
        DestroyTex(_cardBg);
        DestroyTex(_cardHoverBg);
        DestroyTex(_cardSelectedBg);
        DestroyTex(_cardEquippedBg);
        DestroyTex(_showcaseBg);
        DestroyTex(_borderSlate);
        DestroyTex(_borderGold);
        DestroyTex(_borderGreen);
        DestroyTex(_btnBg);
        DestroyTex(_btnHoverBg);
        DestroyTex(_btnGoldBg);
        DestroyTex(_btnGoldHoverBg);
        DestroyTex(_btnGreenBg);
        DestroyTex(_badgeBgDark);
        DestroyTex(_pedestalTex);
        DestroyTex(_pillBg);
    }

    private void CreateTextures()
    {
        _backdropTex = MakeTex(new Color(0.02f, 0.03f, 0.05f, 0.62f));
        _panelBg = MakeTex(new Color(0.09f, 0.11f, 0.15f, 0.97f));
        _headerBg = MakeTex(new Color(0.12f, 0.15f, 0.21f, 1f));
        _cardBg = MakeTex(new Color(0.14f, 0.16f, 0.22f, 0.98f));
        _cardHoverBg = MakeTex(new Color(0.18f, 0.21f, 0.28f, 0.99f));
        _cardSelectedBg = MakeTex(new Color(0.19f, 0.22f, 0.30f, 1f));
        _cardEquippedBg = MakeTex(new Color(0.13f, 0.20f, 0.18f, 1f));
        _showcaseBg = MakeTex(new Color(0.11f, 0.14f, 0.20f, 1f));
        _borderSlate = MakeTex(new Color(0.30f, 0.35f, 0.44f, 1f));
        _borderGold = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _borderGreen = MakeTex(new Color(0.36f, 0.80f, 0.56f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.28f, 0.38f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.37f, 0.49f, 1f));
        _btnGoldBg = MakeTex(new Color(0.84f, 0.64f, 0.22f, 1f));
        _btnGoldHoverBg = MakeTex(new Color(0.95f, 0.76f, 0.32f, 1f));
        _btnGreenBg = MakeTex(new Color(0.18f, 0.36f, 0.27f, 1f));
        _badgeBgDark = MakeTex(new Color(0.06f, 0.08f, 0.11f, 0.88f));
        _pedestalTex = MakePedestalTex(192, 56, new Color(0.94f, 0.76f, 0.36f, 0.36f));
        _pillBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.90f));
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.98f, 0.84f, 0.46f, 1f) }
        };
        _subtitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.72f, 0.77f, 0.86f, 1f) }
        };
        _sectionStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.94f, 0.80f, 0.44f, 1f) }
        };
        _cardTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            normal = { textColor = new Color(0.96f, 0.97f, 0.99f, 1f) }
        };
        _descStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = new Color(0.76f, 0.80f, 0.88f, 1f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.64f, 0.69f, 0.78f, 1f) }
        };
        _warnStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1.0f, 0.78f, 0.36f, 1f) }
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
        _btnGoldStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.08f, 0.09f, 0.12f, 1f), background = _btnGoldBg },
            hover = { textColor = new Color(0.05f, 0.06f, 0.08f, 1f), background = _btnGoldHoverBg },
            active = { textColor = Color.black, background = _btnGoldHoverBg }
        };
        _btnEquippedStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.62f, 0.96f, 0.76f, 1f), background = _btnGreenBg }
        };
        _btnDirStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.84f, 0.88f, 0.95f, 1f), background = _btnBg },
            hover = { textColor = Color.white, background = _btnHoverBg },
            active = { textColor = Color.white, background = _btnHoverBg }
        };
        _btnDirActiveStyle = new GUIStyle(_btnDirStyle)
        {
            normal = { textColor = new Color(0.08f, 0.09f, 0.12f, 1f), background = _btnGoldBg },
            hover = { textColor = Color.black, background = _btnGoldHoverBg },
            active = { textColor = Color.black, background = _btnGoldHoverBg }
        };
        _badgeEquippedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.52f, 0.96f, 0.72f, 1f) }
        };
        _badgePreviewStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1.0f, 0.86f, 0.44f, 1f) }
        };
        _toastStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.92f, 0.60f, 1f), background = _pillBg },
            padding = new RectOffset(14, 14, 8, 8)
        };
    }

    private void Update()
    {
        if (_toastTimer > 0f)
        {
            _toastTimer -= Time.unscaledDeltaTime;
        }

        if (_isOpen)
        {
            if (_animatePreview)
            {
                _previewAnimTimer += Time.unscaledDeltaTime * 8f;
                if (_previewAnimTimer >= 1f)
                {
                    int step = Mathf.FloorToInt(_previewAnimTimer);
                    _previewAnimTimer -= step;
                    _previewFrame = (_previewFrame + step) % 8;
                }
            }
            else
            {
                _previewFrame = 0;
                _previewAnimTimer = 0f;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                CloseModal();
            }
            return;
        }

        if ((houseTileMap == null && fantasiaHouseTileMap == null && houseBounds == null) ||
            playerTransform == null || playerAnimator == null || !gameObject.activeInHierarchy)
        {
            _inRange = false;
            return;
        }

        Vector3 targetLocal = fantasiaHouseTileMap != null
            ? (Vector3)fantasiaHouseTileMap.WardrobeLocalPosition
            : (houseTileMap != null
                ? (Vector3)houseTileMap.WardrobeLocalPosition
                : houseBounds.PixelToLocal(wardrobePointPx.x, wardrobePointPx.y));
        Vector2 playerLocal = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        float effectiveRadius = (houseTileMap != null || fantasiaHouseTileMap != null)
            ? Mathf.Max(interactRadius, 1.25f)
            : interactRadius;
        _inRange = Vector2.Distance(playerLocal, new Vector2(targetLocal.x, targetLocal.y)) <= effectiveRadius;

        if (_inRange && (hud == null || !hud.IsAnyPanelOpen) && !GameTitleMenu25D.IsOverlayOpen)
        {
            string label = string.IsNullOrEmpty(promptLabel) ? "Mở tủ quần áo" : promptLabel;
            InteractionMenu25D.EnsureInstance(hud).Register(this, label, OpenModal);
        }
    }

    public void OpenModal()
    {
        if (playerAnimator == null) return;
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();

        _isOpen = true;
        _previewOutfitId = playerAnimator.WardrobeOutfitId;
        _previewFacing = PlayerSpriteAnimator25D.FacingDirection.SE;
        _animatePreview = false;
        _previewFrame = 0;
        _previewAnimTimer = 0f;
        _scroll = Vector2.zero;
        _isDraggingScroll = false;
        _dragMoved = false;
        _scrollVelocityY = 0f;

        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    public void CloseModal()
    {
        _isOpen = false;
        _isDraggingScroll = false;
        _dragMoved = false;
        _scrollVelocityY = 0f;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private void EquipOutfit(string outfitId)
    {
        if (playerAnimator == null || string.IsNullOrEmpty(outfitId)) return;
        playerAnimator.SetOutfitById(outfitId);
        _previewOutfitId = outfitId;
        string displayName = playerAnimator.GetOutfitDisplayName(outfitId);
        if (playerAnimator.HasArmorOutfitOverride)
        {
            string armorName = playerAnimator.GetOutfitDisplayName(playerAnimator.ArmorOutfitOverrideId);
            ShowToast($"Đã lưu trang phục tủ đồ: {displayName} (đang hiển thị giáp {armorName})");
        }
        else
        {
            ShowToast($"Đã đổi trang phục: {displayName}");
        }
    }

    private void ShowToast(string message)
    {
        if (hud != null)
        {
            hud.ShowToast(message, 2.4f);
        }
        else
        {
            _toastText = message;
            _toastTimer = 2.4f;
        }
    }

    private void OnGUI()
    {
        if (!_isOpen && (_toastTimer <= 0f || string.IsNullOrEmpty(_toastText)))
        {
            return;
        }

        InitStyles();
        int prevDepth = GUI.depth;
        if (_isOpen) GUI.depth = -320;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        if (_isOpen)
        {
            DrawModal(vw, vh);
        }

        if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
        {
            float w = Mathf.Min(420f, vw - 24f);
            float h = 38f;
            GUI.Box(new Rect((vw - w) * 0.5f, vh - 86f, w, h), _toastText, _toastStyle);
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void DrawModal(float vw, float vh)
    {
        if (playerAnimator == null)
        {
            CloseModal();
            return;
        }

        // Dim backdrop
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _backdropTex);

        List<string> outfitIds = playerAnimator.GetWardrobeOutfitIds();
        if (string.IsNullOrEmpty(_previewOutfitId) || !outfitIds.Contains(_previewOutfitId))
        {
            _previewOutfitId = outfitIds.Contains(playerAnimator.WardrobeOutfitId)
                ? playerAnimator.WardrobeOutfitId
                : (outfitIds.Count > 0 ? outfitIds[0] : "");
        }

        string wornWardrobeId = playerAnimator.WardrobeOutfitId;
        bool hasArmorOverride = playerAnimator.HasArmorOutfitOverride;
        string charName = inventory != null && !string.IsNullOrEmpty(inventory.CharacterName)
            ? inventory.CharacterName
            : "Nhân vật chính";

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 1160f, 640f, safe.width < 680f ? 8f : 18f);

        DrawBorderedPanel(panel, _panelBg, _borderGold, 2f);

        // Header bar
        float headerH = 60f;
        Rect header = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, headerH);
        GUI.DrawTexture(header, _headerBg);
        GUI.DrawTexture(new Rect(header.x, header.yMax - 1f, header.width, 1f), _borderSlate);

        GUI.Label(new Rect(panel.x + 22f, panel.y + 8f, panel.width - 144f, 28f), "TỦ QUẦN ÁO", _titleStyle);
        string subText = $"Đang mặc: {playerAnimator.GetOutfitDisplayName(wornWardrobeId)}  •  {outfitIds.Count} bộ trang phục";
        GUI.Label(new Rect(panel.x + 22f, panel.y + 34f, panel.width - 144f, 20f), subText, _subtitleStyle);

        if (GUI.Button(new Rect(panel.xMax - 116f, panel.y + 16f, 96f, 30f), "Đóng (ESC)", _btnStyle))
        {
            CloseModal();
            return;
        }

        // Responsive body layout: 2 columns side-by-side on wide/standard screens, stacked vertically on narrow screens
        float bodyPad = 18f;
        float footerH = panel.width < 560f ? 88f : 62f;
        float bodyY = panel.y + headerH + 14f;
        float bodyH = panel.height - headerH - footerH - 26f;

        if (panel.width >= 660f)
        {
            float leftW = Mathf.Clamp(panel.width * 0.30f, 244f, 320f);
            Rect leftBox = new Rect(panel.x + bodyPad, bodyY, leftW, bodyH);
            Rect rightBox = new Rect(leftBox.xMax + 18f, bodyY, panel.xMax - bodyPad - (leftBox.xMax + 18f), bodyH);
            DrawCharacterShowcase(leftBox, charName, _previewOutfitId, wornWardrobeId, hasArmorOverride);
            DrawOutfitGrid(rightBox, outfitIds, wornWardrobeId);
        }
        else
        {
            float availW = panel.width - bodyPad * 2f;
            float showcaseH = Mathf.Clamp(bodyH * 0.44f, 220f, 290f);
            Rect topBox = new Rect(panel.x + bodyPad, bodyY, availW, showcaseH);
            Rect bottomBox = new Rect(panel.x + bodyPad, topBox.yMax + 12f, availW, Mathf.Max(140f, bodyH - showcaseH - 12f));
            DrawCharacterShowcase(topBox, charName, _previewOutfitId, wornWardrobeId, hasArmorOverride);
            DrawOutfitGrid(bottomBox, outfitIds, wornWardrobeId);
        }

        // Footer bar
        Rect footer = new Rect(panel.x + 2f, panel.yMax - footerH, panel.width - 4f, footerH - 2f);
        GUI.DrawTexture(footer, _headerBg);
        GUI.DrawTexture(new Rect(footer.x, footer.y, footer.width, 1f), _borderSlate);

        string previewName = playerAnimator.GetOutfitDisplayName(_previewOutfitId);
        OutfitDefinition25D previewDef = playerAnimator.GetOutfitDefinition(_previewOutfitId);
        string previewDesc = previewDef != null && !string.IsNullOrEmpty(previewDef.description)
            ? previewDef.description
            : "Chọn \"Mặc ngay\" để thay đổi ngoại hình nhân vật.";

        Rect closeFootRect, equipFootRect;
        if (footer.width < 560f)
        {
            float infoW = footer.width - 28f;
            GUI.Label(new Rect(footer.x + 14f, footer.y + 6f, infoW, 18f), $"Xem trước: {previewName}", _sectionStyle);
            GUI.Label(new Rect(footer.x + 14f, footer.y + 24f, infoW, 20f), previewDesc, _descStyle);
            closeFootRect = new Rect(footer.xMax - 104f, footer.yMax - 40f, 90f, 32f);
            equipFootRect = new Rect(footer.x + 14f, footer.yMax - 40f, Mathf.Max(110f, closeFootRect.x - footer.x - 24f), 32f);
        }
        else
        {
            float infoW = footer.width - 280f;
            GUI.Label(new Rect(footer.x + 20f, footer.y + 9f, infoW, 20f), $"Xem trước: {previewName}", _sectionStyle);
            GUI.Label(new Rect(footer.x + 20f, footer.y + 30f, infoW, 24f), previewDesc, _descStyle);
            closeFootRect = new Rect(footer.xMax - 114f, footer.y + 13f, 94f, 34f);
            equipFootRect = new Rect(closeFootRect.x - 144f, footer.y + 13f, 134f, 34f);
        }
        if (GUI.Button(closeFootRect, "Đóng", _btnStyle))
        {
            CloseModal();
            return;
        }
        bool previewIsEquipped = _previewOutfitId == wornWardrobeId;
        if (previewIsEquipped)
        {
            GUI.Box(equipFootRect, "✓ Đang mặc", _btnEquippedStyle);
        }
        else if (GUI.Button(equipFootRect, "Mặc bộ này", _btnGoldStyle))
        {
            EquipOutfit(_previewOutfitId);
        }

        // Click outside the modal to close
        Event ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && !panel.Contains(ev.mousePosition))
        {
            CloseModal();
            ev.Use();
        }
    }

    private void DrawCharacterShowcase(
        Rect box,
        string charName,
        string previewOutfitId,
        string wornWardrobeId,
        bool hasArmorOverride)
    {
        DrawBorderedPanel(box, _showcaseBg, _borderSlate, 1.5f);

        bool isPreviewingWorn = previewOutfitId == wornWardrobeId;
        string headerLabel = isPreviewingWorn ? "NHÂN VẬT HIỆN TẠI" : "XEM TRƯỚC TRANG PHỤC";
        GUI.Label(new Rect(box.x + 14f, box.y + 10f, box.width - 28f, 20f), headerLabel, _sectionStyle);
        GUI.Label(new Rect(box.x + 14f, box.y + 28f, box.width - 28f, 18f), charName, _subtitleStyle);

        if (box.height < 320f)
        {
            // Compact horizontal layout when stacked vertically on narrow screens
            float stageSize = Mathf.Max(120f, box.height - 64f);
            Rect stage = new Rect(box.x + 14f, box.y + 50f, Mathf.Min(stageSize, box.width * 0.48f), stageSize);
            DrawBorderedPanel(stage, _panelBg, isPreviewingWorn ? _borderGreen : _borderGold, 1.5f);

            float pedW = Mathf.Min(110f, stage.width - 20f);
            GUI.DrawTexture(new Rect(stage.x + (stage.width - pedW) * 0.5f, stage.yMax - 30f, pedW, 24f), _pedestalTex);

            Rect badgeR = new Rect(stage.x + 6f, stage.y + 6f, 80f, 18f);
            GUI.DrawTexture(badgeR, _badgeBgDark);
            GUI.Label(badgeR, isPreviewingWorn ? "● Đang mặc" : "✦ Xem trước", isPreviewingWorn ? _badgeEquippedStyle : _badgePreviewStyle);

            Rect spriteArea = new Rect(stage.x + 8f, stage.y + 18f, stage.width - 16f, stage.height - 28f);
            OutfitDefinition25D def = playerAnimator.GetOutfitDefinition(previewOutfitId);
            Sprite previewSprite = playerAnimator.GetOutfitPreviewSprite(previewOutfitId, _previewFacing, _previewFrame);
            DrawOutfitVisual(spriteArea, previewSprite, def);

            float cx = stage.xMax + 14f;
            float cw = box.xMax - cx - 14f;
            float cy = stage.y + 6f;

            string outfitName = playerAnimator.GetOutfitDisplayName(previewOutfitId);
            GUI.Label(new Rect(cx, cy, cw, 24f), outfitName, _cardTitleStyle);
            cy += 30f;

            float gap = 6f;
            float dirW = (cw - gap) * 0.5f;
            for (int i = 0; i < SpinOrder.Length; i++)
            {
                int r = i / 2;
                int c = i % 2;
                Rect dr = new Rect(cx + c * (dirW + gap), cy + r * 30f, dirW, 25f);
                bool active = _previewFacing == SpinOrder[i];
                if (GUI.Button(dr, SpinLabels[i], active ? _btnDirActiveStyle : _btnDirStyle))
                {
                    _previewFacing = SpinOrder[i];
                }
            }
            cy += 64f;

            Rect animRect = new Rect(cx, cy, cw, 26f);
            string animLabel = _animatePreview ? "■  Dừng đi bộ" : "▶  Dáng đi bộ";
            if (GUI.Button(animRect, animLabel, _animatePreview ? _btnDirActiveStyle : _btnDirStyle))
            {
                _animatePreview = !_animatePreview;
                _previewFrame = 0;
                _previewAnimTimer = 0f;
            }

            if (hasArmorOverride)
            {
                string armorName = playerAnimator.GetOutfitDisplayName(playerAnimator.ArmorOutfitOverrideId);
                GUI.Label(new Rect(cx, animRect.yMax + 6f, cw, 28f), $"⚠ Giáp: {armorName}", _warnStyle);
            }
        }
        else
        {
            // Large pedestal + full-body sprite preview
            float stageY = box.y + 52f;
            float bottomControlsH = hasArmorOverride ? 128f : 102f;
            float stageH = Mathf.Max(140f, box.height - 52f - bottomControlsH);
            Rect stage = new Rect(box.x + 14f, stageY, box.width - 28f, stageH);
            DrawBorderedPanel(stage, _panelBg, isPreviewingWorn ? _borderGreen : _borderGold, 1.5f);

            // Glowing pedestal ellipse at feet
            float pedW = Mathf.Min(164f, stage.width - 28f);
            float pedH = 38f;
            GUI.DrawTexture(new Rect(stage.x + (stage.width - pedW) * 0.5f, stage.yMax - pedH - 12f, pedW, pedH), _pedestalTex);

            // Corner status badge
            Rect badgeR = new Rect(stage.x + 8f, stage.y + 8f, 88f, 20f);
            GUI.DrawTexture(badgeR, _badgeBgDark);
            GUI.Label(badgeR, isPreviewingWorn ? "● Đang mặc" : "✦ Xem trước", isPreviewingWorn ? _badgeEquippedStyle : _badgePreviewStyle);

            // Render full-body character sprite fitted consistently by height
            Rect spriteArea = new Rect(stage.x + 12f, stage.y + 18f, stage.width - 24f, stage.height - 34f);
            OutfitDefinition25D def = playerAnimator.GetOutfitDefinition(previewOutfitId);
            Sprite previewSprite = playerAnimator.GetOutfitPreviewSprite(previewOutfitId, _previewFacing, _previewFrame);
            DrawOutfitVisual(spriteArea, previewSprite, def);

            // Direction switcher buttons (SW / SE / NE / NW)
            float ctrlY = stage.yMax + 10f;
            float gap = 5f;
            float dirW = (box.width - 28f - gap * 3f) / 4f;
            for (int i = 0; i < SpinOrder.Length; i++)
            {
                Rect dr = new Rect(box.x + 14f + i * (dirW + gap), ctrlY, dirW, 26f);
                bool active = _previewFacing == SpinOrder[i];
                if (GUI.Button(dr, SpinLabels[i], active ? _btnDirActiveStyle : _btnDirStyle))
                {
                    _previewFacing = SpinOrder[i];
                }
            }

            // Idle / Walk toggle
            Rect animRect = new Rect(box.x + 14f, ctrlY + 32f, box.width - 28f, 26f);
            string animLabel = _animatePreview ? "■  Dừng bước đi" : "▶  Xem dáng đi bộ";
            if (GUI.Button(animRect, animLabel, _animatePreview ? _btnDirActiveStyle : _btnDirStyle))
            {
                _animatePreview = !_animatePreview;
                _previewFrame = 0;
                _previewAnimTimer = 0f;
            }

            // Current outfit label
            string outfitName = playerAnimator.GetOutfitDisplayName(previewOutfitId);
            GUI.Label(new Rect(box.x + 12f, animRect.yMax + 6f, box.width - 24f, 20f), outfitName, _cardTitleStyle);

            if (hasArmorOverride)
            {
                string armorName = playerAnimator.GetOutfitDisplayName(playerAnimator.ArmorOutfitOverrideId);
                GUI.Label(new Rect(box.x + 10f, animRect.yMax + 26f, box.width - 20f, 30f),
                    $"⚠ Đang hiển thị giáp: {armorName}", _warnStyle);
            }
        }
    }

    private void DrawOutfitGrid(Rect area, List<string> outfitIds, string wornWardrobeId)
    {
        GUI.Label(new Rect(area.x + 2f, area.y, area.width, 22f), "DANH SÁCH TRANG PHỤC (nhấn vào thẻ để xem trước)", _sectionStyle);

        Rect scrollOuter = new Rect(area.x, area.y + 28f, area.width, area.height - 28f);
        int count = outfitIds.Count;
        int maxCols = scrollOuter.width >= 780f ? 4 : (scrollOuter.width >= 440f ? 3 : (scrollOuter.width >= 280f ? 2 : 1));
        int cols = Mathf.Clamp(maxCols, 1, Mathf.Max(1, count >= 3 ? count : maxCols));
        float gap = 12f;
        float cardH = cols >= 4 ? 256f : 264f;

        int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)cols));
        float contentH = rows * cardH + Mathf.Max(0, rows - 1) * gap + 4f;
        bool hasScrollbar = contentH > scrollOuter.height + 1f;
        float innerW = scrollOuter.width - (hasScrollbar ? 18f : 0f);
        float cardW = (innerW - gap * (cols - 1)) / cols;
        float maxScrollY = Mathf.Max(0f, contentH - scrollOuter.height);

        // Touch / mouse drag scrolling support (matches TeleportPillar25D)
        Event ev = Event.current;
        if (ev != null && hasScrollbar)
        {
            Rect dragArea = new Rect(scrollOuter.x, scrollOuter.y, innerW, scrollOuter.height);
            if (ev.type == EventType.MouseDown && ev.button == 0 && dragArea.Contains(ev.mousePosition))
            {
                _isDraggingScroll = true;
                _dragMoved = false;
                _dragStartY = ev.mousePosition.y;
                _dragStartScrollY = _scroll.y;
                _lastDragY = ev.mousePosition.y;
                _lastDragTime = Time.unscaledTime;
                _scrollVelocityY = 0f;
            }
            else if (ev.type == EventType.MouseDrag && _isDraggingScroll)
            {
                float dy = ev.mousePosition.y - _dragStartY;
                if (Mathf.Abs(dy) > 8f) _dragMoved = true;
                if (_dragMoved)
                {
                    float now = Time.unscaledTime;
                    float dt = Mathf.Max(0.001f, now - _lastDragTime);
                    _scrollVelocityY = Mathf.Lerp(_scrollVelocityY, -(ev.mousePosition.y - _lastDragY) / dt, 0.55f);
                    _lastDragY = ev.mousePosition.y;
                    _lastDragTime = now;
                    _scroll.y = Mathf.Clamp(_dragStartScrollY - dy, 0f, maxScrollY);
                    ev.Use();
                }
            }
            else if (ev.type == EventType.MouseUp && _isDraggingScroll)
            {
                bool wasDrag = _dragMoved;
                _isDraggingScroll = false;
                _dragMoved = false;
                if (wasDrag) ev.Use();
            }
            else if (ev.type == EventType.Repaint && !_isDraggingScroll && Mathf.Abs(_scrollVelocityY) > 4f)
            {
                _scroll.y = Mathf.Clamp(_scroll.y + _scrollVelocityY * Time.unscaledDeltaTime, 0f, maxScrollY);
                _scrollVelocityY *= Mathf.Exp(-7.5f * Time.unscaledDeltaTime);
                if (_scroll.y <= 0f || _scroll.y >= maxScrollY) _scrollVelocityY = 0f;
            }
        }

        Rect scrollInner = new Rect(0f, 0f, innerW, Mathf.Max(contentH, scrollOuter.height));
        _scroll = TouchScrollView25D.BeginScrollView(scrollOuter, _scroll, scrollInner);

        for (int i = 0; i < count; i++)
        {
            string id = outfitIds[i];
            int row = i / cols;
            int col = i % cols;
            Rect card = new Rect(col * (cardW + gap), row * (cardH + gap), cardW, cardH);

            bool isEquipped = id == wornWardrobeId;
            bool isSelected = id == _previewOutfitId;
            bool isHover = card.Contains(Event.current.mousePosition);

            Texture2D bg = isSelected ? _cardSelectedBg : (isEquipped ? _cardEquippedBg : (isHover ? _cardHoverBg : _cardBg));
            Texture2D border = isSelected ? _borderGold : (isEquipped ? _borderGreen : _borderSlate);
            DrawBorderedPanel(card, bg, border, isSelected ? 2.2f : 1.4f);

            // Preview image frame (every outfit card shows a full-body sprite preview!)
            Rect previewBox = new Rect(card.x + 10f, card.y + 10f, card.width - 20f, 166f);
            DrawBorderedPanel(previewBox, _panelBg, _borderSlate, 1f);

            float pedW = Mathf.Min(104f, previewBox.width - 24f);
            GUI.DrawTexture(new Rect(previewBox.x + (previewBox.width - pedW) * 0.5f, previewBox.yMax - 26f, pedW, 22f), _pedestalTex);

            OutfitDefinition25D def = playerAnimator.GetOutfitDefinition(id);
            Sprite cardSprite = playerAnimator.GetOutfitPreviewSprite(id, _previewFacing, isSelected ? _previewFrame : 0);
            DrawOutfitVisual(new Rect(previewBox.x + 6f, previewBox.y + 14f, previewBox.width - 12f, previewBox.height - 22f), cardSprite, def);

            // Status pill badge on preview image corner
            if (isEquipped || isSelected)
            {
                Rect br = new Rect(previewBox.x + 5f, previewBox.y + 5f, isEquipped ? 80f : 72f, 18f);
                GUI.DrawTexture(br, _badgeBgDark);
                GUI.Label(br, isEquipped ? "● Đang mặc" : "Xem trước", isEquipped ? _badgeEquippedStyle : _badgePreviewStyle);
            }

            // Card name
            string name = playerAnimator.GetOutfitDisplayName(id);
            GUI.Label(new Rect(card.x + 6f, previewBox.yMax + 8f, card.width - 12f, 36f), name, _cardTitleStyle);

            // Clickable card body to select for preview (above the button)
            Rect cardSelectHit = new Rect(card.x, card.y, card.width, card.height - 44f);
            if (!_dragMoved && GUI.Button(cardSelectHit, GUIContent.none, GUIStyle.none))
            {
                _previewOutfitId = id;
            }

            // Action button ("Mặc ngay" or "✓ Đang mặc")
            Rect btnR = new Rect(card.x + 12f, card.yMax - 38f, card.width - 24f, 28f);
            if (isEquipped)
            {
                GUI.Box(btnR, "✓ Đang mặc", _btnEquippedStyle);
            }
            else if (!_dragMoved && GUI.Button(btnR, "Mặc ngay", isSelected ? _btnGoldStyle : _btnStyle))
            {
                EquipOutfit(id);
            }
        }

        GUI.EndScrollView();
    }

    /// <summary>
    /// Draws an outfit's sprite fitted uniformly by HEIGHT inside <paramref name="area"/>
    /// (with transparent horizontal padding clipped cleanly via GUI.BeginGroup), so all
    /// character sheets — e.g. 250x214 Black vs 168x189 Brown/Hoodie — render at identical scale!
    /// Falls back to portrait/icon Texture2D if walk frames are unavailable.
    /// </summary>
    private static void DrawOutfitVisual(Rect area, Sprite sprite, OutfitDefinition25D def)
    {
        if (sprite != null && sprite.texture != null)
        {
            Texture2D tex = sprite.texture;
            Rect tr = sprite.textureRect;
            if (tex.width > 0 && tex.height > 0 && tr.width > 0f && tr.height > 0f)
            {
                Rect uv = new Rect(
                    tr.x / tex.width,
                    tr.y / tex.height,
                    tr.width / tex.width,
                    tr.height / tex.height);

                float aspect = tr.width / tr.height;
                float drawH = area.height;
                float drawW = drawH * aspect;
                if (aspect > 1.45f && drawW > area.width)
                {
                    drawW = area.width;
                    drawH = drawW / aspect;
                }

                GUI.BeginGroup(area);
                Rect dst = new Rect((area.width - drawW) * 0.5f, area.height - drawH, drawW, drawH);
                GUI.DrawTextureWithTexCoords(dst, tex, uv, true);
                GUI.EndGroup();
                return;
            }
        }

        Texture2D fallback = def != null ? (def.portrait != null ? def.portrait : def.icon) : null;
        if (fallback != null)
        {
            GUI.DrawTexture(area, fallback, ScaleMode.ScaleToFit, true);
        }
    }

    private static void DrawBorderedPanel(Rect rect, Texture2D bg, Texture2D border, float thickness)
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

    private static Texture2D MakePedestalTex(int w, int h, Color col)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float rx = w * 0.48f;
        float ry = h * 0.44f;
        float cx = w * 0.5f;
        float cy = h * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else
                {
                    float fill = Mathf.Clamp01(1f - d * d) * 0.55f;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.14f) * 0.90f;
                    float a = Mathf.Clamp01(Mathf.Max(fill, ring)) * col.a * 1.4f;
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
