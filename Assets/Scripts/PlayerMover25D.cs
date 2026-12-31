using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the main character with WASD / Arrow keys and triggers combat animations:
/// J / Space / Left Click = Unarmed Punch, K / Right Click = Melee Weapon Swing.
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

    public void SetRidingMode(bool riding, float speed)
    {
        _isRiding = riding;
        if (riding) moveSpeed = speed;
        else if (!_isSailing) moveSpeed = _baseMoveSpeed > 0f ? _baseMoveSpeed : speed;
    }

    public void SetSailingMode(bool sailing, float speed, FantasiaBeachMap25D beachMap)
    {
        _isSailing = sailing;
        _sailingBeachMap = sailing ? beachMap : null;
        if (sailing) moveSpeed = speed;
        else if (!_isRiding) moveSpeed = _baseMoveSpeed > 0f ? _baseMoveSpeed : speed;
    }

    private void Update()
    {
        if (GameTitleMenu25D.IsOverlayOpen)
        {
            if (spriteAnimator != null) spriteAnimator.UpdateAnimation(Vector2.zero, 0f);
            return;
        }

        CheckAttackInput();

        bool isAttacking = spriteAnimator != null && spriteAnimator.IsAttacking;
        Vector2 manualInput = ReadMoveInput();
        bool hasManualMove = manualInput.sqrMagnitude > 0.0001f;
        if (hasManualMove)
        {
            TargetLockSystem25D.StopFocusChase();
        }

        Vector2 input = Vector2.zero;
        if (!isAttacking)
        {
            if (hasManualMove) input = manualInput;
            else if (TargetLockSystem25D.TryGetFocusMoveInput(out Vector2 focusDir)) input = focusDir;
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
                Vector2 next = ClampMoveLocal(current, delta);
                transform.localPosition = new Vector3(next.x, next.y, 0f);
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
            houseTileMap, hallwayTileMap, gymTileMap, hospitalTileMap, bikeShopTileMap,
            nightclubTileMap, officeTileMap, groceryTileMap, cityTileMap, fantasiaHouseTileMap,
            castleTileMap, japanTileMap, japanCastleTileMap, mikoShrineTileMap, mikoHallTileMap, ninjaTileMap, ninjaCastleTileMap, skeletonTileMap, skeletonCastleTileMap,
            iceForestTileMap, iceCityTileMap, brutalCityTileMap, beachTileMap, chinaTileMap,
            desertTileMap, pyramidInteriorTileMap, amazonTileMap, amazonPyramidTileMap, minotaurCaveTileMap, reserveVaultTileMap, caveTileMap, caveFloor2TileMap,
            demonRealmTileMap, fantasiaCityTileMap, grandPlainsTileMap, centaurVillageTileMap, fantasiaArenaTileMap, arenaKeepTileMap,
            arenaBasementTileMap, prisonTileMap, prisonBasementTileMap, vanXuanTileMap, dragonCaveTileMap, gardenTileMap,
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
                                (hud != null && mouse != null && hud.IsScreenPointOverHudControls(mouse.position.ReadValue())) ||
                                (_skillSystem != null && mouse != null && _skillSystem.IsScreenPointOverSkillBar(mouse.position.ReadValue())) ||
                                (mouse != null && DayNightSystem25D.IsScreenPointOverClock(mouse.position.ReadValue())) ||
                                (mouse != null && GameMiniMap25D.IsScreenPointOverMiniMap(mouse.position.ReadValue())) ||
                                (mouse != null && FriendshipSystem25D.IsScreenPointOverShortcuts(mouse.position.ReadValue())) ||
                                (mouse != null && StoryQuestManager25D.IsScreenPointOverQuestUI(mouse.position.ReadValue())) ||
                                (mouse != null && TargetLockSystem25D.IsScreenPointOverTargetUI(mouse.position.ReadValue()));
        bool punchPressed = (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                            (!blockMouseAttack && !TargetLockSystem25D.ConsumedWorldClickThisFrame && mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                            MobileControls25D.AttackPressedThisFrame;
        bool meleePressed = (kb != null && kb.kKey.wasPressedThisFrame) ||
                            (!blockMouseAttack && mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                            MobileControls25D.MeleePressedThisFrame;

        bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
        if (punchPressed || meleePressed)
        {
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
