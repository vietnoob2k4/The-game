using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Responsive dark-slate & warm-gold RPG HUD (scales cleanly across any resolution/aspect):
/// - Top-left compact status card (live portrait matching equipped outfit + HP/Stamina/Hunger)
/// - [I] / [Tab]: Inventory panel (12-slot grid + item details + Equip/Use)
/// - [C]: Status panel (full stats, outfit, weapon, current zone)
/// </summary>
[DisallowMultipleComponent]
public class GameHUD25D : MonoBehaviour
{
    [SerializeField] private PlayerInventoryStatus25D stats;
    [SerializeField] private PlayerSpriteAnimator25D animator;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private Texture2D portraitBlack;
    [SerializeField] private Texture2D portraitBrown;

    private bool _showInventory;
    private bool _showStatus;
    private bool _externalPanelOpen;
    private int _selectedSlot = 0;
    private string _toastMsg;
    private float _toastTimer;

    private Texture2D _panelBg;
    private Texture2D _slotBg;
    private Texture2D _slotSelBg;
    private Texture2D _borderCol;
    private Texture2D _barTrack;
    private Texture2D _hpFill;
    private Texture2D _stamFill;
    private Texture2D _hungerFill;
    private Texture2D _expFill;
    private Texture2D _btnBg;
    private Texture2D _goldBorder;

    private GUIStyle _titleStyle;
    private GUIStyle _textStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _barLabelStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _toastStyle;

    public bool IsAnyPanelOpen => _showInventory || _showStatus || _externalPanelOpen;
    public bool IsHiddenForTitle { get; set; }
    public bool ShowHotkeysHint { get; set; } = true;
    public System.Action OnMenuButtonPressed;

    public void ToggleInventory()
    {
        if (_externalPanelOpen || IsHiddenForTitle) return;
        _showInventory = !_showInventory;
        if (_showInventory) _showStatus = false;
    }

    public void ToggleStatus()
    {
        if (_externalPanelOpen || IsHiddenForTitle) return;
        _showStatus = !_showStatus;
        if (_showStatus) _showInventory = false;
    }

    public void SetExternalPanelOpen(bool open)
    {
        _externalPanelOpen = open;
        if (open)
        {
            _showInventory = false;
            _showStatus = false;
        }
    }

    private void Awake()
    {
        _panelBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.94f));
        _slotBg = MakeTex(new Color(0.16f, 0.18f, 0.23f, 0.96f));
        _slotSelBg = MakeTex(new Color(0.24f, 0.27f, 0.34f, 0.98f));
        _borderCol = MakeTex(new Color(0.30f, 0.34f, 0.42f, 1f));
        _goldBorder = MakeTex(new Color(0.90f, 0.72f, 0.34f, 1f));
        _barTrack = MakeTex(new Color(0.06f, 0.07f, 0.09f, 1f));
        _hpFill = MakeTex(new Color(0.88f, 0.29f, 0.29f, 1f));
        _stamFill = MakeTex(new Color(0.28f, 0.72f, 0.42f, 1f));
        _hungerFill = MakeTex(new Color(0.91f, 0.66f, 0.22f, 1f));
        _expFill = MakeTex(new Color(0.36f, 0.64f, 0.96f, 1f));
        _btnBg = MakeTex(new Color(0.26f, 0.34f, 0.46f, 1f));
    }

    private void OnDestroy()
    {
        Destroy(_panelBg);
        Destroy(_slotBg);
        Destroy(_slotSelBg);
        Destroy(_borderCol);
        Destroy(_goldBorder);
        Destroy(_barTrack);
        Destroy(_hpFill);
        Destroy(_stamFill);
        Destroy(_hungerFill);
        Destroy(_expFill);
        Destroy(_btnBg);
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

        Keyboard kb = Keyboard.current;
        if (kb == null || _externalPanelOpen || IsHiddenForTitle || GameTitleMenu25D.IsOverlayOpen) return;

        if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
        {
            _showInventory = !_showInventory;
            if (_showInventory) _showStatus = false;
        }
        else if (kb.cKey.wasPressedThisFrame)
        {
            _showStatus = !_showStatus;
            if (_showStatus) _showInventory = false;
        }
        else if (kb.escapeKey.wasPressedThisFrame && IsAnyPanelOpen)
        {
            _showInventory = false;
            _showStatus = false;
        }
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.95f, 0.80f, 0.42f) }
        };
        _textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            wordWrap = true,
            normal = { textColor = new Color(0.92f, 0.94f, 0.97f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            normal = { textColor = new Color(0.66f, 0.70f, 0.78f) }
        };
        _barLabelStyle = new GUIStyle(_textStyle)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            alignment = TextAnchor.MiddleCenter
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _slotSelBg }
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

    private void OnGUI()
    {
        if (stats == null || IsHiddenForTitle) return;
        InitStyles();

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);

        DrawTopLeftHUD(vw);
        if (ShowHotkeysHint && !MobileControls25D.IsVisible)
        {
            DrawHotkeyLegend(vw, vh);
        }
        if (!_externalPanelOpen && !GameTitleMenu25D.IsOverlayOpen)
        {
            Rect menuBtn = new Rect(vw - 118f, 14f, 104f, 34f);
            DrawBorderedPanel(menuBtn, _panelBg, _goldBorder, 1.5f);
            if (GUI.Button(menuBtn, "≡  Menu", _btnStyle))
            {
                OnMenuButtonPressed?.Invoke();
            }
        }

        if (_showInventory)
        {
            DrawInventoryPanel(vw, vh);
        }
        else if (_showStatus)
        {
            DrawStatusPanel(vw, vh);
        }

        if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastMsg))
        {
            float tw = Mathf.Min(500f, vw - 32f);
            float th = 40f;
            Rect tr = new Rect((vw - tw) * 0.5f, 16f, tw, th);
            DrawBorderedPanel(tr, _panelBg, _goldBorder, 2f);
            GUI.Label(tr, _toastMsg, _toastStyle);
        }

        ResponsiveGUI25D.End(prevMatrix);
    }

    private void DrawTopLeftHUD(float vw)
    {
        float cardW = Mathf.Clamp(vw * 0.25f, 268f, 344f);
        float cardH = 130f;
        Rect card = new Rect(14f, 14f, cardW, cardH);
        DrawBorderedPanel(card, _panelBg, _borderCol, 2f);

        // Portrait matching active outfit with prominent golden Level badge
        Rect pRect = new Rect(card.x + 8f, card.y + 8f, 84f, 84f);
        DrawBorderedPanel(pRect, _slotBg, _goldBorder, 1.5f);
        Texture2D portrait = GetCurrentPortrait();
        if (portrait != null)
        {
            GUI.DrawTexture(new Rect(pRect.x + 3f, pRect.y + 3f, pRect.width - 6f, pRect.height - 6f), portrait, ScaleMode.ScaleToFit);
        }

        // Golden Lv. badge pill pinned below the portrait frame
        Rect lvRect = new Rect(pRect.x, pRect.yMax + 4f, pRect.width, 22f);
        DrawBorderedPanel(lvRect, _panelBg, _goldBorder, 1.5f);
        GUIStyle lvStyle = new GUIStyle(_barLabelStyle)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.88f, 0.44f, 1f) }
        };
        GUI.Label(lvRect, $"Lv. {stats.Level}", lvStyle);

        float bx = card.x + 100f;
        float bw = card.width - 110f;
        DrawMiniBar(new Rect(bx, card.y + 9f, bw, 16f), stats.Hp, stats.MaxHp, _hpFill, $"HP {stats.Hp}/{stats.MaxHp}");
        DrawMiniBar(new Rect(bx, card.y + 28f, bw, 16f), stats.Stamina, stats.MaxStamina, _stamFill, $"TL {stats.Stamina}/{stats.MaxStamina}");
        DrawMiniBar(new Rect(bx, card.y + 47f, bw, 16f), stats.Hunger, stats.MaxHunger, _hungerFill, $"Đói {stats.Hunger}/{stats.MaxHunger}");
        DrawMiniBar(new Rect(bx, card.y + 66f, bw, 16f), stats.Exp, stats.ExpToNext, _expFill, $"EXP {stats.Exp}/{stats.ExpToNext}");

        GUIStyle vndStyle = new GUIStyle(_mutedStyle)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            normal = { textColor = new Color(0.78f, 0.94f, 0.82f, 1f) }
        };
        GUIStyle goldStyle = new GUIStyle(_mutedStyle)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            normal = { textColor = new Color(1f, 0.84f, 0.36f, 1f) }
        };
        GUI.Label(new Rect(bx, card.y + 86f, bw, 19f), $"ATK {stats.TotalAttack}  •  {stats.Money:N0}đ", vndStyle);
        GUI.Label(new Rect(bx, card.y + 104f, bw, 19f), $"Fantasia: {stats.FantasiaGold:N0} G", goldStyle);
    }

    private void DrawHotkeyLegend(float vw, float vh)
    {
        bool compact = vw < 620f;
        float w = Mathf.Min(620f, vw - 28f);
        float h = compact ? 44f : 28f;
        Rect r = new Rect(14f, vh - h - 12f, w, h);
        DrawBorderedPanel(r, _panelBg, _borderCol, 1f);
        string text = compact
            ? "[WASD] Đi  [E] Tương tác  [M] Bản đồ  [I] Túi đồ\n[C] Trạng thái  [J] Đấm  [K] Chém"
            : "[WASD] Đi   [E] Tương tác   [M] Bản đồ   [I] Túi đồ   [C] Trạng thái   [J] Đấm   [K] Chém";
        GUI.Label(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, h - 8f), text, _mutedStyle);
    }

    private void DrawInventoryPanel(float vw, float vh)
    {
        float pw = Mathf.Min(600f, vw - 24f);
        float ph = Mathf.Min(360f, vh - 24f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBorderedPanel(panel, _panelBg, _goldBorder, 2f);

        GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, 260f, 26f), "TÚI ĐỒ  (INVENTORY)", _titleStyle);
        if (GUI.Button(new Rect(panel.xMax - 76f, panel.y + 12f, 60f, 24f), "Đóng", _btnStyle))
        {
            _showInventory = false;
        }

        // Responsive slot grid (left ~58% of panel width)
        const int cols = 4;
        const int rows = 3;
        float gridAreaW = pw * 0.56f;
        float gridAreaH = ph - 76f;
        float gap = 8f;
        float slotSize = Mathf.Min((gridAreaW - gap * (cols - 1)) / cols, (gridAreaH - gap * (rows - 1)) / rows);
        float gridX = panel.x + 18f;
        float gridY = panel.y + 52f;

        for (int i = 0; i < stats.MaxSlots; i++)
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
                    float pad = slotSize * 0.14f;
                    GUI.DrawTexture(new Rect(sr.x + pad, sr.y + pad, sr.width - pad * 2f, sr.height - pad * 2f), item.icon, ScaleMode.ScaleToFit);
                }
                else
                {
                    GUI.Label(new Rect(sr.x + 6f, sr.y + slotSize * 0.34f, sr.width - 12f, 22f), item.id == "room_key" ? "KEY" : item.displayName, _mutedStyle);
                }

                if ((item.id == stats.EquippedWeaponId && !string.IsNullOrEmpty(stats.EquippedWeaponId)) ||
                    (item.id == stats.EquippedArmorId && !string.IsNullOrEmpty(stats.EquippedArmorId)))
                {
                    GUI.Label(new Rect(sr.x + 4f, sr.y + 2f, 20f, 18f), "E", _titleStyle);
                }
                if (item.quantity > 1)
                {
                    GUI.Label(new Rect(sr.xMax - 22f, sr.yMax - 20f, 20f, 18f), $"x{item.quantity}", _textStyle);
                }
            }

            if (GUI.Button(sr, GUIContent.none, GUIStyle.none))
            {
                _selectedSlot = i;
            }
        }

        // Right detail card fills remaining width cleanly
        float detailX = gridX + cols * slotSize + (cols - 1) * gap + 14f;
        float detailW = panel.xMax - detailX - 18f;
        Rect detail = new Rect(detailX, panel.y + 52f, detailW, ph - 72f);
        DrawBorderedPanel(detail, _slotBg, _borderCol, 1f);

        if (_selectedSlot >= 0 && _selectedSlot < stats.Items.Count)
        {
            PlayerInventoryStatus25D.InventoryItem item = stats.Items[_selectedSlot];
            Rect iconRect = new Rect(detail.x + (detail.width - 62f) * 0.5f, detail.y + 12f, 62f, 62f);
            DrawBorderedPanel(iconRect, _panelBg, _borderCol, 1f);
            if (item.icon != null)
            {
                GUI.DrawTexture(new Rect(iconRect.x + 6f, iconRect.y + 6f, 50f, 50f), item.icon, ScaleMode.ScaleToFit);
            }

            GUI.Label(new Rect(detail.x + 12f, detail.y + 84f, detail.width - 24f, 24f), item.displayName, _titleStyle);
            string catLabel = item.category == PlayerInventoryStatus25D.ItemCategory.Weapon
                ? $"Vũ khí • +{item.attackBonus} ATK"
                : (item.category == PlayerInventoryStatus25D.ItemCategory.Armor
                    ? (item.maxHpBonus > 0 ? $"Giáp • +{item.defenseBonus} DEF • +{item.maxHpBonus} HP" : $"Giáp • +{item.defenseBonus} DEF")
                    : (item.category == PlayerInventoryStatus25D.ItemCategory.Consumable ? "Vật phẩm tiêu hao" : "Vật phẩm quan trọng"));
            GUI.Label(new Rect(detail.x + 12f, detail.y + 108f, detail.width - 24f, 20f), catLabel, _mutedStyle);
            GUI.Label(new Rect(detail.x + 12f, detail.y + 132f, detail.width - 24f, Mathf.Max(48f, detail.height - 190f)), item.description, _textStyle);

            if (item.category != PlayerInventoryStatus25D.ItemCategory.KeyItem)
            {
                string btnLabel = item.category == PlayerInventoryStatus25D.ItemCategory.Weapon
                    ? (stats.EquippedWeaponId == item.id ? "Tháo vũ khí" : "Trang bị")
                    : (item.category == PlayerInventoryStatus25D.ItemCategory.Armor
                        ? (stats.EquippedArmorId == item.id ? "Tháo giáp" : "Mặc giáp")
                        : "Sử dụng");
                if (GUI.Button(new Rect(detail.x + 14f, detail.yMax - 44f, detail.width - 28f, 32f), btnLabel, _btnStyle))
                {
                    string msg = stats.UseOrEquipItem(_selectedSlot);
                    if (!string.IsNullOrEmpty(msg)) ShowToast(msg);
                    if (_selectedSlot >= stats.Items.Count) _selectedSlot = Mathf.Max(0, stats.Items.Count - 1);
                }
            }
        }
        else
        {
            GUI.Label(new Rect(detail.x + 16f, detail.y + detail.height * 0.4f, detail.width - 32f, 40f), "Ô trống", _mutedStyle);
        }
    }

    private void DrawStatusPanel(float vw, float vh)
    {
        float pw = Mathf.Min(450f, vw - 24f);
        float ph = Mathf.Min(360f, vh - 24f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBorderedPanel(panel, _panelBg, _goldBorder, 2f);

        GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, 260f, 26f), "TRẠNG THÁI  (STATUS)", _titleStyle);
        if (GUI.Button(new Rect(panel.xMax - 76f, panel.y + 12f, 60f, 24f), "Đóng", _btnStyle))
        {
            _showStatus = false;
        }

        Rect pRect = new Rect(panel.x + 20f, panel.y + 52f, 96f, 96f);
        DrawBorderedPanel(pRect, _slotBg, _goldBorder, 2f);
        Texture2D portrait = GetCurrentPortrait();
        if (portrait != null)
        {
            GUI.DrawTexture(new Rect(pRect.x + 4f, pRect.y + 4f, 88f, 88f), portrait, ScaleMode.ScaleToFit);
        }

        float infoX = panel.x + 132f;
        float infoW = panel.xMax - infoX - 18f;
        GUI.Label(new Rect(infoX, panel.y + 56f, infoW, 24f), $"{stats.CharacterName}  •  Lv.{stats.Level}", _titleStyle);
        string outfitName = animator == null ? "Đồ chiến thuật đen" : animator.ActiveOutfitDisplayName;
        string zoneLabel = zoneManager != null ? zoneManager.CurrentZoneLabel : "Trong nhà";
        GUI.Label(new Rect(infoX, panel.y + 84f, infoW, 20f), $"Trang phục: {outfitName}", _textStyle);
        GUI.Label(new Rect(infoX, panel.y + 106f, infoW, 20f), $"Vũ khí: {stats.EquippedWeaponName}", _textStyle);
        GUI.Label(new Rect(infoX, panel.y + 128f, infoW, 20f), $"Giáp: {stats.EquippedArmorName}", _mutedStyle);
        GUI.Label(new Rect(infoX, panel.y + 148f, infoW, 18f), $"Khu vực: {zoneLabel}", _mutedStyle);

        float bx = panel.x + 20f;
        float bw = panel.width - 40f;
        DrawMiniBar(new Rect(bx, panel.y + 168f, bw, 20f), stats.Hp, stats.MaxHp, _hpFill, $"Sinh lực (HP): {stats.Hp} / {stats.MaxHp}");
        DrawMiniBar(new Rect(bx, panel.y + 196f, bw, 20f), stats.Stamina, stats.MaxStamina, _stamFill, $"Thể lực: {stats.Stamina} / {stats.MaxStamina}");
        DrawMiniBar(new Rect(bx, panel.y + 224f, bw, 20f), stats.Hunger, stats.MaxHunger, _hungerFill, $"Độ no: {stats.Hunger} / {stats.MaxHunger}");
        DrawMiniBar(new Rect(bx, panel.y + 252f, bw, 20f), stats.Exp, stats.ExpToNext, _expFill, $"Kinh nghiệm (EXP): {stats.Exp} / {stats.ExpToNext}");

        Rect statBox = new Rect(bx, panel.y + 288f, bw, 46f);
        DrawBorderedPanel(statBox, _slotBg, _borderCol, 1f);
        float halfW = statBox.width * 0.5f;
        GUI.Label(new Rect(statBox.x + 14f, statBox.y + 13f, halfW - 18f, 22f), $"ATK: {stats.TotalAttack}", _titleStyle);
        GUI.Label(new Rect(statBox.x + halfW + 6f, statBox.y + 13f, halfW - 18f, 22f), $"DEF: {stats.TotalDefense}", _textStyle);
    }

    private Texture2D GetCurrentPortrait()
    {
        if (animator != null)
        {
            OutfitDefinition25D def = animator.ActiveOutfitDef;
            if (def != null && def.portrait != null) return def.portrait;
            if (animator.CurrentOutfit == PlayerSpriteAnimator25D.OutfitType.BrownJacket && portraitBrown != null)
                return portraitBrown;
        }
        return portraitBlack;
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
}
