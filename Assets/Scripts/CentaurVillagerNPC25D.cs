using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive Centaur NPC for Làng Nhân Mã ("Centaur Village").
/// Uses Assets/Resources/FantasiaCentaur/CentaurWalkSheet.png (8x4 row order: SW, SE, NE, NW).
/// Supports [E] dialogue (auto-hooks FriendshipSystem25D), optional gentle patrol,
/// and optional Steppe Potion Merchant shop using Fantasia Gold (G).
/// </summary>
[DisallowMultipleComponent]
public class CentaurVillagerNPC25D : MonoBehaviour
{
    public enum RoleMode
    {
        Villager = 0,
        GateGuard = 1,
        Elder = 2,
        Merchant = 3
    }

    private struct Offer
    {
        public string id;
        public string name;
        public string desc;
        public int goldCost;
        public int healHp;
        public int restoreMp;
        public int restoreStamina;
        public int restoreHunger;
    }

    private static readonly Offer[] MerchantOffers =
    {
        new Offer { id = "hp_potion_small",  name = "Bình máu nhỏ",       desc = "Hồi 40 HP",                 goldCost = 12, healHp = 40 },
        new Offer { id = "hp_potion_medium", name = "Bình máu vừa",       desc = "Hồi 95 HP",                 goldCost = 28, healHp = 95 },
        new Offer { id = "stamina_potion",   name = "Thuốc thảo nguyên",  desc = "Hồi 60 Thể lực & 30 Đói",   goldCost = 18, restoreStamina = 60, restoreHunger = 30 },
        new Offer { id = "hp_potion_large",  name = "Bình máu lớn",       desc = "Hồi 180 HP",                goldCost = 55, healHp = 180 },
    };

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;

    [SerializeField] private string npcName = "Chiến Binh Nhân Mã";
    [SerializeField] private string promptLabel = "[E] Chiến Binh Nhân Mã";
    [SerializeField] private RoleMode roleMode = RoleMode.Villager;
    [SerializeField] private float interactRadius = 1.65f;
    [SerializeField] private string[] dialogueLines;
    [SerializeField] private Vector2[] patrolWaypoints;
    [SerializeField] private float patrolSpeed = 1.15f;

    private Sprite[] _walkSW;
    private Sprite[] _walkSE;
    private Sprite[] _walkNE;
    private Sprite[] _walkNW;

    private int _facing; // 0=SW, 1=SE, 2=NE, 3=NW (matches CentaurWalkSheet.png row order!)
    private float _walkTimer;
    private int _patrolIdx;
    private float _pauseTimer;
    private int _lineIdx;
    private bool _inRange;

    public string NpcName => npcName;
    public RoleMode Role => roleMode;

    public void Configure(
        string displayName,
        string prompt,
        RoleMode mode,
        int defaultFacing,
        Color tint,
        Sprite[] wSW, Sprite[] wSE, Sprite[] wNE, Sprite[] wNW,
        Transform player,
        PlayerInventoryStatus25D inv,
        GameHUD25D gameHud,
        string[] lines,
        Vector2[] waypoints = null)
    {
        npcName = displayName;
        promptLabel = prompt;
        roleMode = mode;
        _facing = Mathf.Clamp(defaultFacing, 0, 3);
        _walkSW = wSW; _walkSE = wSE; _walkNE = wNE; _walkNW = wNW;
        playerTransform = player;
        inventory = inv;
        hud = gameHud;
        dialogueLines = lines;
        patrolWaypoints = waypoints;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = tint;
            ApplyFrame(0);
        }
        UpdateDepthSort();
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        UpdateDepthSort();
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
        {
            _inRange = false;
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        float dt = Time.deltaTime;
        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        float distP = Vector2.Distance(pos, pPos);
        _inRange = distP <= interactRadius;

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        // Gentle patrol when idle & player is not talking to this centaur
        Vector2 moveDir = Vector2.zero;
        if (!drawerOpen && !_inRange && patrolWaypoints != null && patrolWaypoints.Length >= 2)
        {
            if (_pauseTimer > 0f)
            {
                _pauseTimer -= dt;
            }
            else
            {
                Vector2 target = patrolWaypoints[_patrolIdx % patrolWaypoints.Length];
                Vector2 toT = target - pos;
                if (toT.magnitude < 0.14f)
                {
                    _patrolIdx = (_patrolIdx + 1) % patrolWaypoints.Length;
                    _pauseTimer = Random.Range(1.0f, 2.2f);
                }
                else
                {
                    moveDir = toT.normalized;
                    pos += moveDir * (patrolSpeed * dt);
                    transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                }
            }
        }
        else if (_inRange)
        {
            SetFacingFromVector(pPos - pos);
        }

        UpdateDepthSort();
        UpdateAnim(moveDir, dt);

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
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIdx % dialogueLines.Length])
            : "Chào mừng lữ khách đến với Làng Nhân Mã!";

        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Trò chuyện tiếp", () => AdvanceLine(drawer), primary: true)
        };

        if (roleMode == RoleMode.Merchant)
        {
            for (int i = 0; i < MerchantOffers.Length; i++)
            {
                Offer offer = MerchantOffers[i];
                actions.Add(new NPCDrawer25D.DrawerAction(
                    $"Mua {offer.name} ({offer.goldCost} G)",
                    () => TryBuy(offer, drawer)));
            }
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Rời đi", () => drawer.Close(this)));
        Sprite portrait = (_walkSW != null && _walkSW.Length > 0) ? _walkSW[0] : (spriteRenderer != null ? spriteRenderer.sprite : null);
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void TryBuy(Offer o, NPCDrawer25D drawer)
    {
        if (inventory == null) return;
        if (!inventory.SpendGold(o.goldCost))
        {
            string warn = $"Không đủ {o.goldCost} G! (Hiện có: {inventory.FantasiaGold:N0} G)";
            drawer.SetMessage(warn);
            if (hud != null) hud.ShowToast(warn);
            return;
        }
        var item = new PlayerInventoryStatus25D.InventoryItem
        {
            id = o.id,
            displayName = o.name,
            description = o.desc,
            category = PlayerInventoryStatus25D.ItemCategory.Consumable,
            quantity = 1,
            healHp = o.healHp,
            restoreStamina = o.restoreStamina,
            restoreHunger = o.restoreHunger,
            icon = EquipmentCatalog25D.LoadIcon(o.id)
        };
        if (!inventory.AddItem(item))
        {
            inventory.AddGold(o.goldCost);
            string full = $"Túi đồ đã đầy ({inventory.Items.Count}/{inventory.MaxSlots})!";
            drawer.SetMessage(full);
            if (hud != null) hud.ShowToast(full);
            return;
        }
        GameAudioManager25D.PlayCoin();
        string ok = $"Đã mua {o.name} (-{o.goldCost} G)! Nhấn [I] hoặc gán phím [Z] để dùng.";
        drawer.SetMessage(ok);
        if (hud != null) hud.ShowToast(ok);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIdx = (_lineIdx + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIdx]));
    }

    private static string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        return (colon > 0 && colon < 36) ? line.Substring(colon + 1).Trim() : line;
    }

    private void SetFacingFromVector(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        // CentaurWalkSheet row order: 0=SW, 1=SE, 2=NE, 3=NW
        if (dir.y >= 0f) _facing = dir.x >= 0f ? 2 : 3;
        else _facing = dir.x >= 0f ? 1 : 0;
    }

    private Sprite[] GetRow(int face)
    {
        return face == 0 ? _walkSW : (face == 1 ? _walkSE : (face == 2 ? _walkNE : _walkNW));
    }

    private void ApplyFrame(int idx)
    {
        if (spriteRenderer == null) return;
        Sprite[] row = GetRow(_facing);
        if (row != null && row.Length > 0 && row[idx % row.Length] != null)
            spriteRenderer.sprite = row[idx % row.Length];
    }

    private void UpdateAnim(Vector2 moveDir, float dt)
    {
        if (moveDir.sqrMagnitude > 0.0001f)
        {
            SetFacingFromVector(moveDir);
            _walkTimer += dt * 9.5f;
            ApplyFrame(Mathf.FloorToInt(_walkTimer));
        }
        else
        {
            _walkTimer = 0f;
            ApplyFrame(0);
        }
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
    }
}
