using UnityEngine;

/// <summary>
/// Data-driven outfit / armor definition for the main character.
/// If punch/melee sheets are omitted, PlayerSpriteAnimator25D NEVER falls back to the wrong outfit —
/// it stays on THIS outfit's sprite and plays a snappy procedural attack motion + slash/impact VFX.
/// Create via: Right-click -> Create -> Fantasia -> Equipment -> Outfit / Armor Definition.
/// </summary>
[CreateAssetMenu(fileName = "Outfit_", menuName = "Fantasia/Equipment/Outfit or Armor Definition")]
public class OutfitDefinition25D : ScriptableObject
{
    [Header("Identity & Stats")]
    public string outfitId = "black_tactical";
    public string displayName = "Đồ chiến thuật đen";
    [TextArea(2, 3)] public string description = "";
    public bool isArmor = false;
    public int defenseBonus = 0;
    public int maxHpBonus = 0;
    public int priceGold = 0;
    public bool selectableInWardrobe = true;
    public Texture2D icon;
    public Texture2D portrait;

    [Header("Walk Sprites (8 frames per direction — required)")]
    public Sprite[] walkSE;
    public Sprite[] walkSW;
    public Sprite[] walkNE;
    public Sprite[] walkNW;

    [Header("Optional Punch Sprites (leave empty for safe procedural attack on THIS outfit!)")]
    public Sprite[] punchSE;
    public Sprite[] punchSW;
    public Sprite[] punchNE;
    public Sprite[] punchNW;

    [Header("Optional Melee Swing Sprites (leave empty for safe procedural attack on THIS outfit!)")]
    public Sprite[] meleeSE;
    public Sprite[] meleeSW;
    public Sprite[] meleeNE;
    public Sprite[] meleeNW;

    [Header("Optional Hand Alignment Offset (for bulky armor)")]
    public Vector2 handOffsetDelta = Vector2.zero;

    public Sprite[] GetWalkFrames(PlayerSpriteAnimator25D.FacingDirection dir)
    {
        switch (dir)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SW: return walkSW;
            case PlayerSpriteAnimator25D.FacingDirection.NE: return walkNE;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return walkNW;
            default: return walkSE;
        }
    }

    public Sprite[] GetPunchFrames(PlayerSpriteAnimator25D.FacingDirection dir)
    {
        switch (dir)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SW: return punchSW;
            case PlayerSpriteAnimator25D.FacingDirection.NE: return punchNE;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return punchNW;
            default: return punchSE;
        }
    }

    public Sprite[] GetMeleeFrames(PlayerSpriteAnimator25D.FacingDirection dir)
    {
        switch (dir)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SW: return meleeSW;
            case PlayerSpriteAnimator25D.FacingDirection.NE: return meleeNE;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return meleeNW;
            default: return meleeSE;
        }
    }

    public bool HasCustomPunch(PlayerSpriteAnimator25D.FacingDirection dir)
    {
        Sprite[] f = GetPunchFrames(dir);
        return f != null && f.Length > 0;
    }

    public bool HasCustomMelee(PlayerSpriteAnimator25D.FacingDirection dir)
    {
        Sprite[] f = GetMeleeFrames(dir);
        return f != null && f.Length > 0;
    }

    public static OutfitDefinition25D CreateRuntime(
        string id,
        string displayName,
        Sprite[] wSE, Sprite[] wSW, Sprite[] wNE, Sprite[] wNW,
        Sprite[] pSE = null, Sprite[] pSW = null, Sprite[] pNE = null, Sprite[] pNW = null,
        Sprite[] mSE = null, Sprite[] mSW = null, Sprite[] mNE = null, Sprite[] mNW = null,
        bool isArmor = false,
        int defenseBonus = 0,
        int maxHpBonus = 0)
    {
        OutfitDefinition25D def = CreateInstance<OutfitDefinition25D>();
        def.hideFlags = HideFlags.HideAndDontSave;
        def.outfitId = id;
        def.displayName = displayName;
        def.isArmor = isArmor;
        def.defenseBonus = defenseBonus;
        def.maxHpBonus = maxHpBonus;
        def.walkSE = wSE; def.walkSW = wSW; def.walkNE = wNE; def.walkNW = wNW;
        def.punchSE = pSE; def.punchSW = pSW; def.punchNE = pNE; def.punchNW = pNW;
        def.meleeSE = mSE; def.meleeSW = mSW; def.meleeNE = mNE; def.meleeNW = mNW;
        return def;
    }
}
