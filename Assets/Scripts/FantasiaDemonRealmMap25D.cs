using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the sprawling 64x64 Volcanic Demon Realm ("Quỷ Giới") accessed from the north corner
/// rift gate of Fantasia Forest. Features:
///  - North Obsidian Citadel & Demon Queen Throne Terrace (DemonQueen_NPC at (32.0, 17.8))
///  - Central Blood-Magma Fountain Plaza (32, 32)
///  - 4 Molten Lava Lakes framing the 4 corners with wide obsidian flagstone bridges
///  - West Abyssal Rift Gate returning to Fantasia Forest (exitGrid = (6, 32), spawnGrid = (9, 32))
///  - East Demonic Monolith Sanctuary & Void-Violet Demon Grove
///  - 8 Demon Manors, 30 Crimson Ashwood & Void-Violet Demon Trees, 24 Hellfire Lamps & Braziers
/// </summary>
[DisallowMultipleComponent]
public class FantasiaDemonRealmMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size (Massive Volcanic Realm)")]
    [SerializeField, Min(24)] private int mapWidth = 64;
    [SerializeField, Min(24)] private int mapHeight = 64;
    [SerializeField] private int seed = 666420;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Sprites")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] floorSprites; // 0=basalt, 1=ember ash, 2=obsidian flagstone
    [SerializeField] private Sprite lavaSprite;
    [SerializeField] private Sprite basaltSprite;
    [SerializeField] private Sprite bloodCrystalSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite portalArchSprite;
    [SerializeField] private Sprite citadelSprite;
    [SerializeField] private Sprite houseSprite;
    [SerializeField] private Sprite fountainSprite;
    [SerializeField] private Sprite lampSprite;
    [SerializeField] private Sprite treeCrimsonSprite;
    [SerializeField] private Sprite treeVoidSprite;
    [SerializeField] private Sprite monolithSprite;
    [SerializeField] private Sprite rugSprite;

    [Header("Spawn & Exit (Grid Coords)")]
    [SerializeField] private Vector2Int exitGrid = new Vector2Int(6, 32);
    [SerializeField] private Vector2Int spawnGrid = new Vector2Int(9, 32);

    private const string GeneratedContainerName = "GeneratedDemonRealm";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private bool[,] _lavaMap;
    private bool _collisionBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 ExitLocalPosition => GridToLocal(exitGrid.x, exitGrid.y);
    public Vector2 QueenLocalPosition => GridToLocal(32.0f, 17.8f);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildDemonRealm();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        RefreshCollisionFromScene(true);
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

    private static bool IsLavaTile(int gx, int gy)
    {
        bool inLava =
            Vector2.Distance(new Vector2(gx, gy), new Vector2(14.5f, 14.5f)) <= 4.4f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(49.5f, 14.5f)) <= 4.4f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(14.5f, 49.5f)) <= 4.4f ||
            Vector2.Distance(new Vector2(gx, gy), new Vector2(49.5f, 49.5f)) <= 4.4f;
        bool onBridgeOrPlaza =
            (gx >= 24 && gx <= 40 && gy >= 24 && gy <= 40) ||
            (gx >= 5 && gx <= 58 && gy >= 29 && gy <= 35) ||
            (gx >= 29 && gx <= 35 && gy >= 5 && gy <= 58) ||
            (gx >= 20 && gx <= 44 && gy >= 7 && gy <= 23) ||
            (gx >= 20 && gx <= 44 && gy >= 42 && gy <= 56) ||
            (gx >= 6 && gx <= 22 && gy >= 23 && gy <= 41) ||
            (gx >= 42 && gx <= 57 && gy >= 22 && gy <= 42);
        return inLava && !onBridgeOrPlaza;
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _lavaMap = new bool[mapWidth, mapHeight];
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (IsLavaTile(gx, gy)) _lavaMap[gx, gy] = true;
            }
        }

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        bool synced = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);

        if (!synced)
        {
            _obstacles.Add(new TileMapLiveSync25D.GridRect(29.0f, 35.0f, 10.0f, 14.5f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(30.5f, 33.5f, 30.7f, 33.3f));
        }
        _collisionBuilt = true;
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("DR_") ||
            baseName.StartsWith("Demon_Exit_Arch") ||
            baseName.StartsWith("Brazier_") ||
            baseName.StartsWith("BloodCrystal_") ||
            baseName.StartsWith("DemonLamp_"))
            return TileMapLiveSync25D.PropSpec.NonSolid(0);

        if (baseName.Contains("Citadel")) return TileMapLiveSync25D.PropSpec.Solid(2.90f, 2.75f, 1.18f, 0, -0.75f, -0.75f);
        if (baseName.Contains("DemonHouse")) return TileMapLiveSync25D.PropSpec.Solid(1.80f, 1.75f, 0.90f, 0, -0.55f, -0.55f);
        if (baseName.Contains("Fountain")) return TileMapLiveSync25D.PropSpec.Solid(1.45f, 1.25f, 1.00f);
        if (baseName.Contains("DemonTree")) return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.65f, 0.92f);
        if (baseName.Contains("Monolith")) return TileMapLiveSync25D.PropSpec.Solid(0.56f, 0.56f, 1.08f);
        return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.85f);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        if (!_collisionBuilt || _lavaMap == null) RefreshCollisionFromScene(true);
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 5.0f || g.x > mapWidth - 6.0f || g.y < 5.0f || g.y > mapHeight - 6.0f) return false;

        int ix = Mathf.Clamp(Mathf.RoundToInt(g.x), 0, mapWidth - 1);
        int iy = Mathf.Clamp(Mathf.RoundToInt(g.y), 0, mapHeight - 1);
        if (_lavaMap != null && _lavaMap[ix, iy]) return false;

        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        }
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

    public void BuildDemonRealm()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorSprites == null || floorSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaDemonRealmMap25D] Missing floorSprites; cannot build Demon Realm.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);
        GameObject decorGroup = new GameObject("FloorDecor");
        decorGroup.transform.SetParent(root.transform, false);
        GameObject propsGroup = new GameObject("Props");
        propsGroup.transform.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);
        bool[,] isLava = new bool[mapWidth, mapHeight];
        bool[,] isRoad = new bool[mapWidth, mapHeight];
        bool[,] isReserved = new bool[mapWidth, mapHeight];

        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (IsLavaTile(gx, gy))
                {
                    isLava[gx, gy] = true;
                    isReserved[gx, gy] = true;
                }
            }
        }

        // Grand Obsidian Boulevards & Plazas
        MarkRect(isRoad, isReserved, isLava, 5, 58, 29, 35);
        MarkRect(isRoad, isReserved, isLava, 29, 35, 5, 58);
        MarkRect(isRoad, isReserved, isLava, 24, 40, 24, 40);
        MarkRect(isRoad, isReserved, isLava, 20, 44, 7, 23);
        MarkRect(isRoad, isReserved, isLava, 6, 22, 23, 41);
        MarkRect(isRoad, isReserved, isLava, 42, 57, 22, 42);
        MarkRect(isRoad, isReserved, isLava, 20, 44, 42, 56);
        MarkRect(isRoad, isReserved, isLava, 19, 45, 21, 23);
        MarkRect(isRoad, isReserved, isLava, 19, 45, 41, 43);
        MarkRect(isRoad, isReserved, isLava, 21, 23, 19, 45);
        MarkRect(isRoad, isReserved, isLava, 41, 43, 19, 45);

        for (int gx = 5; gx <= mapWidth - 6; gx++)
            for (int gy = 5; gy <= mapHeight - 6; gy++)
                isReserved[gx, gy] = true;

        // Lay basalt, ember-ash, obsidian road & molten lava tiles in exact painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;
                Sprite s;
                if (isLava[gx, gy] && lavaSprite != null) s = lavaSprite;
                else if (isRoad[gx, gy] && floorSprites.Length > 2) s = floorSprites[2];
                else s = (rng.Next(100) < 58 || floorSprites.Length < 2) ? floorSprites[0] : floorSprites[1];
                CreateSpriteObject($"DT_{gx}_{gy}", terrainGroup.transform, s, pos, 1f, order, false);
            }
        }

        // Royal crimson carpets framing throne plaza & sanctuaries
        if (rugSprite != null)
        {
            PlaceFloorDecor("Rug_ThroneEntry", decorGroup.transform, rugSprite, 32.0f, 18.2f, 1.95f, false);
            PlaceFloorDecor("Rug_PlazaW", decorGroup.transform, rugSprite, 27.0f, 32.0f, 1.25f, false);
            PlaceFloorDecor("Rug_PlazaE", decorGroup.transform, rugSprite, 37.0f, 32.0f, 1.25f, false);
            PlaceFloorDecor("Rug_EastAltar", decorGroup.transform, rugSprite, 52.0f, 32.0f, 1.45f, false);
            PlaceFloorDecor("Rug_SouthHall", decorGroup.transform, rugSprite, 32.0f, 49.0f, 1.50f, false);
        }

        // Centerpieces & Districts
        PlaceIf("Demon_Citadel", propsGroup.transform, citadelSprite, 32.0f, 12.2f, 1.22f, false);
        PlaceIf("Plaza_Fountain", propsGroup.transform, fountainSprite, 32.0f, 32.0f, 1.00f, false);
        PlaceIf("Demon_Monolith", propsGroup.transform, monolithSprite, 52.0f, 32.0f, 1.12f, false);
        if (portalArchSprite != null)
        {
            PlaceDepthProp("Demon_Exit_Arch", propsGroup.transform, portalArchSprite, exitGrid.x - 0.8f, exitGrid.y - 0.4f, 0.90f, false);
        }

        // 8 Volcanic Demon Manors forming the dark capital districts
        Vector3[] houses =
        {
            new Vector3(11.5f, 24.5f, 0f), new Vector3(11.5f, 39.5f, 1f),
            new Vector3(22.0f, 11.5f, 0f), new Vector3(42.0f, 11.5f, 1f),
            new Vector3(45.5f, 24.5f, 0f), new Vector3(45.5f, 39.5f, 1f),
            new Vector3(22.0f, 54.0f, 0f), new Vector3(42.0f, 54.0f, 1f),
        };
        for (int i = 0; i < houses.Length; i++)
            PlaceIf($"DemonHouse_{i + 1}", propsGroup.transform, houseSprite, houses[i].x, houses[i].y, 0.90f, houses[i].z > 0.5f);

        // 30 Demon Realm Trees (Crimson Ashwood & Void-Violet Ember Trees)
        Vector4[] trees =
        {
            new Vector4(25.5f, 25.5f, 0.88f, 0), new Vector4(38.5f, 25.5f, 0.88f, 1),
            new Vector4(25.5f, 38.5f, 0.88f, 1), new Vector4(38.5f, 38.5f, 0.88f, 0),
            new Vector4(25.5f, 9.2f, 1.00f, 0),  new Vector4(38.5f, 9.2f, 1.00f, 1),
            new Vector4(21.2f, 16.8f, 0.84f, 1), new Vector4(42.8f, 16.8f, 0.84f, 0),
            new Vector4(8.5f, 10.5f, 0.96f, 0),  new Vector4(19.5f, 8.2f, 0.90f, 1),
            new Vector4(9.0f, 19.2f, 0.86f, 1),  new Vector4(44.5f, 8.2f, 0.92f, 0),
            new Vector4(55.5f, 10.5f, 0.98f, 1), new Vector4(55.0f, 19.2f, 0.86f, 0),
            new Vector4(8.5f, 44.5f, 0.90f, 0),  new Vector4(9.0f, 54.0f, 0.96f, 1),
            new Vector4(19.5f, 55.8f, 0.88f, 1), new Vector4(44.5f, 55.8f, 0.90f, 0),
            new Vector4(55.5f, 44.5f, 0.92f, 1), new Vector4(55.0f, 54.0f, 0.98f, 0),
            new Vector4(53.0f, 24.5f, 0.95f, 1), new Vector4(56.2f, 27.2f, 0.88f, 0),
            new Vector4(53.0f, 39.5f, 0.95f, 0), new Vector4(56.2f, 36.8f, 0.88f, 1),
            new Vector4(7.8f, 24.5f, 0.86f, 0),  new Vector4(7.8f, 39.5f, 0.86f, 1),
            new Vector4(19.2f, 26.2f, 0.80f, 1), new Vector4(19.2f, 38.2f, 0.80f, 0),
            new Vector4(44.2f, 27.5f, 0.82f, 0), new Vector4(44.2f, 36.5f, 0.82f, 1),
        };
        for (int i = 0; i < trees.Length; i++)
        {
            Vector4 t = trees[i];
            Sprite sp = (t.w < 0.5f || treeVoidSprite == null) ? treeCrimsonSprite : treeVoidSprite;
            if (sp != null)
                PlaceDepthProp($"DemonTree_{(t.w < 0.5f ? "Crimson" : "Void")}_{i + 1}", propsGroup.transform, sp, t.x, t.y, t.z, i % 2 == 1);
        }

        // Hellfire street lamps lining every grand obsidian avenue
        if (lampSprite != null)
        {
            Vector2[] lamps =
            {
                new Vector2(28.5f, 28.5f), new Vector2(35.5f, 28.5f),
                new Vector2(28.5f, 35.5f), new Vector2(35.5f, 35.5f),
                new Vector2(10.5f, 29.0f), new Vector2(10.5f, 35.0f),
                new Vector2(18.0f, 29.0f), new Vector2(18.0f, 35.0f),
                new Vector2(23.5f, 29.0f), new Vector2(23.5f, 35.0f),
                new Vector2(40.5f, 29.0f), new Vector2(40.5f, 35.0f),
                new Vector2(47.5f, 29.0f), new Vector2(47.5f, 35.0f),
                new Vector2(51.0f, 28.5f), new Vector2(51.0f, 35.5f),
                new Vector2(29.0f, 16.5f), new Vector2(35.0f, 16.5f),
                new Vector2(29.0f, 23.0f), new Vector2(35.0f, 23.0f),
                new Vector2(29.0f, 41.0f), new Vector2(35.0f, 41.0f),
                new Vector2(29.0f, 48.0f), new Vector2(35.0f, 48.0f),
            };
            for (int i = 0; i < lamps.Length; i++)
                PlaceDepthProp($"DemonLamp_{i + 1}", propsGroup.transform, lampSprite, lamps[i].x, lamps[i].y, 0.72f, i % 2 == 1);
        }

        // Hellfire Braziers & Blood-Crystal clusters
        if (brazierSprite != null)
        {
            Vector2[] br = { new Vector2(7.6f, 29.5f), new Vector2(7.6f, 34.5f), new Vector2(27.0f, 15.0f), new Vector2(37.0f, 15.0f), new Vector2(28.0f, 46.5f), new Vector2(36.0f, 46.5f) };
            for (int i = 0; i < br.Length; i++) PlaceDepthProp($"Brazier_{i + 1}", propsGroup.transform, brazierSprite, br[i].x, br[i].y, 0.72f, false);
        }
        if (bloodCrystalSprite != null)
        {
            Vector2[] bc = { new Vector2(24.0f, 24.0f), new Vector2(40.0f, 24.0f), new Vector2(24.0f, 40.0f), new Vector2(40.0f, 40.0f), new Vector2(52.0f, 28.0f), new Vector2(52.0f, 36.0f), new Vector2(28.0f, 8.2f), new Vector2(36.0f, 8.2f) };
            for (int i = 0; i < bc.Length; i++) PlaceDepthProp($"BloodCrystal_{i + 1}", propsGroup.transform, bloodCrystalSprite, bc[i].x, bc[i].y, 0.90f, i % 2 == 1);
        }

        // Volcanic basalt spires & blood crystals ringing the rim
        for (int gx = 0; gx < mapWidth; gx++)
        {
            for (int gy = 0; gy < mapHeight; gy++)
            {
                if (isLava[gx, gy] || isRoad[gx, gy] || isReserved[gx, gy]) continue;
                bool nearEdge = gx <= 3 || gy <= 3 || gx >= mapWidth - 4 || gy >= mapHeight - 4;
                int roll = rng.Next(100);
                if (nearEdge ? roll < 82 : roll < 38)
                {
                    Sprite sp = (roll < 56 || bloodCrystalSprite == null) ? basaltSprite : bloodCrystalSprite;
                    if (sp == null) continue;
                    float scale = 0.78f + (float)rng.NextDouble() * 0.44f;
                    Vector2 pos = GridToLocal(gx, gy) + new Vector2((float)(rng.NextDouble() - 0.5) * 0.24f, (float)(rng.NextDouble() - 0.5) * 0.14f);
                    CreateSpriteObject($"DR_{gx}_{gy}", propsGroup.transform, sp, pos, scale, -Mathf.RoundToInt(pos.y * sortScale), rng.Next(2) == 1);
                }
            }
        }

        RefreshCollisionFromScene(true);
    }

    private void MarkRect(bool[,] road, bool[,] reserved, bool[,] lava, int x0, int x1, int y0, int y1)
    {
        for (int gx = Mathf.Max(0, x0); gx <= Mathf.Min(mapWidth - 1, x1); gx++)
            for (int gy = Mathf.Max(0, y0); gy <= Mathf.Min(mapHeight - 1, y1); gy++)
            { road[gx, gy] = true; reserved[gx, gy] = true; lava[gx, gy] = false; }
    }

    private void PlaceIf(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        if (sprite == null) return;
        PlaceDepthProp(objName, parent, sprite, gx, gy, scale, flipX);
    }

    private void PlaceFloorDecor(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        CreateSpriteObject(objName, parent, sprite, GridToLocal(gx, gy), scale, -14950, flipX);
    }

    private void PlaceDepthProp(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSpriteObject(objName, parent, sprite, pos, scale, -Mathf.RoundToInt(pos.y * sortScale), flipX);
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder, bool flipX)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = sortingOrder;
        sr.flipX = flipX;
        return go;
    }
}
