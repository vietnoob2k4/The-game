using UnityEngine;

/// <summary>
/// Drives 4-direction (SE, SW, NE, NW) walk/idle animations for two outfits
/// (Black Tactical & Brown Jacket) plus two combat states (Unarmed Punch & Melee Swing).
/// </summary>
[DisallowMultipleComponent]
public class PlayerSpriteAnimator25D : MonoBehaviour
{
    public enum FacingDirection
    {
        SE = 0, // Down-Right (front)
        SW = 1, // Down-Left  (front)
        NE = 2, // Up-Right   (back)
        NW = 3  // Up-Left    (back)
    }

    public enum OutfitType
    {
        BlackTactical = 0,
        BrownJacket = 1,
        CodeHoodie = 2
    }

    private enum AttackState
    {
        None,
        UnarmedPunch,
        MeleeSwing
    }

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField, Min(1f)] private float walkFps = 10f;
    [SerializeField, Min(1f)] private float attackFps = 12f;
    [SerializeField] private FacingDirection currentFacing = FacingDirection.SE;
    [SerializeField] private OutfitType currentOutfit = OutfitType.BlackTactical;

    [Header("Black Tactical Walk (8 frames per direction)")]
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;

    [Header("Brown Jacket Walk (8 frames per direction)")]
    [SerializeField] private Sprite[] brownWalkSE;
    [SerializeField] private Sprite[] brownWalkSW;
    [SerializeField] private Sprite[] brownWalkNE;
    [SerializeField] private Sprite[] brownWalkNW;

    [Header("Code Hoodie (I ♥ CODE) Walk (8 frames per direction)")]
    [SerializeField] private Sprite[] hoodieWalkSE;
    [SerializeField] private Sprite[] hoodieWalkSW;
    [SerializeField] private Sprite[] hoodieWalkNE;
    [SerializeField] private Sprite[] hoodieWalkNW;

    [Header("Combat — Unarmed Punch (6 frames per direction, Black Tactical)")]
    [SerializeField] private Sprite[] punchSE;
    [SerializeField] private Sprite[] punchSW;
    [SerializeField] private Sprite[] punchNE;
    [SerializeField] private Sprite[] punchNW;

    [Header("Combat — Melee Weapon Swing (6 frames per direction, Black Tactical)")]
    [SerializeField] private Sprite[] meleeSE;
    [SerializeField] private Sprite[] meleeSW;
    [SerializeField] private Sprite[] meleeNE;
    [SerializeField] private Sprite[] meleeNW;

    [Header("Equipped Weapon Visual (Held Knife)")]
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private SpriteRenderer heldWeaponRenderer;
    [SerializeField] private Sprite knifeSE;
    [SerializeField] private Sprite knifeSW;
    [SerializeField] private Sprite knifeNE;
    [SerializeField] private Sprite knifeNW;

    private float _frameTimer;
    private int _frameIndex;
    private AttackState _attackState = AttackState.None;
    private bool _weaponVisualHidden;

    public bool IsAttacking => _attackState != AttackState.None;
    public OutfitType CurrentOutfit => currentOutfit;
    public FacingDirection CurrentFacing => currentFacing;

    public void SetWeaponVisualHidden(bool hidden)
    {
        _weaponVisualHidden = hidden;
        UpdateHeldWeaponVisual();
    }

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        ApplyCurrentFrame();
    }

    public void SetFacing(FacingDirection dir)
    {
        currentFacing = dir;
        if (!IsAttacking)
        {
            _frameIndex = 0;
            _frameTimer = 0f;
        }
        ApplyCurrentFrame();
    }

    public void SetOutfit(OutfitType outfit)
    {
        currentOutfit = outfit;
        if (!IsAttacking)
        {
            _frameIndex = 0;
            _frameTimer = 0f;
        }
        ApplyCurrentFrame();
    }

    public OutfitType ToggleOutfit()
    {
        OutfitType next = currentOutfit == OutfitType.BlackTactical
            ? OutfitType.BrownJacket
            : (currentOutfit == OutfitType.BrownJacket
                ? OutfitType.CodeHoodie
                : OutfitType.BlackTactical);
        SetOutfit(next);
        return next;
    }

    public void PlayPunch()
    {
        if (IsAttacking) return;
        Sprite[] frames = GetPunchFrames(currentFacing);
        if (frames == null || frames.Length == 0) return;

        _attackState = AttackState.UnarmedPunch;
        _frameIndex = 0;
        _frameTimer = 0f;
        ApplyCurrentFrame();
    }

    public void PlayMelee()
    {
        if (IsAttacking) return;
        Sprite[] frames = GetMeleeFrames(currentFacing);
        if (frames == null || frames.Length == 0) return;

        _attackState = AttackState.MeleeSwing;
        _frameIndex = 0;
        _frameTimer = 0f;
        ApplyCurrentFrame();
    }

    public void UpdateAnimation(Vector2 screenInput, float deltaTime)
    {
        if (IsAttacking)
        {
            Sprite[] atkFrames = _attackState == AttackState.UnarmedPunch
                ? GetPunchFrames(currentFacing)
                : GetMeleeFrames(currentFacing);

            if (atkFrames == null || atkFrames.Length == 0)
            {
                _attackState = AttackState.None;
                _frameIndex = 0;
                _frameTimer = 0f;
            }
            else
            {
                _frameTimer += deltaTime * attackFps;
                if (_frameTimer >= 1f)
                {
                    int advance = Mathf.FloorToInt(_frameTimer);
                    _frameTimer -= advance;
                    _frameIndex += advance;
                    if (_frameIndex >= atkFrames.Length)
                    {
                        _attackState = AttackState.None;
                        _frameIndex = 0;
                        _frameTimer = 0f;
                    }
                }
            }
            ApplyCurrentFrame();
            return;
        }

        bool isMoving = screenInput.sqrMagnitude > 0.0001f;
        if (isMoving)
        {
            UpdateFacing(screenInput);
            Sprite[] frames = GetWalkFrames(currentFacing);
            if (frames != null && frames.Length > 1)
            {
                _frameTimer += deltaTime * walkFps;
                if (_frameTimer >= 1f)
                {
                    int advance = Mathf.FloorToInt(_frameTimer);
                    _frameTimer -= advance;
                    _frameIndex = (_frameIndex + advance) % frames.Length;
                }
            }
            else
            {
                _frameIndex = 0;
            }
        }
        else
        {
            _frameIndex = 0;
            _frameTimer = 0f;
        }

        ApplyCurrentFrame();
    }

    private void UpdateFacing(Vector2 screenInput)
    {
        bool facingRight = currentFacing == FacingDirection.SE || currentFacing == FacingDirection.NE;
        bool facingBack = currentFacing == FacingDirection.NE || currentFacing == FacingDirection.NW;

        if (Mathf.Abs(screenInput.x) > 0.01f)
        {
            facingRight = screenInput.x > 0f;
        }
        if (Mathf.Abs(screenInput.y) > 0.01f)
        {
            facingBack = screenInput.y > 0f;
        }

        currentFacing = facingBack
            ? (facingRight ? FacingDirection.NE : FacingDirection.NW)
            : (facingRight ? FacingDirection.SE : FacingDirection.SW);
    }

    private Sprite[] GetActiveFrames()
    {
        if (_attackState == AttackState.UnarmedPunch) return GetPunchFrames(currentFacing);
        if (_attackState == AttackState.MeleeSwing) return GetMeleeFrames(currentFacing);
        return GetWalkFrames(currentFacing);
    }

    private Sprite[] GetWalkFrames(FacingDirection dir)
    {
        if (currentOutfit == OutfitType.CodeHoodie)
        {
            switch (dir)
            {
                case FacingDirection.SE: if (hoodieWalkSE != null && hoodieWalkSE.Length > 0) return hoodieWalkSE; break;
                case FacingDirection.SW: if (hoodieWalkSW != null && hoodieWalkSW.Length > 0) return hoodieWalkSW; break;
                case FacingDirection.NE: if (hoodieWalkNE != null && hoodieWalkNE.Length > 0) return hoodieWalkNE; break;
                case FacingDirection.NW: if (hoodieWalkNW != null && hoodieWalkNW.Length > 0) return hoodieWalkNW; break;
            }
        }
        bool useBrown = currentOutfit == OutfitType.BrownJacket;
        switch (dir)
        {
            case FacingDirection.SE: return (useBrown && brownWalkSE != null && brownWalkSE.Length > 0) ? brownWalkSE : walkSE;
            case FacingDirection.SW: return (useBrown && brownWalkSW != null && brownWalkSW.Length > 0) ? brownWalkSW : walkSW;
            case FacingDirection.NE: return (useBrown && brownWalkNE != null && brownWalkNE.Length > 0) ? brownWalkNE : walkNE;
            case FacingDirection.NW: return (useBrown && brownWalkNW != null && brownWalkNW.Length > 0) ? brownWalkNW : walkNW;
            default: return walkSE;
        }
    }

    private Sprite[] GetPunchFrames(FacingDirection dir)
    {
        switch (dir)
        {
            case FacingDirection.SE: return punchSE;
            case FacingDirection.SW: return punchSW;
            case FacingDirection.NE: return punchNE;
            case FacingDirection.NW: return punchNW;
            default: return punchSE;
        }
    }

    private Sprite[] GetMeleeFrames(FacingDirection dir)
    {
        switch (dir)
        {
            case FacingDirection.SE: return meleeSE;
            case FacingDirection.SW: return meleeSW;
            case FacingDirection.NE: return meleeNE;
            case FacingDirection.NW: return meleeNW;
            default: return meleeSE;
        }
    }

    private void ApplyCurrentFrame()
    {
        if (spriteRenderer == null) return;
        Sprite[] frames = GetActiveFrames();
        if (frames == null || frames.Length == 0) return;

        int idx = Mathf.Clamp(_frameIndex, 0, frames.Length - 1);
        Sprite sprite = frames[idx];
        if (sprite != null && spriteRenderer.sprite != sprite)
        {
            spriteRenderer.sprite = sprite;
        }
        spriteRenderer.flipX = false;
        UpdateHeldWeaponVisual();
    }

    // Exact fist anchor (local X, local Y, blade Euler Z) matched to each 168x189 frame of MainCharacterMeleeSheet
    private static readonly Vector3[] MeleeHandSE =
    {
        new Vector3( 0.233f, 0.850f,  48f),
        new Vector3(-0.208f, 0.960f,  78f),
        new Vector3( 0.325f, 0.817f,  25f),
        new Vector3( 0.317f, 0.608f, -22f),
        new Vector3( 0.333f, 0.667f, -14f),
        new Vector3( 0.254f, 0.850f,  40f),
    };
    private static readonly Vector3[] MeleeHandSW =
    {
        new Vector3(-0.250f, 0.850f, -48f),
        new Vector3(-0.250f, 0.925f, -72f),
        new Vector3(-0.358f, 0.800f, -25f),
        new Vector3(-0.317f, 0.608f,  22f),
        new Vector3(-0.325f, 0.658f,  14f),
        new Vector3(-0.242f, 0.850f, -40f),
    };
    private static readonly Vector3[] MeleeHandNE =
    {
        new Vector3( 0.217f, 0.875f,  10f),
        new Vector3( 0.250f, 1.000f,  32f),
        new Vector3( 0.308f, 0.917f, -12f),
        new Vector3( 0.367f, 0.650f, -72f),
        new Vector3( 0.383f, 0.683f, -62f),
        new Vector3( 0.233f, 0.875f,   6f),
    };
    private static readonly Vector3[] MeleeHandNW =
    {
        new Vector3(-0.233f, 0.867f, -10f),
        new Vector3( 0.183f, 1.025f, -32f),
        new Vector3(-0.333f, 0.900f,  12f),
        new Vector3(-0.383f, 0.642f,  72f),
        new Vector3(-0.375f, 0.675f,  62f),
        new Vector3(-0.217f, 0.867f,  -6f),
    };

    private const float WeaponVisualScale = 1.35f;

    private void UpdateHeldWeaponVisual()
    {
        if (heldWeaponRenderer == null)
        {
            return;
        }

        // Display held weapon when equipped (distinct blade scale & metallic tint per weapon tier)
        bool hasWeapon = !_weaponVisualHidden && inventory != null && inventory.HasEquippedWeapon;
        if (!hasWeapon)
        {
            heldWeaponRenderer.enabled = false;
            heldWeaponRenderer.color = Color.white;
            return;
        }

        float weaponScale = WeaponVisualScale;
        Color weaponTint = Color.white;
        switch (inventory.EquippedWeaponId)
        {
            case "iron_sword":
                weaponScale = 1.58f;
                weaponTint = new Color(0.84f, 0.90f, 0.96f, 1f);
                break;
            case "steel_longsword":
                weaponScale = 1.74f;
                weaponTint = new Color(0.92f, 0.97f, 1.0f, 1f);
                break;
            case "wolfking_greatsword":
                weaponScale = 1.95f;
                weaponTint = new Color(0.70f, 0.92f, 1.0f, 1f);
                break;
        }

        heldWeaponRenderer.enabled = true;
        heldWeaponRenderer.color = weaponTint;

        Sprite knifeSprite = knifeSE;
        Vector2 gripUV = new Vector2(0.23f, 0.70f);
        Vector2 handPos;
        float angleZ;
        int orderDelta = 1;

        switch (currentFacing)
        {
            case FacingDirection.SE:
                knifeSprite = knifeSE;
                gripUV = new Vector2(0.23f, 0.70f);
                break;
            case FacingDirection.SW:
                knifeSprite = knifeSW;
                gripUV = new Vector2(0.77f, 0.70f);
                break;
            case FacingDirection.NE:
                knifeSprite = knifeNE;
                gripUV = new Vector2(0.24f, 0.27f);
                break;
            case FacingDirection.NW:
                knifeSprite = knifeNW;
                gripUV = new Vector2(0.76f, 0.27f);
                break;
        }

        if (knifeSprite != null && heldWeaponRenderer.sprite != knifeSprite)
        {
            heldWeaponRenderer.sprite = knifeSprite;
        }

        if (_attackState == AttackState.MeleeSwing)
        {
            Vector3[] anchors = currentFacing == FacingDirection.SE ? MeleeHandSE
                : (currentFacing == FacingDirection.SW ? MeleeHandSW
                    : (currentFacing == FacingDirection.NE ? MeleeHandNE : MeleeHandNW));
            int f = Mathf.Clamp(_frameIndex, 0, anchors.Length - 1);
            handPos = new Vector2(anchors[f].x, anchors[f].y);
            angleZ = anchors[f].z;
            orderDelta = 1;
        }
        else
        {
            // Idle / Walk hand anchor aligned to MainCharacterSheet & MainCharacterBrownSheet
            float bobY = _frameIndex > 0 ? ((_frameIndex % 2 == 0) ? 0.022f : -0.014f) : 0f;
            switch (currentFacing)
            {
                case FacingDirection.SE:
                    handPos = new Vector2(0.19f, 0.52f + bobY);
                    angleZ = 24f;
                    orderDelta = 1;
                    break;
                case FacingDirection.SW:
                    handPos = new Vector2(-0.20f, 0.52f + bobY);
                    angleZ = -24f;
                    orderDelta = 1;
                    break;
                case FacingDirection.NE:
                    handPos = new Vector2(0.19f, 0.45f + bobY);
                    angleZ = -6f;
                    orderDelta = 1;
                    break;
                default: // NW
                    handPos = new Vector2(-0.19f, 0.45f + bobY);
                    angleZ = 6f;
                    orderDelta = 1;
                    break;
            }
        }

        heldWeaponRenderer.transform.localScale = Vector3.one * weaponScale;
        Quaternion rot = Quaternion.Euler(0f, 0f, angleZ);

        // Offset sprite center so rotation pivots directly around the handle grip inside the player's fist!
        Vector3 centerOffset = Vector3.zero;
        Sprite activeSprite = heldWeaponRenderer.sprite;
        if (activeSprite != null && activeSprite.pixelsPerUnit > 0f)
        {
            Vector2 spriteSize = new Vector2(activeSprite.rect.width, activeSprite.rect.height) / activeSprite.pixelsPerUnit;
            Vector2 pivotUV = new Vector2(
                activeSprite.pivot.x / Mathf.Max(1f, activeSprite.rect.width),
                activeSprite.pivot.y / Mathf.Max(1f, activeSprite.rect.height));
            Vector2 gripFromPivot = Vector2.Scale(gripUV - pivotUV, spriteSize) * weaponScale;
            centerOffset = rot * new Vector3(gripFromPivot.x, gripFromPivot.y, 0f);
        }

        heldWeaponRenderer.transform.localPosition = new Vector3(handPos.x, handPos.y, 0f) - centerOffset;
        heldWeaponRenderer.transform.localRotation = rot;
        heldWeaponRenderer.sortingOrder = spriteRenderer.sortingOrder + orderDelta;
    }
}
