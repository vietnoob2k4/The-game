using UnityEngine;

/// <summary>
/// Warm shimmering golden sunlight sparkles & gentle sea-breeze motes drifting over Bãi Biển Thiên Đường.
/// </summary>
[DisallowMultipleComponent]
public class BeachSparkle25D : MonoBehaviour
{
    private struct Glint
    {
        public float x;
        public float y;
        public float phase;
        public float freq;
        public float size;
    }

    private Glint[] _glints;
    private Texture2D _dotTex;
    private float _t;

    private void Awake()
    {
        _glints = new Glint[36];
        for (int i = 0; i < _glints.Length; i++)
        {
            _glints[i] = new Glint
            {
                x = Random.value,
                y = Random.value,
                phase = Random.Range(0f, Mathf.PI * 2f),
                freq = Random.Range(1.4f, 3.2f),
                size = Random.Range(5f, 11f)
            };
        }
        const int sz = 18;
        _dotTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float mid = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(mid, mid)) / mid;
                float a = Mathf.Clamp01(1f - d);
                a *= a * a;
                _dotTex.SetPixel(x, y, new Color(1f, 0.98f, 0.86f, a));
            }
        }
        _dotTex.Apply();
    }

    private void OnDestroy()
    {
        if (_dotTex != null) Destroy(_dotTex);
    }

    private void Update()
    {
        _t += Time.deltaTime;
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy || _dotTex == null || GameTitleMenu25D.IsOverlayOpen) return;
        float sw = Screen.width;
        float sh = Screen.height;
        Color prev = GUI.color;
        for (int i = 0; i < _glints.Length; i++)
        {
            Glint g = _glints[i];
            float pulse = Mathf.Max(0f, Mathf.Sin(_t * g.freq + g.phase));
            if (pulse < 0.2f) continue;
            float sx = g.x * sw + Mathf.Sin(_t * 0.6f + g.phase) * 14f;
            float sy = g.y * sh + Mathf.Cos(_t * 0.5f + g.phase) * 6f;
            GUI.color = new Color(1.0f, 0.96f, 0.78f, pulse * 0.62f);
            GUI.DrawTexture(new Rect(sx, sy, g.size * pulse, g.size * pulse), _dotTex);
        }
        GUI.color = prev;
    }
}
