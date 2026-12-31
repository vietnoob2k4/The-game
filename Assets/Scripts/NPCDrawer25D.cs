using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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

    // ---- Story-mode scripted conversation (data-driven, see StoryDialogue25D) ----
    private StoryDialogueEntry _storyEntry;
    private int _storyIndex;
    private List<DrawerAction> _storyBackupActions;
    private string _speakerOverride = "";
    private int _speakerKind;              // 0 = NPC, 1 = player, 2 = narrator
    private int _openFrame = -1;
    private int _storyAdvanceFrame = -1;
    private Sprite _basePortrait;
    private bool _isStandaloneStory;
    private Action _storyOnFinished;
    private Action _storyOnDismissed;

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
    private GUIStyle _msgPlayerStyle;
    private GUIStyle _msgNarratorStyle;

    public bool IsOpen => _isOpen;
    public bool IsStoryActive => _storyEntry != null;
    private string DisplayName => _speakerKind == 2 ? "" : (string.IsNullOrEmpty(_speakerOverride) ? _npcName : _speakerOverride);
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

    private static readonly Regex PlayerPlaceholderRegex = new Regex(@"\{(?:player|name)\}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex GreetingTargetRegex = new Regex(
        @"\b(Chào|chào|Xin chào|xin chào|Cảm ơn|cảm ơn|Tạm biệt|tạm biệt)\s+(bạn|em|cậu|cưng|anh|chị|ngươi|lữ khách)\b",
        RegexOptions.Compiled);
    private static readonly Regex GreetingBareRegex = new Regex(
        @"^(Xin chào|Chào)(?=[!.,]|$)",
        RegexOptions.Compiled);
    private static readonly Regex VocativeEndRegex = new Regex(
        @"\b(nha|nhé|hả|đấy|nhỉ|nào)\s+(bạn|em|cậu|cưng|anh)\b(?=[!.,?…\s]|$)",
        RegexOptions.Compiled);
    private static readonly Regex VocativeOiRegex = new Regex(
        @"(^|[.!?\n]\s*)(Anh|Em|Cậu|Bạn|Cưng)\s+ơi\b",
        RegexOptions.Compiled);
    private static readonly Regex HereYouAreRegex = new Regex(
        @"\b(Ôi|ôi)\s+(em|cậu|bạn)\s+đây rồi\b",
        RegexOptions.Compiled);

    /// <summary>
    /// Personalizes NPC dialogue lines with the player's chosen name:
    /// 1) Replaces explicit {player} / {name} placeholders.
    /// 2) When a custom name is set and an NPC is speaking, replaces common Vietnamese
    ///    greeting/vocative pronouns safely without breaking normal nouns.
    /// 3) On the opening line only (ensureGreeting=true), prefixes "{Name}, " if no replacement happened.
    /// </summary>
    public static string ApplyPlayerName(string text, bool isNpcLine, bool ensureGreeting = false)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string playerName = GameSaveSystem25D.PlayerName;
        bool hasCustom = GameSaveSystem25D.HasCustomPlayerName;
        string replacementName = hasCustom ? playerName : "bạn";

        string result = PlayerPlaceholderRegex.Replace(text, replacementName);
        if (!isNpcLine || !hasCustom) return result;

        string before = result;
        string safeName = playerName.Replace("$", "$$");
        result = GreetingTargetRegex.Replace(result, $"$1 {safeName}");
        result = GreetingBareRegex.Replace(result, $"$1 {safeName}");
        result = VocativeEndRegex.Replace(result, $"$1 {safeName}");
        result = VocativeOiRegex.Replace(result, $"$1{safeName} ơi");
        result = HereYouAreRegex.Replace(result, $"$1 {safeName} đây rồi");

        bool modified = !string.Equals(before, result, StringComparison.Ordinal);
        bool alreadyHasName = result.IndexOf(playerName, StringComparison.OrdinalIgnoreCase) >= 0;
        if (ensureGreeting && !modified && !alreadyHasName)
        {
            string trimmed = result.TrimStart();
            bool skipPrefix = trimmed.Length == 0 ||
                              trimmed.StartsWith("(") ||
                              trimmed.StartsWith("...") ||
                              trimmed.StartsWith("…") ||
                              trimmed.StartsWith("A,") ||
                              trimmed.StartsWith("Ô,") ||
                              trimmed.StartsWith("Ư") ||
                              trimmed.StartsWith("Ơ") ||
                              trimmed.StartsWith("Ôi");
            if (!skipPrefix)
            {
                result = $"{playerName}, {trimmed}";
            }
        }
        return result;
    }

    public void Open(UnityEngine.Object owner, string npcName, string message, Sprite portrait, IList<DrawerAction> actions)
    {
        _owner = owner;
        _npcName = StoryDialogue25D.ResolveNpcDisplayName(owner, npcName ?? "");
        _message = ApplyPlayerName(message, isNpcLine: true, ensureGreeting: true);
        _storyEntry = null;
        _storyBackupActions = null;
        _isStandaloneStory = false;
        _storyOnFinished = null;
        _storyOnDismissed = null;
        _speakerOverride = "";
        _speakerKind = 0;
        _openFrame = Time.frameCount;
        _basePortrait = NpcAvatarLoader25D.ResolvePortrait(owner, portrait);
        _portrait = _basePortrait;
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
        // Must run BEFORE OnAnyDrawerOpened: quest objectives complete on that event and would change the conditions.
        BeginStoryIfAny(owner);
        OnAnyDrawerOpened?.Invoke(owner, _npcName);
    }

    /// <summary>Opens a standalone Chapter cutscene (no NPC owner required) inside the VN dialogue drawer.</summary>
    public void OpenStandalone(UnityEngine.Object owner, StoryDialogueEntry entry, Sprite fallbackPortrait = null, Action onFinished = null, Action onDismissed = null)
    {
        if (entry == null || entry.lines == null || entry.lines.Length == 0) return;
        _owner = owner;
        _npcName = "";
        _message = "";
        _storyEntry = entry;
        _storyIndex = 0;
        _storyBackupActions = new List<DrawerAction> { new DrawerAction("Đóng", () => Close(), primary: true) };
        _isStandaloneStory = true;
        _storyOnFinished = onFinished;
        _storyOnDismissed = onDismissed;
        _speakerOverride = "";
        _speakerKind = 2;
        _openFrame = Time.frameCount;
        _basePortrait = fallbackPortrait;
        _portrait = fallbackPortrait;
        _actionsScroll = Vector2.zero;
        _actions.Clear();
        _actions.Add(new DrawerAction("Tiếp ▶", AdvanceStory, primary: true));
        _actions.Add(new DrawerAction("Bỏ qua", SkipStory));
        _isOpen = true;
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (hud != null) hud.SetExternalPanelOpen(true);
        ShowStoryLine();
    }

    // ==================== STORY-MODE SCRIPTED CONVERSATION ====================

    private void BeginStoryIfAny(UnityEngine.Object owner)
    {
        StoryDialogueEntry entry = StoryDialogue25D.Find(owner, _npcName);
        if (entry == null) return;

        _storyEntry = entry;
        _storyIndex = 0;
        _isStandaloneStory = false;
        _storyBackupActions = new List<DrawerAction>(_actions);
        _actions.Clear();
        _actions.Add(new DrawerAction("Tiếp ▶", AdvanceStory, primary: true));
        for (int i = 0; i < _storyBackupActions.Count; i++)
        {
            if (_storyBackupActions[i].label == "Nói chuyện") continue; // replaced by the scripted "Tiếp" button
            _actions.Add(_storyBackupActions[i]);
        }
        ShowStoryLine();
    }

    private void ShowStoryLine()
    {
        if (_storyEntry == null) return;
        StoryDialogueLine[] lines = _storyEntry.lines;
        _storyIndex = Mathf.Clamp(_storyIndex, 0, lines.Length - 1);
        StoryDialogueLine ln = lines[_storyIndex];

        if (!string.IsNullOrEmpty(ln.setFlag) && StoryQuestManager25D.Instance != null)
        {
            StoryQuestManager25D.Instance.SetStoryFlagSilent(ln.setFlag);
            if (_owner != null)
                _npcName = StoryDialogue25D.ResolveNpcDisplayName(_owner, _npcName);
        }

        StoryDialogue25D.GetLocalizedLine(_storyEntry, _storyIndex, out string rawSp, out string rawText);
        string sp = (rawSp ?? "").Trim();
        if (sp.Equals("player", StringComparison.OrdinalIgnoreCase) || sp.Equals("tôi", StringComparison.OrdinalIgnoreCase))
        {
            _speakerKind = 1;
            _speakerOverride = GameSaveSystem25D.HasCustomPlayerName ? GameSaveSystem25D.PlayerName : GameLocalization25D.T("Tôi", "Me");
        }
        else if (sp.Equals("narrator", StringComparison.OrdinalIgnoreCase))
        {
            _speakerKind = 2;
            _speakerOverride = "";
        }
        else
        {
            _speakerKind = 0;
            _speakerOverride = StoryDialogue25D.TranslateSpeakerName(sp); // empty = the NPC that owns the drawer
        }

        if (!string.IsNullOrEmpty(ln.portraitNpc))
        {
            if (ln.portraitNpc.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                _portrait = null;
            }
            else
            {
                Sprite swapped = NpcAvatarLoader25D.GetCustomAvatar(ln.portraitNpc);
                if (swapped != null) _portrait = swapped;
            }
        }
        else
        {
            _portrait = _basePortrait;
        }

        _message = ApplyPlayerName(rawText, isNpcLine: _speakerKind == 0, ensureGreeting: _storyIndex == 0 && _speakerKind == 0);

        if (_storyIndex >= lines.Length - 1)
        {
            FinishStory();
        }
        else if (_actions.Count > 0)
        {
            _actions[0] = new DrawerAction($"Tiếp ▶ ({_storyIndex + 1}/{lines.Length})", AdvanceStory, primary: true);
        }
    }

    private void SkipStory()
    {
        if (_storyEntry == null) return;
        StoryDialogueLine[] lines = _storyEntry.lines;
        if (lines != null)
        {
            for (int i = _storyIndex; i < lines.Length; i++)
            {
                if (!string.IsNullOrEmpty(lines[i].setFlag) && StoryQuestManager25D.Instance != null)
                    StoryQuestManager25D.Instance.SetStoryFlagSilent(lines[i].setFlag);
            }
        }
        FinishStory();
        Close();
    }

    private void AdvanceStory()
    {
        if (_storyEntry == null) return;
        _storyIndex++;
        _storyAdvanceFrame = Time.frameCount;
        ShowStoryLine();
    }

    private void FinishStory()
    {
        StoryDialogueEntry done = _storyEntry;
        Action finishedCb = _storyOnFinished;
        bool wasStandalone = _isStandaloneStory;
        // Hand the normal NPC actions (talk, shop, gift...) back once the scripted scene has ended.
        if (_storyBackupActions != null)
        {
            _actions.Clear();
            _actions.AddRange(_storyBackupActions);
        }
        _storyEntry = null;
        _storyBackupActions = null;
        _isStandaloneStory = false;
        _storyOnFinished = null;
        _storyOnDismissed = null;
        StoryDialogue25D.ApplyFinish(done);
        if (_owner != null)
            _npcName = StoryDialogue25D.ResolveNpcDisplayName(_owner, _npcName);
        if (wasStandalone) _portrait = _portrait ?? _basePortrait;
        finishedCb?.Invoke();
    }

    private void EndStorySession()
    {
        if (_storyEntry == null) return;
        if (_storyBackupActions != null)
        {
            _actions.Clear();
            _actions.AddRange(_storyBackupActions);
        }
        _storyEntry = null;
        _storyBackupActions = null;
        _speakerOverride = "";
        _speakerKind = 0;
    }

    public void ReplaceActions(IList<DrawerAction> actions)
    {
        _storyEntry = null;
        _storyBackupActions = null;
        _actions.Clear();
        if (actions != null)
        {
            for (int i = 0; i < actions.Count; i++) _actions.Add(actions[i]);
        }
    }

    public void SetMessage(string message)
    {
        bool ePressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        if (_storyEntry != null)
        {
            // The NPC script's own [E] "next line" must not overwrite the scripted conversation.
            if (ePressed) return;
            // An action button produced a result message -> leave story mode (it replays next time if unfinished).
            EndStorySession();
        }
        else if (ePressed && _storyAdvanceFrame == Time.frameCount)
        {
            return; // [E] already advanced the scripted scene this frame
        }
        _speakerOverride = "";
        _speakerKind = 0;
        _message = ApplyPlayerName(message, isNpcLine: true, ensureGreeting: false);
    }

    public void SetPortrait(Sprite portrait)
    {
        _portrait = portrait;
    }

    public void Close(UnityEngine.Object owner = null)
    {
        if (owner != null && _owner != owner) return;
        if (!_isOpen) return;
        Action dismissedCb = _storyEntry != null ? _storyOnDismissed : null;
        _isOpen = false;
        _owner = null;
        _storyEntry = null;
        _storyBackupActions = null;
        _isStandaloneStory = false;
        _storyOnFinished = null;
        _storyOnDismissed = null;
        if (hud != null) hud.SetExternalPanelOpen(false);
        dismissedCb?.Invoke();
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

        // [E] advances the scripted story conversation (any NPC type), skipping the frame that opened the drawer.
        if (_isOpen && _storyEntry != null && Time.frameCount != _openFrame &&
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            AdvanceStory();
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
        _msgPlayerStyle = new GUIStyle(_msgStyle)
        {
            normal = { textColor = new Color(0.72f, 0.90f, 1.0f) }
        };
        _msgNarratorStyle = new GUIStyle(_msgStyle)
        {
            fontStyle = FontStyle.Italic,
            normal = { textColor = new Color(1.0f, 0.93f, 0.72f) }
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
        string shownName = DisplayName;
        if (!string.IsNullOrEmpty(shownName))
        {
            float nameW = Mathf.Clamp(_nameStyle.CalcSize(new GUIContent(shownName)).x + 28f, 160f, Mathf.Min(480f, textW));
            float nameH = 36f;
            Rect plate = new Rect(textStartX, boxY - nameH - 4f, nameW, nameH);
            DrawOrnamentalBox(plate, _nameplateBg, _goldBorderTex, _innerLineTex, 2f);
            GUI.Label(plate, shownName, _nameStyle);
        }

        // 3. Dialogue text with subtle dark shadow for effortless readability
        float msgTop = boxY + 20f;
        float maxMsgH = Mathf.Max(44f, (boxY + boxH - 18f) - msgTop - Mathf.Min(totalActionsH, 108f) - (totalActionsH > 0f ? 10f : 0f));
        float shownMsgH = Mathf.Min(msgH, maxMsgH);
        Rect msgRect = new Rect(textStartX, msgTop, textW, shownMsgH);
        GUI.Label(new Rect(msgRect.x + 1.5f, msgRect.y + 1.5f, msgRect.width, msgRect.height), _message, _msgShadowStyle);
        GUI.Label(msgRect, _message, _speakerKind == 1 ? _msgPlayerStyle : (_speakerKind == 2 ? _msgNarratorStyle : _msgStyle));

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
                    if (GUI.Button(new Rect(bx, by, bw, bh), GameLocalization25D.TranslateActionLabel(act.label), style))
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
            // While the protagonist / narrator speaks, the NPC bust steps back (dimmed)
            float portraitDim = _speakerKind == 0 ? 1f : 0.42f;
            GUI.color = new Color(0f, 0f, 0f, 0.34f * eased * portraitDim);
            GUI.DrawTextureWithTexCoords(new Rect(spriteX + 5f, spriteY + 5f, drawW, drawH), tex, uv, true);
            // Crisp full-opacity front-facing sprite overlapping the drawer
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(eased * 1.15f) * portraitDim);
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
