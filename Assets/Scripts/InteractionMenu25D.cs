using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Centralized Genshin-Impact-style stacked interaction prompt list on the right side.
/// Unifies ALL NPCs, pickups, doors/gates, wardrobe, motorcycle, teleport pillars, and portals
/// into one crisp, touch-friendly vertical list. Players can tap/click any row directly
/// (primary interaction on mobile) or navigate with Up/Down arrows + [E] on PC.
/// </summary>
[DisallowMultipleComponent]
public class InteractionMenu25D : MonoBehaviour
{
    public static InteractionMenu25D Instance { get; private set; }

    private struct Entry
    {
        public object owner;
        public string label;
        public Action onActivate;
        public int lastFrame;
    }

    private readonly List<Entry> _entries = new List<Entry>();
    private readonly List<Rect> _drawnRects = new List<Rect>();
    private int _selectedIndex;
    private int _lastTriggerFrame = -1;
    private GameHUD25D _hud;

    private Texture2D _bgNormal;
    private Texture2D _bgSelected;
    private Texture2D _borderGold;
    private Texture2D _borderSubtle;
    private Texture2D _keycapBg;
    private Texture2D _diamondTex;
    private GUIStyle _styleNormal;
    private GUIStyle _styleSelected;
    private GUIStyle _badgeStyle;
    private GUIStyle _hintStyle;

    public bool HasEntries => _entries.Count > 0 && !IsBlocked();

    public static InteractionMenu25D EnsureInstance(GameHUD25D hud = null)
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("InteractionMenu25D");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<InteractionMenu25D>();
        }
        if (hud != null) Instance._hud = hud;
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _bgNormal = MakeTex(new Color(0.08f, 0.10f, 0.15f, 0.80f));
        _bgSelected = MakeTex(new Color(0.15f, 0.19f, 0.28f, 0.94f));
        _borderGold = MakeTex(new Color(0.96f, 0.80f, 0.38f, 1f));
        _borderSubtle = MakeTex(new Color(0.45f, 0.50f, 0.62f, 0.55f));
        _keycapBg = MakeTex(new Color(0.95f, 0.84f, 0.48f, 0.96f));
        _diamondTex = MakeDiamondTex(24, new Color(1f, 0.88f, 0.44f, 1f));
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DestroyTex(_bgNormal);
        DestroyTex(_bgSelected);
        DestroyTex(_borderGold);
        DestroyTex(_borderSubtle);
        DestroyTex(_keycapBg);
        DestroyTex(_diamondTex);
    }

    public bool ContainsVirtualPoint(Vector2 vp)
    {
        if (!HasEntries) return false;
        for (int i = 0; i < _drawnRects.Count; i++)
        {
            if (_drawnRects[i].Contains(vp)) return true;
        }
        return false;
    }

    public void Register(object owner, string label, Action onActivate)
    {
        if (owner == null || onActivate == null) return;
        int frame = Time.frameCount;
        for (int i = 0; i < _entries.Count; i++)
        {
            if (Equals(_entries[i].owner, owner))
            {
                _entries[i] = new Entry
                {
                    owner = owner,
                    label = label,
                    onActivate = onActivate,
                    lastFrame = frame
                };
                return;
            }
        }
        _entries.Add(new Entry
        {
            owner = owner,
            label = label,
            onActivate = onActivate,
            lastFrame = frame
        });
    }

    public bool IsBlocked()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return true;
        if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen) return true;
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>();
        return _hud != null && _hud.IsAnyPanelOpen;
    }

    public void TriggerSelected()
    {
        if (_entries.Count == 0 || IsBlocked()) return;
        int frame = Time.frameCount;
        if (_lastTriggerFrame == frame) return;
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _entries.Count - 1);
        _lastTriggerFrame = frame;
        GameAudioManager25D.PlayUiClick();
        Action act = _entries[_selectedIndex].onActivate;
        act?.Invoke();
    }

    private void LateUpdate()
    {
        int frame = Time.frameCount;
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            if (frame - _entries[i].lastFrame > 1)
            {
                _entries.RemoveAt(i);
            }
        }

        if (_entries.Count == 0 || IsBlocked())
        {
            _selectedIndex = 0;
            _drawnRects.Clear();
            return;
        }

        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _entries.Count - 1);

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (_entries.Count > 1)
        {
            if (kb.upArrowKey.wasPressedThisFrame)
            {
                _selectedIndex = (_selectedIndex - 1 + _entries.Count) % _entries.Count;
            }
            else if (kb.downArrowKey.wasPressedThisFrame)
            {
                _selectedIndex = (_selectedIndex + 1) % _entries.Count;
            }
        }

        if (kb.eKey.wasPressedThisFrame && _lastTriggerFrame != frame)
        {
            TriggerSelected();
        }
    }

    private void InitStyles()
    {
        if (_styleNormal != null) return;

        _styleNormal = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            normal = { textColor = new Color(0.92f, 0.94f, 0.98f, 0.96f) }
        };
        _styleSelected = new GUIStyle(_styleNormal)
        {
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.93f, 0.62f, 1f) }
        };
        _badgeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.08f, 0.08f, 0.12f, 1f) }
        };
        _hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(1f, 0.92f, 0.72f, 0.85f) }
        };
    }

    private static string StripKeyPrefix(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string s = raw.Trim();
        if (s.StartsWith("[E]", StringComparison.OrdinalIgnoreCase))
        {
            return s.Substring(3).Trim();
        }
        return s;
    }

    private void OnGUI()
    {
        _drawnRects.Clear();
        if (_entries.Count == 0 || IsBlocked()) return;

        InitStyles();
        int prevDepth = GUI.depth;
        GUI.depth = -250;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        bool mobileMode = MobileControls25D.IsVisible;

        float w = Mathf.Min(mobileMode ? 286f : 300f, safe.width * 0.44f);
        float h = mobileMode ? 46f : 40f;
        float gap = 7f;
        float x = safe.xMax - w - 18f;
        // On mobile, sit cleanly above the right combat buttons & radial skill arc
        float bottomY = mobileMode ? (safe.yMax - 252f * Mathf.Clamp(Mathf.Min(safe.width / 740f, safe.height / 420f), 0.62f, 1.0f)) : (safe.yMax - 108f);

        if (!mobileMode && _entries.Count > 1)
        {
            float hintY = bottomY - _entries.Count * (h + gap) - 18f;
            GUI.Label(new Rect(x, hintY, w, 18f), "↑/↓ Chọn  •  [E] hoặc Click", _hintStyle);
        }

        for (int i = 0; i < _entries.Count; i++)
        {
            int drawIdx = _entries.Count - 1 - i;
            float y = bottomY - drawIdx * (h + gap) - h;
            Rect r = new Rect(x, y, w, h);
            _drawnRects.Add(r);

            bool hovering = !mobileMode && r.Contains(Event.current.mousePosition);
            if (hovering) _selectedIndex = i;
            bool selected = (i == _selectedIndex);

            // Outer frame (gold glow on focused row, subtle slate border on others)
            Texture2D borderTex = selected ? _borderGold : _borderSubtle;
            float bt = selected ? 1.5f : 1f;
            GUI.DrawTexture(new Rect(r.x - bt, r.y - bt, r.width + bt * 2f, r.height + bt * 2f), borderTex);
            GUI.DrawTexture(r, selected ? _bgSelected : _bgNormal);

            // Genshin-style vertical golden accent bar on the left edge
            if (selected)
            {
                GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), _borderGold);
            }

            // Left badge: glowing diamond on mobile (clean tap cue), crisp [E] keycap on PC
            if (mobileMode)
            {
                float ds = 18f;
                GUI.DrawTexture(new Rect(r.x + 14f, r.y + (r.height - ds) * 0.5f, ds, ds), _diamondTex);
            }
            else
            {
                float ks = 24f;
                Rect kr = new Rect(r.x + 12f, r.y + (r.height - ks) * 0.5f, ks, ks);
                GUI.DrawTexture(kr, selected ? _keycapBg : _borderSubtle);
                GUI.Label(kr, "E", _badgeStyle);
            }

            string cleanLabel = StripKeyPrefix(_entries[i].label);
            GUI.Label(new Rect(r.x + 44f, r.y, r.width - 54f, r.height), cleanLabel, selected ? _styleSelected : _styleNormal);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                _selectedIndex = i;
                _lastTriggerFrame = Time.frameCount;
                _entries[i].onActivate?.Invoke();
            }
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static Texture2D MakeDiamondTex(int sz, Color col)
    {
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        float rOuter = c - 1f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = (Mathf.Abs(x - c) + Mathf.Abs(y - c)) / rOuter;
                if (d > 1f) t.SetPixel(x, y, Color.clear);
                else if (d < 0.42f) t.SetPixel(x, y, Color.Lerp(Color.white, col, 0.35f));
                else t.SetPixel(x, y, new Color(col.r, col.g, col.b, Mathf.Clamp01((1f - d) * 3.5f)));
            }
        }
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
