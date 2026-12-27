using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Nightclub Bar NPCs:
/// - Bartender Luna: neon cocktails (+Stamina/+HP) & VIP Champagne item
/// - DJ Kai: cycles dynamic disco lighting modes (Neon Purple / Cyan Disco / Rainbow Party / Off)
/// </summary>
[DisallowMultipleComponent]
public class NightclubNPC25D : MonoBehaviour
{
    public enum StaffRole
    {
        Bartender,
        DJ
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
    [SerializeField] private NightclubLights25D clubLights;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.2f)] private float interactRadius = 1.10f;
    [SerializeField] private DefaultFacing defaultFacing = DefaultFacing.SE;
    [SerializeField] private StaffRole staffRole = StaffRole.Bartender;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;

    [SerializeField] private string promptLabel = "[E] Bartender Luna";
    [SerializeField] private string[] dialogueLines =
    {
        "Luna: Chào mừng đến Neon Club! Tối nay bạn muốn làm ly cocktail nào?"
    };

    private bool _inRange;
    private int _lineIndex;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (clubLights == null) clubLights = GetComponentInParent<NightclubLights25D>();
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
        if (clubLights == null) clubLights = GetComponentInParent<NightclubLights25D>();
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Quẩy hết mình tối nay nào!";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();

        if (staffRole == StaffRole.Bartender)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Cocktail Neon (-60,000đ)", () =>
            {
                if (inventory == null) return;
                if (!inventory.SpendMoney(60000))
                {
                    drawer.SetMessage("Bạn cần 60,000đ để gọi một ly Cocktail Neon nhé!");
                    return;
                }
                inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                {
                    id = "neon_cocktail_instant",
                    displayName = "Cocktail Neon",
                    description = "Đồ uống đặc trưng tại Quán Bar Vũ Trường. Hồi +35 HP và +80 Thể lực.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = 1,
                    healHp = 35,
                    restoreStamina = 80
                });
                drawer.SetMessage("Đây là ly Cocktail Neon phát sáng của bạn! (+35 HP, +80 TL trong túi [I])");
                if (hud != null) hud.ShowToast("Đã mua Cocktail Neon (-60,000đ)");
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Champagne VIP (-200,000đ)", () =>
            {
                if (inventory == null) return;
                if (!inventory.SpendMoney(200000))
                {
                    drawer.SetMessage("Bạn chưa đủ 200,000đ cho chai Champagne VIP rồi!");
                    return;
                }
                bool added = inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
                {
                    id = "vip_champagne",
                    displayName = "Champagne VIP",
                    description = "Rượu thượng hạng khu VIP. Hồi +70 HP, +100 Thể lực và +20 Đói.",
                    category = PlayerInventoryStatus25D.ItemCategory.Consumable,
                    quantity = 1,
                    healHp = 70,
                    restoreStamina = 100,
                    restoreHunger = 20
                });
                if (!added)
                {
                    inventory.AddMoney(200000);
                    drawer.SetMessage("Túi đồ đã đầy rồi, bạn dọn bớt ô trống nhé!");
                    return;
                }
                drawer.SetMessage("Chai Champagne VIP thượng hạng đây! Chúc bạn một đêm cực cháy!");
                if (hud != null) hud.ShowToast("Đã mua Champagne VIP (-200,000đ)");
            }));

            if (inventory != null && inventory.FindItem("coffee") != null)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Tặng cà phê", () =>
                {
                    if (inventory.ConsumeItemById("coffee"))
                    {
                        drawer.SetMessage("Ôi đúng thứ mình cần trước ca khuya luôn! Cảm ơn bạn nhiều nha!");
                        if (hud != null) hud.ShowToast($"Đã tặng Cà phê sữa đá cho {npcName}");
                    }
                }));
            }
        }
        else // DJ Kai
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Đổi hiệu ứng đèn sân khấu", () =>
            {
                if (clubLights == null) return;
                clubLights.CycleMode();
                drawer.SetMessage($"Lên nhạc! Đèn sân khấu vừa chuyển sang chế độ: [{clubLights.ModeLabel}]!");
                if (hud != null) hud.ShowToast($"DJ Kai: Đèn [{clubLights.ModeLabel}]");
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Bật Cầu Vồng Party!", () =>
            {
                if (clubLights == null) return;
                clubLights.SetMode(NightclubLights25D.LightMode.RainbowParty);
                drawer.SetMessage("Cháy hết mình nào!! Đèn Cầu Vồng Party đã bật full công suất!");
                if (hud != null) hud.ShowToast("DJ Kai: Cầu Vồng Party!");
            }));

            actions.Add(new NPCDrawer25D.DrawerAction("Tắt đèn quét", () =>
            {
                if (clubLights == null) return;
                clubLights.SetMode(NightclubLights25D.LightMode.Off);
                drawer.SetMessage("Okay, hạ đèn dịu lại cho bạn thư giãn chút nhé.");
            }));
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
