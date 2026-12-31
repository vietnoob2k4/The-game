using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grand 26x18 2:1 dimetric isometric 16-bit Pixel Art interior map for the Amazon Sun Pyramid
/// ("Bên trong Kim Tự Tháp Amazon").
/// Entered from the base stairs of Amazon_Sun_Temple in FantasiaAmazonRoot.
/// Features:
/// - Mossy carved Mayan/Aztec stone floor with jade-gold Sun Dais & jade-crimson ceremonial carpet
/// - Weathered limestone walls with Sun-God jade reliefs & solar seal doorway
/// - Interactive Trap Gauntlet (PyramidTrapSystem25D): Spike traps, Fire Jets & Skull Pressure Plates!
/// - Monumental Golden Sun Altar, 4 Stone Jaguar Statues, 6 Aztec Pillars, 8 Emerald Braziers,
///   4 Golden Idol Chests & 4 Offering Urn Plinths
/// - Auto-loads sprites from Resources/FantasiaAmazonPyramid/ & Resources/PyramidTraps/.
/// </summary>
[DisallowMultipleComponent]
public class FantasiaAmazonPyramidMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Grid Size")]
    [SerializeField] private int mapWidth = 26;
    [SerializeField] private int mapHeight = 18;
    [SerializeField] private float tileStepX = 1.26f;
    [SerializeField] private float tileStepY = 0.63f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private Material spriteMaterial;

    [Header("Floors & Carpet")]
    [SerializeField] private Sprite floorMoss;
    [SerializeField] private Sprite floorBorder;
    [SerializeField] private Sprite floorSunDais;
    [SerializeField] private Sprite carpetJade;

    [Header("Walls & Door")]
    [SerializeField] private Sprite wallSE;
    [SerializeField] private Sprite wallSW;
    [SerializeField] private Sprite reliefSE;
    [SerializeField] private Sprite reliefSW;
    [SerializeField] private Sprite doorSE;

    [Header("Temple Props")]
    [SerializeField] private Sprite sunAltarSprite;
    [SerializeField] private Sprite pillarSprite;
    [SerializeField] private Sprite jaguarSprite;
    [SerializeField] private Sprite brazierSprite;
    [SerializeField] private Sprite chestSprite;
    [SerializeField] private Sprite urnsSprite;

    private const string GeneratedContainerName = "GeneratedAmazonPyramidInterior";
    private const string LayoutVersionTag = "__AmazonPyramid_v2_Stairs";
    private const string ResourcePrefix = "FantasiaAmazonPyramid/";

    private readonly List<Rect> _blockedRects = new List<Rect>();
    private bool _boundsBuilt;

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 ExitTriggerLocal => GridToLocal(0.25f, 8.5f);
    public Vector2 ExitSpawnLocal => GridToLocal(2.0f, 8.5f);
    public Vector2 StairsDownLocal => GridToLocal(13.5f, 15.2f);
    public Vector2 StairsDownSpawnLocal => GridToLocal(13.5f, 13.0f);
    public Vector2 AltarLocal => GridToLocal(13.5f, 2.4f);
    public Vector2 CenterLocal => GridToLocal(mapWidth * 0.5f, mapHeight * 0.5f);

    private void EnsureSpritesLoaded()
    {
        if (floorMoss == null) floorMoss = Resources.Load<Sprite>(ResourcePrefix + "amz_floor_moss");
        if (floorBorder == null) floorBorder = Resources.Load<Sprite>(ResourcePrefix + "amz_floor_border");
        if (floorSunDais == null) floorSunDais = Resources.Load<Sprite>(ResourcePrefix + "amz_floor_sun_dais");
        if (carpetJade == null) carpetJade = Resources.Load<Sprite>(ResourcePrefix + "amz_carpet_jade");
        if (wallSE == null) wallSE = Resources.Load<Sprite>(ResourcePrefix + "amz_wall_se");
        if (wallSW == null) wallSW = Resources.Load<Sprite>(ResourcePrefix + "amz_wall_sw");
        if (reliefSE == null) reliefSE = Resources.Load<Sprite>(ResourcePrefix + "amz_relief_se");
        if (reliefSW == null) reliefSW = Resources.Load<Sprite>(ResourcePrefix + "amz_relief_sw");
        if (doorSE == null) doorSE = Resources.Load<Sprite>(ResourcePrefix + "amz_door_se");
        if (sunAltarSprite == null) sunAltarSprite = Resources.Load<Sprite>(ResourcePrefix + "amz_sun_altar");
        if (pillarSprite == null) pillarSprite = Resources.Load<Sprite>(ResourcePrefix + "amz_pillar");
        if (jaguarSprite == null) jaguarSprite = Resources.Load<Sprite>(ResourcePrefix + "amz_jaguar_statue");
        if (brazierSprite == null) brazierSprite = Resources.Load<Sprite>(ResourcePrefix + "amz_brazier");
        if (chestSprite == null) chestSprite = Resources.Load<Sprite>(ResourcePrefix + "amz_chest");
        if (urnsSprite == null) urnsSprite = Resources.Load<Sprite>(ResourcePrefix + "amz_urns");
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
        EnsureSpritesLoaded();

        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) { existing.SetParent(null, false); existing.gameObject.SetActive(false); Destroy(existing.gameObject); }
            else DestroyImmediate(existing.gameObject);
        }

        if (floorMoss == null)
        {
            Debug.LogWarning("[FantasiaAmazonPyramidMap25D] Missing sprites in Resources/FantasiaAmazonPyramid/.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        new GameObject(LayoutVersionTag).transform.SetParent(root.transform, false);
        Transform terrain = new GameObject("Terrain").transform; terrain.SetParent(root.transform, false);
        Transform carpets = new GameObject("Carpets").transform; carpets.SetParent(root.transform, false);
        Transform walls = new GameObject("Walls").transform; walls.SetParent(root.transform, false);
        Transform props = new GameObject("Props").transform; props.SetParent(root.transform, false);

        // 1. Mossy Aztec stone floor with jade-gold Sun Dais & perimeter border
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                bool isBorder = gx == 0 || gy == 0 || gx == mapWidth - 1 || gy == mapHeight - 1;
                bool isDais = gx >= 10 && gx <= 16 && gy >= 1 && gy <= 4;
                bool isSanctumTile = gx >= 11 && gx <= 15 && gy >= 7 && gy <= 10 && (gx + gy) % 2 == 0;
                Sprite s;
                if ((isDais || isSanctumTile) && floorSunDais != null) s = floorSunDais;
                else if (isBorder && floorBorder != null) s = floorBorder;
                else s = floorMoss;
                CreateSprite($"T_{gx}_{gy}", terrain, s, GridToLocal(gx, gy), 1f, -20000 + sum * 2);
            }
        }

        // 2. Jade & Crimson Ceremonial Cross-Carpet
        if (carpetJade != null)
        {
            for (int gx = 1; gx <= 22; gx++)
            {
                for (int gy = 8; gy <= 9; gy++)
                    CreateSprite($"Carpet_H_{gx}_{gy}", carpets, carpetJade, GridToLocal(gx, gy), 1f, -18500 + (gx + gy));
            }
            for (int gy = 4; gy <= 15; gy++)
            {
                for (int gx = 13; gx <= 14; gx++)
                {
                    if (gy >= 8 && gy <= 9) continue;
                    CreateSprite($"Carpet_V_{gx}_{gy}", carpets, carpetJade, GridToLocal(gx, gy), 1f, -18500 + (gx + gy));
                }
            }
        }

        // 3. Weathered Mayan walls with Sun-God jade reliefs & solar portal door
        for (int gy = 0; gy < mapHeight; gy += 2)
        {
            Sprite ws = (gy == 8) ? doorSE : ((gy == 2 || gy == 14) ? reliefSE : wallSE);
            PlaceWall($"Wall_L_{gy}", walls, ws, -0.5f, gy + 0.5f, -24);
        }
        for (int gx = 0; gx < mapWidth; gx += 2)
        {
            Sprite ws = (gx == 4 || gx == 12 || gx == 20) ? reliefSW : wallSW;
            PlaceWall($"Wall_R_{gx}", walls, ws, gx + 0.5f, -0.5f, -24);
        }

        // 4. Golden Sun Altar crowning the North Dais
        PlaceProp("Amazon_Sun_Altar", props, sunAltarSprite, 13.5f, 2.2f, 1.15f);

        // 5. 6 Carved Aztec Pillars framing the Trap Gauntlet & Sanctum
        Vector2[] pillars =
        {
            new Vector2(7.5f, 5.2f),  new Vector2(19.5f, 5.2f),
            new Vector2(7.5f, 12.2f), new Vector2(19.5f, 12.2f),
            new Vector2(22.5f, 5.6f), new Vector2(22.5f, 11.8f),
        };
        for (int i = 0; i < pillars.Length; i++)
            PlaceProp($"AztecPillar_{i + 1}", props, pillarSprite, pillars[i].x, pillars[i].y, 1.02f);

        // 6. 4 Obsidian-Jade Jaguar Guardian Statues
        PlaceProp("Jaguar_Dais_W", props, jaguarSprite, 9.8f, 2.8f, 0.98f, flipX: true);
        PlaceProp("Jaguar_Dais_E", props, jaguarSprite, 17.2f, 2.8f, 0.98f, flipX: false);
        PlaceProp("Jaguar_Nave_SW", props, jaguarSprite, 9.8f, 14.8f, 0.95f, flipX: true);
        PlaceProp("Jaguar_Nave_SE", props, jaguarSprite, 17.2f, 14.8f, 0.95f, flipX: false);

        // 7. 8 Emerald-Fire Sacred Braziers
        Vector2[] braziers =
        {
            new Vector2(2.6f, 6.4f),   new Vector2(2.6f, 10.6f),
            new Vector2(10.8f, 4.4f),  new Vector2(16.2f, 4.4f),
            new Vector2(10.8f, 12.2f), new Vector2(16.2f, 12.2f),
            new Vector2(21.2f, 3.0f),  new Vector2(21.2f, 14.8f),
        };
        for (int i = 0; i < braziers.Length; i++)
            PlaceProp($"EmeraldBrazier_{i + 1}", props, brazierSprite, braziers[i].x, braziers[i].y, 0.80f);

        // 8. 4 Golden Idol Treasury Chests & 4 Offering Urn Plinths
        PlaceProp("IdolChest_1", props, chestSprite, 3.2f, 2.2f, 0.92f);
        PlaceProp("IdolChest_2", props, chestSprite, 3.2f, 15.0f, 0.92f);
        PlaceProp("IdolChest_3", props, chestSprite, 23.4f, 2.4f, 0.92f);
        PlaceProp("IdolChest_4", props, chestSprite, 23.6f, 8.6f, 0.94f);

        PlaceProp("OfferingUrns_1", props, urnsSprite, 6.2f, 1.8f, 0.88f);
        PlaceProp("OfferingUrns_2", props, urnsSprite, 20.6f, 1.8f, 0.88f);
        PlaceProp("OfferingUrns_3", props, urnsSprite, 6.2f, 15.4f, 0.88f);
        PlaceProp("OfferingUrns_4", props, urnsSprite, 22.8f, 14.8f, 0.88f);

        // 8.5. Wide descending stone staircase leading to Amazon Pyramid Basement B1
        Sprite stairsDown = Resources.Load<Sprite>("FantasiaPrison/prison_stairs_down");
        if (stairsDown != null)
            CreateSprite("Stairs_Down_B1", props, stairsDown, StairsDownLocal, 1.65f, -15000);

        // 9. INTERACTIVE PIXEL-ART TRAP GAUNTLET (14 traps: Spikes, Fire Jets & Skull Pressure Plates!)
        PyramidTrapSystem25D traps = GetComponent<PyramidTrapSystem25D>();
        if (traps == null) traps = gameObject.AddComponent<PyramidTrapSystem25D>();
        var defs = new List<PyramidTrapSystem25D.TrapDef>
        {
            // West Entrance Spike Gauntlet (staggered rhythm so players can weave through!)
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(5.0f, 8.5f),  phaseOffset = 0.0f, damage = 14, trapName = "Bẫy gai cổ Amazon" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(6.8f, 7.2f),  phaseOffset = 1.1f, damage = 14, trapName = "Bẫy gai cổ Amazon" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(6.8f, 9.8f),  phaseOffset = 2.2f, damage = 14, trapName = "Bẫy gai cổ Amazon" },
            // Fire Jet Corridor before the Sun Altar
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(11.4f, 8.5f), phaseOffset = 0.4f, damage = 18, trapName = "Bẫy lửa Thần Mặt Trời" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(15.6f, 8.5f), phaseOffset = 2.0f, damage = 18, trapName = "Bẫy lửa Thần Mặt Trời" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(13.5f, 5.8f), phaseOffset = 1.2f, damage = 18, trapName = "Bẫy lửa Thần Mặt Trời" },
            // East Treasury Guard Traps
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(21.2f, 7.2f), phaseOffset = 0.8f, damage = 16, trapName = "Bẫy gai Kho Báu" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(21.2f, 10.0f),phaseOffset = 2.4f, damage = 16, trapName = "Bẫy gai Kho Báu" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.FireJet, localPos = GridToLocal(22.2f, 3.8f), phaseOffset = 0.0f, damage = 18, trapName = "Bẫy lửa Kho Báu" },
            // North & South Side Flank Spikes
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(10.0f, 13.8f), phaseOffset = 0.5f, damage = 14, trapName = "Bẫy gai hành lang" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.Spike, localPos = GridToLocal(17.0f, 13.8f), phaseOffset = 1.8f, damage = 14, trapName = "Bẫy gai hành lang" },
            // Skull Pressure Plates (instant danger when stepped on!)
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(9.2f, 8.5f),  damage = 16, trapName = "Bẫy đá sọ người" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(13.5f, 11.4f), damage = 16, trapName = "Bẫy đá sọ người" },
            new PyramidTrapSystem25D.TrapDef { type = PyramidTrapSystem25D.TrapType.PressurePlate, localPos = GridToLocal(18.6f, 8.5f),  damage = 16, trapName = "Bẫy đá sọ người" },
        };
        traps.SetupTraps(root.transform, defs, spriteMaterial, sortScale);

        _boundsBuilt = false;
        EnsureBounds();
    }

    private void EnsureBounds()
    {
        if (_boundsBuilt) return;
        _blockedRects.Clear();

        _blockedRects.Add(new Rect(12.1f, 1.0f, 2.8f, 2.4f)); // Sun Altar

        Vector2[] pillars =
        {
            new Vector2(7.5f, 5.2f),  new Vector2(19.5f, 5.2f),
            new Vector2(7.5f, 12.2f), new Vector2(19.5f, 12.2f),
            new Vector2(22.5f, 5.6f), new Vector2(22.5f, 11.8f),
        };
        for (int i = 0; i < pillars.Length; i++)
            _blockedRects.Add(new Rect(pillars[i].x - 0.65f, pillars[i].y - 0.65f, 1.3f, 1.3f));

        Vector2[] jaguars =
        {
            new Vector2(9.8f, 2.8f),  new Vector2(17.2f, 2.8f),
            new Vector2(9.8f, 14.8f), new Vector2(17.2f, 14.8f),
        };
        for (int i = 0; i < jaguars.Length; i++)
            _blockedRects.Add(new Rect(jaguars[i].x - 0.8f, jaguars[i].y - 0.75f, 1.6f, 1.5f));

        Vector2[] chests =
        {
            new Vector2(3.2f, 2.2f),  new Vector2(3.2f, 15.0f),
            new Vector2(23.4f, 2.4f), new Vector2(23.6f, 8.6f),
        };
        for (int i = 0; i < chests.Length; i++)
            _blockedRects.Add(new Rect(chests[i].x - 0.75f, chests[i].y - 0.75f, 1.5f, 1.5f));

        Vector2[] urns =
        {
            new Vector2(6.2f, 1.8f),  new Vector2(20.6f, 1.8f),
            new Vector2(6.2f, 15.4f), new Vector2(22.8f, 14.8f),
        };
        for (int i = 0; i < urns.Length; i++)
            _blockedRects.Add(new Rect(urns[i].x - 0.7f, urns[i].y - 0.7f, 1.4f, 1.4f));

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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order, bool flipX = false)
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
        sr.flipX = flipX;
        return go;
    }

    private void PlaceWall(string n, Transform p, Sprite s, float gx, float gy, int bias = 0, bool flipX = false)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, 1f, -Mathf.RoundToInt(pos.y * sortScale) + bias, flipX);
    }

    private void PlaceProp(string n, Transform p, Sprite s, float gx, float gy, float sc, bool flipX = false)
    {
        Vector2 pos = GridToLocal(gx, gy);
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale), flipX);
    }
}
