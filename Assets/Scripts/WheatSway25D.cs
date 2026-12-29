using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Animates golden rice/wheat plots with a gentle continuous ambient wind frame cycle
/// and releases small fluttering golden rice grains upward when the player walks through a plot.
/// </summary>
[DisallowMultipleComponent]
public class WheatSway25D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] swayFrames;
    [SerializeField, Min(0.2f)] private float fps = 2.6f;

    [Header("Walk-Through Grain Burst")]
    [SerializeField] private bool enableWalkGrains = true;

    private float _phaseOffset;
    private float _frameTime;
    private bool _initialized;

    // Shared pooled grain emitter so all ~74 plots reuse a single tiny pool under FantasiaForestRoot.
    private const int MaxGrains = 80;
    private const float DistancePerBurst = 0.14f;
    private const float MinBurstInterval = 0.075f;

    private sealed class GrainParticle
    {
        public GameObject go;
        public SpriteRenderer sr;
        public Vector3 worldPos;
        public Vector2 vel;
        public float age;
        public float life;
        public float rot;
        public float rotSpeed;
        public float swayFreq;
        public float swayPhase;
        public float baseScale;
        public Color baseColor;
        public bool active;
    }

    private static readonly Color[] GrainPalette =
    {
        new Color(1.00f, 0.91f, 0.52f, 1f), // bright straw gold
        new Color(0.96f, 0.78f, 0.27f, 1f), // ripe golden grain
        new Color(0.90f, 0.66f, 0.14f, 1f), // honey amber
        new Color(1.00f, 0.96f, 0.72f, 1f)  // pale sunlit chaff
    };

    private static readonly List<GrainParticle> s_pool = new List<GrainParticle>(MaxGrains);
    private static Transform s_poolRoot;
    private static Texture2D s_grainTex;
    private static Sprite s_grainSprite;
    private static Transform s_playerTf;
    private static SpriteRenderer s_playerSr;
    private static Vector3 s_lastPlayerPos;
    private static bool s_hasLastPlayerPos;
    private static Vector2 s_lastMoveDir;
    private static float s_moveDistAccum;
    private static float s_lastBurstTime = -99f;
    private static int s_lastUpdateFrame = -1;
    private static int s_nextBurstFrame = -1;
    private static int s_playerSearchFrame = -999;

    public void Setup(SpriteRenderer sr, Sprite[] frames, float phase)
    {
        spriteRenderer = sr;
        swayFrames = frames;
        _phaseOffset = phase;
        _initialized = true;
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (!_initialized && Mathf.Approximately(_phaseOffset, 0f))
        {
            Vector3 p = transform.localPosition;
            _phaseOffset = p.x * 0.65f + p.y * 0.45f;
        }
        _initialized = true;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // 1. Ambient wind sway cycle
        if (spriteRenderer != null && swayFrames != null && swayFrames.Length >= 2)
        {
            _frameTime += dt * fps;
            int idx = Mathf.FloorToInt(_frameTime + _phaseOffset) % swayFrames.Length;
            if (idx < 0) idx += swayFrames.Length;

            Sprite s = swayFrames[idx];
            if (s != null && spriteRenderer.sprite != s)
            {
                spriteRenderer.sprite = s;
            }
        }

        // 2. Shared player tracking & grain physics (runs once per frame)
        if (!enableWalkGrains || spriteRenderer == null) return;

        int frame = Time.frameCount;
        if (s_lastUpdateFrame != frame)
        {
            s_lastUpdateFrame = frame;
            TickSharedPool(dt, frame);
        }

        // 3. Emit tiny fluttering grains when player walks inside this plot's isometric ellipse
        if (s_playerTf == null || !s_playerTf.gameObject.activeInHierarchy) return;
        if (s_nextBurstFrame == frame) return;
        if (s_moveDistAccum < DistancePerBurst || (Time.time - s_lastBurstTime) < MinBurstInterval) return;

        Vector3 pp = s_playerTf.position;
        Bounds b = spriteRenderer.bounds;
        float rx = b.extents.x * 0.78f;
        float ry = b.extents.y * 0.68f;
        if (rx <= 0.05f || ry <= 0.05f) return;

        float dx = (pp.x - b.center.x) / rx;
        float dy = (pp.y - b.center.y) / ry;
        if (dx * dx + dy * dy <= 1.0f)
        {
            s_nextBurstFrame = frame;
            s_moveDistAccum = 0f;
            s_lastBurstTime = Time.time;

            Transform mapRoot = transform.parent != null && transform.parent.parent != null
                ? transform.parent.parent
                : transform.parent;
            int count = Random.Range(2, 5);
            SpawnGrainBurst(mapRoot, pp, s_lastMoveDir, count);
        }
    }

    private static void TickSharedPool(float dt, int frame)
    {
        // Clean up references if Unity reloaded/changed scene
        if (s_poolRoot == null)
        {
            s_pool.Clear();
        }

        // Advance active grain particles
        for (int i = 0; i < s_pool.Count; i++)
        {
            GrainParticle g = s_pool[i];
            if (!g.active) continue;
            if (g.go == null)
            {
                g.active = false;
                continue;
            }

            g.age += dt;
            if (g.age >= g.life)
            {
                g.active = false;
                g.go.SetActive(false);
                continue;
            }

            float t = g.age / g.life;
            g.vel.y -= 1.65f * dt; // gentle gravity arc
            g.vel.x *= Mathf.Max(0f, 1f - 1.15f * dt); // slight air drag
            float swayX = Mathf.Sin(g.age * g.swayFreq + g.swayPhase) * 0.22f * dt;
            g.worldPos.x += g.vel.x * dt + swayX;
            g.worldPos.y += g.vel.y * dt;
            g.rot += g.rotSpeed * dt;

            g.go.transform.position = g.worldPos;
            g.go.transform.localRotation = Quaternion.Euler(0f, 0f, g.rot);

            float popScale = t < 0.14f ? Mathf.Lerp(0.45f, 1.0f, t / 0.14f) : 1.0f;
            g.go.transform.localScale = Vector3.one * (g.baseScale * popScale);

            float alpha = t < 0.52f ? 1f : Mathf.Clamp01(1f - (t - 0.52f) / 0.48f);
            g.sr.color = new Color(g.baseColor.r, g.baseColor.g, g.baseColor.b, alpha);
        }

        // Lazily resolve player mover & sprite renderer
        if ((s_playerTf == null || !s_playerTf.gameObject.activeInHierarchy) && frame - s_playerSearchFrame >= 20)
        {
            s_playerSearchFrame = frame;
            PlayerMover25D mover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Exclude);
            if (mover != null)
            {
                s_playerTf = mover.transform;
                s_playerSr = mover.GetComponentInChildren<SpriteRenderer>();
                s_hasLastPlayerPos = false;
            }
            else
            {
                s_playerTf = null;
                s_playerSr = null;
                s_hasLastPlayerPos = false;
            }
        }

        if (s_playerTf == null)
        {
            s_moveDistAccum = 0f;
            return;
        }

        Vector3 curPos = s_playerTf.position;
        if (!s_hasLastPlayerPos)
        {
            s_lastPlayerPos = curPos;
            s_hasLastPlayerPos = true;
            s_moveDistAccum = 0f;
            return;
        }

        Vector2 delta = new Vector2(curPos.x - s_lastPlayerPos.x, curPos.y - s_lastPlayerPos.y);
        s_lastPlayerPos = curPos;
        float dist = delta.magnitude;
        if (dist > 1.5f)
        {
            // Ignore sudden teleport/spawn jump
            s_moveDistAccum = 0f;
            return;
        }
        if (dist > 0.002f)
        {
            s_moveDistAccum = Mathf.Min(s_moveDistAccum + dist, DistancePerBurst * 2f);
            s_lastMoveDir = delta / dist;
        }
    }

    private static void EnsurePoolAndSprite(Transform mapRoot)
    {
        if (s_grainSprite == null)
        {
            s_grainTex = BuildGrainTexture();
            s_grainSprite = Sprite.Create(
                s_grainTex,
                new Rect(0f, 0f, s_grainTex.width, s_grainTex.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        if (s_poolRoot == null)
        {
            GameObject rootGo = new GameObject("WheatGrainParticles_Pool");
            if (mapRoot != null)
            {
                rootGo.transform.SetParent(mapRoot, false);
            }
            rootGo.transform.localPosition = Vector3.zero;
            rootGo.transform.localScale = Vector3.one;
            s_poolRoot = rootGo.transform;
            s_pool.Clear();
        }
        else if (mapRoot != null && s_poolRoot.parent != mapRoot)
        {
            s_poolRoot.SetParent(mapRoot, false);
            s_poolRoot.localPosition = Vector3.zero;
            s_poolRoot.localScale = Vector3.one;
        }
    }

    private static void SpawnGrainBurst(Transform mapRoot, Vector3 playerWorldPos, Vector2 moveDir, int count)
    {
        EnsurePoolAndSprite(mapRoot);

        int layerId = s_playerSr != null ? s_playerSr.sortingLayerID : 0;
        int sortOrder = s_playerSr != null ? s_playerSr.sortingOrder + 8 : 50;
        Material mat = s_playerSr != null ? s_playerSr.sharedMaterial : null;

        for (int i = 0; i < count; i++)
        {
            GrainParticle g = GetOrCreateGrain();
            if (g == null) break;

            float offX = Random.Range(-0.24f, 0.24f);
            float offY = Random.Range(0.02f, 0.22f);
            g.worldPos = new Vector3(playerWorldPos.x + offX, playerWorldPos.y + offY, 0f);
            g.vel = new Vector2(
                -moveDir.x * Random.Range(0.10f, 0.30f) + Random.Range(-0.46f, 0.46f),
                Random.Range(0.72f, 1.32f));
            g.age = 0f;
            g.life = Random.Range(0.55f, 0.92f);
            g.rot = Random.Range(0f, 360f);
            g.rotSpeed = Random.Range(-280f, 280f);
            g.swayFreq = Random.Range(7f, 12f);
            g.swayPhase = Random.Range(0f, Mathf.PI * 2f);
            g.baseScale = Random.Range(0.58f, 0.96f);
            g.baseColor = GrainPalette[Random.Range(0, GrainPalette.Length)];
            g.active = true;

            g.sr.sortingLayerID = layerId;
            g.sr.sortingOrder = sortOrder;
            if (mat != null && g.sr.sharedMaterial != mat) g.sr.sharedMaterial = mat;
            g.sr.color = g.baseColor;
            g.go.transform.position = g.worldPos;
            g.go.transform.localRotation = Quaternion.Euler(0f, 0f, g.rot);
            g.go.transform.localScale = Vector3.one * (g.baseScale * 0.45f);
            g.go.SetActive(true);
        }
    }

    private static GrainParticle GetOrCreateGrain()
    {
        for (int i = 0; i < s_pool.Count; i++)
        {
            if (!s_pool[i].active && s_pool[i].go != null) return s_pool[i];
        }
        if (s_pool.Count >= MaxGrains) return null;

        GameObject go = new GameObject("WheatGrain");
        go.transform.SetParent(s_poolRoot, true);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s_grainSprite;
        GrainParticle g = new GrainParticle { go = go, sr = sr };
        s_pool.Add(g);
        return g;
    }

    private static Texture2D BuildGrainTexture()
    {
        // Crisp tiny pointed golden rice/wheat grain (12x8 px @ 100 PPU -> ~0.07–0.11 units when scaled)
        const int w = 12;
        const int h = 8;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x - cx) / (cx - 0.1f);
                // Slightly pointed ends like a real rice seed hull
                float taper = Mathf.Lerp(1.0f, 0.35f, nx * nx);
                float ny = (y - cy) / ((cy - 0.2f) * Mathf.Max(0.2f, taper));
                float d = nx * nx + ny * ny;

                if (d > 1.0f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else if (d > 0.68f)
                {
                    tex.SetPixel(x, y, new Color(0.62f, 0.40f, 0.08f, 1f)); // warm dark husk rim
                }
                else
                {
                    float hi = (y > cy && x < cx + 2f) ? 1f : 0f;
                    Color body = Color.Lerp(new Color(0.95f, 0.78f, 0.26f, 1f), new Color(1.0f, 0.96f, 0.68f, 1f), hi * 0.75f);
                    tex.SetPixel(x, y, body);
                }
            }
        }
        tex.Apply();
        return tex;
    }
}
