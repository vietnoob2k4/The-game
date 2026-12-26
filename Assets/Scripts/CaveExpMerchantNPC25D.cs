using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Elf Merchant NPC standing inside the Fantasia Cave entrance.
/// Allows buying XP Potions with Fantasia Gold (G) to immediately gain EXP and level up.
/// </summary>
[DisallowMultipleComponent]
public class CaveExpMerchantNPC25D : MonoBehaviour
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
    [SerializeField, Min(0.3f)] private float interactRadius = 1.25f;

    [Header("Dialogue")]
    [SerializeField] private string promptLabel = "[E] Nữ kiếm sĩ Elf";
    [SerializeField] private string[] dialogueLines =
    {
        "Nữ kiếm sĩ Elf: Chào lữ khách! Nơi hang động cổ đại này chứa đầy tinh hoa pha lê.",
        "Nữ kiếm sĩ Elf: Nếu muốn mạnh lên nhanh chóng, ta có vài lọ thuốc tăng kinh nghiệm (EXP) đây.",
        "Nữ kiếm sĩ Elf: Chỉ cần trả bằng Vàng Fantasia (G), uống vào sẽ hấp thụ kinh nghiệm ngay lập tức!"
    };

    private bool _inRange;
    private int _lineIndex;

    private struct PotionOffer
    {
        public string name;
        public int expGain;
        public int priceGold;

        public PotionOffer(string name, int expGain, int priceGold)
        {
            this.name = name;
            this.expGain = expGain;
            this.priceGold = priceGold;
        }
    }

    private static readonly PotionOffer[] Offers =
    {
        new PotionOffer("Thuốc EXP Nhỏ", 50, 30),
        new PotionOffer("Thuốc EXP Trung", 150, 75),
        new PotionOffer("Thuốc EXP Cổ Đại", 400, 180)
    };

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        UpdateDepthSort();
        if (spriteRenderer != null && idleSE != null) spriteRenderer.sprite = idleSE;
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
        else SetSprite(idleSE);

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
            : "Chào lữ khách!";

        var actions = new List<NPCDrawer25D.DrawerAction>();
        for (int i = 0; i < Offers.Length; i++)
        {
            PotionOffer offer = Offers[i];
            actions.Add(new NPCDrawer25D.DrawerAction(
                $"{offer.name} (+{offer.expGain} EXP • {offer.priceGold} G)",
                () => TryBuyPotion(drawer, offer),
                primary: i == 0
            ));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = idleSW != null ? idleSW : (idleSE != null ? idleSE : (spriteRenderer != null ? spriteRenderer.sprite : null));
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuyPotion(NPCDrawer25D drawer, PotionOffer offer)
    {
        if (inventory == null)
        {
            drawer.SetMessage("Chưa tìm thấy thông tin nhân vật.");
            return;
        }

        if (!inventory.SpendGold(offer.priceGold))
        {
            drawer.SetMessage($"Chưa đủ {offer.priceGold} G để mua {offer.name}. Hiện có: {inventory.FantasiaGold:N0} G.");
            return;
        }

        bool leveledUp = inventory.AddExpAndGold(offer.expGain, 0);
        string msg = leveledUp
            ? $"Đã uống {offer.name} (+{offer.expGain} EXP) — CHÚC MỪNG LÊN CẤP {inventory.Level}!"
            : $"Đã uống {offer.name}! Nhận ngay +{offer.expGain} EXP (Lv.{inventory.Level}: {inventory.Exp}/{inventory.ExpToNext}).";
        drawer.SetMessage(msg);
        if (hud != null)
        {
            hud.ShowToast(leveledUp ? $"LÊN CẤP {inventory.Level}! (+{offer.expGain} EXP)" : $"+{offer.expGain} EXP (-{offer.priceGold} G)");
        }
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
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale) + 20;
        }
    }
}
