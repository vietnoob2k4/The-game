using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive NPC that faces the player when nearby and opens the animated bottom
/// NPCDrawer25D slide-up panel with dialogue and custom action buttons (e.g., Gym training, Coffee gift).
/// </summary>
[DisallowMultipleComponent]
public class NeighborNPC25D : MonoBehaviour
{
    public enum ActionMode
    {
        CoffeeGift,
        GymServices,
        TalkOnly,
        GoToFantasia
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
    [SerializeField, Min(0.2f)] private float interactRadius = 0.85f;
    [SerializeField] private DefaultFacing defaultFacing = DefaultFacing.SE;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;

    [SerializeField] private string promptLabel = "[E] Hyori";
    [SerializeField] private ActionMode actionMode = ActionMode.CoffeeGift;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private bool returnToCityMode;
    [SerializeField] private string[] dialogueLines =
    {
        "Hyori: Chào em! Hôm nay lại thức khuya code à?",
        "Hyori: Nhớ đổ rác trước 8 giờ tối nhé!",
        "Hyori: Tối nay chị nấu bún bò, qua ăn thử không?"
    };

    private bool _inRange;
    private int _lineIndex;
    private GUIStyle _pillStyle;
    private Texture2D _pillBg;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();

        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.90f));
        _pillBg.Apply();
        UpdateDepthSort();
        SetIdleSprite(GetDefaultIdleSprite());
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
    }

    private string ExtractNpcName()
    {
        if (string.IsNullOrEmpty(promptLabel)) return name;
        return promptLabel.Replace("[E] ", "").Trim();
    }

    private string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        if (colon > 0 && colon < 32)
        {
            return line.Substring(colon + 1).Trim();
        }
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

        if (dist <= interactRadius * 1.4f)
        {
            FaceDirection(diff);
        }
        else
        {
            SetIdleSprite(GetDefaultIdleSprite());
        }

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
            {
                AdvanceLine(drawer);
            }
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
            : "Xin chào!";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();

        if (actionMode == ActionMode.GoToFantasia)
        {
            if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>();
            if (returnToCityMode)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Quay lại thành phố", () =>
                {
                    drawer.Close(this);
                    if (zoneManager != null) zoneManager.ReturnFromFantasiaToStreet();
                }, primary: true));
            }
            else
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Đi tới Fantasia", () =>
                {
                    drawer.Close(this);
                    if (zoneManager != null) zoneManager.GoToFantasiaForest();
                }, primary: true));
            }
        }
        else if (actionMode == ActionMode.GymServices)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Tập nhanh (-30,000đ)", () =>
            {
                if (inventory != null && inventory.TrainAtGym(30000, 1, 10))
                {
                    drawer.SetMessage("Tuyệt vời! Bạn đã tập xong một buổi chất lượng (+1 ATK, +10 Max Thể lực, hồi 15 HP).");
                    if (hud != null) hud.ShowToast("Tập gym xong: +1 ATK • +10 Max TL!");
                }
                else
                {
                    drawer.SetMessage("Bạn chưa đủ 30,000đ để đăng ký buổi tập nhanh rồi.");
                }
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Nước tăng lực (-15,000đ)", () =>
            {
                if (inventory != null && inventory.RestoreStaminaPaid(15000, 100))
                {
                    drawer.SetMessage("Đây, uống mát rồi quay lại tập tiếp nhé! (Hồi đầy Thể lực)");
                    if (hud != null) hud.ShowToast("Đã hồi đầy Thể lực (-15,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 15,000đ để mua nước tăng lực.");
                }
            }));
        }
        else if (actionMode == ActionMode.CoffeeGift && inventory != null && inventory.FindItem("coffee") != null)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Tặng cà phê", () =>
            {
                if (inventory.ConsumeItemById("coffee"))
                {
                    drawer.SetMessage("Ôi cảm ơn bạn nhiều nhé! Đúng lúc đang thèm cà phê sữa đá luôn!");
                    if (hud != null) hud.ShowToast($"Đã tặng Cà phê sữa đá cho {npcName}");
                }
                else
                {
                    drawer.SetMessage("Bạn hết cà phê sữa đá mất rồi.");
                }
            }, primary: true));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = idleSW != null ? idleSW : (idleSE != null ? idleSE : (spriteRenderer != null ? spriteRenderer.sprite : GetDefaultIdleSprite()));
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
        {
            SetIdleSprite(diff.x >= 0f ? idleNE : idleNW);
        }
        else
        {
            SetIdleSprite(diff.x >= 0f ? idleSE : idleSW);
        }
    }

    private void SetIdleSprite(Sprite s)
    {
        if (spriteRenderer != null && s != null && spriteRenderer.sprite != s)
        {
            spriteRenderer.sprite = s;
        }
    }

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
