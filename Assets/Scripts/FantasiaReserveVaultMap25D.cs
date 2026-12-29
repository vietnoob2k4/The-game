using UnityEngine;

/// <summary>
/// Clean, spacious 88x88 floating marble gallery hall ("Điện Lưu Trữ / Kho Nhân Vật")
/// reachable EXCLUSIVELY via Teleport Pillars (no walking doors from any other map).
/// Designed with 4 wide color-coded marble showcase bays in the center (offset +12 from the 64x64 core)
/// surrounded by expansive outer white marble wings for 150+ reserve NPCs:
///   - North Bay (violet):  gx 28..60, gy 20..32
///   - West Bay  (blue):    gx 20..38, gy 36..56
///   - East Bay  (gold):    gx 50..68, gy 36..56
///   - South Bay (jade):    gx 28..60, gy 59..68
/// </summary>
[DisallowMultipleComponent]
public class FantasiaReserveVaultMap25D : MonoBehaviour, IWalkableMap25D
{
    [Header("Map Size")]
    [SerializeField, Min(40)] private int mapWidth = 88;
    [SerializeField, Min(40)] private int mapHeight = 88;

    [Header("Tile Spacing (2:1 Isometric)")]
    [SerializeField] private float tileStepX = 0.94f;
    [SerializeField] private float tileStepY = 0.47f;
    [SerializeField] private float sortScale = 100f;

    [Header("Marble Gallery Tiles")]
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Sprite floorMainSprite;
    [SerializeField] private Sprite bayBlueSprite;
    [SerializeField] private Sprite bayGoldSprite;
    [SerializeField] private Sprite bayJadeSprite;
    [SerializeField] private Sprite bayVioletSprite;

    [Header("Minimal Perimeter Props")]
    [SerializeField] private Sprite crystalSprite;
    [SerializeField] private Sprite lanternSprite;
    [SerializeField] private Sprite benchSprite;
    [SerializeField] private Sprite urnSprite;
    [SerializeField] private Sprite fountainSprite;

    [Header("Key Coordinates")]
    [SerializeField] private Vector2 pillarGrid = new Vector2(44f, 62.0f);
    [SerializeField] private Vector2 spawnGrid = new Vector2(44f, 64.0f);

    private const string GeneratedContainerName = "GeneratedReserveVault";
    private const string ExtraManifestResourcePath = "FantasiaReserveVault/extra_vault_manifest";
    private bool _extraNpcsSpawned;

    [System.Serializable]
    private class ExtraVaultNpcEntry
    {
        public string objectName;
        public string displayName;
        public string resourcePath;
        public float gridX;
        public float gridY;
        public float scale = 0.42f;
        public string[] dialogueLines;
    }

    [System.Serializable]
    private class ExtraVaultNpcManifest
    {
        public ExtraVaultNpcEntry[] npcs;
    }

    public int MapWidth => mapWidth;
    public int MapHeight => mapHeight;
    public Vector2 PillarLocalPosition => GridToLocal(pillarGrid.x, pillarGrid.y);
    public Vector2 SpawnLocalPosition => GridToLocal(spawnGrid.x, spawnGrid.y);

    private void EnsureGenerated()
    {
        if (transform.Find(GeneratedContainerName) == null)
        {
            BuildVault();
        }
    }

    private void Awake()
    {
        EnsureGenerated();
        EnsureExtraVaultNPCs();
    }

    public void EnsureExtraVaultNPCs()
    {
        if (_extraNpcsSpawned) return;
        _extraNpcsSpawned = true;

        TextAsset manifestAsset = Resources.Load<TextAsset>(ExtraManifestResourcePath);
        if (manifestAsset == null || string.IsNullOrEmpty(manifestAsset.text)) return;

        ExtraVaultNpcManifest manifest = JsonUtility.FromJson<ExtraVaultNpcManifest>(manifestAsset.text);
        if (manifest == null || manifest.npcs == null || manifest.npcs.Length == 0) return;

        PlayerInventoryStatus25D inv = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        GameHUD25D hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        Transform playerTf = null;
        PlayerController25D pc = FindAnyObjectByType<PlayerController25D>(FindObjectsInactive.Include);
        if (pc != null) playerTf = pc.transform;

        Material mat = spriteMaterial;
        if (mat == null)
        {
            SpriteRenderer sampleSr = GetComponentInChildren<SpriteRenderer>(true);
            if (sampleSr != null) mat = sampleSr.sharedMaterial;
        }

        const int cols = 8;
        const int rows = 4;
        const float ppu = 120f;
        const float bottomPadPx = 6f;

        for (int i = 0; i < manifest.npcs.Length; i++)
        {
            ExtraVaultNpcEntry e = manifest.npcs[i];
            if (e == null || string.IsNullOrEmpty(e.objectName) || string.IsNullOrEmpty(e.resourcePath))
                continue;
            if (transform.Find(e.objectName) != null)
                continue;

            Texture2D tex = Resources.Load<Texture2D>(e.resourcePath);
            if (tex == null)
            {
                Debug.LogWarning($"[FantasiaReserveVaultMap25D] Missing texture at Resources/{e.resourcePath}");
                continue;
            }

            int cw = tex.width / cols;
            int ch = tex.height / rows;
            Vector2 pivot = new Vector2(0.5f, bottomPadPx / ch);

            // Raw sheet row order (top-to-bottom): 0=SE, 1=SW, 2=NE, 3=NW.
            // Unity Texture2D rect origin is bottom-left.
            Sprite[] walkSE = new Sprite[cols];
            Sprite[] walkSW = new Sprite[cols];
            Sprite[] walkNE = new Sprite[cols];
            Sprite[] walkNW = new Sprite[cols];
            for (int c = 0; c < cols; c++)
            {
                walkSE[c] = Sprite.Create(tex, new Rect(c * cw, ch * 3, cw, ch), pivot, ppu);
                walkSW[c] = Sprite.Create(tex, new Rect(c * cw, ch * 2, cw, ch), pivot, ppu);
                walkNE[c] = Sprite.Create(tex, new Rect(c * cw, ch * 1, cw, ch), pivot, ppu);
                walkNW[c] = Sprite.Create(tex, new Rect(c * cw, 0, cw, ch), pivot, ppu);
            }
            Sprite sSE = walkSE[0];
            Sprite sSW = walkSW[0];
            Sprite sNE = walkNE[0];
            Sprite sNW = walkNW[0];

            GameObject go = new GameObject(e.objectName);
            go.transform.SetParent(transform, false);
            Vector2 localPos = GridToLocal(e.gridX, e.gridY);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            float sc = e.scale > 0.05f ? e.scale : 0.42f;
            go.transform.localScale = new Vector3(sc, sc, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sSE;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = -Mathf.RoundToInt(localPos.y * sortScale);

            NeighborNPC25D npc = go.AddComponent<NeighborNPC25D>();
            string[] lines = (e.dialogueLines != null && e.dialogueLines.Length > 0)
                ? e.dialogueLines
                : new[] { $"{e.displayName}: Xin chào! Tôi đang nghỉ ngơi tại Điện Lưu Trữ." };
            npc.ConfigureTalkNpc(
                sr, playerTf, inv, hud,
                e.displayName,
                sSE, sSW, sNE, sNW,
                lines,
                NeighborNPC25D.DefaultFacing.SE,
                0.95f);
            npc.SetArchiveWalkFrames(walkSE, walkSW, walkNE, walkNW);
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

    public void BuildVault()
    {
        Transform existing = transform.Find(GeneratedContainerName);
        if (existing != null)
        {
            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }

        if (floorMainSprite == null)
        {
            Debug.LogWarning("[FantasiaReserveVaultMap25D] Missing floorMainSprite.");
            return;
        }

        GameObject root = new GameObject(GeneratedContainerName);
        root.transform.SetParent(transform, false);
        Transform terrain = new GameObject("Terrain").transform;
        terrain.SetParent(root.transform, false);
        Transform props = new GameObject("PerimeterProps").transform;
        props.SetParent(root.transform, false);

        // 1. Lay wide luminous 88x88 alabaster floor with 4 centered color-coded display bays (shifted +12)
        const int off = 12;
        for (int sum = 0; sum <= (mapWidth - 1) + (mapHeight - 1); sum++)
        {
            int sx = Mathf.Max(0, sum - (mapHeight - 1));
            int ex = Mathf.Min(mapWidth - 1, sum);
            for (int gx = sx; gx <= ex; gx++)
            {
                int gy = sum - gx;
                Vector2 pos = GridToLocal(gx, gy);
                int order = -20000 + sum * 2;

                bool inNorthViolet = gx >= 16 + off && gx <= 48 + off && gy >= 8 + off && gy <= 20 + off;
                bool inWestBlue = gx >= 8 + off && gx <= 26 + off && gy >= 24 + off && gy <= 44 + off;
                bool inEastGold = gx >= 38 + off && gx <= 56 + off && gy >= 24 + off && gy <= 44 + off;
                bool inSouthJade = gx >= 16 + off && gx <= 48 + off && gy >= 47 + off && gy <= 56 + off;

                Sprite tile = floorMainSprite;
                if (inNorthViolet && bayVioletSprite != null) tile = bayVioletSprite;
                else if (inWestBlue && bayBlueSprite != null) tile = bayBlueSprite;
                else if (inEastGold && bayGoldSprite != null) tile = bayGoldSprite;
                else if (inSouthJade && bayJadeSprite != null) tile = bayJadeSprite;

                CreateSprite($"VT_{gx}_{gy}", terrain, tile, pos, 1f, order);
            }
        }

        // 2. Center focal fountain between the 4 wide open bays
        if (fountainSprite != null)
        {
            CreateDepthSorted("Vault_Center_Fountain", props, fountainSprite, GridToLocal(32f + off, 34f + off), 0.96f);
        }

        // 3. Corner crystal markers & lanterns framing the expanded 88x88 hall perimeter
        Vector2[] cornerCrystals =
        {
            new Vector2(6f, 6f), new Vector2(82f, 6f),
            new Vector2(6f, 82f), new Vector2(82f, 82f),
            new Vector2(18f, 6f), new Vector2(70f, 6f),
            new Vector2(18f, 82f), new Vector2(70f, 82f),
        };
        if (crystalSprite != null)
        {
            for (int i = 0; i < cornerCrystals.Length; i++)
                CreateDepthSorted($"Vault_Crystal_{i + 1}", props, crystalSprite, GridToLocal(cornerCrystals[i].x, cornerCrystals[i].y), 0.88f);
        }

        if (lanternSprite != null)
        {
            Vector2[] lanterns =
            {
                new Vector2(28f + off, 48f + off), new Vector2(36f + off, 48f + off),
                new Vector2(28f + off, 22f + off), new Vector2(36f + off, 22f + off),
                new Vector2(27f + off, 34f + off), new Vector2(37f + off, 34f + off),
                new Vector2(7f + off, 24f + off), new Vector2(7f + off, 44f + off),
                new Vector2(57f + off, 24f + off), new Vector2(57f + off, 44f + off),
            };
            for (int i = 0; i < lanterns.Length; i++)
                CreateDepthSorted($"Vault_Lantern_{i + 1}", props, lanternSprite, GridToLocal(lanterns[i].x, lanterns[i].y), 0.66f);
        }

        if (benchSprite != null)
        {
            CreateDepthSorted("Vault_Bench_W", props, benchSprite, GridToLocal(29f + off, 34f + off), 0.68f);
            CreateDepthSorted("Vault_Bench_E", props, benchSprite, GridToLocal(35f + off, 34f + off), 0.68f);
        }
        if (urnSprite != null)
        {
            CreateDepthSorted("Vault_Urn_NW", props, urnSprite, GridToLocal(16f + off, 21f + off), 0.66f);
            CreateDepthSorted("Vault_Urn_NE", props, urnSprite, GridToLocal(48f + off, 21f + off), 0.66f);
            CreateDepthSorted("Vault_Urn_SW", props, urnSprite, GridToLocal(16f + off, 46f + off), 0.66f);
            CreateDepthSorted("Vault_Urn_SE", props, urnSprite, GridToLocal(48f + off, 46f + off), 0.66f);
        }
    }

    public bool IsWalkableLocal(Vector2 localPos)
    {
        Vector2 g = LocalToGrid(localPos);
        if (g.x < 3.0f || g.x > mapWidth - 3.0f || g.y < 3.0f || g.y > mapHeight - 3.0f)
            return false;
        // Avoid walking straight into the central fountain basin (center shifted to 44,46)
        if (Mathf.Abs(g.x - 44f) < 1.6f && Mathf.Abs(g.y - 46f) < 1.3f)
            return false;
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

    private GameObject CreateSprite(string n, Transform p, Sprite s, Vector2 pos, float sc, int order)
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
        return go;
    }

    private void CreateDepthSorted(string n, Transform p, Sprite s, Vector2 pos, float sc)
    {
        CreateSprite(n, p, s, pos, sc, -Mathf.RoundToInt(pos.y * sortScale));
    }
}
