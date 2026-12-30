using UnityEngine;

/// <summary>
/// Brings any static brazier, torch, bonfire, campfire, or fireplace sprite to life with
/// authentic 16-bit Pixel Art fire animation:
///   - 6-frame stepped pixel flame overlay (9-11 FPS, randomized phase so torches never sync)
///   - 3-5 rising pixel ember sparks moving in quantized pixel steps
///   - Subtle dithered pixel light halo pulsing softly around the flame
/// Zero per-frame allocations; auto-pauses when the parent map/zone is inactive.
/// </summary>
[DisallowMultipleComponent]
public class PixelFireAnimator25D : MonoBehaviour
{
    public enum FireTheme
    {
        Warm = 0,
        SoulCyan = 1,
        Emerald = 2
    }

    private struct EmberSlot
    {
        public Transform tf;
        public SpriteRenderer sr;
        public float age;
        public float life;
        public float startX;
        public float swayAmp;
        public float swayFreq;
        public float riseSpeed;
    }

    private const string ResourcePrefix = "PixelFire/";
    private static readonly Sprite[][] CachedFrames = new Sprite[3][];
    private static readonly Sprite[] CachedGlows = new Sprite[3];
    private static readonly Sprite[] CachedEmbers = new Sprite[3];

    private FireTheme _theme;
    private SpriteRenderer _hostSr;
    private SpriteRenderer _flameSr;
    private Transform _flameTf;
    private SpriteRenderer _glowSr;
    private Transform _glowTf;
    private EmberSlot[] _embers;

    private Vector2 _flameBaseLocal;
    private float _flameBaseScale = 1f;
    private float _fps = 10f;
    private float _timer;
    private int _frameIdx;
    private float _glowPhase;
    private bool _initialized;

    public void Configure(FireTheme theme, float sizeScale = 1.0f, Vector2? customOffset = null, int emberCount = 3)
    {
        if (_initialized) return;
        _theme = theme;
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null || _hostSr.sprite == null) return;

        EnsureThemeSpritesLoaded(theme);
        int tIdx = (int)theme;
        Sprite[] frames = CachedFrames[tIdx];
        if (frames == null || frames.Length == 0 || frames[0] == null) return;

        // Deterministic per-instance seed so neighboring torches flicker organically out of sync
        int seed = Mathf.Abs(gameObject.name.GetHashCode() ^ Mathf.RoundToInt(transform.localPosition.x * 131f + transform.localPosition.y * 257f));
        System.Random rng = new System.Random(seed);

        _fps = 9.0f + (float)rng.NextDouble() * 2.4f;
        _frameIdx = rng.Next(frames.Length);
        _timer = (float)rng.NextDouble() * 0.1f;
        _glowPhase = (float)rng.NextDouble() * Mathf.PI * 2f;

        // Auto-anchor flame right at the top bowl/wick of the host sprite
        Bounds sb = _hostSr.sprite.bounds;
        if (customOffset.HasValue)
        {
            _flameBaseLocal = customOffset.Value;
        }
        else
        {
            // Most braziers/torches have their fire bowl in the upper 62%-76% of sprite height
            float yAnchor = sb.min.y + sb.size.y * 0.62f;
            _flameBaseLocal = new Vector2(sb.center.x, yAnchor);
        }

        // Scale flame proportionally to host sprite width so small torches & huge bonfires both look natural
        float autoScale = Mathf.Clamp(sb.size.x * 0.86f, 0.55f, 1.45f) * sizeScale;
        _flameBaseScale = autoScale;

        Material mat = _hostSr.sharedMaterial;

        // 1. Stepped pixel glow halo behind/around flame
        Sprite glowSp = CachedGlows[tIdx];
        if (glowSp != null)
        {
            GameObject glowGo = new GameObject("_PixelFireGlow");
            glowGo.transform.SetParent(transform, false);
            _glowTf = glowGo.transform;
            _glowTf.localPosition = new Vector3(_flameBaseLocal.x, _flameBaseLocal.y + 0.18f * autoScale, 0f);
            _glowTf.localScale = Vector3.one * (autoScale * 2.1f);
            _glowSr = glowGo.AddComponent<SpriteRenderer>();
            _glowSr.sprite = glowSp;
            if (mat != null) _glowSr.sharedMaterial = mat;
            _glowSr.sortingLayerID = _hostSr.sortingLayerID;
            _glowSr.sortingOrder = _hostSr.sortingOrder + 1;
            _glowSr.color = new Color(1f, 1f, 1f, 0.36f);
        }

        // 2. Animated 6-frame 16-bit pixel flame sprite
        GameObject flameGo = new GameObject("_PixelFireFlame");
        flameGo.transform.SetParent(transform, false);
        _flameTf = flameGo.transform;
        _flameTf.localPosition = new Vector3(_flameBaseLocal.x, _flameBaseLocal.y, 0f);
        _flameTf.localScale = Vector3.one * autoScale;
        _flameSr = flameGo.AddComponent<SpriteRenderer>();
        _flameSr.sprite = frames[_frameIdx];
        if (mat != null) _flameSr.sharedMaterial = mat;
        _flameSr.sortingLayerID = _hostSr.sortingLayerID;
        _flameSr.sortingOrder = _hostSr.sortingOrder + 2;

        // 3. Rising pixel ember sparks
        Sprite emberSp = CachedEmbers[tIdx];
        int count = Mathf.Clamp(emberCount, 2, 6);
        _embers = new EmberSlot[count];
        for (int i = 0; i < count; i++)
        {
            GameObject eGo = new GameObject($"_PixelEmber_{i}");
            eGo.transform.SetParent(transform, false);
            SpriteRenderer eSr = eGo.AddComponent<SpriteRenderer>();
            eSr.sprite = emberSp;
            if (mat != null) eSr.sharedMaterial = mat;
            eSr.sortingLayerID = _hostSr.sortingLayerID;
            eSr.sortingOrder = _hostSr.sortingOrder + 3;
            float life = 0.75f + (float)rng.NextDouble() * 0.65f;
            _embers[i] = new EmberSlot
            {
                tf = eGo.transform,
                sr = eSr,
                age = (float)rng.NextDouble() * life,
                life = life,
                startX = ((float)rng.NextDouble() - 0.5f) * 0.28f * autoScale,
                swayAmp = (0.06f + (float)rng.NextDouble() * 0.08f) * autoScale,
                swayFreq = 3.2f + (float)rng.NextDouble() * 2.6f,
                riseSpeed = (0.48f + (float)rng.NextDouble() * 0.34f) * autoScale,
            };
        }

        _initialized = true;
    }

    private void Update()
    {
        if (!_initialized || _flameSr == null || _hostSr == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        int tIdx = (int)_theme;
        Sprite[] frames = CachedFrames[tIdx];
        if (frames == null || frames.Length == 0) return;

        // Keep sorting order synced if host depth-sort changes
        int baseOrder = _hostSr.sortingOrder;
        if (_glowSr != null) _glowSr.sortingOrder = baseOrder + 1;
        _flameSr.sortingOrder = baseOrder + 2;

        // 1. Step 6-frame pixel flame animation cleanly
        _timer += dt;
        float stepDur = 1f / _fps;
        if (_timer >= stepDur)
        {
            _timer -= stepDur;
            _frameIdx = (_frameIdx + 1) % frames.Length;
            _flameSr.sprite = frames[_frameIdx];
            // Subtle stepped pixel breath on vertical height (never smooth blurry wobble)
            float sy = _flameBaseScale * (_frameIdx % 2 == 0 ? 1.0f : 1.06f);
            _flameTf.localScale = new Vector3(_flameBaseScale, sy, 1f);
        }

        // 2. Subtle quantized pixel light halo flicker
        if (_glowSr != null)
        {
            _glowPhase += dt * 7.5f;
            float pulse = Mathf.Sin(_glowPhase) * 0.5f + Mathf.Sin(_glowPhase * 2.3f) * 0.5f;
            // Quantize alpha to 4 retro steps so the glow pulses like classic pixel lighting!
            float qAlpha = Mathf.Round((0.34f + pulse * 0.11f) * 16f) / 16f;
            _glowSr.color = new Color(1f, 1f, 1f, Mathf.Clamp(qAlpha, 0.20f, 0.52f));
        }

        // 3. Rising quantized pixel ember sparks
        if (_embers != null)
        {
            const float pixelStep = 0.02f; // Snap ember movement to 2px art grid!
            for (int i = 0; i < _embers.Length; i++)
            {
                EmberSlot e = _embers[i];
                if (e.tf == null || e.sr == null) continue;
                e.age += dt;
                if (e.age >= e.life) e.age -= e.life;
                float t = e.age / e.life;

                float rawX = _flameBaseLocal.x + e.startX + Mathf.Sin(e.age * e.swayFreq + i * 1.9f) * e.swayAmp;
                float rawY = _flameBaseLocal.y + 0.16f * _flameBaseScale + e.age * e.riseSpeed;
                float qx = Mathf.Round(rawX / pixelStep) * pixelStep;
                float qy = Mathf.Round(rawY / pixelStep) * pixelStep;
                e.tf.localPosition = new Vector3(qx, qy, 0f);
                e.tf.localScale = Vector3.one * (t < 0.72f ? 1.0f : 0.72f);

                float alpha = t < 0.15f ? (t / 0.15f) : (t > 0.70f ? (1f - (t - 0.70f) / 0.30f) : 1f);
                e.sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                e.sr.sortingOrder = baseOrder + 3;
                _embers[i] = e;
            }
        }
    }

    private static void EnsureThemeSpritesLoaded(FireTheme theme)
    {
        int idx = (int)theme;
        if (CachedFrames[idx] != null) return;

        string key = theme == FireTheme.SoulCyan ? "soul" : (theme == FireTheme.Emerald ? "emerald" : "warm");
        Sprite[] frames = new Sprite[6];
        for (int i = 0; i < 6; i++)
            frames[i] = Resources.Load<Sprite>($"{ResourcePrefix}fire_{key}_{i}");
        CachedFrames[idx] = frames;
        CachedGlows[idx] = Resources.Load<Sprite>($"{ResourcePrefix}fire_glow_{key}");
        CachedEmbers[idx] = Resources.Load<Sprite>($"{ResourcePrefix}fire_ember_{key}");
    }
}
