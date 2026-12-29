using UnityEngine;

/// <summary>
/// Ultra-lightweight drifting cherry blossom (sakura) petals screen overlay.
/// Only renders while its GameObject (FantasiaJapanRoot) is active.
/// Zero physics or allocations per frame — mobile friendly!
/// </summary>
[DisallowMultipleComponent]
public class SakuraPetalFall25D : MonoBehaviour
{
    private struct Petal
    {
        public float x;
        public float y;
        public float speedX;
        public float speedY;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float size;
        public float angle;
        public float spinSpeed;
        public float alpha;
        public bool pale;
    }

    [SerializeField, Range(8, 60)] private int petalCount = 26;

    private Petal[] _petals;
    private Texture2D _petalPink;
    private Texture2D _petalPale;
    private float _t;

    private void Awake()
    {
        _petalPink = MakePetalTex(new Color(0.99f, 0.68f, 0.80f, 1f));
        _petalPale = MakePetalTex(new Color(1.00f, 0.86f, 0.92f, 1f));

        _petals = new Petal[petalCount];
        for (int i = 0; i < _petals.Length; i++)
        {
            _petals[i] = new Petal
            {
                x = Random.value,
                y = Random.value,
                speedX = Random.Range(-0.045f, -0.015f),
                speedY = Random.Range(0.045f, 0.095f),
                swayAmp = Random.Range(0.012f, 0.028f),
                swayFreq = Random.Range(1.1f, 2.4f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                size = Random.Range(6f, 13f),
                angle = Random.Range(0f, 360f),
                spinSpeed = Random.Range(-95f, 95f),
                alpha = Random.Range(0.55f, 0.90f),
                pale = Random.value > 0.45f
            };
        }
    }

    private void OnDestroy()
    {
        if (_petalPink != null) Destroy(_petalPink);
        if (_petalPale != null) Destroy(_petalPale);
    }

    private void Update()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        _t += dt;

        for (int i = 0; i < _petals.Length; i++)
        {
            _petals[i].x += _petals[i].speedX * dt;
            _petals[i].y += _petals[i].speedY * dt;
            _petals[i].angle += _petals[i].spinSpeed * dt;
            if (_petals[i].y > 1.06f)
            {
                _petals[i].y = -0.05f;
                _petals[i].x = Random.Range(0f, 1.15f);
            }
            if (_petals[i].x < -0.06f)
            {
                _petals[i].x = 1.06f;
            }
        }
    }

    private void OnGUI()
    {
        if (GameTitleMenu25D.IsOverlayOpen || _petals == null) return;
        Event ev = Event.current;
        if (ev != null && ev.type != EventType.Repaint) return;
        int prevDepth = GUI.depth;
        GUI.depth = 50;

        float sw = Screen.width;
        float sh = Screen.height;
        Color prevCol = GUI.color;
        Matrix4x4 prevMat = GUI.matrix;

        for (int i = 0; i < _petals.Length; i++)
        {
            Petal p = _petals[i];
            float px = (p.x + Mathf.Sin(_t * p.swayFreq + p.phase) * p.swayAmp) * sw;
            float py = p.y * sh;
            float half = p.size * 0.5f;

            GUIUtility.RotateAroundPivot(p.angle, new Vector2(px, py));
            GUI.color = new Color(1f, 1f, 1f, p.alpha);
            GUI.DrawTexture(new Rect(px - half, py - half * 0.65f, p.size, p.size * 0.72f),
                p.pale ? _petalPale : _petalPink);
            GUI.matrix = prevMat;
        }

        GUI.color = prevCol;
        GUI.depth = prevDepth;
    }

    private static Texture2D MakePetalTex(Color col)
    {
        const int w = 16, h = 12;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x - cx) / (cx + 0.5f);
                float ny = (y - cy) / (cy + 0.5f);
                float d = nx * nx + ny * ny;
                // Delicate heart/oval cherry petal notch on right edge
                float a = Mathf.Clamp01((1f - d) * 3.0f);
                tex.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
            }
        }
        tex.Apply();
        return tex;
    }
}
