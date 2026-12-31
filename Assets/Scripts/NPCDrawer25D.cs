using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Full-width JRPG / Visual Novel style bottom dialogue drawer for all NPCs.
/// Spans edge-to-edge across the bottom of the screen with a translucent dark-slate frame,
/// gold ornamental border, floating nameplate above the bar, wrapped action buttons on the right,
/// and a large front-facing character sprite rising over the left side on top of the drawer.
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
    /// <summary>Fired whenever any NPC opens the dialogue drawer (owner, npcName).</summary>
    public static event Action<UnityEngine.Object, string> OnAnyDrawerOpened;

    [SerializeField] private GameHUD25D hud;
    [SerializeField, Min(0.05f)] private float slideDuration = 0.18f;

    private UnityEngine.Object _owner;
    private string _npcName = "";
    private string _message = "";
    private Sprite _portrait;
    private readonly List<DrawerAction> _actions = new List<DrawerAction>();
    private bool _isOpen;
    private float _animT;
    private Vector2 _actionsScroll;

    private Texture2D _panelBg;
    private Texture2D _nameplateBg;
    private Texture2D _goldBorderTex;
    private Texture2D _innerLineTex;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _primaryBg;
    private Texture2D _primaryHoverBg;

    private GUIStyle _nameStyle;
    private GUIStyle _msgStyle;
    private GUIStyle _msgShadowStyle;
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

        _panelBg = MakeTex(new Color(0.04f, 0.05f, 0.09f, 0.84f));
        _nameplateBg = MakeTex(new Color(0.06f, 0.07f, 0.12f, 0.90f));
        _goldBorderTex = MakeTex(new Color(0.84f, 0.72f, 0.44f, 0.94f));
        _innerLineTex = MakeTex(new Color(0.32f, 0.37f, 0.48f, 0.60f));
        _btnBg = MakeTex(new Color(0.16f, 0.19f, 0.27f, 0.96f));
        _btnHoverBg = MakeTex(new Color(0.26f, 0.31f, 0.43f, 1f));
        _primaryBg = MakeTex(new Color(0.16f, 0.50f, 0.34f, 0.98f));
        _primaryHoverBg = MakeTex(new Color(0.22f, 0.62f, 0.42f, 1f));
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        if (_panelBg != null) Destroy(_panelBg);
        if (_nameplateBg != null) Destroy(_nameplateBg);
        if (_goldBorderTex != null) Destroy(_goldBorderTex);
        if (_innerLineTex != null) Destroy(_innerLineTex);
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
        _portrait = NpcAvatarLoader25D.ResolvePortrait(owner, portrait);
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
        FriendshipSystem25D.AugmentDrawerActions(owner, _npcName, _portrait, _actions);
        OnAnyDrawerOpened?.Invoke(owner, _npcName);
    }

    public void ReplaceActions(IList<DrawerAction> actions)
    {
        _actions.Clear();
        if (actions != null)
        {
            for (int i = 0; i < actions.Count; i++) _actions.Add(actions[i]);
        }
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
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(14, 14, 2, 2),
            normal = { textColor = new Color(1.0f, 0.90f, 0.56f) }
        };
        _msgStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            normal = { textColor = new Color(0.96f, 0.97f, 0.99f) }
        };
        _msgShadowStyle = new GUIStyle(_msgStyle)
        {
            normal = { textColor = new Color(0f, 0f, 0f, 0.72f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            padding = new RectOffset(14, 14, 6, 6),
            normal = { textColor = new Color(0.94f, 0.96f, 0.99f), background = _btnBg },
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

        int prevDepth = GUI.depth;
        GUI.depth = -180;
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        float eased = Mathf.SmoothStep(0f, 1f, _animT);

        // Compute front-facing overlapping character bust geometry first so text stays cleanly clear
        bool hasPortrait = _portrait != null && _portrait.texture != null;
        float drawW = 0f;
        float drawH = 0f;
        float spriteX = 0f;
        float spriteY = 0f;
        if (hasPortrait)
        {
            Rect sr = _portrait.textureRect;
            float aspect = sr.width / Mathf.Max(1f, sr.height);
            float maxH = Mathf.Clamp(safe.height * 0.68f, 200f, 520f);
            float maxW = Mathf.Clamp(safe.width * 0.28f, 130f, 390f);
            drawH = maxH;
            drawW = drawH * aspect;
            if (drawW > maxW)
            {
                drawW = maxW;
                drawH = drawW / Mathf.Max(0.1f, aspect);
            }
            float targetSpriteX = safe.x + 14f;
            spriteX = Mathf.Lerp(-drawW * 0.55f, targetSpriteX, eased);
            // Slightly grounded past bottom edge so the character rises boldly over the drawer
            spriteY = vh - drawH + 18f;
        }

        // Full-width bottom dialogue drawer spanning edge-to-edge while text/buttons stay strictly inside safe area!
        float rightPad = 24f;
        float textStartX = hasPortrait ? Mathf.Clamp(safe.x + drawW + 24f, safe.x + 150f, safe.x + safe.width * 0.34f) : (safe.x + 28f);
        float textW = Mathf.Max(180f, safe.xMax - rightPad - textStartX);

        // Wrap action buttons cleanly
        const float bh = 36f;
        const float gapX = 10f;
        const float gapY = 8f;
        var rows = new List<List<(int idx, float width)>>();
        var currentRow = new List<(int idx, float width)>();
        float rowUsed = 0f;

        for (int i = 0; i < _actions.Count; i++)
        {
            DrawerAction act = _actions[i];
            GUIStyle style = act.primary ? _primaryBtnStyle : _btnStyle;
            float desiredW = Mathf.Clamp(style.CalcSize(new GUIContent(act.label)).x + 14f, 88f, textW);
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

        float msgH = Mathf.Max(52f, _msgStyle.CalcHeight(new GUIContent(_message), textW) + 6f);
        float totalActionsH = rows.Count > 0 ? (rows.Count * bh + (rows.Count - 1) * gapY) : 0f;
        float bottomSafePad = Mathf.Max(16f, (vh - safe.yMax) + 10f);
        float neededBoxH = 22f + msgH + (totalActionsH > 0f ? 14f + totalActionsH : 0f) + bottomSafePad;
        float boxH = Mathf.Clamp(neededBoxH, 168f, Mathf.Min(260f, safe.height * 0.42f + (vh - safe.yMax)));

        float shownY = vh - boxH;
        float boxY = Mathf.Lerp(vh + 20f, shownY, eased);

        // 1. Full-width bottom drawer panel (drawn behind the standing character!)
        Rect panel = new Rect(0f, boxY, vw, boxH);
        GUI.DrawTexture(panel, _panelBg);
        // Crisp ornamental gold top bar + inner hairline + bottom edge trim
        GUI.DrawTexture(new Rect(0f, boxY, vw, 2.5f), _goldBorderTex);
        GUI.DrawTexture(new Rect(0f, boxY + 5f, vw, 1f), _innerLineTex);
        GUI.DrawTexture(new Rect(0f, vh - 2f, vw, 2f), _goldBorderTex);

        // 2. Floating nameplate box perched cleanly above the dialogue bar (right of portrait)
        if (!string.IsNullOrEmpty(_npcName))
        {
            float nameW = Mathf.Clamp(_nameStyle.CalcSize(new GUIContent(_npcName)).x + 28f, 160f, Mathf.Min(480f, textW));
            float nameH = 36f;
            Rect plate = new Rect(textStartX, boxY - nameH - 4f, nameW, nameH);
            DrawOrnamentalBox(plate, _nameplateBg, _goldBorderTex, _innerLineTex, 2f);
            GUI.Label(plate, _npcName, _nameStyle);
        }

        // 3. Dialogue text with subtle dark shadow for effortless readability
        float msgTop = boxY + 20f;
        float maxMsgH = Mathf.Max(44f, (boxY + boxH - 18f) - msgTop - Mathf.Min(totalActionsH, 108f) - (totalActionsH > 0f ? 10f : 0f));
        float shownMsgH = Mathf.Min(msgH, maxMsgH);
        Rect msgRect = new Rect(textStartX, msgTop, textW, shownMsgH);
        GUI.Label(new Rect(msgRect.x + 1.5f, msgRect.y + 1.5f, msgRect.width, msgRect.height), _message, _msgShadowStyle);
        GUI.Label(msgRect, _message, _msgStyle);

        // 4. Right-aligned wrapped action buttons inside the bottom of the drawer
        if (rows.Count > 0)
        {
            float actionsTop = Mathf.Max(msgTop + shownMsgH + 8f, boxY + boxH - 16f - totalActionsH);
            float availH = Mathf.Max(bh, boxY + boxH - 14f - actionsTop);
            Rect viewRect = new Rect(textStartX, actionsTop, textW, availH);
            bool needScroll = totalActionsH > availH + 1f;
            float contentW = needScroll ? Mathf.Max(100f, textW - 18f) : textW;

            if (needScroll)
                _actionsScroll = TouchScrollView25D.BeginScrollView(viewRect, _actionsScroll, new Rect(0f, 0f, contentW, totalActionsH));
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

        // 5. Large front-facing character sprite drawn LAST so it stands boldly OVER the drawer!
        if (hasPortrait)
        {
            Texture tex = _portrait.texture;
            Rect sr = _portrait.textureRect;
            // Half-texel UV inset prevents any 1px bleed from adjacent sprite-sheet cells
            Rect uv = new Rect(
                (sr.x + 0.5f) / tex.width,
                (sr.y + 0.5f) / tex.height,
                Mathf.Max(0f, sr.width - 1f) / tex.width,
                Mathf.Max(0f, sr.height - 1f) / tex.height
            );

            Color prevColor = GUI.color;
            // Soft dark silhouette drop shadow so the character pops dramatically off the scene & drawer
            GUI.color = new Color(0f, 0f, 0f, 0.34f * eased);
            GUI.DrawTextureWithTexCoords(new Rect(spriteX + 5f, spriteY + 5f, drawW, drawH), tex, uv, true);
            // Crisp full-opacity front-facing sprite overlapping the drawer
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(eased * 1.15f));
            GUI.DrawTextureWithTexCoords(new Rect(spriteX, spriteY, drawW, drawH), tex, uv, true);
            GUI.color = prevColor;
        }

        ResponsiveGUI25D.End(prev);
        GUI.depth = prevDepth;
    }

    private static void DrawOrnamentalBox(Rect rect, Texture2D bg, Texture2D border, Texture2D inner, float t)
    {
        GUI.DrawTexture(rect, border);
        Rect mid = new Rect(rect.x + t, rect.y + t, rect.width - t * 2f, rect.height - t * 2f);
        GUI.DrawTexture(mid, bg);
        GUI.DrawTexture(new Rect(mid.x + 2f, mid.y + 2f, mid.width - 4f, 1f), inner);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
