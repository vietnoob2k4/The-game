using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive 8-frame animated glowing rune Teleport Pillar (Trụ dịch chuyển).
/// Walk close and press [E] to open a centered waypoint modal and warp instantly
/// across Fantasia & the City (e.g. Spawn Forest, Village, Wheat Kingdom, Cave, SW Goblin Camp, Street).
/// </summary>
[DisallowMultipleComponent]
public class TeleportPillar25D : MonoBehaviour
{
    [Serializable]
    public struct WaypointEntry
    {
        public string id;
        public string label;
        public string region;
        public ZoneTransitionManager25D.ActiveZone zone;
        public Vector2 arrivalLocalPos;
    }

    [Header("Identity")]
    [SerializeField] private string waypointId = "TP_Fantasia_Spawn";
    [SerializeField] private string displayName = "Rừng Khởi Đầu";
    [SerializeField] private string regionLabel = "Fantasia";

    [Header("Animation")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float fps = 7.5f;
    [SerializeField] private float sortScale = 100f;

    [Header("Interaction")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private GameHUD25D hud;
    [SerializeField, Min(0.4f)] private float interactRadius = 1.2f;
    [SerializeField] private WaypointEntry[] allWaypoints;

    public const float PillarScaleMultiplier = 1f / 3f;

    private static TeleportPillar25D _activeModalOwner;

    private bool _inRange;
    private bool _modalOpen;
    private float _animPhase;
    private Vector2 _scroll;
    private bool _isDraggingScroll;
    private bool _dragMoved;
    private float _dragStartY;
    private float _dragStartScrollY;
    private float _lastDragY;
    private float _scrollVelocityY;
    private float _lastDragTime;

    private Texture2D _backdropTex;
    private Texture2D _panelTex;
    private Texture2D _borderTex;
    private Texture2D _rowTex;
    private Texture2D _rowCurrentTex;
    private Texture2D _btnTex;
    private Texture2D _btnHoverTex;
    private Texture2D _pillTex;

    public float InteractRadius => interactRadius;
    public static bool IsAnyModalOpen => _activeModalOwner != null && _activeModalOwner._modalOpen;

    private void Awake()
    {
        if (waypointId == "TP_City_Street" || gameObject.name == "TP_City_Street")
        {
            gameObject.SetActive(false);
            return;
        }
        if (waypointId == "TP_MainHouse" || gameObject.name == "TP_MainHouse")
        {
            MainHouseMap25D hm = transform.parent != null ? transform.parent.GetComponent<MainHouseMap25D>() : null;
            Vector2 cornerPos = hm != null ? hm.GridToLocal(4.70f, 1.35f) : new Vector2(0.221f, 2.189f);
            transform.localPosition = new Vector3(cornerPos.x, cornerPos.y, 0f);
        }
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (playerTransform == null)
        {
            PlayerMover25D m = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (m != null) playerTransform = m.transform;
        }
        _animPhase = (transform.localPosition.x * 0.43f + transform.localPosition.y * 0.29f);
        // Scale down legacy pillars stored in scene/scripts to 1/3 size (guard prevents double-scaling).
        if (transform.localScale.x > 0.40f)
        {
            transform.localScale *= PillarScaleMultiplier;
        }
        UpdateDepthSort();
        InitTextures();
    }

    private void OnDestroy()
    {
        if (_activeModalOwner == this)
        {
            if (hud != null) hud.SetExternalPanelOpen(false);
            _activeModalOwner = null;
        }
        DestroyTex(_backdropTex);
        DestroyTex(_panelTex);
        DestroyTex(_borderTex);
        DestroyTex(_rowTex);
        DestroyTex(_rowCurrentTex);
        DestroyTex(_btnTex);
        DestroyTex(_btnHoverTex);
        DestroyTex(_pillTex);
    }

    private void OnDisable()
    {
        if (_modalOpen) CloseModal();
    }

    private void Update()
    {
        // 1. Animate floating crystal & glowing rune pedestal
        if (spriteRenderer != null && frames != null && frames.Length > 0)
        {
            int idx = Mathf.FloorToInt(Time.time * fps + _animPhase) % frames.Length;
            if (idx < 0) idx += frames.Length;
            Sprite s = frames[idx];
            if (s != null && spriteRenderer.sprite != s) spriteRenderer.sprite = s;
        }

        // 2. Check modal close key
        if (_modalOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseModal();
            }
            return;
        }

        // 3. Check player proximity inside the same map root
        if (playerTransform == null)
        {
            PlayerMover25D m = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (m != null) playerTransform = m.transform;
        }
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        bool sameZone = playerTransform != null &&
                        playerTransform.parent == transform.parent &&
                        playerTransform.gameObject.activeInHierarchy;
        if (!sameZone)
        {
            _inRange = false;
            return;
        }

        Vector2 p = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        Vector2 self = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _inRange = Vector2.Distance(p, self) <= interactRadius;

        if (_inRange && (hud == null || !hud.IsAnyPanelOpen) &&
            !(NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen))
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, $"Trụ dịch chuyển • {displayName}", TryOpenModal);
        }
    }

    private void TryOpenModal()
    {
        if (zoneManager != null && zoneManager.IsTransitioning) return;
        if (hud != null && hud.IsAnyPanelOpen) return;
        if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen) return;
        if (zoneManager != null && zoneManager.IsMotorcycleRiding)
        {
            if (hud != null) hud.ShowToast("Hãy xuống xe trước khi dùng Trụ dịch chuyển!");
            return;
        }
        OpenModal();
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }
    }

    private void OpenModal()
    {
        if (_activeModalOwner != null && _activeModalOwner != this)
        {
            _activeModalOwner.CloseModal();
        }
        _scroll = Vector2.zero;
        _isDraggingScroll = false;
        _dragMoved = false;
        _scrollVelocityY = 0f;
        _modalOpen = true;
        _activeModalOwner = this;
        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    private void CloseModal()
    {
        _modalOpen = false;
        if (_activeModalOwner == this) _activeModalOwner = null;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private void OnGUI()
    {
        if (_modalOpen)
        {
            Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
            DrawTeleportModal(vw, vh);
            ResponsiveGUI25D.End(prevMatrix);
        }
        // Proximity prompt is rendered by centralized Genshin-style InteractionMenu25D.
    }

    private void DrawTeleportModal(float vw, float vh)
    {
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        // Dimmed backdrop (click outside panel AFTER controls are drawn to close)
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _backdropTex);

        WaypointEntry[] list = GetEffectiveWaypoints();
        int count = list.Length;
        float colGap = 10f;
        float availW = Mathf.Max(260f, safe.width - 28f);
        float innerAvailW = Mathf.Max(220f, availW - 36f);
        float minCardW = 278f;
        int cols = Mathf.Clamp(Mathf.FloorToInt((innerAvailW + colGap) / (minCardW + colGap)), 1, 4);
        if (count > 0 && cols > count) cols = count;
        int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)cols));

        // Tighten vertical card padding slightly when showing many rows so desktop/tablet/portrait avoid scrolling altogether
        float maxListH = Mathf.Max(140f, safe.height - 152f);
        float rowH = 54f;
        float rowGap = 8f;
        float contentH = rows * rowH + Mathf.Max(0, rows - 1) * rowGap;
        if (contentH > maxListH && cols >= 2)
        {
            rowH = 48f;
            rowGap = 6f;
            contentH = rows * rowH + Mathf.Max(0, rows - 1) * rowGap;
        }

        float listH = Mathf.Min(contentH, maxListH);
        float desiredPanelW = cols == 1
            ? Mathf.Min(520f, availW)
            : Mathf.Min(availW, cols * 324f + (cols - 1) * colGap + 44f);
        Rect panel = ResponsiveGUI25D.FitModal(safe, desiredPanelW, listH + 124f, 14f);
        listH = Mathf.Max(100f, panel.height - 124f);

        // Glowing cyan outer rune border + dark obsidian card
        GUI.DrawTexture(new Rect(panel.x - 2f, panel.y - 2f, panel.width + 4f, panel.height + 4f), _borderTex);
        GUI.DrawTexture(panel, _panelTex);

        GUIStyle titleSt = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleSt.normal.textColor = new Color(0.56f, 0.92f, 1f, 1f);
        GUI.Label(new Rect(panel.x + 16f, panel.y + 14f, panel.width - 32f, 28f), "✦ TRỤ DỊCH CHUYỂN ✦", titleSt);

        GUIStyle subSt = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleCenter
        };
        subSt.normal.textColor = new Color(0.76f, 0.84f, 0.92f, 1f);
        GUI.Label(new Rect(panel.x + 16f, panel.y + 42f, panel.width - 32f, 20f), $"Vị trí hiện tại: {displayName} ({regionLabel})  •  {count} điểm", subSt);

        // Responsive multi-column scrollable waypoint grid (supports finger swipe / drag + inertia on mobile!)
        Rect scrollOuter = new Rect(panel.x + 18f, panel.y + 70f, panel.width - 36f, listH);
        bool hasScrollbar = contentH > listH + 0.5f;
        float maxScrollY = Mathf.Max(0f, contentH - listH);
        Rect scrollInner = new Rect(0f, 0f, scrollOuter.width - (hasScrollbar ? 18f : 0f), Mathf.Max(contentH, listH));
        Rect dragHitArea = new Rect(scrollOuter.x, scrollOuter.y, scrollInner.width, scrollOuter.height);
        float cardW = (scrollInner.width - (cols - 1) * colGap) / cols;

        Event ev = Event.current;
        if (ev != null && hasScrollbar)
        {
            if (ev.type == EventType.MouseDown && ev.button == 0 && dragHitArea.Contains(ev.mousePosition))
            {
                _isDraggingScroll = true;
                _dragMoved = false;
                _dragStartY = ev.mousePosition.y;
                _dragStartScrollY = _scroll.y;
                _lastDragY = ev.mousePosition.y;
                _lastDragTime = Time.unscaledTime;
                _scrollVelocityY = 0f;
            }
            else if (ev.type == EventType.MouseDrag && _isDraggingScroll)
            {
                float dyFromStart = ev.mousePosition.y - _dragStartY;
                if (Mathf.Abs(dyFromStart) > 8f)
                {
                    _dragMoved = true;
                }
                if (_dragMoved)
                {
                    float now = Time.unscaledTime;
                    float dt = Mathf.Max(0.001f, now - _lastDragTime);
                    float stepY = ev.mousePosition.y - _lastDragY;
                    _scrollVelocityY = Mathf.Lerp(_scrollVelocityY, -stepY / dt, 0.55f);
                    _lastDragY = ev.mousePosition.y;
                    _lastDragTime = now;
                    _scroll.y = Mathf.Clamp(_dragStartScrollY - dyFromStart, 0f, maxScrollY);
                    ev.Use();
                }
            }
            else if (ev.type == EventType.MouseUp && _isDraggingScroll)
            {
                bool wasDrag = _dragMoved;
                _isDraggingScroll = false;
                _dragMoved = false;
                if (wasDrag)
                {
                    ev.Use();
                }
            }
            else if (ev.type == EventType.Repaint && !_isDraggingScroll && Mathf.Abs(_scrollVelocityY) > 4f)
            {
                _scroll.y = Mathf.Clamp(_scroll.y + _scrollVelocityY * Time.unscaledDeltaTime, 0f, maxScrollY);
                _scrollVelocityY *= Mathf.Exp(-7.5f * Time.unscaledDeltaTime);
                if (_scroll.y <= 0f || _scroll.y >= maxScrollY) _scrollVelocityY = 0f;
            }
        }
        else if (!hasScrollbar)
        {
            _scroll.y = 0f;
            _scrollVelocityY = 0f;
        }

        _scroll = TouchScrollView25D.BeginScrollView(scrollOuter, _scroll, scrollInner);

        float btnW = Mathf.Clamp(Mathf.Round(cardW * 0.32f), 82f, 102f);
        float btnH = rowH < 50f ? 28f : 32f;

        GUIStyle nameSt = new GUIStyle(GUI.skin.label)
        {
            fontSize = cardW < 300f ? 12 : 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false
        };
        nameSt.normal.textColor = Color.white;

        GUIStyle regionSt = new GUIStyle(GUI.skin.label)
        {
            fontSize = cardW < 300f ? 10 : 11,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false
        };
        regionSt.normal.textColor = new Color(0.64f, 0.86f, 0.96f, 1f);

        GUIStyle btnSt = new GUIStyle(GUI.skin.button)
        {
            fontSize = btnW < 92f ? 11 : 12,
            fontStyle = FontStyle.Bold
        };
        btnSt.normal.textColor = new Color(0.06f, 0.14f, 0.22f, 1f);
        btnSt.hover.textColor = Color.black;
        btnSt.normal.background = _btnTex;
        btnSt.hover.background = _btnHoverTex;
        btnSt.active.background = _btnHoverTex;

        GUIStyle curBadgeSt = new GUIStyle(GUI.skin.label)
        {
            fontSize = btnW < 92f ? 10 : 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        curBadgeSt.normal.textColor = new Color(0.56f, 0.94f, 0.72f, 1f);

        for (int i = 0; i < count; i++)
        {
            WaypointEntry wp = list[i];
            bool isHere = wp.id == waypointId;
            bool isLocked = ZoneTransitionManager25D.IsZoneLocked(wp.zone, out string lockReason, out string lockToast);
            int col = i % cols;
            int row = i / cols;
            Rect r = new Rect(col * (cardW + colGap), row * (rowH + rowGap), cardW, rowH);
            GUI.DrawTexture(r, isHere ? _rowCurrentTex : _rowTex);

            float textPadL = 10f;
            float textW = Mathf.Max(60f, r.width - btnW - 22f);
            float titleY = rowH < 50f ? r.y + 4f : r.y + 6f;
            float regY = rowH < 50f ? r.y + 24f : r.y + 27f;
            GUI.Label(new Rect(r.x + textPadL, titleY, textW, 20f), isLocked ? $"🔒 {wp.label}" : wp.label, nameSt);
            GUI.Label(new Rect(r.x + textPadL, regY, textW, 18f), isLocked ? lockReason : wp.region, regionSt);

            Rect btnR = new Rect(r.x + r.width - btnW - 8f, r.y + (r.height - btnH) * 0.5f, btnW, btnH);
            if (isHere)
            {
                GUI.Label(btnR, "● Đang ở đây", curBadgeSt);
            }
            else if (!_dragMoved && GUI.Button(btnR, isLocked ? "Đang khóa" : "Dịch chuyển", btnSt))
            {
                if (isLocked)
                {
                    if (hud != null) hud.ShowToast(lockToast, 3.2f);
                    GUI.EndScrollView();
                    return;
                }
                CloseModal();
                if (zoneManager != null)
                {
                    zoneManager.TeleportTo(wp.zone, wp.arrivalLocalPos, PlayerSpriteAnimator25D.FacingDirection.SE, wp.label);
                }
                GUI.EndScrollView();
                return;
            }
        }
        GUI.EndScrollView();

        // Close button
        GUIStyle closeSt = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        Rect closeRect = new Rect(panel.x + (panel.width - 128f) * 0.5f, panel.y + panel.height - 46f, 128f, 32f);
        if (GUI.Button(closeRect, "Đóng (ESC)", closeSt))
        {
            CloseModal();
            return;
        }

        // Click outside the modal card to close
        if (Event.current != null && Event.current.type == EventType.MouseDown && !panel.Contains(Event.current.mousePosition))
        {
            CloseModal();
            Event.current.Use();
        }
    }

    public static bool TryGetArrivalForZone(ZoneTransitionManager25D.ActiveZone zone, out Vector2 arrivalLocal)
    {
        arrivalLocal = Vector2.zero;
        TeleportPillar25D any = FindAnyObjectByType<TeleportPillar25D>(FindObjectsInactive.Include);
        if (any == null) return false;
        WaypointEntry[] list = any.GetEffectiveWaypoints();
        if (list == null) return false;
        for (int i = 0; i < list.Length; i++)
        {
            if (list[i].zone == zone)
            {
                arrivalLocal = list[i].arrivalLocalPos;
                return true;
            }
        }
        return false;
    }

    private WaypointEntry[] GetEffectiveWaypoints()
    {
        // Always resolve built-in waypoints dynamically by ID + live ActiveZone enum symbols
        // and live map GridToLocal() positions. This completely eliminates enum-index-shift bugs
        // when new zones are inserted into ZoneTransitionManager25D.ActiveZone!
        FantasiaForestMap25D forestMap = FindAnyObjectByType<FantasiaForestMap25D>(FindObjectsInactive.Include);
        FantasiaCityMap25D cityMap = FindAnyObjectByType<FantasiaCityMap25D>(FindObjectsInactive.Include);
        FantasiaArenaMap25D arenaMap = FindAnyObjectByType<FantasiaArenaMap25D>(FindObjectsInactive.Include);
        FantasiaPrisonMap25D prisonMap = FindAnyObjectByType<FantasiaPrisonMap25D>(FindObjectsInactive.Include);
        FantasiaDemonRealmMap25D demonMap = FindAnyObjectByType<FantasiaDemonRealmMap25D>(FindObjectsInactive.Include);
        FantasiaJapanMap25D japanMap = FindAnyObjectByType<FantasiaJapanMap25D>(FindObjectsInactive.Include);
        FantasiaJapanCastleMap25D japanCastleMap = FindAnyObjectByType<FantasiaJapanCastleMap25D>(FindObjectsInactive.Include);
        FantasiaMikoShrineMap25D mikoMap = FindAnyObjectByType<FantasiaMikoShrineMap25D>(FindObjectsInactive.Include);
        FantasiaMikoHallMap25D mikoHallMap = FindAnyObjectByType<FantasiaMikoHallMap25D>(FindObjectsInactive.Include);
        FantasiaNinjaVillageMap25D ninjaMap = FindAnyObjectByType<FantasiaNinjaVillageMap25D>(FindObjectsInactive.Include);
        FantasiaNinjaCastleMap25D ninjaCastleMap = FindAnyObjectByType<FantasiaNinjaCastleMap25D>(FindObjectsInactive.Include);
        FantasiaSkeletonRealmMap25D skeletonMap = FindAnyObjectByType<FantasiaSkeletonRealmMap25D>(FindObjectsInactive.Include);
        FantasiaSkeletonCastleMap25D skeletonCastleMap = FindAnyObjectByType<FantasiaSkeletonCastleMap25D>(FindObjectsInactive.Include);
        FantasiaIceForestMap25D iceForestMap = FindAnyObjectByType<FantasiaIceForestMap25D>(FindObjectsInactive.Include);
        FantasiaIceCityMap25D iceCityMap = FindAnyObjectByType<FantasiaIceCityMap25D>(FindObjectsInactive.Include);
        FantasiaBrutalCityMap25D brutalCityMap = FindAnyObjectByType<FantasiaBrutalCityMap25D>(FindObjectsInactive.Include);
        FantasiaGrandPlainsMap25D grandPlainsMap = FindAnyObjectByType<FantasiaGrandPlainsMap25D>(FindObjectsInactive.Include);
        FantasiaCentaurVillageMap25D centaurMap = FindAnyObjectByType<FantasiaCentaurVillageMap25D>(FindObjectsInactive.Include);
        FantasiaBeachMap25D beachMap = FindAnyObjectByType<FantasiaBeachMap25D>(FindObjectsInactive.Include);
        FantasiaChinaMap25D chinaMap = FindAnyObjectByType<FantasiaChinaMap25D>(FindObjectsInactive.Include);
        FantasiaDesertMap25D desertMap = FindAnyObjectByType<FantasiaDesertMap25D>(FindObjectsInactive.Include);
        FantasiaPyramidInteriorMap25D pyramidInteriorMap = FindAnyObjectByType<FantasiaPyramidInteriorMap25D>(FindObjectsInactive.Include);
        FantasiaAmazonMap25D amazonMap = FindAnyObjectByType<FantasiaAmazonMap25D>(FindObjectsInactive.Include);
        FantasiaAmazonPyramidMap25D amazonPyramidMap = FindAnyObjectByType<FantasiaAmazonPyramidMap25D>(FindObjectsInactive.Include);
        FantasiaMinotaurCaveMap25D minotaurCaveMap = FindAnyObjectByType<FantasiaMinotaurCaveMap25D>(FindObjectsInactive.Include);
        FantasiaVanXuanMap25D vanXuanMap = FindAnyObjectByType<FantasiaVanXuanMap25D>(FindObjectsInactive.Include);
        FantasiaVanXuanPalaceMap25D vanXuanPalaceMap = FindAnyObjectByType<FantasiaVanXuanPalaceMap25D>(FindObjectsInactive.Include);
        FantasiaDragonCaveMap25D dragonCaveMap = FindAnyObjectByType<FantasiaDragonCaveMap25D>(FindObjectsInactive.Include);
        MainHouseMap25D houseMap = FindAnyObjectByType<MainHouseMap25D>(FindObjectsInactive.Include);
        FantasiaReserveVaultMap25D vaultMap = FindAnyObjectByType<FantasiaReserveVaultMap25D>(FindObjectsInactive.Include);
        FantasiaGardenMap25D gardenMap = FindAnyObjectByType<FantasiaGardenMap25D>(FindObjectsInactive.Include);

        var result = new System.Collections.Generic.List<WaypointEntry>(22);
        var seen = new System.Collections.Generic.HashSet<string>();

        void AddBuiltIn(string id, string label, string region, ZoneTransitionManager25D.ActiveZone zone, Vector2 pos)
        {
            if (seen.Add(id))
            {
                result.Add(new WaypointEntry
                {
                    id = id,
                    label = label,
                    region = region,
                    zone = zone,
                    arrivalLocalPos = pos
                });
            }
        }

        // 1. Canonical Fantasia & Real World hub waypoints (exact live enum + coordinates)
        if (forestMap != null)
        {
            AddBuiltIn("TP_Fantasia_Spawn",   "Rừng Khởi Đầu",       "Fantasia",      ZoneTransitionManager25D.ActiveZone.FantasiaForest, forestMap.GridToLocal(22f, 21.9f));
            AddBuiltIn("TP_Fantasia_Village", "Làng Khởi Đầu",       "Fantasia",      ZoneTransitionManager25D.ActiveZone.FantasiaForest, forestMap.GridToLocal(45.8f, 38.6f));
            AddBuiltIn("TP_Fantasia_Field",   "Cánh Đồng Lúa Vàng",  "Fantasia",      ZoneTransitionManager25D.ActiveZone.FantasiaForest, forestMap.GridToLocal(74f, 52.4f));
            AddBuiltIn("TP_Fantasia_Cave",    "Cửa Hang Cổ Đại",     "Fantasia",      ZoneTransitionManager25D.ActiveZone.FantasiaForest, forestMap.GridToLocal(67.5f, 12.9f));
            AddBuiltIn("TP_Fantasia_Goblin",  "Trại Goblin Tây Nam", "Fantasia",      ZoneTransitionManager25D.ActiveZone.FantasiaForest, forestMap.GridToLocal(13.5f, 57.2f));
        }

        // 1b. Expanded Fantasia realms
        if (cityMap != null)          AddBuiltIn("TP_Fantasia_City",          "Kinh thành Fantasia",       "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaCity,          cityMap.GridToLocal(12.2f, 26.0f));
        if (prisonMap != null)        AddBuiltIn("TP_Fantasia_Prison",        "Nhà tù Kinh thành",         "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaPrison,        prisonMap.ExitSpawnLocal);
        if (arenaMap != null)         AddBuiltIn("TP_Fantasia_Arena",         "Đấu Trường",                "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaArena,         arenaMap.GridToLocal(13.2f, 27.0f));
        if (demonMap != null)         AddBuiltIn("TP_Fantasia_DemonRealm",    "Quỷ Giới",                  "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaDemonRealm,    demonMap.GridToLocal(11.8f, 32.0f));
        if (japanMap != null)         AddBuiltIn("TP_Fantasia_Japan",         "Vùng Đất Nhật Bản",         "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaJapan,         japanMap.GridToLocal(25.6f, 45.2f));
        if (japanCastleMap != null)   AddBuiltIn("TP_Fantasia_JapanCastle",   "Bên trong Thành Hoa Anh Đào", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle, japanCastleMap.ExitSpawnLocal);
        if (mikoMap != null)          AddBuiltIn("TP_Fantasia_MikoShrine",    "Đền Thờ Miko",              "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine,    mikoMap.GridToLocal(23.6f, 41.0f));
        if (mikoHallMap != null)      AddBuiltIn("TP_Fantasia_MikoHall",      "Bên trong Chính Điện Miko", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall,      mikoHallMap.ExitSpawnLocal);
        if (ninjaMap != null)         AddBuiltIn("TP_Fantasia_NinjaVillage",  "Làng Ninja",                "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage,  ninjaMap.GridToLocal(39.4f, 71.5f));
        if (ninjaCastleMap != null)   AddBuiltIn("TP_Fantasia_NinjaCastle",   "Bên trong Thành Ninja",     "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle,   ninjaCastleMap.ExitSpawnLocal);
        if (skeletonMap != null)      AddBuiltIn("TP_Fantasia_SkeletonRealm", "Lãnh Địa Người Xương",      "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, skeletonMap.GridToLocal(41.4f, 75.0f));
        if (skeletonCastleMap != null) AddBuiltIn("TP_Fantasia_SkeletonCastle", "Bên trong Lâu Đài Xương", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle, skeletonCastleMap.ExitSpawnLocal);
        if (iceForestMap != null)     AddBuiltIn("TP_Fantasia_IceForest",     "Rừng Băng Giá",             "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaIceForest,     iceForestMap.GridToLocal(35.6f, 64.5f));
        if (iceCityMap != null)       AddBuiltIn("TP_Fantasia_IceCity",       "Thành Phố Băng Giá",        "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaIceCity,       iceCityMap.GridToLocal(33.6f, 60.5f));
        if (brutalCityMap != null)    AddBuiltIn("TP_Fantasia_BrutalCity",    "Thành Phố Bê Tông",         "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity,    brutalCityMap.SpawnLocalPosition);
        if (grandPlainsMap != null)   AddBuiltIn("TP_Fantasia_GrandPlains",   "Đại Đồng Bằng Fantasia",    "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains,   grandPlainsMap.SpawnLocalPosition);
        if (centaurMap != null)       AddBuiltIn("TP_Fantasia_CentaurVillage","Làng Nhân Mã",              "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage, centaurMap.GridToLocal(27.5f, 32.5f));
        if (beachMap != null)         AddBuiltIn("TP_Fantasia_Beach",         "Bãi Biển Thiên Đường",      "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaBeach,         beachMap.GridToLocal(35.6f, 62.5f));
        if (chinaMap != null)         AddBuiltIn("TP_Fantasia_China",         "Trung Nguyên Cổ Đại",       "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaChina,         chinaMap.GridToLocal(37.6f, 67.5f));
        if (desertMap != null)        AddBuiltIn("TP_Fantasia_Desert",        "Sa Mạc Hoàng Kim",          "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaDesert,        desertMap.GridToLocal(16.8f, 42.0f));
        if (pyramidInteriorMap != null) AddBuiltIn("TP_Fantasia_PyramidInterior", "Bên trong Kim Tự Tháp", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior, pyramidInteriorMap.ExitSpawnLocal);
        if (amazonMap != null)        AddBuiltIn("TP_Fantasia_Amazon",        "Rừng Rậm Amazon",           "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaAmazon,        amazonMap.TeleportArrivalLocalPosition);
        if (amazonPyramidMap != null) AddBuiltIn("TP_Fantasia_AmazonPyramid", "Bên trong Kim Tự Tháp Amazon", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid, amazonPyramidMap.ExitSpawnLocal);
        if (minotaurCaveMap != null)  AddBuiltIn("TP_Fantasia_MinotaurCave",  "Hang Minotaur",             "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave,  minotaurCaveMap.TeleportArrivalLocalPosition);
        if (vanXuanMap != null)       AddBuiltIn("TP_Fantasia_VanXuan",       "Vạn Xuân Thành (Tết Cổ)",   "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan,       vanXuanMap.SpawnLocalPosition);
        if (vanXuanPalaceMap != null) AddBuiltIn("TP_Fantasia_VanXuanPalace", "Bên trong Hoàng Cung Vạn Xuân", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace, vanXuanPalaceMap.ExitSpawnLocal);
        if (dragonCaveMap != null)    AddBuiltIn("TP_Fantasia_DragonCave",    "Hang Rồng (Hỏa Long Động)", "Fantasia", ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave,    dragonCaveMap.SpawnLocalPosition);

        if (houseMap != null)
        {
            AddBuiltIn("TP_MainHouse", "Phòng Của Tôi", "Thế giới thực", ZoneTransitionManager25D.ActiveZone.MainHouse, houseMap.GridToLocal(4.85f, 1.95f));
        }
        else
        {
            AddBuiltIn("TP_MainHouse", "Phòng Của Tôi", "Thế giới thực", ZoneTransitionManager25D.ActiveZone.MainHouse, new Vector2(-0.063f, 1.953f));
        }

        if (vaultMap != null)
        {
            AddBuiltIn("TP_Reserve_Vault", "Điện Lưu Trữ (Kho Nhân Vật)", "Chỉ đến bằng dịch chuyển", ZoneTransitionManager25D.ActiveZone.FantasiaReserveVault, vaultMap.SpawnLocalPosition);
        }

        if (gardenMap != null)
        {
            AddBuiltIn("TP_Fantasia_Garden", "Vườn Cây (Nông trại)", "Chỉ đến bằng dịch chuyển", ZoneTransitionManager25D.ActiveZone.FantasiaGarden, gardenMap.SpawnLocalPosition);
        }

        // 2. Append any extra custom waypoints added via Inspector (never overwrite canonical ones or re-add removed TP_City_Street)
        if (allWaypoints != null)
        {
            for (int i = 0; i < allWaypoints.Length; i++)
            {
                WaypointEntry wp = allWaypoints[i];
                if (!string.IsNullOrEmpty(wp.id) && wp.id != "TP_City_Street" && seen.Add(wp.id))
                {
                    result.Add(wp);
                }
            }
        }

        return result.ToArray();
    }

    private void InitTextures()
    {
        _backdropTex = MakeTex(new Color(0.02f, 0.04f, 0.08f, 0.62f));
        _panelTex = MakeTex(new Color(0.08f, 0.11f, 0.18f, 0.96f));
        _borderTex = MakeTex(new Color(0.32f, 0.84f, 0.98f, 0.92f));
        _rowTex = MakeTex(new Color(0.13f, 0.18f, 0.27f, 0.95f));
        _rowCurrentTex = MakeTex(new Color(0.10f, 0.26f, 0.24f, 0.95f));
        _btnTex = MakeTex(new Color(0.42f, 0.88f, 0.98f, 1f));
        _btnHoverTex = MakeTex(new Color(0.68f, 0.95f, 1f, 1f));
        _pillTex = MakeTex(new Color(0.06f, 0.12f, 0.20f, 0.90f));
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
