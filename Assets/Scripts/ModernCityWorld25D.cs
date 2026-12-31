using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Connects all 5 outdoor Modern World street/park maps seamlessly along one continuous
/// isometric boulevard (West -> East) with a walkable Vietnamese urban alleyway ("ngõ nhỏ")
/// between every pair of neighboring districts:
///   Neighborhood (-36..-7) <-> [Alley 1: -6..-1] <-> Street (0..29)
///   <-> [Alley 2: 30..37] <-> GymStreet (38..67)
///   <-> [Alley 3: 68..75] <-> Park (76..109)
///   <-> [Alley 4: 110..117] <-> EastStreet (118..147)
///
/// All 5 zone roots remain top-level scene objects (preserving SampleScene.unity hierarchy,
/// Excel NPC catalogs, save files, and Archive previews) while being positioned edge-to-edge
/// in the shared 2.5D billboard plane, depth-sorted in one unified coordinate space, and
/// traversed on foot or by motorcycle/car with zero fade-to-black cuts.
/// </summary>
[DisallowMultipleComponent]
public class ModernCityWorld25D : MonoBehaviour, IWalkableMap25D
{
    public struct SegmentInfo
    {
        public ZoneTransitionManager25D.ActiveZone zone;
        public ModularCityMap25D map;
        public Transform root;
        public int originGx;
        public int originGy;
        public int width;
        public int height;
        public Vector2 planeOffset;
        public int sortOrderOffset;
    }

    private struct AlleyConnectorSpec
    {
        public int index;
        public int connStartGx;
        public int connWidth;       // Even width keeps road lane-dash & checkerboard parity 100% continuous
        public int alleyStartGx;    // 4-tile wide north-going alleyway sitting FLUSH between building side walls
        public int alleyWidth;
        public int alleyMinGy;      // Depth northward (-8)
        public bool openWestToPark;
        public bool openEastToPark;
        public int parkGrassStartGx;
        public int parkGrassWidth;
        public int foundationWestGx; // Under overhanging Facade_7 right edge (GY=-1) -> zero black void
        public int foundationEastGx; // Under overhanging Facade_0 left edge (GY=-1) -> zero black void
    }

    // 4 inter-district connectors, each with a 4x8 Vietnamese urban alleyway framed FLUSH between buildings!
    private static readonly AlleyConnectorSpec[] AlleyConnectors =
    {
        // Alley 1: Neighborhood (-34..-5, Facade_7 ends -5.5) <-> Alley (-5..-2) <-> Street (0..29, Facade_0 starts -1.5)
        new AlleyConnectorSpec
        {
            index = 1,
            connStartGx = -4, connWidth = 4,
            alleyStartGx = -5, alleyWidth = 4, alleyMinGy = -8,
            foundationWestGx = int.MinValue,
            foundationEastGx = -1
        },
        // Alley 2: Street (0..29, Facade_7 ends 30.5) <-> Alley (31..34) <-> GymStreet (36..65, Facade_0 starts 34.5)
        new AlleyConnectorSpec
        {
            index = 2,
            connStartGx = 30, connWidth = 6,
            alleyStartGx = 31, alleyWidth = 4, alleyMinGy = -8,
            foundationWestGx = 30,
            foundationEastGx = 35
        },
        // Alley 3: GymStreet (36..65, Facade_7 ends 66.5) <-> Alley (67..70) <-> Park (72..105)
        new AlleyConnectorSpec
        {
            index = 3,
            connStartGx = 66, connWidth = 6,
            alleyStartGx = 67, alleyWidth = 4, alleyMinGy = -8,
            openEastToPark = true,
            parkGrassStartGx = 71, parkGrassWidth = 1,
            foundationWestGx = 66,
            foundationEastGx = int.MinValue
        },
        // Alley 4: Park (72..105) <-> Alley (107..110) <-> EastStreet (112..141, Facade_0 starts 110.5)
        new AlleyConnectorSpec
        {
            index = 4,
            connStartGx = 106, connWidth = 6,
            alleyStartGx = 107, alleyWidth = 4, alleyMinGy = -8,
            openWestToPark = true,
            parkGrassStartGx = 106, parkGrassWidth = 1,
            foundationWestGx = int.MinValue,
            foundationEastGx = 111
        },
    };

    private const float SeamNbStreet = -3.0f;
    private const float SeamStreetGym = 32.5f;
    private const float SeamGymPark = 69.0f;
    private const float SeamParkEast = 108.5f;
    private const float ZoneSwitchHysteresis = 0.35f;

    private const float WorldMinGx = -34.10f;
    private const float WorldMaxGx = 141.15f;
    private const float NeighborhoodMaxGx = -5.50f;
    private const float ParkZoneMinGx = 70.65f;
    private const float ParkZoneMaxGx = 106.85f;
    private const float ParkBackWingMinGx = 71.85f;
    private const float ParkBackWingMaxGx = 105.15f;

    public static ModernCityWorld25D Instance { get; private set; }

    private ZoneTransitionManager25D _zoneManager;
    private PlayerMover25D _playerMover;
    private ModularCityMap25D _anchorStreetMap;
    private SegmentInfo[] _segments;
    private GameObject _connectorsRoot;
    private readonly List<TileMapLiveSync25D.GridRect> _connectorObstacles = new List<TileMapLiveSync25D.GridRect>(48);
    private Vector3 _anchorWorldPos;
    private Quaternion _lastAppliedRot = Quaternion.identity;
    private bool _hasAnchorWorldPos;
    private bool _configured;
    private bool _stitched;
    private bool _active;

    public bool IsStitched => _stitched;
    public bool IsConnectedCityActive => _active;
    public static GameObject ConnectorsRootObject => Instance != null ? Instance._connectorsRoot : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        if (_connectorsRoot != null)
        {
            Destroy(_connectorsRoot);
            _connectorsRoot = null;
        }
    }

    public static bool IsConnectedCityZone(ZoneTransitionManager25D.ActiveZone zone)
    {
        return zone == ZoneTransitionManager25D.ActiveZone.Neighborhood ||
               zone == ZoneTransitionManager25D.ActiveZone.Street ||
               zone == ZoneTransitionManager25D.ActiveZone.GymStreet ||
               zone == ZoneTransitionManager25D.ActiveZone.Park ||
               zone == ZoneTransitionManager25D.ActiveZone.EastStreet;
    }

    public static bool IsConnectedCityRoot(Transform t)
    {
        if (t == null || Instance == null || Instance._segments == null) return false;
        SegmentInfo[] segs = Instance._segments;
        for (int i = 0; i < segs.Length; i++)
        {
            if (segs[i].root == t) return true;
        }
        return false;
    }

    public static bool AreConnectedCityRoots(Transform a, Transform b)
    {
        if (a == null || b == null || Instance == null || !Instance._stitched) return false;
        return IsConnectedCityRoot(a) && IsConnectedCityRoot(b);
    }

    public static int GetSortOrderOffset(Transform parentOrRoot)
    {
        if (parentOrRoot == null || Instance == null || !Instance._configured || Instance._segments == null)
            return 0;

        SegmentInfo[] segs = Instance._segments;
        for (int i = 0; i < segs.Length; i++)
        {
            if (segs[i].root == parentOrRoot)
                return segs[i].sortOrderOffset;
        }

        // Check root transform in case caller passed a child container (e.g. GeneratedMap/Props).
        Transform top = parentOrRoot.root;
        if (top != parentOrRoot)
        {
            for (int i = 0; i < segs.Length; i++)
            {
                if (segs[i].root == top)
                    return segs[i].sortOrderOffset;
            }
        }
        // Defensive fallback if the root holds a stitched ModularCityMap25D directly.
        if (parentOrRoot.TryGetComponent(out ModularCityMap25D fallbackMap))
        {
            return fallbackMap.ConnectedSortOrderOffset;
        }
        return 0;
    }

    public static void GetConnectedRoots(List<Transform> results, bool includeConnectors = true)
    {
        if (results == null) return;
        results.Clear();
        if (Instance == null || Instance._segments == null) return;
        for (int i = 0; i < Instance._segments.Length; i++)
        {
            Transform r = Instance._segments[i].root;
            if (r != null && r.gameObject.activeInHierarchy)
                results.Add(r);
        }
        if (includeConnectors && Instance._connectorsRoot != null && Instance._connectorsRoot.activeInHierarchy)
        {
            results.Add(Instance._connectorsRoot.transform);
        }
    }

    /// <summary>
    /// Resolves player's 2D position inside myParent's local space.
    /// Returns false if player is on an unrelated (non-connected) map root.
    /// </summary>
    public static bool TryGetPlayerLocalInParent(Transform myParent, Transform playerTransform, out Vector2 playerLocalInMyParent)
    {
        playerLocalInMyParent = Vector2.zero;
        if (myParent == null || playerTransform == null) return false;

        Transform pParent = playerTransform.parent;
        if (pParent == myParent)
        {
            Vector3 lp = playerTransform.localPosition;
            playerLocalInMyParent = new Vector2(lp.x, lp.y);
            return true;
        }

        if (Instance != null && Instance._stitched &&
            Instance.TryGetSegmentByRoot(myParent, out SegmentInfo mySeg) &&
            Instance.TryGetSegmentByRoot(pParent, out SegmentInfo pSeg))
        {
            Vector3 lp = playerTransform.localPosition;
            playerLocalInMyParent = new Vector2(lp.x, lp.y) + pSeg.planeOffset - mySeg.planeOffset;
            return true;
        }

        return false;
    }

    public static bool IsWalkableLocal(ModularCityMap25D map, Vector2 localPos)
    {
        if (map == null) return true;
        if (Instance != null && Instance._stitched && Instance.TryGetSegmentByMap(map, out SegmentInfo seg))
        {
            return Instance.IsWalkableGlobalPlane(localPos + seg.planeOffset);
        }
        return map.IsWalkableLocal(localPos);
    }

    public bool Configure(
        ZoneTransitionManager25D zm,
        PlayerMover25D pm,
        ModularCityMap25D neighborhood,
        ModularCityMap25D street,
        ModularCityMap25D gymStreet,
        ModularCityMap25D park,
        ModularCityMap25D eastStreet)
    {
        _zoneManager = zm;
        _playerMover = pm;
        _anchorStreetMap = street;

        if (street == null)
        {
            _configured = false;
            return false;
        }

        if (!_hasAnchorWorldPos)
        {
            _anchorWorldPos = street.transform.position;
            _hasAnchorWorldPos = true;
        }

        List<SegmentInfo> list = new List<SegmentInfo>(5);
        AddSegment(list, ZoneTransitionManager25D.ActiveZone.Neighborhood, neighborhood, -34, -1, 30, 15);
        AddSegment(list, ZoneTransitionManager25D.ActiveZone.Street, street, 0, 0, 30, 14);
        AddSegment(list, ZoneTransitionManager25D.ActiveZone.GymStreet, gymStreet, 36, 0, 30, 14);
        AddSegment(list, ZoneTransitionManager25D.ActiveZone.Park, park, 72, -8, 34, 20);
        AddSegment(list, ZoneTransitionManager25D.ActiveZone.EastStreet, eastStreet, 112, 0, 30, 14);

        _segments = list.ToArray();
        _configured = _segments.Length >= 2;
        return _configured;
    }

    private void AddSegment(
        List<SegmentInfo> list,
        ZoneTransitionManager25D.ActiveZone zone,
        ModularCityMap25D map,
        int originGx,
        int originGy,
        int expectedWidth,
        int expectedHeight)
    {
        if (map == null || _anchorStreetMap == null) return;

        // Compute exact 2D billboard-plane offset so map.GridToLocal(gx, gy) + planeOffset
        // equals Street.GridToLocal(gx + originGx, gy + originGy) for every tile.
        Vector2 streetPos = _anchorStreetMap.GridToLocal(originGx, originGy);
        Vector2 localZero = map.GridToLocal(0f, 0f);
        Vector2 planeOffset = streetPos - localZero;
        int sortOrderOffset = -Mathf.RoundToInt(planeOffset.y * map.SortScale);

        list.Add(new SegmentInfo
        {
            zone = zone,
            map = map,
            root = map.transform,
            originGx = originGx,
            originGy = originGy,
            width = expectedWidth,
            height = expectedHeight,
            planeOffset = planeOffset,
            sortOrderOffset = sortOrderOffset
        });
    }

    public void ActivateConnectedCity()
    {
        if (!_configured || _segments == null) return;

        // 1. Pre-tag every ModularCityMap25D BEFORE activating roots so ModularCityMap25D.Awake()
        //    and CarRide25D.Awake() immediately see the unified global sort-order offsets.
        for (int i = 0; i < _segments.Length; i++)
        {
            SegmentInfo seg = _segments[i];
            if (seg.map != null)
            {
                seg.map.PrepareConnectedMetadata(seg.originGx, seg.originGy, seg.sortOrderOffset);
            }
        }

        // 2. Position all 5 roots edge-to-edge in the shared 2.5D billboard plane.
        ApplyWorldTransforms(force: true);

        // 3. Activate all 5 outdoor roots together.
        for (int i = 0; i < _segments.Length; i++)
        {
            Transform root = _segments[i].root;
            if (root != null && !root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }
        }

        // 4. One-time visual & collision stitching (Park road alignment, seam cleanup, 4 alleyways).
        if (!_stitched)
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                SegmentInfo seg = _segments[i];
                if (seg.map != null)
                {
                    seg.map.UpgradeForConnectedCity(seg.originGx, seg.originGy, seg.sortOrderOffset);
                }
            }
            BuildConnectorsIfNeeded();
            _stitched = true;
        }

        ApplyWorldTransforms(force: true);
        if (_connectorsRoot != null && !_connectorsRoot.activeSelf)
        {
            _connectorsRoot.SetActive(true);
        }

        // Ensure dynamic NPCs/vehicles and static props on all 5 roots reflect the unified sorting orders.
        for (int i = 0; i < _segments.Length; i++)
        {
            if (_segments[i].map != null)
            {
                _segments[i].map.RefreshCollisionFromScene(true);
            }
            RefreshDynamicEntitySorts(_segments[i].root);
        }

        _active = true;
    }

    public void DeactivateConnectedCity()
    {
        _active = false;
        if (_segments != null)
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                Transform root = _segments[i].root;
                if (root != null && root.gameObject.activeSelf)
                {
                    root.gameObject.SetActive(false);
                }
            }
        }
        if (_connectorsRoot != null && _connectorsRoot.activeSelf)
        {
            _connectorsRoot.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (!_active || !_configured) return;

        // If ArchiveMapViewer25D is currently isolating a single map, leave its visibility untouched.
        ArchiveMapViewer25D viewer = FindAnyObjectByType<ArchiveMapViewer25D>(FindObjectsInactive.Include);
        if (viewer != null && viewer.IsOpen) return;

        ApplyWorldTransforms(force: false);
    }

    private void ApplyWorldTransforms(bool force)
    {
        if (_segments == null || _anchorStreetMap == null) return;

        Camera cam = Camera.main;
        Quaternion rot = cam != null ? cam.transform.rotation : _anchorStreetMap.transform.rotation;
        if (!force && Quaternion.Angle(rot, _lastAppliedRot) <= 0.01f)
            return;

        _lastAppliedRot = rot;
        for (int i = 0; i < _segments.Length; i++)
        {
            SegmentInfo seg = _segments[i];
            if (seg.root == null) continue;
            seg.root.rotation = rot;
            seg.root.position = _anchorWorldPos + rot * new Vector3(seg.planeOffset.x, seg.planeOffset.y, 0f);
        }

        if (_connectorsRoot != null)
        {
            _connectorsRoot.transform.rotation = rot;
            _connectorsRoot.transform.position = _anchorWorldPos;
        }
    }

    // ==================== INTER-DISTRICT ALLEYWAYS & CONNECTORS ====================

    private void BuildConnectorsIfNeeded()
    {
        if (_connectorsRoot != null || _anchorStreetMap == null) return;

        _connectorObstacles.Clear();
        _connectorsRoot = new GameObject("ModernCityConnectorsRoot");
        _connectorsRoot.transform.position = _anchorWorldPos;
        _connectorsRoot.transform.rotation = _lastAppliedRot;
        _connectorsRoot.AddComponent<Billboard25D>();

        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(_connectorsRoot.transform, false);
        Transform walls = new GameObject("Walls").transform;
        walls.SetParent(_connectorsRoot.transform, false);
        Transform props = new GameObject("Props").transform;
        props.SetParent(_connectorsRoot.transform, false);

        Material mat = _anchorStreetMap.ResolveSharedSpriteMaterial();
        float sortScale = _anchorStreetMap.SortScale;

        for (int c = 0; c < AlleyConnectors.Length; c++)
        {
            BuildAlleyConnector(AlleyConnectors[c], terrain, walls, props, mat, sortScale);
        }
    }

    private void BuildAlleyConnector(
        AlleyConnectorSpec spec,
        Transform terrain,
        Transform walls,
        Transform props,
        Material mat,
        float sortScale)
    {
        ModularCityMap25D st = _anchorStreetMap;
        int ax0 = spec.alleyStartGx;
        int ax1 = spec.alleyStartGx + spec.alleyWidth - 1;
        int pg0 = spec.parkGrassStartGx;
        int pg1 = spec.parkGrassStartGx + spec.parkGrassWidth - 1;

        // 1. Main avenue connector strip (GY = 0..13): sidewalk + paved alley mouth + tactile curb + 8-row asphalt
        for (int gx = spec.connStartGx; gx < spec.connStartGx + spec.connWidth; gx++)
        {
            bool inAlleyBand = gx >= ax0 && gx <= ax1;
            bool inParkGrassBand = spec.parkGrassWidth > 0 && gx >= pg0 && gx <= pg1;

            for (int gy = 0; gy < 14; gy++)
            {
                Sprite s;
                if (inAlleyBand && gy == 0)
                {
                    s = st.FloorAlleyConcrete;
                }
                else if (inAlleyBand && gy >= 1 && gy <= 4)
                {
                    s = st.FloorParkPathSprite;
                }
                else if (inParkGrassBand && gy <= 3)
                {
                    s = st.FloorGrassSprite(gx, gy);
                }
                else if (inParkGrassBand && (gy == 4 || gy == 5))
                {
                    s = st.FloorParkPathSprite;
                }
                else
                {
                    s = st.PickConnectedConnectorFloor(gx, gy);
                }
                PlaceTile($"Conn_{spec.index}_{gx}_{gy}", terrain, s, gx, gy, mat);
            }
        }

        // 2. North-going concrete alleyway tiles (GY = alleyMinGy .. -1; skip GX=-5 GY=-1 because Neighborhood T_29_0 already covers it)
        for (int gx = ax0; gx <= ax1; gx++)
        {
            for (int gy = spec.alleyMinGy; gy <= -1; gy++)
            {
                if (spec.index == 1 && gx == -5 && gy == -1) continue;
                PlaceTile($"Alley_{spec.index}_{gx}_{gy}", terrain, st.FloorAlleyConcrete, gx, gy, mat);
            }
        }

        // 3. Seamless north park grass tiles bordering Alley 3 & Alley 4 (+ end hedge cap at north edge)
        if (spec.parkGrassWidth > 0)
        {
            for (int gx = pg0; gx <= pg1; gx++)
            {
                for (int gy = spec.alleyMinGy; gy <= -1; gy++)
                {
                    PlaceTile($"AlleyGrass_{spec.index}_{gx}_{gy}", terrain, st.FloorGrassSprite(gx, gy), gx, gy, mat);
                }
                PlaceAlleyProp($"AlleyGrassCap_{spec.index}_{gx}", props, st.AlleyPropBush, gx, spec.alleyMinGy - 0.35f, 0.72f, false, true, 0.42f, 0.36f, mat, sortScale);
            }
        }

        // 4. Sidewalk foundation tiles at GY=-1 under overhanging Facade_7 / Facade_0 edges -> ZERO black gaps!
        if (spec.foundationWestGx != int.MinValue)
        {
            PlaceTile($"AlleyFoundW_{spec.index}", terrain, st.FloorSidewalkSprite, spec.foundationWestGx, -1, mat);
        }
        if (spec.foundationEastGx != int.MinValue)
        {
            PlaceTile($"AlleyFoundE_{spec.index}", terrain, st.FloorSidewalkSprite, spec.foundationEastGx, -1, mat);
        }

        // 5. Alleyway walls & garden trellis borders
        // Back north wall (2 flush segments of 2-tile wallLowSW covering ax0..ax1)
        PlaceAlleyWall($"AlleyWallN1_{spec.index}", walls, st.AlleyWallLowSW, ax0 + 0.5f, spec.alleyMinGy - 0.5f, -16, mat, sortScale);
        PlaceAlleyWall($"AlleyWallN2_{spec.index}", walls, st.AlleyWallLowSW, ax0 + 2.5f, spec.alleyMinGy - 0.5f, -16, mat, sortScale);

        // West side border: continuous low walls from north corner (-8.5) flush to the back of the adjacent building (-2.25)
        if (spec.openWestToPark)
        {
            PlaceAlleyProp($"AlleyTrellisW1_{spec.index}", props, st.AlleyPropTrellisHedge, ax0 - 0.80f, -7.10f, 0.80f, true, true, 0.42f, 0.85f, mat, sortScale);
            PlaceAlleyProp($"AlleyTrellisW2_{spec.index}", props, st.AlleyPropTrellisHedge, ax0 - 0.80f, -1.10f, 0.80f, true, true, 0.42f, 0.85f, mat, sortScale);
        }
        else
        {
            PlaceAlleyWall($"AlleyWallW1_{spec.index}", walls, st.AlleyWallLowSE, ax0 - 0.5f, -7.50f, -16, mat, sortScale);
            PlaceAlleyWall($"AlleyWallW2_{spec.index}", walls, st.AlleyWallLowSE, ax0 - 0.5f, -5.40f, -16, mat, sortScale);
            PlaceAlleyWall($"AlleyWallW3_{spec.index}", walls, st.AlleyWallLowSE, ax0 - 0.5f, -3.25f, -16, mat, sortScale);
        }

        // East side border: continuous low walls from north corner (-8.5) flush behind the adjacent building (-2.25)
        if (spec.openEastToPark)
        {
            PlaceAlleyProp($"AlleyTrellisE1_{spec.index}", props, st.AlleyPropTrellisHedge, ax1 + 1.00f, -7.10f, 0.80f, true, true, 0.42f, 0.85f, mat, sortScale);
            PlaceAlleyProp($"AlleyTrellisE2_{spec.index}", props, st.AlleyPropTrellisHedge, ax1 + 1.00f, -1.10f, 0.80f, true, true, 0.42f, 0.85f, mat, sortScale);
        }
        else
        {
            PlaceAlleyWall($"AlleyWallE1_{spec.index}", walls, st.AlleyWallLowSE, ax1 + 0.5f, -7.50f, 8, mat, sortScale);
            PlaceAlleyWall($"AlleyWallE2_{spec.index}", walls, st.AlleyWallLowSE, ax1 + 0.5f, -5.40f, 8, mat, sortScale);
            PlaceAlleyWall($"AlleyWallE3_{spec.index}", walls, st.AlleyWallLowSE, ax1 + 0.5f, -3.25f, 8, mat, sortScale);
        }

        // 6. Signature streetlamps (auto-illuminated by DayNightSystem25D)
        PlaceAlleyProp($"AlleyLamp_Mouth_{spec.index}", props, st.AlleyPropLamp, ax0 + 0.15f, -0.85f, 0.78f, false, false, 0f, 0f, mat, sortScale);
        PlaceAlleyProp($"AlleyLamp_Deep_{spec.index}", props, st.AlleyPropLamp, ax0 + 0.15f, -5.50f, 0.78f, false, false, 0f, 0f, mat, sortScale);

        // 7. Distinct cozy Vietnamese alleyway decor per alley (center 2+ tiles stay 100% open!)
        switch (spec.index)
        {
            case 1: // Ngõ Khu Phố (Neighborhood <-> Street)
                PlaceAlleyProp("Alley1_Bougainvillea", props, st.AlleyPropBougainvillea, ax0 + 0.25f, -7.45f, 0.78f, false, true, 0.36f, 0.36f, mat, sortScale);
                PlaceAlleyProp("Alley1_CitrusPot",     props, st.AlleyPropCitrusPot,     ax1 - 0.15f, -7.45f, 0.72f, false, true, 0.32f, 0.32f, mat, sortScale);
                PlaceAlleyProp("Alley1_TeaTable",      props, st.AlleyPropTeaTable,      ax0 + 0.40f, -6.00f, 0.62f, false, true, 0.45f, 0.38f, mat, sortScale);
                PlaceAlleyProp("Alley1_Scooter",       props, st.AlleyPropScooter,       ax0 + 0.35f, -3.20f, 0.54f, false, true, 0.36f, 0.34f, mat, sortScale);
                PlaceAlleyProp("Alley1_PotCluster",    props, st.AlleyPropPotCluster,    ax1 - 0.15f, -5.00f, 0.64f, false, false, 0f, 0f, mat, sortScale);
                PlaceAlleyProp("Alley1_Trash",         props, st.AlleyPropTrash,         ax1 - 0.15f, -2.00f, 0.48f, false, false, 0f, 0f, mat, sortScale);
                break;

            case 2: // Ngõ Tiện Ích (Street <-> GymStreet)
                PlaceAlleyProp("Alley2_Vending",       props, st.AlleyPropVending,       ax0 + 0.30f, -2.50f, 0.62f, false, true, 0.36f, 0.36f, mat, sortScale);
                PlaceAlleyProp("AlleyCafeSet_2",       props, st.AlleyPropCafeSet,       ax0 + 0.40f, -4.60f, 0.60f, false, true, 0.42f, 0.36f, mat, sortScale);
                PlaceAlleyProp("Alley2_AcUnit",        props, st.AlleyPropAcUnit,        ax0 + 0.25f, -6.40f, 0.54f, false, true, 0.34f, 0.34f, mat, sortScale);
                PlaceAlleyProp("Alley2_Bougainvillea", props, st.AlleyPropBougainvillea, ax0 + 0.30f, -7.45f, 0.78f, false, true, 0.36f, 0.36f, mat, sortScale);
                PlaceAlleyProp("Alley2_PotCluster",    props, st.AlleyPropPotCluster,    ax1 - 0.15f, -7.40f, 0.66f, false, false, 0f, 0f, mat, sortScale);
                PlaceAlleyProp("Alley2_Trash",         props, st.AlleyPropTrash,         ax1 - 0.15f, -2.30f, 0.48f, false, false, 0f, 0f, mat, sortScale);
                break;

            case 3: // Ngõ Công Viên Tây (GymStreet <-> Park)
                PlaceAlleyProp("Alley3_Bench",         props, st.AlleyPropBench,         ax0 + 0.40f, -3.30f, 0.62f, false, true, 0.44f, 0.32f, mat, sortScale);
                PlaceAlleyProp("Alley3_Bougainvillea", props, st.AlleyPropBougainvillea, ax0 + 0.30f, -7.45f, 0.78f, false, true, 0.36f, 0.36f, mat, sortScale);
                PlaceAlleyProp("Alley3_FlowerBed",     props, st.AlleyPropFlowerBed,     ax1 + 0.30f, -7.55f, 0.58f, false, true, 0.40f, 0.28f, mat, sortScale);
                break;

            case 4: // Ngõ Công Viên Đông (Park <-> EastStreet)
                PlaceAlleyProp("Alley4_Scooter",       props, st.AlleyPropScooter,       ax0 + 0.40f, -3.20f, 0.54f, false, true, 0.36f, 0.34f, mat, sortScale);
                PlaceAlleyProp("Alley4_Bougainvillea", props, st.AlleyPropBougainvillea, ax0 + 0.30f, -7.45f, 0.78f, false, true, 0.36f, 0.36f, mat, sortScale);
                PlaceAlleyProp("Alley4_PotCluster",    props, st.AlleyPropPotCluster,    ax1 - 0.15f, -7.40f, 0.66f, false, false, 0f, 0f, mat, sortScale);
                PlaceAlleyProp("Alley4_Trash",         props, st.AlleyPropTrash,         ax1 - 0.15f, -2.20f, 0.48f, false, false, 0f, 0f, mat, sortScale);
                break;
        }
    }

    private void PlaceTile(string objName, Transform parent, Sprite sprite, int gx, int gy, Material mat)
    {
        if (sprite == null) return;
        Vector2 pos = _anchorStreetMap.GridToLocal(gx, gy);
        GameObject tile = new GameObject(objName);
        tile.transform.SetParent(parent, false);
        tile.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -20000 + (gx + gy) * 2;
    }

    private void PlaceAlleyWall(string objName, Transform parent, Sprite sprite, float gx, float gy, int sortBias, Material mat, float sortScale)
    {
        if (sprite == null) return;
        Vector2 pos = _anchorStreetMap.GridToLocal(gx, gy);
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale) + sortBias;
    }

    private void PlaceAlleyProp(
        string objName,
        Transform parent,
        Sprite sprite,
        float gx,
        float gy,
        float scale,
        bool flipX,
        bool solid,
        float halfX,
        float halfY,
        Material mat,
        float sortScale)
    {
        if (sprite == null) return;
        Vector2 pos = _anchorStreetMap.GridToLocal(gx, gy);
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = flipX;
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = -Mathf.RoundToInt(pos.y * sortScale);

        if (solid && halfX > 0.01f && halfY > 0.01f)
        {
            _connectorObstacles.Add(new TileMapLiveSync25D.GridRect(gx - halfX, gx + halfX, gy - halfY, gy + halfY));
        }
    }

    private static void RefreshDynamicEntitySorts(Transform root)
    {
        if (root == null) return;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform ch = root.GetChild(i);
            if (ch == null || ch.name == "GeneratedMap") continue;

            if (ch.TryGetComponent(out NeighborNPC25D n)) n.UpdateDepthSort();
            else if (ch.TryGetComponent(out GymPatrolNPC25D gp)) gp.UpdateDepthSort();
            else if (ch.TryGetComponent(out FollowNPC25D f)) f.UpdateDepthSort();
            else if (ch.TryGetComponent(out CarRide25D car)) car.RefreshDepthSort();
            else if (ch.TryGetComponent(out MotorcycleRide25D bike)) bike.RefreshDepthSort();
        }
    }

    public bool TryGetSegmentByZone(ZoneTransitionManager25D.ActiveZone zone, out SegmentInfo info)
    {
        info = default;
        if (_segments == null) return false;
        for (int i = 0; i < _segments.Length; i++)
        {
            if (_segments[i].zone == zone)
            {
                info = _segments[i];
                return true;
            }
        }
        return false;
    }

    public bool TryGetSegmentByRoot(Transform root, out SegmentInfo info)
    {
        info = default;
        if (root == null || _segments == null) return false;
        for (int i = 0; i < _segments.Length; i++)
        {
            if (_segments[i].root == root)
            {
                info = _segments[i];
                return true;
            }
        }
        return false;
    }

    public bool TryGetSegmentByMap(ModularCityMap25D map, out SegmentInfo info)
    {
        info = default;
        if (map == null || _segments == null) return false;
        for (int i = 0; i < _segments.Length; i++)
        {
            if (_segments[i].map == map)
            {
                info = _segments[i];
                return true;
            }
        }
        return false;
    }

    public bool TryConvertLocalBetweenZones(
        ZoneTransitionManager25D.ActiveZone fromZone,
        Vector2 fromLocal,
        ZoneTransitionManager25D.ActiveZone toZone,
        out Vector2 toLocal)
    {
        toLocal = fromLocal;
        if (!TryGetSegmentByZone(fromZone, out SegmentInfo fromSeg) ||
            !TryGetSegmentByZone(toZone, out SegmentInfo toSeg))
            return false;

        toLocal = fromLocal + fromSeg.planeOffset - toSeg.planeOffset;
        return true;
    }

    public ModularCityMap25D GetMapForZone(ZoneTransitionManager25D.ActiveZone zone)
    {
        return TryGetSegmentByZone(zone, out SegmentInfo seg) ? seg.map : null;
    }

    /// <summary>
    /// Checks player's global grid X coordinate and silently transitions ZoneTransitionManager25D
    /// when walking or driving across a district seam.
    /// </summary>
    public void UpdatePlayerZoneTracking()
    {
        if (!_active || !_stitched || _zoneManager == null || _playerMover == null || _anchorStreetMap == null)
            return;
        if (!IsConnectedCityZone(_zoneManager.CurrentZone))
            return;

        Transform pParent = _playerMover.transform.parent;
        if (!TryGetSegmentByRoot(pParent, out SegmentInfo curSeg))
        {
            if (!TryGetSegmentByZone(_zoneManager.CurrentZone, out curSeg))
                return;
        }

        Vector3 lp = _playerMover.transform.localPosition;
        Vector2 globalPlane = new Vector2(lp.x, lp.y) + curSeg.planeOffset;
        Vector2 globalGrid = _anchorStreetMap.LocalToGrid(globalPlane);

        ZoneTransitionManager25D.ActiveZone desired = ResolveZoneWithHysteresis(_zoneManager.CurrentZone, globalGrid.x);
        if (desired != _zoneManager.CurrentZone && TryGetSegmentByZone(desired, out _))
        {
            _zoneManager.SwitchConnectedCityZoneSilently(desired);
        }
    }

    private static ZoneTransitionManager25D.ActiveZone ResolveZoneWithHysteresis(
        ZoneTransitionManager25D.ActiveZone current,
        float gx)
    {
        switch (current)
        {
            case ZoneTransitionManager25D.ActiveZone.Neighborhood:
                if (gx >= SeamNbStreet + ZoneSwitchHysteresis) return ResolveZoneExact(gx);
                return current;

            case ZoneTransitionManager25D.ActiveZone.Street:
                if (gx < SeamNbStreet - ZoneSwitchHysteresis || gx >= SeamStreetGym + ZoneSwitchHysteresis)
                    return ResolveZoneExact(gx);
                return current;

            case ZoneTransitionManager25D.ActiveZone.GymStreet:
                if (gx < SeamStreetGym - ZoneSwitchHysteresis || gx >= SeamGymPark + ZoneSwitchHysteresis)
                    return ResolveZoneExact(gx);
                return current;

            case ZoneTransitionManager25D.ActiveZone.Park:
                if (gx < SeamGymPark - ZoneSwitchHysteresis || gx >= SeamParkEast + ZoneSwitchHysteresis)
                    return ResolveZoneExact(gx);
                return current;

            case ZoneTransitionManager25D.ActiveZone.EastStreet:
                if (gx < SeamParkEast - ZoneSwitchHysteresis) return ResolveZoneExact(gx);
                return current;

            default:
                return ResolveZoneExact(gx);
        }
    }

    private static ZoneTransitionManager25D.ActiveZone ResolveZoneExact(float gx)
    {
        if (gx < SeamNbStreet) return ZoneTransitionManager25D.ActiveZone.Neighborhood;
        if (gx < SeamStreetGym) return ZoneTransitionManager25D.ActiveZone.Street;
        if (gx < SeamGymPark) return ZoneTransitionManager25D.ActiveZone.GymStreet;
        if (gx < SeamParkEast) return ZoneTransitionManager25D.ActiveZone.Park;
        return ZoneTransitionManager25D.ActiveZone.EastStreet;
    }

    // ==================== UNIFIED IWalkableMap25D ====================

    public Vector2 ClampCarMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        if (!_stitched || _anchorStreetMap == null || _segments == null || CarRide25D.Instance == null)
            return ClampMove(currentLocal, deltaLocal);

        Transform pParent = _playerMover != null ? _playerMover.transform.parent : null;
        if (!TryGetSegmentByRoot(pParent, out SegmentInfo curSeg))
        {
            if (_zoneManager == null || !TryGetSegmentByZone(_zoneManager.CurrentZone, out curSeg))
                return currentLocal + deltaLocal;
        }

        Vector2 curGlobal = currentLocal + curSeg.planeOffset;
        Vector2 tgtGlobal = curGlobal + deltaLocal;

        CarRide25D.Instance.GetFootprintOffsets(out float ox, out float hx, out float oy, out float hy);
        Vector2 curG = _anchorStreetMap.LocalToGrid(curGlobal);
        float curArea = ComputeObstacleOverlapGlobalGrid(curG.x + ox - hx, curG.x + ox + hx, curG.y + oy - hy, curG.y + oy + hy);

        if (IsCarFootprintWalkableGlobalPlane(tgtGlobal, ox, hx, oy, hy, curArea))
            return tgtGlobal - curSeg.planeOffset;

        Vector2 sxGlobalCar = new Vector2(curGlobal.x + deltaLocal.x, curGlobal.y);
        if (IsCarFootprintWalkableGlobalPlane(sxGlobalCar, ox, hx, oy, hy, curArea))
            return sxGlobalCar - curSeg.planeOffset;

        Vector2 syGlobalCar = new Vector2(curGlobal.x, curGlobal.y + deltaLocal.y);
        if (IsCarFootprintWalkableGlobalPlane(syGlobalCar, ox, hx, oy, hy, curArea))
            return syGlobalCar - curSeg.planeOffset;

        return currentLocal;
    }

    public Vector2 ClampMove(Vector2 currentLocal, Vector2 deltaLocal)
    {
        if (!_stitched || _anchorStreetMap == null || _segments == null)
            return currentLocal + deltaLocal;

        Transform pParent = _playerMover != null ? _playerMover.transform.parent : null;
        if (!TryGetSegmentByRoot(pParent, out SegmentInfo curSeg))
        {
            if (_zoneManager == null || !TryGetSegmentByZone(_zoneManager.CurrentZone, out curSeg))
                return currentLocal + deltaLocal;
        }

        Vector2 curGlobal = currentLocal + curSeg.planeOffset;
        Vector2 tgtGlobal = curGlobal + deltaLocal;

        if (IsWalkableGlobalPlane(tgtGlobal))
            return tgtGlobal - curSeg.planeOffset;

        Vector2 sxGlobal = new Vector2(curGlobal.x + deltaLocal.x, curGlobal.y);
        if (IsWalkableGlobalPlane(sxGlobal))
            return sxGlobal - curSeg.planeOffset;

        Vector2 syGlobal = new Vector2(curGlobal.x, curGlobal.y + deltaLocal.y);
        if (IsWalkableGlobalPlane(syGlobal))
            return syGlobal - curSeg.planeOffset;

        return currentLocal;
    }

    private bool IsCarFootprintWalkableGlobalPlane(Vector2 globalPlanePos, float ox, float hx, float oy, float hy, float curOverlapArea)
    {
        if (_anchorStreetMap == null) return true;
        Vector2 g = _anchorStreetMap.LocalToGrid(globalPlanePos);
        float x0 = g.x + ox - hx;
        float x1 = g.x + ox + hx;
        float y0 = g.y + oy - hy;
        float y1 = g.y + oy + hy;
        if (x0 < WorldMinGx || x1 > WorldMaxGx || y1 > 13.25f)
            return false;
        if (y0 < GetMinGyAtGlobalX(x0) || y0 < GetMinGyAtGlobalX(x1) || y0 < GetMinGyAtGlobalX((x0 + x1) * 0.5f))
            return false;
        if (!IsRectBlockedGlobalGrid(x0, x1, y0, y1))
            return true;
        // Allow escaping only if current footprint already slightly overlaps (e.g., turning in place beside a parked car/curb)
        return curOverlapArea > 0.0001f && ComputeObstacleOverlapGlobalGrid(x0, x1, y0, y1) < curOverlapArea - 0.0001f;
    }

    private static float GetMinGyAtGlobalX(float gx)
    {
        float minGy = -0.05f;
        if (gx <= NeighborhoodMaxGx)
        {
            minGy = -1.05f;
        }
        else if (gx >= ParkBackWingMinGx && gx <= ParkBackWingMaxGx)
        {
            minGy = -8.05f - ModularCityMap25D.ParkBackExtensionRows;
        }
        else if (gx >= ParkZoneMinGx && gx <= ParkZoneMaxGx)
        {
            minGy = -8.05f;
        }
        else
        {
            for (int i = 0; i < AlleyConnectors.Length; i++)
            {
                AlleyConnectorSpec a = AlleyConnectors[i];
                float aMinX = a.alleyStartGx - 0.12f;
                float aMaxX = a.alleyStartGx + a.alleyWidth - 0.80f;
                if (a.openEastToPark) aMaxX = a.alleyStartGx + a.alleyWidth + 0.35f;
                if (a.openWestToPark) aMinX = a.alleyStartGx - 0.35f;
                if (gx >= aMinX && gx <= aMaxX)
                {
                    minGy = a.alleyMinGy - 0.05f;
                    break;
                }
            }
        }
        return minGy;
    }

    private bool IsRectBlockedGlobalGrid(float x0, float x1, float y0, float y1)
    {
        for (int i = 0; i < _connectorObstacles.Count; i++)
        {
            TileMapLiveSync25D.GridRect r = _connectorObstacles[i];
            if (x1 > r.x0 && x0 < r.x1 && y1 > r.y0 && y0 < r.y1)
                return true;
        }

        if (_segments != null)
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                SegmentInfo seg = _segments[i];
                if (seg.map == null) continue;
                if (x1 < seg.originGx - 2.5f || x0 > seg.originGx + seg.width + 2.5f)
                    continue;
                if (seg.map.IsRectBlockedByObstaclesGrid(x0 - seg.originGx, x1 - seg.originGx, y0 - seg.originGy, y1 - seg.originGy))
                    return true;
            }
        }
        return false;
    }

    private float ComputeObstacleOverlapGlobalGrid(float x0, float x1, float y0, float y1)
    {
        float area = 0f;
        for (int i = 0; i < _connectorObstacles.Count; i++)
        {
            TileMapLiveSync25D.GridRect r = _connectorObstacles[i];
            float ox = Mathf.Min(x1, r.x1) - Mathf.Max(x0, r.x0);
            float oy = Mathf.Min(y1, r.y1) - Mathf.Max(y0, r.y0);
            if (ox > 0f && oy > 0f) area += ox * oy;
        }

        if (_segments != null)
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                SegmentInfo seg = _segments[i];
                if (seg.map == null) continue;
                if (x1 < seg.originGx - 2.5f || x0 > seg.originGx + seg.width + 2.5f)
                    continue;
                area += seg.map.ComputeObstacleOverlapAreaGrid(x0 - seg.originGx, x1 - seg.originGx, y0 - seg.originGy, y1 - seg.originGy);
            }
        }
        return area;
    }

    public bool IsWalkableGlobalPlane(Vector2 globalPlanePos)
    {
        if (_anchorStreetMap == null) return true;
        Vector2 g = _anchorStreetMap.LocalToGrid(globalPlanePos);
        return IsWalkableGlobalGrid(g.x, g.y);
    }

    public bool IsWalkableGlobalGrid(float gx, float gy)
    {
        // Outer boulevard extents: Neighborhood west edge to EastStreet east edge
        if (gx < WorldMinGx || gx > WorldMaxGx || gy > 13.25f)
            return false;

        if (gy < GetMinGyAtGlobalX(gx))
            return false;

        // Check static props & garden trellis obstacles inside the 4 alleyways
        for (int i = 0; i < _connectorObstacles.Count; i++)
        {
            if (_connectorObstacles[i].Contains(gx, gy))
                return false;
        }

        // Check static & dynamic obstacles of every nearby district (overlapping seams by 2.5 tiles!)
        if (_segments != null)
        {
            for (int i = 0; i < _segments.Length; i++)
            {
                SegmentInfo seg = _segments[i];
                if (seg.map == null) continue;
                if (gx < seg.originGx - 2.5f || gx > seg.originGx + seg.width + 2.5f)
                    continue;
                if (seg.map.IsBlockedByObstaclesGrid(gx - seg.originGx, gy - seg.originGy))
                    return false;
            }
        }

        return true;
    }
}
