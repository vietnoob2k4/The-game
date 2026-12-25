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
        BrownJacket = 1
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
            : OutfitType.BlackTactical;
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

    private void UpdateHeldWeaponVisual()
    {
        if (heldWeaponRenderer == null)
        {
            return;
        }

        bool hasKnife = !_weaponVisualHidden && inventory != null && inventory.EquippedWeaponId == "knife";
        if (!hasKnife)
        {
            heldWeaponRenderer.enabled = false;
            return;
        }

        heldWeaponRenderer.enabled = true;

        Sprite knifeSprite = knifeSE;
        Vector3 localPos = new Vector3(0.20f, 0.56f, 0f);
        float baseAngle = -14f;
        int orderDelta = 1;
        float swingDir = -1f;

        switch (currentFacing)
        {
            case FacingDirection.SE:
                knifeSprite = knifeSE;
                localPos = new Vector3(0.20f, 0.56f, 0f);
                baseAngle = -14f;
                orderDelta = 1;
                swingDir = -1f;
                break;
            case FacingDirection.SW:
                knifeSprite = knifeSW;
                localPos = new Vector3(-0.20f, 0.56f, 0f);
                baseAngle = 14f;
                orderDelta = 1;
                swingDir = 1f;
                break;
            case FacingDirection.NE:
                knifeSprite = knifeNE;
                localPos = new Vector3(0.22f, 0.60f, 0f);
                baseAngle = 10f;
                orderDelta = -1;
                swingDir = -1f;
                break;
            case FacingDirection.NW:
                knifeSprite = knifeNW;
                localPos = new Vector3(-0.22f, 0.60f, 0f);
                baseAngle = -10f;
                orderDelta = -1;
                swingDir = 1f;
                break;
        }

        if (knifeSprite != null && heldWeaponRenderer.sprite != knifeSprite)
        {
            heldWeaponRenderer.sprite = knifeSprite;
        }

        float bobY = 0f;
        float swingAngle = 0f;
        if (_attackState == AttackState.MeleeSwing)
        {
            float t = _frameIndex / 5f;
            swingAngle = Mathf.Lerp(-55f, 70f, t) * swingDir;
            localPos.x += swingDir * -0.10f * Mathf.Sin(t * Mathf.PI);
            localPos.y += 0.04f * Mathf.Sin(t * Mathf.PI);
        }
        else if (_frameIndex > 0)
        {
            bobY = ((_frameIndex % 2 == 0) ? 0.025f : -0.015f);
        }

        heldWeaponRenderer.transform.localPosition = new Vector3(localPos.x, localPos.y + bobY, 0f);
        heldWeaponRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, baseAngle + swingAngle);
        heldWeaponRenderer.sortingOrder = spriteRenderer.sortingOrder + orderDelta;
    }
}
