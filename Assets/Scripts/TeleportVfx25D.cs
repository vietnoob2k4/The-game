using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cinematic Teleportation VFX Engine ("Hiệu ứng dịch chuyển").
/// Plays a 3-stage warp sequence whenever teleporting via Teleport Pillars, Perona's Fantasia
/// crossing, or Demon Realm portals:
///   1) Departure: rotating arcane rune circle underfoot, rising luminous energy beam,
///      spiraling sparkle motes, and bright player shimmer + gentle vertical stretch.
///   2) Warp Veil: radial glowing arcane vortex overlay with central rotating seal ring.
///   3) Arrival: sky-beam flash, expanding shockwave ring underfoot, outward sparkle burst,
///      and smooth player materialization back to the destination's exact scale.
/// Zero prefab/scene dependencies — builds crisp procedural textures on demand.
/// </summary>
[DisallowMultipleComponent]
public class TeleportVfx25D : MonoBehaviour
{
    public enum Theme
    {
        ArcaneCyan = 0,
        AbyssCrimson = 1
    }

    private struct SparkMote
    {
        public float angle;
        public float radius;
        public float speed;
        public float height;
        public float riseSpeed;
        public float size;
        public float life;
        public float maxLife;
        public bool isGold;
    }

    public static TeleportVfx25D Instance { get; private set; }

    private bool _active;
    private Theme _theme;
    private float _phaseTime;
    private float _phaseDur;
    private int _stage; // 0=idle, 1=departure, 2=arrival
    private float _veilAlpha;
    private float _veilSpin;
    private Vector3 _effectWorldPos;

    private readonly List<SparkMote> _motes = new List<SparkMote>(32);

    private Texture2D _texRuneCyan;
    private Texture2D _texRuneCrimson;
    private Texture2D _texBeamCyan;
    private Texture2D _texBeamCrimson;
    private Texture2D _texRingCyan;
    private Texture2D _texRingCrimson;
    private Texture2D _texGlowDotWhite;
    private Texture2D _texGlowDotGold;
    private Texture2D _texGlowDotCyan;
    private Texture2D _texGlowDotCrimson;
    private Texture2D _texVortexCyan;
    private Texture2D _texVortexCrimson;

    private Camera _cam;

    public static TeleportVfx25D EnsureInstance()
    {
        if (Instance != null) return Instance;
        TeleportVfx25D existing = FindAnyObjectByType<TeleportVfx25D>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("TeleportVfx25D");
        Instance = go.AddComponent<TeleportVfx25D>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() => EnsureInstance();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildTextures();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DestroyTex(_texRuneCyan); DestroyTex(_texRuneCrimson);
        DestroyTex(_texBeamCyan); DestroyTex(_texBeamCrimson);
        DestroyTex(_texRingCyan); DestroyTex(_texRingCrimson);
        DestroyTex(_texGlowDotWhite); DestroyTex(_texGlowDotGold);
        DestroyTex(_texGlowDotCyan); DestroyTex(_texGlowDotCrimson);
        DestroyTex(_texVortexCyan); DestroyTex(_texVortexCrimson);
    }

    /// <summary>
    /// Full cinematic warp coroutine wrapping SwapToZoneImmediate cleanly.
    /// Guarantees exact restoration of the destination zone's player scale & color.
    /// </summary>
    public IEnumerator PlayTeleportSequence(
        Transform playerTransform,
        Theme theme,
        Action onSwapZone,
        Action onFinished = null,
        float departDuration = 0.42f,
        float holdDuration = 0.12f,
        float arriveDuration = 0.60f)
    {
        _active = true;
        _theme = theme;
        _veilSpin = 0f;

        SpriteRenderer playerSr = playerTransform != null ? playerTransform.GetComponentInChildren<SpriteRenderer>() : null;
        Color origColor = playerSr != null ? playerSr.color : Color.white;
        Vector3 departBaseScale = playerTransform != null ? playerTransform.localScale : Vector3.one;

        // ---------- STAGE 1: DEPARTURE ----------
        _stage = 1;
        GameAudioManager25D.PlayTeleport();
        _phaseDur = Mathf.Max(0.20f, departDuration);
        _phaseTime = 0f;
        _effectWorldPos = playerTransform != null ? playerTransform.position : Vector3.zero;
        SpawnMotes(22, inward: true);

        Color glowTint = theme == Theme.AbyssCrimson
            ? new Color(1.0f, 0.50f, 0.72f, 1.0f)
            : new Color(0.72f, 0.98f, 1.0f, 1.0f);

        while (_phaseTime < _phaseDur)
        {
            float dt = Time.deltaTime;
            _phaseTime += dt;
            _veilSpin += dt * 210f;
            float t = Mathf.Clamp01(_phaseTime / _phaseDur);
            float ease = t * t;
            _veilAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.35f) / 0.65f));

            if (playerTransform != null)
            {
                _effectWorldPos = playerTransform.position;
                // Subtle ascending stretch right before disappearing into the pillar of light
                float sx = Mathf.Lerp(1f, 0.72f, ease);
                float sy = Mathf.Lerp(1f, 1.28f, ease);
                playerTransform.localScale = new Vector3(departBaseScale.x * sx, departBaseScale.y * sy, departBaseScale.z);
            }
            if (playerSr != null)
            {
                Color c = Color.Lerp(origColor, glowTint, Mathf.Clamp01(t * 1.4f));
                c.a = Mathf.Lerp(origColor.a, 0.12f, ease);
                playerSr.color = c;
            }
            StepMotes(dt);
            yield return null;
        }

        _veilAlpha = 1f;

        // ---------- SWAP ZONE AT PEAK BLOOM ----------
        onSwapZone?.Invoke();
        yield return null; // allow camera snap & sprite update

        Vector3 arriveBaseScale = playerTransform != null ? playerTransform.localScale : departBaseScale;
        if (playerSr == null && playerTransform != null)
            playerSr = playerTransform.GetComponentInChildren<SpriteRenderer>();

        if (holdDuration > 0f)
        {
            float ht = 0f;
            while (ht < holdDuration)
            {
                float dt = Time.deltaTime;
                ht += dt;
                _veilSpin += dt * 320f;
                yield return null;
            }
        }

        // ---------- STAGE 2: ARRIVAL ----------
        _stage = 2;
        _phaseDur = Mathf.Max(0.28f, arriveDuration);
        _phaseTime = 0f;
        _effectWorldPos = playerTransform != null ? playerTransform.position : Vector3.zero;
        SpawnMotes(26, inward: false);

        while (_phaseTime < _phaseDur)
        {
            float dt = Time.deltaTime;
            _phaseTime += dt;
            _veilSpin += dt * 160f;
            float t = Mathf.Clamp01(_phaseTime / _phaseDur);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            _veilAlpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.55f)));

            if (playerTransform != null)
            {
                _effectWorldPos = playerTransform.position;
                float sx = Mathf.Lerp(0.76f, 1f, easeOut);
                float sy = Mathf.Lerp(1.24f, 1f, easeOut);
                playerTransform.localScale = new Vector3(arriveBaseScale.x * sx, arriveBaseScale.y * sy, arriveBaseScale.z);
            }
            if (playerSr != null)
            {
                Color c = Color.Lerp(glowTint, Color.white, easeOut);
                c.a = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(t * 2.2f));
                playerSr.color = c;
            }
            StepMotes(dt);
            yield return null;
        }

        if (playerTransform != null) playerTransform.localScale = arriveBaseScale;
        if (playerSr != null) playerSr.color = Color.white;

        _veilAlpha = 0f;
        _stage = 0;
        _active = false;
        _motes.Clear();
        onFinished?.Invoke();
    }

    public void CancelAndReset(Transform playerTransform = null)
    {
        _active = false;
        _veilAlpha = 0f;
        _stage = 0;
        _motes.Clear();
        if (playerTransform != null)
        {
            SpriteRenderer sr = playerTransform.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = Color.white;
        }
    }

    private void SpawnMotes(int count, bool inward)
    {
        _motes.Clear();
        for (int i = 0; i < count; i++)
        {
            _motes.Add(new SparkMote
            {
                angle = (Mathf.PI * 2f * i) / count + UnityEngine.Random.Range(-0.2f, 0.2f),
                radius = inward ? UnityEngine.Random.Range(46f, 88f) : UnityEngine.Random.Range(14f, 38f),
                speed = inward ? UnityEngine.Random.Range(4.2f, 6.8f) : UnityEngine.Random.Range(2.8f, 5.2f),
                height = inward ? UnityEngine.Random.Range(0f, 34f) : UnityEngine.Random.Range(4f, 54f),
                riseSpeed = inward ? UnityEngine.Random.Range(170f, 310f) : UnityEngine.Random.Range(100f, 220f),
                size = UnityEngine.Random.Range(10f, 22f),
                life = 0f,
                maxLife = UnityEngine.Random.Range(0.32f, 0.58f),
                isGold = i % 3 == 0
            });
        }
    }

    private void StepMotes(float dt)
    {
        for (int i = 0; i < _motes.Count; i++)
        {
            SparkMote m = _motes[i];
            m.life += dt;
            m.angle += m.speed * dt;
            m.height += m.riseSpeed * dt;
            if (_stage == 1) m.radius = Mathf.Max(8f, m.radius - dt * 95f);
            else m.radius += dt * 115f;
            _motes[i] = m;
        }
    }

    private void OnGUI()
    {
        if (!_active) return;

        int prevDepth = GUI.depth;
        GUI.depth = -900;

        float sw = Screen.width;
        float sh = Screen.height;
        bool isAbyss = _theme == Theme.AbyssCrimson;

        if (_cam == null || !_cam.isActiveAndEnabled) _cam = Camera.main;

        // 1. World-anchored arcane rune circle, light pillar beam, shockwave & swirling sparkles
        if (_cam != null && (_stage == 1 || _stage == 2))
        {
            Vector3 scr = _cam.WorldToScreenPoint(_effectWorldPos);
            if (scr.z > 0f)
            {
                float fx = scr.x;
                float fy = sh - scr.y;
                float t = Mathf.Clamp01(_phaseTime / Mathf.Max(0.01f, _phaseDur));
                float scalePx = Mathf.Clamp(sh / 720f, 0.65f, 2.2f);

                // Ground rune circle (squashed 2:1 isometric ellipse!)
                float runeAlpha = _stage == 1
                    ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2.5f))
                    : Mathf.Clamp01(1f - t * 1.15f);
                float runeRadius = (_stage == 1 ? Mathf.Lerp(26f, 92f, Mathf.Sqrt(t)) : Mathf.Lerp(78f, 132f, t)) * scalePx;

                Color prev = GUI.color;
                Matrix4x4 saveMat = GUI.matrix;
                GUI.color = new Color(1f, 1f, 1f, runeAlpha * 0.92f);
                GUIUtility.ScaleAroundPivot(new Vector2(1f, 0.50f), new Vector2(fx, fy));
                GUIUtility.RotateAroundPivot(_veilSpin * 0.85f, new Vector2(fx, fy));
                GUI.DrawTexture(new Rect(fx - runeRadius, fy - runeRadius, runeRadius * 2f, runeRadius * 2f),
                    isAbyss ? _texRuneCrimson : _texRuneCyan);
                GUI.matrix = saveMat;

                // Arrival expanding shockwave ring
                if (_stage == 2)
                {
                    float ringR = Mathf.Lerp(28f, 220f, 1f - Mathf.Pow(1f - t, 2f)) * scalePx;
                    float ringA = Mathf.Clamp01(1f - t) * 0.95f;
                    GUI.color = new Color(1f, 1f, 1f, ringA);
                    GUIUtility.ScaleAroundPivot(new Vector2(1f, 0.50f), new Vector2(fx, fy));
                    GUI.DrawTexture(new Rect(fx - ringR, fy - ringR, ringR * 2f, ringR * 2f),
                        isAbyss ? _texRingCrimson : _texRingCyan);
                    GUI.matrix = saveMat;
                }

                // Vertical energy light pillar beam
                float beamA = _stage == 1
                    ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2.1f))
                    : Mathf.Pow(1f - t, 1.35f);
                float beamW = (_stage == 1 ? Mathf.Lerp(26f, 108f, t) : Mathf.Lerp(138f, 28f, t)) * scalePx;
                float beamH = sh * 1.15f;
                GUI.color = new Color(1f, 1f, 1f, beamA * 0.88f);
                GUI.DrawTexture(new Rect(fx - beamW * 0.5f, fy - beamH + 18f * scalePx, beamW, beamH),
                    isAbyss ? _texBeamCrimson : _texBeamCyan);

                // Swirling upward/outward sparkle motes
                Texture2D mainDot = isAbyss ? _texGlowDotCrimson : _texGlowDotCyan;
                for (int i = 0; i < _motes.Count; i++)
                {
                    SparkMote m = _motes[i];
                    float lt = Mathf.Clamp01(m.life / m.maxLife);
                    float ma = Mathf.Sin(lt * Mathf.PI);
                    if (ma <= 0.02f) continue;
                    float mx = fx + Mathf.Cos(m.angle) * m.radius * scalePx;
                    float my = fy - m.height * scalePx + Mathf.Sin(m.angle) * m.radius * 0.25f * scalePx;
                    float sz = m.size * scalePx * (0.7f + 0.5f * ma);
                    GUI.color = new Color(1f, 1f, 1f, ma * 0.95f);
                    GUI.DrawTexture(new Rect(mx - sz * 0.5f, my - sz * 0.5f, sz, sz),
                        m.isGold ? _texGlowDotGold : (i % 2 == 0 ? _texGlowDotWhite : mainDot));
                }

                GUI.color = prev;
            }
        }

        // 2. Full-screen Radial Arcane Vortex Veil with rotating central seal
        if (_veilAlpha > 0.004f)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, _veilAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), isAbyss ? _texVortexCrimson : _texVortexCyan, ScaleMode.StretchToFill);

            float sealR = Mathf.Min(sw, sh) * (0.20f + 0.14f * _veilAlpha);
            Matrix4x4 saveMat = GUI.matrix;
            GUI.color = new Color(1f, 1f, 1f, _veilAlpha * 0.55f);
            GUIUtility.RotateAroundPivot(-_veilSpin * 0.65f, new Vector2(sw * 0.5f, sh * 0.5f));
            GUI.DrawTexture(new Rect(sw * 0.5f - sealR, sh * 0.5f - sealR, sealR * 2f, sealR * 2f),
                isAbyss ? _texRuneCrimson : _texRuneCyan);
            GUI.matrix = saveMat;
            GUI.color = prev;
        }

        GUI.depth = prevDepth;
    }

    private void BuildTextures()
    {
        _texRuneCyan = MakeRuneCircle(256, new Color(0.46f, 0.96f, 1f, 1f), new Color(1f, 0.90f, 0.52f, 0.92f));
        _texRuneCrimson = MakeRuneCircle(256, new Color(1f, 0.34f, 0.58f, 1f), new Color(1f, 0.78f, 0.34f, 0.92f));
        _texBeamCyan = MakeVerticalBeam(128, new Color(0.32f, 0.90f, 1f, 1f));
        _texBeamCrimson = MakeVerticalBeam(128, new Color(0.98f, 0.24f, 0.48f, 1f));
        _texRingCyan = MakeShockRing(192, new Color(0.56f, 0.96f, 1f, 1f));
        _texRingCrimson = MakeShockRing(192, new Color(1f, 0.40f, 0.64f, 1f));
        _texGlowDotWhite = MakeGlowDot(32, new Color(1f, 1f, 1f, 1f));
        _texGlowDotGold = MakeGlowDot(32, new Color(1f, 0.88f, 0.42f, 1f));
        _texGlowDotCyan = MakeGlowDot(32, new Color(0.36f, 0.94f, 1f, 1f));
        _texGlowDotCrimson = MakeGlowDot(32, new Color(1f, 0.34f, 0.56f, 1f));
        _texVortexCyan = MakeVortexVeil(128, new Color(0.84f, 0.99f, 1f, 1f), new Color(0.14f, 0.58f, 0.86f, 1f), new Color(0.05f, 0.14f, 0.28f, 1f));
        _texVortexCrimson = MakeVortexVeil(128, new Color(1f, 0.82f, 0.88f, 1f), new Color(0.68f, 0.10f, 0.28f, 1f), new Color(0.14f, 0.02f, 0.08f, 1f));
    }

    private static Texture2D MakeRuneCircle(int sz, Color main, Color accent)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1f) { tex.SetPixel(x, y, Color.clear); continue; }

                float ang = Mathf.Atan2(dy, dx);
                float a = 0f;
                Color col = main;

                // Soft glowing inner magic disc
                if (r < 0.88f) a += (1f - r / 0.88f) * 0.18f;
                // Concentric rune rings
                if (Mathf.Abs(r - 0.92f) < 0.028f) a = Mathf.Max(a, 1f - Mathf.Abs(r - 0.92f) / 0.028f);
                if (Mathf.Abs(r - 0.72f) < 0.020f) a = Mathf.Max(a, 0.92f * (1f - Mathf.Abs(r - 0.72f) / 0.020f));
                if (Mathf.Abs(r - 0.42f) < 0.022f) { a = Mathf.Max(a, 0.95f * (1f - Mathf.Abs(r - 0.42f) / 0.022f)); col = accent; }

                // 12 radial rune tick marks between rings
                float seg = Mathf.Abs(Mathf.Sin(ang * 6f));
                if (r > 0.74f && r < 0.90f && seg < 0.12f)
                {
                    a = Mathf.Max(a, 0.85f);
                    col = accent;
                }

                // 6-point hexagram star rays inscribed inside r=0.72
                if (r < 0.72f)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        float rot = k * (Mathf.PI / 3f);
                        float lx = dx * Mathf.Cos(rot) - dy * Mathf.Sin(rot);
                        float ly = dx * Mathf.Sin(rot) + dy * Mathf.Cos(rot);
                        // Distance to inscribed equilateral triangle edges
                        float dTri = Mathf.Max(Mathf.Abs(lx) * 0.866f + ly * 0.5f, -ly) - 0.36f;
                        if (Mathf.Abs(dTri) < 0.022f)
                        {
                            a = Mathf.Max(a, 0.88f * (1f - Mathf.Abs(dTri) / 0.022f));
                            col = k == 0 ? main : accent;
                        }
                    }
                }

                tex.SetPixel(x, y, new Color(col.r, col.g, col.b, Mathf.Clamp01(a)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeVerticalBeam(int sz, Color tint)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            float v = y / (float)(sz - 1); // 0=bottom, 1=top
            float vFade = Mathf.Clamp01(v / 0.08f) * Mathf.Clamp01((1f - v) / 0.35f);
            for (int x = 0; x < sz; x++)
            {
                float u = Mathf.Abs((x / (float)(sz - 1)) * 2f - 1f);
                float core = Mathf.Exp(-u * u * 18f);
                float halo = Mathf.Exp(-u * u * 3.8f) * 0.65f;
                float a = Mathf.Clamp01((core + halo) * vFade);
                Color col = Color.Lerp(tint, Color.white, Mathf.Clamp01(core * 0.9f));
                col.a = a;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeShockRing(int sz, Color tint)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float d = Mathf.Abs(r - 0.84f);
                if (d > 0.14f) tex.SetPixel(x, y, Color.clear);
                else
                {
                    float a = Mathf.Pow(1f - d / 0.14f, 1.6f);
                    Color col = Color.Lerp(tint, Color.white, a * 0.65f);
                    col.a = a;
                    tex.SetPixel(x, y, col);
                }
            }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeGlowDot(int sz, Color tint)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                if (d >= 1f) tex.SetPixel(x, y, Color.clear);
                else
                {
                    float a = Mathf.Pow(1f - d, 1.9f);
                    Color col = Color.Lerp(tint, Color.white, Mathf.Clamp01((1f - d) * 0.7f));
                    col.a = a;
                    tex.SetPixel(x, y, col);
                }
            }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeVortexVeil(int sz, Color core, Color mid, Color edge)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / (c * 1.18f);
                Color col = r < 0.45f
                    ? Color.Lerp(core, mid, r / 0.45f)
                    : Color.Lerp(mid, edge, Mathf.Clamp01((r - 0.45f) / 0.55f));
                col.a = 1f;
                tex.SetPixel(x, y, col);
            }
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
