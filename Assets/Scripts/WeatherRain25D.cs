using UnityEngine;

/// <summary>
/// Dynamic occasional rain weather overlay for all outdoor zones:
/// Rooftop, Street, Neighborhood, GymStreet, Park, EastStreet, and FantasiaForest.
/// Smoothly fades rain in/out on a randomized clear/rain cycle and disables instantly indoors.
/// </summary>
[DisallowMultipleComponent]
public class WeatherRain25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ZoneTransitionManager25D zoneManager;

    [Header("Weather Cycle (Seconds)")]
    [SerializeField] private float firstRainDelayMin = 10f;
    [SerializeField] private float firstRainDelayMax = 18f;
    [SerializeField] private float clearDurationMin = 28f;
    [SerializeField] private float clearDurationMax = 55f;
    [SerializeField] private float rainDurationMin = 18f;
    [SerializeField] private float rainDurationMax = 34f;
    [SerializeField] private float fadeSpeed = 0.42f;

    [Header("Rain Visuals")]
    [SerializeField] private int streakCount = 130;
    [SerializeField] private int rippleCount = 22;
    [SerializeField] private float rainSpeedY = 760f;
    [SerializeField] private float rainWindX = -190f;
    [SerializeField] private float streakLength = 28f;
    [SerializeField, Range(0f, 0.25f)] private float overcastAlpha = 0.11f;

    private struct RainDrop
    {
        public float x, y, speedMul, lenMul, alpha;
    }

    private struct Ripple
    {
        public float x, y, age, life, maxR;
    }

    private RainDrop[] _drops;
    private Ripple[] _ripples;
    private Texture2D _pixelTex;
    private Texture2D _streakTex;
    private Texture2D _ringTex;
    private Texture2D _snowTex;
    private bool _isRaining;
    private float _phaseTimer;
    private float _intensity;

    public bool IsRaining => _isRaining && _intensity > 0.05f && (zoneManager == null || (!zoneManager.IsSnowZone && !zoneManager.IsDesertZone && !zoneManager.IsSakuraZone));
    public bool IsSnowingHeavy => _isRaining && _intensity > 0.05f && zoneManager != null && zoneManager.IsSnowZone;
    public bool IsDesertWind => _intensity > 0.05f && zoneManager != null && zoneManager.IsDesertZone;

    private void Awake()
    {
        if (zoneManager == null) zoneManager = GetComponent<ZoneTransitionManager25D>();
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>();

        _pixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pixelTex.SetPixel(0, 0, Color.white);
        _pixelTex.Apply();

        _streakTex = CreateStreakTexture();
        _ringTex = CreateRingTexture(48);
        _snowTex = CreateSnowTexture(20);

        InitParticles();
        _isRaining = false;
        _phaseTimer = Random.Range(firstRainDelayMin, firstRainDelayMax);
    }

    private void OnDestroy()
    {
        if (_pixelTex != null) Destroy(_pixelTex);
        if (_streakTex != null) Destroy(_streakTex);
        if (_ringTex != null) Destroy(_ringTex);
        if (_snowTex != null) Destroy(_snowTex);
    }

    private void InitParticles()
    {
        _drops = new RainDrop[streakCount];
        for (int i = 0; i < _drops.Length; i++)
        {
            _drops[i] = new RainDrop
            {
                x = Random.value,
                y = Random.value,
                speedMul = Random.Range(0.75f, 1.35f),
                lenMul = Random.Range(0.72f, 1.35f),
                alpha = Random.Range(0.28f, 0.62f)
            };
        }

        _ripples = new Ripple[rippleCount];
        for (int i = 0; i < _ripples.Length; i++)
        {
            _ripples[i] = new Ripple
            {
                x = Random.value,
                y = Random.Range(0.18f, 0.96f),
                age = Random.value * 0.9f,
                life = Random.Range(0.55f, 0.95f),
                maxR = Random.Range(8f, 16f)
            };
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _phaseTimer -= dt;
        if (_phaseTimer <= 0f)
        {
            _isRaining = !_isRaining;
            _phaseTimer = _isRaining
                ? Random.Range(rainDurationMin, rainDurationMax)
                : Random.Range(clearDurationMin, clearDurationMax);
        }

        bool outdoors = zoneManager == null || zoneManager.IsOutdoorZone;
        bool snowZone = zoneManager != null && zoneManager.IsSnowZone;
        bool desertZone = zoneManager != null && zoneManager.IsDesertZone;
        bool sakuraZone = zoneManager != null && zoneManager.IsSakuraZone;

        // Indoors and Japan sakura zones never receive rain/overcast/puddles (only SakuraPetalFall25D drifts in Japan!)
        if (!outdoors || sakuraZone)
        {
            _intensity = 0f;
            return;
        }

        // Desert always has a blowing sandstorm (calmer haze 0.65 -> heavy storm gusts 1.0)
        // Ice zones never rain (FrostSnowFall25D provides continuous snow; WeatherRain25D adds heavy snow flurries)
        float target = desertZone ? (_isRaining ? 1.0f : 0.65f) : (_isRaining ? 1f : 0f);

        _intensity = Mathf.MoveTowards(_intensity, target, fadeSpeed * dt);
        if (_intensity <= 0.005f) return;

        float sw = Mathf.Max(1f, Screen.width);
        float sh = Mathf.Max(1f, Screen.height);
        float fallY = snowZone ? 95f : (desertZone ? 48f : rainSpeedY);
        float windX = snowZone ? -58f : (desertZone ? -320f : rainWindX);
        for (int i = 0; i < _drops.Length; i++)
        {
            _drops[i].x += (windX * _drops[i].speedMul * dt) / sw;
            _drops[i].y += (fallY * _drops[i].speedMul * dt) / sh;
            if (_drops[i].y > 1.06f)
            {
                _drops[i].y = -0.06f;
                _drops[i].x = Random.Range(-0.08f, 1.18f);
            }
            if (_drops[i].x < -0.10f) _drops[i].x += 1.24f;
        }

        if (snowZone || desertZone) return;
        for (int i = 0; i < _ripples.Length; i++)
        {
            _ripples[i].age += dt;
            if (_ripples[i].age >= _ripples[i].life)
            {
                _ripples[i].age = 0f;
                _ripples[i].x = Random.value;
                _ripples[i].y = Random.Range(0.22f, 0.96f);
                _ripples[i].life = Random.Range(0.55f, 0.95f);
                _ripples[i].maxR = Random.Range(8f, 16f);
            }
        }
    }

    private void OnGUI()
    {
        if (_intensity <= 0.005f || _pixelTex == null) return;
        if (zoneManager != null && (!zoneManager.IsOutdoorZone || zoneManager.IsSakuraZone)) return;

        Event ev = Event.current;
        if (ev != null && ev.type != EventType.Repaint) return;

        int prevDepth = GUI.depth;
        GUI.depth = 50; // Draw behind UI panels & modals!
        Color prevColor = GUI.color;

        float sw = Screen.width;
        float sh = Screen.height;
        bool snowZone = zoneManager != null && zoneManager.IsSnowZone;
        bool desertZone = zoneManager != null && zoneManager.IsDesertZone;

        if (desertZone)
        {
            // Continuous swirling golden desert sandstorm (warm dust haze, blowing sand streaks & drifting sand motes)
            float stormPulse = 0.90f + 0.10f * Mathf.Sin(Time.time * 1.15f);
            float sInt = _intensity * stormPulse;
            GUI.color = new Color(0.92f, 0.72f, 0.36f, 0.14f * sInt);
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), _pixelTex);

            if (_streakTex != null)
            {
                float sandAngleDeg = Mathf.Atan2(320f, 48f) * Mathf.Rad2Deg;
                Matrix4x4 prevSandMat = GUI.matrix;
                for (int i = 0; i < _drops.Length; i += 3)
                {
                    float px = _drops[i].x * sw;
                    float py = _drops[i].y * sh;
                    float len = (24f + _drops[i].lenMul * 36f) * Mathf.Lerp(0.8f, 1.3f, _intensity);
                    GUI.color = new Color(0.98f, 0.84f, 0.50f, _drops[i].alpha * 0.42f * sInt);
                    GUIUtility.RotateAroundPivot(sandAngleDeg, new Vector2(px, py));
                    GUI.DrawTexture(new Rect(px - 1f, py - len * 0.5f, 2.2f, len), _streakTex);
                    GUI.matrix = prevSandMat;
                }
            }

            if (_snowTex != null)
            {
                for (int i = 0; i < _drops.Length; i += 2)
                {
                    float px = _drops[i].x * sw;
                    float py = _drops[i].y * sh;
                    float sz = 4f + (_drops[i].lenMul * 5.2f);
                    GUI.color = new Color(0.98f, 0.84f, 0.52f, _drops[i].alpha * 0.72f * sInt);
                    GUI.DrawTexture(new Rect(px, py, sz, sz * 0.65f), _snowTex);
                }
            }
            GUI.color = prevColor;
            GUI.depth = prevDepth;
            return;
        }

        if (snowZone)
        {
            // In Frozen Forest & Frozen City: heavy snow storm instead of rain or water puddles!
            GUI.color = new Color(0.84f, 0.93f, 1.0f, 0.09f * _intensity);
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), _pixelTex);

            if (_snowTex != null)
            {
                float tNow = Time.time;
                for (int i = 0; i < _drops.Length; i++)
                {
                    float sway = Mathf.Sin(tNow * 1.4f + i * 0.73f) * 14f;
                    float px = _drops[i].x * sw + sway;
                    float py = _drops[i].y * sh;
                    float sz = 4.5f + _drops[i].lenMul * 6.5f;
                    float a = (0.48f + _drops[i].alpha * 0.65f) * _intensity;
                    GUI.color = (i % 3 == 0)
                        ? new Color(0.76f, 0.93f, 1.0f, a)
                        : new Color(0.98f, 0.99f, 1.0f, a);
                    GUI.DrawTexture(new Rect(px - sz * 0.5f, py - sz * 0.5f, sz, sz), _snowTex);
                }
            }

            GUI.color = prevColor;
            GUI.depth = prevDepth;
            return;
        }

        // 1. Subtle cool overcast tint
        GUI.color = new Color(0.14f, 0.20f, 0.30f, overcastAlpha * _intensity);
        GUI.DrawTexture(new Rect(0f, 0f, sw, sh), _pixelTex);

        // 2. Ground puddle splash ripples
        if (_ringTex != null)
        {
            for (int i = 0; i < _ripples.Length; i++)
            {
                float t = Mathf.Clamp01(_ripples[i].age / _ripples[i].life);
                float r = _ripples[i].maxR * t;
                float a = (1f - t) * 0.42f * _intensity;
                GUI.color = new Color(0.84f, 0.92f, 1f, a);
                GUI.DrawTexture(new Rect(_ripples[i].x * sw - r, _ripples[i].y * sh - r * 0.45f, r * 2f, r * 0.9f), _ringTex);
            }
        }

        // 3. Crisp angled diagonal rain streaks
        float angleDeg = Mathf.Atan2(-rainWindX, rainSpeedY) * Mathf.Rad2Deg;
        Matrix4x4 prevMat = GUI.matrix;
        for (int i = 0; i < _drops.Length; i++)
        {
            float px = _drops[i].x * sw;
            float py = _drops[i].y * sh;
            float len = streakLength * _drops[i].lenMul;
            GUI.color = new Color(0.82f, 0.90f, 1f, _drops[i].alpha * _intensity);
            GUIUtility.RotateAroundPivot(angleDeg, new Vector2(px, py));
            GUI.DrawTexture(new Rect(px - 1f, py - len * 0.5f, 2f, len), _streakTex);
            GUI.matrix = prevMat;
        }

        GUI.color = prevColor;
        GUI.depth = prevDepth;
    }

    private static Texture2D CreateStreakTexture()
    {
        Texture2D tex = new Texture2D(2, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
        {
            float a = Mathf.Sin((y / 15f) * Mathf.PI);
            Color c = new Color(1f, 1f, 1f, a);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateRingTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.80f) / 0.14f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateSnowTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
