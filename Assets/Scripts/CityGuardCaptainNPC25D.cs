using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Captain of the medieval city guard standing before the Royal Castle in Fantasia City.
/// Press [E] to chat and train combat stats (ATK, DEF, Max HP, Max Stamina, EXP) using Fantasia Gold (G).
/// </summary>
[DisallowMultipleComponent]
public class CityGuardCaptainNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.4f)] private float interactRadius = 1.25f;

    [Header("Sprites (Idle per direction)")]
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;

    [Header("Dialogue")]
    [SerializeField] private string npcName = "Đội trưởng Lính gác";
    [SerializeField] private string promptLabel = "[E] Đội trưởng Lính gác";
    [SerializeField] private string[] dialogueLines =
    {
        "Đội trưởng Lính gác: Chào chiến binh! Muốn sống sót ở Fantasia và Đấu trường Hoàng gia, hãy rèn luyện cùng ta.",
        "Đội trưởng Lính gác: Phí huấn luyện thanh toán bằng Vàng Fantasia (G), đừng quên chuẩn bị thể lực trước khi tập nhé!",
        "Đội trưởng Lính gác: Ta luôn phụ trách thao luyện cho đội kỵ binh canh giữ lâu đài phía bắc."
    };

    private bool _inRange;
    private int _lineIndex;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (idleSW != null && spriteRenderer != null) spriteRenderer.sprite = idleSW;
        UpdateDepthSort();
    }

    private string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        return (colon > 0 && colon < 36) ? line.Substring(colon + 1).Trim() : line;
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

        if (dist <= interactRadius * 1.45f)
        {
            FaceDirection(diff);
        }
        else if (idleSW != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = idleSW;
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
        string goldInfo = inventory != null
            ? $"\n(Hiện có: {inventory.FantasiaGold:N0} G • Thể lực {inventory.Stamina}/{inventory.MaxStamina} • ATK {inventory.TotalAttack} • DEF {inventory.TotalDefense})"
            : "";
        string baseMsg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Sẵn sàng luyện tập chưa?";

        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Luyện kiếm (+2 ATK, +60 EXP • 60 G)", () =>
            {
                ExecuteTraining(drawer, 60, 15, 2, 0, 0, 0, 60, "Luyện kiếm cơ bản");
            }, primary: true),
            new NPCDrawer25D.DrawerAction("Rèn giáp (+1 DEF, +12 HP max • 75 G)", () =>
            {
                ExecuteTraining(drawer, 75, 15, 0, 1, 12, 0, 50, "Rèn phòng thủ giáp sĩ");
            }),
            new NPCDrawer25D.DrawerAction("Huấn luyện đặc biệt (+3 ATK, +2 DEF, +15 HP, +10 TL • 150 G)", () =>
            {
                ExecuteTraining(drawer, 150, 25, 3, 2, 15, 10, 140, "Huấn luyện đặc biệt");
            }),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = idleSE != null ? idleSE : (idleSW != null ? idleSW : (spriteRenderer != null ? spriteRenderer.sprite : null));
        drawer.Open(this, npcName, baseMsg + goldInfo, portrait, actions);
    }

    private void ExecuteTraining(
        NPCDrawer25D drawer,
        int goldCost,
        int staminaCost,
        int atkGain,
        int defGain,
        int maxHpGain,
        int maxStaminaGain,
        int expGain,
        string drillName)
    {
        if (inventory == null) return;
        bool ok = inventory.TrainWithGold(
            goldCost, staminaCost, atkGain, defGain, maxHpGain, maxStaminaGain, expGain,
            out bool leveledUp, out string failReason);

        if (!ok)
        {
            drawer.SetMessage(failReason);
            if (hud != null) hud.ShowToast(failReason);
            return;
        }

        string levelText = leveledUp ? " • LÊN CẤP!" : "";
        string summary = $"Hoàn thành {drillName}! (+{expGain} EXP{levelText})\nChỉ số hiện tại: ATK {inventory.TotalAttack} • DEF {inventory.TotalDefense} • HP {inventory.Hp}/{inventory.MaxHp} • TL {inventory.Stamina}/{inventory.MaxStamina} • Vàng {inventory.FantasiaGold:N0} G";
        drawer.SetMessage(summary);
        if (hud != null) hud.ShowToast($"Tập xong {drillName}!{levelText}");
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        string goldInfo = inventory != null
            ? $"\n(Hiện có: {inventory.FantasiaGold:N0} G • Thể lực {inventory.Stamina}/{inventory.MaxStamina} • ATK {inventory.TotalAttack} • DEF {inventory.TotalDefense})"
            : "";
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]) + goldInfo);
    }

    private void FaceDirection(Vector2 dir)
    {
        if (spriteRenderer == null || dir.sqrMagnitude < 0.0001f) return;
        Sprite s = dir.y >= 0f
            ? (dir.x >= 0f ? idleNE : idleNW)
            : (dir.x >= 0f ? idleSE : idleSW);
        if (s != null) spriteRenderer.sprite = s;
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }
    }
}
