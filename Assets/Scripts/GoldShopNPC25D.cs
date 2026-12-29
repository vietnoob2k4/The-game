using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Gold Shop owner NPC inside Tiệm Vàng.
/// Exchanges Fantasia Gold (G) <-> Real-world VNĐ (đ) via the animated NPCDrawer25D panel.
/// </summary>
[DisallowMultipleComponent]
public class GoldShopNPC25D : MonoBehaviour
{
    public static event System.Action<int> OnAnyGoldPurchased;

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.3f)] private float interactRadius = 1.65f;

    [Header("Exchange Rates")]
    [SerializeField] private int sellGoldAmount = 1;
    [SerializeField] private int sellGoldVndPayout = 500000;
    [SerializeField] private int buyGoldCostVnd = 500000;
    [SerializeField] private int buyGoldAmount = 1;

    [Header("Dialogue")]
    [SerializeField] private string promptLabel = "[E] Chủ tiệm vàng";
    [SerializeField] private string[] dialogueLines =
    {
        "Chủ tiệm vàng: Chào em! Hôm nay muốn quy đổi tiền Fantasia (G) sang tiền mặt không?",
        "Chủ tiệm vàng: Tỉ giá tại tiệm chị cố định: 1 G (Fantasia) = 500,000đ nhé!",
        "Chủ tiệm vàng: Cứ mang vàng từ bên Fantasia về đây, chị thu mua hết."
    };

    private bool _inRange;
    private int _lineIndex;
    private Texture2D _pillBg;
    private GUIStyle _pillStyle;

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
            : "Chào em!";

        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction($"Đổi {sellGoldAmount} G → +{sellGoldVndPayout:N0}đ", () =>
            {
                if (inventory != null && inventory.SpendGold(sellGoldAmount))
                {
                    inventory.AddMoney(sellGoldVndPayout);
                    drawer.SetMessage($"Giao dịch xong! Đã đổi {sellGoldAmount} G lấy {sellGoldVndPayout:N0}đ. Hiện có: {inventory.FantasiaGold:N0} G • {inventory.Money:N0}đ");
                    if (hud != null) hud.ShowToast($"Đổi {sellGoldAmount} G • +{sellGoldVndPayout:N0}đ");
                }
                else
                {
                    drawer.SetMessage($"Em chưa đủ {sellGoldAmount} G để quy đổi. Hãy vào rừng Fantasia săn sói kiếm vàng nhé!");
                }
            }, primary: true),

            new NPCDrawer25D.DrawerAction($"Đổi {sellGoldAmount * 5} G → +{sellGoldVndPayout * 5:N0}đ", () =>
            {
                int amt = sellGoldAmount * 5;
                int pay = sellGoldVndPayout * 5;
                if (inventory != null && inventory.SpendGold(amt))
                {
                    inventory.AddMoney(pay);
                    drawer.SetMessage($"Tuyệt vời! Đã đổi {amt} G lấy {pay:N0}đ. Hiện có: {inventory.FantasiaGold:N0} G • {inventory.Money:N0}đ");
                    if (hud != null) hud.ShowToast($"Đổi {amt} G • +{pay:N0}đ");
                }
                else
                {
                    drawer.SetMessage($"Em chưa đủ {amt} G rồi.");
                }
            }),

            new NPCDrawer25D.DrawerAction($"Mua {buyGoldAmount} G (-{buyGoldCostVnd:N0}đ)", () =>
            {
                if (inventory != null && inventory.SpendMoney(buyGoldCostVnd))
                {
                    inventory.AddGold(buyGoldAmount);
                    drawer.SetMessage($"Đã mua {buyGoldAmount} G bằng {buyGoldCostVnd:N0}đ. Hiện có: {inventory.FantasiaGold:N0} G • {inventory.Money:N0}đ");
                    if (hud != null) hud.ShowToast($"Mua {buyGoldAmount} G • -{buyGoldCostVnd:N0}đ");
                    OnAnyGoldPurchased?.Invoke(buyGoldAmount);
                }
                else
                {
                    drawer.SetMessage($"Em cần {buyGoldCostVnd:N0}đ để mua {buyGoldAmount} G.");
                }
            }),

            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = spriteRenderer != null ? spriteRenderer.sprite : null;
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
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }
    }

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
