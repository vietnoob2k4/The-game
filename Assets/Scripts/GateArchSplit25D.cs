using UnityEngine;

/// <summary>
/// Splits a single isometric gate / torii / archway SpriteRenderer at runtime (without
/// requiring Texture Read/Write or modifying source PNG/.meta assets) into:
///   - LeftPillar  (depth-sorted at its own real ground foot Y)
///   - RightPillar (depth-sorted at its own real ground foot Y)
///   - OverheadArch (rendered above players/NPCs walking through the doorway)
///   - Optional ThresholdStep (center stone step drawn at ground level when present)
///
/// The original parent GameObject keeps its exact name, Transform, and anchors so
/// ZoneTransitionManager25D and minimap lookups remain completely unchanged.
/// </summary>
[DisallowMultipleComponent]
public class GateArchSplit25D : MonoBehaviour
{
    public const int BridgeGroundOrder = -14000;
    public const int GateStepGroundOrder = -13950;

    [Header("Normalized Split Ratios (0 = bottom, 1 = top)")]
    [SerializeField, Range(0.15f, 0.85f)] private float archSplitY = 0.45f;
    [SerializeField, Range(0.25f, 0.75f)] private float pillarSplitX = 0.50f;
    [SerializeField, Range(0f, 0.40f)] private float leftFootUVY = 0.20f;
    [SerializeField, Range(0f, 0.40f)] private float rightFootUVY = 0.03f;
    [SerializeField, Range(0f, 0.40f)] private float stepTopUVY = 0f;
    [SerializeField, Range(0.20f, 0.48f)] private float stepMinUVX = 0.34f;
    [SerializeField, Range(0.52f, 0.80f)] private float stepMaxUVX = 0.66f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private float overheadFrontBias = 0.22f;

    private const string SplitContainerName = "__GateSplit";

    private Sprite _leftSprite;
    private Sprite _rightSprite;
    private Sprite _overheadSprite;
    private Sprite _stepSprite;
    private SpriteRenderer _sourceSr;
    private SpriteRenderer _leftSr;
    private SpriteRenderer _rightSr;
    private SpriteRenderer _overheadSr;
    private SpriteRenderer _stepSr;
    private bool _built;

    private struct GateProfile
    {
        public float archSplitY;
        public float pillarSplitX;
        public float leftFootY;
        public float rightFootY;
        public float stepTopY;
        public float stepMinX;
        public float stepMaxX;
        public float overheadFrontBias;
    }

    public static GateArchSplit25D Apply(GameObject gateGo, float sortScale = 100f)
    {
        if (gateGo == null) return null;
        SpriteRenderer sr = gateGo.GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return null;

        GateArchSplit25D existing = gateGo.GetComponent<GateArchSplit25D>();
        if (existing != null)
        {
            existing.sortScale = sortScale;
            existing.Rebuild();
            return existing;
        }

        GateArchSplit25D splitter = gateGo.AddComponent<GateArchSplit25D>();
        splitter.sortScale = sortScale;
        splitter.ApplyProfileForSprite(sr.sprite.name);
        splitter.Rebuild();
        return splitter;
    }

    private void ApplyProfileForSprite(string spriteName)
    {
        GateProfile p = ResolveProfile(spriteName);
        archSplitY = p.archSplitY;
        pillarSplitX = p.pillarSplitX;
        leftFootUVY = p.leftFootY;
        rightFootUVY = p.rightFootY;
        stepTopUVY = p.stepTopY;
        stepMinUVX = p.stepMinX;
        stepMaxUVX = p.stepMaxX;
        overheadFrontBias = p.overheadFrontBias;
    }

    private static GateProfile ResolveProfile(string spriteName)
    {
        string n = (spriteName ?? string.Empty).ToLowerInvariant();

        // Pre-flipped light-balanced SW Vietnamese gate (Vạn Xuân Thành North Gate)
        if (n.Contains("vx_gate_sw"))
        {
            return new GateProfile
            {
                archSplitY = 0.53f,
                pillarSplitX = 0.50f,
                leftFootY = 0.12f,
                rightFootY = 0.03f,
                stepTopY = 0.30f,
                stepMinX = 0.36f,
                stepMaxX = 0.64f,
                overheadFrontBias = 0.25f
            };
        }

        // Traditional Vietnamese village brick gate with curved stone steps
        if (n.Contains("vn_village_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.53f,
                pillarSplitX = 0.50f,
                leftFootY = 0.03f,
                rightFootY = 0.12f,
                stepTopY = 0.30f,
                stepMinX = 0.36f,
                stepMaxX = 0.64f,
                overheadFrontBias = 0.25f
            };
        }

        // Fortified Shinobi timber gate with stone threshold steps
        if (n.Contains("ninja_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.46f,
                pillarSplitX = 0.50f,
                leftFootY = 0.04f,
                rightFootY = 0.18f,
                stepTopY = 0.22f,
                stepMinX = 0.38f,
                stepMaxX = 0.62f,
                overheadFrontBias = 0.22f
            };
        }

        // Skeleton Realm twin bone-pillar skull arch
        if (n.Contains("skeleton_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.56f,
                pillarSplitX = 0.50f,
                leftFootY = 0.02f,
                rightFootY = 0.24f,
                stepTopY = 0f,
                stepMinX = 0.35f,
                stepMaxX = 0.65f,
                overheadFrontBias = 0.22f
            };
        }

        // Centaur Village 2:1 NW-SE carved stone & thatched timber tribal archway
        if (n.Contains("centaur_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.57f,
                pillarSplitX = 0.49f,
                leftFootY = 0.28f,
                rightFootY = 0.03f,
                stepTopY = 0f,
                stepMinX = 0.34f,
                stepMaxX = 0.66f,
                overheadFrontBias = 0.26f
            };
        }

        // Ancient Chinese Imperial 4-pillar Paifang archway
        if (n.Contains("china_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.51f,
                pillarSplitX = 0.46f,
                leftFootY = 0.20f,
                rightFootY = 0.03f,
                stepTopY = 0f,
                stepMinX = 0.35f,
                stepMaxX = 0.65f,
                overheadFrontBias = 0.24f
            };
        }

        // Twin-pillar curved roof gates / torii (Japan, Miko Shrine)
        if (n.Contains("torii") || n.Contains("miko_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.45f,
                pillarSplitX = 0.50f,
                leftFootY = 0.20f,
                rightFootY = 0.03f,
                stepTopY = 0f,
                stepMinX = 0.35f,
                stepMaxX = 0.65f,
                overheadFrontBias = 0.24f
            };
        }

        // Brutalist twin-pylon concrete portal gatehouse (cantilever overhang at v=0.40)
        if (n.Contains("brutal_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.40f,
                pillarSplitX = 0.46f,
                leftFootY = 0.21f,
                rightFootY = 0.05f,
                stepTopY = 0f,
                stepMinX = 0.35f,
                stepMaxX = 0.65f,
                overheadFrontBias = 0.24f
            };
        }

        // Amazon mossy carved limestone temple archway
        if (n.Contains("amazon_gate"))
        {
            return new GateProfile
            {
                archSplitY = 0.44f,
                pillarSplitX = 0.50f,
                leftFootY = 0.24f,
                rightFootY = 0.04f,
                stepTopY = 0f,
                stepMinX = 0.35f,
                stepMaxX = 0.65f,
                overheadFrontBias = 0.26f
            };
        }

        // Rocky cavern / tunnel entrances (Dragon Cave, Minotaur Cave)
        if (n.Contains("cave_entrance"))
        {
            return new GateProfile
            {
                archSplitY = 0.44f,
                pillarSplitX = 0.50f,
                leftFootY = 0.16f,
                rightFootY = 0.08f,
                stepTopY = 0f,
                stepMinX = 0.35f,
                stepMaxX = 0.65f,
                overheadFrontBias = 0.28f
            };
        }

        // Fortified castle-tower gates (City, Arena, Beach, Desert, Ice)
        return new GateProfile
        {
            archSplitY = 0.35f,
            pillarSplitX = 0.50f,
            leftFootY = 0.21f,
            rightFootY = 0.03f,
            stepTopY = 0f,
            stepMinX = 0.35f,
            stepMaxX = 0.65f,
            overheadFrontBias = 0.24f
        };
    }

    private void Awake()
    {
        if (!_built)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                ApplyProfileForSprite(sr.sprite.name);
                Rebuild();
            }
        }
    }

    public void Rebuild()
    {
        _sourceSr = GetComponent<SpriteRenderer>();
        if (_sourceSr == null || _sourceSr.sprite == null) return;

        Sprite src = _sourceSr.sprite;
        Texture2D tex = src.texture;
        if (tex == null) return;

        ClearGenerated();

        Rect r = src.rect;
        float ppu = src.pixelsPerUnit > 0f ? src.pixelsPerUnit : 100f;
        Vector2 srcPivotPx = src.pivot; // pixels from rect bottom-left
        bool flipped = _sourceSr.flipX;

        int splitYPx = Mathf.Clamp(Mathf.RoundToInt(r.height * archSplitY), 2, Mathf.Max(2, Mathf.RoundToInt(r.height) - 2));
        int splitXPx = Mathf.Clamp(Mathf.RoundToInt(r.width * pillarSplitX), 2, Mathf.Max(2, Mathf.RoundToInt(r.width) - 2));

        // Holder localScale.x = -1 mirrors sub-rects around the origin, so each part keeps its own foot UV Y.
        float leftFootLocalUVY = leftFootUVY;
        float rightFootLocalUVY = rightFootUVY;

        GameObject holder = new GameObject(SplitContainerName);
        holder.transform.SetParent(transform, false);

        Material mat = _sourceSr.sharedMaterial;
        Color tint = _sourceSr.color;
        int sortingLayerId = _sourceSr.sortingLayerID;

        // 1. Overhead arch / roof / lintel (covers full width above archSplitY)
        Rect overheadRect = new Rect(r.x, r.y + splitYPx, r.width, r.height - splitYPx);
        Vector2 overheadPivot = new Vector2(
            srcPivotPx.x / Mathf.Max(1f, overheadRect.width),
            (srcPivotPx.y - splitYPx) / Mathf.Max(1f, overheadRect.height));
        _overheadSprite = Sprite.Create(tex, overheadRect, overheadPivot, ppu, 0, SpriteMeshType.FullRect);
        _overheadSr = CreatePart("OverheadArch", holder.transform, _overheadSprite, mat, tint, sortingLayerId, flipped);

        // 2. Left pillar (bottom-left quadrant below archSplitY)
        Rect leftRect = new Rect(r.x, r.y, splitXPx, splitYPx);
        Vector2 leftPivot = new Vector2(
            srcPivotPx.x / Mathf.Max(1f, leftRect.width),
            srcPivotPx.y / Mathf.Max(1f, leftRect.height));
        _leftSprite = Sprite.Create(tex, leftRect, leftPivot, ppu, 0, SpriteMeshType.FullRect);
        _leftSr = CreatePart("LeftPillar", holder.transform, _leftSprite, mat, tint, sortingLayerId, flipped);

        // 3. Right pillar (bottom-right quadrant below archSplitY)
        float rightW = r.width - splitXPx;
        Rect rightRect = new Rect(r.x + splitXPx, r.y, rightW, splitYPx);
        Vector2 rightPivot = new Vector2(
            (srcPivotPx.x - splitXPx) / Mathf.Max(1f, rightRect.width),
            srcPivotPx.y / Mathf.Max(1f, rightRect.height));
        _rightSprite = Sprite.Create(tex, rightRect, rightPivot, ppu, 0, SpriteMeshType.FullRect);
        _rightSr = CreatePart("RightPillar", holder.transform, _rightSprite, mat, tint, sortingLayerId, flipped);

        // Mirror left/right sub-sprite world placement when flipX is enabled
        if (flipped)
        {
            // Unity's flipX flips around the sprite's own pivot. Since pivot was offset outside [0..1]
            // relative to the left/right sub-rect, position the flipped child explicitly with flipX=false
            // using localScale.x = -1 on the holder so ALL parts mirror identically around the gate center!
            holder.transform.localScale = new Vector3(-1f, 1f, 1f);
            _overheadSr.flipX = false;
            _leftSr.flipX = false;
            _rightSr.flipX = false;
        }

        // 4. Optional flat stone threshold step rendered at ground level (below player feet!)
        if (stepTopUVY > 0.05f)
        {
            int sx0 = Mathf.Clamp(Mathf.RoundToInt(r.width * stepMinUVX), 0, Mathf.RoundToInt(r.width) - 2);
            int sx1 = Mathf.Clamp(Mathf.RoundToInt(r.width * stepMaxUVX), sx0 + 2, Mathf.RoundToInt(r.width));
            int stepH = Mathf.Clamp(Mathf.RoundToInt(r.height * stepTopUVY), 2, splitYPx);
            Rect stepRect = new Rect(r.x + sx0, r.y, sx1 - sx0, stepH);
            Vector2 stepPivot = new Vector2(
                (srcPivotPx.x - sx0) / Mathf.Max(1f, stepRect.width),
                srcPivotPx.y / Mathf.Max(1f, stepRect.height));
            _stepSprite = Sprite.Create(tex, stepRect, stepPivot, ppu, 0, SpriteMeshType.FullRect);
            _stepSr = CreatePart("ThresholdStep", holder.transform, _stepSprite, mat, tint, sortingLayerId, false);
            _stepSr.sortingOrder = GateStepGroundOrder;
        }

        // Compute exact sorting orders from each pillar's REAL foot Y on screen
        float worldScaleY = Mathf.Abs(transform.localScale.y);
        float baseLocalY = transform.localPosition.y;
        float pivotUVY = srcPivotPx.y / Mathf.Max(1f, r.height);
        float spriteHeightUnits = (r.height / ppu) * worldScaleY;

        float leftFootOffsetY = (leftFootLocalUVY - pivotUVY) * spriteHeightUnits;
        float rightFootOffsetY = (rightFootLocalUVY - pivotUVY) * spriteHeightUnits;
        float frontFootLocalY = Mathf.Min(baseLocalY + leftFootOffsetY, baseLocalY + rightFootOffsetY);

        int leftOrder = -Mathf.RoundToInt((baseLocalY + leftFootOffsetY) * sortScale);
        int rightOrder = -Mathf.RoundToInt((baseLocalY + rightFootOffsetY) * sortScale);
        // Overhead arch stays strictly above a player walking through the doorway between both pillars,
        // while still letting a player standing well south of the gate render in front cleanly!
        int overheadOrder = -Mathf.RoundToInt((frontFootLocalY - overheadFrontBias * worldScaleY) * sortScale);

        if (_leftSr != null) _leftSr.sortingOrder = leftOrder;
        if (_rightSr != null) _rightSr.sortingOrder = rightOrder;
        if (_overheadSr != null) _overheadSr.sortingOrder = overheadOrder;

        // Hide original combined renderer while preserving Transform & object reference
        _sourceSr.enabled = false;
        _built = true;
    }

    private static SpriteRenderer CreatePart(
        string name,
        Transform parent,
        Sprite sprite,
        Material material,
        Color tint,
        int sortingLayerId,
        bool flipX)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (material != null) sr.sharedMaterial = material;
        sr.color = tint;
        sr.sortingLayerID = sortingLayerId;
        sr.flipX = flipX;
        return sr;
    }

    private void ClearGenerated()
    {
        Transform old = transform.Find(SplitContainerName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }
        if (_leftSprite != null) { DestroyObj(_leftSprite); _leftSprite = null; }
        if (_rightSprite != null) { DestroyObj(_rightSprite); _rightSprite = null; }
        if (_overheadSprite != null) { DestroyObj(_overheadSprite); _overheadSprite = null; }
        if (_stepSprite != null) { DestroyObj(_stepSprite); _stepSprite = null; }
        _built = false;
    }

    private static void DestroyObj(Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    private void OnDestroy()
    {
        if (_leftSprite != null) DestroyObj(_leftSprite);
        if (_rightSprite != null) DestroyObj(_rightSprite);
        if (_overheadSprite != null) DestroyObj(_overheadSprite);
        if (_stepSprite != null) DestroyObj(_stepSprite);
    }
}
