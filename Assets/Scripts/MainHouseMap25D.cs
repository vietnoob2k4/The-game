using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the main character's apartment using the exact same modular 2:1 dimetric
/// isometric tilemap architecture as FantasiaForestMap25D and FantasiaCaveMap25D:
/// painter-ordered floor tiles, seam-aligned 2-tile wall modules, Y-depth-sorted
/// furniture/props, and single-source-of-truth grid collision & interaction anchors.
/// </summary>
[DisallowMultipleComponent]
public class MainHouseMap25D : MonoBehaviour
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(8)] private int mapWidth = 16;
    [SerializeField, Min(8)] private int mapHeight = 10;

    [Header("Tile Spacing (Local Units, Exact 2:1 Isometric)")]
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floor Tiles (128x80 RGBA, 126x63 Top Diamond)")]
    [SerializeField] private Sprite floorLiving0;
    [SerializeField] private Sprite floorLiving1;
    [SerializeField] private Sprite floorWood0;
    [SerializeField] private Sprite floorWood1;
    [SerializeField] private Sprite floorStudy0;
    [SerializeField] private Sprite floorKitchen0;
    [SerializeField] private Sprite floorBath0;
    [SerializeField] private Sprite floorBalcony0;

    [Header("Wall Modules (2-Tile Span = 126x63 Front Face)")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallDoorSE;
    [SerializeField] private Sprite wallWindowSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallBathSW;
    [SerializeField] private Sprite wallBathSE;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite wallGlassDoorSE;
    [SerializeField] private Sprite railingSE;
    [SerializeField] private Sprite railingSW;

    [Header("Furniture & Decor Props")]
    [SerializeField] private Sprite propSofa;
    [SerializeField] private Sprite propCoffeeTable;
    [SerializeField] private Sprite propTvStand;
    [SerializeField] private Sprite propFan;
    [SerializeField] private Sprite propShoeRack;
    [SerializeField] private Sprite propKitchenCounter;
    [SerializeField] private Sprite propFridge;
    [SerializeField] private Sprite propDiningTable;
    [SerializeField] private Sprite propBed;
    [SerializeField] private Sprite propNightstand;
    [SerializeField] private Sprite propWardrobe;
    [SerializeField] private Sprite propClothesRack;
    [SerializeField] private Sprite propDevDesk;
    [SerializeField] private Sprite propOfficeChair;
    [SerializeField] private Sprite propBoxes;
    [SerializeField] private Sprite propPlantMonstera;
    [SerializeField] private Sprite propToilet;
    [SerializeField] private Sprite propSinkMirror;
    [SerializeField] private Sprite propShower;
    [SerializeField] private Sprite propWashingMachine;
    [SerializeField] private Sprite propDryingRack;
    [SerializeField] private Sprite propPlanterBox;
    [SerializeField] private Sprite propRug;
    [SerializeField] private Sprite propDoormat;

    private const string GeneratedContainerName = "GeneratedHouse";

    [System.Serializable]
    private struct GridRect
    {
        public float gxMin;
        public float gxMax;
        public float gyMin;
        public float gyMax;

        public GridRect(float x0, float x1, float y0, float y1)
        {
            gxMin = x0;
            gxMax = x1;
            gyMin = y0;
            gyMax = y1;
        }

        public bool Contains(float gx, float gy)
        {
            return gx > gxMin && gx < gxMax && gy > gyMin && gy < gyMax;
        }
    }

    // Tight furniture footprints in grid space (rebuilt automatically whenever BuildHouse runs)
    private readonly List<GridRect> _obstacles = new List<GridRect>();

    // Interaction anchors in local plane space (single source of truth)
    public Vector2 FrontDoorLocalPosition => GridToLocal(0.05f, 6.5f);
    public Vector2 FrontDoorSpawnLocalPosition => GridToLocal(0.95f, 6.85f);
    public Vector2 WardrobeLocalPosition => GridToLocal(10.0f, 1.35f);
    public Vector2 KnifePickupLocalPosition => GridToLocal(3.2f, 6.9f) + new Vector2(0f, 0.34f);

    private void Awake()
    {
        EnsureCollisionTable();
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

    public void BuildHouse()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorLiving0 == null)
        {
            Debug.LogWarning("[MainHouseMap25D] Missing floorLiving0; cannot build house.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);

        GameObject terrainGroup = new GameObject("Terrain");
        terrainGroup.transform.SetParent(root.transform, false);

        GameObject decorGroup = new GameObject("FloorDecor");
        decorGroup.transform.SetParent(root.transform, false);

        GameObject wallsGroup = new GameObject("Walls");
        wallsGroup.transform.SetParent(root.transform, false);

        GameObject propsGroup = new GameObject("Props");
        propsGroup.transform.SetParent(root.transform, false);

        // 1. Lay all floor tiles in isometric painter's order (gx + gy ascending)
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int startX = Mathf.Max(0, sum - (mapHeight - 1));
            int endX = Mathf.Min(mapWidth - 1, sum);
            for (int gx = startX; gx <= endX; gx++)
            {
                int gy = sum - gx;
                Sprite s = PickRoomFloor(gx, gy);
                if (s == null) continue;
                CreateSpriteObject($"T_{gx}_{gy}", terrainGroup.transform, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // 2. Flat floor rugs / doormat (above floor tiles, well below player/furniture)
        CreateSpriteObject("Decor_Doormat", decorGroup.transform, propDoormat, GridToLocal(0.2f, 6.5f), 0.88f, -15000, false);
        CreateSpriteObject("Decor_LivingRug", decorGroup.transform, propRug, GridToLocal(3.2f, 6.9f), 1.0f, -14990, false);

        // 3. Outer Back-Left Wall (gx = -0.5, facing SE, gy = -0.5..9.5)
        PlaceWall("Wall_BackL_0", wallsGroup.transform, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_BackL_Win", wallsGroup.transform, wallWindowSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_BackL_2", wallsGroup.transform, wallPlainSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_FrontDoor", wallsGroup.transform, wallDoorSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_BackL_4", wallsGroup.transform, wallPlainSE, -0.5f, 8.5f, -24);

        // 4. Outer Back-Right Wall (gy = -0.5, facing SW, gx = -0.5..15.5)
        PlaceWall("Wall_BackR_0", wallsGroup.transform, wallPlainSW, 0.5f, -0.5f, -24);
        PlaceWall("Wall_Kitchen_Win", wallsGroup.transform, wallWindowSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_BackR_2", wallsGroup.transform, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Wall_BackR_3", wallsGroup.transform, wallPlainSW, 6.5f, -0.5f, -24);
        PlaceWall("Wall_Bedroom_Win", wallsGroup.transform, wallWindowSW, 8.5f, -0.5f, -24);
        PlaceWall("Wall_BackR_5", wallsGroup.transform, wallPlainSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_Bath_0", wallsGroup.transform, wallBathSW, 12.5f, -0.5f, -24);
        PlaceWall("Wall_Bath_1", wallsGroup.transform, wallBathSW, 14.5f, -0.5f, -24);

        // 5. Interior Cutaway Divider Walls (with wide 2+ tile doorways!)
        // Kitchen <-> Living (gy = 3.5, open doorway gx = 1.5..3.5)
        PlaceWall("Div_KL_0", wallsGroup.transform, wallLowSW, 0.5f, 3.5f, -5);
        PlaceWall("Div_KL_1", wallsGroup.transform, wallLowSW, 4.5f, 3.5f, -5);

        // Left rooms <-> Center rooms (gx = 5.5, open doors gy = 1.5..3.5 and gy = 5.5..7.5)
        PlaceWall("Div_LC_0", wallsGroup.transform, wallLowSE, 5.5f, 0.5f, -5);
        PlaceWall("Div_LC_1", wallsGroup.transform, wallLowSE, 5.5f, 4.5f, -5);
        PlaceWall("Div_LC_2", wallsGroup.transform, wallLowSE, 5.5f, 8.5f, -5);

        // Bedroom <-> Study (gy = 4.5, wide open entry gx = 5.5..9.5)
        PlaceWall("Div_BS_0", wallsGroup.transform, wallLowSW, 10.5f, 4.5f, -5);

        // Center rooms <-> Bathroom & Balcony (gx = 11.5)
        PlaceWall("Wall_Bath_Div", wallsGroup.transform, wallBathSE, 11.5f, 0.5f, -18);
        PlaceWall("Div_Balc_0", wallsGroup.transform, wallLowSE, 11.5f, 5.5f, -5);
        PlaceWall("Door_Balcony_Glass", wallsGroup.transform, wallGlassDoorSE, 11.5f, 7.5f, -8);
        PlaceWall("Div_Balc_1", wallsGroup.transform, wallLowSE, 11.5f, 8.5f, -6);

        // Bathroom <-> Balcony (gy = 4.5)
        PlaceWall("Div_BB_0", wallsGroup.transform, wallLowSW, 12.5f, 4.5f, -5);
        PlaceWall("Div_BB_1", wallsGroup.transform, wallLowSW, 14.5f, 4.5f, -5);

        // 6. Outer Balcony Railings (flush corner at 15.5, 9.5)
        PlaceWall("Rail_SE_0", wallsGroup.transform, railingSE, 15.5f, 5.5f, 10);
        PlaceWall("Rail_SE_1", wallsGroup.transform, railingSE, 15.5f, 7.5f, 10);
        PlaceWall("Rail_SE_2", wallsGroup.transform, railingSE, 15.5f, 8.5f, 10);
        PlaceWall("Rail_SW_0", wallsGroup.transform, railingSW, 12.5f, 9.5f, 10);
        PlaceWall("Rail_SW_1", wallsGroup.transform, railingSW, 14.5f, 9.5f, 10);

        // 7. Furniture & Props (Y-depth-sorted!)
        // Kitchen & Dining
        PlaceProp("Fridge", propsGroup.transform, propFridge, 0.55f, 0.72f, 0.90f, false);
        PlaceProp("KitchenCounter", propsGroup.transform, propKitchenCounter, 2.65f, 0.72f, 0.96f, true);
        PlaceProp("DiningTable", propsGroup.transform, propDiningTable, 3.55f, 2.35f, 0.94f, false);
        PlaceProp("KitchenBoxes", propsGroup.transform, propBoxes, 0.35f, 2.75f, 0.78f, false);

        // Living Room & Entry
        PlaceProp("ShoeRack", propsGroup.transform, propShoeRack, 0.15f, 8.25f, 0.94f, false);
        PlaceProp("LivingPlant", propsGroup.transform, propPlantMonstera, 4.85f, 4.65f, 0.88f, false);
        PlaceProp("Sofa", propsGroup.transform, propSofa, 2.15f, 6.05f, 0.96f, false);
        PlaceProp("CoffeeTable", propsGroup.transform, propCoffeeTable, 3.2f, 6.9f, 0.95f, false);
        PlaceProp("TVStand", propsGroup.transform, propTvStand, 4.45f, 7.85f, 0.96f, false);
        PlaceProp("StandingFan", propsGroup.transform, propFan, 4.85f, 5.85f, 0.92f, false);

        // Bedroom
        PlaceProp("Nightstand", propsGroup.transform, propNightstand, 6.45f, 1.15f, 0.92f, false);
        PlaceProp("Bed", propsGroup.transform, propBed, 8.65f, 1.40f, 0.98f, false);
        PlaceProp("Wardrobe", propsGroup.transform, propWardrobe, 10.45f, 0.65f, 0.96f, true);
        PlaceProp("ClothesRack", propsGroup.transform, propClothesRack, 10.85f, 2.85f, 0.92f, true);

        // Study / Dev Room
        PlaceProp("DevDesk", propsGroup.transform, propDevDesk, 8.2f, 6.45f, 1.00f, false);
        PlaceProp("OfficeChair", propsGroup.transform, propOfficeChair, 8.6f, 7.55f, 0.94f, false);
        PlaceProp("StudyBoxes", propsGroup.transform, propBoxes, 6.65f, 8.65f, 0.82f, false);
        PlaceProp("StudyPlant", propsGroup.transform, propPlantMonstera, 10.65f, 6.05f, 0.86f, false);

        // Bathroom
        PlaceProp("Toilet", propsGroup.transform, propToilet, 12.55f, 0.65f, 0.92f, true);
        PlaceProp("SinkMirror", propsGroup.transform, propSinkMirror, 14.45f, 0.72f, 0.90f, true);
        PlaceProp("Shower", propsGroup.transform, propShower, 14.65f, 2.90f, 0.90f, false);

        // Balcony
        PlaceProp("WashingMachine", propsGroup.transform, propWashingMachine, 12.55f, 5.85f, 0.92f, true);
        PlaceProp("DryingRack", propsGroup.transform, propDryingRack, 14.2f, 6.25f, 0.92f, false);
        PlaceProp("PlanterBox_1", propsGroup.transform, propPlanterBox, 13.05f, 8.55f, 0.92f, false);
        PlaceProp("PlanterBox_2", propsGroup.transform, propPlanterBox, 14.65f, 7.75f, 0.88f, true);

        EnsureCollisionTable();
    }

    private void EnsureCollisionTable()
    {
        if (_obstacles.Count > 0) return;
        // Kitchen & Dining
        _obstacles.Add(new GridRect(-0.1f, 1.15f, -0.1f, 1.25f)); // Fridge
        _obstacles.Add(new GridRect(1.55f, 3.65f, -0.1f, 1.35f)); // KitchenCounter
        _obstacles.Add(new GridRect(2.75f, 4.35f, 1.75f, 2.95f)); // DiningTable
        _obstacles.Add(new GridRect(-0.1f, 0.85f, 2.25f, 3.25f)); // KitchenBoxes

        // Living Room & Entry
        _obstacles.Add(new GridRect(-0.1f, 0.70f, 7.65f, 8.85f)); // ShoeRack
        _obstacles.Add(new GridRect(4.40f, 5.30f, 4.15f, 5.10f)); // LivingPlant
        _obstacles.Add(new GridRect(1.30f, 3.05f, 5.40f, 6.60f)); // Sofa
        _obstacles.Add(new GridRect(2.60f, 3.80f, 6.45f, 7.35f)); // CoffeeTable
        _obstacles.Add(new GridRect(3.75f, 5.10f, 7.35f, 8.35f)); // TVStand
        _obstacles.Add(new GridRect(4.50f, 5.20f, 5.50f, 6.20f)); // StandingFan

        // Bedroom
        _obstacles.Add(new GridRect(6.05f, 6.90f, 0.65f, 1.60f)); // Nightstand
        _obstacles.Add(new GridRect(7.45f, 9.75f, 0.45f, 2.35f)); // Bed
        _obstacles.Add(new GridRect(9.85f, 11.10f, -0.1f, 1.25f)); // Wardrobe
        _obstacles.Add(new GridRect(10.35f, 11.40f, 2.25f, 3.45f)); // ClothesRack

        // Study / Dev Room
        _obstacles.Add(new GridRect(7.10f, 9.35f, 5.60f, 7.15f)); // DevDesk
        _obstacles.Add(new GridRect(8.15f, 9.05f, 7.15f, 7.95f)); // OfficeChair
        _obstacles.Add(new GridRect(6.15f, 7.15f, 8.15f, 9.15f)); // StudyBoxes
        _obstacles.Add(new GridRect(10.20f, 11.15f, 5.55f, 6.50f)); // StudyPlant

        // Bathroom
        _obstacles.Add(new GridRect(12.05f, 13.05f, 0.15f, 1.15f)); // Toilet
        _obstacles.Add(new GridRect(13.95f, 14.95f, 0.15f, 1.25f)); // SinkMirror
        _obstacles.Add(new GridRect(14.00f, 15.35f, 2.25f, 3.55f)); // Shower

        // Balcony
        _obstacles.Add(new GridRect(12.05f, 13.05f, 5.30f, 6.35f)); // WashingMachine
        _obstacles.Add(new GridRect(13.60f, 14.80f, 5.65f, 6.85f)); // DryingRack
        _obstacles.Add(new GridRect(12.35f, 13.75f, 8.15f, 9.05f)); // PlanterBox_1
        _obstacles.Add(new GridRect(14.15f, 15.15f, 7.10f, 8.40f)); // PlanterBox_2
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        float gx = g.x;
        float gy = g.y;

        // Outer bounds (stay inside apartment floor & balcony railing)
        if (gx < -0.15f || gx > mapWidth - 0.85f || gy < -0.15f || gy > mapHeight - 0.75f)
        {
            return false;
        }

        // Furniture obstacles
        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].Contains(gx, gy))
            {
                return false;
            }
        }
        return true;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 target = currentLocal + deltaLocal;
        if (CanStepBetween(currentLocal, target))
        {
            return target;
        }

        Vector2 slideX = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (CanStepBetween(currentLocal, slideX))
        {
            return slideX;
        }

        Vector2 slideY = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (CanStepBetween(currentLocal, slideY))
        {
            return slideY;
        }

        return currentLocal;
    }

    private bool CanStepBetween(Vector2 fromLocal, Vector2 toLocal)
    {
        if (!IsWalkableLocal(toLocal))
        {
            return false;
        }

        Vector2 a = LocalToGrid(fromLocal);
        Vector2 b = LocalToGrid(toLocal);

        // Interior wall crossings (allow wide open doorways!)
        // 1. Kitchen <-> Living wall at gy = 3.5 (doorway gx in [1.5, 3.5])
        if (CrossedLine(a.y, b.y, 3.5f))
        {
            float cx = LerpAtCross(a.x, b.x, a.y, b.y, 3.5f);
            if (cx < 5.5f && (cx < 1.55f || cx > 3.45f)) return false;
        }

        // 2. Left <-> Center wall at gx = 5.5 (doorways gy in [1.5, 3.5] and [5.5, 7.5])
        if (CrossedLine(a.x, b.x, 5.5f))
        {
            float cy = LerpAtCross(a.y, b.y, a.x, b.x, 5.5f);
            bool inDoor1 = cy >= 1.55f && cy <= 3.45f;
            bool inDoor2 = cy >= 5.55f && cy <= 7.45f;
            if (!inDoor1 && !inDoor2) return false;
        }

        // 3. Bedroom <-> Study wall at gy = 4.5 (open doorway gx in [5.5, 9.5]; blocked for gx > 9.5)
        if (CrossedLine(a.y, b.y, 4.5f))
        {
            float cx = LerpAtCross(a.x, b.x, a.y, b.y, 4.5f);
            if (cx > 9.55f) return false; // blocks both Bedroom<->Study corner wall AND Bath<->Balcony wall!
        }

        // 4. Center <-> Bathroom/Balcony wall at gx = 11.5 (open Bath door gy in [1.5, 4.4], Balcony sliding door gy in [6.5, 8.4])
        if (CrossedLine(a.x, b.x, 11.5f))
        {
            float cy = LerpAtCross(a.y, b.y, a.x, b.x, 11.5f);
            bool inBathDoor = cy >= 1.55f && cy <= 4.35f;
            bool inBalconyDoor = cy >= 6.55f && cy <= 8.35f;
            if (!inBathDoor && !inBalconyDoor) return false;
        }

        return true;
    }

    private static bool CrossedLine(float a, float b, float line)
    {
        return (a < line && b >= line) || (a >= line && b < line);
    }

    private static float LerpAtCross(float u0, float u1, float v0, float v1, float line)
    {
        float denom = v1 - v0;
        if (Mathf.Abs(denom) < 0.0001f) return 0.5f * (u0 + u1);
        float t = Mathf.Clamp01((line - v0) / denom);
        return Mathf.Lerp(u0, u1, t);
    }

    private Sprite PickRoomFloor(int gx, int gy)
    {
        if (gx <= 5 && gy <= 3) return floorKitchen0 != null ? floorKitchen0 : floorLiving0;
        if (gx <= 5 && gy >= 4) return ((gx + gy) % 2 == 0 || floorLiving1 == null) ? floorLiving0 : floorLiving1;
        if (gx <= 11 && gy <= 4) return ((gx + gy) % 2 == 0 || floorWood1 == null) ? floorWood0 : floorWood1;
        if (gx <= 11 && gy >= 5) return floorStudy0 != null ? floorStudy0 : floorWood0;
        if (gy <= 4) return floorBath0 != null ? floorBath0 : floorLiving0;
        return floorBalcony0 != null ? floorBalcony0 : floorLiving0;
    }

    private void PlaceWall(string objName, Transform parent, Sprite sprite, float gx, float gy, int depthBias)
    {
        if (sprite == null) return;
        Vector2 pos = GridToLocal(gx, gy);
        int order = -Mathf.RoundToInt(pos.y * sortScale) + depthBias;
        CreateSpriteObject(objName, parent, sprite, pos, 1f, order, false);
    }

    private void PlaceProp(string objName, Transform parent, Sprite sprite, float gx, float gy, float scale, bool flipX)
    {
        if (sprite == null) return;
        Vector2 pos = GridToLocal(gx, gy);
        int order = -Mathf.RoundToInt(pos.y * sortScale);
        CreateSpriteObject(objName, parent, sprite, pos, scale, order, flipX);
    }

    private GameObject CreateSpriteObject(string objName, Transform parent, Sprite sprite, Vector2 localPos, float scale, int sortingOrder, bool flipX)
    {
        if (sprite == null) return null;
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
