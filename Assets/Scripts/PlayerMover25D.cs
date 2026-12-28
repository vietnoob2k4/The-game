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
    [SerializeField] private FantasiaHouseMap25D fantasiaHouseTileMap;
    [SerializeField] private FantasiaCastleInteriorMap25D castleTileMap;
    [SerializeField] private FantasiaJapanMap25D japanTileMap;
    [SerializeField] private FantasiaMikoShrineMap25D mikoShrineTileMap;
    [SerializeField] private FantasiaNinjaVillageMap25D ninjaTileMap;
    [SerializeField] private FantasiaSkeletonRealmMap25D skeletonTileMap;
    [SerializeField] private FantasiaIceForestMap25D iceForestTileMap;
    [SerializeField] private FantasiaIceCityMap25D iceCityTileMap;
    [SerializeField] private FantasiaBeachMap25D beachTileMap;
    [SerializeField] private FantasiaChinaMap25D chinaTileMap;
    [SerializeField] private FantasiaDesertMap25D desertTileMap;
    [SerializeField] private FantasiaReserveVaultMap25D reserveVaultTileMap;
    [SerializeField] private FantasiaCaveMap25D caveTileMap;
    [SerializeField] private FantasiaDemonRealmMap25D demonRealmTileMap;
    [SerializeField] private FantasiaForestMap25D fantasiaForestTileMap;
    [SerializeField] private FantasiaCityMap25D fantasiaCityTileMap;
    [SerializeField] private FantasiaArenaMap25D fantasiaArenaTileMap;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private PlayerSpriteAnimator25D spriteAnimator;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;

    private bool _isRiding;
    private float _baseMoveSpeed;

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
        UpdatePlaneDepthSort();
    }

    public void SetRidingMode(bool riding, float speed)
    {
        _isRiding = riding;
        moveSpeed = riding ? speed : (_baseMoveSpeed > 0f ? _baseMoveSpeed : speed);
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
        Vector2 input = isAttacking ? Vector2.zero : ReadMoveInput();

        if (!isAttacking && input.sqrMagnitude > 0.0001f)
        {
            input.Normalize();

            if (moveInLocalPlane)
            {
                Vector2 current = new Vector2(transform.localPosition.x, transform.localPosition.y);
                Vector2 delta = new Vector2(input.x * moveSpeed, input.y * moveSpeed * verticalSpeedScale) * Time.deltaTime;
                Vector2 next = houseTileMap != null
                    ? houseTileMap.ClampMove(current, delta)
                    : (hallwayTileMap != null
                        ? hallwayTileMap.ClampMove(current, delta)
                        : (gymTileMap != null
                            ? gymTileMap.ClampMove(current, delta)
                            : (hospitalTileMap != null
                                ? hospitalTileMap.ClampMove(current, delta)
                                : (bikeShopTileMap != null
                                    ? bikeShopTileMap.ClampMove(current, delta)
                                    : (nightclubTileMap != null
                                        ? nightclubTileMap.ClampMove(current, delta)
                                        : (officeTileMap != null
                                ? officeTileMap.ClampMove(current, delta)
                                : (groceryTileMap != null
                                    ? groceryTileMap.ClampMove(current, delta)
                                    : (cityTileMap != null
                                        ? cityTileMap.ClampMove(current, delta)
                                        : (fantasiaHouseTileMap != null
                                            ? fantasiaHouseTileMap.ClampMove(current, delta)
                                            : (castleTileMap != null
                                                ? castleTileMap.ClampMove(current, delta)
                                                : (japanTileMap != null
                                                    ? japanTileMap.ClampMove(current, delta)
                                                    : (mikoShrineTileMap != null
                                                        ? mikoShrineTileMap.ClampMove(current, delta)
                                                        : (ninjaTileMap != null
                                                            ? ninjaTileMap.ClampMove(current, delta)
                                                            : (skeletonTileMap != null
                                                                ? skeletonTileMap.ClampMove(current, delta)
                                                                : (iceForestTileMap != null
                                                                    ? iceForestTileMap.ClampMove(current, delta)
                                                                    : (iceCityTileMap != null
                                                                        ? iceCityTileMap.ClampMove(current, delta)
                                                                        : (beachTileMap != null
                                                                            ? beachTileMap.ClampMove(current, delta)
                                                                            : (chinaTileMap != null
                                                                                ? chinaTileMap.ClampMove(current, delta)
                                                                                : (desertTileMap != null
                                                                                    ? desertTileMap.ClampMove(current, delta)
                                                                                    : (reserveVaultTileMap != null
                                                                                    ? reserveVaultTileMap.ClampMove(current, delta)
                                                                                    : (caveTileMap != null
                                                                                        ? caveTileMap.ClampMove(current, delta)
                                                                                        : (demonRealmTileMap != null
                                                                                            ? demonRealmTileMap.ClampMove(current, delta)
                                                                                            : (fantasiaForestTileMap != null
                                                                                                ? fantasiaForestTileMap.ClampMove(current, delta)
                                                                                                : (fantasiaCityTileMap != null
                                                                                                    ? fantasiaCityTileMap.ClampMove(current, delta)
                                                                                                    : (fantasiaArenaTileMap != null
                                                                                                        ? fantasiaArenaTileMap.ClampMove(current, delta)
                                                                                                        : (walkBounds != null ? walkBounds.ClampMove(current, delta) : current + delta))))))))))))))))))))))))));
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

                transform.position += (right * input.x + forward * input.y) * (moveSpeed * Time.deltaTime);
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

    public void SetWalkBounds(ApartmentWalkBounds25D bounds)
    {
        walkBounds = bounds;
    }

    public void SetHouseTileMap(MainHouseMap25D tileMap)
    {
        houseTileMap = tileMap;
    }

    public void SetHallwayTileMap(HallwayMap25D tileMap)
    {
        hallwayTileMap = tileMap;
    }

    public void SetGymTileMap(GymInteriorMap25D tileMap)
    {
        gymTileMap = tileMap;
    }

    public void SetHospitalTileMap(HospitalInteriorMap25D tileMap)
    {
        hospitalTileMap = tileMap;
    }

    public void SetBikeShopTileMap(BikeShopInteriorMap25D tileMap)
    {
        bikeShopTileMap = tileMap;
    }

    public void SetNightclubTileMap(NightclubInteriorMap25D tileMap)
    {
        nightclubTileMap = tileMap;
    }

    public void SetOfficeTileMap(CompanyOfficeMap25D tileMap)
    {
        officeTileMap = tileMap;
    }

    public void SetGroceryTileMap(GroceryStoreMap25D tileMap)
    {
        groceryTileMap = tileMap;
    }

    public void SetCityTileMap(ModularCityMap25D tileMap)
    {
        cityTileMap = tileMap;
    }

    public void SetFantasiaHouseTileMap(FantasiaHouseMap25D tileMap)
    {
        fantasiaHouseTileMap = tileMap;
    }

    public void SetCastleTileMap(FantasiaCastleInteriorMap25D tileMap)
    {
        castleTileMap = tileMap;
    }

    public void SetJapanTileMap(FantasiaJapanMap25D tileMap)
    {
        japanTileMap = tileMap;
    }

    public void SetMikoShrineTileMap(FantasiaMikoShrineMap25D tileMap)
    {
        mikoShrineTileMap = tileMap;
    }

    public void SetNinjaTileMap(FantasiaNinjaVillageMap25D tileMap)
    {
        ninjaTileMap = tileMap;
    }

    public void SetSkeletonTileMap(FantasiaSkeletonRealmMap25D tileMap)
    {
        skeletonTileMap = tileMap;
    }

    public void SetIceForestTileMap(FantasiaIceForestMap25D tileMap)
    {
        iceForestTileMap = tileMap;
    }

    public void SetIceCityTileMap(FantasiaIceCityMap25D tileMap)
    {
        iceCityTileMap = tileMap;
    }

    public void SetBeachTileMap(FantasiaBeachMap25D tileMap)
    {
        beachTileMap = tileMap;
    }

    public void SetChinaTileMap(FantasiaChinaMap25D tileMap)
    {
        chinaTileMap = tileMap;
    }

    public void SetDesertTileMap(FantasiaDesertMap25D tileMap)
    {
        desertTileMap = tileMap;
    }

    public void SetReserveVaultTileMap(FantasiaReserveVaultMap25D tileMap)
    {
        reserveVaultTileMap = tileMap;
    }

    public void SetCaveTileMap(FantasiaCaveMap25D tileMap)
    {
        caveTileMap = tileMap;
    }

    public void SetDemonRealmTileMap(FantasiaDemonRealmMap25D tileMap)
    {
        demonRealmTileMap = tileMap;
    }

    public void SetFantasiaForestTileMap(FantasiaForestMap25D tileMap)
    {
        fantasiaForestTileMap = tileMap;
    }

    public void SetFantasiaCityTileMap(FantasiaCityMap25D tileMap)
    {
        fantasiaCityTileMap = tileMap;
    }

    public void SetFantasiaArenaTileMap(FantasiaArenaMap25D tileMap)
    {
        fantasiaArenaTileMap = tileMap;
    }

    public void UpdatePlaneDepthSort()
    {
        if (!moveInLocalPlane || spriteRenderer == null)
        {
            return;
        }
        spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
    }

    private void CheckAttackInput()
    {
        if (_isRiding) return;
        if (spriteAnimator == null) return;
        if (hud != null && hud.IsAnyPanelOpen) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        bool blockMouseAttack = MobileControls25D.IsPointerOverControl;
        bool punchPressed = (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                            (!blockMouseAttack && mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                            MobileControls25D.AttackPressedThisFrame;
        bool meleePressed = (kb != null && kb.kKey.wasPressedThisFrame) ||
                            (!blockMouseAttack && mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                            MobileControls25D.MeleePressedThisFrame;

        bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
        if (punchPressed)
        {
            // When a weapon (e.g. Dao bếp / sword) is equipped, primary attack slashes with it!
            if (hasWeapon) spriteAnimator.PlayMelee();
            else spriteAnimator.PlayPunch();
        }
        else if (meleePressed)
        {
            if (!hasWeapon)
            {
                if (hud != null) hud.ShowToast("Chưa trang bị vũ khí — Nhặt dao rồi mở [I] để trang bị!");
                return;
            }
            spriteAnimator.PlayMelee();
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
