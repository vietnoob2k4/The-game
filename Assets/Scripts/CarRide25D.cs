using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Singleton drivable Black Muscle Car belonging to the main character.
/// Strictly ONE black car exists across all modern city streets.
/// Players can approach, press [E] / tap to get in, drive seamlessly across
/// Neighborhood &lt;-&gt; Street &lt;-&gt; GymStreet &lt;-&gt; Park &lt;-&gt; EastStreet, and park anywhere.
/// </summary>
[DisallowMultipleComponent]
public class CarRide25D : MonoBehaviour
{
    public const string DynamicObstacleKey = "player_black_car";
    public const float DefaultCarScale = 1.725f;
    public const string ObjectName = "PlayerBlackCar";

    // Ground-plane tire-to-bumper footprint measured directly from car_* sprites at DefaultCarScale (1.725f)
    // Relative to pivot (0.5, 0.22): SE/NW run parallel to the gx road axis; SW/NE run along gy.
    public const float CarFootprintOffsetParallel = -0.465f;
    public const float CarFootprintHalfParallel = 1.285f;
    public const float CarFootprintOffsetCross = -0.60f;
    public const float CarFootprintHalfCross = 0.65f;

    public static CarRide25D Instance { get; private set; }

    private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

    [Header("References")]
    [SerializeField] private SpriteRenderer carRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private SpriteRenderer playerRenderer;
    [SerializeField] private PlayerMover25D playerMover;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private ModularCityMap25D cityMap;
    [SerializeField] private GameHUD25D hud;

    [Header("Tuning")]
    [SerializeField, Min(0.3f)] private float interactRadius = 1.85f;
    [SerializeField] private float driveSpeed = 6.8f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private PlayerSpriteAnimator25D.FacingDirection facing = PlayerSpriteAnimator25D.FacingDirection.SE;

    private Sprite _spriteSW;
    private Sprite _spriteSE;
    private Sprite _spriteNW;
    private Sprite _spriteNE;

    private bool _isDriving;
    private bool _inRange;
    private Vector3 _visualBaseLocalPos;

    public bool IsDriving => _isDriving;
    public float DriveSpeed => driveSpeed;

    public static void GetFootprintOffsetsForFacing(
        PlayerSpriteAnimator25D.FacingDirection dir,
        out float offsetX,
        out float halfX,
        out float offsetY,
        out float halfY)
    {
        if (dir == PlayerSpriteAnimator25D.FacingDirection.SW ||
            dir == PlayerSpriteAnimator25D.FacingDirection.NE)
        {
            offsetX = CarFootprintOffsetCross;
            halfX = CarFootprintHalfCross;
            offsetY = CarFootprintOffsetParallel;
            halfY = CarFootprintHalfParallel;
        }
        else
        {
            offsetX = CarFootprintOffsetParallel;
            halfX = CarFootprintHalfParallel;
            offsetY = CarFootprintOffsetCross;
            halfY = CarFootprintHalfCross;
        }
    }

    public void GetFootprintOffsets(out float offsetX, out float halfX, out float offsetY, out float halfY)
    {
        GetFootprintOffsetsForFacing(facing, out offsetX, out halfX, out offsetY, out halfY);
    }

    /// <summary>
    /// Loads a crisp isometric car sprite from Resources/Vehicles/car_{color}_{dir}.png.
    /// Pivot (0.5, 0.22) aligns cleanly to the center of the car tires.
    /// </summary>
    public static Sprite LoadCarSprite(string color, string dir)
    {
        string key = $"car_{color}_{dir}";
        if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        Texture2D tex = Resources.Load<Texture2D>($"Vehicles/{key}");
        if (tex == null) return null;

        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Sprite s = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.22f),
            100f,
            0,
            SpriteMeshType.FullRect
        );
        s.name = key;
        SpriteCache[key] = s;
        return s;
    }

    /// <summary>
    /// Spawns the single player-owned Black Muscle Car on StreetRoot if it does not already exist.
    /// Guarantees strictly ONE black car in the entire scene.
    /// </summary>
    public static CarRide25D EnsureSingletonOnStreet(ModularCityMap25D streetMap, Material spriteMaterial)
    {
        if (streetMap == null) return Instance;
        if (Instance != null) return Instance;

        CarRide25D existing = FindAnyObjectByType<CarRide25D>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            existing.transform.localScale = Vector3.one * DefaultCarScale;
            existing.interactRadius = Mathf.Max(existing.interactRadius, 1.85f);
            // Relocate legacy sidewalk-parked PlayerBlackCar onto the asphalt roadway curb lane
            if (!existing._isDriving && existing.transform.parent == streetMap.transform)
            {
                Vector2 g = streetMap.LocalToGrid(new Vector2(existing.transform.localPosition.x, existing.transform.localPosition.y));
                if (g.y < 6.4f)
                {
                    Vector2 roadPos = streetMap.GridToLocal(7.90f, 7.05f);
                    existing.transform.localPosition = new Vector3(roadPos.x, roadPos.y, 0f);
                    existing.facing = PlayerSpriteAnimator25D.FacingDirection.SE;
                    existing.ApplyCarSprite();
                }
            }
            existing.UpdateDepthSort();
            if (!existing._isDriving) existing.UpdateCarObstacle();
            return existing;
        }

        Transform existingChild = streetMap.transform.Find(ObjectName);
        if (existingChild != null)
        {
            CarRide25D existingComp = existingChild.GetComponent<CarRide25D>();
            if (existingComp == null) existingComp = existingChild.gameObject.AddComponent<CarRide25D>();
            existingComp.cityMap = streetMap;
            existingChild.localScale = Vector3.one * DefaultCarScale;
            existingComp.interactRadius = Mathf.Max(existingComp.interactRadius, 1.85f);
            Vector2 g = streetMap.LocalToGrid(new Vector2(existingChild.localPosition.x, existingChild.localPosition.y));
            if (!existingComp._isDriving && g.y < 6.4f)
            {
                Vector2 roadPos = streetMap.GridToLocal(7.90f, 7.05f);
                existingChild.localPosition = new Vector3(roadPos.x, roadPos.y, 0f);
                existingComp.facing = PlayerSpriteAnimator25D.FacingDirection.SE;
                existingComp.ApplyCarSprite();
            }
            existingComp.UpdateDepthSort();
            if (!existingComp._isDriving) existingComp.UpdateCarObstacle();
            Instance = existingComp;
            return existingComp;
        }

        GameObject go = new GameObject(ObjectName);
        go.transform.SetParent(streetMap.transform, false);
        // Parked strictly parallel ON Street upper asphalt roadway curb lane (SE), clear of crosswalks, props & NPCs
        Vector2 spawnLocal = streetMap.GridToLocal(7.90f, 7.05f);
        go.transform.localPosition = new Vector3(spawnLocal.x, spawnLocal.y, 0f);
        go.transform.localScale = Vector3.one * DefaultCarScale;

        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(go.transform, false);
        SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;

        CarRide25D car = go.AddComponent<CarRide25D>();
        car.carRenderer = sr;
        car.cityMap = streetMap;
        car.facing = PlayerSpriteAnimator25D.FacingDirection.SE;
        car.LoadSprites();
        car.ApplyCarSprite();
        car.UpdateDepthSort();
        car.UpdateCarObstacle();
        Instance = car;
        return car;
    }

    public void MoveWithPlayerToZone(
        Transform newRoot,
        float newScale,
        PlayerSpriteAnimator25D.FacingDirection newFacing,
        ModularCityMap25D newCityMap)
    {
        if (!_isDriving) return;
        if (cityMap != null) cityMap.ClearDynamicObstacle(DynamicObstacleKey);
        cityMap = newCityMap;

        if (newRoot != null)
        {
            transform.SetParent(newRoot, false);
        }
        transform.localPosition = playerTransform != null ? playerTransform.localPosition : Vector3.zero;
        transform.localScale = Vector3.one * newScale;
        facing = newFacing;
        ApplyCarSprite();
        UpdateDepthSort();
    }

    public void SyncConnectedCityZone(Transform newRoot, ModularCityMap25D newCityMap)
    {
        if (!_isDriving) return;
        if (cityMap != null) cityMap.ClearDynamicObstacle(DynamicObstacleKey);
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
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (carRenderer == null)
        {
            carRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        if (carRenderer != null)
        {
            _visualBaseLocalPos = carRenderer.transform.localPosition;
        }
        transform.localScale = Vector3.one * DefaultCarScale;
        interactRadius = Mathf.Max(interactRadius, 1.85f);
        LoadSprites();
        ResolveSceneReferences();
        ApplyCarSprite();
        UpdateDepthSort();
        UpdateCarObstacle();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            if (cityMap != null) cityMap.ClearDynamicObstacle(DynamicObstacleKey);
            Instance = null;
        }
    }

    private void LoadSprites()
    {
        _spriteSW = LoadCarSprite("black", "sw");
        _spriteSE = LoadCarSprite("black", "se");
        _spriteNW = LoadCarSprite("black", "nw");
        _spriteNE = LoadCarSprite("black", "ne");
    }

    private void ResolveSceneReferences()
    {
        if (playerMover == null) playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (playerTransform == null && playerMover != null) playerTransform = playerMover.transform;
        if (playerRenderer == null && playerTransform != null) playerRenderer = playerTransform.GetComponentInChildren<SpriteRenderer>(true);
        if (playerAnimator == null && playerTransform != null) playerAnimator = playerTransform.GetComponentInChildren<PlayerSpriteAnimator25D>(true);
        if (cityMap == null) cityMap = GetComponentInParent<ModularCityMap25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        if (playerTransform == null || playerMover == null)
        {
            ResolveSceneReferences();
            if (playerTransform == null) return;
        }

        if (!gameObject.activeInHierarchy)
        {
            _inRange = false;
            return;
        }

        if (_isDriving)
        {
            // Keep car locked to player while driving
            transform.localPosition = playerTransform.localPosition;
            UpdateDrivingFacing();
            ApplyCarSprite();
            UpdateDepthSort();
            UpdateEngineBob();

            if (hud == null || !hud.IsAnyPanelOpen)
            {
                InteractionMenu25D.EnsureInstance(hud).Register(this, "Xuống xe ô tô", ExitCar);
            }
            return;
        }

        // Reset suspension bob when parked
        if (carRenderer != null && carRenderer.transform != transform)
        {
            carRenderer.transform.localPosition = _visualBaseLocalPos;
        }

        // Do not offer to enter car while already riding the motorcycle
        MotorcycleRide25D moto = FindAnyObjectByType<MotorcycleRide25D>(FindObjectsInactive.Include);
        if (moto != null && moto.IsRiding)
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
            InteractionMenu25D.EnsureInstance(hud).Register(this, "Lên xe ô tô đen", EnterCar);
        }
    }

    private void EnterCar()
    {
        ResolveSceneReferences();
        MotorcycleRide25D moto = FindAnyObjectByType<MotorcycleRide25D>(FindObjectsInactive.Include);
        if (moto != null && moto.IsRiding) return;

        if (playerTransform != null && playerTransform.parent != transform.parent &&
            ModernCityWorld25D.Instance != null &&
            ModernCityWorld25D.Instance.TryGetSegmentByRoot(transform.parent, out ModernCityWorld25D.SegmentInfo carSeg))
        {
            ZoneTransitionManager25D zm = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
            if (zm != null) zm.SwitchConnectedCityZoneSilently(carSeg.zone);
        }

        _isDriving = true;
        _inRange = false;
        if (cityMap != null) cityMap.ClearDynamicObstacle(DynamicObstacleKey);
        if (playerRenderer != null) playerRenderer.enabled = false;
        if (playerAnimator != null) playerAnimator.SetWeaponVisualHidden(true);
        if (playerMover != null) playerMover.SetRidingMode(true, driveSpeed);

        playerTransform.localPosition = transform.localPosition;
        ApplyCarSprite();
        UpdateDepthSort();
        GameAudioManager25D.PlayVehicleMount();
        if (hud != null) hud.ShowToast("Đang lái ô tô đen — Nhấn [E] để xuống xe");
    }

    private void ExitCar()
    {
        _isDriving = false;
        GameAudioManager25D.PlayVehicleMount();
        if (carRenderer != null && carRenderer.transform != transform)
        {
            carRenderer.transform.localPosition = _visualBaseLocalPos;
        }
        UpdateCarObstacle();

        // Pick a clean walkable spot right outside the enlarged 1.5x car footprint
        Vector2[] offsets =
        {
            new Vector2(0.0f, -0.65f),
            new Vector2(-0.55f, -0.62f),
            new Vector2(0.55f, -0.62f),
            new Vector2(-1.45f, -0.10f),
            new Vector2(1.45f, 0.10f),
            new Vector2(0.0f, 1.25f),
            new Vector2(-1.60f, 0.70f),
            new Vector2(1.60f, 0.70f),
            new Vector2(0.0f, -1.05f),
        };
        Vector2 carPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 exitPos = carPos;
        foreach (Vector2 off in offsets)
        {
            Vector2 cand = carPos + off;
            if (cityMap == null || ModernCityWorld25D.IsWalkableLocal(cityMap, cand))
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

        ApplyCarSprite();
        UpdateDepthSort();
        if (hud != null) hud.ShowToast("Đã xuống xe ô tô");
    }

    private void UpdateDrivingFacing()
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

    private void UpdateEngineBob()
    {
        if (carRenderer == null || carRenderer.transform == transform) return;
        float bob = Mathf.Sin(Time.time * 28f) * 0.008f;
        carRenderer.transform.localPosition = _visualBaseLocalPos + new Vector3(0f, bob, 0f);
    }

    private void ApplyCarSprite()
    {
        if (carRenderer == null) return;
        Sprite s;
        switch (facing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SE: s = _spriteSE; break;
            case PlayerSpriteAnimator25D.FacingDirection.SW: s = _spriteSW; break;
            case PlayerSpriteAnimator25D.FacingDirection.NE: s = _spriteNE; break;
            default: s = _spriteNW; break;
        }
        if (s != null && carRenderer.sprite != s)
        {
            carRenderer.sprite = s;
        }
    }

    private void UpdateDepthSort()
    {
        if (carRenderer == null) return;
        int sortOffset = ModernCityWorld25D.GetSortOrderOffset(transform.parent);
        if (sortOffset == 0 && cityMap != null && cityMap.transform == transform.parent)
        {
            sortOffset = cityMap.ConnectedSortOrderOffset;
        }
        carRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale) + sortOffset;
    }

    private void UpdateCarObstacle()
    {
        if (cityMap != null)
        {
            GetFootprintOffsets(out float ox, out float hx, out float oy, out float hy);
            cityMap.SetDynamicObstacleRectLocal(
                DynamicObstacleKey,
                new Vector2(transform.localPosition.x, transform.localPosition.y),
                ox, hx, oy, hy);
        }
    }
}
