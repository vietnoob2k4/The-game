using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a large open isometric Fantasia forest map from the sliced tilemap sprites
/// in Assets/Sprites/FantasiaForest. Uses classic 2:1 dimetric placement with
/// painter-ordered ground/water tiles and Y-depth-sorted trees, logs, rocks, and decor.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaForestMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(12)] private int mapWidth = 96;
    [SerializeField, Min(12)] private int mapHeight = 72;
    [SerializeField] private int seed = 202607;

    [Header("Tile Spacing (Local Units, 2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] groundSprites;
    [SerializeField] private Sprite[] waterSprites;
    [SerializeField] private Sprite[] treeSprites;
    [SerializeField] private Sprite[] propSprites;
    [SerializeField] private Sprite[] decorSprites;
    [SerializeField] private Sprite cottageSprite;
    [SerializeField] private Sprite villageHouseSprite;
    [SerializeField] private Sprite villageHouseThatchSprite;
    [SerializeField] private Sprite villageInnSprite;
    [SerializeField] private Sprite villageStallSprite;
    [SerializeField] private Sprite villageWellSprite;
    [SerializeField] private Sprite villageBlacksmithSprite;
    [SerializeField] private Sprite villageGateSprite;
    [SerializeField] private Sprite villageHaystackSprite;
    [SerializeField] private Sprite fieldWindmillSprite;
    [SerializeField] private Sprite fieldWindmillSailsSprite;
    [SerializeField] private Sprite fieldWheatSprite;
    [SerializeField] private Sprite[] fieldWheatSwayFrames;
    [SerializeField] private Sprite caveEntranceSprite;
    [Header("External Portal & Gate Sprites (Fallback when PreservedLandmarks absent)")]
    [SerializeField] private Sprite cityGateSprite;
    [SerializeField] private Sprite japanToriiSprite;
    [SerializeField] private Sprite japanLanternSprite;
    [SerializeField] private Sprite skeletonGateSprite;
    [SerializeField] private Sprite skeletonBrazierSprite;
    [SerializeField] private Sprite iceGateSprite;
    [SerializeField] private Sprite iceLanternSprite;
    [SerializeField] private Sprite vanXuanLanternSprite;
    [SerializeField] private Sprite dragonCaveEntranceSprite;

    [Header("Spawn, Guide, Cottage, Village & Fields (Grid Coords)")]
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(20, 22);
    [SerializeField] private Vector2Int guideGrid = new Vector2Int(19, 21);
    [SerializeField] private Vector2Int cottageGrid = new Vector2Int(24, 18);
    [SerializeField] private Vector2Int villageCenterGrid = new Vector2Int(45, 34);
    [SerializeField] private Vector2Int fieldCenterGrid = new Vector2Int(74, 52);
    [SerializeField] private Vector2Int goblinCampGrid = new Vector2Int(8, 63);
    [SerializeField] private Vector2Int caveEntranceGrid = new Vector2Int(70, 9);
    [SerializeField] private Vector2Int dragonCaveGrid = new Vector2Int(89, 5);

    private struct BlockedEllipse
    {
        public Vector2 center;
        public float rx;
        public float ry;

        public bool Contains(Vector2 p)
        {
            float dx = (p.x - center.x) / rx;
            float dy = (p.y - center.y) / ry;
            return dx * dx + dy * dy <= 1f;
        }
    }

    private const string GeneratedContainerName = "GeneratedForest";
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private readonly List<BlockedEllipse> _blockedEllipses = new List<BlockedEllipse>();
    private bool _boundsBuilt;

    public Sprite[] GroundSprites => groundSprites;
    public Sprite[] WaterSprites => waterSprites;
    public Sprite[] TreeSprites => treeSprites;
    public Sprite[] PropSprites => propSprites;
    public Sprite[] DecorSprites => decorSprites;

    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 GuideLocalPosition => GridToLocal(guideGrid.x, guideGrid.y);
    public Vector2 CottageDoorLocalPosition => GridToLocal(cottageGrid.x - 0.7f, cottageGrid.y + 0.85f);
    public Vector2 CottageExitSpawnLocalPosition => GridToLocal(cottageGrid.x - 1.15f, cottageGrid.y + 1.45f);
    public Vector2 CaveEntranceDoorLocalPosition => GridToLocal(caveEntranceGrid.x - 0.3f, caveEntranceGrid.y + 1.2f);
    public Vector2 CaveExitSpawnLocalPosition => GridToLocal(caveEntranceGrid.x - 0.5f, caveEntranceGrid.y + 2.2f);
    public Vector2 CityGateLocalPosition
    {
        get
        {
            if (_cachedCityGate == null)
                _cachedCityGate = transform.Find("PreservedLandmarks/Field_To_City_Gate")
                    ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Field_To_City_Gate");
            if (_cachedCityGate != null)
                return new Vector2(_cachedCityGate.localPosition.x, _cachedCityGate.localPosition.y);
            return GridToLocal(93.5f, 52.5f);
        }
    }
    public Vector2 CityGateExitSpawnLocalPosition => GridToLocal(90.5f, 52.5f);
    public Vector2 FieldEntranceLocalPosition => GridToLocal(59f, 44f);
    public Vector2 FieldEastEdgeLocalPosition => GridToLocal(87f, 54f);
    public Vector2 GoblinCampLocalPosition => GridToLocal(goblinCampGrid.x, goblinCampGrid.y);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildForest();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        SplitPreservedGates();
        EnsurePriestessHealer();
        EnsureCaveElfGuard();
        _boundsBuilt = false;
        EnsureBounds();
    }

    private static readonly Vector2 PriestessDefaultGrid = new Vector2(48.8f, 44.2f);
    private static readonly Vector2 PriestessLegacyGrid = new Vector2(47.8f, 37.2f);

    private void EnsurePriestessHealer()
    {
        Transform existing = transform.Find("PriestessLyra_NPC");
        if (existing != null)
        {
            Vector2 legacyLp = GridToLocal(PriestessLegacyGrid.x, PriestessLegacyGrid.y);
            Vector2 curLp = new Vector2(existing.localPosition.x, existing.localPosition.y);
            if (Vector2.Distance(curLp, legacyLp) < 0.85f)
            {
                Vector2 movedLp = GridToLocal(PriestessDefaultGrid.x, PriestessDefaultGrid.y);
                existing.localPosition = new Vector3(movedLp.x, movedLp.y, 0f);
                SpriteRenderer esr = existing.GetComponent<SpriteRenderer>();
                if (esr != null) esr.sortingOrder = -Mathf.RoundToInt(movedLp.y * sortScale);
            }
            return;
        }
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaForest/PriestessWalkSheet");
        Texture2D healTex = Resources.Load<Texture2D>("FantasiaForest/PriestessHealSheet");
        if (walkTex == null || healTex == null) return;

        Sprite[][] walkRows = SliceSheet8x4(walkTex, 120f, new Vector2(0.5f, 0.08f));
        Sprite[][] healRows = SliceSheet8x4(healTex, 120f, new Vector2(0.5f, 0.08f));

        GameObject go = new GameObject("PriestessLyra_NPC");
        go.transform.SetParent(transform, false);
        // Clear open spot in front of Village_Banyan_2 (48.6, 42.8), 1.50m clear of Village_Blacksmith
        // so her default position never triggers SpriteOcclusionFader25D on the blacksmith house.
        Vector2 lp = GridToLocal(PriestessDefaultGrid.x, PriestessDefaultGrid.y);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[0][0];
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureHealerCompanion(
            "Nữ Tu Sĩ Lyra",
            "[E] Nữ Tu Sĩ Lyra",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            healRows[0], healRows[1], healRows[2], healRows[3],
            mover != null ? mover.transform : null,
            inv, hud);
    }

    private void EnsureCaveElfGuard()
    {
        if (transform.Find("ForestCaveElfGuard_NPC") != null) return;
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaForest/ForestCaveElfGuard_WalkSheet");
        Texture2D atkTex = Resources.Load<Texture2D>("FantasiaForest/ForestCaveElfGuard_AttackSheet");
        if (walkTex == null || atkTex == null) return;

        Sprite[][] walkRows = SliceSheet8x4(walkTex, 120f, new Vector2(0.5f, 0.08f));
        Sprite[][] atkRows = SliceSheet8x4(atkTex, 120f, new Vector2(0.5f, 0.08f));

        GameObject go = new GameObject("ForestCaveElfGuard_NPC");
        go.transform.SetParent(transform, false);
        // Front-left flank of the Elf Cave mouth (grid 70, 9): strictly in front of cave sortingOrder,
        // clear of door trigger (dist 1.56m > 0.92m) and cave exit spawn (dist 0.99m), facing SW toward wolves.
        Vector2 lp = GridToLocal(68.4f, 12.2f);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.44f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[1][0];
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        ForestElfCaveGuardNPC25D guard = go.AddComponent<ForestElfCaveGuardNPC25D>();
        guard.ConfigureRuntime(
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            atkRows[0], atkRows[1], atkRows[2], atkRows[3],
            mover != null ? mover.transform : null,
            inv, hud, this);
    }

    private static Sprite[][] SliceSheet8x4(Texture2D tex, float ppu, Vector2 pivot)
    {
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            rows[r] = new Sprite[8];
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
            {
                rows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), pivot, ppu);
            }
        }
        return rows;
    }

    private void SplitPreservedGates()
    {
        Transform japanTorii = transform.Find("PreservedLandmarks/Forest_To_Japan_Torii")
            ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_Japan_Torii");
        if (japanTorii != null) GateArchSplit25D.Apply(japanTorii.gameObject, sortScale);

        Transform skelGate = transform.Find("PreservedLandmarks/Forest_To_Skeleton_Gate")
            ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_Skeleton_Gate");
        if (skelGate != null) GateArchSplit25D.Apply(skelGate.gameObject, sortScale);

        Transform iceGate = transform.Find("PreservedLandmarks/Forest_To_Ice_Gate")
            ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_Ice_Gate");
        if (iceGate != null) GateArchSplit25D.Apply(iceGate.gameObject, sortScale);

        Transform cityGate = transform.Find("PreservedLandmarks/Field_To_City_Gate")
            ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Field_To_City_Gate");
        if (cityGate != null) GateArchSplit25D.Apply(cityGate.gameObject, sortScale);

        Transform villageGate = transform.Find(GeneratedContainerName + "/PropsAndTrees/Village_Gate_W");
        if (villageGate != null) GateArchSplit25D.Apply(villageGate.gameObject, sortScale);
    }

    public Vector2 LocalToGrid(Vector2 localPos)
    {
        float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        _blockedEllipses.Clear();

        // Main player cottage footprint (leave doorway SW at (cottageGrid.x - 0.7, cottageGrid.y + 0.85) open!)
        _blockedRects.Add(new Rect(cottageGrid.x - 3.0f, cottageGrid.y - 3.0f, 3.5f, 3.4f));
        // Elf Cave entrance rock face (leave cave doorway open south!)
        _blockedRects.Add(new Rect(caveEntranceGrid.x - 2.6f, caveEntranceGrid.y - 2.6f, 4.2f, 3.1f));
        // Dragon Cave entrance rock face (keep exit spawn at (86.4, 7.2) completely clear!)
        _blockedRects.Add(new Rect(dragonCaveGrid.x - 2.8f, dragonCaveGrid.y - 2.8f, 4.2f, 3.4f));

        // Village civic buildings & 9 houses (bottom-pivot isometric foundations)
        float vx = villageCenterGrid.x;
        float vy = villageCenterGrid.y;
        _blockedRects.Add(new Rect(vx - 1.25f, vy - 1.25f, 1.85f, 1.85f)); // Village_Well
        _blockedRects.Add(new Rect(vx + 7.2f - 2.85f, vy + 5.6f - 2.75f, 3.8f, 3.55f)); // Village_Blacksmith
        _blockedRects.Add(new Rect(vx - 2.95f, vy - 5.2f - 3.10f, 3.9f, 4.4f)); // Village_Inn
        Vector2[] vHouses =
        {
            new Vector2(vx - 6.0f, vy - 3.0f), new Vector2(vx + 6.0f, vy - 2.6f),
            new Vector2(vx - 5.0f, vy + 5.0f),
            new Vector2(vx - 9.8f, vy - 6.2f), new Vector2(vx + 10.2f, vy - 4.8f),
            new Vector2(vx - 6.2f, vy - 8.6f), new Vector2(vx + 5.8f, vy - 8.2f),
            new Vector2(vx - 10.2f, vy + 4.4f), new Vector2(vx - 0.6f, vy + 9.2f)
        };
        for (int i = 0; i < vHouses.Length; i++)
        {
            // Thatch houses (indices 2,3,4) are slightly smaller than tile-roof houses
            bool isThatch = (i == 2 || i == 3 || i == 4);
            if (isThatch)
                _blockedRects.Add(new Rect(vHouses[i].x - 2.30f, vHouses[i].y - 2.25f, 2.90f, 3.05f));
            else
                _blockedRects.Add(new Rect(vHouses[i].x - 2.55f, vHouses[i].y - 2.65f, 3.25f, 3.75f));
        }
        // Village market stalls (tight solid counter base)
        _blockedRects.Add(new Rect(vx + 3.4f - 1.65f, vy + 1.8f - 1.50f, 2.15f, 1.85f));
        _blockedRects.Add(new Rect(vx - 2.8f - 1.65f, vy + 2.6f - 1.45f, 2.00f, 1.80f));
        // Field huts
        float fx = fieldCenterGrid.x;
        float fy = fieldCenterGrid.y;
        _blockedRects.Add(new Rect(fx + 9.5f - 2.30f, fy - 11.5f - 2.30f, 2.95f, 3.20f));
        _blockedRects.Add(new Rect(fx - 10.5f - 2.30f, fy + 10.5f - 2.30f, 2.95f, 3.20f));

        // Gather protected points (spawns, doors, gate approaches, NPCs, monsters, pillars) so no prop collider traps anyone.
        List<Vector2> protectedPts = new List<Vector2>(48)
        {
            SpawnLocalPosition,
            GuideLocalPosition,
            CottageDoorLocalPosition,
            CottageExitSpawnLocalPosition,
            CaveEntranceDoorLocalPosition,
            CaveExitSpawnLocalPosition,
            DragonCaveExitSpawnLocalPosition,
            CityGateExitSpawnLocalPosition,
            JapanToriiExitSpawnLocalPosition,
            SkeletonExitSpawnLocalPosition,
            IceExitSpawnLocalPosition,
            VanXuanExitSpawnLocalPosition,
            FieldEntranceLocalPosition,
            GoblinCampLocalPosition
        };
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform ch = transform.GetChild(i);
            string cn = ch.name;
            if (cn == GeneratedContainerName || cn == "PreservedLandmarks") continue;
            if (ch.GetComponent<SpriteRenderer>() != null || ch.GetComponent<TeleportPillar25D>() != null)
            {
                protectedPts.Add(new Vector2(ch.localPosition.x, ch.localPosition.y));
            }
        }

        // Solidify all village, cottage, field, camp & forest props from their actual scene transforms
        AddPropCollidersFromContainer(transform.Find(GeneratedContainerName + "/PropsAndTrees"), protectedPts);
        AddPropCollidersFromContainer(transform.Find("PreservedLandmarks"), protectedPts);
        _boundsBuilt = true;
    }

    private void AddPropCollidersFromContainer(Transform container, List<Vector2> protectedPts)
    {
        if (container == null) return;
        for (int i = 0; i < container.childCount; i++)
        {
            Transform ch = container.GetChild(i);
            string n = ch.name;
            Vector2 p = new Vector2(ch.localPosition.x, ch.localPosition.y);
            float s = Mathf.Max(0.25f, Mathf.Abs(ch.localScale.x));

            if (n == "Village_Gate_W")
            {
                SpriteRenderer gsr = ch.GetComponent<SpriteRenderer>();
                float fx = (gsr != null && gsr.flipX) ? -1f : 1f;
                // Keep center cobblestone archway wide open; block both brick gate pillars & wing walls
                TryAddEllipse(p + new Vector2(-0.55f * s * fx, 0.01f * s), 0.24f * s, 0.15f * s, protectedPts);
                TryAddEllipse(p + new Vector2(-1.25f * s * fx, -0.11f * s), 0.36f * s, 0.18f * s, protectedPts);
                TryAddEllipse(p + new Vector2(0.88f * s * fx, 0.69f * s), 0.24f * s, 0.15f * s, protectedPts);
                TryAddEllipse(p + new Vector2(1.48f * s * fx, 1.05f * s), 0.32f * s, 0.18f * s, protectedPts);
                continue;
            }

            if (n.StartsWith("Village_Haystack_") || n == "Cottage_Haystack" || n.StartsWith("Field_Haystack_"))
            {
                TryAddEllipse(p + new Vector2(0f, 0.06f * s), 0.56f * s, 0.28f * s, protectedPts);
            }
            else if (n.StartsWith("Village_Banyan_"))
            {
                TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.48f * s, 0.24f * s, protectedPts);
            }
            else if (n.StartsWith("Village_Bamboo_") || n.StartsWith("Cottage_Bamboo_") || n.StartsWith("Field_Bamboo_"))
            {
                TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.36f * s, 0.19f * s, protectedPts);
            }
            else if (n.StartsWith("Tree_"))
            {
                TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.30f * s, 0.16f * s, protectedPts);
            }
            else if (n.StartsWith("Village_Bush_") || n == "Cottage_Bush")
            {
                TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.32f * s, 0.17f * s, protectedPts);
            }
            else if (n.StartsWith("Prop_") || n == "Goblin_Log_1" || n == "Goblin_Rock_1")
            {
                TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.34f * s, 0.18f * s, protectedPts);
            }
            else if (n == "Ancient_Monument" || n == "Goblin_Totem")
            {
                TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.24f * s, 0.13f * s, protectedPts);
            }
            else if (n == "Village_Entrance_Sign" || n == "Cottage_Signpost" || n == "Field_Signpost" ||
                     n == "Field_CrossSign" || n == "Signpost_Entrance" || n == "Goblin_Sign")
            {
                TryAddEllipse(p + new Vector2(0f, 0.02f * s), 0.16f * s, 0.10f * s, protectedPts);
            }
            else if (n.Contains("_Lantern_") || n.Contains("_Brazier_"))
            {
                TryAddEllipse(p + new Vector2(0f, 0.03f * s), 0.22f * s, 0.12f * s, protectedPts);
            }
        }
    }

    private void TryAddEllipse(Vector2 center, float rx, float ry, List<Vector2> protectedPts)
    {
        if (rx <= 0.02f || ry <= 0.02f) return;
        float padRx = rx + 0.08f;
        float padRy = ry + 0.05f;
        for (int i = 0; i < protectedPts.Count; i++)
        {
            Vector2 pt = protectedPts[i];
            float dx = (pt.x - center.x) / padRx;
            float dy = (pt.y - center.y) / padRy;
            if (dx * dx + dy * dy <= 1f) return;
        }
        _blockedEllipses.Add(new BlockedEllipse { center = center, rx = rx, ry = ry });
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        // Clamp east edge right in front of Field_To_City_Gate (93.5, 52.5) and keep all other edges inside border tiles/gates
        if (g.x < 2.2f || g.x > mapWidth - 2.6f || g.y < 2.2f || g.y > mapHeight - 2.2f)
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
            if (_blockedRects[i].Contains(g)) return false;
        for (int i = 0; i < _blockedEllipses.Count; i++)
            if (_blockedEllipses[i].Contains(localPos)) return false;
        return true;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 tgt = currentLocal + deltaLocal;
        if (IsWalkableLocal(tgt)) return tgt;
        Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (IsWalkableLocal(sx)) return sx;
        Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (IsWalkableLocal(sy)) return sy;
        return currentLocal;
    }

    private Transform _cachedCityGate;
    private Transform _cachedJapanTorii;
    public Vector2 JapanToriiLocalPosition
    {
        get
        {
            if (_cachedJapanTorii == null)
                _cachedJapanTorii = transform.Find("PreservedLandmarks/Forest_To_Japan_Torii")
                    ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_Japan_Torii");
            if (_cachedJapanTorii != null)
                return new Vector2(_cachedJapanTorii.localPosition.x, _cachedJapanTorii.localPosition.y);
            return GridToLocal(36f, 2.5f);
        }
    }
    public Vector2 JapanToriiExitSpawnLocalPosition => JapanToriiLocalPosition + new Vector2(-0.9f, -1.25f);

    private Transform _cachedSkeletonGate;
    public Vector2 SkeletonGateLocalPosition
    {
        get
        {
            if (_cachedSkeletonGate == null)
                _cachedSkeletonGate = transform.Find("PreservedLandmarks/Forest_To_Skeleton_Gate")
                    ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_Skeleton_Gate");
            if (_cachedSkeletonGate != null)
                return new Vector2(_cachedSkeletonGate.localPosition.x, _cachedSkeletonGate.localPosition.y);
            return GridToLocal(3.0f, 56.5f);
        }
    }
    public Vector2 SkeletonExitSpawnLocalPosition => SkeletonGateLocalPosition + new Vector2(1.15f, -0.85f);

    private Transform _cachedIceGate;
    public Vector2 IceGateLocalPosition
    {
        get
        {
            if (_cachedIceGate == null)
                _cachedIceGate = transform.Find("PreservedLandmarks/Forest_To_Ice_Gate")
                    ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_Ice_Gate");
            if (_cachedIceGate != null)
                return new Vector2(_cachedIceGate.localPosition.x, _cachedIceGate.localPosition.y);
            return GridToLocal(3.0f, 21.0f);
        }
    }
    public Vector2 IceExitSpawnLocalPosition => IceGateLocalPosition + new Vector2(1.25f, -0.78f);

    private Transform _cachedVanXuanGate;
    public Vector2 VanXuanGateLocalPosition
    {
        get
        {
            if (_cachedVanXuanGate == null)
                _cachedVanXuanGate = transform.Find("PreservedLandmarks/Forest_To_VanXuan_Gate")
                    ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_To_VanXuan_Gate");
            if (_cachedVanXuanGate != null)
                return new Vector2(_cachedVanXuanGate.localPosition.x, _cachedVanXuanGate.localPosition.y);
            return GridToLocal(46.0f, 69.0f);
        }
    }
    public Vector2 VanXuanExitSpawnLocalPosition => GridToLocal(46.0f, 65.5f);

    private Transform _cachedDragonCave;
    public Vector2 DragonCaveLocalPosition
    {
        get
        {
            if (_cachedDragonCave == null)
                _cachedDragonCave = transform.Find("PreservedLandmarks/Forest_Dragon_Cave_Entrance")
                    ?? transform.Find(GeneratedContainerName + "/PropsAndTrees/Forest_Dragon_Cave_Entrance");
            if (_cachedDragonCave != null)
                return new Vector2(_cachedDragonCave.localPosition.x, _cachedDragonCave.localPosition.y);
            return GridToLocal(dragonCaveGrid.x, dragonCaveGrid.y);
        }
    }
    public Vector2 DragonCaveExitSpawnLocalPosition => GridToLocal(dragonCaveGrid.x - 2.6f, dragonCaveGrid.y + 2.2f);

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public void BuildForest()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying)
            {
                Destroy(existing.gameObject);
            }
            else
            {
                DestroyImmediate(existing.gameObject);
            }
        }

        if (groundSprites == null || groundSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaForestMap25D] Missing groundSprites; cannot build forest.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("PropsAndTrees");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);

        bool[,] isWater = new bool[mapWidth, mapHeight];
        bool[,] isPath = new bool[mapWidth, mapHeight];
        bool[,] isClearing = new bool[mapWidth, mapHeight];
        bool[,] isBridge = new bool[mapWidth, mapHeight];

        int centerX = mapWidth / 2;
        int centerY = mapHeight / 2;

        // 1. Mark winding river curving north-east to south-west across the map
        for (int gx = 0; gx < mapWidth; gx++)
        {
            float riverCenter = centerY + 6.5f * Mathf.Sin((gx - centerX) * 0.17f) + 2.2f * Mathf.Cos(gx * 0.31f);
            int rMin = Mathf.FloorToInt(riverCenter - 1.15f);
            int rMax = Mathf.CeilToInt(riverCenter + 1.15f);
            for (int gy = Mathf.Max(0, rMin); gy <= Mathf.Min(mapHeight - 1, rMax); gy++)
            {
                if (Mathf.Abs(gy - riverCenter) <= 1.35f)
                {
                    isWater[gx, gy] = true;
                }
            }
        }

        // 2. Mark main forest paths crossing through spawn clearing and river
        // Path A: straight along gy = spawnGrid.y with gentle meander
        for (int gx = 1; gx < mapWidth - 1; gx++)
        {
            int py = Mathf.Clamp(
                spawnGrid.y + Mathf.RoundToInt(1.2f * Mathf.Sin((gx - spawnGrid.x) * 0.14f)),
                2, mapHeight - 3
            );
            isPath[gx, py] = true;
            if (isWater[gx, py])
            {
                isBridge[gx, py] = true;
            }
        }

        // Path B: orthogonal cross-road near the center clearing
        for (int gy = 1; gy < mapHeight - 1; gy++)
        {
            int px = Mathf.Clamp(
                centerX + Mathf.RoundToInt(1.1f * Mathf.Sin((gy - centerY) * 0.16f)),
                2, mapWidth - 3
            );
            isPath[px, gy] = true;
            if (isWater[px, gy])
            {
                isBridge[px, gy] = true;
            }
        }

        // Path C: Road extending south-right from spawn clearing directly into Fantasia Village!
        int roadX = spawnGrid.x;
        int roadY = spawnGrid.y;
        while (roadX < villageCenterGrid.x || roadY < villageCenterGrid.y)
        {
            if (roadX >= 0 && roadX < mapWidth && roadY >= 0 && roadY < mapHeight)
            {
                isPath[roadX, roadY] = true;
                if (isWater[roadX, roadY]) isBridge[roadX, roadY] = true;
            }
            if (roadX < villageCenterGrid.x && (roadY >= villageCenterGrid.y || (roadX + roadY) % 2 == 0))
            {
                roadX++;
            }
            else if (roadY < villageCenterGrid.y)
            {
                roadY++;
            }
        }

        // Path D: Wide farm highway from Fantasia Village SE into the MASSIVE Golden Wheat Field Kingdom!
        int fRoadX = villageCenterGrid.x + 2;
        int fRoadY = villageCenterGrid.y + 2;
        while (fRoadX < fieldCenterGrid.x || fRoadY < fieldCenterGrid.y)
        {
            if (fRoadX >= 0 && fRoadX < mapWidth && fRoadY >= 0 && fRoadY < mapHeight)
            {
                isPath[fRoadX, fRoadY] = true;
                isWater[fRoadX, fRoadY] = false;
                isBridge[fRoadX, fRoadY] = false;
                if (fRoadY + 1 < mapHeight) { isPath[fRoadX, fRoadY + 1] = true; isWater[fRoadX, fRoadY + 1] = false; }
            }
            if (fRoadX < fieldCenterGrid.x && (fRoadY >= fieldCenterGrid.y || (fRoadX + fRoadY) % 2 == 0)) fRoadX++;
            else if (fRoadY < fieldCenterGrid.y) fRoadY++;
        }
        // Farm cross-roads slicing the dedicated 36x34 SE Golden Wheat Field zone and running to the outer City Gate edge
        for (int gx = 57; gx < mapWidth; gx++)
        {
            isPath[gx, fieldCenterGrid.y] = true;
            isPath[gx, fieldCenterGrid.y + 1] = true;
            isWater[gx, fieldCenterGrid.y] = false;
            isWater[gx, fieldCenterGrid.y + 1] = false;
        }
        for (int gy = 37; gy <= 67; gy++)
        {
            isPath[fieldCenterGrid.x, gy] = true;
            isPath[fieldCenterGrid.x + 1, gy] = true;
            isWater[fieldCenterGrid.x, gy] = false;
            isWater[fieldCenterGrid.x + 1, gy] = false;
        }

        // Path E: Forest hunting trail down to the SW Goblin Camp corner!
        int gRoadX = spawnGrid.x - 4;
        int gRoadY = spawnGrid.y + 4;
        while (gRoadX > goblinCampGrid.x + 2 || gRoadY < goblinCampGrid.y - 2)
        {
            if (gRoadX >= 0 && gRoadX < mapWidth && gRoadY >= 0 && gRoadY < mapHeight)
            {
                isPath[gRoadX, gRoadY] = true;
                if (isWater[gRoadX, gRoadY]) isBridge[gRoadX, gRoadY] = true;
            }
            if (gRoadX > goblinCampGrid.x + 2 && (gRoadY >= goblinCampGrid.y - 2 || (gRoadX + gRoadY) % 2 == 0)) gRoadX--;
            else if (gRoadY < goblinCampGrid.y - 2) gRoadY++;
        }

        // 3. Carve spawn clearing, central stone plaza, cottage yard, Village, SW Goblin Camp, and MASSIVE SE Golden Fields
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                float dSpawn = Vector2.Distance(new Vector2(gx, gy), new Vector2(spawnGrid.x, spawnGrid.y));
                float dCenter = Vector2.Distance(new Vector2(gx, gy), new Vector2(centerX, centerY));
                float dCottage = Vector2.Distance(new Vector2(gx, gy), new Vector2(cottageGrid.x, cottageGrid.y));
                float dVillage = Vector2.Distance(new Vector2(gx, gy), new Vector2(villageCenterGrid.x, villageCenterGrid.y));
                float dGoblin = Vector2.Distance(new Vector2(gx, gy), new Vector2(goblinCampGrid.x + 1.5f, goblinCampGrid.y - 1f));
                bool inHugeField = gx >= 56 && gx <= 92 && gy >= 35 && gy <= 69;
                if (dSpawn <= 3.1f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                if (dCenter <= 2.4f && !isWater[gx, gy])
                {
                    isClearing[gx, gy] = true;
                }
                if (dCottage <= 3.6f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                bool inCityGateApproach = gx >= 90 && gy >= 49 && gy <= 56;
                bool inVillageClearing = dVillage <= 14.2f && !(gx >= 56 && gy >= 35);
                if (inVillageClearing || inHugeField || dGoblin <= 8.5f || inCityGateApproach)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(caveEntranceGrid.x, caveEntranceGrid.y)) <= 3.6f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                Vector2 tileLocal = GridToLocal(gx, gy);
                if (Vector2.Distance(tileLocal, GridToLocal(36f, 2.5f)) <= 3.15f ||
                    Vector2.Distance(tileLocal, GridToLocal(3.0f, 56.5f)) <= 2.60f ||
                    Vector2.Distance(tileLocal, GridToLocal(3.0f, 21.0f)) <= 2.45f ||
                    Vector2.Distance(tileLocal, GridToLocal(4.5f, 4.5f)) <= 1.95f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                // Clear path & plaza for Forest_To_VanXuan_Gate on SW rim (46, 69)
                bool inVanXuanApproach = gx >= 42 && gx <= 50 && gy >= 62 && gy <= 71;
                if (inVanXuanApproach || Vector2.Distance(new Vector2(gx, gy), new Vector2(46f, 69f)) <= 4.2f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                    if (Mathf.Abs(gx - 46) <= 1 && gy >= 60 && gy <= 70) isPath[gx, gy] = true;
                }
                // Clear East corner for Dragon Cave entrance (89, 5) + trail west to Elf Cave trail (70, 9)
                if (Vector2.Distance(new Vector2(gx, gy), new Vector2(dragonCaveGrid.x, dragonCaveGrid.y)) <= 4.4f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                }
                if (gx >= 71 && gx <= 89 && Mathf.Abs(gy - (9 - (gx - 70) * 0.21f)) <= 1.2f)
                {
                    isClearing[gx, gy] = true;
                    isWater[gx, gy] = false;
                    isBridge[gx, gy] = false;
                    isPath[gx, gy] = true;
                }
            }
        }

        // Ensure spawn & guide tiles are dry clear ground
        isWater[spawnGrid.x, spawnGrid.y] = false;
        isWater[guideGrid.x, guideGrid.y] = false;

        // 4. Spawn all terrain tiles in isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                Sprite tileSprite;
                if (isWater[gx, gy] && waterSprites != null && waterSprites.Length > 0)
                {
                    bool hasDryNorth = gy > 0 && !isWater[gx, gy - 1];
                    bool hasDrySouth = gy < mapHeight - 1 && !isWater[gx, gy + 1];
                    if (isBridge[gx, gy] && waterSprites.Length > 8)
                    {
                        // Stepping stone water tile underneath the wooden bridge
                        tileSprite = waterSprites[8];
                    }
                    else if ((hasDryNorth || hasDrySouth) && waterSprites.Length > 6)
                    {
                        int pick = rng.Next(4);
                        tileSprite = pick == 0 ? waterSprites[5]
                            : pick == 1 ? waterSprites[6]
                            : pick == 2 ? waterSprites[9 < waterSprites.Length ? 9 : 5]
                            : waterSprites[10 < waterSprites.Length ? 10 : 6];
                    }
                    else
                    {
                        int pick = rng.Next(100);
                        if (pick < 42) tileSprite = waterSprites[0];
                        else if (pick < 76 && waterSprites.Length > 1) tileSprite = waterSprites[1];
                        else if (pick < 90 && waterSprites.Length > 2) tileSprite = waterSprites[2];
                        else tileSprite = waterSprites[Mathf.Min(8, waterSprites.Length - 1)];
                    }
                }
                else
                {
                    float dCenter = Vector2.Distance(new Vector2(gx, gy), new Vector2(centerX, centerY));
                    float dCottageYard = Vector2.Distance(new Vector2(gx, gy), new Vector2(cottageGrid.x - 0.5f, cottageGrid.y + 1.2f));
                    float dVillageSquare = Vector2.Distance(new Vector2(gx, gy), new Vector2(villageCenterGrid.x, villageCenterGrid.y));
                    if ((dCenter <= 1.85f || dCottageYard <= 1.6f || dVillageSquare <= 3.8f) && groundSprites.Length > 9)
                    {
                        tileSprite = groundSprites[9]; // Ancient stone pavers / village cobblestone square
                    }
                    else if (isPath[gx, gy])
                    {
                        bool n = gy > 0 && isPath[gx, gy - 1];
                        bool s = gy < mapHeight - 1 && isPath[gx, gy + 1];
                        bool e = gx < mapWidth - 1 && isPath[gx + 1, gy];
                        bool w = gx > 0 && isPath[gx - 1, gy];
                        int count = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);

                        if (count >= 4 && groundSprites.Length > 6) tileSprite = groundSprites[6];
                        else if (count == 3 && groundSprites.Length > 5) tileSprite = groundSprites[5];
                        else if (n || s)
                        {
                            tileSprite = (rng.Next(2) == 0 && groundSprites.Length > 4) ? groundSprites[4] : groundSprites[Mathf.Min(7, groundSprites.Length - 1)];
                        }
                        else
                        {
                            tileSprite = (rng.Next(3) == 0 && groundSprites.Length > 8) ? groundSprites[8] : groundSprites[Mathf.Min(3, groundSprites.Length - 1)];
                        }
                    }
                    else
                    {
                        int pick = rng.Next(100);
                        if (pick < 50) tileSprite = groundSprites[0];
                        else if (pick < 84 && groundSprites.Length > 1) tileSprite = groundSprites[1];
                        else if (pick < 94 && groundSprites.Length > 10) tileSprite = groundSprites[10];
                        else tileSprite = groundSprites[Mathf.Min(1, groundSprites.Length - 1)];
                    }
                }

                CreateSpriteObject(
                    $"T_{gx}_{gy}",
                    terrainGroup.transform,
                    tileSprite,
                    pos,
                    1f,
                    order
                );

                // Place wooden bridge deck over river path intersections
                if (isBridge[gx, gy] && decorSprites != null && decorSprites.Length > 12)
                {
                    CreateSpriteObject(
                        $"Bridge_{gx}_{gy}",
                        terrainGroup.transform,
                        decorSprites[12],
                        pos + new Vector2(0f, -0.02f),
                        0.95f,
                        order + 1
                    );
                }
            }
        }

        // 5. Place landmark props around spawn clearing, central plaza & cottage
        if (decorSprites != null && decorSprites.Length > 13)
        {
            Vector2 signPos = GridToLocal(spawnGrid.x + 1.4f, spawnGrid.y - 1.2f);
            CreateDepthSortedObject("Signpost_Entrance", propsGroup.transform, decorSprites[11], signPos, 0.72f);

            Vector2 monumentPos = GridToLocal(centerX - 1.3f, centerY - 1.3f);
            CreateDepthSortedObject("Ancient_Monument", propsGroup.transform, decorSprites[13], monumentPos, 0.85f);
        }

        if (cottageSprite != null)
        {
            Vector2 cottagePos = GridToLocal(cottageGrid.x, cottageGrid.y);
            CreateDepthSortedObject("Fantasia_Forest_Cottage", propsGroup.transform, cottageSprite, cottagePos, 1.04f);

            // Cozy Vietnamese homestead scenery framing the main character's cottage yard
            if (villageHaystackSprite != null)
            {
                CreateDepthSortedObject("Cottage_Haystack", propsGroup.transform, villageHaystackSprite, GridToLocal(cottageGrid.x + 2.4f, cottageGrid.y + 0.6f), 0.70f);
            }
            if (treeSprites != null && treeSprites.Length >= 4)
            {
                CreateDepthSortedObject("Cottage_Bamboo_L", propsGroup.transform, treeSprites[3], GridToLocal(cottageGrid.x - 2.9f, cottageGrid.y - 1.1f), 0.86f);
                CreateDepthSortedObject("Cottage_Bamboo_R", propsGroup.transform, treeSprites[3], GridToLocal(cottageGrid.x + 2.6f, cottageGrid.y - 1.5f), 0.82f);
            }
            if (decorSprites != null && decorSprites.Length >= 10)
            {
                CreateDepthSortedObject("Cottage_Flower_L", propsGroup.transform, decorSprites[6], GridToLocal(cottageGrid.x - 2.1f, cottageGrid.y + 0.8f), 0.62f);
                CreateDepthSortedObject("Cottage_Flower_R", propsGroup.transform, decorSprites[7], GridToLocal(cottageGrid.x + 1.9f, cottageGrid.y + 0.9f), 0.62f);
                CreateDepthSortedObject("Cottage_Bush", propsGroup.transform, decorSprites[5], GridToLocal(cottageGrid.x - 2.3f, cottageGrid.y - 0.6f), 0.72f);
            }
            if (decorSprites != null && decorSprites.Length > 10)
            {
                CreateDepthSortedObject("Cottage_Signpost", propsGroup.transform, decorSprites[10], GridToLocal(cottageGrid.x - 1.8f, cottageGrid.y + 2.2f), 0.68f);
            }
        }

        // 5b. Build Ancient Vietnamese Starting Village (Làng Cổ Việt Nam) on the south-right side of the forest!
        int vx = villageCenterGrid.x;
        int vy = villageCenterGrid.y;
        Sprite houseTile = villageHouseSprite;
        Sprite houseThatch = villageHouseThatchSprite != null ? villageHouseThatchSprite : villageHouseSprite;

        // Core civic buildings (giếng làng, đình làng / quán trọ cổ, lò rèn cổ, sạp chợ quê)
        if (villageWellSprite != null)
        {
            CreateDepthSortedObject("Village_Well", propsGroup.transform, villageWellSprite, GridToLocal(vx, vy), 0.88f);
        }
        if (villageBlacksmithSprite != null)
        {
            CreateDepthSortedObject("Village_Blacksmith", propsGroup.transform, villageBlacksmithSprite, GridToLocal(vx + 7.2f, vy + 5.6f), 1.00f);
        }
        if (villageInnSprite != null)
        {
            CreateDepthSortedObject("Village_Inn", propsGroup.transform, villageInnSprite, GridToLocal(vx, vy - 5.2f), 1.04f);
        }

        // Original 3 house slots converted to ancient Vietnamese houses
        if (houseTile != null)
        {
            CreateDepthSortedObject("Village_House_W", propsGroup.transform, houseTile, GridToLocal(vx - 6.0f, vy - 3.0f), 0.95f);
            CreateDepthSortedObject("Village_House_E", propsGroup.transform, houseTile, GridToLocal(vx + 6.0f, vy - 2.6f), 0.95f);
        }
        if (houseThatch != null)
        {
            CreateDepthSortedObject("Village_House_S", propsGroup.transform, houseThatch, GridToLocal(vx - 5.0f, vy + 5.0f), 0.95f);
        }

        // 6 NEW ancient Vietnamese houses expanding the hamlet (total: 9 houses + Đình làng + Lò rèn = 11 buildings)
        if (houseThatch != null)
        {
            CreateDepthSortedObject("Village_House_NW", propsGroup.transform, houseThatch, GridToLocal(vx - 9.8f, vy - 6.2f), 0.94f);
            CreateDepthSortedObject("Village_House_NE2", propsGroup.transform, houseThatch, GridToLocal(vx + 10.2f, vy - 4.8f), 0.93f);
        }
        if (houseTile != null)
        {
            CreateDepthSortedObject("Village_House_N", propsGroup.transform, houseTile, GridToLocal(vx - 6.2f, vy - 8.6f), 0.95f);
            CreateDepthSortedObject("Village_House_NE", propsGroup.transform, houseTile, GridToLocal(vx + 5.8f, vy - 8.2f), 0.95f);
            CreateDepthSortedObject("Village_House_SW", propsGroup.transform, houseTile, GridToLocal(vx - 10.2f, vy + 4.4f), 0.94f);
            CreateDepthSortedObject("Village_House_S2", propsGroup.transform, houseTile, GridToLocal(vx - 0.6f, vy + 9.2f), 0.95f);
        }

        // Vietnamese rural market stalls (sạp chợ quê mái lá)
        if (villageStallSprite != null)
        {
            CreateDepthSortedObject("Village_Stall_E", propsGroup.transform, villageStallSprite, GridToLocal(vx + 3.4f, vy + 1.8f), 0.88f);
            CreateDepthSortedObject("Village_Stall_W", propsGroup.transform, villageStallSprite, GridToLocal(vx - 2.8f, vy + 2.6f), 0.86f);
        }

        // Traditional Vietnamese village entrance gate (cổng làng cổ mái cong đầu đao)
        if (villageGateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("Village_Gate_W", propsGroup.transform, villageGateSprite, GridToLocal(vx - 10.8f, vy - 0.6f), 0.92f, 0);
            GateArchSplit25D.Apply(gateGo, sortScale);
        }

        // Iconic Vietnamese haystacks & rainwater jars (đống rơm vàng & lu sành)
        if (villageHaystackSprite != null)
        {
            Vector2[] hayspots =
            {
                new Vector2(vx - 7.4f, vy + 5.6f),
                new Vector2(vx - 11.4f, vy - 4.4f),
                new Vector2(vx + 8.6f, vy - 1.8f),
                new Vector2(vx + 11.8f, vy - 3.2f),
                new Vector2(vx - 2.8f, vy + 9.8f)
            };
            for (int hi = 0; hi < hayspots.Length; hi++)
            {
                CreateDepthSortedObject($"Village_Haystack_{hi + 1}", propsGroup.transform, villageHaystackSprite, GridToLocal(hayspots[hi].x, hayspots[hi].y), 0.68f + (hi % 2) * 0.06f);
            }
        }

        // Iconic Vietnamese banyan trees (cây đa đầu làng) & bamboo hedge (lũy tre xanh)
        if (treeSprites != null && treeSprites.Length >= 4)
        {
            CreateDepthSortedObject("Village_Banyan_1", propsGroup.transform, treeSprites[0], GridToLocal(vx - 8.6f, vy - 1.6f), 1.05f);
            CreateDepthSortedObject("Village_Banyan_2", propsGroup.transform, treeSprites[0], GridToLocal(vx + 3.6f, vy + 8.8f), 0.90f);

            Vector2[] bambooSpots =
            {
                new Vector2(vx - 12.2f, vy - 7.4f),
                new Vector2(vx - 8.8f, vy - 9.8f),
                new Vector2(vx - 1.2f, vy - 9.6f),
                new Vector2(vx + 3.2f, vy - 9.8f),
                new Vector2(vx + 9.2f, vy - 8.4f),
                new Vector2(vx - 12.0f, vy + 6.4f),
                new Vector2(vx - 6.8f, vy + 9.6f)
            };
            for (int bi = 0; bi < bambooSpots.Length; bi++)
            {
                CreateDepthSortedObject($"Village_Bamboo_{bi + 1}", propsGroup.transform, treeSprites[3], GridToLocal(bambooSpots[bi].x, bambooSpots[bi].y), 0.86f + (bi % 3) * 0.08f);
            }
        }

        if (decorSprites != null && decorSprites.Length >= 12)
        {
            CreateDepthSortedObject("Village_Entrance_Sign", propsGroup.transform, decorSprites[11], GridToLocal(vx - 9.2f, vy + 0.9f), 0.72f);
            CreateDepthSortedObject("Village_Flower_1", propsGroup.transform, decorSprites[6], GridToLocal(vx - 3.2f, vy - 3.6f), 0.62f);
            CreateDepthSortedObject("Village_Flower_2", propsGroup.transform, decorSprites[7], GridToLocal(vx + 3.2f, vy - 3.4f), 0.62f);
            CreateDepthSortedObject("Village_Flower_3", propsGroup.transform, decorSprites[6], GridToLocal(vx + 4.8f, vy + 4.2f), 0.62f);
            CreateDepthSortedObject("Village_Flower_4", propsGroup.transform, decorSprites[7], GridToLocal(vx - 7.2f, vy - 6.8f), 0.62f);
            CreateDepthSortedObject("Village_Flower_5", propsGroup.transform, decorSprites[6], GridToLocal(vx + 8.4f, vy - 5.4f), 0.62f);
            CreateDepthSortedObject("Village_Flower_6", propsGroup.transform, decorSprites[7], GridToLocal(vx - 1.8f, vy + 7.4f), 0.62f);
            CreateDepthSortedObject("Village_Bush_1", propsGroup.transform, decorSprites[5], GridToLocal(vx - 8.2f, vy + 3.0f), 0.72f);
            CreateDepthSortedObject("Village_Bush_2", propsGroup.transform, decorSprites[5], GridToLocal(vx + 7.6f, vy + 1.2f), 0.72f);
            CreateDepthSortedObject("Village_Bush_3", propsGroup.transform, decorSprites[5], GridToLocal(vx - 4.4f, vy - 7.8f), 0.72f);
        }

        // 5c. MASSIVE SE Vietnamese Wet Rice Paddy Kingdom (Cánh đồng lúa nước & chòi canh ruộng!)
        int fx = fieldCenterGrid.x;
        int fy = fieldCenterGrid.y;
        Sprite fieldHutSprite = villageHouseThatchSprite != null ? villageHouseThatchSprite : fieldWindmillSprite;
        if (fieldHutSprite != null)
        {
            Vector2[] huts = { new Vector2(fx + 9.5f, fy - 11.5f), new Vector2(fx - 10.5f, fy + 10.5f) };
            for (int m = 0; m < huts.Length; m++)
            {
                float sc = m == 0 ? 0.96f : 0.90f;
                CreateDepthSortedObject($"Field_Hut_{m + 1}", propsGroup.transform, fieldHutSprite, GridToLocal(huts[m].x, huts[m].y), sc);
                if (villageHaystackSprite != null)
                {
                    CreateDepthSortedObject($"Field_Haystack_{m + 1}", propsGroup.transform, villageHaystackSprite, GridToLocal(huts[m].x + 2.2f, huts[m].y + 1.0f), 0.72f);
                }
                if (treeSprites != null && treeSprites.Length >= 4)
                {
                    CreateDepthSortedObject($"Field_Bamboo_{m + 1}", propsGroup.transform, treeSprites[3], GridToLocal(huts[m].x - 2.3f, huts[m].y - 1.1f), 0.88f);
                }
            }
        }
        if (fieldWheatSprite != null)
        {
            // Four vast golden wheat quadrants sliced cleanly by walkable dirt farm roads!
            int plotIdx = 0;
            float[] quadXs = { 59.5f, 62.6f, 65.7f, 68.8f, 71.8f,  77.2f, 80.3f, 83.4f, 86.5f, 89.5f };
            float[] quadYs = { 38.5f, 41.8f, 45.1f, 48.4f,  55.6f, 58.9f, 62.2f, 65.5f };
            for (int xi = 0; xi < quadXs.Length; xi++)
            {
                for (int yi = 0; yi < quadYs.Length; yi++)
                {
                    float wx = quadXs[xi];
                    float wy = quadYs[yi];
                    // Keep space open around the two windmills & Farmer entrance signpost!
                    if (Vector2.Distance(new Vector2(wx, wy), new Vector2(fx + 9.5f, fy - 11.5f)) < 4.5f) continue;
                    if (Vector2.Distance(new Vector2(wx, wy), new Vector2(fx - 10.5f, fy + 10.5f)) < 4.2f) continue;
                    if (Vector2.Distance(new Vector2(wx, wy), new Vector2(59f, 44f)) < 2.6f) continue;

                    plotIdx++;
                    Vector2 wp = GridToLocal(wx, wy);
                    int sortOrd = -Mathf.RoundToInt(wp.y * sortScale) - 18;
                    GameObject plotObj = CreateSpriteObject($"WheatPlot_{plotIdx}", terrainGroup.transform, fieldWheatSprite, wp, 1.02f, sortOrd);
                    if (fieldWheatSwayFrames != null && fieldWheatSwayFrames.Length >= 2)
                    {
                        WheatSway25D sway = plotObj.AddComponent<WheatSway25D>();
                        sway.Setup(plotObj.GetComponent<SpriteRenderer>(), fieldWheatSwayFrames, wx * 0.45f + wy * 0.35f);
                    }
                }
            }
        }
        if (decorSprites != null && decorSprites.Length >= 12)
        {
            CreateDepthSortedObject("Field_Signpost", propsGroup.transform, decorSprites[10], GridToLocal(57.8f, 44.2f), 0.76f);
            CreateDepthSortedObject("Field_CrossSign", propsGroup.transform, decorSprites[11], GridToLocal(fx - 1.5f, fy - 1.5f), 0.74f);
            Vector2[] fieldFlowers =
            {
                new Vector2(57.5f, 37.5f), new Vector2(72.8f, 36.8f), new Vector2(90.5f, 37.5f),
                new Vector2(57.5f, 51.0f), new Vector2(90.5f, 51.0f), new Vector2(72.8f, 67.5f),
                new Vector2(90.5f, 67.5f), new Vector2(58.5f, 67.5f)
            };
            for (int fi = 0; fi < fieldFlowers.Length; fi++)
            {
                CreateDepthSortedObject($"Field_Flower_{fi + 1}", propsGroup.transform, decorSprites[fi % 2 == 0 ? 6 : 7], GridToLocal(fieldFlowers[fi].x, fieldFlowers[fi].y), 0.66f);
            }
        }

        // 5c2. SW Goblin Camp props (stumps, ancient gravestone & eerie rocks in the SW corner!)
        if (propSprites != null && propSprites.Length > 8 && decorSprites != null && decorSprites.Length > 13)
        {
            CreateDepthSortedObject("Goblin_Totem", propsGroup.transform, decorSprites[13], GridToLocal(goblinCampGrid.x - 2.5f, goblinCampGrid.y + 3.0f), 0.88f);
            CreateDepthSortedObject("Goblin_Log_1", propsGroup.transform, propSprites[2], GridToLocal(goblinCampGrid.x + 4.5f, goblinCampGrid.y + 3.5f), 0.76f);
            CreateDepthSortedObject("Goblin_Rock_1", propsGroup.transform, propSprites[8], GridToLocal(goblinCampGrid.x - 3.5f, goblinCampGrid.y - 2.5f), 0.82f);
            CreateDepthSortedObject("Goblin_Sign", propsGroup.transform, decorSprites[10], GridToLocal(goblinCampGrid.x + 8.5f, goblinCampGrid.y - 6.0f), 0.72f);
        }

        // 5d. Cave Entrance in the far-east corner of Fantasia Forest
        if (caveEntranceSprite != null)
        {
            CreateDepthSortedObject("Forest_Cave_Entrance", propsGroup.transform, caveEntranceSprite, GridToLocal(caveEntranceGrid.x, caveEntranceGrid.y), 0.96f);
        }
        if (dragonCaveEntranceSprite != null)
        {
            EnsureFallbackLandmark("Forest_Dragon_Cave_Entrance", propsGroup.transform, dragonCaveEntranceSprite, GridToLocal(dragonCaveGrid.x, dragonCaveGrid.y), 1.06f, flipX: false, splitArch: false);
        }

        // 5e. Fallback creation of inter-region gates & lanterns if PreservedLandmarks are absent
        Vector2 cityGatePos = GridToLocal(93.5f, 52.5f);
        EnsureFallbackLandmark("Field_To_City_Gate", propsGroup.transform, cityGateSprite, cityGatePos, 1.05f, flipX: true, splitArch: true);

        Vector2 japanToriiPos = GridToLocal(36f, 2.5f);
        EnsureFallbackLandmark("Forest_To_Japan_Torii", propsGroup.transform, japanToriiSprite, japanToriiPos, 0.98f, flipX: false, splitArch: true);
        EnsureFallbackLandmark("Forest_Japan_Lantern_L", propsGroup.transform, japanLanternSprite, japanToriiPos + new Vector2(-1.45f, -0.55f), 0.58f, flipX: false, splitArch: false);
        EnsureFallbackLandmark("Forest_Japan_Lantern_R", propsGroup.transform, japanLanternSprite, japanToriiPos + new Vector2(1.45f, -0.55f), 0.58f, flipX: false, splitArch: false);

        Vector2 skelGatePos = GridToLocal(3.0f, 56.5f);
        EnsureFallbackLandmark("Forest_To_Skeleton_Gate", propsGroup.transform, skeletonGateSprite, skelGatePos, 1.08f, flipX: false, splitArch: true);
        EnsureFallbackLandmark("Skeleton_Gate_Brazier_L", propsGroup.transform, skeletonBrazierSprite, skelGatePos + new Vector2(-1.60f, -0.52f), 0.72f, flipX: false, splitArch: false);
        EnsureFallbackLandmark("Skeleton_Gate_Brazier_R", propsGroup.transform, skeletonBrazierSprite, skelGatePos + new Vector2(1.60f, -0.52f), 0.72f, flipX: false, splitArch: false);

        Vector2 iceGatePos = GridToLocal(3.0f, 21.0f);
        EnsureFallbackLandmark("Forest_To_Ice_Gate", propsGroup.transform, iceGateSprite, iceGatePos, 1.06f, flipX: true, splitArch: true);
        EnsureFallbackLandmark("Ice_Gate_Lantern_L", propsGroup.transform, iceLanternSprite, iceGatePos + new Vector2(-1.60f, -0.58f), 0.72f, flipX: false, splitArch: false);
        EnsureFallbackLandmark("Ice_Gate_Lantern_R", propsGroup.transform, iceLanternSprite, iceGatePos + new Vector2(1.60f, -0.58f), 0.72f, flipX: false, splitArch: false);

        Vector2 vxGatePos = GridToLocal(46.0f, 69.0f);
        EnsureFallbackLandmark("Forest_To_VanXuan_Gate", propsGroup.transform, villageGateSprite, vxGatePos, 1.12f, flipX: true, splitArch: true);
        EnsureFallbackLandmark("VanXuan_Gate_Lantern_L", propsGroup.transform, vanXuanLanternSprite, vxGatePos + new Vector2(-2.10f, 1.05f), 0.68f, flipX: false, splitArch: false);
        EnsureFallbackLandmark("VanXuan_Gate_Lantern_R", propsGroup.transform, vanXuanLanternSprite, vxGatePos + new Vector2(2.10f, -1.05f), 0.68f, flipX: false, splitArch: false);

        // 6. Scatter lush trees, bamboo groves, stumps, logs, rocks, flowers, ferns, and reeds
        bool[,] occupied = new bool[mapWidth, mapHeight];
        occupied[spawnGrid.x, spawnGrid.y] = true;
        occupied[guideGrid.x, guideGrid.y] = true;

        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (isWater[gx, gy] || isPath[gx, gy] || isClearing[gx, gy] || occupied[gx, gy])
                {
                    continue;
                }

                bool nearWater = HasWaterNeighbor(isWater, gx, gy, 1);
                bool nearEdge = gx <= 2 || gy <= 2 || gx >= mapWidth - 3 || gy >= mapHeight - 3;
                Vector2 basePos = GridToLocal(gx, gy);
                Vector2 jitter = new Vector2((float)(rng.NextDouble() - 0.5) * 0.28f, (float)(rng.NextDouble() - 0.5) * 0.14f);
                Vector2 pos = basePos + jitter;

                int roll = rng.Next(100);

                // Denser ancient forest ring near outer borders so the forest feels endless
                if (treeSprites != null && treeSprites.Length >= 8 && (nearEdge ? roll < 78 : roll < 26))
                {
                    int treeIdx = PickTreeIndex(rng, gx, gy, nearWater);
                    float scale = 0.72f + (float)rng.NextDouble() * 0.34f;
                    CreateDepthSortedObject($"Tree_{gx}_{gy}", propsGroup.transform, treeSprites[treeIdx], pos, scale);
                    occupied[gx, gy] = true;
                    continue;
                }

                // Reeds & ferns along the riverbanks
                if (nearWater && decorSprites != null && decorSprites.Length >= 10 && roll < 62)
                {
                    int dIdx = rng.Next(3) == 0 ? 8 : (rng.Next(2) == 0 ? 9 : 1);
                    CreateDepthSortedObject($"Reed_{gx}_{gy}", propsGroup.transform, decorSprites[dIdx], pos, 0.58f + (float)rng.NextDouble() * 0.25f);
                    continue;
                }

                // Stumps, hollow logs, fallen branches, and mossy boulders
                if (propSprites != null && propSprites.Length > 0 && roll >= 26 && roll < 38)
                {
                    int pIdx = rng.Next(propSprites.Length);
                    float scale = 0.62f + (float)rng.NextDouble() * 0.26f;
                    CreateDepthSortedObject($"Prop_{gx}_{gy}", propsGroup.transform, propSprites[pIdx], pos, scale);
                    continue;
                }

                // Bushes, flowers, ferns, and grass tufts
                if (decorSprites != null && decorSprites.Length >= 10 && roll >= 38 && roll < 72)
                {
                    int[] decorPool = { 0, 1, 3, 4, 5, 6, 7, 8, 9 };
                    int dIdx = decorPool[rng.Next(decorPool.Length)];
                    float scale = 0.52f + (float)rng.NextDouble() * 0.28f;
                    CreateDepthSortedObject($"Decor_{gx}_{gy}", propsGroup.transform, decorSprites[dIdx], pos, scale);
                }
            }
        }

        _boundsBuilt = false;
    }

    private int PickTreeIndex(System.Random rng, int gx, int gy, bool nearWater)
    {
        // Bamboo grove cluster in the north-west quadrant
        if (gx < mapWidth / 2 - 3 && gy < mapHeight / 2 - 2 && rng.Next(100) < 65)
        {
            return 3; // Bamboo
        }
        // Banana & palm near the riverbanks
        if (nearWater && rng.Next(100) < 50)
        {
            return rng.Next(2) == 0 ? 4 : 5; // Banana or Palm
        }
        // Mix of banyan (0), oak (1), pine (2), leafy (6), round (7)
        int[] pool = { 0, 1, 1, 2, 2, 6, 7 };
        return pool[rng.Next(pool.Length)];
    }

    private bool HasWaterNeighbor(bool[,] isWater, int gx, int gy, int radius)
    {
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                int nx = gx + dx;
                int ny = gy + dy;
                if (nx >= 0 && ny >= 0 && nx < mapWidth && ny < mapHeight && isWater[nx, ny])
                {
                    return true;
                }
            }
        }
        return false;
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order);
    }

    private void EnsureFallbackLandmark(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, bool flipX, bool splitArch)
    {
        if (sprite == null || transform.Find("PreservedLandmarks/" + objName) != null) return;
        GameObject go = CreateDepthSortedObject(objName, parent, sprite, localPos, scale);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = flipX;
        if (splitArch) GateArchSplit25D.Apply(go, sortScale);
    }
}
