using UnityEngine;

/// <summary>
/// Subtle floating golden & astral-cyan starlight motes drifting across Điện Lưu Trữ (Kho Nhân Vật).
/// </summary>
[DisallowMultipleComponent]
public class VaultStarDust25D : MonoBehaviour
{
    private struct Mote
    {
        public float x;
        public float y;
        public float speedY;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
        public bool gold;
    }

    private Mote[] _motes;
    private Texture2D _dotTex;
    private float _t;

    private void Awake()
    {
        _motes = new Mote[34];
        for (int i = 0; i < _motes.Length; i++)
        {
            _motes[i] = new Mote
            {
                x = Random.value,
                y = Random.value,
                speedY = Random.Range(0.012f, 0.036f),
                swayAmp = Random.Range(0.008f, 0.024f),
                swayFreq = Random.Range(0.6f, 1.5f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(4f, 9f),
                gold = Random.value < 0.45f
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
        for (int i = 0; i < _motes.Length; i++)
        {
            _motes[i].y -= _motes[i].speedY * dt;
            if (_motes[i].y < -0.04f)
            {
                _motes[i].y = 1.04f;
                _motes[i].x = Random.value;
            }
        }
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy || _dotTex == null || GameTitleMenu25D.IsOverlayOpen) return;
        float sw = Screen.width;
        float sh = Screen.height;
        Color prev = GUI.color;
        for (int i = 0; i < _motes.Length; i++)
        {
            Mote m = _motes[i];
            float sx = (m.x + Mathf.Sin(_t * m.swayFreq + m.phase) * m.swayAmp) * sw;
            float sy = m.y * sh;
            float alpha = 0.35f + 0.35f * Mathf.Sin(_t * 1.6f + m.phase);
            GUI.color = m.gold
                ? new Color(1.0f, 0.88f, 0.48f, alpha)
                : new Color(0.62f, 0.90f, 1.0f, alpha);
            GUI.DrawTexture(new Rect(sx, sy, m.size, m.size), _dotTex);
        }
        GUI.color = prev;
    }
}
