using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Moves the main character with WASD / Arrow keys or tap/click on empty ground, and triggers
/// combat animations with J / Space / Mobile Attack = Unarmed Punch/Slash, K / Right Click = Melee Weapon Swing.
/// </summary>
[DisallowMultipleComponent]
public class PlayerMover25D : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 2.6f;
    [SerializeField] private float verticalSpeedScale = 0.58f;
    [SerializeField] private bool moveInLocalPlane = true;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private ApartmentWalkBounds25D walkBounds;
    [SerializeField] private MainHouseMap25D houseTileMap;
    [SerializeField] private HallwayMap25D hallwayTileMap;
    [SerializeField] private GymInteriorMap25D gymTileMap;
    [SerializeField] private HospitalInteriorMap25D hospitalTileMap;
    [SerializeField] private HospitalFloor2Map25D hospitalFloor2TileMap;
    [SerializeField] private BikeShopInteriorMap25D bikeShopTileMap;
    [SerializeField] private NightclubInteriorMap25D nightclubTileMap;
    [SerializeField] private CompanyOfficeMap25D officeTileMap;
    [SerializeField] private GroceryStoreMap25D groceryTileMap;
    [SerializeField] private ModularCityMap25D cityTileMap;
    [SerializeField] private ModernCityWorld25D modernCityWorld;
    [SerializeField] private FantasiaHouseMap25D fantasiaHouseTileMap;
    [SerializeField] private FantasiaCastleInteriorMap25D castleTileMap;
    [SerializeField] private FantasiaJapanMap25D japanTileMap;
    [SerializeField] private FantasiaJapanCastleMap25D japanCastleTileMap;
    [SerializeField] private FantasiaMikoShrineMap25D mikoShrineTileMap;
    [SerializeField] private FantasiaMikoHallMap25D mikoHallTileMap;
    [SerializeField] private FantasiaNinjaVillageMap25D ninjaTileMap;
    [SerializeField] private FantasiaNinjaCastleMap25D ninjaCastleTileMap;
    [SerializeField] private FantasiaVanXuanPalaceMap25D vanXuanPalaceTileMap;
    [SerializeField] private FantasiaSkeletonRealmMap25D skeletonTileMap;
    [SerializeField] private FantasiaSkeletonCastleMap25D skeletonCastleTileMap;
    [SerializeField] private FantasiaIceForestMap25D iceForestTileMap;
    [SerializeField] private FantasiaIceCityMap25D iceCityTileMap;
    [SerializeField] private FantasiaBrutalCityMap25D brutalCityTileMap;
    [SerializeField] private FantasiaBeachMap25D beachTileMap;
    [SerializeField] private FantasiaChinaMap25D chinaTileMap;
    [SerializeField] private FantasiaDesertMap25D desertTileMap;
    [SerializeField] private FantasiaPyramidInteriorMap25D pyramidInteriorTileMap;
    [SerializeField] private FantasiaAmazonMap25D amazonTileMap;
    [SerializeField] private FantasiaAmazonPyramidMap25D amazonPyramidTileMap;
    [SerializeField] private FantasiaMinotaurCaveMap25D minotaurCaveTileMap;
    [SerializeField] private FantasiaReserveVaultMap25D reserveVaultTileMap;
    [SerializeField] private FantasiaCaveMap25D caveTileMap;
    [SerializeField] private FantasiaCaveFloor2Map25D caveFloor2TileMap;
    [SerializeField] private FantasiaDemonRealmMap25D demonRealmTileMap;
    [SerializeField] private FantasiaForestMap25D fantasiaForestTileMap;
    [SerializeField] private FantasiaCityMap25D fantasiaCityTileMap;
    [SerializeField] private FantasiaGrandPlainsMap25D grandPlainsTileMap;
    [SerializeField] private FantasiaCentaurVillageMap25D centaurVillageTileMap;
    [SerializeField] private FantasiaArenaMap25D fantasiaArenaTileMap;
    [SerializeField] private FantasiaArenaKeepMap25D arenaKeepTileMap;
    [SerializeField] private FantasiaArenaBasementMap25D arenaBasementTileMap;
    [SerializeField] private FantasiaPrisonMap25D prisonTileMap;
    [SerializeField] private FantasiaPrisonBasementMap25D prisonBasementTileMap;
    [SerializeField] private FantasiaGardenMap25D gardenTileMap;
    [SerializeField] private FantasiaVanXuanMap25D vanXuanTileMap;
    [SerializeField] private FantasiaDragonCaveMap25D dragonCaveTileMap;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private PlayerSpriteAnimator25D spriteAnimator;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;

    private bool _isRiding;
    private bool _isSailing;
    private FantasiaBeachMap25D _sailingBeachMap;
    public bool IsRiding => _isRiding || _isSailing;
    public bool IsSailing => _isSailing;
    private float _baseMoveSpeed;
    private PlayerSkillSystem25D _skillSystem;
    private IWalkableMap25D _activeWalkableMap;

    // Tap/click-to-move destination state
    private bool _hasMoveTarget;
    private Vector2 _moveTargetLocal;
    private Transform _moveTargetParent;
    private float _moveStuckTimer;
    private float _moveAnimTime;
    private GameObject _moveMarkerGo;
    private SpriteRenderer _moveMarkerSr;
    private Texture2D _moveMarkerTex;
    private Sprite _moveMarkerSprite;
    private const float MoveArrivalDist = 0.08f;
    private const float MoveStuckTimeout = 0.28f;

    private void Awake()
    {
        _baseMoveSpeed = moveSpeed;
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        if (spriteAnimator == null)
        {
            spriteAnimator = GetComponent<PlayerSpriteAnimator25D>();
        }
        _skillSystem = GetComponent<PlayerSkillSystem25D>();
        RefreshActiveWalkableMap();
        UpdatePlaneDepthSort();
    }

    private void OnDestroy()
    {
        if (_moveMarkerGo != null) Destroy(_moveMarkerGo);
        if (_moveMarkerSprite != null) Destroy(_moveMarkerSprite);
        if (_moveMarkerTex != null) Destroy(_moveMarkerTex);
    }

    public void SetRidingMode(bool riding, float speed)
    {
        _isRiding = riding;
        ClearMoveTarget();
        if (riding) moveSpeed = speed;
        else if (!_isSailing) moveSpeed = _baseMoveSpeed > 0f ? _baseMoveSpeed : speed;
    }

    public void SetSailingMode(bool sailing, float speed, FantasiaBeachMap25D beachMap)
    {
        _isSailing = sailing;
        _sailingBeachMap = sailing ? beachMap : null;
        ClearMoveTarget();
        if (sailing) moveSpeed = speed;
        else if (!_isRiding) moveSpeed = _baseMoveSpeed > 0f ? _baseMoveSpeed : speed;
    }

    public void ClearMoveTarget()
    {
        _hasMoveTarget = false;
        _moveTargetParent = null;
        _moveStuckTimer = 0f;
        if (_moveMarkerGo != null && _moveMarkerGo.activeSelf)
            _moveMarkerGo.SetActive(false);
    }

    private void Update()
    {
        if (GameTitleMenu25D.IsOverlayOpen || (inventory != null && inventory.IsDead))
        {
            ClearMoveTarget();
            if (spriteAnimator != null) spriteAnimator.UpdateAnimation(Vector2.zero, 0f);
            return;
        }

        if (_hasMoveTarget && _moveTargetParent != transform.parent)
        {
            ClearMoveTarget();
        }

        CheckAttackInput();
        PollMovePointerInput();

        bool isAttacking = spriteAnimator != null && spriteAnimator.IsAttacking;
        Vector2 manualInput = ReadMoveInput();
        bool hasManualMove = manualInput.sqrMagnitude > 0.0001f;
        if (hasManualMove)
        {
            TargetLockSystem25D.StopFocusChase();
            ClearMoveTarget();
        }

        bool movingToPointer = false;
        Vector2 input = Vector2.zero;
        if (!isAttacking)
        {
            if (hasManualMove) input = manualInput;
            else if (TargetLockSystem25D.TryGetFocusMoveInput(out Vector2 focusDir))
            {
                ClearMoveTarget();
                input = focusDir;
            }
            else if (TryGetPointerMoveInput(out Vector2 tapDir))
            {
                movingToPointer = true;
                input = tapDir;
            }
        }

        if (!isAttacking && input.sqrMagnitude > 0.0001f)
        {
            input.Normalize();
            float speedMult = 1f;
            if (!_isRiding)
            {
                if (inventory != null) speedMult *= inventory.MoveSpeedMultiplier;
                if (_skillSystem == null) _skillSystem = GetComponent<PlayerSkillSystem25D>();
                if (_skillSystem != null) speedMult *= _skillSystem.ActiveSpeedMultiplier;
            }
            float effSpeed = moveSpeed * speedMult;

            if (moveInLocalPlane)
            {
                Vector2 current = new Vector2(transform.localPosition.x, transform.localPosition.y);
                Vector2 delta = new Vector2(input.x * effSpeed, input.y * effSpeed * verticalSpeedScale) * Time.deltaTime;
                if (movingToPointer)
                {
                    Vector2 toTarget = _moveTargetLocal - current;
                    if (delta.sqrMagnitude >= toTarget.sqrMagnitude)
                    {
                        delta = toTarget;
                        ClearMoveTarget();
                    }
                }
                Vector2 next = ClampMoveLocal(current, delta);
                transform.localPosition = new Vector3(next.x, next.y, 0f);

                if (movingToPointer && _hasMoveTarget)
                {
                    float movedSq = (next - current).sqrMagnitude;
                    if (movedSq < 0.000004f)
                    {
                        _moveStuckTimer += Time.deltaTime;
                        if (_moveStuckTimer >= MoveStuckTimeout)
                        {
                            ClearMoveTarget();
                        }
                    }
                    else
                    {
                        _moveStuckTimer = 0f;
                    }
                }
            }
            else
            {
                Camera cam = Camera.main;
                Vector3 forward = Vector3.forward;
                Vector3 right = Vector3.right;
                if (cam != null)
                {
                    forward = cam.transform.forward;
                    forward.y = 0f;
                    if (forward.sqrMagnitude > 0.0001f) forward.Normalize();

                    right = cam.transform.right;
                    right.y = 0f;
                    if (right.sqrMagnitude > 0.0001f) right.Normalize();
                }

                transform.position += (right * input.x + forward * input.y) * (effSpeed * Time.deltaTime);
            }
        }

        UpdateMoveMarker();
        UpdatePlaneDepthSort();

        if (spriteAnimator != null)
        {
            spriteAnimator.UpdateAnimation(input, Time.deltaTime);
        }
        else if (spriteRenderer != null && Mathf.Abs(input.x) > 0.01f)
        {
            spriteRenderer.flipX = input.x < 0f;
        }
    }

    public void SetActiveWalkableMap(IWalkableMap25D map)
    {
        _activeWalkableMap = map;
    }

    private Vector2 ClampMoveLocal(Vector2 current, Vector2 delta)
    {
        if (_isSailing && _sailingBeachMap != null) return _sailingBeachMap.ClampSailMove(current, delta);
        if (_isRiding && CarRide25D.Instance != null && CarRide25D.Instance.IsDriving)
        {
            if (modernCityWorld != null && _activeWalkableMap == modernCityWorld)
                return modernCityWorld.ClampCarMove(current, delta);
            if (cityTileMap != null && _activeWalkableMap == cityTileMap)
                return cityTileMap.ClampCarMove(current, delta);
        }
        if (_activeWalkableMap != null) return _activeWalkableMap.ClampMove(current, delta);
        if (fantasiaForestTileMap != null) return fantasiaForestTileMap.ClampMove(current, delta);
        if (walkBounds != null) return walkBounds.ClampMove(current, delta);
        return current + delta;
    }

    private void RefreshActiveWalkableMap()
    {
        IWalkableMap25D[] candidates =
        {
            modernCityWorld,
            houseTileMap, hallwayTileMap, gymTileMap, hospitalTileMap, hospitalFloor2TileMap, bikeShopTileMap,
            nightclubTileMap, officeTileMap, groceryTileMap, cityTileMap, fantasiaHouseTileMap,
            castleTileMap, japanTileMap, japanCastleTileMap, mikoShrineTileMap, mikoHallTileMap, ninjaTileMap, ninjaCastleTileMap, skeletonTileMap, skeletonCastleTileMap,
            iceForestTileMap, iceCityTileMap, brutalCityTileMap, beachTileMap, chinaTileMap,
            desertTileMap, pyramidInteriorTileMap, amazonTileMap, amazonPyramidTileMap, minotaurCaveTileMap, reserveVaultTileMap, caveTileMap, caveFloor2TileMap,
            demonRealmTileMap, fantasiaCityTileMap, grandPlainsTileMap, centaurVillageTileMap, fantasiaArenaTileMap, arenaKeepTileMap,
            arenaBasementTileMap, prisonTileMap, prisonBasementTileMap, vanXuanTileMap, vanXuanPalaceTileMap, dragonCaveTileMap, gardenTileMap,
        };
        _activeWalkableMap = null;
        for (int i = 0; i < candidates.Length; i++)
        {
            if (candidates[i] is Object uObj && uObj != null)
            {
                _activeWalkableMap = candidates[i];
                return;
            }
        }
    }

    private void AssignMap<T>(ref T field, T value) where T : Object, IWalkableMap25D
    {
        field = value;
        if (value != null) _activeWalkableMap = value;
        else RefreshActiveWalkableMap();
    }

    public void SetWalkBounds(ApartmentWalkBounds25D bounds) => walkBounds = bounds;
    public void SetHouseTileMap(MainHouseMap25D tileMap) => AssignMap(ref houseTileMap, tileMap);
    public void SetHallwayTileMap(HallwayMap25D tileMap) => AssignMap(ref hallwayTileMap, tileMap);
    public void SetGymTileMap(GymInteriorMap25D tileMap) => AssignMap(ref gymTileMap, tileMap);
    public void SetHospitalTileMap(HospitalInteriorMap25D tileMap) => AssignMap(ref hospitalTileMap, tileMap);
    public void SetHospitalFloor2TileMap(HospitalFloor2Map25D tileMap) => AssignMap(ref hospitalFloor2TileMap, tileMap);
    public void SetBikeShopTileMap(BikeShopInteriorMap25D tileMap) => AssignMap(ref bikeShopTileMap, tileMap);
    public void SetNightclubTileMap(NightclubInteriorMap25D tileMap) => AssignMap(ref nightclubTileMap, tileMap);
    public void SetOfficeTileMap(CompanyOfficeMap25D tileMap) => AssignMap(ref officeTileMap, tileMap);
    public void SetGroceryTileMap(GroceryStoreMap25D tileMap) => AssignMap(ref groceryTileMap, tileMap);
    public void SetCityTileMap(ModularCityMap25D tileMap) => AssignMap(ref cityTileMap, tileMap);
    public void SetModernCityWorld(ModernCityWorld25D world) => AssignMap(ref modernCityWorld, world);
    public void SetFantasiaHouseTileMap(FantasiaHouseMap25D tileMap) => AssignMap(ref fantasiaHouseTileMap, tileMap);
    public void SetCastleTileMap(FantasiaCastleInteriorMap25D tileMap) => AssignMap(ref castleTileMap, tileMap);
    public void SetJapanTileMap(FantasiaJapanMap25D tileMap) => AssignMap(ref japanTileMap, tileMap);
    public void SetJapanCastleTileMap(FantasiaJapanCastleMap25D tileMap) => AssignMap(ref japanCastleTileMap, tileMap);
    public void SetMikoShrineTileMap(FantasiaMikoShrineMap25D tileMap) => AssignMap(ref mikoShrineTileMap, tileMap);
    public void SetMikoHallTileMap(FantasiaMikoHallMap25D tileMap) => AssignMap(ref mikoHallTileMap, tileMap);
    public void SetNinjaTileMap(FantasiaNinjaVillageMap25D tileMap) => AssignMap(ref ninjaTileMap, tileMap);
    public void SetNinjaCastleTileMap(FantasiaNinjaCastleMap25D tileMap) => AssignMap(ref ninjaCastleTileMap, tileMap);
    public void SetSkeletonTileMap(FantasiaSkeletonRealmMap25D tileMap) => AssignMap(ref skeletonTileMap, tileMap);
    public void SetSkeletonCastleTileMap(FantasiaSkeletonCastleMap25D tileMap) => AssignMap(ref skeletonCastleTileMap, tileMap);
    public void SetIceForestTileMap(FantasiaIceForestMap25D tileMap) => AssignMap(ref iceForestTileMap, tileMap);
    public void SetIceCityTileMap(FantasiaIceCityMap25D tileMap) => AssignMap(ref iceCityTileMap, tileMap);
    public void SetBrutalCityTileMap(FantasiaBrutalCityMap25D tileMap) => AssignMap(ref brutalCityTileMap, tileMap);
    public void SetBeachTileMap(FantasiaBeachMap25D tileMap) => AssignMap(ref beachTileMap, tileMap);
    public void SetChinaTileMap(FantasiaChinaMap25D tileMap) => AssignMap(ref chinaTileMap, tileMap);
    public void SetDesertTileMap(FantasiaDesertMap25D tileMap) => AssignMap(ref desertTileMap, tileMap);
    public void SetPyramidInteriorTileMap(FantasiaPyramidInteriorMap25D tileMap) => AssignMap(ref pyramidInteriorTileMap, tileMap);
    public void SetAmazonTileMap(FantasiaAmazonMap25D tileMap) => AssignMap(ref amazonTileMap, tileMap);
    public void SetAmazonPyramidTileMap(FantasiaAmazonPyramidMap25D tileMap) => AssignMap(ref amazonPyramidTileMap, tileMap);
    public void SetOverrideWalkableMap(IWalkableMap25D map)
    {
        if (map != null) _activeWalkableMap = map;
        else RefreshActiveWalkableMap();
    }
    public void SetMinotaurCaveTileMap(FantasiaMinotaurCaveMap25D tileMap) => AssignMap(ref minotaurCaveTileMap, tileMap);
    public void SetReserveVaultTileMap(FantasiaReserveVaultMap25D tileMap) => AssignMap(ref reserveVaultTileMap, tileMap);
    public void SetCaveTileMap(FantasiaCaveMap25D tileMap) => AssignMap(ref caveTileMap, tileMap);
    public void SetCaveFloor2TileMap(FantasiaCaveFloor2Map25D tileMap) => AssignMap(ref caveFloor2TileMap, tileMap);
    public void SetDemonRealmTileMap(FantasiaDemonRealmMap25D tileMap) => AssignMap(ref demonRealmTileMap, tileMap);
    public void SetFantasiaForestTileMap(FantasiaForestMap25D tileMap)
    {
        fantasiaForestTileMap = tileMap;
        if (tileMap != null) _activeWalkableMap = null;
        else RefreshActiveWalkableMap();
    }
    public void SetFantasiaCityTileMap(FantasiaCityMap25D tileMap) => AssignMap(ref fantasiaCityTileMap, tileMap);
    public void SetGrandPlainsTileMap(FantasiaGrandPlainsMap25D tileMap) => AssignMap(ref grandPlainsTileMap, tileMap);
    public void SetCentaurVillageTileMap(FantasiaCentaurVillageMap25D tileMap) => AssignMap(ref centaurVillageTileMap, tileMap);
    public void SetFantasiaArenaTileMap(FantasiaArenaMap25D tileMap) => AssignMap(ref fantasiaArenaTileMap, tileMap);
    public void SetArenaKeepTileMap(FantasiaArenaKeepMap25D tileMap) => AssignMap(ref arenaKeepTileMap, tileMap);
    public void SetArenaBasementTileMap(FantasiaArenaBasementMap25D tileMap) => AssignMap(ref arenaBasementTileMap, tileMap);
    public void SetPrisonTileMap(FantasiaPrisonMap25D tileMap) => AssignMap(ref prisonTileMap, tileMap);
    public void SetPrisonBasementTileMap(FantasiaPrisonBasementMap25D tileMap) => AssignMap(ref prisonBasementTileMap, tileMap);
    public void SetGardenTileMap(FantasiaGardenMap25D tileMap) => AssignMap(ref gardenTileMap, tileMap);
    public void SetVanXuanTileMap(FantasiaVanXuanMap25D tileMap) => AssignMap(ref vanXuanTileMap, tileMap);
    public void SetVanXuanPalaceTileMap(FantasiaVanXuanPalaceMap25D tileMap) => AssignMap(ref vanXuanPalaceTileMap, tileMap);
    public void SetDragonCaveTileMap(FantasiaDragonCaveMap25D tileMap) => AssignMap(ref dragonCaveTileMap, tileMap);

    public void UpdatePlaneDepthSort()
    {
        if (!moveInLocalPlane || spriteRenderer == null)
        {
            return;
        }
        spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale)
            + ModernCityWorld25D.GetSortOrderOffset(transform.parent);
    }

    private void CheckAttackInput()
    {
        if (IsRiding) return;
        if (spriteAnimator == null) return;
        if (hud != null && hud.IsAnyPanelOpen) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (_skillSystem == null) _skillSystem = GetComponent<PlayerSkillSystem25D>();
        bool blockMouseAttack = MobileControls25D.IsPointerOverControl ||
                                (mouse != null && IsScreenPointOverAnyUI(mouse.position.ReadValue()));
        bool punchPressed = (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                            MobileControls25D.AttackPressedThisFrame;
        bool meleePressed = (kb != null && kb.kKey.wasPressedThisFrame) ||
                            (!blockMouseAttack && mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                            MobileControls25D.MeleePressedThisFrame;

        bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
        if (punchPressed || meleePressed)
        {
            ClearMoveTarget();
            if (meleePressed && !hasWeapon)
            {
                if (hud != null) hud.ShowToast("Chưa trang bị vũ khí — Nhặt dao rồi mở [I] để trang bị!");
                return;
            }
            if (TargetLockSystem25D.Instance != null &&
                TargetLockSystem25D.Instance.EnsureTargetForAttackOrSkill(startFocus: true, faceTarget: true))
            {
                return;
            }
            // When a weapon (e.g. Dao bếp / sword) is equipped, primary attack slashes with it!
            if (meleePressed || hasWeapon) spriteAnimator.PlayMelee();
            else spriteAnimator.PlayPunch();
        }
    }

    private bool IsScreenPointOverAnyUI(Vector2 screenPos)
    {
        if (_skillSystem == null) _skillSystem = GetComponent<PlayerSkillSystem25D>();
        if (hud != null && hud.IsScreenPointOverHudControls(screenPos)) return true;
        if (_skillSystem != null && _skillSystem.IsScreenPointOverSkillBar(screenPos)) return true;
        if (DayNightSystem25D.IsScreenPointOverClock(screenPos)) return true;
        if (GameMiniMap25D.IsScreenPointOverMiniMap(screenPos)) return true;
        if (FriendshipSystem25D.IsScreenPointOverShortcuts(screenPos)) return true;
        if (StoryQuestManager25D.IsScreenPointOverQuestUI(screenPos)) return true;
        if (TargetLockSystem25D.IsScreenPointOverTargetUI(screenPos)) return true;
        if (InteractionMenu25D.Instance != null &&
            InteractionMenu25D.Instance.ContainsVirtualPoint(ResponsiveGUI25D.ScreenToVirtual(screenPos)))
            return true;
        return false;
    }

    private void PollMovePointerInput()
    {
        if (!moveInLocalPlane || (hud != null && hud.IsAnyPanelOpen) || Camera.main == null)
        {
            if (hud != null && hud.IsAnyPanelOpen) ClearMoveTarget();
            return;
        }
        if (TargetLockSystem25D.ConsumedWorldClickThisFrame) return;

        bool hasTap = false;
        Vector2 screenPos = Vector2.zero;
        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            int unclaimedActive = 0;
            bool beganFound = false;
            Vector2 beganPos = Vector2.zero;
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl t = touches[i];
                var phase = t.phase.ReadValue();
                if (phase != UnityEngine.InputSystem.TouchPhase.Began &&
                    phase != UnityEngine.InputSystem.TouchPhase.Moved &&
                    phase != UnityEngine.InputSystem.TouchPhase.Stationary)
                    continue;

                int tid = t.touchId.ReadValue();
                if (MobileControls25D.IsTouchClaimedByControls(tid)) continue;

                unclaimedActive++;
                if (phase == UnityEngine.InputSystem.TouchPhase.Began && !beganFound)
                {
                    beganFound = true;
                    beganPos = t.position.ReadValue();
                }
            }

            if (unclaimedActive >= 2)
            {
                // Two-finger pinch-to-zoom cancels tap-to-move cleanly
                ClearMoveTarget();
                return;
            }
            if (beganFound && unclaimedActive == 1)
            {
                hasTap = true;
                screenPos = beganPos;
            }
            else if (unclaimedActive > 0)
            {
                // Ignore simulated mouse click while a touch is active
                return;
            }
        }

        if (!hasTap)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                hasTap = true;
                screenPos = mouse.position.ReadValue();
            }
        }

        if (!hasTap) return;
        if (MobileControls25D.IsPointerOverControl || IsScreenPointOverAnyUI(screenPos)) return;

        Camera cam = Camera.main;
        float depth = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
        Vector2 destLocal = transform.parent != null
            ? (Vector2)transform.parent.InverseTransformPoint(world)
            : new Vector2(world.x, world.y);

        Vector2 current = new Vector2(transform.localPosition.x, transform.localPosition.y);
        if ((destLocal - current).sqrMagnitude <= 0.12f * 0.12f)
        {
            ClearMoveTarget();
            return;
        }

        TargetLockSystem25D.StopFocusChase();
        _hasMoveTarget = true;
        _moveTargetLocal = destLocal;
        _moveTargetParent = transform.parent;
        _moveStuckTimer = 0f;
        _moveAnimTime = 0f;
        EnsureMoveMarker();
        UpdateMoveMarker();
    }

    private bool TryGetPointerMoveInput(out Vector2 moveDir)
    {
        moveDir = Vector2.zero;
        if (!_hasMoveTarget || !moveInLocalPlane) return false;
        Vector2 current = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 toTarget = _moveTargetLocal - current;
        if (toTarget.sqrMagnitude <= MoveArrivalDist * MoveArrivalDist)
        {
            ClearMoveTarget();
            return false;
        }
        Vector2 isoScaled = new Vector2(toTarget.x, toTarget.y / Mathf.Max(0.1f, verticalSpeedScale));
        if (isoScaled.sqrMagnitude < 0.0001f)
        {
            ClearMoveTarget();
            return false;
        }
        moveDir = isoScaled.normalized;
        return true;
    }

    private void EnsureMoveMarker()
    {
        if (_moveMarkerGo != null) return;
        const int sz = 48;
        _moveMarkerTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        float rOuter = c - 2f;
        float rInner = rOuter - 3.6f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d >= rInner && d <= rOuter)
                {
                    float edge = Mathf.Min(d - rInner, rOuter - d);
                    float a = Mathf.Clamp01(edge / 1.2f) * 0.9f;
                    _moveMarkerTex.SetPixel(x, y, new Color(0.45f, 0.92f, 1f, a));
                }
                else if (d <= 3.2f)
                {
                    float a = Mathf.Clamp01((3.2f - d) / 1.4f) * 0.95f;
                    _moveMarkerTex.SetPixel(x, y, new Color(1f, 0.92f, 0.55f, a));
                }
                else
                {
                    _moveMarkerTex.SetPixel(x, y, Color.clear);
                }
            }
        }
        _moveMarkerTex.Apply();
        _moveMarkerSprite = Sprite.Create(_moveMarkerTex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f), sz);

        _moveMarkerGo = new GameObject("ClickMoveMarker25D");
        _moveMarkerSr = _moveMarkerGo.AddComponent<SpriteRenderer>();
        _moveMarkerSr.sprite = _moveMarkerSprite;
        if (spriteRenderer != null)
        {
            _moveMarkerSr.sortingLayerID = spriteRenderer.sortingLayerID;
            _moveMarkerSr.sharedMaterial = spriteRenderer.sharedMaterial;
        }
    }

    private void UpdateMoveMarker()
    {
        if (_moveMarkerGo == null) return;
        if (!_hasMoveTarget || (hud != null && hud.IsAnyPanelOpen))
        {
            if (_moveMarkerGo.activeSelf) _moveMarkerGo.SetActive(false);
            return;
        }
        if (!_moveMarkerGo.activeSelf) _moveMarkerGo.SetActive(true);
        _moveAnimTime += Time.deltaTime;

        Vector3 worldPos = transform.parent != null
            ? transform.parent.TransformPoint(new Vector3(_moveTargetLocal.x, _moveTargetLocal.y, 0f))
            : new Vector3(_moveTargetLocal.x, _moveTargetLocal.y, 0f);
        _moveMarkerGo.transform.position = worldPos;

        float pulse = 0.42f + 0.08f * Mathf.Sin(_moveAnimTime * 9f);
        _moveMarkerGo.transform.localScale = new Vector3(pulse, pulse * verticalSpeedScale, 1f);
        _moveMarkerSr.color = new Color(1f, 1f, 1f, 0.72f + 0.24f * Mathf.Sin(_moveAnimTime * 9f));
        _moveMarkerSr.sortingOrder = -Mathf.RoundToInt(_moveTargetLocal.y * sortScale)
            + ModernCityWorld25D.GetSortOrderOffset(transform.parent) - 25;
    }

    private static Vector2 ReadMoveInput()
    {
        Vector2 touchMove = MobileControls25D.MoveInput;
        if (touchMove.sqrMagnitude > 0.0001f)
        {
            return touchMove;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return Vector2.zero;
        }

        float x = 0f;
        float y = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
        return new Vector2(x, y);
    }
}
