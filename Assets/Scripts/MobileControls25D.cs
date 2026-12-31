using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Responsive multi-touch virtual controls for mobile devices (Android/iOS/Mobile WebGL),
/// also force-enableable in Settings ("Điều khiển cảm ứng: Luôn bật") for testing on PC.
/// Interactions (NPCs, doors, pickups, wardrobe, motorcycle, pillars, portals) are handled
/// exclusively through the Genshin-Impact-style stacked InteractionMenu25D rows — no separate
/// round [E] button cluttering the right side!
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public class MobileControls25D : MonoBehaviour
{
    public enum TouchMode
    {
        Auto = 0,
        AlwaysOn = 1,
        Off = 2
    }

    public static MobileControls25D Instance { get; private set; }
    public static TouchMode CurrentMode { get; set; } = TouchMode.Auto;

    public static Vector2 MoveInput { get; private set; }
    public static bool AttackPressedThisFrame { get; private set; }
    public static bool MeleePressedThisFrame { get; private set; }
    public static bool InteractPressedThisFrame => false; // Replaced by Genshin-style stacked list taps
    public static bool IsVisible { get; private set; }
    public static bool IsPointerOverControl { get; private set; }

    [Header("References")]
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private PlayerInventoryStatus25D inventory;

    private static bool _touchEverDetected;
    private readonly HashSet<int> _claimedTouchIds = new HashSet<int>();
    private int _joyTouchId = -1;

    /// <summary>
    /// Returns true if the given Touchscreen touchId is currently being used by the virtual joystick,
    /// combat/skill buttons, or interaction prompt rows so camera pinch-to-zoom ignores it.
    /// </summary>
    public static bool IsTouchClaimedByControls(int touchId)
    {
        return Instance != null && IsVisible && Instance._claimedTouchIds.Contains(touchId);
    }
    private bool _joyMouseActive;
    private Vector2 _joyCenter;
    private Vector2 _joyKnobOffset;

    private bool _attackHeld;
    private bool _meleeHeld;
    private readonly bool[] _skillHeld = new bool[6];

    private float _vw = 1280f;
    private float _vh = 720f;
    private float _guiScale = 1f;
    private Rect _joyBaseRect;
    private float _joyRadius = 74f;
    private Rect _btnAttackRect;
    private Rect _btnMeleeRect;
    private Rect _btnQuickUseRect;
    private readonly Rect[] _skillRects = new Rect[6];
    private readonly int[] _activeSkillIndices = new int[6];
    private int _activeSkillCount;
    private PlayerSkillSystem25D _skillSystem;

    private Texture2D _texJoyOuter;
    private Texture2D _texJoyKnob;
    private Texture2D _texBtnAttack;
    private Texture2D _texBtnAttackDown;
    private Texture2D _texBtnMelee;
    private Texture2D _texBtnSmall;
    private Texture2D _texBtnQuickReady;
    private Texture2D _texSkillReady;
    private Texture2D _texSkillUlt;
    private Texture2D _texSkillActive;
    private Texture2D _texSkillLocked;
    private Texture2D _texCooldownOverlay;

    private GUIStyle _lblBig;
    private GUIStyle _lblMed;
    private GUIStyle _lblSmall;
    private GUIStyle _lblTiny;
    private GUIStyle _lblQty;
    private GUIStyle _lblCd;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureOnLoad()
    {
        if (Instance != null) return;
        GameObject sys = GameObject.Find("GameSystemRoot");
        if (sys != null)
        {
            if (sys.GetComponent<MobileControls25D>() == null)
                sys.AddComponent<MobileControls25D>();
            return;
        }
        GameObject go = new GameObject("MobileControls25D");
        DontDestroyOnLoad(go);
        go.AddComponent<MobileControls25D>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveRefs();
        BuildTextures();
        RecomputeLayout();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            MoveInput = Vector2.zero;
            AttackPressedThisFrame = false;
            MeleePressedThisFrame = false;
            IsVisible = false;
            IsPointerOverControl = false;
        }
        DestroyTex(_texJoyOuter);
        DestroyTex(_texJoyKnob);
        DestroyTex(_texBtnAttack);
        DestroyTex(_texBtnAttackDown);
        DestroyTex(_texBtnMelee);
        DestroyTex(_texBtnSmall);
        DestroyTex(_texBtnQuickReady);
        DestroyTex(_texSkillReady);
        DestroyTex(_texSkillUlt);
        DestroyTex(_texSkillActive);
        DestroyTex(_texSkillLocked);
        DestroyTex(_texCooldownOverlay);
    }

    private void ResolveRefs()
    {
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_skillSystem == null && inventory != null) _skillSystem = inventory.GetComponent<PlayerSkillSystem25D>();
        if (_skillSystem == null) _skillSystem = FindAnyObjectByType<PlayerSkillSystem25D>(FindObjectsInactive.Include);
    }

    private bool ShowSkillArc => _skillSystem != null && _skillSystem.HasVisitedFantasia;

    public static bool ShouldShowForPlatform()
    {
        if (CurrentMode == TouchMode.AlwaysOn) return true;
        if (CurrentMode == TouchMode.Off) return false;
        if (Application.isMobilePlatform || _touchEverDetected) return true;
        if (Touchscreen.current != null && SystemInfo.deviceType == DeviceType.Handheld)
        {
            _touchEverDetected = true;
            return true;
        }
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            _touchEverDetected = true;
            return true;
        }
        return false;
    }

    private void Update()
    {
        AttackPressedThisFrame = false;
        MeleePressedThisFrame = false;

        ResolveRefs();

        bool blocked = GameTitleMenu25D.IsOverlayOpen ||
                       (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen) ||
                       (hud != null && hud.IsAnyPanelOpen);

        IsVisible = ShouldShowForPlatform() && !blocked;

        if (!IsVisible)
        {
            MoveInput = Vector2.zero;
            _joyTouchId = -1;
            _joyMouseActive = false;
            _joyKnobOffset = Vector2.zero;
            _attackHeld = _meleeHeld = false;
            for (int i = 0; i < _skillHeld.Length; i++) _skillHeld[i] = false;
            IsPointerOverControl = false;
            return;
        }

        RecomputeLayout();
        PollTouchAndMouse();
    }

    private void RecomputeLayout()
    {
        float sx = Screen.width / 1280f;
        float sy = Screen.height / 720f;
        Rect sa = Screen.safeArea;
        float bw = (sa.width >= 64f && sa.width <= Screen.width) ? sa.width : Screen.width;
        float bh = (sa.height >= 64f && sa.height <= Screen.height) ? sa.height : Screen.height;
        sx = bw / 1280f;
        sy = bh / 720f;
        _guiScale = Mathf.Clamp(Mathf.Min(sx, sy) * Mathf.Clamp(ResponsiveGUI25D.UserScaleMultiplier, 0.75f, 1.35f), 0.36f, 2.60f);
        _vw = Screen.width / _guiScale;
        _vh = Screen.height / _guiScale;
        ApplySafeLayout(ResponsiveGUI25D.GetSafeRect(_vw, _vh));
    }

    private void ApplySafeLayout(Rect safe)
    {
        float ctrlScale = Mathf.Clamp(Mathf.Min(safe.width / 740f, safe.height / 420f), 0.62f, 1.0f);
        _joyRadius = 74f * ctrlScale;
        _joyCenter = new Vector2(safe.x + 52f * ctrlScale + _joyRadius, safe.yMax - 52f * ctrlScale - _joyRadius);
        _joyBaseRect = new Rect(_joyCenter.x - _joyRadius, _joyCenter.y - _joyRadius, _joyRadius * 2f, _joyRadius * 2f);

        float rx = safe.xMax;
        float ry = safe.yMax;
        if (ShowSkillArc)
        {
            _btnAttackRect = RectCentered(rx - 88f * ctrlScale, ry - 76f * ctrlScale, 96f * ctrlScale);
            _btnMeleeRect = RectCentered(rx - 32f * ctrlScale, ry - 148f * ctrlScale, 46f * ctrlScale);
            _btnQuickUseRect = RectCentered(rx - 174f * ctrlScale, ry - 214f * ctrlScale, 48f * ctrlScale);

            Rect[] slotTemplates =
            {
                RectCentered(rx - 184f * ctrlScale, ry - 66f * ctrlScale, 56f * ctrlScale),
                RectCentered(rx - 160f * ctrlScale, ry - 138f * ctrlScale, 56f * ctrlScale),
                RectCentered(rx - 94f * ctrlScale, ry - 178f * ctrlScale, 56f * ctrlScale),
                RectCentered(rx - 254f * ctrlScale, ry - 56f * ctrlScale, 52f * ctrlScale),
                RectCentered(rx - 320f * ctrlScale, ry - 56f * ctrlScale, 52f * ctrlScale),
                RectCentered(rx - 234f * ctrlScale, ry - 134f * ctrlScale, 58f * ctrlScale),
            };
            _activeSkillCount = 0;
            for (int i = 0; i < _skillRects.Length; i++) _skillRects[i] = Rect.zero;
            if (_skillSystem != null)
            {
                for (int i = 0; i < PlayerSkillSystem25D.SkillDefs.Length && _activeSkillCount < slotTemplates.Length; i++)
                {
                    if (_skillSystem.GetSkillLevel(PlayerSkillSystem25D.SkillDefs[i].id) > 0)
                    {
                        _activeSkillIndices[_activeSkillCount] = i;
                        _skillRects[_activeSkillCount] = slotTemplates[_activeSkillCount];
                        _activeSkillCount++;
                    }
                }
            }
        }
        else
        {
            float atkSz = 102f * ctrlScale;
            float melSz = 78f * ctrlScale;
            float qSz = 66f * ctrlScale;
            _btnAttackRect = new Rect(rx - 32f * ctrlScale - atkSz, ry - 30f * ctrlScale - atkSz, atkSz, atkSz);
            _btnMeleeRect = new Rect(rx - 146f * ctrlScale - melSz, ry - 40f * ctrlScale - melSz, melSz, melSz);
            _btnQuickUseRect = new Rect(rx - 50f * ctrlScale - qSz, ry - 148f * ctrlScale - qSz, qSz, qSz);
            _activeSkillCount = 0;
            for (int i = 0; i < _skillRects.Length; i++) _skillRects[i] = Rect.zero;
        }
    }

    private static Rect RectCentered(float cx, float cy, float size)
    {
        return new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size);
    }

    private static bool ContainsCircle(Rect r, Vector2 vp)
    {
        if (r.width <= 0f || r.height <= 0f) return false;
        Vector2 c = r.center;
        float rad = r.width * 0.54f;
        return (vp - c).sqrMagnitude <= rad * rad;
    }

    private Vector2 ScreenToVirtual(Vector2 screenPos)
    {
        return new Vector2(screenPos.x / _guiScale, (Screen.height - screenPos.y) / _guiScale);
    }

    private bool IsOverInteractionRow(Vector2 vp)
    {
        return InteractionMenu25D.Instance != null && InteractionMenu25D.Instance.ContainsVirtualPoint(vp);
    }

    private void PollTouchAndMouse()
    {
        bool anyPointerOnUI = false;
        _claimedTouchIds.Clear();
        _attackHeld = _meleeHeld = false;
        for (int s = 0; s < _skillHeld.Length; s++) _skillHeld[s] = false;
        bool showSkills = ShowSkillArc;
        int skillCount = showSkills ? _activeSkillCount : 0;

        Touchscreen ts = Touchscreen.current;
        bool joyTouchStillActive = false;

        if (ts != null)
        {
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl t = touches[i];
                var phase = t.phase.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.None) continue;

                int tid = t.touchId.ReadValue();
                Vector2 vp = ScreenToVirtual(t.position.ReadValue());
                bool began = phase == UnityEngine.InputSystem.TouchPhase.Began;
                bool active = phase == UnityEngine.InputSystem.TouchPhase.Began ||
                              phase == UnityEngine.InputSystem.TouchPhase.Moved ||
                              phase == UnityEngine.InputSystem.TouchPhase.Stationary;

                if (active)
                {
                    if (IsOverInteractionRow(vp))
                    {
                        anyPointerOnUI = true;
                        _claimedTouchIds.Add(tid);
                        continue;
                    }
                    if (ContainsCircle(_btnAttackRect, vp))
                    {
                        anyPointerOnUI = true;
                        _claimedTouchIds.Add(tid);
                        _attackHeld = true;
                        if (began) AttackPressedThisFrame = true;
                        continue;
                    }
                    if (ContainsCircle(_btnMeleeRect, vp))
                    {
                        anyPointerOnUI = true;
                        _claimedTouchIds.Add(tid);
                        _meleeHeld = true;
                        if (began) MeleePressedThisFrame = true;
                        continue;
                    }
                    if (ContainsCircle(_btnQuickUseRect, vp))
                    {
                        anyPointerOnUI = true;
                        _claimedTouchIds.Add(tid);
                        if (began && hud != null) hud.TriggerQuickUse();
                        continue;
                    }
                    bool hitSkill = false;
                    for (int s = 0; s < skillCount; s++)
                    {
                        if (ContainsCircle(_skillRects[s], vp))
                        {
                            anyPointerOnUI = true;
                            _claimedTouchIds.Add(tid);
                            _skillHeld[s] = true;
                            if (began && _skillSystem != null) _skillSystem.CastSkillByIndex(_activeSkillIndices[s]);
                            hitSkill = true;
                            break;
                        }
                    }
                    if (hitSkill) continue;

                    if (tid == _joyTouchId || (_joyTouchId < 0 && began && vp.x <= _vw * 0.42f && vp.y >= _vh * 0.36f))
                    {
                        _joyTouchId = tid;
                        joyTouchStillActive = true;
                        anyPointerOnUI = true;
                        _claimedTouchIds.Add(tid);
                        UpdateJoystickOffset(vp);
                    }
                }
            }
        }

        if (!joyTouchStillActive) _joyTouchId = -1;

        // Mouse drag/click fallback for testing "Luôn bật" inside Unity Editor / PC
        Mouse mouse = Mouse.current;
        if (mouse != null && _joyTouchId < 0 && !Application.isMobilePlatform)
        {
            Vector2 mvp = ScreenToVirtual(mouse.position.ReadValue());
            bool down = mouse.leftButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed;

            bool overJoy = _joyBaseRect.Contains(mvp) || _joyMouseActive;
            int mouseSkillIdx = -1;
            for (int s = 0; s < skillCount; s++)
            {
                if (ContainsCircle(_skillRects[s], mvp)) { mouseSkillIdx = s; break; }
            }
            bool overAnyBtn = ContainsCircle(_btnAttackRect, mvp) || ContainsCircle(_btnMeleeRect, mvp) ||
                              ContainsCircle(_btnQuickUseRect, mvp) || mouseSkillIdx >= 0 ||
                              IsOverInteractionRow(mvp);

            if (overJoy || overAnyBtn) anyPointerOnUI = true;

            if (!IsOverInteractionRow(mvp))
            {
                if (down && ContainsCircle(_btnAttackRect, mvp)) { AttackPressedThisFrame = true; _attackHeld = true; }
                else if (held && ContainsCircle(_btnAttackRect, mvp)) _attackHeld = true;

                if (down && ContainsCircle(_btnMeleeRect, mvp)) { MeleePressedThisFrame = true; _meleeHeld = true; }
                else if (held && ContainsCircle(_btnMeleeRect, mvp)) _meleeHeld = true;

                if (down && ContainsCircle(_btnQuickUseRect, mvp) && hud != null) hud.TriggerQuickUse();

                if (mouseSkillIdx >= 0)
                {
                    if (held || down) _skillHeld[mouseSkillIdx] = true;
                    if (down && _skillSystem != null) _skillSystem.CastSkillByIndex(_activeSkillIndices[mouseSkillIdx]);
                }

                if (down && _joyBaseRect.Contains(mvp))
                {
                    _joyMouseActive = true;
                    UpdateJoystickOffset(mvp);
                }
                else if (_joyMouseActive && held)
                {
                    UpdateJoystickOffset(mvp);
                }
                else
                {
                    _joyMouseActive = false;
                }
            }
        }

        if (_joyTouchId < 0 && !_joyMouseActive)
        {
            _joyKnobOffset = Vector2.zero;
            MoveInput = Vector2.zero;
        }

        IsPointerOverControl = anyPointerOnUI;
    }

    private void UpdateJoystickOffset(Vector2 virtualPos)
    {
        Vector2 delta = virtualPos - _joyCenter;
        float maxDrag = _joyRadius * 0.72f;
        if (delta.magnitude > maxDrag) delta = delta.normalized * maxDrag;
        _joyKnobOffset = delta;

        Vector2 norm = delta / maxDrag;
        if (norm.magnitude < 0.14f) MoveInput = Vector2.zero;
        else MoveInput = new Vector2(norm.x, -norm.y);
    }

    private void InitStyles()
    {
        if (_lblBig != null) return;
        _lblBig = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.94f, 0.78f, 0.98f) }
        };
        _lblMed = new GUIStyle(_lblBig) { fontSize = 14 };
        _lblSmall = new GUIStyle(_lblBig) { fontSize = 12, normal = { textColor = new Color(0.90f, 0.92f, 0.98f, 0.95f) } };
        _lblTiny = new GUIStyle(_lblBig) { fontSize = 10, normal = { textColor = new Color(0.96f, 0.96f, 1f, 0.95f) } };
        _lblQty = new GUIStyle(_lblSmall) { fontSize = 11, alignment = TextAnchor.LowerRight };
        _lblCd = new GUIStyle(_lblBig) { fontSize = 16, normal = { textColor = Color.white } };
    }

    private void OnGUI()
    {
        if (!IsVisible) return;
        InitStyles();

        int prevDepth = GUI.depth;
        GUI.depth = -200;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _guiScale = ResponsiveGUI25D.LastScale;
        _vw = vw;
        _vh = vh;
        ApplySafeLayout(ResponsiveGUI25D.GetSafeRect(vw, vh));
        bool showSkills = ShowSkillArc;

        // 1. Virtual Movement Joystick (bottom-left)
        GUI.DrawTexture(_joyBaseRect, _texJoyOuter);
        float knobR = _joyRadius * (32f / 74f);
        Vector2 knobPos = _joyCenter + _joyKnobOffset;
        GUI.DrawTexture(new Rect(knobPos.x - knobR, knobPos.y - knobR, knobR * 2f, knobR * 2f), _texJoyKnob);

        // 2. Primary Attack Button (Punch / Weapon Slash)
        bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
        GUI.DrawTexture(_btnAttackRect, _attackHeld ? _texBtnAttackDown : _texBtnAttack);
        GUI.Label(_btnAttackRect, hasWeapon ? "CHÉM" : "ĐÁNH", _lblBig);

        // 3. Secondary Melee Slash Button
        Color prevCol = GUI.color;
        GUI.color = hasWeapon ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        GUI.DrawTexture(_btnMeleeRect, _texBtnMelee);
        GUI.Label(_btnMeleeRect, "KIẾM", showSkills ? _lblTiny : _lblMed);
        GUI.color = prevCol;

        // 4. Quick-Use Item Button (Status/Bag opens via top-left HUD card)
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        bool hasQuick = inventory != null && inventory.HasQuickUseItem;
        int qty = hasQuick ? inventory.QuickUseQuantity : 0;
        GUI.DrawTexture(_btnQuickUseRect, (hasQuick && qty > 0) ? _texBtnQuickReady : _texBtnSmall);
        Texture2D qIcon = hasQuick ? inventory.QuickUseDisplayIcon : null;
        if (qIcon != null)
        {
            Color oldCol = GUI.color;
            GUI.color = qty > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            float pad = showSkills ? 10f : 13f;
            GUI.DrawTexture(new Rect(_btnQuickUseRect.x + pad, _btnQuickUseRect.y + pad - 1f, _btnQuickUseRect.width - pad * 2f, _btnQuickUseRect.height - pad * 2f),
                qIcon, ScaleMode.ScaleToFit, true);
            GUI.color = oldCol;
        }
        else
        {
            GUI.Label(_btnQuickUseRect, hasQuick ? "HẾT" : (showSkills ? "THUỐC" : "DÙNG\n[Z]"), showSkills ? _lblTiny : _lblSmall);
        }
        if (hud != null && hud.QuickUseCooldownRatio > 0f)
        {
            float ch = (_btnQuickUseRect.height - 8f) * hud.QuickUseCooldownRatio;
            GUI.DrawTexture(new Rect(_btnQuickUseRect.x + 4f, _btnQuickUseRect.yMax - 4f - ch, _btnQuickUseRect.width - 8f, ch), _texCooldownOverlay);
        }
        if (hasQuick)
        {
            Color prevQ = _lblQty.normal.textColor;
            _lblQty.normal.textColor = qty > 0 ? new Color(1f, 0.96f, 0.80f) : new Color(1f, 0.44f, 0.44f);
            GUI.Label(new Rect(_btnQuickUseRect.x, _btnQuickUseRect.y, _btnQuickUseRect.width - 6f, _btnQuickUseRect.height - 5f),
                qty > 0 ? $"x{qty}" : "0", _lblQty);
            _lblQty.normal.textColor = prevQ;
        }

        // 5. Radial Active Skill Orbs around main Attack button (mobile/touch only, after visiting Fantasia)
        if (showSkills)
        {
            DrawRadialSkillButtons();
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void DrawRadialSkillButtons()
    {
        int count = _activeSkillCount;
        Color prevCol = GUI.color;

        for (int slot = 0; slot < count; slot++)
        {
            int skillIdx = _activeSkillIndices[slot];
            PlayerSkillSystem25D.SkillDef d = PlayerSkillSystem25D.SkillDefs[skillIdx];
            Rect sr = _skillRects[slot];
            int lv = _skillSystem.GetSkillLevel(d.id);
            float cd = _skillSystem.GetCooldownRemaining(d.id);
            bool enoughMp = inventory != null && inventory.Mp >= d.mpCost;
            bool activeBuff = (d.id == "aegis_guard" && _skillSystem.IsAegisActive) ||
                              (d.id == "war_cry" && _skillSystem.IsWarCryActive);

            Texture2D ringTex = activeBuff ? _texSkillActive : (skillIdx == 5 ? _texSkillUlt : _texSkillReady);
            GUI.color = _skillHeld[slot] ? new Color(1.2f, 1.2f, 1.2f, 1f) : Color.white;
            GUI.DrawTexture(sr, ringTex);

            Texture2D icon = _skillSystem.GetIcon(d.id);
            if (icon != null)
            {
                float pad = sr.width * 0.21f; // Keeps square icon corners strictly inside circular rim
                GUI.color = cd > 0f
                    ? new Color(0.55f, 0.58f, 0.68f, 0.72f)
                    : (enoughMp ? Color.white : new Color(0.56f, 0.66f, 0.90f, 0.72f));
                GUI.DrawTexture(new Rect(sr.x + pad, sr.y + pad, sr.width - pad * 2f, sr.height - pad * 2f),
                    icon, ScaleMode.ScaleToFit, true);
            }

            GUI.color = Color.white;
            if (cd > 0f)
            {
                GUI.DrawTexture(sr, _texCooldownOverlay);
                string cdText = cd >= 1f ? Mathf.CeilToInt(cd).ToString() : $"{cd:F1}";
                GUI.Label(sr, cdText, _lblCd);
            }
            else
            {
                GUI.Label(new Rect(sr.x, sr.yMax - 15f, sr.width, 13f), $"L{lv}", _lblTiny);
            }
        }

        GUI.color = prevCol;
    }

    private void BuildTextures()
    {
        _texJoyOuter = MakeRingDisc(160, new Color(0.06f, 0.08f, 0.14f, 0.56f), new Color(0.92f, 0.76f, 0.36f, 0.72f), 4f, crossTicks: true);
        _texJoyKnob = MakeOrb(84, new Color(0.94f, 0.78f, 0.38f, 0.90f), new Color(0.32f, 0.54f, 0.88f, 0.88f));
        _texBtnAttack = MakeRingDisc(128, new Color(0.46f, 0.12f, 0.14f, 0.78f), new Color(0.95f, 0.78f, 0.38f, 0.92f), 4.5f, crossTicks: false);
        _texBtnAttackDown = MakeRingDisc(128, new Color(0.68f, 0.22f, 0.20f, 0.92f), new Color(1.0f, 0.90f, 0.56f, 1f), 5f, crossTicks: false);
        _texBtnMelee = MakeRingDisc(104, new Color(0.14f, 0.20f, 0.32f, 0.76f), new Color(0.76f, 0.82f, 0.92f, 0.82f), 3.5f, crossTicks: false);
        _texBtnSmall = MakeRingDisc(80, new Color(0.08f, 0.10f, 0.16f, 0.74f), new Color(0.72f, 0.62f, 0.36f, 0.75f), 2.5f, crossTicks: false);
        _texBtnQuickReady = MakeRingDisc(80, new Color(0.10f, 0.20f, 0.28f, 0.82f), new Color(0.42f, 0.88f, 0.98f, 0.92f), 3.0f, crossTicks: false);
        _texSkillReady = MakeRingDisc(96, new Color(0.08f, 0.13f, 0.22f, 0.84f), new Color(0.94f, 0.78f, 0.38f, 0.94f), 3.5f, crossTicks: false);
        _texSkillUlt = MakeRingDisc(96, new Color(0.24f, 0.10f, 0.10f, 0.88f), new Color(1.0f, 0.58f, 0.26f, 0.98f), 4.0f, crossTicks: false);
        _texSkillActive = MakeRingDisc(96, new Color(0.08f, 0.22f, 0.28f, 0.90f), new Color(0.36f, 0.94f, 1.0f, 1.0f), 4.0f, crossTicks: false);
        _texSkillLocked = MakeRingDisc(96, new Color(0.06f, 0.07f, 0.11f, 0.72f), new Color(0.42f, 0.46f, 0.56f, 0.72f), 2.5f, crossTicks: false);
        _texCooldownOverlay = MakeOrb(64, new Color(0.02f, 0.04f, 0.08f, 0.68f), new Color(0.02f, 0.04f, 0.08f, 0.68f));
    }

    private static Texture2D MakeRingDisc(int sz, Color fill, Color ring, float ringWidth, bool crossTicks)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        float rOuter = c - 1.5f;
        float rInner = rOuter - ringWidth;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = x - c;
                float dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > rOuter + 1f) tex.SetPixel(x, y, Color.clear);
                else if (d >= rInner)
                {
                    float aa = Mathf.Clamp01(rOuter + 1f - d);
                    tex.SetPixel(x, y, new Color(ring.r, ring.g, ring.b, ring.a * aa));
                }
                else
                {
                    Color col = fill;
                    if (crossTicks)
                    {
                        bool tick = (Mathf.Abs(dx) < 1.5f && Mathf.Abs(dy) > rInner * 0.56f && Mathf.Abs(dy) < rInner * 0.84f) ||
                                    (Mathf.Abs(dy) < 1.5f && Mathf.Abs(dx) > rInner * 0.56f && Mathf.Abs(dx) < rInner * 0.84f);
                        if (tick) col = Color.Lerp(col, ring, 0.48f);
                    }
                    float vig = Mathf.Clamp01(d / rInner);
                    col.a = Mathf.Lerp(fill.a * 0.78f, fill.a * 1.08f, vig);
                    tex.SetPixel(x, y, col);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeOrb(int sz, Color core, Color rim)
    {
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        float rMax = c - 1f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = x - c;
                float dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > rMax + 1f) tex.SetPixel(x, y, Color.clear);
                else
                {
                    float t = Mathf.Clamp01(d / rMax);
                    float aa = Mathf.Clamp01(rMax + 1f - d);
                    Color col = Color.Lerp(core, rim, t * t);
                    col.a *= aa;
                    tex.SetPixel(x, y, col);
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
