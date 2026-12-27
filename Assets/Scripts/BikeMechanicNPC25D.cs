using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive motorbike repair shop NPCs (Mechanic Hùng & Parts Clerk Vy) offering
/// motorcycle engine speed upgrades, bike servicing, heavy wrench weapon, and consumables.
/// </summary>
[DisallowMultipleComponent]
public class BikeMechanicNPC25D : MonoBehaviour
{
    public enum StaffRole
    {
        Mechanic,
        PartsClerk
    }

    public enum DefaultFacing
    {
        SE,
        SW,
        NE,
        NW
    }

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private MotorcycleRide25D motorcycle;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.2f)] private float interactRadius = 1.05f;
    [SerializeField] private DefaultFacing defaultFacing = DefaultFacing.SE;
    [SerializeField] private StaffRole staffRole = StaffRole.Mechanic;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;

    [SerializeField] private string promptLabel = "[E] Thợ máy Hùng";
    [SerializeField] private string[] dialogueLines =
    {
        "Thợ máy Hùng: Xe máy chạy hơi ì rồi hả? Đưa lên cầu nâng anh căn chỉnh cho bốc ngay!",
        "Thợ máy Hùng: Độ động cơ tới Cấp 3 là lướt khắp các con phố nhanh như chớp luôn.",
        "Thợ máy Hùng: Cần vũ khí nặng tay đi Fantasia? Cờ-lê thép tôi ở đây gõ rất đã!"
    };

    private bool _inRange;
    private int _lineIndex;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (motorcycle == null) motorcycle = FindAnyObjectByType<MotorcycleRide25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        UpdateDepthSort();
        SetIdleSprite(GetDefaultIdleSprite());
    }

    private string ExtractNpcName()
    {
        if (string.IsNullOrEmpty(promptLabel)) return name;
        return promptLabel.Replace("[E] ", "").Trim();
    }

    private static string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        if (colon > 0 && colon < 36) return line.Substring(colon + 1).Trim();
        return line;
    }

    private void Update()
    {
        UpdateDepthSort();

        if (playerTransform == null || !gameObject.activeInHierarchy)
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

        if (dist <= interactRadius * 1.45f)
            FaceDirection(diff);
        else
            SetIdleSprite(GetDefaultIdleSprite());

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (!_inRange)
        {
            if (drawerOpen) drawer.Close(this);
            return;
        }

        if (drawerOpen)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                AdvanceLine(drawer);
        }
        else if (hud == null || !hud.IsAnyPanelOpen)
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, () => OpenDrawer(drawer));
        }
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        if (motorcycle == null) motorcycle = FindAnyObjectByType<MotorcycleRide25D>(FindObjectsInactive.Include);
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Xin chào! Tiệm sửa xe có thể giúp gì cho bạn?";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();

        if (staffRole == StaffRole.Mechanic)
        {
            string upgLabel = (motorcycle != null && motorcycle.UpgradeLevel >= MotorcycleRide25D.MaxUpgradeLevel)
                ? "Động cơ đã MAX (Cấp 3)"
                : $"Độ động cơ xe ({(motorcycle != null ? motorcycle.NextUpgradeCost : 120000):N0}đ)";

            actions.Add(new NPCDrawer25D.DrawerAction(upgLabel, () =>
            {
                if (motorcycle == null)
                {
                    drawer.SetMessage("Chưa tìm thấy xe máy của bạn ở ngoài phố!");
                    return;
                }
                motorcycle.TryUpgradeEngine(inventory, out string resMsg);
                drawer.SetMessage(resMsg);
                if (hud != null) hud.ShowToast(resMsg);
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Bảo dưỡng & Rửa xe (-25,000đ)", () =>
            {
                if (inventory == null) return;
                if (inventory.RestoreStaminaPaid(25000, 100))
                {
                    drawer.SetMessage("Xong rồi! Xe bóng loáng, thay nhớt mới tinh, sẵn sàng vi vu — bạn cũng đã hồi đầy Thể lực!");
                    if (hud != null) hud.ShowToast("Bảo dưỡng xe xong! (+100 Thể lực, -25,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 25,000đ để bảo dưỡng và thay nhớt xe máy.");
                }
            }));

            actions.Add(new NPCDrawer25D.DrawerAction("Mua Cờ-lê hạng nặng (+12 ATK) - 180,000đ", () =>
            {
                if (inventory == null) return;
                if (inventory.FindItem("heavy_wrench") != null)
                {
                    drawer.SetMessage("Bạn đã có Cờ-lê hạng nặng trong túi đồ rồi! Mở [I] để trang bị nhé.");
                    return;
                }
                if (!inventory.SpendMoney(180000))
                {
                    drawer.SetMessage("Bạn chưa đủ 180,000đ để mua Cờ-lê hạng nặng.");
                    return;
                }
                bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                {
                    id = "heavy_wrench",
                    displayName = "Cờ-lê hạng nặng",
                    description = "Vũ khí thép tôi đặc chế từ Tiệm sửa xe. Tăng +12 ATK khi trang bị.",
                    category = PlayerInventoryStatus25D.ItemCategory.Weapon,
                    quantity = 1,
                    attackBonus = 12
                });
                if (!added)
                {
                    inventory.AddMoney(180000);
                    drawer.SetMessage("Túi đồ của bạn đã đầy! Hãy dọn bớt ô trống trước nhé.");
                    return;
                }
                drawer.SetMessage("Đã giao Cờ-lê hạng nặng (+12 ATK)! Mở [I] để trang bị chiến đấu.");
                if (hud != null) hud.ShowToast("Đã mua Cờ-lê hạng nặng (-180,000đ)");
            }));
        }
        else // PartsClerk Vy
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Mua Bộ dụng cụ tiện lợi (+20 HP, +40 TL) - 30,000đ", () =>
            {
                if (inventory == null) return;
                if (!inventory.SpendMoney(30000))
                {
                    drawer.SetMessage("Bạn chưa đủ 30,000đ đâu ạ.");
                    return;
                }
                bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                {
                    id = "garage_energy_pack",
                    displayName = "Nước bổ gara",
                    description = "Nước giải khát & băng dán cá nhân của tiệm sửa xe. Hồi +20 HP và +40 Thể lực.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = 1,
                    healHp = 20,
                    restoreStamina = 40
                });
                if (!added)
                {
                    inventory.AddMoney(30000);
                    drawer.SetMessage("Túi đồ của bạn đang đầy rồi nè!");
                    return;
                }
                drawer.SetMessage("Của bạn đây! Đi đường xa nhớ giữ sức nhé!");
                if (hud != null) hud.ShowToast("Đã mua Nước bổ gara (-30,000đ)");
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Uống nước tăng lực (+100 TL) - 20,000đ", () =>
            {
                if (inventory == null) return;
                if (inventory.RestoreStaminaPaid(20000, 100))
                {
                    drawer.SetMessage("Uống mát lạnh tỉnh cả người nha! (Hồi đầy Thể lực)");
                    if (hud != null) hud.ShowToast("Đã hồi đầy Thể lực (-20,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 20,000đ để mua nước tăng lực.");
                }
            }));

            if (inventory != null && inventory.FindItem("coffee") != null)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Tặng cà phê", () =>
                {
                    if (inventory.ConsumeItemById("coffee"))
                    {
                        drawer.SetMessage("Cảm ơn bạn nha! Cả tiệm đang sửa xe buổi trưa có cà phê sữa đá là tuyệt vời nhất!");
                        if (hud != null) hud.ShowToast($"Đã tặng Cà phê sữa đá cho {npcName}");
                    }
                }));
            }
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = idleSE != null ? idleSE : (idleSW != null ? idleSW : (spriteRenderer != null ? spriteRenderer.sprite : GetDefaultIdleSprite()));
        drawer.Open(this, npcName, msg, portrait, actions);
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
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
    }

    private Sprite GetDefaultIdleSprite()
    {
        switch (defaultFacing)
        {
            case DefaultFacing.SW: return idleSW != null ? idleSW : idleSE;
            case DefaultFacing.NE: return idleNE != null ? idleNE : idleSE;
            case DefaultFacing.NW: return idleNW != null ? idleNW : idleSE;
            default: return idleSE;
        }
    }

    private void FaceDirection(Vector2 diff)
    {
        if (diff.y >= 0f)
            SetIdleSprite(diff.x >= 0f ? idleNE : idleNW);
        else
            SetIdleSprite(diff.x >= 0f ? idleSE : idleSW);
    }

    private void SetIdleSprite(Sprite s)
    {
        if (spriteRenderer != null && s != null && spriteRenderer.sprite != s)
            spriteRenderer.sprite = s;
    }
}
