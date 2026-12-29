using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a spacious 22x14 flagship fitness center (Fantasia-style modular 2:1 tilemap):
/// wood reception lobby, boxing corner, free weights & mirrors, cardio treadmill row,
/// yoga stretching mats, and full locker & shower room.
/// </summary>
[DisallowMultipleComponent]
public class GymInteriorMap25D : MonoBehaviour, IWalkableMap25D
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
    [SerializeField] private Sprite floorWood0;
    [SerializeField] private Sprite floorWood1;
    [SerializeField] private Sprite floorGymDark;
    [SerializeField] private Sprite floorGymSlate;
    [SerializeField] private Sprite floorLocker;

    [Header("Walls")]
    [SerializeField] private Sprite wallPlainSE;
    [SerializeField] private Sprite wallPlainSW;
    [SerializeField] private Sprite wallWindowSE;
    [SerializeField] private Sprite wallBathSW;
    [SerializeField] private Sprite wallLowSE;
    [SerializeField] private Sprite gymWallMirrorSW;
    [SerializeField] private Sprite gymWallAcSW;
    [SerializeField] private Sprite gymWallAcSE;
    [SerializeField] private Sprite gymDoorGlassSE;
    [SerializeField] private Sprite gymLowWoodSW;

    [Header("Equipment & Props")]
    [SerializeField] private Sprite propDoormat;
    [SerializeField] private Sprite propPlant;
    [SerializeField] private Sprite propSinkMirror;
    [SerializeField] private Sprite propShower;
    [SerializeField] private Sprite propLockers;
    [SerializeField] private Sprite propPunchingBag;
    [SerializeField] private Sprite propDumbbellRack;
    [SerializeField] private Sprite propWeightBench;
    [SerializeField] private Sprite propSquatRack;
    [SerializeField] private Sprite propCableMachine;
    [SerializeField] private Sprite propTreadmill;
    [SerializeField] private Sprite propYogaRack;
    [SerializeField] private Sprite propMedballRack;
    [SerializeField] private Sprite propReceptionDesk;
    [SerializeField] private Sprite propLockerBench;
    [SerializeField] private Sprite propWaterDispenser;
    [SerializeField] private Sprite propPlateTree;
    [SerializeField] private Sprite propBodyScale;
    [SerializeField] private Sprite propWaitingBench;
    [SerializeField] private Sprite propYogaMatsFlat;
    [SerializeField] private Sprite propTowelBasket;

    private const string GeneratedContainerName = "GeneratedGym";

    private readonly List<TileMapLiveSync25D.GridRect> _obstacles = new List<TileMapLiveSync25D.GridRect>();
    private readonly List<TileMapLiveSync25D.WallSegment> _wallSegments = new List<TileMapLiveSync25D.WallSegment>();
    private bool _collisionBuilt;

    // Interaction & NPC anchors
    public Vector2 ExitDoorTriggerLocal => GridToLocal(0.15f, 10.5f);
    public Vector2 ExitDoorSpawnLocal => GridToLocal(1.20f, 10.7f);
    public Vector2 YayaNpcLocal => GridToLocal(3.2f, 10.65f);

    public Vector2[] ChunliPatrolLocal => new[]
    {
        GridToLocal(8.8f, 5.8f),
        GridToLocal(6.0f, 5.8f),
        GridToLocal(5.6f, 2.8f),
        GridToLocal(10.8f, 2.4f),
        GridToLocal(11.6f, 5.8f),
        GridToLocal(8.8f, 7.6f),
    };

    public Vector2[] CammyPatrolLocal => new[]
    {
        GridToLocal(12.6f, 7.2f),
        GridToLocal(6.8f, 7.6f),
        GridToLocal(6.8f, 11.4f),
        GridToLocal(14.6f, 11.4f),
        GridToLocal(15.0f, 7.2f),
        GridToLocal(17.8f, 7.2f),
        GridToLocal(17.8f, 4.6f),
        GridToLocal(15.2f, 7.2f),
    };

    private void Awake()
    {
        EnsureTidyGymWalls();
        EnableYayaPatrol();
        RefreshCollisionFromScene(true);
    }

    private static Sprite LoadFixedGymWall(string resourceName, Vector2 pivot)
    {
        Texture2D tex = Resources.Load<Texture2D>($"GymInterior/{resourceName}");
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, 100f, 0, SpriteMeshType.FullRect);
        s.name = resourceName;
        return s;
    }

    /// <summary>
    /// Snaps drifted mirror walls (Wall_Mirror_0 / Wall_Mirror_1) back onto the exact grid
    /// and replaces mismatched-pivot AC &amp; mirror panels with baseboard-matched seamless sprites.
    /// </summary>
    private void EnsureTidyGymWalls()
    {
        Transform walls = transform.Find(GeneratedContainerName + "/Walls");
        if (walls == null) return;

        Sprite fixedAcSE = LoadFixedGymWall("gym_wall_ac_se", new Vector2(0.541f, 0.1493f));
        Sprite fixedAcSW = LoadFixedGymWall("gym_wall_ac_sw", new Vector2(0.4535f, 0.1486f));
        Sprite fixedMirrorSW = LoadFixedGymWall("gym_wall_mirror_sw", new Vector2(0.4535f, 0.1486f));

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

        // Back-left wall (gx = -0.5)
        AlignWall("Wall_L_0", wallPlainSE, -0.5f, 0.5f, -24);
        AlignWall("Wall_L_1", wallPlainSE, -0.5f, 2.5f, -24);
        AlignWall("Wall_L_AC", fixedAcSE ?? gymWallAcSE, -0.5f, 4.5f, -24);
        AlignWall("Wall_L_Win", wallWindowSE, -0.5f, 6.5f, -24);
        AlignWall("Wall_L_4", wallPlainSE, -0.5f, 8.5f, -24);
        AlignWall("Door_Exit_GymStreet", gymDoorGlassSE, -0.5f, 10.5f, -24);
        AlignWall("Wall_L_6", wallPlainSE, -0.5f, 12.5f, -24);

        // Back-right wall (gy = -0.5) — snap drifted Mirror_0 & Mirror_1 straight!
        AlignWall("Wall_R_0", wallPlainSW, 0.5f, -0.5f, -24);
        AlignWall("Wall_R_1", wallPlainSW, 2.5f, -0.5f, -24);
        AlignWall("Wall_R_2", wallPlainSW, 4.5f, -0.5f, -24);
        AlignWall("Wall_Mirror_0", fixedMirrorSW ?? gymWallMirrorSW, 6.5f, -0.5f, -24);
        AlignWall("Wall_Mirror_1", fixedMirrorSW ?? gymWallMirrorSW, 8.5f, -0.5f, -24);
        AlignWall("Wall_R_AC", fixedAcSW ?? gymWallAcSW, 10.5f, -0.5f, -24);
        AlignWall("Wall_Mirror_2", fixedMirrorSW ?? gymWallMirrorSW, 12.5f, -0.5f, -24);
        AlignWall("Wall_R_7", wallPlainSW, 14.5f, -0.5f, -24);
        AlignWall("Wall_Locker_0", wallBathSW, 16.5f, -0.5f, -24);
        AlignWall("Wall_Locker_1", wallBathSW, 18.5f, -0.5f, -24);
        AlignWall("Wall_Locker_2", wallBathSW, 20.5f, -0.5f, -24);
    }

    /// <summary>
    /// Enables smooth walking patrol for blonde gym manager Yaya (GymManager_NPC)
    /// across the open reception lobby while preserving her ActionMode.GymServices menu.
    /// </summary>
    private void EnableYayaPatrol()
    {
        Transform yayaTf = transform.Find("GymManager_NPC");
        if (yayaTf == null) return;
        NeighborNPC25D npc = yayaTf.GetComponent<NeighborNPC25D>();
        if (npc == null) return;

        Texture2D tex = Resources.Load<Texture2D>("GymInterior/GymManagerSheet");
        if (tex == null) return;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        int cw = tex.width / 8;
        int ch = tex.height / 4;
        // True visual orientation: row 0 (top, y=567)=SW, row 1 (y=378)=SE, row 2 (y=189)=NE, row 3 (y=0)=NW
        Sprite[] SliceRow(int rectY, float padBottom, string dir)
        {
            Sprite[] arr = new Sprite[8];
            Vector2 piv = new Vector2(0.5f, padBottom / ch);
            for (int c = 0; c < 8; c++)
            {
                Sprite s = Sprite.Create(tex, new Rect(c * cw, rectY, cw, ch), piv, 120f, 0, SpriteMeshType.FullRect);
                s.name = $"YayaWalk_{dir}_{c}";
                arr[c] = s;
            }
            return arr;
        }

        Sprite[] walkSW = SliceRow(3 * ch, 3f, "SW");
        Sprite[] walkSE = SliceRow(2 * ch, 6f, "SE");
        Sprite[] walkNE = SliceRow(ch, 5f, "NE");
        Sprite[] walkNW = SliceRow(0, 5f, "NW");

        // Verified open loop on wood reception lobby (clear of Plant_Rec_1/2, WaterDispensers, ReceptionDesk, WaitingBench)
        Vector2[] loop =
        {
            GridToLocal(1.6f, 9.8f),
            GridToLocal(4.5f, 9.8f),
            GridToLocal(4.5f, 11.2f),
            GridToLocal(1.8f, 11.2f),
        };
        npc.EnablePatrol(loop, walkSE, walkSW, walkNE, walkNW, speed: 0.85f, fps: 8.5f, pauseMin: 1.2f, pauseMax: 2.6f);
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

    public void BuildGym()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorGymDark == null) return;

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
                if (gx <= 5 && gy >= 8) s = ((gx + gy) % 2 == 0 || floorWood1 == null) ? floorWood0 : floorWood1;
                else if (gx >= 16) s = floorLocker != null ? floorLocker : floorGymSlate;
                else s = ((gx + gy) % 2 == 0 || floorGymSlate == null) ? floorGymDark : floorGymSlate;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2, false);
            }
        }

        // Flat yoga mats & entrance mat
        CreateSprite("YogaMats_1", decor, propYogaMatsFlat, GridToLocal(9.0f, 11.5f), 0.95f, -15000, false);
        CreateSprite("YogaMats_2", decor, propYogaMatsFlat, GridToLocal(12.2f, 11.5f), 0.95f, -15000, true);
        CreateSprite("Mat_Entrance", decor, propDoormat, GridToLocal(0.35f, 10.5f), 0.95f, -14995, false);

        Sprite fixedAcSE = LoadFixedGymWall("gym_wall_ac_se", new Vector2(0.541f, 0.1493f)) ?? gymWallAcSE;
        Sprite fixedAcSW = LoadFixedGymWall("gym_wall_ac_sw", new Vector2(0.4535f, 0.1486f)) ?? gymWallAcSW;
        Sprite fixedMirrorSW = LoadFixedGymWall("gym_wall_mirror_sw", new Vector2(0.4535f, 0.1486f)) ?? gymWallMirrorSW;

        // Back-left wall (gx = -0.5)
        PlaceWall("Wall_L_0", walls, wallPlainSE, -0.5f, 0.5f, -24);
        PlaceWall("Wall_L_1", walls, wallPlainSE, -0.5f, 2.5f, -24);
        PlaceWall("Wall_L_AC", walls, fixedAcSE, -0.5f, 4.5f, -24);
        PlaceWall("Wall_L_Win", walls, wallWindowSE, -0.5f, 6.5f, -24);
        PlaceWall("Wall_L_4", walls, wallPlainSE, -0.5f, 8.5f, -24);
        PlaceWall("Door_Exit_GymStreet", walls, gymDoorGlassSE, -0.5f, 10.5f, -24);
        PlaceWall("Wall_L_6", walls, wallPlainSE, -0.5f, 12.5f, -24);

        // Back-right wall (gy = -0.5)
        PlaceWall("Wall_R_0", walls, wallPlainSW, 0.5f, -0.5f, -24);
        PlaceWall("Wall_R_1", walls, wallPlainSW, 2.5f, -0.5f, -24);
        PlaceWall("Wall_R_2", walls, wallPlainSW, 4.5f, -0.5f, -24);
        PlaceWall("Wall_Mirror_0", walls, fixedMirrorSW, 6.5f, -0.5f, -24);
        PlaceWall("Wall_Mirror_1", walls, fixedMirrorSW, 8.5f, -0.5f, -24);
        PlaceWall("Wall_R_AC", walls, fixedAcSW, 10.5f, -0.5f, -24);
        PlaceWall("Wall_Mirror_2", walls, fixedMirrorSW, 12.5f, -0.5f, -24);
        PlaceWall("Wall_R_7", walls, wallPlainSW, 14.5f, -0.5f, -24);
        PlaceWall("Wall_Locker_0", walls, wallBathSW, 16.5f, -0.5f, -24);
        PlaceWall("Wall_Locker_1", walls, wallBathSW, 18.5f, -0.5f, -24);
        PlaceWall("Wall_Locker_2", walls, wallBathSW, 20.5f, -0.5f, -24);

        // Reception wood divider (gy = 7.5, open entry gx = 3.5..6.0)
        PlaceWall("Div_Rec_0", walls, gymLowWoodSW, 0.5f, 7.5f, -5);
        PlaceWall("Div_Rec_1", walls, gymLowWoodSW, 2.5f, 7.5f, -5);

        // Locker divider (gx = 15.5, open doorway gy = 5.5..8.5)
        PlaceWall("Div_Lk_0", walls, wallLowSE, 15.5f, 0.5f, -5);
        PlaceWall("Div_Lk_1", walls, wallLowSE, 15.5f, 2.5f, -5);
        PlaceWall("Div_Lk_2", walls, wallLowSE, 15.5f, 4.5f, -5);
        PlaceWall("Div_Lk_3", walls, wallLowSE, 15.5f, 9.5f, -5);
        PlaceWall("Div_Lk_4", walls, wallLowSE, 15.5f, 11.5f, -5);
        PlaceWall("Div_Lk_5", walls, wallLowSE, 15.5f, 12.5f, -5);

        // Boxing & functional training corner
        PlaceProp("PunchingBag_1", props, propPunchingBag, 0.8f, 1.5f, 0.96f, false);
        PlaceProp("PunchingBag_2", props, propPunchingBag, 0.8f, 4.2f, 0.96f, false);
        PlaceProp("YogaRack", props, propYogaRack, 3.6f, 0.9f, 0.95f, false);
        PlaceProp("MedBallRack", props, propMedballRack, 4.7f, 1.0f, 0.92f, false);
        PlaceProp("PlateTree", props, propPlateTree, 4.2f, 5.2f, 0.95f, false);

        // Free weights & machines
        PlaceProp("DumbbellRack_1", props, propDumbbellRack, 7.2f, 0.85f, 0.96f, true);
        PlaceProp("DumbbellRack_2", props, propDumbbellRack, 9.8f, 0.85f, 0.96f, true);
        PlaceProp("SquatRack", props, propSquatRack, 13.0f, 1.25f, 0.98f, false);
        PlaceProp("WeightBench_1", props, propWeightBench, 7.5f, 3.8f, 0.96f, false);
        PlaceProp("WeightBench_2", props, propWeightBench, 10.3f, 3.8f, 0.96f, false);
        PlaceProp("CableMachine", props, propCableMachine, 13.5f, 4.4f, 0.98f, false);

        // Cardio row (4 treadmills!)
        PlaceProp("Treadmill_1", props, propTreadmill, 7.2f, 9.2f, 0.96f, false);
        PlaceProp("Treadmill_2", props, propTreadmill, 9.4f, 9.2f, 0.96f, false);
        PlaceProp("Treadmill_3", props, propTreadmill, 11.6f, 9.2f, 0.96f, false);
        PlaceProp("Treadmill_4", props, propTreadmill, 13.8f, 9.2f, 0.96f, false);

        // Reception lobby
        PlaceProp("ReceptionDesk", props, propReceptionDesk, 3.2f, 9.6f, 0.98f, false);
        PlaceProp("WaterDispenser", props, propWaterDispenser, 4.8f, 8.7f, 0.94f, false);
        PlaceProp("WaitingBench", props, propWaitingBench, 2.8f, 12.6f, 0.96f, false);
        PlaceProp("Plant_Rec_1", props, propPlant, 0.5f, 8.5f, 0.92f, false);
        PlaceProp("Plant_Rec_2", props, propPlant, 4.8f, 12.6f, 0.88f, false);

        // Locker & shower room
        PlaceProp("Lockers_1", props, propLockers, 17.5f, 0.95f, 0.98f, false);
        PlaceProp("Lockers_2", props, propLockers, 20.0f, 0.95f, 0.98f, false);
        PlaceProp("LockerBench_1", props, propLockerBench, 18.2f, 3.5f, 0.96f, false);
        PlaceProp("LockerBench_2", props, propLockerBench, 18.2f, 5.5f, 0.96f, false);
        PlaceProp("BodyScale", props, propBodyScale, 16.7f, 9.6f, 0.92f, false);
        PlaceProp("TowelBasket", props, propTowelBasket, 16.9f, 10.9f, 0.92f, false);
        PlaceProp("LockerSink", props, propSinkMirror, 19.3f, 12.0f, 0.90f, false);
        PlaceProp("Shower_1", props, propShower, 20.8f, 9.8f, 0.94f, false);
        PlaceProp("Shower_2", props, propShower, 20.8f, 12.2f, 0.94f, false);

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
        if (baseName.StartsWith("PunchingBag")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.52f, 0.96f);
        if (baseName.StartsWith("YogaRack")) return TileMapLiveSync25D.PropSpec.Solid(0.52f, 0.52f, 0.95f);
        if (baseName.StartsWith("MedBallRack")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.44f, 0.92f);
        if (baseName.StartsWith("PlateTree")) return TileMapLiveSync25D.PropSpec.Solid(0.50f, 0.50f, 0.95f);
        if (baseName.StartsWith("DumbbellRack")) return TileMapLiveSync25D.PropSpec.Solid(0.92f, 0.60f, 0.96f);
        if (baseName.StartsWith("SquatRack")) return TileMapLiveSync25D.PropSpec.Solid(0.78f, 0.68f, 0.98f);
        if (baseName.StartsWith("WeightBench")) return TileMapLiveSync25D.PropSpec.Solid(0.72f, 0.62f, 0.96f);
        if (baseName.StartsWith("CableMachine")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.68f, 0.98f);
        if (baseName.StartsWith("Treadmill")) return TileMapLiveSync25D.PropSpec.Solid(0.58f, 0.78f, 0.96f);
        if (baseName.StartsWith("ReceptionDesk")) return TileMapLiveSync25D.PropSpec.Solid(0.82f, 0.62f, 0.98f);
        if (baseName.StartsWith("WaterDispenser")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.45f, 0.94f);
        if (baseName.StartsWith("WaitingBench")) return TileMapLiveSync25D.PropSpec.Solid(0.68f, 0.44f, 0.96f);
        if (baseName.StartsWith("Plant")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.90f);
        if (baseName.StartsWith("Lockers")) return TileMapLiveSync25D.PropSpec.Solid(0.76f, 0.62f, 0.98f);
        if (baseName.StartsWith("LockerBench")) return TileMapLiveSync25D.PropSpec.Solid(0.64f, 0.42f, 0.96f);
        if (baseName.StartsWith("BodyScale")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.92f);
        if (baseName.StartsWith("TowelBasket")) return TileMapLiveSync25D.PropSpec.Solid(0.42f, 0.42f, 0.92f);
        if (baseName.StartsWith("LockerSink")) return TileMapLiveSync25D.PropSpec.Solid(0.44f, 0.44f, 0.90f);
        if (baseName.StartsWith("Shower")) return TileMapLiveSync25D.PropSpec.Solid(0.62f, 0.60f, 0.94f);
        return TileMapLiveSync25D.PropSpec.Solid(0.45f, 0.45f, 0.94f);
    }

    private static TileMapLiveSync25D.WallSpec ResolveWallSpec(string baseName)
    {
        if (baseName.StartsWith("Div_Rec_")) return TileMapLiveSync25D.WallSpec.Interior(false, 0.95f, -5, true);
        if (baseName.StartsWith("Div_Lk_")) return TileMapLiveSync25D.WallSpec.Interior(true, 0.95f, -5, true);
        if (baseName.StartsWith("Wall_") || baseName.StartsWith("Door_"))
            return TileMapLiveSync25D.WallSpec.Ignore(true, -24);
        return TileMapLiveSync25D.WallSpec.Ignore(false);
    }

    private void AddFallbackObstacles()
    {
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.25f, 1.35f, 0.95f, 2.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.25f, 1.35f, 3.65f, 4.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(3.05f, 4.15f, 0.35f, 1.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.30f, 5.15f, 0.55f, 1.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(3.65f, 4.75f, 4.65f, 5.75f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.25f, 8.15f, 0.20f, 1.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(8.85f, 10.75f, 0.20f, 1.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.2f, 13.8f, 0.55f, 1.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.75f, 8.25f, 3.15f, 4.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(9.55f, 11.05f, 3.15f, 4.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(12.8f, 14.2f, 3.70f, 5.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(6.60f, 7.80f, 8.45f, 10.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(8.80f, 10.00f, 8.45f, 10.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(11.00f, 12.20f, 8.45f, 10.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(13.20f, 14.40f, 8.45f, 10.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.35f, 4.05f, 8.95f, 10.25f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.40f, 5.20f, 8.30f, 9.10f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(2.10f, 3.50f, 12.15f, 13.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(0.05f, 0.95f, 8.05f, 8.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(4.35f, 5.25f, 12.15f, 13.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(16.65f, 18.40f, 0.20f, 1.55f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(19.15f, 20.90f, 0.20f, 1.55f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(17.50f, 18.90f, 3.05f, 3.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(17.50f, 18.90f, 5.05f, 5.95f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(16.25f, 17.15f, 9.15f, 10.05f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(16.45f, 17.35f, 10.45f, 11.35f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(18.85f, 19.75f, 11.55f, 12.50f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(20.15f, 21.45f, 9.15f, 10.45f));
        _obstacles.Add(new TileMapLiveSync25D.GridRect(20.15f, 21.45f, 11.55f, 12.85f));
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
        {
            return !TileMapLiveSync25D.AnyWallBlocks(_wallSegments, a, b);
        }
        // Fallback divider walls
        if ((a.y < 7.5f && b.y >= 7.5f) || (a.y >= 7.5f && b.y < 7.5f))
        {
            float cx = LerpC(a.x, b.x, a.y, b.y, 7.5f);
            if (cx < 3.55f) return false;
        }
        if ((a.x < 15.5f && b.x >= 15.5f) || (a.x >= 15.5f && b.x < 15.5f))
        {
            float cy = LerpC(a.y, b.y, a.x, b.x, 15.5f);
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
