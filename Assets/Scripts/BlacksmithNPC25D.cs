using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Animated village Blacksmith & Royal Armorer NPC hammering at the anvil in front of Village_Blacksmith.
/// Press [E] to open the 5-tab shop (Vũ khí | Áo giáp | Khiên | Mũ giáp | Trang sức) using Fantasia Gold (G).
/// </summary>
[DisallowMultipleComponent]
public class BlacksmithNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;

    [Header("Forging Animation (8 frames)")]
    [SerializeField] private Sprite[] forgeFrames;
    [SerializeField, Min(1f)] private float fps = 7f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.3f)] private float interactRadius = 1.25f;

    [Header("Dialogue")]
    [SerializeField] private string promptLabel = "[E] Thợ rèn & Giáp trụ";
    [SerializeField] private string[] dialogueLines =
    {
        "Thợ rèn: Keng! Keng! Ta rèn đủ vũ khí, áo giáp, khiên, mũ và trang sức cho lữ khách!",
        "Thợ rèn: Ta chỉ nhận Vàng Fantasia (G) — mang chiến lợi phẩm từ rừng & Hang Rồng về đây!",
        "Thợ rèn: Trang bị khiên còn hiển thị trên tay phụ và có tỷ lệ Đỡ đòn giảm 60% sát thương đấy!"
    };

    [Header("Legacy Weapon Icons (Optional)")]
    [SerializeField] private Texture2D ironSwordIcon;
    [SerializeField] private Texture2D steelLongswordIcon;
    [SerializeField] private Texture2D wolfKingGreatswordIcon;

    private static readonly PlayerInventoryStatus25D.ItemCategory[] ShopTabs =
    {
        PlayerInventoryStatus25D.ItemCategory.Weapon,
        PlayerInventoryStatus25D.ItemCategory.Armor,
        PlayerInventoryStatus25D.ItemCategory.Shield,
        PlayerInventoryStatus25D.ItemCategory.Helmet,
        PlayerInventoryStatus25D.ItemCategory.Accessory
    };

    private float _animTimer;
    private bool _inRange;
    private bool _shopOpen;
    private int _activeTab;
    private Vector2 _scroll;
    private int _lineIndex;

    private Texture2D _dimBg;
    private Texture2D _panelBg;
    private Texture2D _rowBg;
    private Texture2D _iconBg;
    private Texture2D _goldBorder;
    private Texture2D _tabActiveBg;
    private Texture2D _tabIdleBg;
    private Texture2D _borderCol;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _equipBg;
    private Texture2D _equipHoverBg;
    private Texture2D _equippedBg;
    private Texture2D _disabledBg;
    private Texture2D _rarityTexCommon;
    private Texture2D _rarityTexFine;
    private Texture2D _rarityTexRare;
    private Texture2D _rarityTexLegend;

    private GUIStyle _titleStyle;
    private GUIStyle _subHeaderStyle;
    private GUIStyle _statBadgeStyle;
    private GUIStyle _rarityStyle;
    private GUIStyle _textStyle;
    private GUIStyle _priceStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _equipBtnStyle;
    private GUIStyle _equippedBtnStyle;
    private GUIStyle _disabledBtnStyle;
    private GUIStyle _tabBtnStyle;
    private GUIStyle _tabActiveStyle;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();

        BackfillOwnedIcons();

        _dimBg = MakeTex(new Color(0.02f, 0.03f, 0.06f, 0.72f));
        _panelBg = MakeTex(new Color(0.08f, 0.10f, 0.15f, 0.98f));
        _rowBg = MakeTex(new Color(0.13f, 0.16f, 0.23f, 0.98f));
        _iconBg = MakeTex(new Color(0.06f, 0.07f, 0.11f, 1f));
        _goldBorder = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _tabActiveBg = MakeTex(new Color(0.28f, 0.22f, 0.10f, 1f));
        _tabIdleBg = MakeTex(new Color(0.12f, 0.15f, 0.21f, 1f));
        _borderCol = MakeTex(new Color(0.28f, 0.33f, 0.44f, 0.95f));
        _btnBg = MakeTex(new Color(0.20f, 0.50f, 0.34f, 1f));
        _btnHoverBg = MakeTex(new Color(0.26f, 0.62f, 0.42f, 1f));
        _equipBg = MakeTex(new Color(0.18f, 0.42f, 0.66f, 1f));
        _equipHoverBg = MakeTex(new Color(0.24f, 0.54f, 0.82f, 1f));
        _equippedBg = MakeTex(new Color(0.46f, 0.35f, 0.12f, 1f));
        _disabledBg = MakeTex(new Color(0.22f, 0.24f, 0.30f, 1f));
        _rarityTexCommon = MakeTex(EquipmentCatalog25D.GetRarityColor(EquipmentCatalog25D.Rarity.Common));
        _rarityTexFine = MakeTex(EquipmentCatalog25D.GetRarityColor(EquipmentCatalog25D.Rarity.Fine));
        _rarityTexRare = MakeTex(EquipmentCatalog25D.GetRarityColor(EquipmentCatalog25D.Rarity.Rare));
        _rarityTexLegend = MakeTex(EquipmentCatalog25D.GetRarityColor(EquipmentCatalog25D.Rarity.Legendary));
        UpdateDepthSort();
    }

    private void OnDestroy()
    {
        DestroyTex(_dimBg); DestroyTex(_panelBg); DestroyTex(_rowBg); DestroyTex(_iconBg);
        DestroyTex(_goldBorder); DestroyTex(_tabActiveBg); DestroyTex(_tabIdleBg); DestroyTex(_borderCol);
        DestroyTex(_btnBg); DestroyTex(_btnHoverBg); DestroyTex(_equipBg); DestroyTex(_equipHoverBg);
        DestroyTex(_equippedBg); DestroyTex(_disabledBg);
        DestroyTex(_rarityTexCommon); DestroyTex(_rarityTexFine); DestroyTex(_rarityTexRare); DestroyTex(_rarityTexLegend);
    }

    private Texture2D GetIcon(string itemId)
    {
        if (itemId == "iron_sword" && ironSwordIcon != null) return ironSwordIcon;
        if (itemId == "steel_longsword" && steelLongswordIcon != null) return steelLongswordIcon;
        if (itemId == "wolfking_greatsword" && wolfKingGreatswordIcon != null) return wolfKingGreatswordIcon;
        return EquipmentCatalog25D.LoadIcon(itemId);
    }

    private Texture2D GetRarityBorderTex(EquipmentCatalog25D.Rarity r)
    {
        switch (r)
        {
            case EquipmentCatalog25D.Rarity.Fine: return _rarityTexFine;
            case EquipmentCatalog25D.Rarity.Rare: return _rarityTexRare;
            case EquipmentCatalog25D.Rarity.Legendary: return _rarityTexLegend;
            default: return _rarityTexCommon;
        }
    }

    private void BackfillOwnedIcons()
    {
        if (inventory == null) return;
        for (int i = 0; i < EquipmentCatalog25D.AllEntries.Length; i++)
        {
            var e = EquipmentCatalog25D.AllEntries[i];
            PlayerInventoryStatus25D.InventoryItem item = inventory.FindItem(e.id);
            if (item != null && item.icon == null)
                item.icon = GetIcon(e.id);
        }
    }

    private string ExtractNpcName()
    {
        return string.IsNullOrEmpty(promptLabel) ? name : promptLabel.Replace("[E] ", "").Trim();
    }

    private string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        return (colon > 0 && colon < 32) ? line.Substring(colon + 1).Trim() : line;
    }

    private void Update()
    {
        UpdateDepthSort();

        if (spriteRenderer != null && forgeFrames != null && forgeFrames.Length > 0)
        {
            _animTimer += Time.deltaTime * fps;
            int idx = Mathf.FloorToInt(_animTimer) % forgeFrames.Length;
            Sprite s = forgeFrames[idx];
            if (s != null) spriteRenderer.sprite = s;
        }

        if (!gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
        {
            _inRange = false;
            if (_shopOpen) SetShopOpen(false);
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        float dist = Vector2.Distance(
            new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
            new Vector2(transform.localPosition.x, transform.localPosition.y));
        _inRange = dist <= interactRadius;

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (!_inRange)
        {
            if (_shopOpen) SetShopOpen(false);
            if (drawerOpen) drawer.Close(this);
            return;
        }

        if (_shopOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetShopOpen(false);
            return;
        }

        if (drawerOpen)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) AdvanceLine(drawer);
        }
        else if (hud == null || !hud.IsAnyPanelOpen)
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, () => OpenDrawer(drawer));
        }
    }

    private void SetShopOpen(bool open)
    {
        _shopOpen = open;
        if (open)
        {
            _scroll = Vector2.zero;
            BackfillOwnedIcons();
        }
        if (hud != null) hud.SetExternalPanelOpen(open);
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Keng! Keng!";

        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Mở Tiệm Rèn & Giáp Trụ", () => { drawer.Close(this); SetShopOpen(true); }, primary: true),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : null;
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuyEntry(EquipmentCatalog25D.EquipmentEntry entry)
    {
        if (inventory == null)
        {
            if (hud != null) hud.ShowToast("Chưa tìm thấy túi đồ nhân vật.");
            return;
        }
        if (inventory.FindItem(entry.id) != null)
        {
            if (hud != null) hud.ShowToast($"Bạn đã sở hữu {entry.displayName} rồi!");
            return;
        }
        if (!inventory.SpendGold(entry.priceGold))
        {
            if (hud != null) hud.ShowToast($"Chưa đủ {entry.priceGold:N0} G! Hiện có: {inventory.FantasiaGold:N0} G");
            return;
        }

        var item = EquipmentCatalog25D.CreateInventoryItem(entry);
        item.icon = GetIcon(entry.id);
        if (!inventory.AddItem(item))
        {
            inventory.AddGold(entry.priceGold);
            if (hud != null) hud.ShowToast($"Túi đồ đã đầy ({inventory.Items.Count}/{inventory.MaxSlots})!");
            return;
        }

        if (hud != null) hud.ShowToast($"Đã mua {entry.displayName} (-{entry.priceGold:N0} G) — bấm [Trang bị] để mặc ngay!");
    }

    private void TryEquipOwned(string itemId)
    {
        if (inventory == null) return;
        for (int i = 0; i < inventory.Items.Count; i++)
        {
            if (inventory.Items[i] != null && inventory.Items[i].id == itemId)
            {
                string msg = inventory.UseOrEquipItem(i);
                if (hud != null && !string.IsNullOrEmpty(msg)) hud.ShowToast(msg);
                return;
            }
        }
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale) + 25;
        }
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.44f) } };
        _subHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.76f, 0.82f, 0.92f) } };
        _statBadgeStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.46f, 0.94f, 0.66f) } };
        _rarityStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold };
        _textStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false, normal = { textColor = new Color(0.96f, 0.96f, 0.99f) } };
        _priceStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.42f) } };
        _mutedStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.72f, 0.77f, 0.86f) } };
        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _btnBg }, hover = { textColor = new Color(1f, 0.95f, 0.72f), background = _btnHoverBg } };
        _equipBtnStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _equipBg }, hover = { textColor = new Color(0.92f, 0.98f, 1f), background = _equipHoverBg } };
        _equippedBtnStyle = new GUIStyle(_btnStyle) { normal = { textColor = new Color(1f, 0.90f, 0.54f), background = _equippedBg }, hover = { textColor = new Color(1f, 0.90f, 0.54f), background = _equippedBg } };
        _disabledBtnStyle = new GUIStyle(_btnStyle) { normal = { textColor = new Color(0.72f, 0.76f, 0.84f), background = _disabledBg }, hover = { textColor = new Color(0.72f, 0.76f, 0.84f), background = _disabledBg } };
        _tabBtnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.78f, 0.84f, 0.94f), background = _tabIdleBg }, hover = { textColor = Color.white, background = _equipBg } };
        _tabActiveStyle = new GUIStyle(_tabBtnStyle) { normal = { textColor = new Color(1f, 0.88f, 0.44f), background = _tabActiveBg }, hover = { textColor = new Color(1f, 0.92f, 0.56f), background = _tabActiveBg } };
    }

    private void OnGUI()
    {
        if (!_shopOpen) return;
        InitStyles();
        int prevDepth = GUI.depth;
        GUI.depth = -200;
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        DrawShopPanel(vw, vh);
        ResponsiveGUI25D.End(prev);
        GUI.depth = prevDepth;
    }

    private void DrawShopPanel(float vw, float vh)
    {
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _dimBg);

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 760f, 560f, 12f);
        float pw = panel.width;
        float ph = panel.height;
        if (Event.current != null && Event.current.type == EventType.MouseDown && !panel.Contains(Event.current.mousePosition))
        {
            Event.current.Use();
        }
        DrawBordered(panel, _panelBg, _goldBorder, 2f);

        // Header
        float goldW = pw < 480f ? 104f : 140f;
        GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, Mathf.Max(100f, pw - goldW - 110f), 26f),
            pw < 480f ? "LÒ RÈN LÀNG" : "LÒ RÈN & GIÁP TRỤ LÀNG", _titleStyle);
        string eqInfo = inventory != null
            ? $"ATK {inventory.TotalAttack}  •  DEF {inventory.TotalDefense}  •  Đỡ {inventory.TotalBlockChance}%  •  CM {inventory.TotalCritChance}%"
            : "ATK 0 • DEF 0";
        GUI.Label(new Rect(panel.x + 18f, panel.y + 38f, Mathf.Max(120f, pw - 104f), 20f), eqInfo, _subHeaderStyle);

        string goldText = inventory != null ? $"{inventory.FantasiaGold:N0} G" : "0 G";
        GUI.Label(new Rect(panel.xMax - goldW - 92f, panel.y + 15f, goldW, 24f), $"Vàng: {goldText}", _priceStyle);
        if (GUI.Button(new Rect(panel.xMax - 84f, panel.y + 12f, 64f, 28f), "Đóng", _disabledBtnStyle))
        {
            SetShopOpen(false);
            return;
        }

        // Category tabs (Vũ khí | Áo giáp | Khiên | Mũ giáp | Trang sức)
        float tabY = panel.y + 64f;
        float tabGap = 6f;
        float tabW = (pw - 40f - tabGap * (ShopTabs.Length - 1)) / ShopTabs.Length;
        for (int t = 0; t < ShopTabs.Length; t++)
        {
            Rect tr = new Rect(panel.x + 20f + t * (tabW + tabGap), tabY, tabW, 30f);
            bool active = (t == _activeTab);
            DrawBordered(tr, active ? _tabActiveBg : _tabIdleBg, active ? _goldBorder : _borderCol, 1.2f);
            if (GUI.Button(tr, EquipmentCatalog25D.GetCategoryLabel(ShopTabs[t]), active ? _tabActiveStyle : _tabBtnStyle))
            {
                _activeTab = t;
                _scroll = Vector2.zero;
            }
        }

        GUI.DrawTexture(new Rect(panel.x + 20f, tabY + 36f, pw - 40f, 1.5f), _goldBorder);

        var offers = EquipmentCatalog25D.GetByCategory(ShopTabs[_activeTab]);
        float cardH = 98f;
        float gap = 10f;
        Rect scrollOuter = new Rect(panel.x + 20f, tabY + 46f, pw - 40f, panel.yMax - (tabY + 46f) - 16f);
        float contentH = offers.Count * (cardH + gap);
        float innerW = scrollOuter.width - (contentH > scrollOuter.height ? 18f : 0f);
        _scroll = TouchScrollView25D.BeginScrollView(scrollOuter, _scroll, new Rect(0f, 0f, innerW, Mathf.Max(contentH, scrollOuter.height)));

        for (int i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            bool owned = inventory != null && inventory.FindItem(offer.id) != null;
            bool equipped = inventory != null && inventory.GetEquippedId(offer.category) == offer.id;
            bool canAfford = inventory != null && inventory.FantasiaGold >= offer.priceGold;
            Texture2D rBorder = GetRarityBorderTex(offer.rarity);

            Rect cr = new Rect(0f, i * (cardH + gap), innerW, cardH);
            DrawBordered(cr, _rowBg, equipped ? _goldBorder : _borderCol, equipped ? 1.8f : 1f);

            float iconBoxSz = cardH - 18f;
            Rect ir = new Rect(cr.x + 10f, cr.y + 9f, iconBoxSz, iconBoxSz);
            DrawBordered(ir, _iconBg, rBorder, 1.8f);
            Texture2D iconTex = GetIcon(offer.id);
            if (iconTex != null)
            {
                GUI.DrawTexture(new Rect(ir.x + 6f, ir.y + 6f, ir.width - 12f, ir.height - 12f), iconTex, ScaleMode.ScaleToFit, true);
            }

            float tx = ir.xMax + 14f;
            float tw = cr.xMax - tx - 118f;
            GUI.Label(new Rect(tx, cr.y + 7f, tw, 22f), offer.displayName, _textStyle);

            _rarityStyle.normal.textColor = EquipmentCatalog25D.GetRarityColor(offer.rarity);
            GUI.Label(new Rect(tx, cr.y + 30f, 96f, 16f), EquipmentCatalog25D.GetRarityLabel(offer.rarity), _rarityStyle);

            string statsSummary = EquipmentCatalog25D.FormatStatSummary(
                offer.attackBonus, offer.defenseBonus, offer.maxHpBonus, offer.maxMpBonus,
                offer.blockChanceBonus, offer.critChanceBonus, offer.moveSpeedBonus);
            GUI.Label(new Rect(tx + 92f, cr.y + 29f, tw - 92f, 18f), statsSummary, _statBadgeStyle);

            GUI.Label(new Rect(tx, cr.y + 48f, tw, 28f), offer.description, _mutedStyle);
            GUI.Label(new Rect(tx, cr.yMax - 22f, tw, 18f), $"Giá: {offer.priceGold:N0} G", _priceStyle);

            Rect br = new Rect(cr.xMax - 106f, cr.y + (cr.height - 36f) * 0.5f, 92f, 36f);
            if (equipped)
            {
                GUI.Button(br, "Đang dùng", _equippedBtnStyle);
            }
            else if (owned)
            {
                if (GUI.Button(br, "Trang bị", _equipBtnStyle))
                {
                    TryEquipOwned(offer.id);
                }
            }
            else
            {
                if (GUI.Button(br, "Mua", canAfford ? _btnStyle : _disabledBtnStyle))
                {
                    TryBuyEntry(offer);
                }
            }
        }
        GUI.EndScrollView();
    }

    private void DrawBordered(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
