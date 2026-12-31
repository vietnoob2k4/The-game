using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// MASSIVE 108x108 isometric Amazon Rainforest ("Rừng Rậm Amazon") accessed from the
/// southwest gate (Wall_S center) of the Royal Arena (FantasiaArenaRoot).
/// Features:
/// - Monumental mossy Temple Gate returning to the Royal Arena (north-east entrance)
/// - Winding emerald-teal Amazon River with lily pads, sandy banks & 3 plank rope-bridges
/// - Ancient Tribal Stilt-Hut Village (NW clearing) & Explorer Expedition Camp (NE clearing)
/// - Serene Turquoise Jungle Lagoon ringed by mossy boulders & orchids (SW basin)
/// - Grand Stepped Mayan Temple of the Sun & Jaguar guarded by 4 Totem Obelisks (SE sanctuary)
/// - Dense multi-layered rainforest canopy (Kapok, Banyan, Banana, Palm, Bamboo, Ferns & Mossy Rocks)
/// </summary>
[DisallowMultipleComponent]
public class FantasiaAmazonMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size (Huge Rainforest Basin)")]
    [SerializeField, Min(64)] private int mapWidth = 108;
    [SerializeField, Min(64)] private int mapHeight = 108;
    [SerializeField] private int seed = 20261229;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Terrain Tiles")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite[] grassSprites;
    [SerializeField] private Sprite mossFloorSprite;
    [SerializeField] private Sprite mudPathSprite;
    [SerializeField] private Sprite stonePathSprite;
    [SerializeField] private Sprite[] riverSprites;
    [SerializeField] private Sprite riverbankSprite;
    [SerializeField] private Sprite bridgeTileSprite;

    [Header("Architecture & Landmarks")]
    [SerializeField] private Sprite gateSprite;
    [SerializeField] private Sprite minotaurCaveEntranceSprite;
    [SerializeField] private Sprite zigguratSprite;
    [SerializeField] private Sprite hutSprite;
    [SerializeField] private Sprite altHutSprite;
    [SerializeField] private Sprite totemSprite;
    [SerializeField] private Sprite ruinPillarSprite;
    [SerializeField] private Sprite brazierSprite;

    [Header("Rainforest Flora & Rocks")]
    [SerializeField] private Sprite kapokTreeSprite;
    [SerializeField] private Sprite banyanTreeSprite;
    [SerializeField] private Sprite palmSprite;
    [SerializeField] private Sprite bananaTreeSprite;
    [SerializeField] private Sprite bambooSprite;
    [SerializeField] private Sprite fernClusterSprite;
    [SerializeField] private Sprite[] bushSprites;
    [SerializeField] private Sprite mossRockSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 entryGateGrid = new Vector2(54f, 10f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(54f, 16.5f);
    [SerializeField] private Vector2 minotaurCaveGrid = new Vector2(40f, 84f);
    [SerializeField] private Vector2 plainsGateGrid = new Vector2(10.0f, 28.5f);

    private const string GeneratedContainerName = "GeneratedAmazon";
    private const string ForestVersionTag = "AmazonDense_v3";
    private const int BridgeWestX = 24;
    private const int BridgeCenterX = 54;
    private const int BridgeEastX = 82;

    // Known actor spawn/idle coords in SampleScene.unity so dense flora never occludes NPCs or enemies
    private static readonly Vector2[] ProtectedActorCoords =
    {
        new Vector2(55.6f, 17.5f), // AmazonCentaurGuard_NPC
        new Vector2(49.5f, 17.5f), // TP_Fantasia_Amazon
        new Vector2(54.0f, 32.0f), // AmazonOrcWarrior_01
        new Vector2(40.0f, 30.0f), // AmazonOrcWarrior_02
        new Vector2(68.0f, 30.0f), // AmazonOrcWarrior_03
        new Vector2(24.0f, 42.0f), // AmazonOrcWarrior_04
        new Vector2(42.0f, 72.0f), // AmazonOrcWarrior_05
        new Vector2(82.0f, 44.0f), // AmazonOrcWarrior_06
        new Vector2(54.0f, 64.0f), // AmazonOrcArmored_01
        new Vector2(82.0f, 64.0f), // AmazonOrcArmored_02
        new Vector2(62.0f, 79.0f), // AmazonOrcArmored_03
        new Vector2(78.0f, 68.0f), // AmazonOrcArmored_04
        new Vector2(78.0f, 86.0f), // AmazonOrcBoss
    };

    private static readonly Vector2 VillageCenter = new Vector2(28f, 30f);
    private static readonly Vector2 CampCenter = new Vector2(82f, 30f);
    private static readonly Vector2 LagoonCenter = new Vector2(26f, 80f);
    private static readonly Vector2 TempleCenter = new Vector2(78f, 79f);

    private static readonly Vector2[] HutCoords =
    {
        new Vector2(21f, 24f), new Vector2(34f, 24f),
        new Vector2(19f, 34f), new Vector2(36f, 34f),
        new Vector2(28f, 22f),
        // Explorer Camp NE
        new Vector2(75f, 25f), new Vector2(89f, 25f),
        new Vector2(82f, 37f),
    };

    private Transform _cachedExitGate;
    private Transform _cachedPlainsGate;
    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Sprite GateSprite => gateSprite;
    public Sprite TotemSprite => totemSprite;
    public Sprite RuinPillarSprite => ruinPillarSprite;
    public Sprite BrazierSprite => brazierSprite;
    public Sprite PalmSprite => palmSprite;
    public Sprite FernClusterSprite => fernClusterSprite;
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);
    public Vector2 TeleportPillarLocalPosition => GridToLocal(49.5f, 17.5f);
    public Vector2 TeleportArrivalLocalPosition => GridToLocal(50.8f, 19.2f);
    public Vector2 MinotaurCaveLocalPosition => GridToLocal(minotaurCaveGrid.x, minotaurCaveGrid.y);
    public Vector2 MinotaurCaveExitSpawnLocalPosition => GridToLocal(minotaurCaveGrid.x, minotaurCaveGrid.y + 4.4f);
    public Vector2 ZigguratDoorLocalPosition => GridToLocal(TempleCenter.x, TempleCenter.y + 3.8f);
    public Vector2 ZigguratExitSpawnLocalPosition => GridToLocal(TempleCenter.x, TempleCenter.y + 6.0f);

    public Vector2 PlainsGateLocalPosition
    {
        get
        {
            if (_cachedPlainsGate == null)
                _cachedPlainsGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Amazon_To_Plains_Gate");
            if (_cachedPlainsGate != null)
                return new Vector2(_cachedPlainsGate.localPosition.x, _cachedPlainsGate.localPosition.y);
            return GridToLocal(plainsGateGrid.x, plainsGateGrid.y);
        }
    }

    public Vector2 PlainsExitSpawnLocalPosition => GridToLocal(plainsGateGrid.x + 5.5f, plainsGateGrid.y);

    public Vector2 ExitGateLocalPosition
    {
        get
        {
            if (_cachedExitGate == null)
                _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Amazon_Exit_Gate");
            if (_cachedExitGate != null)
                return new Vector2(_cachedExitGate.localPosition.x, _cachedExitGate.localPosition.y);
            return GridToLocal(entryGateGrid.x, entryGateGrid.y);
        }
    }

    private void EnsureGenerated()
    {
        Transform gen = transform.Find(GeneratedContainerName);
        if (gen == null || gen.Find(ForestVersionTag) == null)
        {
            BuildAmazon();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        _cachedExitGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Amazon_Exit_Gate");
        _cachedPlainsGate = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Amazon_To_Plains_Gate");
        Transform caveEnt = transform.Find(GeneratedContainerName + "/StructuresAndFlora/Amazon_Minotaur_Cave_Entrance");
        if (caveEnt != null && caveEnt.GetComponent<GateArchSplit25D>() == null)
            GateArchSplit25D.Apply(caveEnt.gameObject, sortScale);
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

    private static float RiverCenterY(float gx)
    {
        return 53.5f + Mathf.Sin(gx * 0.068f) * 9.5f + Mathf.Cos(gx * 0.135f) * 3.0f;
    }

    private static bool IsOnBridge(float gx, float gy)
    {
        float ry = RiverCenterY(gx);
        bool nearRiver = Mathf.Abs(gy - ry) <= 4.4f;
        if (!nearRiver) return false;
        return Mathf.Abs(gx - BridgeWestX) <= 2.2f
            || Mathf.Abs(gx - BridgeCenterX) <= 2.6f
            || Mathf.Abs(gx - BridgeEastX) <= 2.2f;
    }

    private static bool IsInRiverWater(float gx, float gy)
    {
        if (IsOnBridge(gx, gy)) return false;
        return Mathf.Abs(gy - RiverCenterY(gx)) <= 2.65f;
    }

    private static bool IsInLagoonWater(float gx, float gy)
    {
        float dx = (gx - LagoonCenter.x) / 9.2f;
        float dy = (gy - LagoonCenter.y) / 6.8f;
        return (dx * dx + dy * dy) <= 1.0f;
    }

    public void BuildAmazon()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (grassSprites == null || grassSprites.Length == 0)
        {
            Debug.LogWarning("[FantasiaAmazonMap25D] Missing grassSprites.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        GameObject marker = new GameObject(ForestVersionTag);
        marker.transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(root.transform, false);
        Transform props = new GameObject("StructuresAndFlora").transform;
        props.SetParent(root.transform, false);

        System.Random rng = new System.Random(seed);

        // 1. Lay 108x108 rainforest floor in exact isometric painter's order
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                float ry = RiverCenterY(gx);
                float rDist = Mathf.Abs(gy - ry);
                bool onBridge = IsOnBridge(gx, gy);

                float ldx = (gx - LagoonCenter.x) / 9.2f;
                float ldy = (gy - LagoonCenter.y) / 6.8f;
                float lDist = Mathf.Sqrt(ldx * ldx + ldy * ldy);

                float tDist = Mathf.Max(Mathf.Abs(gx - TempleCenter.x), Mathf.Abs(gy - TempleCenter.y));
                float vDist = Vector2.Distance(new Vector2(gx, gy), VillageCenter);
                float cDist = Vector2.Distance(new Vector2(gx, gy), CampCenter);

                bool isStoneRoad = (Mathf.Abs(gx - BridgeCenterX) <= 2 && gy >= 10 && gy <= 46)
                                || (Mathf.Abs(gx - BridgeEastX) <= 2 && gy >= 34 && gy <= 66)
                                || (Mathf.Abs(gy - 79f) <= 2 && gx >= 54 && gx <= 78)
                                || (Mathf.Abs(gx - 54f) <= 2 && gy >= 56 && gy <= 81);
                bool isMudTrail = (Mathf.Abs(gy - 30f) <= 1.8f && gx >= 26 && gx <= 84)
                               || (Mathf.Abs(gy - plainsGateGrid.y) <= 1.8f && gx >= 9 && gx <= 28)
                               || (Mathf.Abs(gx - BridgeWestX) <= 1.8f && gy >= 30 && gy <= 72)
                               || (Mathf.Abs(gy - 72f) <= 1.8f && gx >= 24 && gx <= 55)
                               || (Mathf.Abs(gx - BridgeEastX) <= 1.8f && gy >= 28 && gy <= 38);
                bool isTemplePlaza = tDist <= 11.5f;
                bool isVillagePlaza = vDist <= 6.2f;
                bool isCampPlaza = cDist <= 5.5f;
                bool isGatePlaza = Vector2.Distance(new Vector2(gx, gy), entryGateGrid) <= 6.5f
                                || Vector2.Distance(new Vector2(gx, gy), plainsGateGrid) <= 6.2f;
                bool isCaveClearing = Vector2.Distance(new Vector2(gx, gy), minotaurCaveGrid) <= 5.5f
                                   || (Mathf.Abs(gx - minotaurCaveGrid.x) <= 1.8f && gy >= 72f && gy <= minotaurCaveGrid.y + 2f);

                bool isDenseCanopyEdge = gx < 7 || gx > mapWidth - 8 || gy < 7 || gy > mapHeight - 8
                                      || (Mathf.Sin(gx * 0.12f + gy * 0.10f) + Mathf.Cos(gx * 0.09f - gy * 0.13f)) > 0.85f;

                Sprite tile;
                if (onBridge && bridgeTileSprite != null)
                    tile = bridgeTileSprite;
                else if ((rDist <= 2.65f || lDist <= 1.0f) && riverSprites != null && riverSprites.Length > 0)
                    tile = riverSprites[(gx + gy) % 7 == 0 && riverSprites.Length > 1 ? 1 : 0];
                else if ((rDist <= 4.1f || lDist <= 1.24f) && riverbankSprite != null)
                    tile = riverbankSprite;
                else if ((isTemplePlaza || isStoneRoad || isGatePlaza) && stonePathSprite != null)
                    tile = stonePathSprite;
                else if ((isMudTrail || isVillagePlaza || isCampPlaza || isCaveClearing) && mudPathSprite != null)
                    tile = mudPathSprite;
                else if (isDenseCanopyEdge && mossFloorSprite != null)
                    tile = mossFloorSprite;
                else
                    tile = grassSprites[rng.Next(grassSprites.Length)];

                CreateSprite($"AZ_{gx}_{gy}", terrain, tile, pos, 1f, order, false);
            }
        }

        // 2. Monumental mossy Temple Gate returning to Royal Arena (north-east entrance)
        if (gateSprite != null)
        {
            GameObject gateGo = CreateSprite("Amazon_Exit_Gate", props, gateSprite, GridToLocal(entryGateGrid.x, entryGateGrid.y), 1.16f, 0, false);
            GateArchSplit25D.Apply(gateGo, sortScale);

            // 2b. NW Mossy Temple Gate leading to Đại Đồng Bằng Fantasia (flipped to open NW<->SE along gx!)
            GameObject plainsGateGo = CreateSprite("Amazon_To_Plains_Gate", props, gateSprite, GridToLocal(plainsGateGrid.x, plainsGateGrid.y), 1.14f, 0, true);
            GateArchSplit25D.Apply(plainsGateGo, sortScale);
            _cachedPlainsGate = plainsGateGo != null ? plainsGateGo.transform : null;

            if (totemSprite != null)
            {
                CreateDepthSorted("Amazon_Plains_Totem_N", props, totemSprite, GridToLocal(plainsGateGrid.x + 3.2f, plainsGateGrid.y - 4.0f), 0.98f, false);
                CreateDepthSorted("Amazon_Plains_Totem_S", props, totemSprite, GridToLocal(plainsGateGrid.x + 3.2f, plainsGateGrid.y + 4.0f), 0.98f, false);
            }
            if (brazierSprite != null)
            {
                CreateDepthSorted("Amazon_Plains_Gate_Brazier_N", props, brazierSprite, GridToLocal(plainsGateGrid.x + 4.0f, plainsGateGrid.y - 2.7f), 0.78f, false);
                CreateDepthSorted("Amazon_Plains_Gate_Brazier_S", props, brazierSprite, GridToLocal(plainsGateGrid.x + 4.0f, plainsGateGrid.y + 2.7f), 0.78f, false);
            }
        }

        // 3. Grand Stepped Mayan Temple of the Sun & Jaguar (SE ancient sanctuary)
        if (zigguratSprite != null)
        {
            CreateDepthSorted("Amazon_Sun_Temple", props, zigguratSprite, GridToLocal(TempleCenter.x, TempleCenter.y - 2.0f), 1.92f, false);
        }

        // 3b. Mossy Minotaur Cave Entrance (deep south-central jungle clearing -> Hang Minotaur)
        if (minotaurCaveEntranceSprite != null)
        {
            GameObject caveGo = CreateSprite("Amazon_Minotaur_Cave_Entrance", props, minotaurCaveEntranceSprite, GridToLocal(minotaurCaveGrid.x, minotaurCaveGrid.y), 1.08f, 0, false);
            GateArchSplit25D.Apply(caveGo, sortScale);
            if (brazierSprite != null)
            {
                CreateDepthSorted("Amazon_Cave_Brazier_L", props, brazierSprite, GridToLocal(minotaurCaveGrid.x - 3.1f, minotaurCaveGrid.y + 2.8f), 0.80f, false);
                CreateDepthSorted("Amazon_Cave_Brazier_R", props, brazierSprite, GridToLocal(minotaurCaveGrid.x + 3.1f, minotaurCaveGrid.y + 2.8f), 0.80f, false);
            }
        }

        // 4. Jaguar Totem Pillars / Obelisks guarding Temple Plaza, Gate, Lagoon & Bridges
        if (totemSprite != null)
        {
            Vector2[] totems =
            {
                new Vector2(TempleCenter.x - 10.2f, TempleCenter.y + 9.2f),
                new Vector2(TempleCenter.x + 10.2f, TempleCenter.y + 9.2f),
                new Vector2(TempleCenter.x - 10.2f, TempleCenter.y - 7.5f),
                new Vector2(TempleCenter.x + 10.2f, TempleCenter.y - 7.5f),
                new Vector2(entryGateGrid.x - 4.4f, entryGateGrid.y + 3.2f),
                new Vector2(entryGateGrid.x + 4.4f, entryGateGrid.y + 3.2f),
                new Vector2(LagoonCenter.x - 8.5f, LagoonCenter.y - 6.8f),
                new Vector2(LagoonCenter.x + 8.5f, LagoonCenter.y - 6.8f),
            };
            for (int i = 0; i < totems.Length; i++)
                CreateDepthSorted($"Amazon_Totem_{i + 1}", props, totemSprite, GridToLocal(totems[i].x, totems[i].y), 1.02f, false);
        }

        // 5. Ancient Tribal Stilt Huts (NW village) & Explorer Camp Tents/Huts (NE clearing)
        for (int i = 0; i < HutCoords.Length; i++)
        {
            bool isCamp = i >= 5;
            Sprite sp = (isCamp && altHutSprite != null) ? altHutSprite : hutSprite;
            if (sp != null)
                CreateDepthSorted($"Amazon_Hut_{i + 1}", props, sp, GridToLocal(HutCoords[i].x, HutCoords[i].y), isCamp ? 0.98f : 1.02f, i % 2 == 1);
        }

        // 6. Mossy Ruin Pillars flanking the main sacred stone road & bridges
        if (ruinPillarSprite != null)
        {
            Vector2[] pillars =
            {
                new Vector2(BridgeCenterX - 3.8f, 22f), new Vector2(BridgeCenterX + 3.8f, 22f),
                new Vector2(BridgeCenterX - 3.8f, 36f), new Vector2(BridgeCenterX + 3.8f, 36f),
                new Vector2(BridgeCenterX - 3.8f, 65f), new Vector2(BridgeCenterX + 3.8f, 65f),
                new Vector2(62f, 75.5f), new Vector2(62f, 82.5f),
                new Vector2(70f, 75.5f), new Vector2(70f, 82.5f),
                new Vector2(BridgeWestX - 3.5f, 40f), new Vector2(BridgeEastX + 3.5f, 40f),
            };
            for (int i = 0; i < pillars.Length; i++)
                CreateDepthSorted($"Amazon_RuinPillar_{i + 1}", props, ruinPillarSprite, GridToLocal(pillars[i].x, pillars[i].y), 0.95f, i % 2 == 1);
        }

        // 7. Flaming Torches / Braziers illuminating Gate, Village, Camp, Bridges & Temple at night!
        if (brazierSprite != null)
        {
            Vector2[] braziers =
            {
                new Vector2(entryGateGrid.x - 3.0f, entryGateGrid.y + 4.4f),
                new Vector2(entryGateGrid.x + 3.0f, entryGateGrid.y + 4.4f),
                new Vector2(VillageCenter.x - 2.6f, VillageCenter.y + 1.8f),
                new Vector2(VillageCenter.x + 2.6f, VillageCenter.y + 1.8f),
                new Vector2(CampCenter.x - 2.8f, CampCenter.y + 1.6f),
                new Vector2(CampCenter.x + 2.8f, CampCenter.y + 1.6f),
                new Vector2(TempleCenter.x - 3.8f, TempleCenter.y + 10.6f),
                new Vector2(TempleCenter.x + 3.8f, TempleCenter.y + 10.6f),
                new Vector2(BridgeCenterX - 3.2f, RiverCenterY(BridgeCenterX) - 4.2f),
                new Vector2(BridgeCenterX + 3.2f, RiverCenterY(BridgeCenterX) + 4.2f),
                new Vector2(BridgeWestX - 2.8f, RiverCenterY(BridgeWestX) - 4.0f),
                new Vector2(BridgeEastX + 2.8f, RiverCenterY(BridgeEastX) - 4.0f),
            };
            for (int i = 0; i < braziers.Length; i++)
                CreateDepthSorted($"Amazon_Brazier_{i + 1}", props, brazierSprite, GridToLocal(braziers[i].x, braziers[i].y), 0.80f, false);
        }

        // 8. Lush tropical palms, banana trees & mossy boulders framing the Turquoise Lagoon
        for (int i = 0; i < 18; i++)
        {
            float ang = (Mathf.PI * 2f * i) / 18f;
            float px = LagoonCenter.x + Mathf.Cos(ang) * 11.4f;
            float py = LagoonCenter.y + Mathf.Sin(ang) * 8.6f;
            if (Mathf.Abs(px - BridgeWestX) <= 3.0f && py < LagoonCenter.y) continue; // Keep approach open
            Sprite sp = (i % 3 == 0 && mossRockSprite != null)
                ? mossRockSprite
                : ((i % 2 == 0 && bananaTreeSprite != null) ? bananaTreeSprite : palmSprite);
            if (sp != null)
                CreateDepthSorted($"Lagoon_Decor_{i + 1}", props, sp, GridToLocal(px, py), (i % 3 == 0 ? 0.56f : 1.02f), i % 2 == 0);
        }

        // 9. Dense Double-Layered Outer Canopy Ring (giant Amazon jungle wall sealing map perimeter naturally!)
        int borderIdx = 0;
        for (int i = 4; i < mapWidth - 4; i += 3)
        {
            TryPlaceBorderTree(props, ref borderIdx, i, 4.2f + (float)rng.NextDouble() * 1.4f, rng);
            TryPlaceBorderTree(props, ref borderIdx, i, mapHeight - 5.2f - (float)rng.NextDouble() * 1.4f, rng);
        }
        for (int j = 7; j < mapHeight - 7; j += 3)
        {
            TryPlaceBorderTree(props, ref borderIdx, 4.2f + (float)rng.NextDouble() * 1.4f, j, rng);
            TryPlaceBorderTree(props, ref borderIdx, mapWidth - 5.2f - (float)rng.NextDouble() * 1.4f, j, rng);
        }
        for (int i = 7; i < mapWidth - 7; i += 5)
        {
            TryPlaceBorderTree(props, ref borderIdx, i + 1.2f, 7.6f + (float)rng.NextDouble() * 1.6f, rng);
            TryPlaceBorderTree(props, ref borderIdx, i + 1.2f, mapHeight - 8.6f - (float)rng.NextDouble() * 1.6f, rng);
        }
        for (int j = 10; j < mapHeight - 10; j += 5)
        {
            TryPlaceBorderTree(props, ref borderIdx, 7.6f + (float)rng.NextDouble() * 1.6f, j + 1.2f, rng);
            TryPlaceBorderTree(props, ref borderIdx, mapWidth - 8.6f - (float)rng.NextDouble() * 1.6f, j + 1.2f, rng);
        }

        // 10. Rich lush rainforest interior canopy: dense Kapok giants, Banyan trees, Palms, Banana & Bamboo
        int treePlaced = 0;
        for (int attempt = 0; attempt < 3600 && treePlaced < 680; attempt++)
        {
            float rx = 7.0f + (float)rng.NextDouble() * (mapWidth - 14f);
            float ry = 7.0f + (float)rng.NextDouble() * (mapHeight - 14f);
            if (IsReservedArea(rx, ry)) continue;
            if (Mathf.Abs(ry - RiverCenterY(rx)) < 5.0f) continue;

            float pick = (float)rng.NextDouble();
            Sprite sp;
            float sc;
            string prefix;
            if (pick < 0.28f && kapokTreeSprite != null)
            { sp = kapokTreeSprite; sc = 1.04f + (float)rng.NextDouble() * 0.30f; prefix = "Kapok"; }
            else if (pick < 0.54f && banyanTreeSprite != null)
            { sp = banyanTreeSprite; sc = 0.98f + (float)rng.NextDouble() * 0.26f; prefix = "Banyan"; }
            else if (pick < 0.70f && palmSprite != null)
            { sp = palmSprite; sc = 0.94f + (float)rng.NextDouble() * 0.26f; prefix = "Palm"; }
            else if (pick < 0.82f && bananaTreeSprite != null)
            { sp = bananaTreeSprite; sc = 0.92f + (float)rng.NextDouble() * 0.22f; prefix = "Banana"; }
            else if (pick < 0.90f && bambooSprite != null)
            { sp = bambooSprite; sc = 0.92f + (float)rng.NextDouble() * 0.24f; prefix = "Bamboo"; }
            else if (pick < 0.95f && fernClusterSprite != null)
            { sp = fernClusterSprite; sc = 0.52f + (float)rng.NextDouble() * 0.22f; prefix = "Fern"; }
            else if (pick < 0.98f && bushSprites != null && bushSprites.Length > 0)
            { sp = bushSprites[rng.Next(bushSprites.Length)]; sc = 0.88f + (float)rng.NextDouble() * 0.24f; prefix = "Bush"; }
            else if (mossRockSprite != null)
            { sp = mossRockSprite; sc = 0.48f + (float)rng.NextDouble() * 0.22f; prefix = "MossRock"; }
            else continue;

            treePlaced++;
            CreateDepthSorted($"Amazon_{prefix}_{treePlaced}", props, sp, GridToLocal(rx, ry), sc, rng.Next(2) == 0);
        }

        // Extra vibrant ferns, orchids & mossy boulders hugging the riverbanks (uses dedicated river-safe check!)
        for (int gx = 9; gx < mapWidth - 9; gx += 4)
        {
            if (Mathf.Abs(gx - BridgeWestX) < 4 || Mathf.Abs(gx - BridgeCenterX) < 5 || Mathf.Abs(gx - BridgeEastX) < 4)
                continue;
            float ry = RiverCenterY(gx);
            for (int side = -1; side <= 1; side += 2)
            {
                float fy = ry + side * (4.2f + (float)rng.NextDouble() * 0.9f);
                if (IsRiverDecorBlocked(gx, fy)) continue;
                Sprite sp = (gx % 12 == 0 && mossRockSprite != null) ? mossRockSprite : fernClusterSprite;
                if (sp != null)
                    CreateDepthSorted($"RiverDecor_{gx}_{(side > 0 ? 'S' : 'N')}", props, sp, GridToLocal(gx, fy), 0.48f + (float)rng.NextDouble() * 0.16f, side > 0);
            }
        }

        EnsureBounds();
    }

    private void TryPlaceBorderTree(Transform parent, ref int idx, float gx, float gy, System.Random rng)
    {
        if (Vector2.Distance(new Vector2(gx, gy), entryGateGrid) < 9.0f) return;
        if (Vector2.Distance(new Vector2(gx, gy), plainsGateGrid) < 9.0f) return;
        if (Mathf.Abs(gy - RiverCenterY(gx)) < 4.5f) return;
        Sprite sp = (idx % 3 == 0 && kapokTreeSprite != null) ? kapokTreeSprite
            : ((banyanTreeSprite != null) ? banyanTreeSprite : palmSprite);
        if (sp == null) return;
        idx++;
        CreateDepthSorted($"Amazon_CanopyWall_{idx}", parent, sp, GridToLocal(gx, gy), 1.15f + (float)rng.NextDouble() * 0.25f, idx % 2 == 0);
    }

    private bool IsProtectedActorNear(float gx, float gy, float minDist)
    {
        Vector2 p = new Vector2(gx, gy);
        for (int i = 0; i < ProtectedActorCoords.Length; i++)
            if (Vector2.Distance(p, ProtectedActorCoords[i]) < minDist) return true;
        return false;
    }

    private bool IsRiverDecorBlocked(float gx, float gy)
    {
        if (Vector2.Distance(new Vector2(gx, gy), LagoonCenter) < 11.8f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), VillageCenter) < 9.5f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), CampCenter) < 8.5f) return true;
        if (Mathf.Max(Mathf.Abs(gx - TempleCenter.x), Mathf.Abs(gy - TempleCenter.y)) < 13.0f) return true;
        if (IsProtectedActorNear(gx, gy, 3.2f)) return true;
        return false;
    }

    private bool IsReservedArea(float gx, float gy)
    {
        if (Vector2.Distance(new Vector2(gx, gy), entryGateGrid) < 9.8f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), plainsGateGrid) < 9.5f) return true;
        if (Mathf.Abs(gy - plainsGateGrid.y) < 3.5f && gx >= 8f && gx <= 29f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), VillageCenter) < 10.5f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), CampCenter) < 9.5f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), LagoonCenter) < 12.2f) return true;
        if (Vector2.Distance(new Vector2(gx, gy), minotaurCaveGrid) < 7.8f) return true;
        if (Mathf.Abs(gx - minotaurCaveGrid.x) < 3.2f && gy >= 71f && gy <= minotaurCaveGrid.y + 4f) return true;
        if (Mathf.Max(Mathf.Abs(gx - TempleCenter.x), Mathf.Abs(gy - TempleCenter.y)) < 13.2f) return true;
        if (IsProtectedActorNear(gx, gy, 3.6f)) return true;
        // Keep main stone roads & mud trails wide open for walking & exploration!
        if (Mathf.Abs(gy - RiverCenterY(gx)) < 5.6f) return true; // Keep tree roots strictly on dry land!
        if (Mathf.Abs(gx - BridgeCenterX) < 4.2f && gy >= 10 && gy <= 84) return true;
        if (Mathf.Abs(gy - 30f) < 3.8f && gx >= 22 && gx <= 88) return true;
        if (Mathf.Abs(gx - BridgeWestX) < 3.8f && gy >= 28 && gy <= 78) return true;
        if (Mathf.Abs(gx - BridgeEastX) < 3.8f && gy >= 26 && gy <= 70) return true;
        if (Mathf.Abs(gy - 72f) < 3.8f && gx >= 24 && gx <= 56) return true;
        if (Mathf.Abs(gy - 79f) < 4.2f && gx >= 54 && gx <= 80) return true;
        return false;
    }

    private void EnsureBounds()
    {
        _blockedRects.Clear();
        // Grand Sun Temple footprint
        _blockedRects.Add(new Rect(TempleCenter.x - 6.0f, TempleCenter.y - 6.8f, 12.0f, 9.0f));
        // Minotaur Cave cliff back wall (blocks cave center while leaving south doorway front open)
        _blockedRects.Add(new Rect(minotaurCaveGrid.x - 2.8f, minotaurCaveGrid.y - 2.6f, 4.4f, 2.8f));
        // 8 Tribal Stilt Huts / Camp Tents (bottom-pivot isometric foundations)
        for (int i = 0; i < HutCoords.Length; i++)
            _blockedRects.Add(new Rect(HutCoords[i].x - 2.5f, HutCoords[i].y - 2.5f, 3.4f, 3.4f));
        // 4 Temple Totem Obelisks
        Vector2[] obs =
        {
            new Vector2(TempleCenter.x - 10.2f, TempleCenter.y + 9.2f),
            new Vector2(TempleCenter.x + 10.2f, TempleCenter.y + 9.2f),
            new Vector2(TempleCenter.x - 10.2f, TempleCenter.y - 7.5f),
            new Vector2(TempleCenter.x + 10.2f, TempleCenter.y - 7.5f),
        };
        for (int i = 0; i < obs.Length; i++)
            _blockedRects.Add(new Rect(obs[i].x - 0.9f, obs[i].y - 0.8f, 1.8f, 1.5f));
        _boundsBuilt = true;
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        if (!_boundsBuilt) EnsureBounds();
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 6.0f || g.x > mapWidth - 6.5f || g.y < 6.0f || g.y > mapHeight - 6.5f)
            return false;
        if (IsInRiverWater(g.x, g.y) || IsInLagoonWater(g.x, g.y))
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool fx)
    {
        if (s == null) return null;
        GameObject go = new GameObject(n);
        go.transform.SetParent(p, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * sc;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = order;
        sr.flipX = fx;
        return go;
    }

    private GameObject CreateDepthSorted(string n, Transform p, Sprite s, Vector2 pos, float sc, bool fx)
    {
        return CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), fx);
    }
}
