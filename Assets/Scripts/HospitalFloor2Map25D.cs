using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 22x14 modern 2:1 isometric Hospital Floor 2 ("Bệnh viện - Tầng 2")
/// inside HospitalFloor2Root, accessed via the stainless-steel elevator on Floor 1 (gx=6.5, gy=-0.5):
/// - Operating Room (NW): central surgical table, twin IV/vital monitors, surgical supply cabinets & sterile sink
/// - Lab & Diagnostics Wing (SW): doctor analysis desk, reagent cabinets, exam table & waiting bench
/// - Intensive Care Unit / ICU (Center & NE): 4 monitored ICU beds with privacy screens & central nurse station
/// - VIP Recovery Suite (East): warm lobby flooring, private VIP bed, doctor desk, guest seating & washstand.
/// Reuses serialized HospitalInteriorMap25D sprites & HallwayMap25D elevator sprite (zero new art assets required).
/// </summary>
[DisallowMultipleComponent]
public class HospitalFloor2Map25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Isometric Grid)")]
    [SerializeField, Min(16)] private int mapWidth = 22;
    [SerializeField, Min(10)] private int mapHeight = 14;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;

    [Header("Material")]
    [SerializeField] private Material spriteMaterial;

    [Header("Floors")]
    [SerializeField] private Sprite floorWhite;
    [SerializeField] private Sprite floorMint;
    [SerializeField] private Sprite floorLobby;

    [Header("Walls")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallBathSW;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite wallLowSW;
    [SerializeField] private Sprite wallAcSW;
    [SerializeField] private Sprite wallAcSE;
    [SerializeField] private Sprite elevatorSW;

    [Header("Hospital Equipment & Props")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propSinkMirror;
    [SerializeField] private Sprite propWaterDispenser;
    [SerializeField] private Sprite propReceptionDesk;
    [SerializeField] private Sprite propWaitingBench;
    [SerializeField] private Sprite propBed;
    [SerializeField] private Sprite propIvMonitor;
    [SerializeField] private Sprite propCurtainScreen;
    [SerializeField] private Sprite propPharmacyCabinet;
    [SerializeField] private Sprite propDoctorDesk;
    [SerializeField] private Sprite propExamTable;
    [SerializeField] private Sprite propCrossSign;

    private const string GeneratedContainerName = "GeneratedHospitalFloor2";
    private const string LayoutVersionTag = "HospitalF2_v1";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    // Anchors (aligned vertically with Floor 1 elevator at gx=6.5, gy=-0.5)
    public Vector2 ExitElevatorTriggerLocal => GridToLocal(6.5f, 0.25f);
    public Vector2 ExitElevatorSpawnLocal => GridToLocal(6.5f, 1.35f);

    public void SetSpritesFromFloor1(
        Material mat,
        Sprite fWhite, Sprite fMint, Sprite fLobby,
        Sprite wPlainSE, Sprite wPlainSW, Sprite wWindowSE, Sprite wBathSW,
        Sprite wLowSE, Sprite wLowSW, Sprite wAcSW, Sprite wAcSE, Sprite elevSW,
        Sprite pDoormat, Sprite pPlant, Sprite pSinkMirror, Sprite pWaterDispenser,
        Sprite pReceptionDesk, Sprite pWaitingBench, Sprite pBed, Sprite pIvMonitor,
        Sprite pCurtainScreen, Sprite pPharmacyCabinet, Sprite pDoctorDesk, Sprite pExamTable, Sprite pCrossSign)
    {
        spriteMaterial = mat;
        floorWhite = fWhite;
        floorMint = fMint;
        floorLobby = fLobby;
        wallPlainSE = wPlainSE;
        wallPlainSW = wPlainSW;
        wallWindowSE = wWindowSE;
        wallBathSW = wBathSW;
        wallLowSE = wLowSE;
        wallLowSW = wLowSW;
        wallAcSW = wAcSW;
        wallAcSE = wAcSE;
        elevatorSW = elevSW;
        propDoormat = pDoormat;
        propPlant = pPlant;
        propSinkMirror = pSinkMirror;
        propWaterDispenser = pWaterDispenser;
        propReceptionDesk = pReceptionDesk;
        propWaitingBench = pWaitingBench;
        propBed = pBed;
        propIvMonitor = pIvMonitor;
        propCurtainScreen = pCurtainScreen;
        propPharmacyCabinet = pPharmacyCabinet;
        propDoctorDesk = pDoctorDesk;
        propExamTable = pExamTable;
        propCrossSign = pCrossSign;
    }

    public void EnsureGenerated()
    {
        if (floorWhite == null)
        {
            HospitalInteriorMap25D f1 = FindAnyObjectByType<HospitalInteriorMap25D>(FindObjectsInactive.Include);
            if (f1 != null) f1.CopySpritesTo(this);
        }
        if (elevatorSW == null)
        {
            HallwayMap25D hw = FindAnyObjectByType<HallwayMap25D>(FindObjectsInactive.Include);
            if (hw != null) elevatorSW = hw.ElevatorSprite;
        }
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(LayoutVersionTag) == null)
        {
            BuildHospitalFloor2();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        RefreshCollisionFromScene(true);
    }

    private static Sprite LoadFixedWall(string resourcePath, Vector2 pivot)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
        s.name = resourcePath;
        return s;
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

    public void BuildHospitalFloor2()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorWhite == null)
        {
            Debug.LogWarning("[HospitalFloor2Map25D] Missing floorWhite sprite; cannot build Hospital Floor 2.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);

        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Floor tiles: sterile mint/white OR & ICU, crisp white Lab, warm lobby flooring in VIP Suite & Elevator hall
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Sprite s;
                if (gx >= 17)
                    s = floorLobby != null ? floorLobby : floorWhite;
                else if (gx >= 5 && gx <= 7 && gy <= 4)
                    s = floorLobby != null ? floorLobby : floorWhite;
                else if (gx <= 4 && gy <= 6)
                    s = floorMint != null ? floorMint : floorWhite;
                else if (gx <= 6 && gy >= 8)
                    s = floorWhite;
                else
                    s = ((gx + gy) % 2 == 0 || floorMint == null) ? floorWhite : floorMint;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        if (propDoormat != null)
            CreateSprite("Mat_Elevator_F2", decor, propDoormat, GridToLocal(6.5f, 0.35f), 0.95f, -14995, false);

        Sprite fixedAcSE = LoadFixedWall("GymInterior/gym_wall_ac_se", new Vector2(0.541f, 0.1493f)) ?? (wallAcSE != null ? wallAcSE : wallPlainSE);
        Sprite fixedAcSW = LoadFixedWall("GymInterior/gym_wall_ac_sw", new Vector2(0.4535f, 0.1486f)) ?? (wallAcSW != null ? wallAcSW : wallPlainSW);
        Sprite elevSpr = elevatorSW != null ? elevatorSW : wallPlainSW;

        // 2. Back-left NW wall (gx = -0.5)
        PlaceWall("Wall_L_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_L_Win_1", walls, wallWindowSE != null ? wallWindowSE : wallPlainSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_L_AC", walls, fixedAcSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_L_3", walls, wallPlainSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_L_Win_2", walls, wallWindowSE != null ? wallWindowSE : wallPlainSE, -0.5f, 8.5f, -24);
        PlaceWall("Wall_L_5", walls, wallPlainSE, -0.5f, 10.5f, -24);
        PlaceWall("Wall_L_6", walls, wallPlainSE, -0.5f, 12.5f, -24);

        // 3. Back-right NE wall (gy = -0.5) with Stainless-Steel Elevator to Floor 1 at gx = 6.5
        PlaceWall("Wall_R_0", walls, wallBathSW != null ? wallBathSW : wallPlainSW, 0.5f, -0.5f, -24);
        PlaceWall("Wall_R_1", walls, wallBathSW != null ? wallBathSW : wallPlainSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_R_2", walls, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Door_Elevator_Floor1", walls, elevSpr, 6.5f, -0.5f, -24);
        PlaceWall("Wall_R_4", walls, wallPlainSW, 8.5f, -0.5f, -24);
        PlaceWall("Wall_R_AC", walls, fixedAcSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_R_6", walls, wallPlainSW, 12.5f, -0.5f, -24);
        PlaceWall("Wall_R_7", walls, wallPlainSW, 14.5f, -0.5f, -24);
        PlaceWall("Wall_Vip_0", walls, wallPlainSW, 16.5f, -0.5f, -24);
        PlaceWall("Wall_Vip_1", walls, wallPlainSW, 18.5f, -0.5f, -24);
        PlaceWall("Wall_Vip_2", walls, wallPlainSW, 20.5f, -0.5f, -24);

        // Wall-mounted red cross signs
        if (propCrossSign != null)
        {
            PlaceWallDecor("CrossSign_OR", walls, propCrossSign, 2.5f, -0.45f, new Vector2(0f, 1.12f), 0.72f, 220);
            PlaceWallDecor("CrossSign_ICU", walls, propCrossSign, 12.5f, -0.45f, new Vector2(0f, 1.12f), 0.72f, 220);
            PlaceWallDecor("CrossSign_VIP", walls, propCrossSign, 18.5f, -0.45f, new Vector2(0f, 1.12f), 0.72f, 220);
        }

        // Low divider separating Operating Room & Lab Wing (gy = 7.5, wide doorway gx = 4.0..7.0)
        if (wallLowSW != null)
        {
            PlaceWall("Div_Lab_0", walls, wallLowSW, 0.5f, 7.5f, -5);
            PlaceWall("Div_Lab_1", walls, wallLowSW, 2.5f, 7.5f, -5);
        }

        // Low divider separating ICU & VIP Recovery Suite (gx = 16.5, wide doorway gy = 5.5..8.5)
        if (wallLowSE != null)
        {
            PlaceWall("Div_Vip_0", walls, wallLowSE, 16.5f, 0.5f, -5);
            PlaceWall("Div_Vip_1", walls, wallLowSE, 16.5f, 2.5f, -5);
            PlaceWall("Div_Vip_2", walls, wallLowSE, 16.5f, 4.5f, -5);
            PlaceWall("Div_Vip_3", walls, wallLowSE, 16.5f, 9.5f, -5);
            PlaceWall("Div_Vip_4", walls, wallLowSE, 16.5f, 11.5f, -5);
            PlaceWall("Div_Vip_5", walls, wallLowSE, 16.5f, 12.5f, -5);
        }

        // === ZONE 1: OPERATING ROOM / PHÒNG PHẪU THUẬT (NW) ===
        PlaceProp("PharmacyCab_OR_1", props, propPharmacyCabinet, 1.1f, 0.9f, 0.94f, false);
        PlaceProp("PharmacyCab_OR_2", props, propPharmacyCabinet, 3.6f, 0.9f, 0.94f, false);
        PlaceProp("ExamTable_OR", props, propExamTable, 2.4f, 3.5f, 0.98f, false);
        PlaceProp("IvMonitor_OR_1", props, propIvMonitor, 1.1f, 2.8f, 0.90f, false);
        PlaceProp("IvMonitor_OR_2", props, propIvMonitor, 3.8f, 2.8f, 0.90f, false);
        PlaceProp("WardSink_OR", props, propSinkMirror, 0.7f, 5.6f, 0.90f, false);

        // === ZONE 2: LAB & DIAGNOSTICS / PHÒNG XÉT NGHIỆM (SW) ===
        PlaceProp("PharmacyCab_Lab", props, propPharmacyCabinet, 0.8f, 8.8f, 0.94f, false);
        PlaceProp("DoctorDesk_Lab", props, propDoctorDesk, 2.9f, 9.3f, 0.96f, false);
        PlaceProp("ExamTable_Lab", props, propExamTable, 1.6f, 12.0f, 0.94f, false);
        PlaceProp("WaitingBench_Lab", props, propWaitingBench, 5.4f, 12.5f, 0.94f, false);
        PlaceProp("WaterDispenser_Hall", props, propWaterDispenser, 5.6f, 8.6f, 0.92f, false);
        PlaceProp("Plant_Hall_1", props, propPlant, 4.8f, 1.1f, 0.88f, false);
        PlaceProp("Plant_Hall_2", props, propPlant, 7.6f, 12.4f, 0.88f, false);

        // === ZONE 3: INTENSIVE CARE UNIT / KHU HỒI SỨC TÍCH CỰC (Center & NE) ===
        PlaceProp("Bed_ICU_1", props, propBed, 9.0f, 2.0f, 0.98f, false);
        PlaceProp("IvMonitor_ICU_1", props, propIvMonitor, 10.3f, 1.5f, 0.90f, false);
        PlaceProp("Screen_ICU_1", props, propCurtainScreen, 11.2f, 2.3f, 0.94f, false);

        PlaceProp("Bed_ICU_2", props, propBed, 13.0f, 2.0f, 0.98f, false);
        PlaceProp("IvMonitor_ICU_2", props, propIvMonitor, 14.3f, 1.5f, 0.90f, false);

        // Central ICU Nurse Monitoring Station
        PlaceProp("ReceptionDesk_ICU", props, propReceptionDesk, 11.8f, 6.2f, 0.94f, false);
        PlaceProp("Plant_ICU", props, propPlant, 8.0f, 6.2f, 0.88f, false);

        PlaceProp("Bed_ICU_3", props, propBed, 10.2f, 10.4f, 0.98f, false);
        PlaceProp("IvMonitor_ICU_3", props, propIvMonitor, 11.5f, 9.9f, 0.90f, false);
        PlaceProp("Screen_ICU_3", props, propCurtainScreen, 12.4f, 10.6f, 0.94f, false);

        PlaceProp("Bed_ICU_4", props, propBed, 14.0f, 10.4f, 0.98f, false);
        PlaceProp("IvMonitor_ICU_4", props, propIvMonitor, 15.2f, 9.9f, 0.90f, false);

        // === ZONE 4: VIP RECOVERY SUITE / PHÒNG VIP (East) ===
        PlaceProp("Bed_VIP", props, propBed, 19.2f, 2.1f, 1.00f, false);
        PlaceProp("IvMonitor_VIP", props, propIvMonitor, 20.5f, 1.6f, 0.90f, false);
        PlaceProp("WaterDispenser_VIP", props, propWaterDispenser, 17.6f, 4.0f, 0.92f, false);
        PlaceProp("WaitingBench_VIP", props, propWaitingBench, 18.4f, 8.8f, 0.96f, false);
        PlaceProp("DoctorDesk_VIP", props, propDoctorDesk, 19.2f, 11.2f, 0.94f, false);
        PlaceProp("WardSink_VIP", props, propSinkMirror, 20.7f, 12.2f, 0.88f, false);
        PlaceProp("Plant_VIP_1", props, propPlant, 17.6f, 1.1f, 0.90f, false);
        PlaceProp("Plant_VIP_2", props, propPlant, 20.7f, 8.8f, 0.88f, false);

        RefreshCollisionFromScene(true);
    }

    public void RefreshCollisionFromScene(bool syncVisuals = true)
    {
        _obstacles.Clear();
        _wallSegments.Clear();

        Transform propsRoot = transform.Find(GeneratedContainerName + "/Props");
        Transform wallsRoot = transform.Find(GeneratedContainerName + "/Walls");

        bool syncedProps = TileMapLiveSync25D.CollectLiveProps(
            propsRoot, LocalToGrid, ResolvePropSpec, _obstacles, sortScale, syncVisuals);

        if (wallsRoot != null)
        {
            TileMapLiveSync25D.CollectLiveWalls(
                wallsRoot, LocalToGrid, ResolveWallSpec, _wallSegments, sortScale, syncVisuals);
        }

        if (!syncedProps)
        {
            _obstacles.Add(new TileMapLiveSync25D.GridRect(1.65f, 3.15f, 2.55f, 4.45f));
            _obstacles.Add(new TileMapLiveSync25D.GridRect(11.0f, 12.6f, 5.55f, 6.85f));
        }
        _collisionBuilt = true;
    }

    private void EnsureCollisionTable()
    {
        if (_collisionBuilt) return;
        RefreshCollisionFromScene(true);
    }

    private static TileMapLiveSync25D.PropSpec ResolvePropSpec(string baseName)
    {
        if (baseName.StartsWith("ReceptionDesk"))
            return TileMapLiveSync25D.PropSpec.Solid(0.82f, 0.62f, 0.94f);
        if (baseName.StartsWith("DoctorDesk"))
            return TileMapLiveSync25D.PropSpec.Solid(0.95f, 0.72f, 0.96f);
        if (baseName.StartsWith("ExamTable"))
            return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.95f, 0.96f);
        if (baseName.StartsWith("Bed_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.75f, 1.05f, 0.98f);
        if (baseName.StartsWith("IvMonitor"))
            return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.90f);
        if (baseName.StartsWith("Screen_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.32f, 0.85f, 0.94f);
        if (baseName.StartsWith("PharmacyCab"))
            return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.56f, 0.94f);
        if (baseName.StartsWith("WaitingBench"))
            return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.44f, 0.96f);
        if (baseName.StartsWith("WaterDispenser"))
            return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.45f, 0.92f);
        if (baseName.StartsWith("WardSink"))
            return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.90f);
        if (baseName.StartsWith("Plant"))
            return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.88f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.94f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Div_Lab_")) return TileMapLiveSync25D.WallSpec.Interior(false, 0.95f, -5, true);
        if (baseName.StartsWith("Div_Vip_")) return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -5, true);
        if (baseName.StartsWith("CrossSign_")) return TileMapLiveSync25D.WallSpec.Ignore(true, 220);
        if (baseName.StartsWith("Wall_") || baseName.StartsWith("Door_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        EnsureCollisionTable();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < -0.1f || g.x > mapWidth - 0.85f || g.y < -0.05f || g.y > mapHeight - 0.75f)
            return false;
        for (int i = 0; i < _obstacles.Count; i++)
            if (_obstacles[i].Contains(g.x, g.y)) return false;
        return true;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        Vector2 tgt = currentLocal + deltaLocal;
        if (CanStep(currentLocal, tgt)) return tgt;
        Vector2 sx = new Vector2(currentLocal.x + deltaLocal.x, currentLocal.y);
        if (CanStep(currentLocal, sx)) return sx;
        Vector2 sy = new Vector2(currentLocal.x, currentLocal.y + deltaLocal.y);
        if (CanStep(currentLocal, sy)) return sy;
        return currentLocal;
    }

    private bool CanStep(Vector2 fromL, Vector2 toL)
    {
        if (!IsWalkableLocal(toL)) return false;
        Vector2 a = LocalToGrid(fromL);
        Vector2 b = LocalToGrid(toL);
        if (_wallSegments.Count > 0)
            return !TileMapLiveSync25D.AnyWallBlocks(_wallSegments, a, b);
        return true;
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, false);
    }

    private void PlaceWallDecor(string n, Transform p, Sprite s, float gx, float gy, Vector2 offset, float sc, int bias)
    {
        Vector2 basePos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, basePos + offset, sc, -Mathf.RoundToInt(basePos.y * sortScale) + bias, false);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool fx)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), fx);
    }

    private void CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx)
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
        sr.flipX = fx;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        RefreshCollisionFromScene(false);
        TileMapLiveSync25D.DrawCollisionGizmos(transform, GridToLocal, _obstacles, _wallSegments);
    }
#endif
}
