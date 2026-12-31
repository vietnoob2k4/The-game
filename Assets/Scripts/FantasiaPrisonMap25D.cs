using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grim 20x14 2:1 dimetric isometric interior map for Fantasia City's Royal Prison ("Nhà tù Kinh thành").
/// Entered from the iron portcullis keep at the North-East corner of FantasiaCityRoot (grid 42.5, 10.5).
/// Features:
/// - 3 Northern iron-barred holding cells (with the middle cell door open so players can walk right inside!)
/// - 2 High-security Eastern holding cells
/// - Damp slate flagstones, straw-flecked cell floors, moonlight-barred dungeon walls
/// - Warden's oak desk with glowing lantern, standing iron floor torches & supply crates
/// - Auto-loads sprites from Resources/FantasiaPrison/ if Inspector fields are empty.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaPrisonMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 30;
    [SerializeField] private int mapHeight = 20;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorStone;
    [SerializeField] private Sprite floorCell;
    [SerializeField] private Sprite floorBorder;

    [Header("Walls & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite wallGrateSE;
    [SerializeField] private Sprite wallGrateSW;
    [SerializeField] private Sprite doorSE;

    [Header("Iron Cell Bars & Props")]
    [SerializeField] private Sprite barsSE;
    [SerializeField] private Sprite barsSW;
    [SerializeField] private Sprite cotSprite;
    [SerializeField] private Sprite deskSprite;
    [SerializeField] private Sprite torchSprite;
    [SerializeField] private Sprite cratesSprite;
    [SerializeField] private Sprite stairsDownSprite;

    private const string GeneratedContainerName = "GeneratedPrisonInterior";
    private const string LayoutVersionTag = "__SpaciousPrison_v4";
    private const string ResourcePrefix = "FantasiaPrison/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 10.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.2f, 10.5f);
    public Vector2 StairsDownLocal => GridToLocal(14.5f, 16.6f);
    public Vector2 StairsDownSpawnLocal => GridToLocal(14.5f, 14.3f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnsureSpritesLoaded()
    {
        if (floorStone == null) floorStone = Resources.Load<Sprite>(ResourcePrefix + "prison_floor_stone");
        if (floorCell == null) floorCell = Resources.Load<Sprite>(ResourcePrefix + "prison_floor_cell");
        if (floorBorder == null) floorBorder = Resources.Load<Sprite>(ResourcePrefix + "prison_floor_border");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_sw");
        if (wallGrateSE == null) wallGrateSE = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_grate_se");
        if (wallGrateSW == null) wallGrateSW = Resources.Load<Sprite>(ResourcePrefix + "prison_wall_grate_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "prison_door_se");
        if (barsSE == null) barsSE = Resources.Load<Sprite>(ResourcePrefix + "prison_bars_se");
        if (barsSW == null) barsSW = Resources.Load<Sprite>(ResourcePrefix + "prison_bars_sw");
        if (cotSprite == null) cotSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_cot");
        if (deskSprite == null) deskSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_desk");
        if (torchSprite == null) torchSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_torch");
        if (cratesSprite == null) cratesSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_crates");
        if (stairsDownSprite == null) stairsDownSprite = Resources.Load<Sprite>(ResourcePrefix + "prison_stairs_down");
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildMap();
        }
    }

    private void Awake()
    {
        if (mapWidth < 30) mapWidth = 30;
        if (mapHeight < 20) mapHeight = 20;
        EnsureSpritesLoaded();
        EnsureGenerated();
        EnsureBounds();
    }

    public Vector2 GridToLocal(float gx, float gy)
    {
        float cx = gx - mapWidth * 0.5f;
        float cy = gy - mapHeight * 0.5f;
        return new Vector2((cx - cy) * (tileStepX * 0.5f), -(cx + cy) * (tileStepY * 0.5f));
    }

    public Vector2 LocalToGrid(Vector2 localPos)
    {
        float cx = (localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        float cy = (-localPos.x / (tileStepX * 0.5f) - localPos.y / (tileStepY * 0.5f)) * 0.5f;
        return new Vector2(cx + mapWidth * 0.5f, cy + mapHeight * 0.5f);
    }

    public void BuildMap()
    {
        if (mapWidth < 30) mapWidth = 30;
        if (mapHeight < 20) mapHeight = 20;
        EnsureSpritesLoaded();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying)
            {
                existing.SetParent(null, false);
                existing.gameObject.SetActive(false);
                Destroy(existing.gameObject);
            }
            else DestroyImmediate(existing.gameObject);
        }

        if (floorStone == null)
        {
            Debug.LogWarning("[FantasiaPrisonMap25D] Missing floor sprites in Resources/FantasiaPrison/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Damp slate flagstones with straw-strewn holding cell floors
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isNorthCells = gx >= 5 && gx <= 21 && gy >= 0 && gy <= 4;
                bool isEastCells = gx >= 24 && gx <= 29 && gy >= 5 && gy <= 16;
                Sprite s;
                if ((isNorthCells || isEastCells) && floorCell != null) s = floorCell;
                else if (isBorder && floorBorder != null) s = floorBorder;
                else s = floorStone;

                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Ashlar stone perimeter walls with iron-barred moonlight windows & heavy exit door
        // Matches FantasiaCastleInteriorMap25D convention: prison_wall_se/sw, prison_door_se & prison_bars_se/sw align seamlessly with flipX=false.
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 10) ? doorSE : ((gy == 2 || gy == 6 || gy == 14 || gy == 18) ? wallGrateSE : wallSE);
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24, flipX: false);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 6 || gx == 12 || gx == 18 || gx == 24 || gx == 28) ? wallGrateSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24, flipX: false);
        }

        // 3. North Holding Cell Block (4 spacious cells: gx=[5..8], [9..13 OPEN DOOR!], [14..17], [18..21], gy=[0..4])
        PlaceProp("Bars_N_Cell1_A", props, barsSW, 5.5f, 4.5f, 1.0f, flipX: false);
        PlaceProp("Bars_N_Cell1_B", props, barsSW, 7.5f, 4.5f, 1.0f, flipX: false);
        PlaceProp("Bars_N_Cell3_A", props, barsSW, 14.5f, 4.5f, 1.0f, flipX: false);
        PlaceProp("Bars_N_Cell3_B", props, barsSW, 16.5f, 4.5f, 1.0f, flipX: false);
        PlaceProp("Bars_N_Cell4_A", props, barsSW, 18.5f, 4.5f, 1.0f, flipX: false);
        PlaceProp("Bars_N_Cell4_B", props, barsSW, 20.5f, 4.5f, 1.0f, flipX: false);
        // Full-depth side dividers (gy=-0.5..4.5 => 3 panels each at 0.5, 2.5 & 3.5)
        float[] nDivXs = { 4.5f, 8.5f, 13.5f, 17.5f, 21.5f };
        for (int i = 0; i < nDivXs.Length; i++)
        {
            PlaceProp($"Bars_N_Div{i}_A", props, barsSE, nDivXs[i], 0.5f, 1.0f, flipX: false);
            PlaceProp($"Bars_N_Div{i}_B", props, barsSE, nDivXs[i], 2.5f, 1.0f, flipX: false);
            PlaceProp($"Bars_N_Div{i}_C", props, barsSE, nDivXs[i], 3.5f, 1.0f, flipX: false);
        }

        // 4. East High-Security Cell Block (3 cells: gx=[24..29], gy=[5..8], [9..12], [13..16])
        float[] eFrontYs = { 5.5f, 7.5f, 9.5f, 11.5f, 13.5f, 15.5f };
        for (int i = 0; i < eFrontYs.Length; i++)
            PlaceProp($"Bars_E_Front_{i}", props, barsSE, 23.5f, eFrontYs[i], 1.0f, flipX: false);
        float[] eDivYs = { 4.5f, 8.5f, 12.5f, 16.5f };
        float[] eDivXs = { 24.5f, 26.5f, 28.5f };
        for (int r = 0; r < eDivYs.Length; r++)
            for (int c = 0; c < eDivXs.Length; c++)
                PlaceProp($"Bars_E_Div{r}_{c}", props, barsSW, eDivXs[c], eDivYs[r], 1.0f, flipX: false);

        // 5. Prisoner wooden bunk cots inside all 7 cells
        PlaceProp("Cot_N1", props, cotSprite, 6.6f, 1.5f, 0.94f);
        PlaceProp("Cot_N2", props, cotSprite, 11.0f, 1.5f, 0.94f);
        PlaceProp("Cot_N3", props, cotSprite, 15.6f, 1.5f, 0.94f);
        PlaceProp("Cot_N4", props, cotSprite, 19.6f, 1.5f, 0.94f);
        PlaceProp("Cot_E1", props, cotSprite, 27.0f, 6.5f, 0.94f);
        PlaceProp("Cot_E2", props, cotSprite, 27.0f, 10.5f, 0.94f);
        PlaceProp("Cot_E3", props, cotSprite, 27.0f, 14.5f, 0.94f);

        // 6. Warden's guard station desks & stacked supply crates
        PlaceProp("WardenDesk", props, deskSprite, 8.5f, 10.5f, 1.02f);
        PlaceProp("GuardDesk_East", props, deskSprite, 18.5f, 10.5f, 0.98f, flipX: true);
        PlaceProp("Crates_SW_1", props, cratesSprite, 2.2f, 16.8f, 0.96f);
        PlaceProp("Crates_SW_2", props, cratesSprite, 4.2f, 17.6f, 0.90f);
        PlaceProp("Crates_NW", props, cratesSprite, 2.2f, 2.2f, 0.92f);
        PlaceProp("Crates_NE", props, cratesSprite, 25.5f, 2.0f, 0.92f);

        // 7. Standing iron floor torches illuminating the spacious prison hall & staircase
        Vector2[] torches =
        {
            new Vector2(3.0f, 8.2f),   new Vector2(3.0f, 12.8f),
            new Vector2(9.0f, 6.5f),   new Vector2(14.5f, 6.5f),
            new Vector2(20.5f, 6.5f),  new Vector2(11.5f, 16.6f),
            new Vector2(17.5f, 16.6f), new Vector2(21.5f, 12.5f),
        };
        for (int i = 0; i < torches.Length; i++)
        {
            PlaceProp($"Torch_{i + 1}", props, torchSprite, torches[i].x, torches[i].y, 0.82f);
        }

        // 8. Descending stone staircase leading down to Royal Prison Basement B1 (wide & substantial)
        if (stairsDownSprite != null)
        {
            CreateSprite("Stairs_Down_B1", props, stairsDownSprite, StairsDownLocal, 1.65f, -15000);
        }

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();
        // Locked North cell #1 (gx=[5..8]) and #3-#4 (gx=[14..21]); cell #2 gx=[9..13] stays OPEN!
        _blockedRects.Add(new Rect(4.2f, 0.0f, 4.6f, 4.9f));
        _blockedRects.Add(new Rect(13.4f, 0.0f, 8.4f, 4.9f));
        // Side bar dividers & cot for middle open cell #2
        _blockedRects.Add(new Rect(8.2f, 0.0f, 0.6f, 4.8f));
        _blockedRects.Add(new Rect(13.2f, 0.0f, 0.6f, 4.8f));
        _blockedRects.Add(new Rect(10.1f, 0.7f, 1.8f, 1.6f));
        // Locked East high-security cells #1..#3
        _blockedRects.Add(new Rect(23.4f, 4.4f, 6.6f, 12.6f));
        // Warden's desks & supply crate clusters
        _blockedRects.Add(new Rect(7.6f, 9.7f, 1.8f, 1.6f));
        _blockedRects.Add(new Rect(17.6f, 9.7f, 1.8f, 1.6f));
        _blockedRects.Add(new Rect(1.3f, 15.9f, 3.8f, 2.5f));
        _blockedRects.Add(new Rect(1.3f, 1.3f, 1.8f, 1.8f));
        _blockedRects.Add(new Rect(24.6f, 1.1f, 1.8f, 1.8f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.15f || g.x > mapWidth - 0.80f || g.y < 0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _blockedRects.Count; i++)
            if (_blockedRects[i].Contains(g)) return false;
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

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias, bool flipX = false)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, flipX);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool flipX = false)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), flipX);
    }

    private void CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool flipX = false)
    {
        if (s == null) return;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        sr.flipX = flipX;
    }
}
