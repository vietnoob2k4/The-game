using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interactive NPC that faces the player when nearby and opens the animated bottom
/// NPCDrawer25D slide-up panel with dialogue and custom action buttons (e.g., Gym training, Coffee gift).
/// </summary>
[DisallowMultipleComponent]
public class NeighborNPC25D : MonoBehaviour
{
    public enum ActionMode
    {
        CoffeeGift,
        GymServices,
        TalkOnly,
        GoToFantasia
    }

    public enum DefaultFacing
    {
        SE,
        SW,
        NE,
        NW
    }

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private float sortScale = 100f;
    [SerializeField, Min(0.2f)] private float interactRadius = 0.85f;
    [SerializeField] private DefaultFacing defaultFacing = DefaultFacing.SE;
    [SerializeField] private Sprite idleSE;
    [SerializeField] private Sprite idleSW;
    [SerializeField] private Sprite idleNE;
    [SerializeField] private Sprite idleNW;

    [SerializeField] private string promptLabel = "[E] Hyori";
    [SerializeField] private ActionMode actionMode = ActionMode.CoffeeGift;
    [SerializeField] private ZoneTransitionManager25D zoneManager;
    [SerializeField] private bool returnToCityMode;
    [SerializeField] private string[] dialogueLines =
    {
        "Hyori: Chào em! Hôm nay lại thức khuya code à?",
        "Hyori: Nhớ đổ rác trước 8 giờ tối nhé!",
        "Hyori: Tối nay chị nấu bún bò, qua ăn thử không?"
    };

    private bool _inRange;
    private int _lineIndex;
    private GUIStyle _pillStyle;
    private Texture2D _pillBg;

    // Optional autonomous patrol mode (used by Yaya inside Gym while preserving ActionMode.GymServices)
    private Sprite[] _patrolSE;
    private Sprite[] _patrolSW;
    private Sprite[] _patrolNE;
    private Sprite[] _patrolNW;
    // Optional walk frames exposed to GameArchiveUI25D.CaptureAnimSets for static NPCs (e.g. Vault)
    private Sprite[] _walkSE;
    private Sprite[] _walkSW;
    private Sprite[] _walkNE;
    private Sprite[] _walkNW;
    private readonly List<Sprite> _runtimeWalkSprites = new List<Sprite>();

    // Optional autonomous map-wide free-roam mode (used by assigned Vault NPCs across all 41 maps)
    private bool _freeRoamEnabled;
    private bool _roamInitialized;
    private bool _roamFramesChecked;
    private Transform _roamMapParent;
    private IWalkableMap25D _roamWalkMap;
    private float _roamSpeed = 0.88f;
    private float _roamFps = 8.5f;
    private float _roamLegMin = 3.5f;
    private float _roamLegMax = 8.5f;
    private float _roamPauseMin = 1.1f;
    private float _roamPauseMax = 3.2f;
    private float _roamAngle;
    private float _roamWalkTimer;
    private float _roamPauseTimer;
    private float _roamBlockedTimer;
    private float _roamAnimTime;
    private int _roamFacing; // 0=SE, 1=SW, 2=NE, 3=NW

    private static readonly float[] RoamCandidateAnglesRad =
    {
        45f * Mathf.Deg2Rad,    // NE (iso road axis)
        135f * Mathf.Deg2Rad,   // NW (iso road axis)
        -135f * Mathf.Deg2Rad,  // SW (iso road axis)
        -45f * Mathf.Deg2Rad,   // SE (iso road axis)
        0f,                     // E
        90f * Mathf.Deg2Rad,    // N
        180f * Mathf.Deg2Rad,   // W
        -90f * Mathf.Deg2Rad    // S
    };

    public void SetArchiveWalkFrames(Sprite[] walkSE, Sprite[] walkSW, Sprite[] walkNE, Sprite[] walkNW)
    {
        _walkSE = walkSE;
        _walkSW = walkSW;
        _walkNE = walkNE;
        _walkNW = walkNW;
    }

    /// <summary>
    /// Enables autonomous map-wide strolling using the parent map's IWalkableMap25D.ClampMove,
    /// so the NPC wanders smoothly across the entire walkable area of its map while respecting
    /// walls, furniture, water, and map boundaries.
    /// </summary>
    public void EnableFreeRoam(
        float speedMin = 0.72f,
        float speedMax = 1.08f,
        float fps = 8.5f,
        float legMin = 3.5f,
        float legMax = 8.5f,
        float pauseMin = 1.1f,
        float pauseMax = 3.2f)
    {
        _freeRoamEnabled = true;
        _roamSpeed = Random.Range(Mathf.Max(0.2f, speedMin), Mathf.Max(speedMin, speedMax));
        _roamFps = Mathf.Max(1f, fps) * (_roamSpeed / 0.88f);
        _roamLegMin = Mathf.Max(1.0f, legMin);
        _roamLegMax = Mathf.Max(_roamLegMin, legMax);
        _roamPauseMin = Mathf.Max(0.3f, pauseMin);
        _roamPauseMax = Mathf.Max(_roamPauseMin, pauseMax);
        _roamFacing = DefaultFacingToIndex(defaultFacing);
        _roamPauseTimer = Random.Range(0.15f, 2.2f);
        _roamWalkTimer = 0f;
        _roamBlockedTimer = 0f;
        _roamAnimTime = 0f;
        _roamInitialized = false;
        _roamMapParent = null;
        _roamWalkMap = null;
    }

    private static int DefaultFacingToIndex(DefaultFacing f)
    {
        switch (f)
        {
            case DefaultFacing.SW: return 1;
            case DefaultFacing.NE: return 2;
            case DefaultFacing.NW: return 3;
            default: return 0;
        }
    }

    private IWalkableMap25D ResolveRoamWalkableMap()
    {
        Transform p = transform.parent;
        if (p == null) return null;
        if (_roamMapParent == p && _roamWalkMap is Object cachedObj && cachedObj != null && !(_roamWalkMap is ApartmentWalkBounds25D))
        {
            return _roamWalkMap;
        }

        _roamMapParent = p;
        IWalkableMap25D fallback = null;
        IWalkableMap25D[] maps = p.GetComponents<IWalkableMap25D>();
        for (int i = 0; i < maps.Length; i++)
        {
            if (maps[i] == null) continue;
            if (maps[i] is ApartmentWalkBounds25D)
            {
                if (fallback == null) fallback = maps[i];
            }
            else
            {
                _roamWalkMap = maps[i];
                return _roamWalkMap;
            }
        }

        _roamWalkMap = fallback;
        return _roamWalkMap;
    }

    private void EnsureRoamWalkFrames()
    {
        if (_roamFramesChecked) return;
        _roamFramesChecked = true;

        bool hasWalk = _walkSE != null && _walkSE.Length >= 2 &&
                       _walkSW != null && _walkSW.Length >= 2 &&
                       _walkNE != null && _walkNE.Length >= 2 &&
                       _walkNW != null && _walkNW.Length >= 2;
        if (hasWalk) return;

        if (_walkSE == null || _walkSE.Length < 2) _walkSE = SliceRowFromIdleSprite(idleSE);
        if (_walkSW == null || _walkSW.Length < 2) _walkSW = SliceRowFromIdleSprite(idleSW);
        if (_walkNE == null || _walkNE.Length < 2) _walkNE = SliceRowFromIdleSprite(idleNE);
        if (_walkNW == null || _walkNW.Length < 2) _walkNW = SliceRowFromIdleSprite(idleNW);
    }

    private Sprite[] SliceRowFromIdleSprite(Sprite idle)
    {
        if (idle == null || idle.texture == null) return null;
        Texture2D tex = idle.texture;
        Rect r = idle.rect;
        float cw = Mathf.Floor(r.width);
        float ch = Mathf.Floor(r.height);
        if (cw <= 1f || ch <= 1f || tex.width < cw * 2f) return new[] { idle };

        int cols = Mathf.FloorToInt((tex.width + 0.5f) / cw);
        if (cols < 2) return new[] { idle };

        float ry = Mathf.Clamp(Mathf.Round(r.y), 0f, Mathf.Max(0f, tex.height - ch));
        Vector2 pivotNorm = new Vector2(idle.pivot.x / r.width, idle.pivot.y / r.height);
        float ppu = idle.pixelsPerUnit > 0f ? idle.pixelsPerUnit : 120f;
        int idleCol = Mathf.Clamp(Mathf.RoundToInt(r.x / cw), 0, cols - 1);

        Sprite[] row = new Sprite[cols];
        for (int c = 0; c < cols; c++)
        {
            if (c == idleCol)
            {
                row[c] = idle;
                continue;
            }
            float rx = c * cw;
            if (rx + cw > tex.width + 0.5f)
            {
                row[c] = idle;
                continue;
            }
            float clampedRx = Mathf.Min(rx, tex.width - cw);
            Sprite sp = Sprite.Create(tex, new Rect(clampedRx, ry, cw, ch), pivotNorm, ppu, 0, SpriteMeshType.FullRect);
            _runtimeWalkSprites.Add(sp);
            row[c] = sp;
        }
        return row;
    }

    private Sprite[] GetRoamDirectionFrames(int facingIdx)
    {
        switch (facingIdx)
        {
            case 1: return _walkSW ?? _walkSE;
            case 2: return _walkNE ?? _walkSE;
            case 3: return _walkNW ?? _walkSW ?? _walkSE;
            default: return _walkSE ?? _walkSW;
        }
    }

    private void ApplyRoamFrame(int frameIndex)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = GetRoamDirectionFrames(_roamFacing);
        if (set != null && set.Length > 0)
        {
            Sprite sp = set[Mathf.Abs(frameIndex) % set.Length];
            if (sp != null && spriteRenderer.sprite != sp)
            {
                spriteRenderer.sprite = sp;
            }
            return;
        }

        Sprite fallback = _roamFacing == 1 ? idleSW : (_roamFacing == 2 ? idleNE : (_roamFacing == 3 ? idleNW : idleSE));
        SetIdleSprite(fallback ?? GetDefaultIdleSprite());
    }

    private static Vector2 RoamAngleToIsoStep(float angleRad, float distance)
    {
        return new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad) * 0.55f) * distance;
    }

    private bool PickClearRoamHeading(IWalkableMap25D map, Vector2 cur, bool avoidReverse)
    {
        int bestIdx = -1;
        float bestScore = -999f;
        float bestClearance = 0f;

        int fallbackIdx = -1;
        float fallbackClearance = 0f;

        for (int i = 0; i < RoamCandidateAnglesRad.Length; i++)
        {
            float ang = RoamCandidateAnglesRad[i];
            Vector2 probeStep = RoamAngleToIsoStep(ang, 0.38f);
            Vector2 p = cur;
            for (int s = 0; s < 3; s++)
            {
                p = map.ClampMove(p, probeStep);
            }
            float clearance = Vector2.Distance(p, cur);
            if (clearance < 0.20f) continue;

            if (clearance > fallbackClearance)
            {
                fallbackClearance = clearance;
                fallbackIdx = i;
            }

            float angleDiff = Mathf.Abs(Mathf.DeltaAngle(_roamAngle * Mathf.Rad2Deg, ang * Mathf.Rad2Deg));
            if (avoidReverse && angleDiff > 135f) continue;

            bool isIsoAxis = i < 4;
            float score = clearance * 1.4f
                        + (isIsoAxis ? 0.32f : 0f)
                        + (angleDiff >= 35f && angleDiff <= 115f ? 0.20f : 0f)
                        + Random.Range(0f, 0.85f);
            if (score > bestScore)
            {
                bestScore = score;
                bestIdx = i;
                bestClearance = clearance;
            }
        }

        int chosen = bestIdx >= 0 ? bestIdx : fallbackIdx;
        if (chosen >= 0)
        {
            float baseAng = RoamCandidateAnglesRad[chosen];
            float jitter = bestClearance > 0.85f ? Random.Range(-6f, 6f) * Mathf.Deg2Rad : 0f;
            _roamAngle = baseAng + jitter;
            _roamWalkTimer = Random.Range(_roamLegMin, _roamLegMax);
            _roamBlockedTimer = 0f;
            return true;
        }

        // Gentle wall-safe escape if spawn position slightly overlaps a blocked prop margin
        for (int i = 0; i < RoamCandidateAnglesRad.Length; i++)
        {
            float ang = RoamCandidateAnglesRad[i];
            Vector2 escaped = map.ClampMove(cur, RoamAngleToIsoStep(ang, 0.65f));
            if (Vector2.Distance(escaped, cur) > 0.12f)
            {
                transform.localPosition = new Vector3(escaped.x, escaped.y, 0f);
                _roamAngle = ang;
                _roamWalkTimer = Random.Range(_roamLegMin, _roamLegMax);
                _roamBlockedTimer = 0f;
                return true;
            }
        }

        return false;
    }

    private void UpdateFreeRoamMovement()
    {
        if (GameTitleMenu25D.IsOverlayOpen)
        {
            ApplyRoamFrame(0);
            return;
        }

        IWalkableMap25D map = ResolveRoamWalkableMap();
        if (map == null)
        {
            SetIdleSprite(GetDefaultIdleSprite());
            return;
        }

        EnsureRoamWalkFrames();

        float dt = Mathf.Min(Time.deltaTime, 0.08f);
        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);

        if (!_roamInitialized)
        {
            _roamInitialized = true;
            _roamAngle = RoamCandidateAnglesRad[Random.Range(0, 4)];
        }

        if (_roamPauseTimer > 0f)
        {
            _roamPauseTimer -= dt;
            ApplyRoamFrame(0);
            if (_roamPauseTimer <= 0f)
            {
                if (!PickClearRoamHeading(map, cur, avoidReverse: false))
                {
                    _roamPauseTimer = Random.Range(1.4f, 2.8f);
                }
            }
            return;
        }

        if (_roamWalkTimer <= 0f)
        {
            if (Random.value < 0.72f)
            {
                _roamPauseTimer = Random.Range(_roamPauseMin, _roamPauseMax);
                ApplyRoamFrame(0);
                return;
            }

            if (!PickClearRoamHeading(map, cur, avoidReverse: true))
            {
                _roamPauseTimer = Random.Range(_roamPauseMin, _roamPauseMax);
                ApplyRoamFrame(0);
                return;
            }
        }

        Vector2 desiredDelta = RoamAngleToIsoStep(_roamAngle, _roamSpeed * dt);
        float wanted = desiredDelta.magnitude;
        Vector2 next = map.ClampMove(cur, desiredDelta);
        Vector2 actualDelta = next - cur;
        float moved = actualDelta.magnitude;

        if (moved > 0.0001f)
        {
            transform.localPosition = new Vector3(next.x, next.y, 0f);
            _roamFacing = actualDelta.y <= 0f ? (actualDelta.x >= 0f ? 0 : 1) : (actualDelta.x >= 0f ? 2 : 3);
            float animRatio = wanted > 0.0001f ? Mathf.Clamp(moved / wanted, 0.35f, 1.15f) : 1f;
            _roamAnimTime += dt * _roamFps * animRatio;
            ApplyRoamFrame(Mathf.FloorToInt(_roamAnimTime));
        }
        else
        {
            ApplyRoamFrame(0);
        }

        if (wanted > 0.0001f && moved < wanted * 0.35f)
        {
            _roamBlockedTimer += dt;
            if (_roamBlockedTimer >= 0.22f)
            {
                _roamBlockedTimer = 0f;
                if (!PickClearRoamHeading(map, next, avoidReverse: true))
                {
                    _roamPauseTimer = Random.Range(1.2f, 2.4f);
                    ApplyRoamFrame(0);
                }
            }
        }
        else
        {
            _roamBlockedTimer = 0f;
        }

        _roamWalkTimer -= dt;
    }

    public void ReassignToMap(
        Transform player,
        PlayerInventoryStatus25D inv,
        GameHUD25D gameHud,
        string displayName,
        string[] lines,
        DefaultFacing facing,
        float radius = 0.95f)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (player != null) playerTransform = player;
        if (inv != null) inventory = inv;
        if (gameHud != null) hud = gameHud;
        if (!string.IsNullOrEmpty(displayName)) promptLabel = $"[E] {displayName}";
        if (lines != null && lines.Length > 0) dialogueLines = lines;
        defaultFacing = facing;
        interactRadius = Mathf.Max(0.2f, radius);
        _lineIndex = 0;
        UpdateDepthSort();
        SetIdleSprite(GetDefaultIdleSprite());
    }
    private Vector2[] _patrolWaypointsLocal;
    private float _patrolSpeed = 0.85f;
    private float _patrolFps = 8.5f;
    private float _patrolPauseMin = 1.4f;
    private float _patrolPauseMax = 3.0f;
    private int _patrolIndex;
    private float _patrolPauseTimer;
    private float _patrolAnimTime;
    private int _patrolFacing; // 0=SE, 1=SW, 2=NE, 3=NW

    public void ConfigureTalkNpc(
        SpriteRenderer renderer,
        Transform player,
        PlayerInventoryStatus25D inv,
        GameHUD25D gameHud,
        string displayName,
        Sprite sSE, Sprite sSW, Sprite sNE, Sprite sNW,
        string[] lines,
        DefaultFacing facing = DefaultFacing.SE,
        float radius = 0.95f)
    {
        spriteRenderer = renderer;
        playerTransform = player;
        inventory = inv;
        hud = gameHud;
        promptLabel = $"[E] {displayName}";
        actionMode = ActionMode.TalkOnly;
        defaultFacing = facing;
        interactRadius = Mathf.Max(0.2f, radius);
        idleSE = sSE;
        idleSW = sSW;
        idleNE = sNE;
        idleNW = sNW;
        dialogueLines = lines;
        _lineIndex = 0;
        UpdateDepthSort();
        SetIdleSprite(GetDefaultIdleSprite());
    }

    public void EnablePatrol(
        Vector2[] waypointsLocal,
        Sprite[] walkSE, Sprite[] walkSW, Sprite[] walkNE, Sprite[] walkNW,
        float speed = 0.85f,
        float fps = 8.5f,
        float pauseMin = 1.4f,
        float pauseMax = 3.0f)
    {
        _patrolWaypointsLocal = waypointsLocal;
        _patrolSE = walkSE;
        _patrolSW = walkSW;
        _patrolNE = walkNE;
        _patrolNW = walkNW;
        _patrolSpeed = Mathf.Max(0.15f, speed);
        _patrolFps = Mathf.Max(1f, fps);
        _patrolPauseMin = Mathf.Max(0.2f, pauseMin);
        _patrolPauseMax = Mathf.Max(_patrolPauseMin, pauseMax);
        _patrolIndex = 0;
        _patrolPauseTimer = Random.Range(0.2f, 0.8f);
        if (waypointsLocal != null && waypointsLocal.Length > 0)
        {
            transform.localPosition = new Vector3(waypointsLocal[0].x, waypointsLocal[0].y, 0f);
        }
        UpdateDepthSort();
        ApplyPatrolFrame(0);
    }

    private void ApplyPatrolFrame(int index)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = _patrolFacing == 0 ? _patrolSE : (_patrolFacing == 1 ? _patrolSW : (_patrolFacing == 2 ? _patrolNE : _patrolNW));
        if (set == null || set.Length == 0) return;
        spriteRenderer.sprite = set[Mathf.Clamp(index, 0, set.Length - 1)];
    }

    private void UpdatePatrolMovement()
    {
        int count = _patrolWaypointsLocal != null ? _patrolWaypointsLocal.Length : 0;
        if (count < 2) return;

        if (_patrolPauseTimer > 0f)
        {
            _patrolPauseTimer -= Time.deltaTime;
            ApplyPatrolFrame(0);
            return;
        }

        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 tgt = _patrolWaypointsLocal[_patrolIndex % count];
        Vector2 to = tgt - cur;
        float d = to.magnitude;
        if (d <= 0.04f)
        {
            _patrolIndex = (_patrolIndex + 1) % count;
            _patrolPauseTimer = Random.Range(_patrolPauseMin, _patrolPauseMax);
            ApplyPatrolFrame(0);
            return;
        }

        Vector2 dir = to / d;
        _patrolFacing = dir.y <= 0f ? (dir.x >= 0f ? 0 : 1) : (dir.x >= 0f ? 2 : 3);
        Vector2 next = cur + dir * Mathf.Min(d, _patrolSpeed * Time.deltaTime);
        transform.localPosition = new Vector3(next.x, next.y, 0f);
        _patrolAnimTime += Time.deltaTime * _patrolFps;
        ApplyPatrolFrame(Mathf.FloorToInt(_patrolAnimTime) % 8);
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();

        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.90f));
        _pillBg.Apply();
        UpdateDepthSort();
        SetIdleSprite(GetDefaultIdleSprite());
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
        for (int i = 0; i < _runtimeWalkSprites.Count; i++)
        {
            if (_runtimeWalkSprites[i] != null) Destroy(_runtimeWalkSprites[i]);
        }
        _runtimeWalkSprites.Clear();
    }

    private string ExtractNpcName()
    {
        if (string.IsNullOrEmpty(promptLabel)) return name;
        return promptLabel.Replace("[E] ", "").Trim();
    }

    private string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        if (colon > 0 && colon < 32)
        {
            return line.Substring(colon + 1).Trim();
        }
        return line;
    }

    private void Update()
    {
        UpdateDepthSort();

        if (playerTransform == null || !gameObject.activeInHierarchy)
        {
            _inRange = false;
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        bool sameZone = ModernCityWorld25D.TryGetPlayerLocalInParent(transform.parent, playerTransform, out Vector2 playerInMyParent);
        Vector2 diff = sameZone
            ? new Vector2(
                playerInMyParent.x - transform.localPosition.x,
                playerInMyParent.y - transform.localPosition.y)
            : new Vector2(999f, 999f);
        float dist = sameZone ? diff.magnitude : 999f;
        _inRange = sameZone && dist <= interactRadius;

        bool hasPatrol = _patrolWaypointsLocal != null && _patrolWaypointsLocal.Length >= 2;
        bool hasMovement = hasPatrol || _freeRoamEnabled;
        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (sameZone && dist <= interactRadius * 1.4f && (!hasMovement || drawerOpen || _inRange))
        {
            FaceDirection(diff);
            if (hasPatrol)
            {
                _patrolFacing = diff.y <= 0f ? (diff.x >= 0f ? 0 : 1) : (diff.x >= 0f ? 2 : 3);
                ApplyPatrolFrame(0);
            }
            else if (_freeRoamEnabled)
            {
                _roamFacing = diff.y <= 0f ? (diff.x >= 0f ? 0 : 1) : (diff.x >= 0f ? 2 : 3);
                ApplyRoamFrame(0);
            }
        }
        else if (hasPatrol && !drawerOpen)
        {
            UpdatePatrolMovement();
            UpdateDepthSort();
        }
        else if (_freeRoamEnabled && !drawerOpen)
        {
            UpdateFreeRoamMovement();
            UpdateDepthSort();
        }
        else
        {
            SetIdleSprite(GetDefaultIdleSprite());
        }

        if (!_inRange)
        {
            if (drawerOpen) drawer.Close(this);
            return;
        }

        if (drawerOpen)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                AdvanceLine(drawer);
            }
        }
        else if (hud == null || !hud.IsAnyPanelOpen)
        {
            string shownLabel = !string.IsNullOrEmpty(promptLabel) && promptLabel.StartsWith("[E] ")
                ? "[E] " + StoryDialogue25D.ResolveNpcDisplayName(this, ExtractNpcName())
                : promptLabel;
            InteractionMenu25D.EnsureInstance(hud).Register(this, shownLabel, () => OpenDrawer(drawer));
        }
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string npcName = ExtractNpcName();
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Xin chào!";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();

        if (actionMode == ActionMode.GoToFantasia)
        {
            if (zoneManager == null) zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>();
            if (returnToCityMode)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Quay lại thành phố", () =>
                {
                    drawer.Close(this);
                    if (zoneManager != null) zoneManager.ReturnFromFantasiaToStreet();
                }, primary: true));
            }
            else
            {
                bool isIntroduced = StoryQuestManager25D.HasMetPerona || GameSaveSystem25D.IsExplorationMode;
                bool canTravel = StoryQuestManager25D.CanTravelViaPerona;
                bool nightDone = StoryQuestManager25D.Instance != null && StoryQuestManager25D.Instance.HasStoryFlag("CH1_NIGHT_CALL_DONE");
                string btnLabel = isIntroduced
                    ? GameLocalization25D.T("Đi tới Fantasia", "Go to Fantasia")
                    : GameLocalization25D.T("Đi thử", "Give It a Try");
                actions.Add(new NPCDrawer25D.DrawerAction(btnLabel, () =>
                {
                    if (!StoryQuestManager25D.CanTravelViaPerona)
                    {
                        string warnWho = StoryDialogue25D.ResolveNpcDisplayName(this, "Perona");
                        if (hud != null) hud.ShowToast(GameLocalization25D.T(
                            $"{warnWho}: Khoan đã, hôm nay cậu còn việc dở dang mà! Xong hết rồi quay lại tìm tớ nhé.",
                            $"{warnWho}: Hang on — you still have a few errands left today! Come back once you're done."), 3.6f);
                        return;
                    }
                    if (StoryQuestManager25D.Instance != null)
                        StoryQuestManager25D.Instance.SetStoryFlagSilent(StoryQuestManager25D.FlagMetPerona);
                    drawer.Close(this);
                    if (zoneManager != null) zoneManager.GoToFantasiaForest();
                }, primary: canTravel || nightDone));
            }
        }
        else if (actionMode == ActionMode.GymServices)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Tập nhanh (-30,000đ)", () =>
            {
                if (inventory != null && inventory.TrainAtGym(30000, 1, 10))
                {
                    drawer.SetMessage("Tuyệt vời! Bạn đã tập xong một buổi chất lượng (+1 ATK, +10 Max Thể lực, hồi 15 HP).");
                    if (hud != null) hud.ShowToast("Tập gym xong: +1 ATK • +10 Max TL!");
                }
                else
                {
                    drawer.SetMessage("Bạn chưa đủ 30,000đ để đăng ký buổi tập nhanh rồi.");
                }
            }, primary: true));

            actions.Add(new NPCDrawer25D.DrawerAction("Nước tăng lực (-15,000đ)", () =>
            {
                if (inventory != null && inventory.RestoreStaminaPaid(15000, 100))
                {
                    drawer.SetMessage("Đây, uống mát rồi quay lại tập tiếp nhé! (Hồi đầy Thể lực)");
                    if (hud != null) hud.ShowToast("Đã hồi đầy Thể lực (-15,000đ)");
                }
                else
                {
                    drawer.SetMessage("Bạn cần 15,000đ để mua nước tăng lực.");
                }
            }));
        }
        else if (actionMode == ActionMode.CoffeeGift && inventory != null && inventory.FindItem("coffee") != null)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Tặng cà phê", () =>
            {
                if (inventory.ConsumeItemById("coffee"))
                {
                    drawer.SetMessage("Ôi cảm ơn bạn nhiều nhé! Đúng lúc đang thèm cà phê sữa đá luôn!");
                    if (hud != null) hud.ShowToast($"Đã tặng Cà phê sữa đá cho {npcName}");
                }
                else
                {
                    drawer.SetMessage("Bạn hết cà phê sữa đá mất rồi.");
                }
            }, primary: true));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = idleSE != null ? idleSE : (idleSW != null ? idleSW : (spriteRenderer != null ? spriteRenderer.sprite : GetDefaultIdleSprite()));
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale)
                + ModernCityWorld25D.GetSortOrderOffset(transform.parent);
        }
    }

    private Sprite GetDefaultIdleSprite()
    {
        switch (defaultFacing)
        {
            case DefaultFacing.SW: return idleSW != null ? idleSW : idleSE;
            case DefaultFacing.NE: return idleNE != null ? idleNE : idleSE;
            case DefaultFacing.NW: return idleNW != null ? idleNW : idleSE;
            default: return idleSE;
        }
    }

    private void FaceDirection(Vector2 diff)
    {
        if (diff.y >= 0f)
        {
            SetIdleSprite(diff.x >= 0f ? idleNE : idleNW);
        }
        else
        {
            SetIdleSprite(diff.x >= 0f ? idleSE : idleSW);
        }
    }

    private void SetIdleSprite(Sprite s)
    {
        if (spriteRenderer != null && s != null && spriteRenderer.sprite != s)
        {
            spriteRenderer.sprite = s;
        }
    }

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
