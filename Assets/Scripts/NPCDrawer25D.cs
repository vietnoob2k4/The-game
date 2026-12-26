using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Clean, minimal bottom slide-up dialogue drawer for all NPCs.
/// Uses only the NPC's front-facing sprite as the portrait on the left,
/// simple dark-slate frame, NPC name, dialogue text, and wrapped action buttons.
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
    [SerializeField, Min(0.05f)] private float slideDuration = 0.16f;

    private UnityEngine.Object _owner;
    private string _npcName = "";
    private string _message = "";
    private Sprite _portrait;
    private readonly List<DrawerAction> _actions = new List<DrawerAction>();
    private bool _isOpen;
    private float _animT;
    private Vector2 _actionsScroll;

    private Texture2D _panelBg;
    private Texture2D _portraitBg;
    private Texture2D _borderTex;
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

        _panelBg = MakeTex(new Color(0.06f, 0.08f, 0.13f, 0.93f));
        _portraitBg = MakeTex(new Color(0.11f, 0.14f, 0.21f, 0.96f));
        _borderTex = MakeTex(new Color(0.36f, 0.42f, 0.54f, 0.95f));
        _btnBg = MakeTex(new Color(0.16f, 0.20f, 0.29f, 1f));
        _btnHoverBg = MakeTex(new Color(0.24f, 0.30f, 0.42f, 1f));
        _primaryBg = MakeTex(new Color(0.18f, 0.48f, 0.34f, 1f));
        _primaryHoverBg = MakeTex(new Color(0.24f, 0.58f, 0.42f, 1f));
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        if (_panelBg != null) Destroy(_panelBg);
        if (_portraitBg != null) Destroy(_portraitBg);
        if (_borderTex != null) Destroy(_borderTex);
        if (_btnBg != null) Destroy(_btnBg);
        if (_btnHoverBg != null) Destroy(_btnHoverBg);
        if (_primaryBg != null) Destroy(_primaryBg);
        if (_primaryHoverBg != null) Destroy(_primaryHoverBg);
    }

    public void Open(UnityEngine.Object owner, string npcName, string message, Sprite portrait, IList<DrawerAction> actions)
    {
        _owner = owner;
        _npcName = npcName ?? "";
        _message = message ?? "";
        _portrait = portrait;
        _actionsScroll = Vector2.zero;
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
            normal = { textColor = new Color(0.95f, 0.85f, 0.52f) }
        };
        _msgStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = new Color(0.93f, 0.95f, 0.98f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset(12, 12, 5, 5),
            normal = { textColor = new Color(0.93f, 0.95f, 0.98f), background = _btnBg },
            hover = { textColor = Color.white, background = _btnHoverBg },
            active = { textColor = Color.white, background = _btnHoverBg }
        };
        _primaryBtnStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = Color.white, background = _primaryBg },
            hover = { textColor = Color.white, background = _primaryHoverBg },
            active = { textColor = Color.white, background = _primaryHoverBg }
        };
    }

    private void OnGUI()
    {
        if (_animT <= 0.001f) return;
        InitStyles();

        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        float eased = Mathf.SmoothStep(0f, 1f, _animT);

        float boxW = Mathf.Min(760f, vw - 28f);
        bool hasPortrait = _portrait != null && _portrait.texture != null;
        float pSize = hasPortrait ? 92f : 0f;
        float pad = 14f;
        float textXOffset = hasPortrait ? (pad + pSize + 14f) : pad;
        float textW = Mathf.Max(180f, boxW - textXOffset - pad);

        // Wrap action buttons cleanly so they never overflow horizontally
        const float bh = 30f;
        const float gapX = 8f;
        const float gapY = 6f;
        var rows = new List<List<(int idx, float width)>>();
        var currentRow = new List<(int idx, float width)>();
        float rowUsed = 0f;

        for (int i = 0; i < _actions.Count; i++)
        {
            DrawerAction act = _actions[i];
            GUIStyle style = act.primary ? _primaryBtnStyle : _btnStyle;
            float desiredW = Mathf.Clamp(style.CalcSize(new GUIContent(act.label)).x + 12f, 74f, textW);
            float needed = currentRow.Count == 0 ? desiredW : (gapX + desiredW);
            if (currentRow.Count > 0 && rowUsed + needed > textW)
            {
                rows.Add(currentRow);
                currentRow = new List<(int idx, float width)>();
                rowUsed = 0f;
                needed = desiredW;
            }
            currentRow.Add((i, desiredW));
            rowUsed += needed;
        }
        if (currentRow.Count > 0) rows.Add(currentRow);

        float nameH = 22f;
        float msgH = Mathf.Max(40f, _msgStyle.CalcHeight(new GUIContent(_message), textW) + 4f);
        float totalActionsH = rows.Count > 0 ? (rows.Count * bh + (rows.Count - 1) * gapY) : 0f;
        float rightContentH = nameH + 4f + msgH + (totalActionsH > 0f ? 10f + totalActionsH : 0f);
        float bodyH = Mathf.Max(hasPortrait ? pSize : 0f, rightContentH);
        float boxH = Mathf.Clamp(bodyH + pad * 2f, 120f, Mathf.Max(120f, vh - 32f));

        float boxX = (vw - boxW) * 0.5f;
        float shownY = vh - boxH - 16f;
        float boxY = Mathf.Lerp(vh + 16f, shownY, eased);

        Rect panel = new Rect(boxX, boxY, boxW, boxH);
        DrawBox(panel, _panelBg, _borderTex, 1.5f);

        // Front-facing NPC sprite portrait on the left (cropped upper body/full crisp frame)
        if (hasPortrait)
        {
            Rect pr = new Rect(panel.x + pad, panel.y + (panel.height - pSize) * 0.5f, pSize, pSize);
            DrawBox(pr, _portraitBg, _borderTex, 1f);

            Texture tex = _portrait.texture;
            Rect sr = _portrait.textureRect;
            float inner = pSize - 8f;
            float aspect = sr.width / Mathf.Max(1f, sr.height);
            float drawW = aspect >= 1f ? inner : inner * aspect;
            float drawH = aspect >= 1f ? inner / aspect : inner;
            Rect dr = new Rect(pr.x + (pSize - drawW) * 0.5f, pr.y + (pSize - drawH) * 0.5f, drawW, drawH);
            Rect uv = new Rect(sr.x / tex.width, sr.y / tex.height, sr.width / tex.width, sr.height / tex.height);
            GUI.DrawTextureWithTexCoords(dr, tex, uv, true);
        }

        // NPC name & dialogue text
        float tx = panel.x + textXOffset;
        float ty = panel.y + pad;
        GUI.Label(new Rect(tx, ty, textW, nameH), _npcName, _nameStyle);

        float maxMsgH = Mathf.Max(36f, panel.yMax - pad - (ty + nameH + 4f) - Mathf.Min(totalActionsH, 96f) - (totalActionsH > 0f ? 10f : 0f));
        float shownMsgH = Mathf.Min(msgH, maxMsgH);
        GUI.Label(new Rect(tx, ty + nameH + 4f, textW, shownMsgH), _message, _msgStyle);

        // Compact right-aligned wrapped action buttons
        if (rows.Count > 0)
        {
            float actionsTop = Mathf.Max(ty + nameH + 4f + shownMsgH + 8f, panel.yMax - pad - totalActionsH);
            float availH = Mathf.Max(bh, panel.yMax - pad - actionsTop);
            Rect viewRect = new Rect(tx, actionsTop, textW, availH);
            bool needScroll = totalActionsH > availH + 1f;
            float contentW = needScroll ? Mathf.Max(80f, textW - 16f) : textW;

            if (needScroll)
                _actionsScroll = GUI.BeginScrollView(viewRect, _actionsScroll, new Rect(0f, 0f, contentW, totalActionsH));
            else
                GUI.BeginGroup(viewRect);

            bool clicked = false;
            for (int r = 0; r < rows.Count && !clicked; r++)
            {
                var row = rows[r];
                float rowW = 0f;
                for (int j = 0; j < row.Count; j++)
                    rowW += row[j].width + (j > 0 ? gapX : 0f);
                float bx = Mathf.Max(0f, contentW - rowW);
                float by = r * (bh + gapY);

                for (int j = 0; j < row.Count; j++)
                {
                    DrawerAction act = _actions[row[j].idx];
                    float bw = Mathf.Min(row[j].width, contentW);
                    GUIStyle style = act.primary ? _primaryBtnStyle : _btnStyle;
                    if (GUI.Button(new Rect(bx, by, bw, bh), act.label, style))
                    {
                        act.onClick?.Invoke();
                        clicked = true;
                        break;
                    }
                    bx += bw + gapX;
                }
            }

            if (needScroll) GUI.EndScrollView();
            else GUI.EndGroup();
        }

        ResponsiveGUI25D.End(prev);
    }

    private static void DrawBox(Rect rect, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + t, rect.y + t, rect.width - t * 2f, rect.height - t * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
