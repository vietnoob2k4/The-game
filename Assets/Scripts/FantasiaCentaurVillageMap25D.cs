using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sunlit 64x64 isometric tribal prairie village ("Làng Nhân Mã" / Centaur Village),
/// accessed from the southwest gate of Đại Đồng Bằng Fantasia (FantasiaGrandPlains).
/// Features custom timber-and-stone Tribal Arch Gate, Grand Chieftain Pavilion, 5 round steppe
/// Yurt lodges, Sacred Bonfire plaza with Horse-Spirit Totems, Nomad Market Stalls, crystal
/// oasis spring, timber palisades, 10 interactive village residents/travelers, and 1 recruitable Centaur companion.
/// Loads all bespoke sprites directly from Assets/Resources/FantasiaCentaur/ (zero scene edits).
/// </summary>
[DisallowMultipleComponent]
public class FantasiaCentaurVillageMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(40)] private int mapWidth = 64;
    [SerializeField, Min(40)] private int mapHeight = 64;
    [SerializeField] private int seed = 20261299;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(32f, 6.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(32f, 11.5f);

    private const string GeneratedContainerName = "GeneratedCentaurVillage";
    private const string LayoutVersionTag = "CentaurVillage_v3_SeamlessGround";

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

    private Sprite _grass0, _grass1, _grass2, _pathTile, _plazaTile, _bankTile, _waterTile;
    private Sprite _gateSprite, _yurtSprite, _yurtAltSprite, _chiefHallSprite, _totemSprite;
    private Sprite _campfireSprite, _troughSprite, _palisadeSprite, _brazierSprite, _stallSprite;
    private Sprite _haystackSprite, _dummySprite, _acaciaTreeSprite, _oakTreeSprite;
    private Sprite[] _treeSprites;
    private Sprite[] _bushSprites;
    private Sprite[] _reedSprites;
    private Sprite[] _rockSprites;
    private Material _spriteMaterial;

    private Transform _cachedExitGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private readonly List<BlockedEllipse> _blockedEllipses = new List<BlockedEllipse>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 CenterLocalPosition => GridToLocal(32f, 30f);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Centaur_To_Plains_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        float x = (cx - cy) * (tileStepX * 0.5f);
        float y = -(cx + cy) * (tileStepY * 0.5f);
        return new Vector2(x, y);
    }

    public Vector2 LocalToGrid(Vector2 localPos)
    {
        float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Centaur_To_Plains_Gate");
        if (_cachedExitGate != null) GateArchSplit25D.Apply(_cachedExitGate.gameObject, sortScale);
        EnsureCentaurNPCs();
        EnsureCentaurCompanion();
        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildVillage();
        }
    }

    private static Sprite LoadResSprite(string path, Vector2 pivot, float ppu = 100f, FilterMode filter = FilterMode.Point)
    {
        Texture2D tex = Resources.Load<Texture2D>(path);
        if (tex == null) return null;
        tex.filterMode = filter;
        tex.wrapMode = TextureWrapMode.Clamp;
        Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
        sp.name = tex.name;
        return sp;
    }

    private void LoadSprites()
    {
        // Authentic 95x65 3D-beveled isometric pixel-art tiles (PPU 100 matches FantasiaForest & FantasiaAmazon!)
        _grass0 = LoadResSprite("FantasiaCentaur/centaur_grass_00", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);
        _grass1 = LoadResSprite("FantasiaCentaur/centaur_grass_01", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);
        _grass2 = LoadResSprite("FantasiaCentaur/centaur_grass_02", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);
        _pathTile = LoadResSprite("FantasiaCentaur/centaur_path_00", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);
        _plazaTile = LoadResSprite("FantasiaCentaur/centaur_plaza_00", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);
        _bankTile = LoadResSprite("FantasiaCentaur/centaur_bank_00", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);
        _waterTile = LoadResSprite("FantasiaCentaur/centaur_water_00", new Vector2(0.5f, 0.5f), 100f, FilterMode.Point);

        // Bespoke pixel-art Centaur Village architecture & props (Point filtered for crisp pixel art!)
        _gateSprite = LoadResSprite("FantasiaCentaur/centaur_gate_ne", new Vector2(0.5f, 0.14f), 102f, FilterMode.Point);
        _yurtSprite = LoadResSprite("FantasiaCentaur/centaur_yurt_00", new Vector2(0.5f, 0.17f), 100f, FilterMode.Point);
        _yurtAltSprite = LoadResSprite("FantasiaCentaur/centaur_yurt_01", new Vector2(0.5f, 0.17f), 100f, FilterMode.Point);
        _chiefHallSprite = LoadResSprite("FantasiaCentaur/centaur_chief_hall", new Vector2(0.5f, 0.17f), 100f, FilterMode.Point);
        _totemSprite = LoadResSprite("FantasiaCentaur/centaur_totem_00", new Vector2(0.5f, 0.08f), 100f, FilterMode.Point);
        _campfireSprite = LoadResSprite("FantasiaCentaur/centaur_campfire_00", new Vector2(0.5f, 0.24f), 92f, FilterMode.Point);
        _troughSprite = LoadResSprite("FantasiaCentaur/centaur_trough_00", new Vector2(0.5f, 0.22f), 102f, FilterMode.Point);
        _palisadeSprite = LoadResSprite("FantasiaCentaur/centaur_palisade_00", new Vector2(0.5f, 0.28f), 104f, FilterMode.Point);
        _brazierSprite = LoadResSprite("FantasiaCentaur/centaur_brazier_00", new Vector2(0.5f, 0.10f), 104f, FilterMode.Point);
        _stallSprite = LoadResSprite("FantasiaCentaur/centaur_stall_00", new Vector2(0.5f, 0.16f), 100f, FilterMode.Point);
        _haystackSprite = LoadResSprite("FantasiaCentaur/centaur_haystack_00", new Vector2(0.5f, 0.15f), 108f, FilterMode.Point);
        _dummySprite = LoadResSprite("FantasiaCentaur/centaur_dummy_00", new Vector2(0.5f, 0.12f), 105f, FilterMode.Point);
        _acaciaTreeSprite = LoadResSprite("FantasiaCentaur/centaur_tree_acacia", new Vector2(0.5f, 0.10f), 100f, FilterMode.Point);
        _oakTreeSprite = LoadResSprite("FantasiaCentaur/centaur_tree_oak", new Vector2(0.5f, 0.11f), 100f, FilterMode.Point);

        FantasiaForestMap25D forestMap = FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        FantasiaCityMap25D cityMap = FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
        if (_waterTile == null && forestMap != null && forestMap.WaterSprites != null && forestMap.WaterSprites.Length > 0)
            _waterTile = forestMap.WaterSprites[0];

        // 100% authentic pixel-art trees (Steppe Acacia + Prairie Oak + Forest pixel trees — NO vector Garden trees!)
        var trees = new List<Sprite>();
        if (_acaciaTreeSprite != null) { trees.Add(_acaciaTreeSprite); trees.Add(_acaciaTreeSprite); }
        if (_oakTreeSprite != null) { trees.Add(_oakTreeSprite); trees.Add(_oakTreeSprite); }
        if (forestMap != null && forestMap.TreeSprites != null)
        {
            int[] picks = { 1, 6, 7 };
            for (int i = 0; i < picks.Length; i++)
                if (picks[i] < forestMap.TreeSprites.Length && forestMap.TreeSprites[picks[i]] != null)
                    trees.Add(forestMap.TreeSprites[picks[i]]);
        }
        _treeSprites = trees.ToArray();

        // Authentic pixel-art prairie bushes, wildflowers, reeds & rocks from FantasiaForest
        var bushes = new List<Sprite>();
        if (forestMap != null && forestMap.DecorSprites != null)
        {
            int[] bushPicks = { 0, 1, 2, 3, 5, 6, 7 };
            for (int i = 0; i < bushPicks.Length; i++)
                if (bushPicks[i] < forestMap.DecorSprites.Length && forestMap.DecorSprites[bushPicks[i]] != null)
                    bushes.Add(forestMap.DecorSprites[bushPicks[i]]);
            if (forestMap.DecorSprites.Length > 9)
                _reedSprites = new[] { forestMap.DecorSprites[8], forestMap.DecorSprites[9] };
        }
        _bushSprites = bushes.ToArray();

        if (forestMap != null && forestMap.PropSprites != null)
            _rockSprites = forestMap.PropSprites;

        if (cityMap != null)
        {
            SpriteRenderer sr = cityMap.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) _spriteMaterial = sr.sharedMaterial;
        }
    }

    private static bool IsInSpring(float gx, float gy)
    {
        // Organic twin-lobed oasis spring in the SW prairie glade
        float d1 = ((gx - 17.2f) / 4.2f) * ((gx - 17.2f) / 4.2f) + ((gy - 49.5f) / 3.0f) * ((gy - 49.5f) / 3.0f);
        float d2 = ((gx - 20.4f) / 3.0f) * ((gx - 20.4f) / 3.0f) + ((gy - 51.0f) / 2.4f) * ((gy - 51.0f) / 2.4f);
        return d1 <= 1f || d2 <= 1f;
    }

    private static bool IsInSpringBank(float gx, float gy)
    {
        if (IsInSpring(gx, gy)) return false;
        float d1 = ((gx - 17.2f) / 5.4f) * ((gx - 17.2f) / 5.4f) + ((gy - 49.5f) / 4.1f) * ((gy - 49.5f) / 4.1f);
        float d2 = ((gx - 20.4f) / 4.2f) * ((gx - 20.4f) / 4.2f) + ((gy - 51.0f) / 3.5f) * ((gy - 51.0f) / 3.5f);
        return d1 <= 1f || d2 <= 1f;
    }

    private static bool IsVillageRoadOrClearing(float gx, float gy)
    {
        // 1. Grand NE Entry Avenue from gate (32,6) to plaza (32,24)
        if (Mathf.Abs(gx - 32f) <= 2.3f && gy >= 6f && gy <= 24f) return true;
        // 2. Outer packed-earth ring around the central sandstone plaza
        float dPlaza = Vector2.Distance(new Vector2(gx, gy), new Vector2(32f, 30f));
        if (dPlaza <= 8.4f) return true;
        // 3. Diagonal ceremonial approach to NW Grand Chieftain Pavilion (18.2, 19.2)
        if (gx >= 18f && gx <= 29f && gy >= 21f && gy <= 29f && Mathf.Abs((gx - 23.5f) - (gy - 25.0f) * 1.15f) <= 3.0f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), new Vector2(21.5f, 23.5f)) <= 4.4f) return true;
        // 4. East Nomad Bazaar lane & courtyard (serving Stalls + NE/E Yurts)
        if (gx >= 37f && gx <= 48f && Mathf.Abs(gy - 29.2f) <= 2.6f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), new Vector2(41.5f, 28.0f)) <= 4.8f) return true;
        if (gx >= 37f && gx <= 45f && gy >= 19f && gy <= 25f && Mathf.Abs((gx - 41f) + (gy - 22f)) <= 2.4f) return true;
        // 5. South Cavalry Training Grounds oval (around Kỵ Sĩ Giải Đấu at 32, 38.5)
        float trDx = (gx - 32.5f) / 6.2f;
        float trDy = (gy - 41.0f) / 5.0f;
        if (trDx * trDx + trDy * trDy <= 1f) return true;
        // 6. Winding SW footpath to West Yurt & Oasis Spring
        if (gx >= 19f && gx <= 27f && Mathf.Abs(gy - (33.5f + (27f - gx) * 0.55f)) <= 1.8f) return true;
        if (gx >= 17f && gx <= 23f && gy >= 38f && gy <= 46f && Mathf.Abs(gx - 20.5f) <= 1.8f) return true;
        return false;
    }

    public void BuildVillage()
    {
        LoadSprites();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (_grass0 == null)
        {
            Debug.LogWarning("[FantasiaCentaurVillageMap25D] Missing sprites in Assets/Resources/FantasiaCentaur/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);

        GameObject terrain = new GameObject("Terrain");
        terrain.transform.SetParent(root.transform, false);
        GameObject props = new GameObject("StructuresAndFlora");
        props.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);

        // 1. Isometric painter's order terrain with natural multi-zone prairie layout
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float dPlaza = Vector2.Distance(new Vector2(gx, gy), new Vector2(32f, 30f));
                float dChiefCourt = Vector2.Distance(new Vector2(gx, gy), new Vector2(21.2f, 23.0f));
                bool isGateThreshold = Mathf.Abs(gx - 32f) <= 2.2f && gy >= 5 && gy <= 9;

                Sprite tile;
                if (IsInSpring(gx, gy) && _waterTile != null)
                {
                    tile = _waterTile;
                }
                else if (IsInSpringBank(gx, gy) && _bankTile != null)
                {
                    tile = _bankTile;
                }
                else if ((dPlaza <= 7.0f || dChiefCourt <= 3.0f || isGateThreshold) && _plazaTile != null)
                {
                    tile = _plazaTile;
                }
                else if (IsVillageRoadOrClearing(gx, gy) && _pathTile != null)
                {
                    tile = _pathTile;
                }
                else
                {
                    int roll = rng.Next(100);
                    if (roll < 36 && _grass1 != null) tile = _grass1;
                    else if (roll < 64 && _grass2 != null) tile = _grass2;
                    else tile = _grass0;
                }

                CreateSpriteObject($"CV_{gx}_{gy}", terrain.transform, tile, pos, 1f, order);
            }
        }

        // 2. Monumental 2:1 NW-SE Tribal Entrance Gate back to Đại Đồng Bằng Fantasia
        if (_gateSprite != null)
        {
            GameObject gateGo = CreateSpriteObject("Centaur_To_Plains_Gate", props.transform, _gateSprite, GridToLocal(entryGateGrid.x, entryGateGrid.y), 1.08f, 0);
            GateArchSplit25D.Apply(gateGo, sortScale);
            _cachedExitGate = gateGo.transform;
        }

        // Seamless interlocking 2:1 NW-SE Fortified Timber Palisade walls framing the NE entrance
        if (_palisadeSprite != null)
        {
            float[] leftXs = { 19.6f, 22.0f, 24.4f, 26.8f, 29.0f };
            float[] rightXs = { 35.0f, 37.2f, 39.6f, 42.0f, 44.4f };
            for (int i = 0; i < leftXs.Length; i++)
                CreateDepthSortedObject($"Palisade_L_{i}", props.transform, _palisadeSprite, GridToLocal(leftXs[i], entryGateGrid.y), 1.02f);
            for (int i = 0; i < rightXs.Length; i++)
                CreateDepthSortedObject($"Palisade_R_{i}", props.transform, _palisadeSprite, GridToLocal(rightXs[i], entryGateGrid.y), 1.02f);
        }

        // 3. Central Sacred Plaza: Roaring Bonfire, Twin Horse-Spirit Totems & Ceremonial Braziers
        if (_campfireSprite != null)
            CreateDepthSortedObject("Sacred_Bonfire", props.transform, _campfireSprite, GridToLocal(32.0f, 30.0f), 1.08f);
        if (_totemSprite != null)
        {
            CreateDepthSortedObject("Totem_W", props.transform, _totemSprite, GridToLocal(26.6f, 28.0f), 0.96f);
            CreateDepthSortedObject("Totem_E", props.transform, _totemSprite, GridToLocal(37.4f, 28.0f), 0.96f);
        }
        if (_brazierSprite != null)
        {
            Vector2[] braziers =
            {
                new Vector2(29.2f, 9.2f), new Vector2(34.8f, 9.2f),
                new Vector2(26.5f, 33.8f), new Vector2(37.5f, 33.8f),
                new Vector2(29.2f, 23.5f), new Vector2(34.8f, 23.5f),
                new Vector2(18.5f, 24.0f), new Vector2(24.0f, 19.5f),
            };
            for (int i = 0; i < braziers.Length; i++)
                CreateDepthSortedObject($"Centaur_Brazier_{i + 1}", props.transform, _brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.88f);
        }

        // 4. Grand Chieftain Pavilion (NW Ceremonial Terrace — clear behind Commander & Princess!)
        if (_chiefHallSprite != null)
            CreateDepthSortedObject("Centaur_Chief_Hall", props.transform, _chiefHallSprite, GridToLocal(18.2f, 19.2f), 1.10f);

        // 5. Five Varied Tribal Round Yurt Lodges (mixing crimson & turquoise variants!)
        Vector2[] yurts =
        {
            new Vector2(46.2f, 17.2f), // NE Guest Lodge (clear of Noble Maid at 39.2, 21.0)
            new Vector2(50.2f, 30.2f), // E Bazaar Lodge
            new Vector2(15.8f, 36.2f), // W Meadow Lodge (clear of SilverFlower at 23.6, 35.0)
            new Vector2(35.8f, 50.2f), // S Training Lodge
            new Vector2(47.2f, 44.5f), // SE Veteran Lodge
        };
        if (_yurtSprite != null)
        {
            for (int i = 0; i < yurts.Length; i++)
            {
                Sprite ysp = (i % 2 == 1 && _yurtAltSprite != null) ? _yurtAltSprite : _yurtSprite;
                CreateDepthSortedObject($"Centaur_Yurt_{i + 1}", props.transform, ysp, GridToLocal(yurts[i].x, yurts[i].y), 0.98f);
            }
        }

        // 6. Isometric wooden horse watering troughs beside lodges & oasis
        if (_troughSprite != null)
        {
            Vector2[] troughs =
            {
                new Vector2(43.2f, 20.4f),
                new Vector2(19.2f, 39.4f),
                new Vector2(43.8f, 47.4f),
                new Vector2(23.2f, 47.2f),
            };
            for (int i = 0; i < troughs.Length; i++)
                CreateDepthSortedObject($"Centaur_Trough_{i + 1}", props.transform, _troughSprite, GridToLocal(troughs[i].x, troughs[i].y), 0.88f);
        }

        // 7. Nomad Market Stalls on the east bazaar clearing (clear of Sứ Giả Thảo Nguyên at 40.6, 27.6!)
        if (_stallSprite != null)
        {
            CreateDepthSortedObject("Centaur_Stall_1", props.transform, _stallSprite, GridToLocal(40.2f, 24.4f), 0.94f);
            CreateDepthSortedObject("Centaur_Stall_2", props.transform, _stallSprite, GridToLocal(44.8f, 31.8f), 0.94f);
        }

        // 8. Village life details: Golden Haystacks & South Cavalry Training Dummies
        if (_haystackSprite != null)
        {
            Vector2[] haystacks =
            {
                new Vector2(14.5f, 23.0f),
                new Vector2(49.5f, 22.0f),
                new Vector2(49.8f, 36.2f),
                new Vector2(39.8f, 49.5f),
                new Vector2(26.5f, 46.8f),
            };
            for (int i = 0; i < haystacks.Length; i++)
                CreateDepthSortedObject($"Centaur_Haystack_{i + 1}", props.transform, _haystackSprite, GridToLocal(haystacks[i].x, haystacks[i].y), 0.84f);
        }
        if (_dummySprite != null)
        {
            Vector2[] dummies =
            {
                new Vector2(28.2f, 42.5f),
                new Vector2(31.2f, 44.8f),
                new Vector2(36.2f, 42.8f),
            };
            for (int i = 0; i < dummies.Length; i++)
                CreateDepthSortedObject($"Centaur_Dummy_{i + 1}", props.transform, _dummySprite, GridToLocal(dummies[i].x, dummies[i].y), 0.88f);
        }

        // 9. Reeds & mossy rocks framing the organic SW Crystal Oasis Spring
        if (_reedSprites != null && _reedSprites.Length > 0)
        {
            for (int i = 0; i < 16; i++)
            {
                float ang = i * Mathf.PI * 2f / 16f;
                float rx = 18.2f + Mathf.Cos(ang) * 5.6f;
                float ry = 50.0f + Mathf.Sin(ang) * 3.9f;
                if (IsInSpring(rx, ry)) continue;
                Sprite rsp = _reedSprites[i % _reedSprites.Length];
                if (rsp != null)
                    CreateDepthSortedObject($"Spring_Reed_{i}", props.transform, rsp, GridToLocal(rx, ry), 0.70f + (float)rng.NextDouble() * 0.16f);
            }
        }

        // NPC & Spawn clearance zones so no random tree/bush/rock ever occludes a character!
        Vector2[] npcClearZones =
        {
            entryGateGrid, spawnGrid, new Vector2(27.5f, 32.5f), // Gate, Spawn, Teleport Pillar
            new Vector2(28.5f, 11.2f), new Vector2(35.5f, 11.2f),
            new Vector2(22.5f, 25.5f), new Vector2(25.8f, 23.0f),
            new Vector2(40.6f, 27.6f), new Vector2(32.0f, 38.5f),
            new Vector2(43.2f, 34.8f), new Vector2(23.6f, 35.0f),
            new Vector2(39.2f, 21.0f), new Vector2(32.0f, 34.4f),
            new Vector2(34.0f, 17.5f),
        };

        bool IsNearProtected(float gx, float gy, float minDist)
        {
            Vector2 p = new Vector2(gx, gy);
            for (int i = 0; i < npcClearZones.Length; i++)
                if (Vector2.Distance(p, npcClearZones[i]) < minDist) return true;
            if (Vector2.Distance(p, new Vector2(18.2f, 19.2f)) < 7.8f) return true;
            for (int i = 0; i < yurts.Length; i++)
                if (Vector2.Distance(p, yurts[i]) < 6.0f) return true;
            return false;
        }

        // 10. Rich organic multi-layer Steppe Acacia & Prairie Oak perimeter forest + corner groves
        if (_treeSprites != null && _treeSprites.Length > 0)
        {
            for (int gx = 2; gx < mapWidth - 2; gx += 3)
            {
                for (int gy = 2; gy < mapHeight - 2; gy += 3)
                {
                    bool outerRing = gx <= 7 || gx >= mapWidth - 8 || gy <= 6 || gy >= mapHeight - 7;
                    bool innerGrove =
                        (gx <= 13 && gy <= 14) ||                      // NW corner grove
                        (gx >= mapWidth - 14 && gy <= 14) ||           // NE corner grove
                        (gx <= 12 && gy >= 26 && gy <= 44) ||          // West meadow fringe
                        (gx >= mapWidth - 12 && gy >= 37) ||           // SE shade grove
                        (gx <= 13 && gy >= mapHeight - 13);            // SW oasis canopy

                    if (!outerRing && !innerGrove) continue;
                    if (gx >= 18 && gx <= 46 && gy <= 10) continue; // Keep NE palisade & gate open
                    if (IsInSpring(gx, gy) || IsInSpringBank(gx, gy)) continue;
                    if (IsVillageRoadOrClearing(gx, gy)) continue;
                    if (IsNearProtected(gx, gy, 5.2f)) continue;
                    if (innerGrove && !outerRing && rng.Next(100) < 42) continue;

                    float jx = (float)(rng.NextDouble() - 0.5) * 1.1f;
                    float jy = (float)(rng.NextDouble() - 0.5) * 1.1f;
                    Sprite tsp = _treeSprites[rng.Next(_treeSprites.Length)];
                    float baseScale = (tsp == _acaciaTreeSprite) ? 0.96f : 1.08f;
                    CreateDepthSortedObject($"BorderTree_{gx}_{gy}", props.transform, tsp, GridToLocal(gx + jx, gy + jy), baseScale + (float)rng.NextDouble() * 0.24f);
                }
            }

            // Signature scenic Steppe Acacia trees framing village landmarks (checked clear of all NPCs!)
            Vector2[] accentAcacias =
            {
                new Vector2(25.8f, 14.5f),
                new Vector2(42.2f, 13.0f),
                new Vector2(13.5f, 45.5f),
                new Vector2(25.5f, 52.8f),
                new Vector2(52.5f, 23.2f),
                new Vector2(52.5f, 38.0f),
            };
            for (int i = 0; i < accentAcacias.Length; i++)
            {
                Sprite tsp = _acaciaTreeSprite != null ? _acaciaTreeSprite : _treeSprites[0];
                CreateDepthSortedObject($"AccentAcacia_{i + 1}", props.transform, tsp, GridToLocal(accentAcacias[i].x, accentAcacias[i].y), 1.02f);
            }
        }

        // 11. Scattered pixel-art prairie ferns, wildflower tufts, stumps, mossy logs & boulders
        for (int gx = 9; gx < mapWidth - 9; gx += 4)
        {
            for (int gy = 11; gy < mapHeight - 9; gy += 4)
            {
                if (IsVillageRoadOrClearing(gx, gy) || IsInSpring(gx, gy)) continue;
                if (IsNearProtected(gx, gy, 4.2f)) continue;

                int roll = rng.Next(100);
                Vector2 p = GridToLocal(gx + (float)(rng.NextDouble() - 0.5) * 1.4f, gy + (float)(rng.NextDouble() - 0.5) * 1.4f);
                if (roll < 30 && _bushSprites != null && _bushSprites.Length > 0)
                    CreateDepthSortedObject($"Bush_{gx}_{gy}", props.transform, _bushSprites[rng.Next(_bushSprites.Length)], p, 0.72f + (float)rng.NextDouble() * 0.16f);
                else if (roll >= 30 && roll < 44 && _rockSprites != null && _rockSprites.Length > 0)
                    CreateDepthSortedObject($"Rock_{gx}_{gy}", props.transform, _rockSprites[rng.Next(_rockSprites.Length)], p, 0.70f + (float)rng.NextDouble() * 0.14f);
            }
        }

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureCentaurNPCs()
    {
        if (transform.Find("CentaurGoldCommander_NPC") != null) return;

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Transform pTf = mover != null ? mover.transform : null;

        // 1. Red-Armor Spear Guard — NE Gate Left Flank
        SpawnCentaurFromSheet("CentaurGateGuard_L", "Vệ Binh Xích Giáp", "[E] Vệ Binh Xích Giáp",
            "FantasiaCentaur/Residents/Centaur_06_RedSpear",
            CentaurVillagerNPC25D.RoleMode.GateGuard, 28.5f, 11.2f, 0, 0.66f, pTf, inv, hud,
            new[]
            {
                "Vệ Binh Xích Giáp: Chào mừng lữ khách từ Đại Đồng Bằng tới Làng Nhân Mã!",
                "Vệ Binh Xích Giáp: Cổng Đông Bắc luôn có hai chiến binh canh giữ suốt ngày đêm."
            });

        // 2. Blue-Banner Knight Guard — NE Gate Right Flank
        SpawnCentaurFromSheet("CentaurGateGuard_R", "Thủ Kỳ Nhân Mã", "[E] Thủ Kỳ Nhân Mã",
            "FantasiaCentaur/Residents/Centaur_04_BannerKnight",
            CentaurVillagerNPC25D.RoleMode.GateGuard, 35.5f, 11.2f, 0, 0.68f, pTf, inv, hud,
            new[]
            {
                "Thủ Kỳ Nhân Mã: Dưới lá cờ xanh của bộ tộc, không một kẻ xâm phạm nào dám bén mảng lại gần!",
                "Thủ Kỳ Nhân Mã: Tiến thẳng vào quảng trường Lửa Thiêng nếu ngươi muốn gặp Thống Lĩnh Kim Giáp và Công Chúa."
            });

        // 3. Golden-Armor Commander — NW Grand Chieftain Pavilion Courtyard
        SpawnCentaurFromSheet("CentaurGoldCommander_NPC", "Thống Lĩnh Kim Giáp", "[E] Thống Lĩnh Kim Giáp",
            "FantasiaCentaur/Residents/Centaur_08_GoldCommander",
            CentaurVillagerNPC25D.RoleMode.Elder, 22.5f, 25.5f, 1, 0.72f, pTf, inv, hud,
            new[]
            {
                "Thống Lĩnh Kim Giáp: Ta chỉ huy đội cận vệ thảo nguyên bảo vệ Làng Nhân Mã. Chào đón ngươi, người bạn phương xa!",
                "Thống Lĩnh Kim Giáp: Phía đông nam là Rừng Rậm Amazon, nơi một chiến binh của tộc ta đang trấn giữ cổng rừng.",
                "Thống Lĩnh Kim Giáp: Hãy nghỉ ngơi bên bếp Lửa Thiêng và chuẩn bị thật kỹ trước khi băng qua Đại Đồng Bằng!"
            });

        // 4. Crowned Royal Lancer Princess — Beside Chief Pavilion
        SpawnCentaurFromSheet("CentaurPrincess_NPC", "Công Chúa Nhân Mã", "[E] Công Chúa Nhân Mã",
            "FantasiaCentaur/Residents/Centaur_02_RoyalPrincess",
            CentaurVillagerNPC25D.RoleMode.Elder, 25.8f, 23.0f, 1, 0.68f, pTf, inv, hud,
            new[]
            {
                "Công Chúa Nhân Mã: Rất vui được gặp ngươi tại vương thôn thảo nguyên này!",
                "Công Chúa Nhân Mã: Thanh trường thương này được truyền lại qua ba đời hoàng tộc Nhân Mã.",
                "Công Chúa Nhân Mã: Nếu ngươi ghé qua Đại Đồng Bằng vào lúc hoàng hôn, gió đồng cỏ nơi đó đẹp đến nghẹt thở đấy."
            });

        // 5. Red-Uniform Courier Merchant — Nomad Market Stall 1 (sells potions for G)
        SpawnCentaurFromSheet("CentaurMerchant_NPC", "Sứ Giả Thảo Nguyên", "[E] Sứ Giả Thảo Nguyên",
            "FantasiaCentaur/Residents/Centaur_05_RedCourier",
            CentaurVillagerNPC25D.RoleMode.Merchant, 40.6f, 27.6f, 0, 0.66f, pTf, inv, hud,
            new[]
            {
                "Sứ Giả Thảo Nguyên: Ta vừa phi ngựa chuyển thư và dược thảo tươi từ khắp vùng về! Mua bình máu bằng Vàng Fantasia (G) nhé?",
                "Sứ Giả Thảo Nguyên: Hôm nay hàng về nhiều lắm, mang theo vài lọ dự phòng trên đường phiêu lưu là chắc ăn nhất!"
            });

        // 6. Checkered-Barding Jousting Knight — South Plaza Patrol
        SpawnCentaurFromSheet("CentaurJoustKnight_NPC", "Kỵ Sĩ Giải Đấu", "[E] Kỵ Sĩ Giải Đấu",
            "FantasiaCentaur/Residents/Centaur_03_JoustKnight",
            CentaurVillagerNPC25D.RoleMode.Villager, 32.0f, 38.5f, 0, 0.67f, pTf, inv, hud,
            new[]
            {
                "Kỵ Sĩ Giải Đấu: Ta đang tập luyện cho giải đấu thương hằng năm của bộ tộc!",
                "Kỵ Sĩ Giải Đấu: Đấu trường Hoàng gia bên Kinh thành rất náo nhiệt, hôm nào rảnh ta cũng muốn sang tỉ thí."
            },
            new[] { GridToLocal(30.5f, 38.0f), GridToLocal(34.5f, 41.0f) });

        // 7. Silver-Plate Veteran Knight — SE Stall & Forge Side
        SpawnCentaurFromSheet("CentaurVeteran_NPC", "Hiệp Sĩ Thiết Giáp", "[E] Hiệp Sĩ Thiết Giáp",
            "FantasiaCentaur/Residents/Centaur_07_SteelVeteran",
            CentaurVillagerNPC25D.RoleMode.Villager, 43.2f, 34.8f, 0, 0.68f, pTf, inv, hud,
            new[]
            {
                "Hiệp Sĩ Thiết Giáp: Bộ giáp bạc này đã cùng ta đi qua hàng chục trận bảo vệ thảo nguyên.",
                "Hiệp Sĩ Thiết Giáp: Giữ vững nhịp thở và bước chạy, ngươi sẽ không bao giờ gục ngã giữa chiến trận."
            });

        // 8. Curly Blonde Silver-Armor Noblewoman — West Plaza (gentle stroll)
        SpawnCentaurFromSheet("CentaurSilverFlower_NPC", "Tiểu Thư Hoa Tuyết", "[E] Tiểu Thư Hoa Tuyết",
            "FantasiaCentaur/Residents/Centaur_01_SilverFlower",
            CentaurVillagerNPC25D.RoleMode.Villager, 23.6f, 35.0f, 1, 0.66f, pTf, inv, hud,
            new[]
            {
                "Tiểu Thư Hoa Tuyết: Bông hoa cài tóc này là quà từ khu vườn phía bắc. Ngươi thấy hợp với bộ giáp trắng của ta không?",
                "Tiểu Thư Hoa Tuyết: Ánh lửa trại giữa quảng trường lúc hoàng hôn khiến cả ngôi làng ấm áp lắm."
            },
            new[] { GridToLocal(22.5f, 34.5f), GridToLocal(25.2f, 36.8f) });

        // 9. Blonde Elf-Ear Noble Maid — NE Yurt Courtyard
        SpawnCentaurFromSheet("CentaurNobleMaid_NPC", "Quý Cô Thảo Nguyên", "[E] Quý Cô Thảo Nguyên",
            "FantasiaCentaur/Residents/Centaur_09_NobleMaid",
            CentaurVillagerNPC25D.RoleMode.Villager, 39.2f, 21.0f, 0, 0.66f, pTf, inv, hud,
            new[]
            {
                "Quý Cô Thảo Nguyên: Chào buổi sáng! Ta đang chăm lo lều khách và máng nước sạch cho các chiến binh trở về.",
                "Quý Cô Thảo Nguyên: Làng Nhân Mã luôn rộng cửa chào đón những vị khách lịch thiệp như ngươi!"
            });

        // 10. Blue-Cape Blonde Human Traveler — strolls all 4 directions around the Sacred Bonfire plaza
        SpawnCentaurFromSheet("CentaurBlueCapeTraveler_NPC", "Lữ Khách Áo Choàng Lam", "[E] Lữ Khách Áo Choàng Lam",
            "FantasiaCentaur/Residents/Centaur_10_BlueCapeTraveler",
            CentaurVillagerNPC25D.RoleMode.Villager, 32.0f, 34.4f, 0, 0.50f, pTf, inv, hud,
            new[]
            {
                "Lữ Khách Áo Choàng Lam: Chào cậu! Tớ từ Kinh thành băng qua Đại Đồng Bằng ghé thăm Làng Nhân Mã đấy.",
                "Lữ Khách Áo Choàng Lam: Không khí thảo nguyên ở đây trong lành, dạo quanh bếp Lửa Thiêng thích thật!",
                "Lữ Khách Áo Choàng Lam: Cư dân Nhân Mã tuy nghiêm nghị khi canh gác nhưng lại rất hiếu khách với lữ khách."
            },
            new[]
            {
                GridToLocal(32.0f, 34.4f),
                GridToLocal(35.6f, 29.6f),
                GridToLocal(32.0f, 25.8f),
                GridToLocal(28.8f, 29.6f),
            });
    }

    private void EnsureCentaurCompanion()
    {
        if (transform.Find("CentaurCompanion_NPC") != null) return;
        Texture2D walkTex = Resources.Load<Texture2D>("FantasiaCentaur/CentaurCompanion_WalkSheet");
        Texture2D atkTex = Resources.Load<Texture2D>("FantasiaCentaur/CentaurCompanion_AttackSheet");
        if (walkTex == null || atkTex == null) return;

        // CompanionNPC25D expects 8x4 row order: 0=SE, 1=SW, 2=NE, 3=NW (matches raw sheet layout).
        Sprite[][] walkRows = SliceCentaurSheetWithPivot(walkTex, new Vector2(0.5f, 7f / 189f), 120f);
        Sprite[][] atkRows = SliceCentaurSheetWithPivot(atkTex, new Vector2(0.5f, 7f / 189f), 120f);

        GameObject go = new GameObject("CentaurCompanion_NPC");
        go.transform.SetParent(transform, false);
        // Open sunlit entry avenue between NE gate spawn (32, 11.5) and Sacred Bonfire plaza (32, 30).
        Vector2 lp = GridToLocal(34.0f, 17.5f);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * 0.68f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = walkRows[1][0]; // SW facing down-left along the entry road
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

        CompanionNPC25D comp = go.AddComponent<CompanionNPC25D>();
        comp.ConfigureCombatCompanion(
            "Nữ Kiếm Khách Nhân Mã",
            "[E] Nữ Kiếm Khách Nhân Mã",
            walkRows[0], walkRows[1], walkRows[2], walkRows[3],
            atkRows[0], atkRows[1], atkRows[2], atkRows[3],
            mover != null ? mover.transform : null,
            inv, hud,
            customAttackDamage: 22,
            customMoveSpeed: 2.25f,
            customAttackRange: 1.22f,
            customAttackCooldown: 0.98f,
            customRecruitMsg: "Được thôi! Bốn vó thảo nguyên và thanh loan đao của ta sẽ phi nước đại sát cánh bảo vệ ngươi khắp Fantasia!",
            customDialogue: new[]
            {
                "Nữ Kiếm Khách Nhân Mã: Chào lữ khách! Ta là chiến binh tự do của Làng Nhân Mã, chuyên săn quái quanh thảo nguyên và bìa rừng.",
                "Nữ Kiếm Khách Nhân Mã: Thanh loan đao và bộ cung sau lưng giúp ta ứng chiến nhanh gọn trong mọi trận phục kích.",
                "Nữ Kiếm Khách Nhân Mã: Nếu ngươi cần thêm một đồng đội dũng mãnh phi cùng tổ đội, cứ lên tiếng mời ta nhé!"
            });
    }

    private static Sprite[][] SliceCentaurSheetWithPivot(Texture2D tex, Vector2 pivot, float ppu)
    {
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            rows[r] = new Sprite[8];
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
                rows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), pivot, ppu);
        }
        return rows;
    }

    private Sprite[][] SliceCentaurSheet(string resourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        Sprite[][] rows = new Sprite[4][];
        // Normalized 1344x756 (8x4) row order: 0=SW, 1=SE, 2=NE, 3=NW
        for (int r = 0; r < 4; r++)
        {
            rows[r] = new Sprite[8];
            int y = (3 - r) * ch;
            for (int c = 0; c < 8; c++)
                rows[r][c] = Sprite.Create(tex, new Rect(c * cw, y, cw, ch), new Vector2(0.5f, 6f / 189f), 120f);
        }
        return rows;
    }

    private void SpawnCentaurFromSheet(
        string goName, string displayName, string prompt, string sheetResPath,
        CentaurVillagerNPC25D.RoleMode mode, float gx, float gy, int defaultFacing, float scale,
        Transform player, PlayerInventoryStatus25D inv, GameHUD25D hud,
        string[] lines, Vector2[] waypoints = null)
    {
        Sprite[][] rows = SliceCentaurSheet(sheetResPath);
        if (rows == null) return;
        SpawnCentaur(goName, displayName, prompt, mode, gx, gy, defaultFacing, Color.white, scale, rows, player, inv, hud, lines, waypoints);
    }

    private void SpawnCentaur(
        string goName, string displayName, string prompt, CentaurVillagerNPC25D.RoleMode mode,
        float gx, float gy, int defaultFacing, Color tint, float scale,
        Sprite[][] rows, Transform player, PlayerInventoryStatus25D inv, GameHUD25D hud,
        string[] lines, Vector2[] waypoints = null)
    {
        GameObject go = new GameObject(goName);
        go.transform.SetParent(transform, false);
        Vector2 lp = GridToLocal(gx, gy);
        go.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(lp.y * sortScale);

        CentaurVillagerNPC25D npc = go.AddComponent<CentaurVillagerNPC25D>();
        npc.Configure(displayName, prompt, mode, defaultFacing, tint,
            rows[0], rows[1], rows[2], rows[3],
            player, inv, hud, lines, waypoints);
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        _blockedEllipses.Clear();

        // Flanking NE palisade walls (leave gate corridor gx 29.2..34.8 wide open!)
        _blockedRects.Add(new Rect(18.4f, 4.8f, 11.0f, 2.4f));
        _blockedRects.Add(new Rect(34.6f, 4.8f, 11.0f, 2.4f));

        List<Vector2> protectedPts = new List<Vector2> { SpawnLocalPosition, ExitGateLocalPosition, GridToLocal(27.5f, 32.5f) };
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform ch = transform.GetChild(i);
            if (ch.name == GeneratedContainerName) continue;
            if (ch.GetComponent<SpriteRenderer>() != null || ch.GetComponent<TeleportPillar25D>() != null)
                protectedPts.Add(new Vector2(ch.localPosition.x, ch.localPosition.y));
        }

        Transform props = transform.Find(GeneratedContainerName + "/StructuresAndFlora");
        if (props != null)
        {
            for (int i = 0; i < props.childCount; i++)
            {
                Transform ch = props.GetChild(i);
                string n = ch.name;
                Vector2 p = new Vector2(ch.localPosition.x, ch.localPosition.y);
                float s = Mathf.Max(0.3f, Mathf.Abs(ch.localScale.x));

                if (n == "Centaur_Chief_Hall")
                    TryAddEllipse(p + new Vector2(0f, 0.25f * s), 1.35f * s, 0.65f * s, protectedPts);
                else if (n.StartsWith("Centaur_Yurt_"))
                    TryAddEllipse(p + new Vector2(0f, 0.20f * s), 1.05f * s, 0.52f * s, protectedPts);
                else if (n == "Sacred_Bonfire")
                    TryAddEllipse(p + new Vector2(0f, 0.05f), 0.55f, 0.28f, protectedPts);
                else if (n.StartsWith("Totem_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f), 0.22f, 0.12f, protectedPts);
                else if (n.StartsWith("Centaur_Stall_"))
                    TryAddEllipse(p + new Vector2(0f, 0.08f * s), 0.66f * s, 0.30f * s, protectedPts);
                else if (n.StartsWith("Centaur_Trough_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.45f * s, 0.22f * s, protectedPts);
                else if (n.StartsWith("Centaur_Brazier_"))
                    TryAddEllipse(p + new Vector2(0f, 0.03f * s), 0.20f * s, 0.11f * s, protectedPts);
                else if (n.StartsWith("Centaur_Haystack_"))
                    TryAddEllipse(p + new Vector2(0f, 0.08f * s), 0.48f * s, 0.24f * s, protectedPts);
                else if (n.StartsWith("Centaur_Dummy_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.22f * s, 0.12f * s, protectedPts);
                else if (n.StartsWith("BorderTree_") || n.StartsWith("AccentAcacia_"))
                    TryAddEllipse(p + new Vector2(0f, 0.05f * s), 0.34f * s, 0.18f * s, protectedPts);
                else if (n.StartsWith("Bush_") || n.StartsWith("Rock_"))
                    TryAddEllipse(p + new Vector2(0f, 0.04f * s), 0.28f * s, 0.15f * s, protectedPts);
            }
        }
        _boundsBuilt = true;
    }

    private void TryAddEllipse(Vector2 center, float rx, float ry, List<Vector2> protectedPts)
    {
        float padRx = rx + 0.14f;
        float padRy = ry + 0.10f;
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
        bool inGateCorridor = Mathf.Abs(g.x - entryGateGrid.x) <= 2.6f && g.y <= 12f;
        float minY = inGateCorridor ? 5.2f : 7.4f;
        if (g.x < 7.0f || g.x > mapWidth - 7.0f || g.y < minY || g.y > mapHeight - 7.0f) return false;
        if (IsInSpring(g.x, g.y)) return false;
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

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (_spriteMaterial != null) sr.sharedMaterial = _spriteMaterial;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    private GameObject CreateDepthSortedObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale)
    {
        int order = -Mathf.RoundToInt(localPos.y * sortScale);
        return CreateSpriteObject(objName, parent, sprite, localPos, scale, order);
    }
}
