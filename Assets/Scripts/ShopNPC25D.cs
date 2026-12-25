using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Vietnamese grocery shopkeeper NPC standing behind the wooden counter.
/// Press E near the counter to open a responsive shop UI and buy food/drinks with VNĐ.
/// </summary>
[DisallowMultipleComponent]
public class ShopNPC25D : MonoBehaviour
{
    [Serializable]
    public class ShopItem
    {
        public string id;
        public string displayName;
        public string description;
        public int price;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;
        public Texture2D icon;
    }

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField, Min(0.3f)] private float interactRadius = 1.85f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private string npcDisplayName = "Chủ tiệm tạp hoá";
    [SerializeField] private string[] greetings =
    {
        "Chào cháu! Hôm nay muốn mua mì, bánh mì hay cà phê sữa đá nào?",
        "Hàng mới nhập sáng nay hết đấy, giá cả rất phải chăng!",
        "Đói bụng hay mệt thì cứ ghé tiệm cô nhé!"
    };

    [Header("Catalog")]
    [SerializeField] private ShopItem[] catalog;

    private bool _inRange;
    private bool _shopOpen;
    private int _greetIndex;

    private Texture2D _panelBg;
    private Texture2D _rowBg;
    private Texture2D _goldBorder;
    private Texture2D _borderCol;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private GUIStyle _titleStyle;
    private GUIStyle _textStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _pillStyle;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            // Keep shopkeeper neatly behind the checkout counter (counter sortLinePy = 472 -> +94)
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }

        _panelBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.95f));
        _rowBg = MakeTex(new Color(0.16f, 0.18f, 0.24f, 0.98f));
        _goldBorder = MakeTex(new Color(0.90f, 0.72f, 0.34f, 1f));
        _borderCol = MakeTex(new Color(0.30f, 0.34f, 0.42f, 1f));
        _btnBg = MakeTex(new Color(0.24f, 0.48f, 0.34f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.60f, 0.42f, 1f));
    }

    private void OnDestroy()
    {
        Destroy(_panelBg);
        Destroy(_rowBg);
        Destroy(_goldBorder);
        Destroy(_borderCol);
        Destroy(_btnBg);
        Destroy(_btnHoverBg);
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || playerTransform == null)
        {
            _inRange = false;
            if (_shopOpen) SetShopOpen(false);
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        float dist = Vector2.Distance(
            new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
            new Vector2(transform.localPosition.x, transform.localPosition.y)
        );
        _inRange = dist <= interactRadius;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (_shopOpen && kb.escapeKey.wasPressedThisFrame)
        {
            SetShopOpen(false);
        }
        else if (_inRange && kb.eKey.wasPressedThisFrame)
        {
            if (_shopOpen)
            {
                SetShopOpen(false);
            }
            else if (drawerOpen)
            {
                drawer.Close(this);
            }
            else if (hud == null || !hud.IsAnyPanelOpen)
            {
                OpenDialogueDrawer(drawer);
            }
        }
        else if (!_inRange)
        {
            if (_shopOpen) SetShopOpen(false);
            if (drawerOpen) drawer.Close(this);
        }
    }

    private void OpenDialogueDrawer(NPCDrawer25D drawer)
    {
        string msg = greetings != null && greetings.Length > 0
            ? greetings[_greetIndex % greetings.Length]
            : "Chào bạn! Bạn muốn mua gì hôm nay?";

        var actions = new System.Collections.Generic.List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Mở shop", () =>
            {
                drawer.Close(this);
                SetShopOpen(true);
            }, primary: true),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () =>
            {
                if (greetings != null && greetings.Length > 0)
                {
                    _greetIndex = (_greetIndex + 1) % greetings.Length;
                    drawer.SetMessage(greetings[_greetIndex]);
                }
            }),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : null;
        drawer.Open(this, npcDisplayName, msg, portrait, actions);
    }

    private void SetShopOpen(bool open)
    {
        _shopOpen = open;
        if (hud != null)
        {
            hud.SetExternalPanelOpen(open);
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
            normal = { textColor = new Color(0.94f, 0.95f, 0.97f) }
        };
        _mutedStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            wordWrap = true,
            normal = { textColor = new Color(0.68f, 0.72f, 0.80f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.94f, 0.70f), background = _btnHoverBg }
        };
        _pillStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.90f, 0.55f), background = _panelBg }
        };
    }

    private void OnGUI()
    {
        if (!_inRange && !_shopOpen) return;
        InitStyles();

        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);

        if (_shopOpen)
        {
            DrawShopPanel(vw, vh);
        }
        else if (_inRange && (hud == null || !hud.IsAnyPanelOpen))
        {
            float w = Mathf.Min(290f, vw - 24f);
            float h = 38f;
            Rect r = new Rect((vw - w) * 0.5f, vh - 96f, w, h);
            DrawBordered(r, _panelBg, _goldBorder, 1.5f);
            GUI.Label(r, "[E] Chủ tiệm tạp hoá", _pillStyle);
        }

        ResponsiveGUI25D.End(prev);
    }

    private void DrawShopPanel(float vw, float vh)
    {
        float pw = Mathf.Min(640f, vw - 24f);
        float ph = Mathf.Min(430f, vh - 24f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBordered(panel, _panelBg, _goldBorder, 2f);

        GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, 260f, 26f), "TIỆM TẠP HOÁ", _titleStyle);
        string moneyText = inventory != null ? $"Tiền: {inventory.Money:N0}đ" : "Tiền: 0đ";
        GUI.Label(new Rect(panel.xMax - 230f, panel.y + 14f, 145f, 22f), moneyText, _titleStyle);
        if (GUI.Button(new Rect(panel.xMax - 76f, panel.y + 12f, 60f, 24f), "Đóng", _btnStyle))
        {
            SetShopOpen(false);
        }

        if (catalog == null || catalog.Length == 0) return;

        // 2-column responsive item grid
        const int cols = 2;
        float gap = 10f;
        float cardW = (pw - 36f - gap) / cols;
        float cardH = Mathf.Clamp((ph - 76f - gap * 2f) / 3f, 78f, 108f);
        float startX = panel.x + 18f;
        float startY = panel.y + 52f;

        for (int i = 0; i < catalog.Length; i++)
        {
            ShopItem item = catalog[i];
            int r = i / cols;
            int c = i % cols;
            Rect cr = new Rect(startX + c * (cardW + gap), startY + r * (cardH + gap), cardW, cardH);
            DrawBordered(cr, _rowBg, _borderCol, 1f);

            // Icon slot
            float iconSize = cardH - 22f;
            Rect ir = new Rect(cr.x + 10f, cr.y + 11f, iconSize, iconSize);
            DrawBordered(ir, _panelBg, _goldBorder, 1f);
            if (item.icon != null)
            {
                GUI.DrawTexture(new Rect(ir.x + 5f, ir.y + 5f, ir.width - 10f, ir.height - 10f), item.icon, ScaleMode.ScaleToFit);
            }

            float tx = ir.xMax + 10f;
            float tw = cr.xMax - tx - 78f;
            GUI.Label(new Rect(tx, cr.y + 10f, tw, 22f), item.displayName, _titleStyle);
            GUI.Label(new Rect(tx, cr.y + 32f, tw, 36f), item.description, _mutedStyle);
            GUI.Label(new Rect(tx, cr.yMax - 24f, tw, 20f), $"{item.price:N0}đ", _textStyle);

            if (GUI.Button(new Rect(cr.xMax - 68f, cr.y + (cr.height - 32f) * 0.5f, 58f, 32f), "Mua", _btnStyle))
            {
                BuyItem(item);
            }
        }
    }

    private void BuyItem(ShopItem item)
    {
        if (inventory == null) return;
        if (!inventory.SpendMoney(item.price))
        {
            if (hud != null) hud.ShowToast($"Không đủ tiền mua {item.displayName}!");
            return;
        }

        bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
        {
            id = item.id,
            displayName = item.displayName,
            description = item.description,
            category = PlayerInventoryStatus25D.ItemCategory.Consumable,
            quantity = 1,
            healHp = item.healHp,
            restoreStamina = item.restoreStamina,
            restoreHunger = item.restoreHunger,
            icon = item.icon
        });

        if (!added)
        {
            inventory.AddMoney(item.price);
            if (hud != null) hud.ShowToast("Túi đồ đã đầy!");
            return;
        }

        if (hud != null) hud.ShowToast($"Đã mua: {item.displayName} (-{item.price:N0}đ)");
    }

    private void DrawBordered(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
