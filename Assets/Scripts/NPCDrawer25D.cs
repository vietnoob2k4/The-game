using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Unified animated bottom slide-up dialogue drawer for all NPCs.
/// Supports NPC portrait (drawn directly from its Sprite), message text, and custom action buttons
/// (e.g., Mở shop, Tập nhanh, Nước tăng lực, Nói chuyện, Đóng).
/// </summary>
[DisallowMultipleComponent]
public class NPCDrawer25D : MonoBehaviour
{
    public struct DrawerAction
    {
        public string label;
        public Action onClick;
        public bool primary;

        public DrawerAction(string label, Action onClick, bool primary = false)
        {
            this.label = label;
            this.onClick = onClick;
            this.primary = primary;
        }
    }

    private static NPCDrawer25D _instance;
    public static NPCDrawer25D Instance => _instance;

    [SerializeField] private GameHUD25D hud;
    [SerializeField, Min(0.05f)] private float slideDuration = 0.22f;

    private UnityEngine.Object _owner;
    private string _npcName = "";
    private string _message = "";
    private Sprite _portrait;
    private readonly List<DrawerAction> _actions = new List<DrawerAction>();
    private bool _isOpen;
    private float _animT; // 0 = hidden below screen, 1 = fully raised

    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _goldBorder;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _primaryBg;
    private Texture2D _primaryHoverBg;
    private GUIStyle _nameStyle;
    private GUIStyle _msgStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _primaryBtnStyle;

    public bool IsOpen => _isOpen;
    public bool IsOwner(UnityEngine.Object owner) => _isOpen && _owner == owner;

    public static NPCDrawer25D EnsureInstance(GameHUD25D fallbackHud = null)
    {
        if (_instance != null) return _instance;
        _instance = FindAnyObjectByType<NPCDrawer25D>();
        if (_instance != null) return _instance;

        GameObject host = fallbackHud != null ? fallbackHud.gameObject : new GameObject("NPCDrawer");
        _instance = host.AddComponent<NPCDrawer25D>();
        if (fallbackHud != null) _instance.hud = fallbackHud;
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();

        _panelBg = MakeTex(new Color(0.09f, 0.10f, 0.14f, 0.96f));
        _headerBg = MakeTex(new Color(0.14f, 0.16f, 0.22f, 1f));
        _goldBorder = MakeTex(new Color(0.92f, 0.74f, 0.35f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.26f, 0.34f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.35f, 0.46f, 1f));
        _primaryBg = MakeTex(new Color(0.22f, 0.52f, 0.35f, 1f));
        _primaryHoverBg = MakeTex(new Color(0.28f, 0.64f, 0.43f, 1f));
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        Destroy(_panelBg);
        Destroy(_headerBg);
        Destroy(_goldBorder);
        Destroy(_btnBg);
        Destroy(_btnHoverBg);
        Destroy(_primaryBg);
        Destroy(_primaryHoverBg);
    }

    public void Open(UnityEngine.Object owner, string npcName, string message, Sprite portrait, IList<DrawerAction> actions)
    {
        _owner = owner;
        _npcName = npcName ?? "";
        _message = message ?? "";
        _portrait = portrait;
        _actions.Clear();
        if (actions != null)
        {
            for (int i = 0; i < actions.Count; i++)
            {
                _actions.Add(actions[i]);
            }
        }
        _isOpen = true;
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    public void SetMessage(string message)
    {
        _message = message ?? "";
    }

    public void SetPortrait(Sprite portrait)
    {
        _portrait = portrait;
    }

    public void Close(UnityEngine.Object owner = null)
    {
        if (owner != null && _owner != owner) return;
        if (!_isOpen) return;
        _isOpen = false;
        _owner = null;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private void Update()
    {
        float target = _isOpen ? 1f : 0f;
        float speed = 1f / Mathf.Max(0.05f, slideDuration);
        _animT = Mathf.MoveTowards(_animT, target, Time.deltaTime * speed);

        if (_isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    private void InitStyles()
    {
        if (_nameStyle != null) return;
        _nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.96f, 0.82f, 0.42f) }
        };
        _msgStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = new Color(0.95f, 0.96f, 0.98f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(14, 14, 6, 6),
            normal = { textColor = Color.white, background = _btnBg },
            hover = { textColor = new Color(1f, 0.93f, 0.68f), background = _btnHoverBg }
        };
        _primaryBtnStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = Color.white, background = _primaryBg },
            hover = { textColor = new Color(1f, 0.96f, 0.72f), background = _primaryHoverBg }
        };
    }

    private void OnGUI()
    {
        if (_animT <= 0.001f) return;
        InitStyles();

        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);

        float eased = Mathf.SmoothStep(0f, 1f, _animT);
        float w = Mathf.Min(780f, vw - 28f);
        float h = 154f;
        float x = (vw - w) * 0.5f;
        float hiddenY = vh + 14f;
        float shownY = vh - h - 16f;
        float y = Mathf.Lerp(hiddenY, shownY, eased);

        Rect panel = new Rect(x, y, w, h);
        DrawBordered(panel, _panelBg, _goldBorder, 2f);

        // Header strip with NPC name
        Rect header = new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, 30f);
        GUI.DrawTexture(header, _headerBg);
        GUI.Label(new Rect(header.x + 14f, header.y, header.width - 28f, header.height), _npcName, _nameStyle);

        // Optional portrait on left
        float textX = panel.x + 16f;
        if (_portrait != null && _portrait.texture != null)
        {
            float pSize = 98f;
            Rect pr = new Rect(panel.x + 14f, header.yMax + 10f, pSize, pSize);
            DrawBordered(pr, _headerBg, _goldBorder, 1.5f);
            Rect sr = _portrait.textureRect;
            Texture tex = _portrait.texture;
            Rect uv = new Rect(sr.x / tex.width, sr.y / tex.height, sr.width / tex.width, sr.height / tex.height);
            GUI.DrawTextureWithTexCoords(new Rect(pr.x + 4f, pr.y + 4f, pr.width - 8f, pr.height - 8f), tex, uv, true);
            textX = pr.xMax + 14f;
        }

        // Message body
        float textW = panel.xMax - textX - 16f;
        GUI.Label(new Rect(textX, header.yMax + 12f, textW, 60f), _message, _msgStyle);

        // Action buttons row (right-aligned along bottom of drawer)
        float bx = panel.xMax - 14f;
        float by = panel.yMax - 42f;
        float bh = 30f;
        for (int i = _actions.Count - 1; i >= 0; i--)
        {
            DrawerAction act = _actions[i];
            GUIStyle style = act.primary ? _primaryBtnStyle : _btnStyle;
            float bw = Mathf.Max(82f, style.CalcSize(new GUIContent(act.label)).x + 14f);
            bx -= bw;
            if (GUI.Button(new Rect(bx, by, bw, bh), act.label, style))
            {
                act.onClick?.Invoke();
                break; // Callback may modify/close drawer
            }
            bx -= 8f;
        }

        ResponsiveGUI25D.End(prev);
    }

    private void DrawBordered(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
