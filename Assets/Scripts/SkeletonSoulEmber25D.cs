using UnityEngine;

/// <summary>
/// Drifting cold icy-cyan spectral soul wisps floating gently across the Skeleton Realm.
/// </summary>
[DisallowMultipleComponent]
public class SkeletonSoulEmber25D : MonoBehaviour
{
    private struct Wisp
    {
        public float x;
        public float y;
        public float speedY;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
    }

    private Wisp[] _wisps;
    private Texture2D _dotTex;
    private float _t;

    private void Awake()
    {
        _wisps = new Wisp[36];
        for (int i = 0; i < _wisps.Length; i++)
        {
            _wisps[i] = new Wisp
            {
                x = Random.value,
                y = Random.value,
                speedY = Random.Range(0.015f, 0.048f),
                swayAmp = Random.Range(0.012f, 0.032f),
                swayFreq = Random.Range(0.6f, 1.5f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(5f, 13f)
            };
        }
        const int sz = 24;
        _dotTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float mid = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(mid, mid)) / mid;
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                _dotTex.SetPixel(x, y, new Color(0.56f, 0.90f, 1.0f, a));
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
        for (int i = 0; i < _wisps.Length; i++)
        {
            _wisps[i].y -= _wisps[i].speedY * Time.deltaTime;
            if (_wisps[i].y < -0.05f)
            {
                _wisps[i].y = 1.05f;
                _wisps[i].x = Random.value;
            }
        }
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy || _dotTex == null || GameTitleMenu25D.IsOverlayOpen) return;
        float sw = Screen.width;
        float sh = Screen.height;
        Color prev = GUI.color;
        for (int i = 0; i < _wisps.Length; i++)
        {
            Wisp w = _wisps[i];
            float sx = (w.x + Mathf.Sin(_t * w.swayFreq + w.phase) * w.swayAmp) * sw;
            float sy = w.y * sh;
            float pulse = 0.35f + 0.35f * Mathf.Sin(_t * 1.8f + w.phase);
            GUI.color = new Color(0.62f, 0.92f, 1.0f, pulse);
            GUI.DrawTexture(new Rect(sx, sy, w.size, w.size), _dotTex);
        }
        GUI.color = prev;
    }
}
