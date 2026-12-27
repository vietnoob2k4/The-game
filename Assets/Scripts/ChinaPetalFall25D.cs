using UnityEngine;

/// <summary>
/// Drifting imperial golden ginkgo leaves & crimson plum blossom petals across Trung Nguyên Cổ Đại.
/// </summary>
[DisallowMultipleComponent]
public class ChinaPetalFall25D : MonoBehaviour
{
    private struct Petal
    {
        public float x;
        public float y;
        public float speedY;
        public float driftX;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
        public bool crimson;
    }

    private Petal[] _petals;
    private Texture2D _dotTex;
    private float _t;

    private void Awake()
    {
        _petals = new Petal[42];
        for (int i = 0; i < _petals.Length; i++)
        {
            _petals[i] = new Petal
            {
                x = Random.value,
                y = Random.value,
                speedY = Random.Range(0.032f, 0.082f),
                driftX = Random.Range(-0.018f, 0.018f),
                swayAmp = Random.Range(0.012f, 0.028f),
                swayFreq = Random.Range(0.9f, 2.0f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(5f, 11f),
                crimson = Random.value < 0.42f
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
        for (int i = 0; i < _petals.Length; i++)
        {
            _petals[i].y += _petals[i].speedY * dt;
            _petals[i].x += _petals[i].driftX * dt;
            if (_petals[i].y > 1.05f)
            {
                _petals[i].y = -0.05f;
                _petals[i].x = Random.value;
            }
            if (_petals[i].x < -0.05f) _petals[i].x = 1.05f;
            if (_petals[i].x > 1.05f) _petals[i].x = -0.05f;
        }
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy || _dotTex == null || GameTitleMenu25D.IsOverlayOpen) return;
        float sw = Screen.width;
        float sh = Screen.height;
        Color prev = GUI.color;
        for (int i = 0; i < _petals.Length; i++)
        {
            Petal p = _petals[i];
            float sx = (p.x + Mathf.Sin(_t * p.swayFreq + p.phase) * p.swayAmp) * sw;
            float sy = p.y * sh;
            float alpha = 0.50f + 0.30f * Mathf.Sin(_t * 1.9f + p.phase);
            GUI.color = p.crimson
                ? new Color(0.95f, 0.36f, 0.34f, alpha)
                : new Color(0.98f, 0.80f, 0.24f, alpha);
            GUI.DrawTexture(new Rect(sx, sy, p.size, p.size * 0.72f), _dotTex);
        }
        GUI.color = prev;
    }
}
