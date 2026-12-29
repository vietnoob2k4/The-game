using UnityEngine;

/// <summary>
/// Drifting pink Hoa Đào and golden Hoa Mai petals floating year-round across Vạn Xuân Thành.
/// </summary>
[DisallowMultipleComponent]
public class VanXuanPetalFall25D : MonoBehaviour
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
        public int kind; // 0 = đào phai, 1 = đào bích, 2 = mai vàng
    }

    private Petal[] _petals;
    private Texture2D _dotTex;
    private float _t;

    private void Awake()
    {
        _petals = new Petal[48];
        for (int i = 0; i < _petals.Length; i++)
        {
            _petals[i] = new Petal
            {
                x = Random.value,
                y = Random.value,
                speedY = Random.Range(0.028f, 0.072f),
                driftX = Random.Range(-0.016f, 0.020f),
                swayAmp = Random.Range(0.014f, 0.032f),
                swayFreq = Random.Range(0.85f, 1.9f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(5f, 11f),
                kind = i % 3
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
            float alpha = 0.52f + 0.28f * Mathf.Sin(_t * 1.8f + p.phase);
            GUI.color = p.kind == 0
                ? new Color(1.00f, 0.72f, 0.80f, alpha)
                : (p.kind == 1
                    ? new Color(0.95f, 0.34f, 0.52f, alpha)
                    : new Color(1.00f, 0.84f, 0.20f, alpha));
            GUI.DrawTexture(new Rect(sx, sy, p.size, p.size * 0.72f), _dotTex);
        }
        GUI.color = prev;
    }
}
