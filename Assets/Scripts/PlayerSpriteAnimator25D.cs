using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Data-driven 4-direction (SE, SW, NE, NW) character animator supporting extensible
/// Outfits, Armor overrides, and Weapons via EquipmentDatabase25D (ScriptableObjects).
///
/// Key fix & extensibility:
/// - NEVER flashes back to BlackTactical when attacking in BrownJacket, CodeHoodie, or any future outfit/armor!
/// - If the active outfit provides custom punch/melee sheets -> plays them.
/// - Otherwise -> stays on THIS outfit's sprite and drives a snappy procedural attack (squash/stretch pulse,
///   full weapon swing arc from WeaponDefinition25D, and a tinted crescent slash / punch burst VFX).
/// - All weapon visuals, grip UVs, scale, tint, swing arcs, range, speed, and slash colors come from WeaponDefinition25D.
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

    [Header("Core")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField, Min(1f)] private float walkFps = 10f;
    [SerializeField, Min(1f)] private float attackFps = 12f;
    [SerializeField] private FacingDirection currentFacing = FacingDirection.SE;
    [SerializeField] private OutfitType currentOutfit = OutfitType.BlackTactical;

    [Header("Extensible Data Registry (Optional — assign to add unlimited weapons/armors/outfits!)")]
    [SerializeField] private EquipmentDatabase25D equipmentDatabase;

    [Header("Legacy Fallback — Black Tactical Walk (8 frames/dir)")]
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;

    [Header("Legacy Fallback — Brown Jacket Walk (8 frames/dir)")]
    [SerializeField] private Sprite[] brownWalkSE;
    [SerializeField] private Sprite[] brownWalkSW;
    [SerializeField] private Sprite[] brownWalkNE;
    [SerializeField] private Sprite[] brownWalkNW;

    [Header("Legacy Fallback — Code Hoodie (I ♥ CODE) Walk (8 frames/dir)")]
    [SerializeField] private Sprite[] hoodieWalkSE;
    [SerializeField] private Sprite[] hoodieWalkSW;
    [SerializeField] private Sprite[] hoodieWalkNE;
    [SerializeField] private Sprite[] hoodieWalkNW;

    [Header("Legacy Fallback — Unarmed Punch (6 frames/dir, Black Tactical only)")]
    [SerializeField] private Sprite[] punchSE;
    [SerializeField] private Sprite[] punchSW;
    [SerializeField] private Sprite[] punchNE;
    [SerializeField] private Sprite[] punchNW;

    [Header("Legacy Fallback — Melee Swing (6 frames/dir, Black Tactical only)")]
    [SerializeField] private Sprite[] meleeSE;
    [SerializeField] private Sprite[] meleeSW;
    [SerializeField] private Sprite[] meleeNE;
    [SerializeField] private Sprite[] meleeNW;

    [Header("Equipped Weapon Visual")]
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private SpriteRenderer heldWeaponRenderer;
    [SerializeField] private Sprite knifeSE;
    [SerializeField] private Sprite knifeSW;
    [SerializeField] private Sprite knifeNE;
    [SerializeField] private Sprite knifeNW;

    private const int ProceduralAttackSteps = 6;
    private const string IdBlackTactical = "black_tactical";
    private const string IdBrownJacket = "brown_jacket";
    private const string IdCodeHoodie = "code_hoodie";

    private readonly Dictionary<string, OutfitDefinition25D> _builtinOutfits = new Dictionary<string, OutfitDefinition25D>();
    private readonly Dictionary<string, WeaponDefinition25D> _builtinWeapons = new Dictionary<string, WeaponDefinition25D>();
    private bool _builtinsReady;

    private string _wardrobeOutfitId = "";
    private string _armorOutfitOverrideId = "";
    private float _frameTimer;
    private int _frameIndex;
    private AttackState _attackState = AttackState.None;
    private bool _usingProceduralAttack;
    private bool _weaponVisualHidden;
    private bool _hasScalePulse;
    private Vector3 _scaleBeforeAttack = Vector3.one;

    // Runtime procedural slash / impact burst VFX renderer (child GameObject, zero collider impact)
    private SpriteRenderer _slashVfxRenderer;
    private Sprite _slashArcSprite;
    private Sprite _punchBurstSprite;
    private Texture2D _slashArcTex;
    private Texture2D _punchBurstTex;

    // Runtime off-hand equipped Shield visual (auto-loaded from Resources/Equipment)
    private SpriteRenderer _heldShieldRenderer;
    private string _loadedShieldId = "";
    private Sprite _loadedShieldSprite;

    public bool IsAttacking => _attackState != AttackState.None;
    public OutfitType CurrentOutfit => currentOutfit;
    public FacingDirection CurrentFacing => currentFacing;

    public string WardrobeOutfitId => !string.IsNullOrEmpty(_wardrobeOutfitId) ? _wardrobeOutfitId : EnumToOutfitId(currentOutfit);
    public string ArmorOutfitOverrideId => _armorOutfitOverrideId ?? "";
    public bool HasArmorOutfitOverride => !string.IsNullOrEmpty(_armorOutfitOverrideId);

    public string CurrentOutfitId
    {
        get
        {
            if (!string.IsNullOrEmpty(_armorOutfitOverrideId)) return _armorOutfitOverrideId;
            if (!string.IsNullOrEmpty(_wardrobeOutfitId)) return _wardrobeOutfitId;
            return EnumToOutfitId(currentOutfit);
        }
    }

    public string ActiveOutfitDisplayName
    {
        get
        {
            OutfitDefinition25D def = ActiveOutfitDef;
            if (def != null && !string.IsNullOrEmpty(def.displayName)) return def.displayName;
            return currentOutfit == OutfitType.BrownJacket ? "Áo khoác nâu"
                : (currentOutfit == OutfitType.CodeHoodie ? "Áo hoodie I ♥ CODE" : "Đồ chiến thuật đen");
        }
    }

    public OutfitDefinition25D ActiveOutfitDef
    {
        get
        {
            EnsureBuiltins();
            return ResolveOutfit(CurrentOutfitId) ?? ResolveOutfit(IdBlackTactical);
        }
    }

    public WeaponDefinition25D ActiveWeaponDef
    {
        get
        {
            EnsureBuiltins();
            if (inventory == null || !inventory.HasEquippedWeapon) return null;
            return ResolveWeapon(inventory.EquippedWeaponId);
        }
    }

    public float CurrentWeaponAttackRange
    {
        get
        {
            WeaponDefinition25D w = ActiveWeaponDef;
            return w != null ? w.attackRange : 0.72f;
        }
    }

    /// <summary>
    /// Single source of truth for player melee/punch hit reach (world units).
    /// Adds modest body-radius padding only for oversized Boss enemies.
    /// </summary>
    public float GetEffectiveMeleeReach(bool isBoss = false)
    {
        float r = CurrentWeaponAttackRange;
        if (isBoss) r += 0.25f;
        return Mathf.Clamp(r, 0.68f, 1.72f);
    }

    public float CurrentWeaponAttackSpeed
    {
        get
        {
            WeaponDefinition25D w = ActiveWeaponDef;
            return w != null ? Mathf.Max(0.3f, w.attackSpeedMultiplier) : 1.0f;
        }
    }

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
        if (inventory == null)
        {
            inventory = GetComponent<PlayerInventoryStatus25D>();
        }
        if (string.IsNullOrEmpty(_wardrobeOutfitId))
        {
            _wardrobeOutfitId = EnumToOutfitId(currentOutfit);
        }
        EnsureBuiltins();
        EnsureSlashVfxRenderer();
        EnsureHeldShieldRenderer();
        if (inventory != null)
        {
            inventory.OnWeaponChanged += HandleWeaponChanged;
            inventory.OnArmorOutfitChanged += SetArmorOutfitOverride;
            inventory.OnShieldChanged += HandleShieldChanged;
            if (inventory.HasEquippedArmor)
            {
                PlayerInventoryStatus25D.InventoryItem armor = inventory.FindItem(inventory.EquippedArmorId);
                if (armor != null && !string.IsNullOrEmpty(armor.outfitId))
                    _armorOutfitOverrideId = armor.outfitId;
            }
            HandleShieldChanged(inventory.EquippedShieldId);
        }
        ApplyCurrentFrame();
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnWeaponChanged -= HandleWeaponChanged;
            inventory.OnArmorOutfitChanged -= SetArmorOutfitOverride;
            inventory.OnShieldChanged -= HandleShieldChanged;
        }
        foreach (var kv in _builtinOutfits)
        {
            if (kv.Value != null) Destroy(kv.Value);
        }
        _builtinOutfits.Clear();
        foreach (var kv in _builtinWeapons)
        {
            if (kv.Value != null) Destroy(kv.Value);
        }
        _builtinWeapons.Clear();
        if (_slashArcSprite != null) Destroy(_slashArcSprite);
        if (_punchBurstSprite != null) Destroy(_punchBurstSprite);
        if (_slashArcTex != null) Destroy(_slashArcTex);
        if (_punchBurstTex != null) Destroy(_punchBurstTex);
        if (_loadedShieldSprite != null) Destroy(_loadedShieldSprite);
    }

    private void HandleWeaponChanged(string newWeaponId)
    {
        UpdateHeldWeaponVisual();
    }

    private void HandleShieldChanged(string newShieldId)
    {
        string target = newShieldId ?? "";
        if (_loadedShieldId != target)
        {
            _loadedShieldId = target;
            if (_loadedShieldSprite != null)
            {
                Destroy(_loadedShieldSprite);
                _loadedShieldSprite = null;
            }
            if (!string.IsNullOrEmpty(target))
            {
                Texture2D tex = EquipmentCatalog25D.LoadIcon(target);
                if (tex != null)
                {
                    _loadedShieldSprite = Sprite.Create(
                        tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f);
                }
            }
        }
        UpdateHeldShieldVisual();
    }

    private void EnsureBuiltins()
    {
        if (_builtinsReady) return;
        _builtinsReady = true;

        _builtinOutfits[IdBlackTactical] = OutfitDefinition25D.CreateRuntime(
            IdBlackTactical, "Đồ chiến thuật đen",
            walkSE, walkSW, walkNE, walkNW,
            punchSE, punchSW, punchNE, punchNW,
            meleeSE, meleeSW, meleeNE, meleeNW);
        _builtinOutfits[IdBlackTactical].description = "Trang phục mặc định gọn nhẹ, có đầy đủ hoạt ảnh đấm và chém.";

        // Brown Jacket & Code Hoodie intentionally have NO punch/melee sheets ->
        // procedural attack keeps them in their OWN outfit (never jumps back to Black Tactical!)
        _builtinOutfits[IdBrownJacket] = OutfitDefinition25D.CreateRuntime(
            IdBrownJacket, "Áo khoác nâu",
            brownWalkSE, brownWalkSW, brownWalkNE, brownWalkNW);
        _builtinOutfits[IdBrownJacket].description = "Phong cách dạo phố ấm áp với áo khoác da nâu.";

        _builtinOutfits[IdCodeHoodie] = OutfitDefinition25D.CreateRuntime(
            IdCodeHoodie, "Áo hoodie I ♥ CODE",
            hoodieWalkSE, hoodieWalkSW, hoodieWalkNE, hoodieWalkNW);
        _builtinOutfits[IdCodeHoodie].description = "Hoodie trắng năng động dành cho lập trình viên.";

        // Default built-in weapon definitions (overridden seamlessly if defined in EquipmentDatabase25D!)
        _builtinWeapons["knife"] = WeaponDefinition25D.CreateRuntime(
            "knife", "Dao găm", WeaponDefinition25D.WeaponKind.Dagger, WeaponDefinition25D.AttackMotionStyle.Slash1H,
            4, 0.58f, Color.white, new Color(0.95f, 0.98f, 1.0f, 0.85f), 0.82f, 1.15f,
            knifeSE, knifeSW, knifeNE, knifeNW, 0.46f);

        _builtinWeapons["iron_sword"] = WeaponDefinition25D.CreateRuntime(
            "iron_sword", "Kiếm Sắt", WeaponDefinition25D.WeaponKind.Sword, WeaponDefinition25D.AttackMotionStyle.Slash1H,
            8, 0.90f, new Color(0.84f, 0.90f, 0.96f, 1f), new Color(0.82f, 0.90f, 1.0f, 0.88f), 1.05f, 1.0f,
            knifeSE, knifeSW, knifeNE, knifeNW, 0.62f);

        _builtinWeapons["steel_longsword"] = WeaponDefinition25D.CreateRuntime(
            "steel_longsword", "Trường Kiếm Thép", WeaponDefinition25D.WeaponKind.Katana, WeaponDefinition25D.AttackMotionStyle.Slash1H,
            14, 1.10f, new Color(0.92f, 0.97f, 1.0f, 1f), new Color(0.90f, 0.96f, 1.0f, 0.92f), 1.20f, 1.06f,
            knifeSE, knifeSW, knifeNE, knifeNW, 0.72f);

        _builtinWeapons["wolfking_greatsword"] = WeaponDefinition25D.CreateRuntime(
            "wolfking_greatsword", "Đại Kiếm Vua Sói", WeaponDefinition25D.WeaponKind.Greatsword, WeaponDefinition25D.AttackMotionStyle.HeavySwing2H,
            24, 1.35f, new Color(0.70f, 0.92f, 1.0f, 1f), new Color(0.45f, 0.86f, 1.0f, 0.95f), 1.42f, 0.86f,
            knifeSE, knifeSW, knifeNE, knifeNW, 0.90f);
    }

    public OutfitDefinition25D GetOutfitDefinition(string outfitId)
    {
        EnsureBuiltins();
        return ResolveOutfit(outfitId);
    }

    public string GetOutfitDisplayName(string outfitId)
    {
        OutfitDefinition25D def = GetOutfitDefinition(outfitId);
        if (def != null && !string.IsNullOrEmpty(def.displayName)) return def.displayName;
        if (outfitId == IdBrownJacket) return "Áo khoác nâu";
        if (outfitId == IdCodeHoodie) return "Áo hoodie I ♥ CODE";
        if (outfitId == IdBlackTactical) return "Đồ chiến thuật đen";
        return outfitId ?? "";
    }

    public Sprite GetOutfitPreviewSprite(string outfitId, FacingDirection dir = FacingDirection.SE, int frameIndex = 0)
    {
        OutfitDefinition25D def = GetOutfitDefinition(outfitId);
        if (def == null) return null;
        Sprite[] frames = def.GetWalkFrames(dir);
        if (frames == null || frames.Length == 0)
            frames = def.GetWalkFrames(FacingDirection.SE);
        if (frames == null || frames.Length == 0) return null;
        int idx = Mathf.Abs(frameIndex) % frames.Length;
        return frames[idx] != null ? frames[idx] : frames[0];
    }

    private OutfitDefinition25D ResolveOutfit(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (equipmentDatabase != null)
        {
            OutfitDefinition25D dbDef = equipmentDatabase.GetOutfit(id);
            if (dbDef != null) return dbDef;
        }
        _builtinOutfits.TryGetValue(id, out OutfitDefinition25D builtin);
        return builtin;
    }

    private WeaponDefinition25D ResolveWeapon(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (equipmentDatabase != null)
        {
            WeaponDefinition25D dbDef = equipmentDatabase.GetWeapon(id);
            if (dbDef != null) return dbDef;
        }
        if (_builtinWeapons.TryGetValue(id, out WeaponDefinition25D builtin))
            return builtin;

        // Safe fallback for any future weapon id not yet registered in EquipmentDatabase25D
        return _builtinWeapons["iron_sword"];
    }

    private static string EnumToOutfitId(OutfitType t)
    {
        return t == OutfitType.BrownJacket ? IdBrownJacket
            : (t == OutfitType.CodeHoodie ? IdCodeHoodie : IdBlackTactical);
    }

    public void SetFacing(FacingDirection dir)
    {
        currentFacing = dir;
        if (IsAttacking)
        {
            // Keep any newly assigned scale (e.g. from ZoneTransitionManager25D) without snapping back to stale _scaleBeforeAttack.
            _attackState = AttackState.None;
            _usingProceduralAttack = false;
            _hasScalePulse = false;
            if (_slashVfxRenderer != null) _slashVfxRenderer.enabled = false;
        }
        _frameIndex = 0;
        _frameTimer = 0f;
        ApplyCurrentFrame();
    }

    private void OnDisable()
    {
        if (IsAttacking) FinishAttack();
    }

    public void SetOutfit(OutfitType outfit)
    {
        currentOutfit = outfit;
        _wardrobeOutfitId = EnumToOutfitId(outfit);
        if (!IsAttacking)
        {
            _frameIndex = 0;
            _frameTimer = 0f;
        }
        ApplyCurrentFrame();
    }

    public void SetOutfitById(string outfitId)
    {
        if (string.IsNullOrEmpty(outfitId)) return;
        _wardrobeOutfitId = outfitId;
        if (outfitId == IdBrownJacket) currentOutfit = OutfitType.BrownJacket;
        else if (outfitId == IdCodeHoodie) currentOutfit = OutfitType.CodeHoodie;
        else if (outfitId == IdBlackTactical) currentOutfit = OutfitType.BlackTactical;
        if (!IsAttacking)
        {
            _frameIndex = 0;
            _frameTimer = 0f;
        }
        ApplyCurrentFrame();
    }

    public void SetArmorOutfitOverride(string outfitId)
    {
        _armorOutfitOverrideId = outfitId ?? "";
        if (!IsAttacking)
        {
            _frameIndex = 0;
            _frameTimer = 0f;
        }
        ApplyCurrentFrame();
    }

    public OutfitType ToggleOutfit()
    {
        List<string> wardrobeIds = GetWardrobeOutfitIds();
        int curIdx = wardrobeIds.IndexOf(string.IsNullOrEmpty(_wardrobeOutfitId) ? EnumToOutfitId(currentOutfit) : _wardrobeOutfitId);
        int nextIdx = (curIdx + 1) % wardrobeIds.Count;
        SetOutfitById(wardrobeIds[nextIdx]);
        return currentOutfit;
    }

    public List<string> GetWardrobeOutfitIds()
    {
        List<string> ids = new List<string> { IdBlackTactical, IdBrownJacket, IdCodeHoodie };
        if (equipmentDatabase != null && equipmentDatabase.outfits != null)
        {
            for (int i = 0; i < equipmentDatabase.outfits.Count; i++)
            {
                OutfitDefinition25D def = equipmentDatabase.outfits[i];
                if (def != null && def.selectableInWardrobe && !string.IsNullOrEmpty(def.outfitId) && !ids.Contains(def.outfitId))
                    ids.Add(def.outfitId);
            }
        }
        return ids;
    }

    public void PlayPunch()
    {
        if (IsAttacking) return;
        EnsureBuiltins();

        OutfitDefinition25D outfitDef = ActiveOutfitDef;
        _attackState = AttackState.UnarmedPunch;
        _usingProceduralAttack = outfitDef == null || !outfitDef.HasCustomPunch(currentFacing);
        _frameIndex = 0;
        _frameTimer = 0f;

        if (_usingProceduralAttack && spriteRenderer != null)
        {
            _scaleBeforeAttack = spriteRenderer.transform.localScale;
            _hasScalePulse = true;
        }
        ApplyCurrentFrame();
        GameAudioManager25D.PlayPunchSwing();
    }

    public void PlayMelee()
    {
        if (IsAttacking) return;
        EnsureBuiltins();

        OutfitDefinition25D outfitDef = ActiveOutfitDef;
        _attackState = AttackState.MeleeSwing;
        _usingProceduralAttack = outfitDef == null || !outfitDef.HasCustomMelee(currentFacing);
        _frameIndex = 0;
        _frameTimer = 0f;

        if (_usingProceduralAttack && spriteRenderer != null)
        {
            _scaleBeforeAttack = spriteRenderer.transform.localScale;
            _hasScalePulse = true;
        }
        ApplyCurrentFrame();
        GameAudioManager25D.PlayMeleeSwing();
    }

    public void UpdateAnimation(Vector2 screenInput, float deltaTime)
    {
        if (IsAttacking)
        {
            int totalSteps;
            float speedMult = _attackState == AttackState.MeleeSwing ? CurrentWeaponAttackSpeed : 1.0f;

            if (_usingProceduralAttack)
            {
                totalSteps = ProceduralAttackSteps;
            }
            else
            {
                Sprite[] atkFrames = _attackState == AttackState.UnarmedPunch
                    ? GetPunchFrames(currentFacing)
                    : GetMeleeFrames(currentFacing);
                totalSteps = atkFrames != null ? atkFrames.Length : 0;
            }

            if (totalSteps <= 0)
            {
                FinishAttack();
            }
            else
            {
                _frameTimer += deltaTime * attackFps * speedMult;
                if (_frameTimer >= 1f)
                {
                    int advance = Mathf.FloorToInt(_frameTimer);
                    _frameTimer -= advance;
                    _frameIndex += advance;
                    if (_frameIndex >= totalSteps)
                    {
                        FinishAttack();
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

    private void FinishAttack()
    {
        _attackState = AttackState.None;
        _usingProceduralAttack = false;
        _frameIndex = 0;
        _frameTimer = 0f;
        RestoreScalePulse();
        if (_slashVfxRenderer != null) _slashVfxRenderer.enabled = false;
    }

    private void RestoreScalePulse()
    {
        if (_hasScalePulse && spriteRenderer != null)
        {
            spriteRenderer.transform.localScale = _scaleBeforeAttack;
            _hasScalePulse = false;
        }
    }

    private void UpdateFacing(Vector2 screenInput)
    {
        bool facingRight = currentFacing == FacingDirection.SE || currentFacing == FacingDirection.NE;
        bool facingBack = currentFacing == FacingDirection.NE || currentFacing == FacingDirection.NW;

        if (Mathf.Abs(screenInput.x) > 0.01f) facingRight = screenInput.x > 0f;
        if (Mathf.Abs(screenInput.y) > 0.01f) facingBack = screenInput.y > 0f;

        currentFacing = facingBack
            ? (facingRight ? FacingDirection.NE : FacingDirection.NW)
            : (facingRight ? FacingDirection.SE : FacingDirection.SW);
    }

    private Sprite[] GetActiveFrames()
    {
        if (_attackState == AttackState.UnarmedPunch && !_usingProceduralAttack) return GetPunchFrames(currentFacing);
        if (_attackState == AttackState.MeleeSwing && !_usingProceduralAttack) return GetMeleeFrames(currentFacing);
        return GetWalkFrames(currentFacing);
    }

    private Sprite[] GetWalkFrames(FacingDirection dir)
    {
        OutfitDefinition25D def = ActiveOutfitDef;
        if (def != null)
        {
            Sprite[] f = def.GetWalkFrames(dir);
            if (f != null && f.Length > 0) return f;
        }
        switch (dir)
        {
            case FacingDirection.SW: return walkSW;
            case FacingDirection.NE: return walkNE;
            case FacingDirection.NW: return walkNW;
            default: return walkSE;
        }
    }

    private Sprite[] GetPunchFrames(FacingDirection dir)
    {
        OutfitDefinition25D def = ActiveOutfitDef;
        if (def != null && def.HasCustomPunch(dir)) return def.GetPunchFrames(dir);
        return GetWalkFrames(dir);
    }

    private Sprite[] GetMeleeFrames(FacingDirection dir)
    {
        OutfitDefinition25D def = ActiveOutfitDef;
        if (def != null && def.HasCustomMelee(dir)) return def.GetMeleeFrames(dir);
        return GetWalkFrames(dir);
    }

    private void ApplyCurrentFrame()
    {
        if (spriteRenderer == null) return;
        Sprite[] frames = GetActiveFrames();
        if (frames == null || frames.Length == 0) return;

        // During procedural attacks, stay on frame 0 (idle) or brief lunge step of THIS outfit!
        int idx;
        if (IsAttacking && _usingProceduralAttack)
        {
            idx = (frames.Length > 2 && (_frameIndex == 2 || _frameIndex == 3)) ? 1 : 0;
            ApplyProceduralScalePulse();
        }
        else
        {
            idx = Mathf.Clamp(_frameIndex, 0, frames.Length - 1);
        }

        Sprite sprite = frames[idx];
        if (sprite != null && spriteRenderer.sprite != sprite)
        {
            spriteRenderer.sprite = sprite;
        }
        spriteRenderer.flipX = false;
        UpdateHeldWeaponVisual();
        UpdateHeldShieldVisual();
        UpdateSlashVfx();
    }

    private void EnsureHeldShieldRenderer()
    {
        if (_heldShieldRenderer != null) return;
        GameObject sGo = new GameObject("HeldShieldVisual");
        sGo.transform.SetParent(transform, false);
        _heldShieldRenderer = sGo.AddComponent<SpriteRenderer>();
        _heldShieldRenderer.enabled = false;
        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            _heldShieldRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
    }

    private void UpdateHeldShieldVisual()
    {
        if (_heldShieldRenderer == null) return;
        if (_weaponVisualHidden || _loadedShieldSprite == null || spriteRenderer == null)
        {
            _heldShieldRenderer.enabled = false;
            return;
        }

        _heldShieldRenderer.enabled = true;
        if (_heldShieldRenderer.sprite != _loadedShieldSprite)
            _heldShieldRenderer.sprite = _loadedShieldSprite;

        float bobY = _frameIndex > 0 ? ((_frameIndex % 2 == 0) ? 0.018f : -0.012f) : 0f;
        Vector2 offset;
        int orderDelta;
        switch (currentFacing)
        {
            case FacingDirection.SW: offset = new Vector2( 0.24f, 0.56f + bobY); orderDelta =  2; break;
            case FacingDirection.NE: offset = new Vector2(-0.24f, 0.62f + bobY); orderDelta = -1; break;
            case FacingDirection.NW: offset = new Vector2( 0.22f, 0.62f + bobY); orderDelta = -1; break;
            default:                 offset = new Vector2(-0.24f, 0.56f + bobY); orderDelta =  2; break;
        }

        PlayerSkillSystem25D sk = GetComponent<PlayerSkillSystem25D>();
        float guardBoost = (sk != null && sk.IsAegisActive) ? 1.18f : 1.0f;
        _heldShieldRenderer.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
        _heldShieldRenderer.transform.localScale = Vector3.one * (0.95f * guardBoost);
        _heldShieldRenderer.sortingOrder = spriteRenderer.sortingOrder + orderDelta;
    }

    private void ApplyProceduralScalePulse()
    {
        if (!_hasScalePulse || spriteRenderer == null) return;
        float sx = 1f;
        float sy = 1f;
        switch (_frameIndex)
        {
            case 0: sx = 0.96f; sy = 1.03f; break; // anticipation
            case 1: sx = 0.92f; sy = 1.06f; break; // wind-up
            case 2: sx = 1.10f; sy = 0.93f; break; // explosive strike
            case 3: sx = 1.08f; sy = 0.95f; break; // follow-through
            case 4: sx = 1.03f; sy = 0.98f; break; // recover
            default: sx = 1f; sy = 1f; break;
        }
        spriteRenderer.transform.localScale = new Vector3(_scaleBeforeAttack.x * sx, _scaleBeforeAttack.y * sy, _scaleBeforeAttack.z);
    }

    private void UpdateHeldWeaponVisual()
    {
        if (heldWeaponRenderer == null) return;

        WeaponDefinition25D weapon = !_weaponVisualHidden ? ActiveWeaponDef : null;
        if (weapon == null)
        {
            heldWeaponRenderer.enabled = false;
            heldWeaponRenderer.color = Color.white;
            return;
        }

        WeaponDefinition25D.DirectionVisual dv = weapon.GetDirectionVisual(currentFacing);
        Sprite weapSprite = dv.sprite != null ? dv.sprite : knifeSE;
        if (weapSprite == null)
        {
            heldWeaponRenderer.enabled = false;
            return;
        }

        heldWeaponRenderer.enabled = true;
        heldWeaponRenderer.color = weapon.visualTint;
        if (heldWeaponRenderer.sprite != weapSprite)
        {
            heldWeaponRenderer.sprite = weapSprite;
        }

        Vector2 outfitDelta = ActiveOutfitDef != null ? ActiveOutfitDef.handOffsetDelta : Vector2.zero;
        Vector2 handPos;
        float angleZ;
        int orderDelta;

        if (_attackState == AttackState.MeleeSwing)
        {
            Vector3[] anchors = weapon.GetSwingAnchors(currentFacing);
            int f = Mathf.Clamp(_frameIndex, 0, anchors.Length - 1);
            handPos = new Vector2(anchors[f].x, anchors[f].y) + outfitDelta;
            angleZ = anchors[f].z;
            orderDelta = dv.attackSortDelta != 0 ? dv.attackSortDelta : 1;
        }
        else
        {
            float bobY = _frameIndex > 0 ? ((_frameIndex % 2 == 0) ? 0.022f : -0.014f) : 0f;
            handPos = dv.idleHandOffset + outfitDelta + new Vector2(0f, bobY);
            angleZ = dv.idleAngleZ;
            orderDelta = dv.idleSortDelta != 0 ? dv.idleSortDelta : 1;
        }

        float weaponScale = Mathf.Max(0.1f, weapon.visualScale);
        heldWeaponRenderer.transform.localScale = Vector3.one * weaponScale;
        Quaternion rot = Quaternion.Euler(0f, 0f, angleZ);

        // Rotate weapon cleanly around its handle grip UV inside the player's fist!
        Vector3 centerOffset = Vector3.zero;
        if (weapSprite.pixelsPerUnit > 0f)
        {
            Vector2 spriteSize = new Vector2(weapSprite.rect.width, weapSprite.rect.height) / weapSprite.pixelsPerUnit;
            Vector2 pivotUV = new Vector2(
                weapSprite.pivot.x / Mathf.Max(1f, weapSprite.rect.width),
                weapSprite.pivot.y / Mathf.Max(1f, weapSprite.rect.height));
            Vector2 gripFromPivot = Vector2.Scale(dv.gripUV - pivotUV, spriteSize) * weaponScale;
            centerOffset = rot * new Vector3(gripFromPivot.x, gripFromPivot.y, 0f);
        }

        heldWeaponRenderer.transform.localPosition = new Vector3(handPos.x, handPos.y, 0f) - centerOffset;
        heldWeaponRenderer.transform.localRotation = rot;
        heldWeaponRenderer.sortingOrder = spriteRenderer.sortingOrder + orderDelta;
    }

    private void EnsureSlashVfxRenderer()
    {
        if (_slashVfxRenderer != null) return;
        GameObject vfxGo = new GameObject("AttackSlashVFX");
        vfxGo.transform.SetParent(transform, false);
        _slashVfxRenderer = vfxGo.AddComponent<SpriteRenderer>();
        _slashVfxRenderer.enabled = false;
        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            _slashVfxRenderer.sharedMaterial = spriteRenderer.sharedMaterial;

        _slashArcTex = BuildSlashArcTexture(96);
        _slashArcSprite = Sprite.Create(_slashArcTex, new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f), 64f);
        _punchBurstTex = BuildPunchBurstTexture(64);
        _punchBurstSprite = Sprite.Create(_punchBurstTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
    }

    private void UpdateSlashVfx()
    {
        if (_slashVfxRenderer == null) return;

        bool activeFrame = IsAttacking && (_frameIndex == 2 || _frameIndex == 3 || _frameIndex == 4);
        if (!activeFrame)
        {
            _slashVfxRenderer.enabled = false;
            return;
        }

        float alpha = _frameIndex == 2 ? 0.92f : (_frameIndex == 3 ? 0.72f : 0.34f);
        float scaleBoost = _frameIndex == 2 ? 1.0f : (_frameIndex == 3 ? 1.12f : 1.22f);

        Vector2 dirVec;
        float rotZ;
        switch (currentFacing)
        {
            case FacingDirection.SW: dirVec = new Vector2(-0.56f, 0.56f); rotZ = 148f; break;
            case FacingDirection.NE: dirVec = new Vector2( 0.54f, 0.86f); rotZ =  36f; break;
            case FacingDirection.NW: dirVec = new Vector2(-0.54f, 0.86f); rotZ = 144f; break;
            default:                 dirVec = new Vector2( 0.56f, 0.56f); rotZ = -32f; break;
        }

        if (_attackState == AttackState.MeleeSwing)
        {
            WeaponDefinition25D weapon = ActiveWeaponDef;
            if (weapon != null && !weapon.showSlashTrail)
            {
                _slashVfxRenderer.enabled = false;
                return;
            }
            Color c = weapon != null ? weapon.slashTrailColor : new Color(0.92f, 0.96f, 1f, 0.85f);
            float rad = weapon != null ? weapon.slashArcRadius : 0.62f;
            _slashVfxRenderer.sprite = _slashArcSprite;
            _slashVfxRenderer.color = new Color(c.r, c.g, c.b, c.a * alpha);
            _slashVfxRenderer.transform.localScale = Vector3.one * (rad * scaleBoost);
            _slashVfxRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ + (_frameIndex - 2) * (dirVec.x >= 0f ? -14f : 14f));
        }
        else
        {
            // Punch burst VFX — pops strongly on procedural punch in BrownJacket / CodeHoodie / future outfits!
            _slashVfxRenderer.sprite = _punchBurstSprite;
            _slashVfxRenderer.color = new Color(1.0f, 0.90f, 0.56f, alpha * (_usingProceduralAttack ? 1f : 0.65f));
            _slashVfxRenderer.transform.localScale = Vector3.one * (0.68f * scaleBoost);
            _slashVfxRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        }

        _slashVfxRenderer.transform.localPosition = new Vector3(dirVec.x, dirVec.y, 0f);
        _slashVfxRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 0) + 3;
        _slashVfxRenderer.enabled = true;
    }

    private static Texture2D BuildSlashArcTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                // Wide glowing crescent covering -72°..+72° along +X axis
                float angFactor = Mathf.Clamp01(1f - Mathf.Abs(ang) / 76f);
                float outer = Mathf.Clamp01((0.92f - dist) / 0.14f);
                float inner = Mathf.Clamp01((dist - (0.58f + (1f - angFactor) * 0.22f)) / 0.16f);
                float a = Mathf.Clamp01(angFactor * outer * inner * 1.35f);
                float core = Mathf.Clamp01(a * 1.4f);
                tex.SetPixel(x, y, new Color(1f, Mathf.Lerp(0.92f, 1f, core), 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildPunchBurstTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float rays = 0.72f + 0.28f * Mathf.Cos(ang * 8f);
                float a = Mathf.Clamp01((rays - dist) / 0.35f);
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 0.96f, 0.80f, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
