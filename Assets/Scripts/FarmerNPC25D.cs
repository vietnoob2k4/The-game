using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Farmer NPC standing at the entrance of the golden wheat fields in Fantasia.
/// Press [E] to open the provisions shop drawer and buy food using Fantasia Gold (G).
/// </summary>
[DisallowMultipleComponent]
public class FarmerNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.3f)] private float interactRadius = 1.1f;

    [Header("Dialogue")]
    [SerializeField] private string promptLabel = "[E] Bác nông dân";
    [SerializeField] private string[] dialogueLines =
    {
        "Bác nông dân: Chào cháu! Lúa nước năm nay được mùa lắm, cần mua chút lương thực đi đường không?",
        "Bác nông dân: Săn sói trong rừng tốn sức lắm, nhớ mang theo bánh mì dự phòng nhé!",
        "Bác nông dân: Bác chỉ nhận Vàng Fantasia (G) thôi nha."
    };

    private bool _inRange;
    private bool _shopOpen;
    private int _lineIndex;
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

    private struct FoodOffer
    {
        public string id;
        public string name;
        public string desc;
        public int priceGold;
        public int healHp;
        public int restoreStamina;
        public int restoreHunger;

        public FoodOffer(string id, string name, string desc, int priceGold, int healHp, int restoreStamina, int restoreHunger)
        {
            this.id = id;
            this.name = name;
            this.desc = desc;
            this.priceGold = priceGold;
            this.healHp = healHp;
            this.restoreStamina = restoreStamina;
            this.restoreHunger = restoreHunger;
        }
    }

    private static readonly FoodOffer[] Offers =
    {
        new FoodOffer("wheat_bread", "Cơm nắm muối vừng", "Cơm nắm dẻo thơm hương lúa mới. (+35 Đói • +15 HP)", 15, 15, 0, 35),
        new FoodOffer("fresh_wheat_ration", "Xôi nếp làng", "Xôi nếp gạo mới giúp hồi sức nhanh. (+50 Đói • +25 TL)", 25, 0, 25, 50),
        new FoodOffer("village_food_basket", "Giỏ lương thực làng", "Đầy đủ bánh mì, trái cây và nước suối. (+80 Đói • +50 HP • +40 TL)", 45, 50, 40, 80)
    };

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();

        _panelBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.96f));
        _rowBg = MakeTex(new Color(0.16f, 0.18f, 0.24f, 0.98f));
        _goldBorder = MakeTex(new Color(0.90f, 0.72f, 0.34f, 1f));
        _borderCol = MakeTex(new Color(0.30f, 0.34f, 0.42f, 1f));
        _btnBg = MakeTex(new Color(0.24f, 0.48f, 0.34f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.60f, 0.42f, 1f));
        UpdateDepthSort();
        if (spriteRenderer != null && idleSW != null) spriteRenderer.sprite = idleSW;
    }

    private void OnDestroy()
    {
        if (_panelBg != null) Destroy(_panelBg);
        if (_rowBg != null) Destroy(_rowBg);
        if (_goldBorder != null) Destroy(_goldBorder);
        if (_borderCol != null) Destroy(_borderCol);
        if (_btnBg != null) Destroy(_btnBg);
        if (_btnHoverBg != null) Destroy(_btnHoverBg);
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

        if (!gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
        {
            _inRange = false;
            if (_shopOpen) SetShopOpen(false);
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        Vector2 diff = new Vector2(
            playerTransform.localPosition.x - transform.localPosition.x,
            playerTransform.localPosition.y - transform.localPosition.y
        );
        float dist = diff.magnitude;
        _inRange = dist <= interactRadius;

        if (dist <= interactRadius * 1.4f) FaceDirection(diff);
        else SetSprite(idleSW);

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
        if (hud != null) hud.SetExternalPanelOpen(open);
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Chào cháu!";

        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Mở cửa hàng", () => { drawer.Close(this); SetShopOpen(true); }, primary: true),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = idleSW != null ? idleSW : (idleSE != null ? idleSE : (spriteRenderer != null ? spriteRenderer.sprite : null));
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuyFood(FoodOffer offer)
    {
        if (inventory == null)
        {
            if (hud != null) hud.ShowToast("Chưa tìm thấy túi đồ nhân vật.");
            return;
        }

        if (!inventory.SpendGold(offer.priceGold))
        {
            if (hud != null) hud.ShowToast($"Chưa đủ {offer.priceGold} G! Hiện có: {inventory.FantasiaGold:N0} G");
            return;
        }

        bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
        {
            id = offer.id,
            displayName = offer.name,
            description = offer.desc,
            category = PlayerInventoryStatus25D.ItemCategory.Consumable,
            quantity = 1,
            healHp = offer.healHp,
            restoreStamina = offer.restoreStamina,
            restoreHunger = offer.restoreHunger
        });

        if (!added)
        {
            inventory.AddGold(offer.priceGold);
            if (hud != null) hud.ShowToast("Túi đồ đã đầy!");
            return;
        }

        if (hud != null) hud.ShowToast($"Đã mua {offer.name} (-{offer.priceGold} G)");
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    private void FaceDirection(Vector2 diff)
    {
        if (diff.y >= 0f) SetSprite(diff.x >= 0f ? idleNE : idleNW);
        else SetSprite(diff.x >= 0f ? idleSE : idleSW);
    }

    private void SetSprite(Sprite s)
    {
        if (spriteRenderer != null && s != null && spriteRenderer.sprite != s)
        {
            spriteRenderer.sprite = s;
        }
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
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
    }

    private void OnGUI()
    {
        if (!_shopOpen) return;
        InitStyles();

        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        DrawShopPanel(vw, vh);
        ResponsiveGUI25D.End(prev);
    }

    private void DrawShopPanel(float vw, float vh)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 580f, 370f, 12f);
        float pw = panel.width;
        float ph = panel.height;
        DrawBordered(panel, _panelBg, _goldBorder, 2f);

        float goldW = pw < 440f ? 104f : 150f;
        GUI.Label(new Rect(panel.x + 16f, panel.y + 12f, Mathf.Max(80f, pw - goldW - 102f), 26f), "LƯƠNG THỰC NÔNG DÂN", _titleStyle);
        string goldText = inventory != null ? $"Vàng: {inventory.FantasiaGold:N0} G" : "Vàng: 0 G";
        GUI.Label(new Rect(panel.xMax - goldW - 84f, panel.y + 14f, goldW, 22f), goldText, _titleStyle);
        if (GUI.Button(new Rect(panel.xMax - 76f, panel.y + 12f, 60f, 24f), "Đóng", _btnStyle))
        {
            SetShopOpen(false);
        }

        float gap = 10f;
        float startX = panel.x + 18f;
        float startY = panel.y + 52f;
        float cardW = pw - 36f;
        float cardH = Mathf.Clamp((ph - 76f - gap * (Offers.Length - 1)) / Offers.Length, 78f, 96f);

        for (int i = 0; i < Offers.Length; i++)
        {
            FoodOffer offer = Offers[i];
            var existing = inventory != null ? inventory.FindItem(offer.id) : null;
            int qty = existing != null ? existing.quantity : 0;
            Rect cr = new Rect(startX, startY + i * (cardH + gap), cardW, cardH);
            DrawBordered(cr, _rowBg, _borderCol, 1f);

            float tx = cr.x + 14f;
            float tw = cr.width - 122f;
            string nameLabel = qty > 0 ? $"{offer.name}   (Đang có: {qty})" : offer.name;
            GUI.Label(new Rect(tx, cr.y + 10f, tw, 24f), nameLabel, _titleStyle);
            GUI.Label(new Rect(tx, cr.y + 34f, tw, 28f), offer.desc, _mutedStyle);
            GUI.Label(new Rect(tx, cr.yMax - 24f, tw, 20f), $"{offer.priceGold:N0} G", _textStyle);

            if (GUI.Button(new Rect(cr.xMax - 96f, cr.y + (cr.height - 34f) * 0.5f, 82f, 34f), "Mua", _btnStyle))
            {
                TryBuyFood(offer);
            }
        }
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
