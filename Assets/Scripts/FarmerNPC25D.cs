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
        "Bác nông dân: Chào cháu! Lúa mì năm nay được mùa lắm, cần mua chút lương thực đi đường không?",
        "Bác nông dân: Săn sói trong rừng tốn sức lắm, nhớ mang theo bánh mì dự phòng nhé!",
        "Bác nông dân: Bác chỉ nhận Vàng Fantasia (G) thôi nha."
    };

    private bool _inRange;
    private int _lineIndex;
    private Texture2D _pillBg;
    private GUIStyle _pillStyle;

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
        new FoodOffer("wheat_bread", "Bánh mì lúa mạch", "Bánh mì mới nướng thơm lừng. (+35 Đói • +15 HP)", 15, 15, 0, 35),
        new FoodOffer("fresh_wheat_ration", "Bó lương thực đồng", "Lương khô lúa mì giúp hồi sức nhanh. (+50 Đói • +25 TL)", 25, 0, 25, 50),
        new FoodOffer("village_food_basket", "Giỏ lương thực làng", "Đầy đủ bánh mì, trái cây và nước suối. (+80 Đói • +50 HP • +40 TL)", 45, 50, 40, 80)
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
        if (spriteRenderer != null && idleSW != null) spriteRenderer.sprite = idleSW;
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

        if (!gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
        {
            _inRange = false;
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
            : "Chào cháu!";

        var actions = new List<NPCDrawer25D.DrawerAction>();
        for (int i = 0; i < Offers.Length; i++)
        {
            FoodOffer offer = Offers[i];
            actions.Add(new NPCDrawer25D.DrawerAction(
                $"{offer.name} ({offer.priceGold} G)",
                () => TryBuyFood(drawer, offer),
                primary: i == 0
            ));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : idleSW;
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuyFood(NPCDrawer25D drawer, FoodOffer offer)
    {
        if (inventory == null)
        {
            drawer.SetMessage("Chưa tìm thấy túi đồ nhân vật.");
            return;
        }

        if (!inventory.SpendGold(offer.priceGold))
        {
            drawer.SetMessage($"Cháu chưa đủ {offer.priceGold} G để mua {offer.name}. Hiện có: {inventory.FantasiaGold:N0} G.");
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
            drawer.SetMessage("Túi đồ đã đầy! Hãy dọn bớt đồ rồi quay lại mua nhé.");
            return;
        }

        drawer.SetMessage($"Cảm ơn cháu! Đã mua {offer.name} (-{offer.priceGold} G). Mở túi đồ [I] để ăn khi đói nhé!");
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

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
