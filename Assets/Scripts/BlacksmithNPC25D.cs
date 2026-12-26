using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Animated village Blacksmith NPC hammering at the anvil in front of Village_Blacksmith.
/// Press [E] to open the weapon shop drawer and buy swords using Fantasia Gold (G).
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
    [SerializeField] private string promptLabel = "[E] Thợ rèn";
    [SerializeField] private string[] dialogueLines =
    {
        "Thợ rèn: Keng! Keng! Cậu cần rèn thanh kiếm tốt để đi săn sói à?",
        "Thợ rèn: Ta chỉ nhận Vàng Fantasia (G) — mang chiến lợi phẩm từ rừng về đây!",
        "Thợ rèn: Mua xong nhớ mở túi đồ [I] để trang bị vũ khí trước khi chém [K] nhé."
    };

    private float _animTimer;
    private bool _inRange;
    private bool _shopOpen;
    private int _lineIndex;
    private Texture2D _panelBg;
    private Texture2D _rowBg;
    private Texture2D _goldBorder;
    private Texture2D _borderCol;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _disabledBg;
    private GUIStyle _titleStyle;
    private GUIStyle _textStyle;
    private GUIStyle _mutedStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _disabledBtnStyle;

    private struct WeaponOffer
    {
        public string id;
        public string name;
        public string desc;
        public int priceGold;
        public int attackBonus;

        public WeaponOffer(string id, string name, string desc, int priceGold, int attackBonus)
        {
            this.id = id;
            this.name = name;
            this.desc = desc;
            this.priceGold = priceGold;
            this.attackBonus = attackBonus;
        }
    }

    private static readonly WeaponOffer[] Offers =
    {
        new WeaponOffer("iron_sword", "Kiếm Sắt", "Thanh kiếm sắt chắc chắn do thợ rèn làng đúc. (+8 ATK)", 80, 8),
        new WeaponOffer("steel_longsword", "Trường Kiếm Thép", "Lưỡi thép sắc bén rèn từ lửa than hồng. (+14 ATK)", 180, 14),
        new WeaponOffer("wolfking_greatsword", "Đại Kiếm Vua Sói", "Trọng kiếm huyền thoại khắc dấu sói hoang. (+24 ATK)", 400, 24)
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
        _disabledBg = MakeTex(new Color(0.24f, 0.26f, 0.32f, 1f));
        UpdateDepthSort();
    }

    private void OnDestroy()
    {
        if (_panelBg != null) Destroy(_panelBg);
        if (_rowBg != null) Destroy(_rowBg);
        if (_goldBorder != null) Destroy(_goldBorder);
        if (_borderCol != null) Destroy(_borderCol);
        if (_btnBg != null) Destroy(_btnBg);
        if (_btnHoverBg != null) Destroy(_btnHoverBg);
        if (_disabledBg != null) Destroy(_disabledBg);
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

        // Continuous anvil hammering animation with sparks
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
            new Vector2(transform.localPosition.x, transform.localPosition.y)
        );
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
            new NPCDrawer25D.DrawerAction("Mở cửa hàng", () => { drawer.Close(this); SetShopOpen(true); }, primary: true),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : null;
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuyWeapon(WeaponOffer offer)
    {
        if (inventory == null)
        {
            if (hud != null) hud.ShowToast("Chưa tìm thấy túi đồ nhân vật.");
            return;
        }

        if (inventory.FindItem(offer.id) != null)
        {
            if (hud != null) hud.ShowToast($"Bạn đã sở hữu {offer.name} rồi!");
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
            category = PlayerInventoryStatus25D.ItemCategory.Weapon,
            quantity = 1,
            attackBonus = offer.attackBonus
        });

        if (!added)
        {
            inventory.AddGold(offer.priceGold);
            if (hud != null) hud.ShowToast("Túi đồ đã đầy!");
            return;
        }

        if (hud != null) hud.ShowToast($"Đã mua {offer.name} (+{offer.attackBonus} ATK, -{offer.priceGold} G) — Mở [I] trang bị!");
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
        _disabledBtnStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = new Color(0.75f, 0.78f, 0.84f), background = _disabledBg },
            hover = { textColor = new Color(0.75f, 0.78f, 0.84f), background = _disabledBg }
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
        float pw = Mathf.Min(580f, vw - 24f);
        float ph = Mathf.Min(370f, vh - 24f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        DrawBordered(panel, _panelBg, _goldBorder, 2f);

        GUI.Label(new Rect(panel.x + 18f, panel.y + 12f, 240f, 26f), "LÒ RÈN LÀNG", _titleStyle);
        string goldText = inventory != null ? $"Vàng: {inventory.FantasiaGold:N0} G" : "Vàng: 0 G";
        GUI.Label(new Rect(panel.xMax - 236f, panel.y + 14f, 150f, 22f), goldText, _titleStyle);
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
            WeaponOffer offer = Offers[i];
            bool owned = inventory != null && inventory.FindItem(offer.id) != null;
            Rect cr = new Rect(startX, startY + i * (cardH + gap), cardW, cardH);
            DrawBordered(cr, _rowBg, _borderCol, 1f);

            float tx = cr.x + 14f;
            float tw = cr.width - 122f;
            GUI.Label(new Rect(tx, cr.y + 10f, tw, 24f), $"{offer.name}   (+{offer.attackBonus} ATK)", _titleStyle);
            GUI.Label(new Rect(tx, cr.y + 34f, tw, 28f), offer.desc, _mutedStyle);
            GUI.Label(new Rect(tx, cr.yMax - 24f, tw, 20f), $"{offer.priceGold:N0} G", _textStyle);

            Rect br = new Rect(cr.xMax - 96f, cr.y + (cr.height - 34f) * 0.5f, 82f, 34f);
            if (owned)
            {
                GUI.Button(br, "Đã có", _disabledBtnStyle);
            }
            else if (GUI.Button(br, "Mua", _btnStyle))
            {
                TryBuyWeapon(offer);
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
