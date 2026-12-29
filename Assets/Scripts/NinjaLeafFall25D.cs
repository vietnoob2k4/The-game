using UnityEngine;

/// <summary>
/// Lightweight ambient drifting crimson autumn maple leaves (momiji) & silver night mist specks
/// for the Hidden Ninja Village ("Làng Ninja - Mật Ẩn Thôn"). Mobile-friendly (zero GC per frame).
/// </summary>
[DisallowMultipleComponent]
public class NinjaLeafFall25D : MonoBehaviour
{
    private struct Leaf
    {
        public float x;
        public float y;
        public float vx;
        public float vy;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
        public float angle;
        public float spin;
        public float alpha;
        public bool bright;
    }

    [SerializeField, Range(8, 50)] private int leafCount = 24;

    private Leaf[] _leaves;
    private Texture2D _texCrimson;
    private Texture2D _texAmber;
    private float _t;

    private void Awake()
    {
        _texCrimson = MakeLeafTex(new Color(0.86f, 0.20f, 0.18f, 1f));
        _texAmber = MakeLeafTex(new Color(0.96f, 0.42f, 0.20f, 1f));

        _leaves = new Leaf[leafCount];
        for (int i = 0; i < _leaves.Length; i++)
        {
            _leaves[i] = new Leaf
            {
                x = Random.value,
                y = Random.value,
                vx = Random.Range(-0.055f, -0.022f),
                vy = Random.Range(0.048f, 0.105f),
                swayAmp = Random.Range(0.015f, 0.032f),
                swayFreq = Random.Range(1.2f, 2.5f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(6f, 13f),
                angle = Random.Range(0f, 360f),
                spin = Random.Range(-110f, 110f),
                alpha = Random.Range(0.55f, 0.90f),
                bright = Random.value > 0.55f
            };
        }
    }

    private void OnDestroy()
    {
        if (_texCrimson != null) Destroy(_texCrimson);
        if (_texAmber != null) Destroy(_texAmber);
    }

    private void Update()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        _t += dt;

        for (int i = 0; i < _leaves.Length; i++)
        {
            _leaves[i].x += _leaves[i].vx * dt;
            _leaves[i].y += _leaves[i].vy * dt;
            _leaves[i].angle += _leaves[i].spin * dt;
            if (_leaves[i].y > 1.06f)
            {
                _leaves[i].y = -0.05f;
                _leaves[i].x = Random.Range(0f, 1.15f);
            }
            if (_leaves[i].x < -0.06f) _leaves[i].x = 1.06f;
        }
    }

    private void OnGUI()
    {
        GUI.depth = 50; // Draw behind HUD, panels & modals on every IMGUI event
        if (GameTitleMenu25D.IsOverlayOpen || _leaves == null) return;
        Event ev = Event.current;
        if (ev != null && ev.type != EventType.Repaint) return;

        float sw = Screen.width;
        float sh = Screen.height;
        Color prevCol = GUI.color;
        Matrix4x4 prevMat = GUI.matrix;

        for (int i = 0; i < _leaves.Length; i++)
        {
            Leaf l = _leaves[i];
            float px = (l.x + Mathf.Sin(_t * l.swayFreq + l.phase) * l.swayAmp) * sw;
            float py = l.y * sh;
            float half = l.size * 0.5f;

            GUIUtility.RotateAroundPivot(l.angle, new Vector2(px, py));
            GUI.color = new Color(1f, 1f, 1f, l.alpha);
            GUI.DrawTexture(new Rect(px - half, py - half * 0.65f, l.size, l.size * 0.72f),
                l.bright ? _texAmber : _texCrimson);
            GUI.matrix = prevMat;
        }

        GUI.color = prevCol;
    }

    private static Texture2D MakeLeafTex(Color col)
    {
        const int w = 16, h = 12;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Abs(x - cx) / cx + Mathf.Abs(y - cy) / (cy + 0.5f);
                float a = Mathf.Clamp01((1.15f - d) * 3.0f);
                tex.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
