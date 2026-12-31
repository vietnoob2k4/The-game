using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player mount, drive in 4 isometric directions, and dismount the cruiser motorcycle on the street.
/// Updates a dynamic collision box on ApartmentWalkBounds25D wherever the bike is parked.
/// </summary>
[DisallowMultipleComponent]
public class MotorcycleRide25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer bikeRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private ApartmentWalkBounds25D streetBounds;
    [SerializeField] private ModularCityMap25D cityMap;
    [SerializeField] private GameHUD25D hud;

    [Header("Parked Sprites (4 directions)")]
    [SerializeField] private Sprite parkedSE;
    [SerializeField] private Sprite parkedSW;
    [SerializeField] private Sprite parkedNE;
    [SerializeField] private Sprite parkedNW;

    [Header("Mounted Rider+Bike Sprites (4 directions)")]
    [SerializeField] private Sprite mountedSE;
    [SerializeField] private Sprite mountedSW;
    [SerializeField] private Sprite mountedNE;
    [SerializeField] private Sprite mountedNW;

    [Header("Tuning")]
    [SerializeField, Min(0.2f)] private float interactRadius = 0.85f;
    [SerializeField] private float rideSpeed = 5.4f;
    [SerializeField] private int upgradeLevel;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private float tireCenterOffsetY = 0.16f;
    [SerializeField] private PlayerSpriteAnimator25D.FacingDirection facing = PlayerSpriteAnimator25D.FacingDirection.SE;

    public const float DefaultCityBikeScale = 0.25f;
    public const int MaxUpgradeLevel = 3;
    private static readonly int[] UpgradeCosts = { 120000, 250000, 450000 };

    private bool _isRiding;
    private bool _inRange;
    private GUIStyle _pillStyle;
    private Texture2D _pillBg;

    public bool IsRiding => _isRiding;
    public int UpgradeLevel => upgradeLevel;
    public float RideSpeed => rideSpeed;
    public int NextUpgradeCost => upgradeLevel < MaxUpgradeLevel ? UpgradeCosts[upgradeLevel] : 0;

    public bool TryUpgradeEngine(PlayerInventoryStatus25D inv, out string message)
    {
        if (upgradeLevel >= MaxUpgradeLevel)
        {
            message = "Động cơ xe máy của bạn đã độ tối đa (Cấp 3)!";
            return false;
        }
        int cost = UpgradeCosts[upgradeLevel];
        if (inv == null || !inv.SpendMoney(cost))
        {
            message = $"Bạn cần {cost:N0}đ để độ động cơ lên Cấp {upgradeLevel + 1}.";
            return false;
        }
        upgradeLevel++;
        rideSpeed = 5.4f + upgradeLevel * 0.8f;
        if (_isRiding && playerMover != null)
        {
            playerMover.SetRidingMode(true, rideSpeed);
        }
        message = $"Đã độ động cơ lên Cấp {upgradeLevel}! Tốc độ xe máy tăng lên {rideSpeed:0.0}.";
        return true;
    }

    public void MoveWithPlayerToZone(Transform newRoot, ApartmentWalkBounds25D newBounds, float newScale, PlayerSpriteAnimator25D.FacingDirection newFacing, ModularCityMap25D newCityMap = null)
    {
        if (!_isRiding) return;
        if (streetBounds != null) streetBounds.ClearDynamicObstacle();
        if (cityMap != null) cityMap.ClearDynamicObstacle();
        streetBounds = newBounds;
        cityMap = newCityMap;
        if (newRoot != null)
        {
            transform.SetParent(newRoot, false);
        }
        transform.localPosition = playerTransform != null ? playerTransform.localPosition : Vector3.zero;
        transform.localScale = Vector3.one * newScale;
        facing = newFacing;
        ApplyBikeSprite();
        UpdateDepthSort();
    }

    public void SyncConnectedCityZone(Transform newRoot, ModularCityMap25D newCityMap)
    {
        if (!_isRiding) return;
        if (streetBounds != null) streetBounds.ClearDynamicObstacle();
        if (cityMap != null) cityMap.ClearDynamicObstacle();
        streetBounds = null;
        cityMap = newCityMap;
        if (newRoot != null)
        {
            transform.SetParent(newRoot, false);
        }
        if (playerTransform != null)
        {
            transform.localPosition = playerTransform.localPosition;
        }
        UpdateDepthSort();
    }

    public void RefreshDepthSort() => UpdateDepthSort();

    private void Awake()
    {
        if (bikeRenderer == null) bikeRenderer = GetComponent<SpriteRenderer>();
        if (cityMap == null) cityMap = GetComponentInParent<ModularCityMap25D>();

        // Normalize legacy scene-baked NE facing (perpendicular to road) & oversized 0.40 scale
        // so the motorcycle parks parallel along the NW-SE boulevard facing SE and matches player scale.
        if (cityMap != null || (transform.parent != null && transform.parent.name == "StreetRoot"))
        {
            if (facing == PlayerSpriteAnimator25D.FacingDirection.NE)
            {
                facing = PlayerSpriteAnimator25D.FacingDirection.SE;
            }
            transform.localScale = Vector3.one * DefaultCityBikeScale;
            tireCenterOffsetY = 0.16f;
        }

        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.88f));
        _pillBg.Apply();
        ApplyBikeSprite();
        UpdateBikeObstacle();
        UpdateDepthSort();
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
    }

    private void Update()
    {
        if (playerTransform == null || !gameObject.activeInHierarchy)
        {
            _inRange = false;
            return;
        }

        if (_isRiding)
        {
            // Keep bike locked to player while driving
            transform.localPosition = playerTransform.localPosition;
            UpdateRidingFacing();
            ApplyBikeSprite();
            UpdateDepthSort();

            if (hud == null || !hud.IsAnyPanelOpen)
            {
                InteractionMenu25D.EnsureInstance(hud).Register(this, "Xuống xe máy", Dismount);
            }
            return;
        }

        if (CarRide25D.Instance != null && CarRide25D.Instance.IsDriving)
        {
            _inRange = false;
            return;
        }

        if (!ModernCityWorld25D.TryGetPlayerLocalInParent(transform.parent, playerTransform, out Vector2 playerInMyParent))
        {
            _inRange = false;
            return;
        }

        float dist = Vector2.Distance(
            playerInMyParent,
            new Vector2(transform.localPosition.x, transform.localPosition.y)
        );
        _inRange = dist <= interactRadius;

        if (_inRange && (hud == null || !hud.IsAnyPanelOpen))
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, "Lên xe máy", Mount);
        }
    }

    private void Mount()
    {
        if (playerTransform != null && playerTransform.parent != transform.parent &&
            ModernCityWorld25D.Instance != null &&
            ModernCityWorld25D.Instance.TryGetSegmentByRoot(transform.parent, out ModernCityWorld25D.SegmentInfo bikeSeg))
        {
            ZoneTransitionManager25D zm = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
            if (zm != null) zm.SwitchConnectedCityZoneSilently(bikeSeg.zone);
        }

        _isRiding = true;
        _inRange = false;
        if (streetBounds != null) streetBounds.ClearDynamicObstacle();
        if (cityMap != null) cityMap.ClearDynamicObstacle();
        if (playerRenderer != null) playerRenderer.enabled = false;
        if (playerAnimator != null) playerAnimator.SetWeaponVisualHidden(true);
        if (playerMover != null) playerMover.SetRidingMode(true, rideSpeed);

        if (cityMap != null) transform.localScale = Vector3.one * DefaultCityBikeScale;
        playerTransform.localPosition = transform.localPosition;
        ApplyBikeSprite();
        UpdateDepthSort();
        GameAudioManager25D.PlayVehicleMount();
        if (hud != null) hud.ShowToast("Đang lái xe máy — Nhấn [E] để xuống xe");
    }

    private void Dismount()
    {
        _isRiding = false;
        GameAudioManager25D.PlayVehicleMount();
        UpdateBikeObstacle();

        // Pick a clean walkable dismount spot beside the motorcycle
        Vector2[] offsets =
        {
            new Vector2(0.0f, -0.45f),
            new Vector2(-0.55f, -0.25f),
            new Vector2(0.55f, -0.25f),
            new Vector2(0.0f, 0.45f),
        };
        Vector2 bikePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 exitPos = bikePos;
        foreach (Vector2 off in offsets)
        {
            Vector2 cand = bikePos + off;
            if (cityMap != null ? ModernCityWorld25D.IsWalkableLocal(cityMap, cand) : (streetBounds == null || streetBounds.IsWalkableLocal(cand)))
            {
                exitPos = cand;
                break;
            }
        }

        playerTransform.localPosition = new Vector3(exitPos.x, exitPos.y, 0f);
        if (playerRenderer != null) playerRenderer.enabled = true;
        if (playerAnimator != null)
        {
            playerAnimator.SetWeaponVisualHidden(false);
            playerAnimator.SetFacing(facing);
        }
        if (playerMover != null)
        {
            playerMover.SetRidingMode(false, 2.6f);
            playerMover.UpdatePlaneDepthSort();
        }

        ApplyBikeSprite();
        UpdateDepthSort();
        if (hud != null) hud.ShowToast("Đã xuống xe");
    }

    private void UpdateRidingFacing()
    {
        float x = 0f, y = 0f;
        Vector2 touchMove = MobileControls25D.MoveInput;
        if (touchMove.sqrMagnitude > 0.01f)
        {
            x = touchMove.x;
            y = touchMove.y;
        }
        else
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
        }

        if (Mathf.Abs(x) < 0.01f && Mathf.Abs(y) < 0.01f) return;

        bool right = (facing == PlayerSpriteAnimator25D.FacingDirection.SE || facing == PlayerSpriteAnimator25D.FacingDirection.NE);
        bool back = (facing == PlayerSpriteAnimator25D.FacingDirection.NE || facing == PlayerSpriteAnimator25D.FacingDirection.NW);
        if (Mathf.Abs(x) > 0.01f) right = x > 0f;
        if (Mathf.Abs(y) > 0.01f) back = y > 0f;

        facing = back
            ? (right ? PlayerSpriteAnimator25D.FacingDirection.NE : PlayerSpriteAnimator25D.FacingDirection.NW)
            : (right ? PlayerSpriteAnimator25D.FacingDirection.SE : PlayerSpriteAnimator25D.FacingDirection.SW);
    }

    private void ApplyBikeSprite()
    {
        if (bikeRenderer == null) return;
        Sprite s;
        switch (facing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SE: s = _isRiding ? mountedSE : parkedSE; break;
            case PlayerSpriteAnimator25D.FacingDirection.SW: s = _isRiding ? mountedSW : parkedSW; break;
            case PlayerSpriteAnimator25D.FacingDirection.NE: s = _isRiding ? mountedNE : parkedNE; break;
            default: s = _isRiding ? mountedNW : parkedNW; break;
        }
        if (s != null && bikeRenderer.sprite != s)
        {
            bikeRenderer.sprite = s;
        }
    }

    private void UpdateDepthSort()
    {
        if (bikeRenderer == null) return;
        bikeRenderer.sortingOrder = -Mathf.RoundToInt((transform.localPosition.y + tireCenterOffsetY) * sortScale)
            + ModernCityWorld25D.GetSortOrderOffset(transform.parent);
    }

    private void UpdateBikeObstacle()
    {
        if (cityMap != null)
        {
            cityMap.SetDynamicObstacleLocal(new Vector2(transform.localPosition.x, transform.localPosition.y), 0.50f, 0.35f);
            return;
        }
        if (streetBounds == null) return;
        // Convert current bike bottom-center local position back to pixel coords for dynamic obstacle
        float px = 1344f * 0.5f + transform.localPosition.x * 100f;
        float py = 756f * 0.5f - transform.localPosition.y * 100f;
        bool alongNE = (facing == PlayerSpriteAnimator25D.FacingDirection.NE || facing == PlayerSpriteAnimator25D.FacingDirection.SW);
        Vector2[] poly = alongNE
            ? new[] { new Vector2(px - 52f, py - 24f), new Vector2(px + 38f, py - 68f), new Vector2(px + 56f, py - 42f), new Vector2(px - 34f, py + 4f) }
            : new[] { new Vector2(px - 38f, py - 68f), new Vector2(px + 52f, py - 24f), new Vector2(px + 34f, py + 4f), new Vector2(px - 56f, py - 42f) };
        streetBounds.SetDynamicObstaclePx(poly);
    }

    private void OnGUI()
    {
        // Mount/Dismount prompts are rendered by centralized Genshin-style InteractionMenu25D.
    }
}
