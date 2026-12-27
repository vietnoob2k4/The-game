using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive hospital staff NPC (Doctor / Nurse) offering HP/Stamina healing
/// and medical supply purchases paid in VND (đ) via NPCDrawer25D.
/// </summary>
[DisallowMultipleComponent]
public class HospitalDoctorNPC25D : MonoBehaviour
{
    public enum StaffRole
    {
        Doctor,
        Nurse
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
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.2f)] private float interactRadius = 1.05f;
    [SerializeField] private DefaultFacing defaultFacing = DefaultFacing.SE;
    [SerializeField] private StaffRole staffRole = StaffRole.Doctor;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;

    [SerializeField] private string promptLabel = "[E] Bác sĩ Minh";
    [SerializeField] private string[] dialogueLines =
    {
        "Bác sĩ Minh: Chào bạn! Nhìn bạn hơi mệt mỏi đấy, cần kiểm tra sức khỏe không?",
        "Bác sĩ Minh: Vết thương nhẹ hay nặng cứ vào phòng khám để tôi xử lý dứt điểm nhé.",
        "Bác sĩ Minh: Đừng quên mang theo Túi sơ cứu khi đi đánh quái ở Fantasia!"
    };

    private bool _inRange;
    private int _lineIndex;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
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
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Xin chào! Bệnh viện có thể giúp gì cho bạn?";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();

        if (staffRole == StaffRole.Doctor)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Khám & Hồi đầy HP (-50,000đ)", () =>
            {
                if (inventory == null) return;
                if (inventory.Hp >= inventory.MaxHp)
                {
                    drawer.SetMessage("Chỉ số HP của bạn đang đầy rồi, không cần tốn tiền khám đâu!");
                    return;
                }
                if (inventory.HealFullPaid(50000, false))
                {
                    drawer.SetMessage($"Đã xử lý xong! HP của bạn đã hồi đầy ({inventory.Hp}/{inventory.MaxHp}). Giữ gìn sức khỏe nhé!");
                    if (hud != null) hud.ShowToast("Đã hồi đầy HP tại Bệnh viện (-50,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 50,000đ để khám và điều trị hồi đầy HP.");
                }
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Phục hồi HP + Thể lực (-80,000đ)", () =>
            {
                if (inventory == null) return;
                if (inventory.Hp >= inventory.MaxHp && inventory.Stamina >= inventory.MaxStamina)
                {
                    drawer.SetMessage("Bạn đang hoàn toàn khỏe mạnh cả HP lẫn Thể lực rồi!");
                    return;
                }
                if (inventory.HealFullPaid(80000, true))
                {
                    drawer.SetMessage("Đã truyền dịch phục hồi toàn diện! Cả HP và Thể lực đều đầy 100%.");
                    if (hud != null) hud.ShowToast("Phục hồi toàn bộ HP + TL (-80,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 80,000đ cho gói truyền dịch phục hồi toàn diện.");
                }
            }));

            actions.Add(new NPCDrawer25D.DrawerAction("Mua Túi sơ cứu (+60 HP) - 40,000đ", () =>
            {
                if (inventory == null) return;
                if (!inventory.SpendMoney(40000))
                {
                    drawer.SetMessage("Bạn chưa đủ 40,000đ để mua Túi sơ cứu rồi.");
                    return;
                }
                bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                {
                    id = "first_aid_kit",
                    displayName = "Túi sơ cứu",
                    description = "Dụng cụ y tế từ Bệnh viện. Dùng để hồi phục 60 HP tức thì.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = 1,
                    healHp = 60
                });
                if (!added)
                {
                    inventory.AddMoney(40000);
                    drawer.SetMessage("Túi đồ của bạn đã đầy mất rồi! Hãy dọn bớt ô trống nhé.");
                    return;
                }
                drawer.SetMessage("Đã đưa bạn 1 Túi sơ cứu (+60 HP). Nhấn [I] để dùng bất cứ lúc nào!");
                if (hud != null) hud.ShowToast("Đã mua Túi sơ cứu (-40,000đ)");
            }));
        }
        else // Nurse
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Sơ cứu nhanh (+45 HP) - 20,000đ", () =>
            {
                if (inventory == null) return;
                if (inventory.Hp >= inventory.MaxHp)
                {
                    drawer.SetMessage("HP của bạn đang đầy rồi nè! Nếu cần khám chuyên sâu cứ vào gặp Bác sĩ Minh nhé.");
                    return;
                }
                if (inventory.RestoreHpPaid(20000, 45))
                {
                    drawer.SetMessage($"Đã băng bó xong rồi nhé! (+45 HP → {inventory.Hp}/{inventory.MaxHp})");
                    if (hud != null) hud.ShowToast("Sơ cứu nhanh: +45 HP (-20,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 20,000đ cho dịch vụ sơ cứu nhanh.");
                }
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Mua Thuốc bổ (+35 HP, +25 TL) - 25,000đ", () =>
            {
                if (inventory == null) return;
                if (!inventory.SpendMoney(25000))
                {
                    drawer.SetMessage("Bạn chưa đủ 25,000đ để mua Thuốc bổ đâu ạ.");
                    return;
                }
                bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                {
                    id = "clinic_tonic",
                    displayName = "Thuốc bổ phòng khám",
                    description = "Hồi phục 35 HP và 25 Thể lực.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = 1,
                    healHp = 35,
                    restoreStamina = 25
                });
                if (!added)
                {
                    inventory.AddMoney(25000);
                    drawer.SetMessage("Túi đồ của bạn đang đầy rồi, hãy dùng bớt vật phẩm nhé!");
                    return;
                }
                drawer.SetMessage("Đây là Thuốc bổ phòng khám (+35 HP, +25 TL). Chúc bạn mau khỏe!");
                if (hud != null) hud.ShowToast("Đã mua Thuốc bổ (-25,000đ)");
            }));

            if (inventory != null && inventory.FindItem("coffee") != null)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Tặng cà phê", () =>
                {
                    if (inventory.ConsumeItemById("coffee"))
                    {
                        drawer.SetMessage("Ôi cảm ơn bạn nhiều nha! Trực ca bệnh viện có ly cà phê sữa đá là tỉnh cả người luôn!");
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
