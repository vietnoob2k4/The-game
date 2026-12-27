using UnityEngine;

/// <summary>
/// Dynamic pulsing nightclub spotlight beams & ambient disco glow overlay.
/// Controlled directly by DJ Kai (Neon Purple / Cyan Disco / Rainbow Party / Off).
/// </summary>
[DisallowMultipleComponent]
public class NightclubLights25D : MonoBehaviour
{
    public enum LightMode
    {
        NeonPurple = 0,
        CyanDisco = 1,
        RainbowParty = 2,
        Off = 3
    }

    [SerializeField] private LightMode mode = LightMode.NeonPurple;
    [SerializeField] private float bpm = 122f;

    private Texture2D _glowTex;
    private Texture2D _pixelTex;

    public LightMode CurrentMode => mode;

    public string ModeLabel
    {
        get
        {
            switch (mode)
            {
                case LightMode.NeonPurple: return "Tím Neon";
                case LightMode.CyanDisco: return "Cyan Disco";
                case LightMode.RainbowParty: return "Cầu Vồng Party";
                default: return "Tắt đèn quét";
            }
        }
    }

    public void SetMode(LightMode newMode) => mode = newMode;

    public LightMode CycleMode()
    {
        mode = (LightMode)(((int)mode + 1) % 4);
        return mode;
    }

    private void Awake()
    {
        _pixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pixelTex.SetPixel(0, 0, Color.white);
        _pixelTex.Apply();

        _glowTex = CreateSoftGlow(128);
    }

    private void OnDestroy()
    {
        if (_pixelTex != null) Destroy(_pixelTex);
        if (_glowTex != null) Destroy(_glowTex);
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy || mode == LightMode.Off || _glowTex == null || _pixelTex == null)
            return;

        Event ev = Event.current;
        if (ev != null && ev.type != EventType.Repaint) return;

        int prevDepth = GUI.depth;
        GUI.depth = 49;
        Color prevColor = GUI.color;

        float sw = Screen.width;
        float sh = Screen.height;
        float t = Time.time;
        float beat = 0.5f + 0.5f * Mathf.Sin(t * (bpm / 60f) * Mathf.PI * 2f);

        Color c1, c2;
        if (mode == LightMode.NeonPurple)
        {
            c1 = new Color(1.0f, 0.22f, 0.78f, 1f);
            c2 = new Color(0.56f, 0.24f, 1.0f, 1f);
        }
        else if (mode == LightMode.CyanDisco)
        {
            c1 = new Color(0.18f, 0.92f, 1.0f, 1f);
            c2 = new Color(0.24f, 0.42f, 1.0f, 1f);
        }
        else // RainbowParty
        {
            c1 = Color.HSVToRGB(Mathf.Repeat(t * 0.22f, 1f), 0.85f, 1f);
            c2 = Color.HSVToRGB(Mathf.Repeat(t * 0.22f + 0.42f, 1f), 0.85f, 1f);
        }

        // Subtle atmospheric mood tint pulsing with the beat
        GUI.color = new Color(c1.r * 0.25f, c1.g * 0.20f, c1.b * 0.35f, 0.08f + beat * 0.04f);
        GUI.DrawTexture(new Rect(0f, 0f, sw, sh), _pixelTex);

        // 3 sweeping soft disco spotlight pools
        float[] baseX = { 0.28f, 0.52f, 0.74f };
        for (int i = 0; i < 3; i++)
        {
            float sx = (baseX[i] + Mathf.Sin(t * (0.9f + i * 0.31f) + i * 2.1f) * 0.14f) * sw;
            float sy = (0.42f + Mathf.Cos(t * (0.7f + i * 0.27f) + i * 1.4f) * 0.18f) * sh;
            float r = (180f + beat * 46f);
            Color col = (i % 2 == 0) ? c1 : c2;
            GUI.color = new Color(col.r, col.g, col.b, 0.12f + beat * 0.06f);
            GUI.DrawTexture(new Rect(sx - r, sy - r * 0.65f, r * 2f, r * 1.3f), _glowTex);
        }

        GUI.color = prevColor;
        GUI.depth = prevDepth;
    }

    private static Texture2D CreateSoftGlow(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
