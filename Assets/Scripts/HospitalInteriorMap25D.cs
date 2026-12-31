using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 22x14 modern 2:1 isometric Hospital interior:
/// bright reception & waiting lobby, doctor consultation room,
/// inpatient ward with beds, IV stands, heart monitors & privacy screens,
/// and pharmacy / handwash emergency wing.
/// </summary>
[DisallowMultipleComponent]
public class HospitalInteriorMap25D : MonoBehaviour, IWalkableMap25D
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
    [SerializeField] private Sprite doorGlassSE;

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

    private const string GeneratedContainerName = "GeneratedHospital";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    // Anchors (single source of truth)
    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.15f, 10.5f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(1.25f, 10.6f);
    public Vector2 Floor2ElevatorTriggerLocal => GridToLocal(6.5f, 0.25f);
    public Vector2 Floor2ElevatorSpawnLocal => GridToLocal(6.5f, 1.35f);
    public Vector2 NurseNpcLocal => GridToLocal(3.2f, 10.75f);
    public Vector2 DoctorNpcLocal => GridToLocal(3.3f, 2.75f);

    public void CopySpritesTo(HospitalFloor2Map25D target)
    {
        if (target == null) return;
        HallwayMap25D hw = FindAnyObjectByType<HallwayMap25D>(FindObjectsInactive.Include);
        Sprite elevSpr = hw != null ? hw.ElevatorSprite : null;
        target.SetSpritesFromFloor1(
            spriteMaterial,
            floorWhite, floorMint, floorLobby,
            wallPlainSE, wallPlainSW, wallWindowSE, wallBathSW,
            wallLowSE, wallLowSW, wallAcSW, wallAcSE, elevSpr,
            propDoormat, propPlant, propSinkMirror, propWaterDispenser,
            propReceptionDesk, propWaitingBench, propBed, propIvMonitor,
            propCurtainScreen, propPharmacyCabinet, propDoctorDesk, propExamTable, propCrossSign);
    }

    private void Awake()
    {
        EnsureTidyHospitalWalls();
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

    /// <summary>
    /// Replaces mismatched-pivot AC walls (missing wooden baseboard) with seamless
    /// baseboard-matched panels and snaps all Hospital walls squarely onto the grid.
    /// </summary>
    private void EnsureTidyHospitalWalls()
    {
        Transform walls = transform.Find(GeneratedContainerName + "/Walls");
        if (walls == null) return;

        Sprite fixedAcSE = LoadFixedWall("GymInterior/gym_wall_ac_se", new Vector2(0.541f, 0.1493f));
        Sprite fixedAcSW = LoadFixedWall("GymInterior/gym_wall_ac_sw", new Vector2(0.4535f, 0.1486f));

        void AlignWall(string name, Sprite spr, float gx, float gy, int bias)
        {
            Transform t = walls.Find(name);
            if (t == null)
            {
                if (spr != null) PlaceWall(name, walls, spr, gx, gy, bias);
                return;
            }
            Vector2 pos = GridToLocal(gx, gy);
            t.localPosition = new Vector3(pos.x, pos.y, 0f);
            t.localScale = Vector3.one;
            SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (spr != null) sr.sprite = spr;
                sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + bias;
            }
        }

        // Back-left NW wall (gx = -0.5)
        AlignWall("Wall_L_0", wallPlainSE, -0.5f, 0.5f, -24);
        AlignWall("Wall_L_1", wallPlainSE, -0.5f, 2.5f, -24);
        AlignWall("Wall_L_AC", fixedAcSE ?? wallPlainSE, -0.5f, 4.5f, -24);
        AlignWall("Wall_L_Win", wallWindowSE != null ? wallWindowSE : wallPlainSE, -0.5f, 6.5f, -24);
        AlignWall("Wall_L_4", wallPlainSE, -0.5f, 8.5f, -24);
        AlignWall("Door_Exit_GymStreet", doorGlassSE, -0.5f, 10.5f, -24);
        AlignWall("Wall_L_6", wallPlainSE, -0.5f, 12.5f, -24);

        // Back-right NE wall (gy = -0.5)
        AlignWall("Wall_R_0", wallPlainSW, 0.5f, -0.5f, -24);
        AlignWall("Wall_R_1", wallPlainSW, 2.5f, -0.5f, -24);
        AlignWall("Wall_R_2", wallPlainSW, 4.5f, -0.5f, -24);
        Transform oldR3 = walls.Find("Wall_R_3");
        if (oldR3 != null) oldR3.name = "Door_Elevator_Floor2";
        HallwayMap25D hw = FindAnyObjectByType<HallwayMap25D>(FindObjectsInactive.Include);
        Sprite elevSpr = hw != null && hw.ElevatorSprite != null ? hw.ElevatorSprite : wallPlainSW;
        AlignWall("Door_Elevator_Floor2", elevSpr, 6.5f, -0.5f, -24);
        AlignWall("Wall_R_4", wallPlainSW, 8.5f, -0.5f, -24);

        Transform decor = transform.Find(GeneratedContainerName + "/FloorDecor");
        if (decor != null && propDoormat != null && decor.Find("Mat_Elevator_F1") == null)
        {
            CreateSprite("Mat_Elevator_F1", decor, propDoormat, GridToLocal(6.5f, 0.35f), 0.95f, -14995, false);
        }
        AlignWall("Wall_R_AC", fixedAcSW ?? wallPlainSW, 10.5f, -0.5f, -24);
        AlignWall("Wall_R_6", wallPlainSW, 12.5f, -0.5f, -24);
        AlignWall("Wall_R_7", wallPlainSW, 14.5f, -0.5f, -24);
        AlignWall("Wall_Pharm_0", wallBathSW != null ? wallBathSW : wallPlainSW, 16.5f, -0.5f, -24);
        AlignWall("Wall_Pharm_1", wallBathSW != null ? wallBathSW : wallPlainSW, 18.5f, -0.5f, -24);
        AlignWall("Wall_Pharm_2", wallBathSW != null ? wallBathSW : wallPlainSW, 20.5f, -0.5f, -24);

        // Keep lobby cross sign cleanly centered above Wall_L_4 away from Div_Rec_0
        Transform csLobby = walls.Find("CrossSign_Lobby");
        if (csLobby != null)
        {
            Vector2 bp = GridToLocal(-0.45f, 8.5f);
            csLobby.localPosition = new Vector3(bp.x + 0.05f, bp.y + 1.22f, 0f);
        }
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

    public void BuildHospital()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorWhite == null) return;

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform decor = new GameObject("FloorDecor").transform; decor.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Sprite s;
                if (gx <= 6 && gy >= 8)
                    s = floorLobby != null ? floorLobby : floorWhite;
                else if (gx >= 17)
                    s = ((gx + gy) % 2 == 0 || floorMint == null) ? floorWhite : floorMint;
                else if (gx <= 6 && gy <= 6)
                    s = ((gx + gy) % 2 == 0 || floorMint == null) ? floorWhite : floorMint;
                else
                    s = ((gx + gy) % 2 == 0 || floorMint == null) ? floorWhite : floorMint;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.35f, 10.5f), 0.95f, -14995, false);
        CreateSprite("Mat_Elevator_F1", decor, propDoormat, GridToLocal(6.5f, 0.35f), 0.95f, -14995, false);

        Sprite fixedAcSE = LoadFixedWall("GymInterior/gym_wall_ac_se", new Vector2(0.541f, 0.1493f)) ?? (wallAcSE != null ? wallAcSE : wallPlainSE);
        Sprite fixedAcSW = LoadFixedWall("GymInterior/gym_wall_ac_sw", new Vector2(0.4535f, 0.1486f)) ?? (wallAcSW != null ? wallAcSW : wallPlainSW);

        // Back-left wall (gx = -0.5)
        PlaceWall("Wall_L_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_L_1", walls, wallPlainSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_L_AC", walls, fixedAcSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_L_Win", walls, wallWindowSE != null ? wallWindowSE : wallPlainSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_L_4", walls, wallPlainSE, -0.5f, 8.5f, -24);
        PlaceWall("Door_Exit_GymStreet", walls, doorGlassSE, -0.5f, 10.5f, -24);
        PlaceWall("Wall_L_6", walls, wallPlainSE, -0.5f, 12.5f, -24);

        // Back-right wall (gy = -0.5)
        HallwayMap25D hw = FindAnyObjectByType<HallwayMap25D>(FindObjectsInactive.Include);
        Sprite elevSpr = hw != null && hw.ElevatorSprite != null ? hw.ElevatorSprite : wallPlainSW;
        PlaceWall("Wall_R_0", walls, wallPlainSW, 0.5f, -0.5f, -24);
        PlaceWall("Wall_R_1", walls, wallPlainSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_R_2", walls, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Door_Elevator_Floor2", walls, elevSpr, 6.5f, -0.5f, -24);
        PlaceWall("Wall_R_4", walls, wallPlainSW, 8.5f, -0.5f, -24);
        PlaceWall("Wall_R_AC", walls, fixedAcSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_R_6", walls, wallPlainSW, 12.5f, -0.5f, -24);
        PlaceWall("Wall_R_7", walls, wallPlainSW, 14.5f, -0.5f, -24);
        PlaceWall("Wall_Pharm_0", walls, wallBathSW != null ? wallBathSW : wallPlainSW, 16.5f, -0.5f, -24);
        PlaceWall("Wall_Pharm_1", walls, wallBathSW != null ? wallBathSW : wallPlainSW, 18.5f, -0.5f, -24);
        PlaceWall("Wall_Pharm_2", walls, wallBathSW != null ? wallBathSW : wallPlainSW, 20.5f, -0.5f, -24);

        // Wall-mounted red cross signs (lifted neatly onto back walls)
        if (propCrossSign != null)
        {
            PlaceWallDecor("CrossSign_Lobby", walls, propCrossSign, -0.45f, 8.5f, new Vector2(0.05f, 1.22f), 0.72f, 220);
            PlaceWallDecor("CrossSign_Ward", walls, propCrossSign, 8.5f, -0.45f, new Vector2(0f, 1.12f), 0.72f, 220);
            PlaceWallDecor("CrossSign_Pharm", walls, propCrossSign, 18.5f, -0.45f, new Vector2(0f, 1.12f), 0.72f, 220);
        }

        // Low divider separating Doctor Office & Reception Lobby (gy = 7.5, wide door gx = 4.0..7.0)
        if (wallLowSW != null)
        {
            PlaceWall("Div_Rec_0", walls, wallLowSW, 0.5f, 7.5f, -5);
            PlaceWall("Div_Rec_1", walls, wallLowSW, 2.5f, 7.5f, -5);
        }

        // Low divider separating Inpatient Ward & Pharmacy wing (gx = 16.5, wide doorway gy = 5.5..8.5)
        if (wallLowSE != null)
        {
            PlaceWall("Div_Ph_0", walls, wallLowSE, 16.5f, 0.5f, -5);
            PlaceWall("Div_Ph_1", walls, wallLowSE, 16.5f, 2.5f, -5);
            PlaceWall("Div_Ph_2", walls, wallLowSE, 16.5f, 4.5f, -5);
            PlaceWall("Div_Ph_3", walls, wallLowSE, 16.5f, 9.5f, -5);
            PlaceWall("Div_Ph_4", walls, wallLowSE, 16.5f, 11.5f, -5);
            PlaceWall("Div_Ph_5", walls, wallLowSE, 16.5f, 12.5f, -5);
        }

        // === ZONE 1: RECEPTION & WAITING LOBBY (SW) ===
        PlaceProp("ReceptionDesk", props, propReceptionDesk, 3.2f, 9.6f, 0.98f, false);
        PlaceProp("WaterDispenser", props, propWaterDispenser, 5.2f, 8.7f, 0.94f, false);
        PlaceProp("WaitingBench_1", props, propWaitingBench, 2.8f, 12.6f, 0.96f, false);
        PlaceProp("WaitingBench_2", props, propWaitingBench, 6.2f, 12.6f, 0.96f, false);
        PlaceProp("Plant_Lobby_1", props, propPlant, 0.6f, 8.5f, 0.92f, false);
        PlaceProp("Plant_Lobby_2", props, propPlant, 5.1f, 12.6f, 0.88f, false);

        // === ZONE 2: DOCTOR CONSULTATION OFFICE (NW) ===
        PlaceProp("DoctorDesk", props, propDoctorDesk, 2.6f, 1.8f, 0.98f, false);
        PlaceProp("ExamTable", props, propExamTable, 1.6f, 5.0f, 0.96f, false);
        PlaceProp("PharmacyCab_Doc", props, propPharmacyCabinet, 5.2f, 1.0f, 0.96f, false);
        PlaceProp("Plant_Doc", props, propPlant, 0.6f, 1.0f, 0.88f, false);

        // === ZONE 3: INPATIENT WARD (Center & NE) ===
        // Back row (3 beds separated by privacy curtain screens + IV/monitor carts)
        PlaceProp("Bed_1", props, propBed, 8.5f, 2.0f, 0.98f, false);
        PlaceProp("IvMonitor_1", props, propIvMonitor, 9.8f, 1.5f, 0.90f, false);
        PlaceProp("Screen_1", props, propCurtainScreen, 10.6f, 2.3f, 0.94f, false);

        PlaceProp("Bed_2", props, propBed, 12.2f, 2.0f, 0.98f, false);
        PlaceProp("IvMonitor_2", props, propIvMonitor, 13.5f, 1.5f, 0.90f, false);
        PlaceProp("Screen_2", props, propCurtainScreen, 14.3f, 2.3f, 0.94f, false);

        // Front-ward observation beds (south-center, leaving generous walkway gy = 5..8)
        PlaceProp("Bed_3", props, propBed, 10.2f, 10.2f, 0.98f, false);
        PlaceProp("IvMonitor_3", props, propIvMonitor, 11.5f, 9.7f, 0.90f, false);
        PlaceProp("Screen_3", props, propCurtainScreen, 12.4f, 10.4f, 0.94f, false);

        PlaceProp("Bed_4", props, propBed, 14.0f, 10.2f, 0.98f, false);
        PlaceProp("IvMonitor_4", props, propIvMonitor, 15.2f, 9.7f, 0.90f, false);

        PlaceProp("Plant_Ward", props, propPlant, 7.6f, 7.4f, 0.88f, false);
        PlaceProp("WaitingBench_Ward", props, propWaitingBench, 12.0f, 6.4f, 0.94f, false);

        // === ZONE 4: PHARMACY & EMERGENCY SUPPLY WING (East) ===
        PlaceProp("PharmacyCab_1", props, propPharmacyCabinet, 18.2f, 1.1f, 0.98f, false);
        PlaceProp("PharmacyCab_2", props, propPharmacyCabinet, 20.4f, 1.1f, 0.98f, false);
        PlaceProp("PharmacyDesk", props, propReceptionDesk, 19.3f, 4.2f, 0.96f, false);
        PlaceProp("WaterDispenser_E", props, propWaterDispenser, 17.5f, 9.6f, 0.94f, false);
        PlaceProp("WardSink", props, propSinkMirror, 19.8f, 12.0f, 0.90f, false);
        PlaceProp("Plant_Pharm", props, propPlant, 20.6f, 9.5f, 0.90f, false);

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
            AddFallbackObstacles();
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
        if (baseName.StartsWith("ReceptionDesk") || baseName.StartsWith("PharmacyDesk"))
            return TileMapLiveSync25D.PropSpec.Solid(0.82f, 0.62f, 0.98f);
        if (baseName.StartsWith("DoctorDesk"))
            return TileMapLiveSync25D.PropSpec.Solid(0.95f, 0.72f, 0.98f);
        if (baseName.StartsWith("ExamTable"))
            return TileMapLiveSync25D.PropSpec.Solid(0.75f, 0.95f, 0.96f);
        if (baseName.StartsWith("Bed_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.75f, 1.05f, 0.98f);
        if (baseName.StartsWith("IvMonitor"))
            return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.90f);
        if (baseName.StartsWith("Screen_"))
            return TileMapLiveSync25D.PropSpec.Solid(0.32f, 0.85f, 0.94f);
        if (baseName.StartsWith("PharmacyCab"))
            return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.56f, 0.98f);
        if (baseName.StartsWith("WaitingBench"))
            return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.44f, 0.96f);
        if (baseName.StartsWith("WaterDispenser"))
            return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.45f, 0.94f);
        if (baseName.StartsWith("WardSink"))
            return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.90f);
        if (baseName.StartsWith("Plant"))
            return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.90f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.94f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Div_Rec_")) return TileMapLiveSync25D.WallSpec.Interior(false, 0.95f, -5, true);
        if (baseName.StartsWith("Div_Ph_")) return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -5, true);
        if (baseName.StartsWith("CrossSign_")) return TileMapLiveSync25D.WallSpec.Ignore(true, 220);
        if (baseName.StartsWith("Wall_") || baseName.StartsWith("Door_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.35f, 4.05f, 8.95f, 10.25f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(1.65f, 3.55f, 1.05f, 2.55f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(7.75f, 9.25f, 0.95f, 3.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(11.45f, 12.95f, 0.95f, 3.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(9.45f, 10.95f, 9.15f, 11.25f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(13.25f, 14.75f, 9.15f, 11.25f));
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

        if ((a.y < 7.5f && b.y >= 7.5f) || (a.y >= 7.5f && b.y < 7.5f))
        {
            float cx = LerpC(a.x, b.x, a.y, b.y, 7.5f);
            if (cx < 3.55f) return false;
        }
        if ((a.x < 16.5f && b.x >= 16.5f) || (a.x >= 16.5f && b.x < 16.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 16.5f);
            if (cy < 5.55f || cy > 8.45f) return false;
        }
        return true;
    }

    private static float LerpC(float u0, float u1, float v0, float v1, float line)
    {
        float d = v1 - v0;
        return Mathf.Abs(d) < 0.0001f ? 0.5f * (u0 + u1) : Mathf.Lerp(u0, u1, Mathf.Clamp01((line - v0) / d));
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
