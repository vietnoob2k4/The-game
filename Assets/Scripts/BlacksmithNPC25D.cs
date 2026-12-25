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
    private int _lineIndex;
    private Texture2D _pillBg;
    private GUIStyle _pillStyle;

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

        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.90f));
        _pillBg.Apply();
        UpdateDepthSort();
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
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
            if (drawerOpen) drawer.Close(this);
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

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Keng! Keng!";

        var actions = new List<NPCDrawer25D.DrawerAction>();
        for (int i = 0; i < Offers.Length; i++)
        {
            WeaponOffer offer = Offers[i];
            actions.Add(new NPCDrawer25D.DrawerAction(
                $"{offer.name} (+{offer.attackBonus} ATK • {offer.priceGold} G)",
                () => TryBuyWeapon(drawer, offer),
                primary: i == 0
            ));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : null;
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuyWeapon(NPCDrawer25D drawer, WeaponOffer offer)
    {
        if (inventory == null)
        {
            drawer.SetMessage("Chưa tìm thấy túi đồ nhân vật.");
            return;
        }

        if (inventory.FindItem(offer.id) != null)
        {
            drawer.SetMessage($"Cậu đã sở hữu {offer.name} rồi! Mở túi đồ [I] để trang bị nhé.");
            return;
        }

        if (!inventory.SpendGold(offer.priceGold))
        {
            drawer.SetMessage($"Chưa đủ {offer.priceGold} G để mua {offer.name}. Hiện có: {inventory.FantasiaGold:N0} G.");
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
            drawer.SetMessage("Túi đồ đã đầy! Hãy dọn bớt đồ rồi quay lại nhé.");
            return;
        }

        drawer.SetMessage($"Rèn xong! Đã mua {offer.name} (+{offer.attackBonus} ATK). Mở [I] để trang bị và nhấn [K] để chém!");
        if (hud != null) hud.ShowToast($"Đã mua {offer.name} (-{offer.priceGold} G)!");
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

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
