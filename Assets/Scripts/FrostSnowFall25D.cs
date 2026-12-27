using UnityEngine;

/// <summary>
/// Gentle diagonal falling snow & sparkling ice dust drifting continuously across Rừng Băng Giá.
/// </summary>
[DisallowMultipleComponent]
public class FrostSnowFall25D : MonoBehaviour
{
    private struct Flake
    {
        public float x;
        public float y;
        public float speedY;
        public float driftX;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
        public bool icy;
    }

    private Flake[] _flakes;
    private Texture2D _dotTex;
    private float _t;

    private void Awake()
    {
        _flakes = new Flake[64];
        for (int i = 0; i < _flakes.Length; i++)
        {
            _flakes[i] = new Flake
            {
                x = Random.value,
                y = Random.value,
                speedY = Random.Range(0.055f, 0.13f),
                driftX = Random.Range(-0.025f, 0.015f),
                swayAmp = Random.Range(0.008f, 0.022f),
                swayFreq = Random.Range(0.8f, 2.0f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(3.5f, 9.5f),
                icy = Random.value < 0.32f
            };
        }

        const int sz = 16;
        _dotTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float mid = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(mid, mid)) / mid;
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                _dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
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
        float dt = Time.deltaTime;
        _t += dt;
        for (int i = 0; i < _flakes.Length; i++)
        {
            _flakes[i].y += _flakes[i].speedY * dt;
            _flakes[i].x += _flakes[i].driftX * dt;
            if (_flakes[i].y > 1.04f)
            {
                _flakes[i].y = -0.04f;
                _flakes[i].x = Random.value;
            }
            if (_flakes[i].x < -0.04f) _flakes[i].x = 1.04f;
            if (_flakes[i].x > 1.04f) _flakes[i].x = -0.04f;
        }
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy || _dotTex == null || GameTitleMenu25D.IsOverlayOpen) return;
        Event ev = Event.current;
        if (ev != null && ev.type != EventType.Repaint) return;
        int prevDepth = GUI.depth;
        GUI.depth = 48; // Draw behind UI panels & modals
        float sw = Screen.width;
        float sh = Screen.height;
        Color prev = GUI.color;
        for (int i = 0; i < _flakes.Length; i++)
        {
            Flake f = _flakes[i];
            float sx = (f.x + Mathf.Sin(_t * f.swayFreq + f.phase) * f.swayAmp) * sw;
            float sy = f.y * sh;
            float alpha = 0.55f + 0.30f * Mathf.Sin(_t * 2.2f + f.phase);
            GUI.color = f.icy
                ? new Color(0.72f, 0.92f, 1.0f, alpha)
                : new Color(0.96f, 0.99f, 1.0f, alpha);
            GUI.DrawTexture(new Rect(sx, sy, f.size, f.size), _dotTex);
        }
        GUI.color = prev;
        GUI.depth = prevDepth;
    }
}
