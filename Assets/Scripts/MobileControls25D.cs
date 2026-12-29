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
    private int _joyTouchId = -1;
    private bool _joyMouseActive;
    private Vector2 _joyCenter;
    private Vector2 _joyKnobOffset;

    private bool _attackHeld;
    private bool _meleeHeld;
    private bool _menuHeld;

    private float _vw = 1280f;
    private float _vh = 720f;
    private float _guiScale = 1f;
    private Rect _joyBaseRect;
    private float _joyRadius = 74f;
    private Rect _btnAttackRect;
    private Rect _btnMeleeRect;
    private Rect _btnBagRect;
    private Rect _btnQuickUseRect;

    private Texture2D _texJoyOuter;
    private Texture2D _texJoyKnob;
    private Texture2D _texBtnAttack;
    private Texture2D _texBtnAttackDown;
    private Texture2D _texBtnMelee;
    private Texture2D _texBtnSmall;
    private Texture2D _texBtnQuickReady;
    private Texture2D _texCooldownOverlay;

    private GUIStyle _lblBig;
    private GUIStyle _lblMed;
    private GUIStyle _lblSmall;
    private GUIStyle _lblQty;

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
        DestroyTex(_texCooldownOverlay);
    }

    private void ResolveRefs()
    {
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
    }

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

        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);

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
            _attackHeld = _meleeHeld = _menuHeld = false;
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
        _guiScale = Mathf.Clamp(Mathf.Min(sx, sy) * Mathf.Clamp(ResponsiveGUI25D.UserScaleMultiplier, 0.75f, 1.35f), 0.50f, 2.40f);
        _vw = Screen.width / _guiScale;
        _vh = Screen.height / _guiScale;

        _joyRadius = 74f;
        _joyCenter = new Vector2(126f, _vh - 126f);
        _joyBaseRect = new Rect(_joyCenter.x - _joyRadius, _joyCenter.y - _joyRadius, _joyRadius * 2f, _joyRadius * 2f);

        // Clean right-thumb combat arc leaving upper/mid right completely clear for stacked interaction rows!
        _btnAttackRect = new Rect(_vw - 134f, _vh - 132f, 102f, 102f);
        _btnMeleeRect = new Rect(_vw - 224f, _vh - 118f, 78f, 78f);
        _btnBagRect = new Rect(_vw - 116f, _vh - 214f, 66f, 66f);
        _btnQuickUseRect = new Rect(_vw - 196f, _vh - 214f, 66f, 66f);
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
        _attackHeld = _meleeHeld = _menuHeld = false;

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
                        continue;
                    }
                    if (_btnAttackRect.Contains(vp))
                    {
                        anyPointerOnUI = true;
                        _attackHeld = true;
                        if (began) AttackPressedThisFrame = true;
                        continue;
                    }
                    if (_btnMeleeRect.Contains(vp))
                    {
                        anyPointerOnUI = true;
                        _meleeHeld = true;
                        if (began) MeleePressedThisFrame = true;
                        continue;
                    }
                    if (_btnBagRect.Contains(vp))
                    {
                        anyPointerOnUI = true;
                        _menuHeld = true;
                        if (began && hud != null) hud.ToggleCharacterMenu();
                        continue;
                    }
                    if (_btnQuickUseRect.Contains(vp))
                    {
                        anyPointerOnUI = true;
                        if (began && hud != null) hud.TriggerQuickUse();
                        continue;
                    }

                    if (tid == _joyTouchId || (_joyTouchId < 0 && began && vp.x <= _vw * 0.42f && vp.y >= _vh * 0.36f))
                    {
                        _joyTouchId = tid;
                        joyTouchStillActive = true;
                        anyPointerOnUI = true;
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
            bool overAnyBtn = _btnAttackRect.Contains(mvp) || _btnMeleeRect.Contains(mvp) ||
                              _btnBagRect.Contains(mvp) || _btnQuickUseRect.Contains(mvp) ||
                              IsOverInteractionRow(mvp);

            if (overJoy || overAnyBtn) anyPointerOnUI = true;

            if (!IsOverInteractionRow(mvp))
            {
                if (down && _btnAttackRect.Contains(mvp)) { AttackPressedThisFrame = true; _attackHeld = true; }
                else if (held && _btnAttackRect.Contains(mvp)) _attackHeld = true;

                if (down && _btnMeleeRect.Contains(mvp)) { MeleePressedThisFrame = true; _meleeHeld = true; }
                else if (held && _btnMeleeRect.Contains(mvp)) _meleeHeld = true;

                if (down && _btnBagRect.Contains(mvp)) { _menuHeld = true; if (hud != null) hud.ToggleCharacterMenu(); }
                if (down && _btnQuickUseRect.Contains(mvp) && hud != null) hud.TriggerQuickUse();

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
        _lblQty = new GUIStyle(_lblSmall) { fontSize = 11, alignment = TextAnchor.LowerRight };
    }

    private void OnGUI()
    {
        if (!IsVisible) return;
        InitStyles();

        int prevDepth = GUI.depth;
        GUI.depth = -200;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _vw = vw;
        _vh = vh;

        // 1. Virtual Movement Joystick (bottom-left)
        GUI.DrawTexture(_joyBaseRect, _texJoyOuter);
        float knobR = 32f;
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
        GUI.Label(_btnMeleeRect, "KIẾM", _lblMed);
        GUI.color = prevCol;

        // 4. Unified Status & Inventory Pill
        GUI.DrawTexture(_btnBagRect, _texBtnSmall);
        GUI.Label(_btnBagRect, "TÚI/TT", _lblSmall);

        // 5. Genshin-style Quick-Use Item Button beside TÚI/TT
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        bool hasQuick = inventory != null && inventory.HasQuickUseItem;
        int qty = hasQuick ? inventory.QuickUseQuantity : 0;
        GUI.DrawTexture(_btnQuickUseRect, (hasQuick && qty > 0) ? _texBtnQuickReady : _texBtnSmall);
        Texture2D qIcon = hasQuick ? inventory.QuickUseDisplayIcon : null;
        if (qIcon != null)
        {
            Color oldCol = GUI.color;
            GUI.color = qty > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(new Rect(_btnQuickUseRect.x + 13f, _btnQuickUseRect.y + 11f, _btnQuickUseRect.width - 26f, _btnQuickUseRect.height - 24f),
                qIcon, ScaleMode.ScaleToFit, true);
            GUI.color = oldCol;
        }
        else
        {
            GUI.Label(_btnQuickUseRect, hasQuick ? "HẾT" : "DÙNG\n[Z]", _lblSmall);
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
            GUI.Label(new Rect(_btnQuickUseRect.x, _btnQuickUseRect.y, _btnQuickUseRect.width - 8f, _btnQuickUseRect.height - 6f),
                qty > 0 ? $"x{qty}" : "0", _lblQty);
            _lblQty.normal.textColor = prevQ;
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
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
