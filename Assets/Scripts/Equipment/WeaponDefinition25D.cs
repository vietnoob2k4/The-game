using System;
using UnityEngine;

/// <summary>
/// Data-driven weapon definition supporting arbitrary future melee/ranged weapons:
/// Dagger, Sword, Greatsword, Katana, Spear, Axe, Hammer, Staff, Bow, etc.
/// Create via: Right-click -> Create -> Fantasia -> Equipment -> Weapon Definition.
/// </summary>
[CreateAssetMenu(fileName = "Weapon_", menuName = "Fantasia/Equipment/Weapon Definition")]
public class WeaponDefinition25D : ScriptableObject
{
    public enum WeaponKind
    {
        Dagger,
        Sword,
        Greatsword,
        Katana,
        Spear,
        Axe,
        Hammer,
        Staff,
        Bow,
        Custom
    }

    public enum AttackMotionStyle
    {
        Slash1H,
        HeavySwing2H,
        Thrust,
        Overhead,
        Punch
    }

    [Serializable]
    public struct DirectionVisual
    {
        public Sprite sprite;
        [Tooltip("Normalized (0..1) grip coordinate inside the sprite rect where the player's fist grabs the handle.")]
        public Vector2 gripUV;
        [Tooltip("Idle/walk fist anchor offset relative to player origin.")]
        public Vector2 idleHandOffset;
        [Tooltip("Idle/walk weapon rotation around Z (degrees).")]
        public float idleAngleZ;
        [Tooltip("SortingOrder offset relative to player sprite (+1 = in front, -1 = behind back).")]
        public int idleSortDelta;
        [Tooltip("Optional custom 6-step swing anchors (x=handX, y=handY, z=angleZ). Leave empty to use motionStyle preset.")]
        public Vector3[] customSwingAnchors;
        [Tooltip("Optional override sort delta while attacking (0 uses default +1).")]
        public int attackSortDelta;
    }

    [Header("Identity & Combat Stats")]
    public string weaponId = "iron_sword";
    public string displayName = "Kiếm Sắt";
    [TextArea(2, 4)] public string description = "Thanh kiếm sắt chắc chắn.";
    public WeaponKind kind = WeaponKind.Sword;
    public AttackMotionStyle motionStyle = AttackMotionStyle.Slash1H;
    public int attackBonus = 8;
    [Min(0.3f)] public float attackSpeedMultiplier = 1.0f;
    [Min(0.8f)] public float attackRange = 1.55f;
    public int priceGold = 80;
    public Texture2D icon;

    [Header("Visual Presentation")]
    [Min(0.1f)] public float visualScale = 1.35f;
    public Color visualTint = Color.white;
    public Color slashTrailColor = new Color(0.92f, 0.96f, 1.0f, 0.85f);
    [Min(0.2f)] public float slashArcRadius = 0.88f;
    public bool showSlashTrail = true;

    [Header("4-Direction Sprites & Hand Anchors")]
    public DirectionVisual dirSE;
    public DirectionVisual dirSW;
    public DirectionVisual dirNE;
    public DirectionVisual dirNW;

    public DirectionVisual GetDirectionVisual(PlayerSpriteAnimator25D.FacingDirection facing)
    {
        switch (facing)
        {
            case PlayerSpriteAnimator25D.FacingDirection.SW: return dirSW;
            case PlayerSpriteAnimator25D.FacingDirection.NE: return dirNE;
            case PlayerSpriteAnimator25D.FacingDirection.NW: return dirNW;
            default: return dirSE;
        }
    }

    public Vector3[] GetSwingAnchors(PlayerSpriteAnimator25D.FacingDirection facing)
    {
        DirectionVisual dv = GetDirectionVisual(facing);
        if (dv.customSwingAnchors != null && dv.customSwingAnchors.Length > 0)
            return dv.customSwingAnchors;
        return GetDefaultSwingAnchors(motionStyle, facing);
    }

    // Exact fist anchors matched to 168x189 hero frames (also work seamlessly as procedural motion curves!)
    private static readonly Vector3[] Slash1H_SE =
    {
        new Vector3( 0.233f, 0.850f,  48f),
        new Vector3(-0.208f, 0.960f,  78f),
        new Vector3( 0.325f, 0.817f,  25f),
        new Vector3( 0.317f, 0.608f, -22f),
        new Vector3( 0.333f, 0.667f, -14f),
        new Vector3( 0.254f, 0.850f,  40f),
    };
    private static readonly Vector3[] Slash1H_SW =
    {
        new Vector3(-0.250f, 0.850f, -48f),
        new Vector3(-0.250f, 0.925f, -72f),
        new Vector3(-0.358f, 0.800f, -25f),
        new Vector3(-0.317f, 0.608f,  22f),
        new Vector3(-0.325f, 0.658f,  14f),
        new Vector3(-0.242f, 0.850f, -40f),
    };
    private static readonly Vector3[] Slash1H_NE =
    {
        new Vector3( 0.217f, 0.875f,  10f),
        new Vector3( 0.250f, 1.000f,  32f),
        new Vector3( 0.308f, 0.917f, -12f),
        new Vector3( 0.367f, 0.650f, -72f),
        new Vector3( 0.383f, 0.683f, -62f),
        new Vector3( 0.233f, 0.875f,   6f),
    };
    private static readonly Vector3[] Slash1H_NW =
    {
        new Vector3(-0.233f, 0.867f, -10f),
        new Vector3(-0.183f, 1.025f, -32f),
        new Vector3(-0.333f, 0.900f,  12f),
        new Vector3(-0.383f, 0.642f,  72f),
        new Vector3(-0.375f, 0.675f,  62f),
        new Vector3(-0.217f, 0.867f,  -6f),
    };

    private static readonly Vector3[] Heavy_SE =
    {
        new Vector3( 0.14f, 0.86f,  78f),
        new Vector3(-0.12f, 1.04f, 118f),
        new Vector3( 0.26f, 0.96f,  52f),
        new Vector3( 0.38f, 0.56f, -44f),
        new Vector3( 0.36f, 0.60f, -36f),
        new Vector3( 0.22f, 0.72f,  18f),
    };
    private static readonly Vector3[] Heavy_SW =
    {
        new Vector3(-0.14f, 0.86f, -78f),
        new Vector3( 0.12f, 1.04f,-118f),
        new Vector3(-0.26f, 0.96f, -52f),
        new Vector3(-0.38f, 0.56f,  44f),
        new Vector3(-0.36f, 0.60f,  36f),
        new Vector3(-0.22f, 0.72f, -18f),
    };
    private static readonly Vector3[] Heavy_NE =
    {
        new Vector3( 0.16f, 0.92f,  45f),
        new Vector3( 0.08f, 1.08f,  86f),
        new Vector3( 0.32f, 0.94f,   8f),
        new Vector3( 0.42f, 0.58f, -86f),
        new Vector3( 0.38f, 0.64f, -72f),
        new Vector3( 0.22f, 0.78f,  -8f),
    };
    private static readonly Vector3[] Heavy_NW =
    {
        new Vector3(-0.16f, 0.92f, -45f),
        new Vector3(-0.08f, 1.08f, -86f),
        new Vector3(-0.32f, 0.94f,  -8f),
        new Vector3(-0.42f, 0.58f,  86f),
        new Vector3(-0.38f, 0.64f,  72f),
        new Vector3(-0.22f, 0.78f,   8f),
    };

    private static readonly Vector3[] Thrust_SE =
    {
        new Vector3( 0.08f, 0.58f, -12f),
        new Vector3( 0.02f, 0.56f, -14f),
        new Vector3( 0.42f, 0.50f, -18f),
        new Vector3( 0.54f, 0.46f, -20f),
        new Vector3( 0.36f, 0.52f, -16f),
        new Vector3( 0.20f, 0.54f,  10f),
    };
    private static readonly Vector3[] Thrust_SW =
    {
        new Vector3(-0.08f, 0.58f,  12f),
        new Vector3(-0.02f, 0.56f,  14f),
        new Vector3(-0.42f, 0.50f,  18f),
        new Vector3(-0.54f, 0.46f,  20f),
        new Vector3(-0.36f, 0.52f,  16f),
        new Vector3(-0.20f, 0.54f, -10f),
    };
    private static readonly Vector3[] Thrust_NE =
    {
        new Vector3( 0.12f, 0.50f,  28f),
        new Vector3( 0.06f, 0.48f,  30f),
        new Vector3( 0.44f, 0.64f,  26f),
        new Vector3( 0.56f, 0.72f,  24f),
        new Vector3( 0.36f, 0.60f,  22f),
        new Vector3( 0.20f, 0.50f,  -4f),
    };
    private static readonly Vector3[] Thrust_NW =
    {
        new Vector3(-0.12f, 0.50f, -28f),
        new Vector3(-0.06f, 0.48f, -30f),
        new Vector3(-0.44f, 0.64f, -26f),
        new Vector3(-0.56f, 0.72f, -24f),
        new Vector3(-0.36f, 0.60f, -22f),
        new Vector3(-0.20f, 0.50f,   4f),
    };

    private static readonly Vector3[] Overhead_SE =
    {
        new Vector3( 0.18f, 0.90f,  66f),
        new Vector3( 0.06f, 1.12f, 108f),
        new Vector3( 0.28f, 0.92f,  32f),
        new Vector3( 0.34f, 0.48f, -58f),
        new Vector3( 0.30f, 0.54f, -48f),
        new Vector3( 0.22f, 0.68f,  16f),
    };
    private static readonly Vector3[] Overhead_SW =
    {
        new Vector3(-0.18f, 0.90f, -66f),
        new Vector3(-0.06f, 1.12f,-108f),
        new Vector3(-0.28f, 0.92f, -32f),
        new Vector3(-0.34f, 0.48f,  58f),
        new Vector3(-0.30f, 0.54f,  48f),
        new Vector3(-0.22f, 0.68f, -16f),
    };

    public static Vector3[] GetDefaultSwingAnchors(AttackMotionStyle style, PlayerSpriteAnimator25D.FacingDirection facing)
    {
        switch (style)
        {
            case AttackMotionStyle.HeavySwing2H:
                return facing == PlayerSpriteAnimator25D.FacingDirection.SE ? Heavy_SE
                    : (facing == PlayerSpriteAnimator25D.FacingDirection.SW ? Heavy_SW
                        : (facing == PlayerSpriteAnimator25D.FacingDirection.NE ? Heavy_NE : Heavy_NW));
            case AttackMotionStyle.Thrust:
                return facing == PlayerSpriteAnimator25D.FacingDirection.SE ? Thrust_SE
                    : (facing == PlayerSpriteAnimator25D.FacingDirection.SW ? Thrust_SW
                        : (facing == PlayerSpriteAnimator25D.FacingDirection.NE ? Thrust_NE : Thrust_NW));
            case AttackMotionStyle.Overhead:
                return facing == PlayerSpriteAnimator25D.FacingDirection.SE ? Overhead_SE
                    : (facing == PlayerSpriteAnimator25D.FacingDirection.SW ? Overhead_SW
                        : (facing == PlayerSpriteAnimator25D.FacingDirection.NE ? Heavy_NE : Heavy_NW));
            default:
                return facing == PlayerSpriteAnimator25D.FacingDirection.SE ? Slash1H_SE
                    : (facing == PlayerSpriteAnimator25D.FacingDirection.SW ? Slash1H_SW
                        : (facing == PlayerSpriteAnimator25D.FacingDirection.NE ? Slash1H_NE : Slash1H_NW));
        }
    }

    public static WeaponDefinition25D CreateRuntime(
        string id,
        string displayName,
        WeaponKind kind,
        AttackMotionStyle motionStyle,
        int attackBonus,
        float visualScale,
        Color visualTint,
        Color slashColor,
        float attackRange,
        float attackSpeed,
        Sprite se, Sprite sw, Sprite ne, Sprite nw,
        float slashArcRadius = 0.88f)
    {
        WeaponDefinition25D def = CreateInstance<WeaponDefinition25D>();
        def.hideFlags = HideFlags.HideAndDontSave;
        def.weaponId = id;
        def.displayName = displayName;
        def.kind = kind;
        def.motionStyle = motionStyle;
        def.attackBonus = attackBonus;
        def.visualScale = visualScale;
        def.visualTint = visualTint;
        def.slashTrailColor = slashColor;
        def.slashArcRadius = slashArcRadius;
        def.attackRange = attackRange;
        def.attackSpeedMultiplier = attackSpeed;

        def.dirSE = new DirectionVisual { sprite = se, gripUV = new Vector2(0.23f, 0.70f), idleHandOffset = new Vector2( 0.19f, 0.52f), idleAngleZ =  24f, idleSortDelta = 1, attackSortDelta = 1 };
        def.dirSW = new DirectionVisual { sprite = sw, gripUV = new Vector2(0.77f, 0.70f), idleHandOffset = new Vector2(-0.20f, 0.52f), idleAngleZ = -24f, idleSortDelta = 1, attackSortDelta = 1 };
        def.dirNE = new DirectionVisual { sprite = ne, gripUV = new Vector2(0.24f, 0.27f), idleHandOffset = new Vector2( 0.19f, 0.45f), idleAngleZ =  -6f, idleSortDelta = 1, attackSortDelta = 1 };
        def.dirNW = new DirectionVisual { sprite = nw, gripUV = new Vector2(0.76f, 0.27f), idleHandOffset = new Vector2(-0.19f, 0.45f), idleAngleZ =   6f, idleSortDelta = 1, attackSortDelta = 1 };
        return def;
    }
}
