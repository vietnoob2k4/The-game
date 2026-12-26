using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Centralized right-side stacked interaction prompt list.
/// Prevents overlapping [E] pills and double-triggers when multiple NPCs are in range.
/// Players can select via Up/Down arrows + [E] or click directly with the mouse.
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
    private int _selectedIndex;
    private int _lastTriggerFrame = -1;
    private GameHUD25D _hud;

    private Texture2D _bgNormal;
    private Texture2D _bgSelected;
    private Texture2D _borderGold;
    private GUIStyle _styleNormal;
    private GUIStyle _styleSelected;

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
        _bgNormal = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.88f));
        _bgSelected = MakeTex(new Color(0.18f, 0.21f, 0.29f, 0.96f));
        _borderGold = MakeTex(new Color(0.95f, 0.78f, 0.36f, 1f));
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_bgNormal != null) Destroy(_bgNormal);
        if (_bgSelected != null) Destroy(_bgSelected);
        if (_borderGold != null) Destroy(_borderGold);
    }

    public void Register(object owner, string label, Action onActivate)
    {
        if (owner == null || onActivate == null) return;
        int frame = Time.frameCount;
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].owner == owner)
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

    public bool HasEntries => _entries.Count > 0 && !IsBlocked();

    public void TriggerSelected()
    {
        if (_entries.Count == 0 || IsBlocked()) return;
        int frame = Time.frameCount;
        if (_lastTriggerFrame == frame) return;
        _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _entries.Count - 1);
        _lastTriggerFrame = frame;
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

    private void OnGUI()
    {
        if (_entries.Count == 0 || IsBlocked()) return;

        if (_styleNormal == null)
        {
            _styleNormal = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.90f, 0.90f, 0.92f), background = _bgNormal },
                hover = { textColor = new Color(1f, 0.92f, 0.62f), background = _bgSelected },
                active = { textColor = Color.white, background = _bgSelected },
                padding = new RectOffset(14, 14, 6, 6)
            };
            _styleSelected = new GUIStyle(_styleNormal)
            {
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.92f, 0.58f), background = _bgSelected }
            };
        }

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        float w = Mathf.Min(290f, vw * 0.42f);
        float h = 38f;
        float gap = 6f;
        float x = vw - w - 24f;
        float bottomY = vh - 96f;

        if (_entries.Count > 1)
        {
            float hintY = bottomY - _entries.Count * (h + gap) - 18f;
            GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(1f, 0.92f, 0.70f, 0.85f) }
            };
            GUI.Label(new Rect(x, hintY, w, 18f), "↑/↓ Chọn  •  [E] hoặc Click chuột", hintStyle);
        }

        for (int i = 0; i < _entries.Count; i++)
        {
            int drawIdx = _entries.Count - 1 - i;
            float y = bottomY - drawIdx * (h + gap) - h;
            Rect r = new Rect(x, y, w, h);
            bool selected = (i == _selectedIndex);

            if (selected)
            {
                GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), _borderGold);
            }

            string prefix = selected ? "▶ " : "   ";
            string text = $"{prefix}{_entries[i].label}";
            if (GUI.Button(r, text, selected ? _styleSelected : _styleNormal))
            {
                _selectedIndex = i;
                _lastTriggerFrame = Time.frameCount;
                _entries[i].onActivate?.Invoke();
            }
        }

        ResponsiveGUI25D.End(prevMatrix);
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}
