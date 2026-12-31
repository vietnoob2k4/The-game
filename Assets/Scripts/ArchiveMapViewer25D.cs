using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

/// <summary>
/// Full-screen interactive 1:1 in-game map viewer inside Archive ("Xem bản đồ chi tiết").
/// Drives Camera.main directly (100% URP/Built-in/WebGL compatible, native resolution, zero RenderTexture!)
/// while temporarily isolating the target zone root and pausing CameraFollow25D.
/// Supports cursor-centered zoom, drag/WASD panning, AND clicking any NPC or Enemy on the map
/// to slide out an animated info drawer from the right side of the screen.
/// </summary>
[DisallowMultipleComponent]
public class ArchiveMapViewer25D : MonoBehaviour
{
    private struct SavedRootState
    {
        public GameObject root;
        public bool wasActive;
    }

    private sealed class MapEntityEntry
    {
        public Transform transform;
        public SpriteRenderer sr;
        public bool isEnemy;
        public bool isBoss;
        public bool isCompanion;
        public bool isMerchant;
        public string name;
        public string objectName;
        public string role;
        public string dialogue;
        public string attackVerb;
        public int hp;
        public int atk;
        public int exp;
        public int gold;
        public float moveSpeed;
        public float aggroRadius;
        public float attackRadius;
        public float attackCooldown;
        public float respawnMin;
        public float respawnMax;
        public float interactRadius;
        public Sprite portrait;
        public Sprite[][] walkDirs;
        public Sprite[][] attackDirs;
        public Sprite[] idleDirs;
        public bool hasWalkAnim;
        public bool hasAttackAnim;
        public bool hasMultiDirIdle;
    }

    private static ArchiveMapViewer25D _instance;
    private static readonly string[] DirLabels = { "SE", "SW", "NE", "NW" };

    private Camera _mainCam;
    private CameraFollow25D _camFollow;
    private bool _savedCamFollowEnabled;
    private Vector3 _savedCamPos;
    private Quaternion _savedCamRot;
    private bool _savedCamOrtho;
    private float _savedCamOrthoSize;
    private Color _savedCamBg;
    private CameraClearFlags _savedCamClearFlags;

    private readonly List<SavedRootState> _savedRoots = new List<SavedRootState>();
    private readonly List<MapEntityEntry> _entities = new List<MapEntityEntry>();

    private bool _isOpen;
    private Transform _targetRoot;
    private string _mapTitle = "";
    private string _sizeTag = "";
    private int _npcCount;
    private int _enemyCount;
    private int _bossCount;
    private Color _bgColor = new Color(0.06f, 0.08f, 0.12f, 1f);

    // Camera-plane bounds of targetRoot
    private Vector3 _originWorld;
    private Vector3 _camRight = Vector3.right;
    private Vector3 _camUp = Vector3.up;
    private Vector3 _camFwd = Vector3.forward;
    private Quaternion _camRot = Quaternion.identity;
    private float _minX, _maxX, _minY, _maxY;
    private float _fitOrthoSize = 8f;
    private float _minOrthoSize = 2.0f;
    private float _maxOrthoSize = 40f;
    private float _orthoSize = 8f;
    private Vector2 _focusXY;

    // Input & Right-side entity drawer state
    private bool _mouseDown;
    private bool _dragging;
    private Vector2 _mouseDownPos;
    private Vector2 _lastMousePos;
    private float _dragDist;
    private int _pinchId0 = -1;
    private int _pinchId1 = -1;
    private float _prevPinchDist;
    private bool _isPinching;

    private MapEntityEntry _selectedEntity;
    private MapEntityEntry _hoveredEntity;
    private bool _drawerOpen;
    private float _drawerAnim;
    private Vector2 _drawerScroll;
    private float _lastDrawerContentH = 260f;
    private int _previewDir;
    private bool _previewPlay = true;

    private Texture2D _texBar, _texDrawer, _texCard, _texStatBg, _texBtn, _texBtnHover, _texBtnActive;
    private Texture2D _texGold, _texGoldDim, _texBorder, _texCyan, _texRed, _texGreen, _texWhite;
    private GUIStyle _titleSt, _subSt, _btnSt, _btnActiveSt, _hintSt, _zoomSt;
    private GUIStyle _drwTitleSt, _drwSecSt, _drwLblSt, _drwMutedSt, _statValSt, _statLblSt, _badgeSt;

    public bool IsOpen => _isOpen;

    public bool TryCloseEntityDrawer()
    {
        if (_drawerOpen)
        {
            _drawerOpen = false;
            return true;
        }
        return false;
    }

    public static ArchiveMapViewer25D EnsureInstance()
    {
        if (_instance != null) return _instance;
        _instance = FindAnyObjectByType<ArchiveMapViewer25D>(FindObjectsInactive.Include);
        if (_instance != null) return _instance;
        GameObject host = new GameObject("ArchiveMapViewerHost");
        _instance = host.AddComponent<ArchiveMapViewer25D>();
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        BuildStyles();
    }

    private void OnDestroy()
    {
        if (_isOpen) Close();
        DestroyTex(_texBar); DestroyTex(_texDrawer); DestroyTex(_texCard); DestroyTex(_texStatBg);
        DestroyTex(_texBtn); DestroyTex(_texBtnHover); DestroyTex(_texBtnActive);
        DestroyTex(_texGold); DestroyTex(_texGoldDim); DestroyTex(_texBorder);
        DestroyTex(_texCyan); DestroyTex(_texRed); DestroyTex(_texGreen); DestroyTex(_texWhite);
        if (_instance == this) _instance = null;
    }

    private void BuildStyles()
    {
        if (_texBar != null) return;
        _texBar = MakeTex(new Color(0.05f, 0.07f, 0.12f, 0.96f));
        _texDrawer = MakeTex(new Color(0.06f, 0.08f, 0.14f, 0.97f));
        _texCard = MakeTex(new Color(0.10f, 0.13f, 0.21f, 0.95f));
        _texStatBg = MakeTex(new Color(0.08f, 0.10f, 0.16f, 0.96f));
        _texBtn = MakeTex(new Color(0.13f, 0.17f, 0.27f, 0.96f));
        _texBtnHover = MakeTex(new Color(0.24f, 0.30f, 0.44f, 0.98f));
        _texBtnActive = MakeTex(new Color(0.50f, 0.37f, 0.13f, 0.96f));
        _texGold = MakeTex(new Color(0.96f, 0.80f, 0.38f, 1f));
        _texGoldDim = MakeTex(new Color(0.68f, 0.54f, 0.25f, 0.92f));
        _texBorder = MakeTex(new Color(0.28f, 0.34f, 0.46f, 0.95f));
        _texCyan = MakeTex(new Color(0.36f, 0.88f, 0.98f, 1f));
        _texRed = MakeTex(new Color(0.92f, 0.32f, 0.32f, 1f));
        _texGreen = MakeTex(new Color(0.36f, 0.88f, 0.54f, 1f));
        _texWhite = MakeTex(Color.white);
    }

    private void EnsureGUIStyles()
    {
        BuildStyles();
        if (_titleSt != null) return;
        _titleSt = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.48f) } };
        _subSt = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.76f, 0.82f, 0.92f) } };
        _btnSt = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.96f, 0.97f, 1f), background = _texBtn },
            hover = { textColor = new Color(1f, 0.92f, 0.60f), background = _texBtnHover }
        };
        _btnActiveSt = new GUIStyle(_btnSt)
        {
            normal = { textColor = new Color(1f, 0.94f, 0.72f), background = _texBtnActive }
        };
        _hintSt = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.84f, 0.89f, 0.96f, 0.92f) } };
        _zoomSt = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.45f, 0.90f, 1f) } };
        _drwTitleSt = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(1f, 0.88f, 0.48f) } };
        _drwSecSt = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.90f, 0.64f) } };
        _drwLblSt = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(0.92f, 0.94f, 0.98f) } };
        _drwMutedSt = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.68f, 0.75f, 0.86f) } };
        _statValSt = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.94f, 0.74f) } };
        _statLblSt = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.66f, 0.74f, 0.86f) } };
        _badgeSt = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
    }

    public bool Open(ZoneTransitionManager25D.ActiveZone zone, string displayName, string rootName, string sizeTag, int npcCount, int enemyCount, int bossCount, Color backdrop)
    {
        Close();

        GameObject targetGo = FindZoneRootGameObject(zone, rootName);
        if (targetGo == null)
        {
            Debug.LogWarning($"[ArchiveMapViewer25D] Root not found for zone {zone} ({rootName}).");
            return false;
        }

        _mainCam = Camera.main;
        if (_mainCam == null) _mainCam = FindAnyObjectByType<Camera>(FindObjectsInactive.Exclude);
        if (_mainCam == null)
        {
            Debug.LogWarning("[ArchiveMapViewer25D] No active Camera found in scene.");
            return false;
        }

        _mapTitle = displayName;
        _sizeTag = sizeTag;
        _npcCount = npcCount;
        _enemyCount = enemyCount;
        _bossCount = bossCount;
        _bgColor = backdrop;

        _camFollow = _mainCam.GetComponent<CameraFollow25D>();
        if (_camFollow != null)
        {
            _savedCamFollowEnabled = _camFollow.enabled;
            _camFollow.enabled = false;
        }
        _savedCamPos = _mainCam.transform.position;
        _savedCamRot = _mainCam.transform.rotation;
        _savedCamOrtho = _mainCam.orthographic;
        _savedCamOrthoSize = _mainCam.orthographicSize;
        _savedCamBg = _mainCam.backgroundColor;
        _savedCamClearFlags = _mainCam.clearFlags;

        GameTitleMenu25D menu = GameTitleMenu25D.Instance;
        var zoneRootSet = new HashSet<GameObject>();
        var nodes = GameMiniMap25D.WorldNodes;
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] sceneRoots = scene.GetRootGameObjects();
        for (int i = 0; i < nodes.Length; i++)
        {
            string rn = nodes[i].rootName;
            for (int j = 0; j < sceneRoots.Length; j++)
            {
                GameObject sr = sceneRoots[j];
                if (sr != null && (sr.name == rn || (rn == "HouseRoot" && sr.name == "MainHouseRoot") || (rn == "MainHouseRoot" && sr.name == "HouseRoot")))
                    zoneRootSet.Add(sr);
            }
        }
        zoneRootSet.Add(targetGo);
        GameObject connectorsRoot = ModernCityWorld25D.ConnectorsRootObject;
        if (connectorsRoot != null) zoneRootSet.Add(connectorsRoot);

        _savedRoots.Clear();
        foreach (GameObject go in zoneRootSet)
        {
            if (go == null || go == gameObject) continue;
            if (_mainCam.transform.IsChildOf(go.transform)) continue;
            if (menu != null && menu.transform.IsChildOf(go.transform)) continue;

            _savedRoots.Add(new SavedRootState { root = go, wasActive = go.activeSelf });
            if (go != targetGo && go.activeSelf) go.SetActive(false);
        }

        if (!targetGo.activeSelf) targetGo.SetActive(true);
        FantasiaReserveVaultMap25D vaultMap = targetGo.GetComponent<FantasiaReserveVaultMap25D>();
        if (vaultMap != null) vaultMap.EnsureExtraVaultNPCs();
        _targetRoot = targetGo.transform;

        _camRot = _savedCamRot;
        if (_targetRoot.GetComponent<Billboard25D>() != null) _targetRoot.rotation = _camRot;

        _camRight = _camRot * Vector3.right;
        _camUp = _camRot * Vector3.up;
        _camFwd = _camRot * Vector3.forward;
        _originWorld = _targetRoot.position;

        ComputeCameraPlaneBounds(_targetRoot);
        ScanEntitiesOnMap(_targetRoot);

        _focusXY = new Vector2((_minX + _maxX) * 0.5f, (_minY + _maxY) * 0.5f);
        _orthoSize = _fitOrthoSize;
        _dragging = false;
        _mouseDown = false;
        _selectedEntity = null;
        _hoveredEntity = null;
        _drawerOpen = false;
        _drawerAnim = 0f;
        _isOpen = true;

        ApplyCameraNow();
        return true;
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _dragging = false;
        _mouseDown = false;
        _pinchId0 = _pinchId1 = -1;
        _prevPinchDist = 0f;
        _isPinching = false;
        _selectedEntity = null;
        _hoveredEntity = null;
        _drawerOpen = false;
        _drawerAnim = 0f;
        _entities.Clear();
        _targetRoot = null;

        RestoreRoots();

        if (_mainCam != null)
        {
            _mainCam.transform.position = _savedCamPos;
            _mainCam.transform.rotation = _savedCamRot;
            _mainCam.orthographic = _savedCamOrtho;
            _mainCam.orthographicSize = _savedCamOrthoSize;
            _mainCam.backgroundColor = _savedCamBg;
            _mainCam.clearFlags = _savedCamClearFlags;
        }
        if (_camFollow != null)
        {
            _camFollow.enabled = _savedCamFollowEnabled;
            if (_camFollow.enabled) _camFollow.ApplyViewNow();
        }
        _mainCam = null;
        _camFollow = null;
    }

    private void ScanEntitiesOnMap(Transform root)
    {
        _entities.Clear();
        var seenGos = new HashSet<GameObject>();
        int liveNpcs = 0, liveEnemies = 0, liveBosses = 0;

        MonoBehaviour[] all = root.GetComponentsInChildren<MonoBehaviour>(false);
        for (int i = 0; i < all.Length; i++)
        {
            MonoBehaviour mb = all[i];
            if (mb == null || !mb.gameObject.activeInHierarchy) continue;

            if (mb is WolfEnemy25D w)
            {
                if (!seenGos.Add(w.gameObject)) continue;
                SpriteRenderer sr = w.SpriteRenderer != null ? w.SpriteRenderer : w.GetComponentInChildren<SpriteRenderer>(false);
                if (sr == null) continue;
                bool boss = GameArchiveUI25D.GetBool(w, "isBoss", w.IsBoss);
                GameArchiveUI25D.CaptureAnimSets(w, out Sprite[][] wDirs, out Sprite[][] aDirs, out Sprite[] iDirs, out bool hasW, out bool hasA, out bool hasMulti);
                _entities.Add(new MapEntityEntry
                {
                    transform = w.transform,
                    sr = sr,
                    isEnemy = true,
                    isBoss = boss,
                    name = w.EnemyName,
                    objectName = w.gameObject.name,
                    role = boss ? "BOSS" : "Quái thường",
                    attackVerb = GameArchiveUI25D.GetStr(w, "attackVerb", "tấn công"),
                    hp = GameSaveSystem25D.ScaleEnemyHp(GameArchiveUI25D.GetInt(w, "maxHp", w.BaseMaxHp)),
                    atk = GameSaveSystem25D.ScaleEnemyAtk(GameArchiveUI25D.GetInt(w, "attackDamage", w.BaseAttackDamage)),
                    exp = GameArchiveUI25D.GetInt(w, "expReward", 25),
                    gold = GameArchiveUI25D.GetInt(w, "goldReward", 50),
                    moveSpeed = GameArchiveUI25D.GetFloat(w, "moveSpeed", 1.45f),
                    aggroRadius = GameArchiveUI25D.GetFloat(w, "aggroRadius", 3.2f),
                    attackRadius = GameArchiveUI25D.GetFloat(w, "biteRadius", 0.68f),
                    attackCooldown = GameArchiveUI25D.GetFloat(w, "biteCooldown", 1.35f),
                    respawnMin = GameArchiveUI25D.GetFloat(w, "respawnSeconds", 15f),
                    respawnMax = GameArchiveUI25D.GetFloat(w, "respawnMaxSeconds", 0f),
                    portrait = sr.sprite ?? GameArchiveUI25D.FirstAnySprite(wDirs),
                    walkDirs = wDirs,
                    attackDirs = aDirs,
                    idleDirs = iDirs,
                    hasWalkAnim = hasW,
                    hasAttackAnim = hasA,
                    hasMultiDirIdle = hasMulti
                });
                liveEnemies++;
                if (boss) liveBosses++;
                continue;
            }

            if (mb is ArenaGladiatorDuelist25D) continue;
            string tName = mb.GetType().Name;
            if (!GameArchiveUI25D.IsNpcScriptName(tName)) continue;
            if (!seenGos.Add(mb.gameObject)) continue;

            SpriteRenderer nsr = mb.GetComponentInChildren<SpriteRenderer>(false);
            if (nsr == null) continue;

            string role = GameArchiveUI25D.ClassifyNpcRole(tName, out bool isComp, out bool isMerch);
            string disp = GameArchiveUI25D.FirstNonEmpty(
                GameArchiveUI25D.GetStr(mb, "npcName", ""),
                GameArchiveUI25D.GetStr(mb, "npcDisplayName", ""),
                GameArchiveUI25D.GetStr(mb, "displayName", ""),
                GameArchiveUI25D.GetStr(mb, "promptLabel", "").Replace("[E]", "").Trim(),
                mb.gameObject.name.Replace("_NPC", "").Replace("_", " "));

            Sprite portrait = (mb is CompanionNPC25D comp) ? comp.GetPortraitSprite() : null;
            if (portrait == null) portrait = nsr.sprite;
            GameArchiveUI25D.CaptureAnimSets(mb, out Sprite[][] nwDirs, out Sprite[][] naDirs, out Sprite[] nIdleDirs, out bool nHasW, out bool nHasA, out bool nHasMulti);

            _entities.Add(new MapEntityEntry
            {
                transform = mb.transform,
                sr = nsr,
                isEnemy = false,
                isCompanion = isComp,
                isMerchant = isMerch,
                isBoss = mb is ArenaLeaderRebeccaNPC25D,
                name = disp,
                objectName = mb.gameObject.name,
                role = role,
                dialogue = GameArchiveUI25D.FirstDialogue(mb),
                hp = GameArchiveUI25D.GetInt(mb, "duelMaxHp", GameArchiveUI25D.GetInt(mb, "selfDuelHp", 0)) > 0
                    ? GameSaveSystem25D.ScaleEnemyHp(GameArchiveUI25D.GetInt(mb, "duelMaxHp", GameArchiveUI25D.GetInt(mb, "selfDuelHp", 0)))
                    : 0,
                atk = mb is ArenaLeaderRebeccaNPC25D
                    ? GameSaveSystem25D.ScaleEnemyAtk(GameArchiveUI25D.GetInt(mb, "selfDuelAttack", 0))
                    : GameArchiveUI25D.GetInt(mb, "attackDamage", 0),
                moveSpeed = GameArchiveUI25D.GetFloat(mb, "moveSpeed", GameArchiveUI25D.GetFloat(mb, "selfDuelSpeed", 0f)),
                interactRadius = GameArchiveUI25D.GetFloat(mb, "interactRadius", 0f),
                portrait = portrait ?? GameArchiveUI25D.FirstAnySprite(nwDirs),
                walkDirs = nwDirs,
                attackDirs = naDirs,
                idleDirs = nIdleDirs,
                hasWalkAnim = nHasW,
                hasAttackAnim = nHasA,
                hasMultiDirIdle = nHasMulti
            });
            liveNpcs++;
        }

        if (liveNpcs > 0 || liveEnemies > 0)
        {
            _npcCount = liveNpcs;
            _enemyCount = liveEnemies;
            _bossCount = liveBosses;
        }
    }

    private void RestoreRoots()
    {
        for (int i = _savedRoots.Count - 1; i >= 0; i--)
        {
            var s = _savedRoots[i];
            if (s.root != null && s.root.activeSelf != s.wasActive)
                s.root.SetActive(s.wasActive);
        }
        _savedRoots.Clear();
    }

    private static GameObject FindZoneRootGameObject(ZoneTransitionManager25D.ActiveZone zone, string rootName)
    {
        ZoneTransitionManager25D zm = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (zm != null)
        {
            GameObject r = zm.GetZoneRoot(zone);
            if (r != null) return r;
        }
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject go = roots[i];
            if (go == null) continue;
            if (go.name == rootName || (rootName == "HouseRoot" && go.name == "MainHouseRoot") || (rootName == "MainHouseRoot" && go.name == "HouseRoot"))
                return go;
        }
        return null;
    }

    private void ComputeCameraPlaneBounds(Transform root)
    {
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(false);
        bool hasAny = false;
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || !sr.enabled || sr.sprite == null || sr.color.a <= 0.02f) continue;

            Bounds b = sr.bounds;
            Vector3 c = b.center - _originWorld;
            Vector3 e = b.extents;
            float cx = Vector3.Dot(c, _camRight);
            float cy = Vector3.Dot(c, _camUp);
            float hx = Mathf.Abs(_camRight.x) * e.x + Mathf.Abs(_camRight.y) * e.y + Mathf.Abs(_camRight.z) * e.z;
            float hy = Mathf.Abs(_camUp.x) * e.x + Mathf.Abs(_camUp.y) * e.y + Mathf.Abs(_camUp.z) * e.z;

            if (cx - hx < minX) minX = cx - hx;
            if (cx + hx > maxX) maxX = cx + hx;
            if (cy - hy < minY) minY = cy - hy;
            if (cy + hy > maxY) maxY = cy + hy;
            hasAny = true;
        }

        if (!hasAny || maxX <= minX || maxY <= minY)
        {
            _minX = -12f; _maxX = 12f; _minY = -8f; _maxY = 8f;
        }
        else
        {
            _minX = minX; _maxX = maxX; _minY = minY; _maxY = maxY;
        }

        float w = Mathf.Max(4f, _maxX - _minX);
        float h = Mathf.Max(4f, _maxY - _minY);
        float aspect = Screen.height > 0 ? Mathf.Max(0.5f, (float)Screen.width / Screen.height) : (16f / 9f);
        _fitOrthoSize = Mathf.Max(h * 0.58f, (w * 0.5f) / aspect) * 1.08f;
        _minOrthoSize = 2.0f;
        _maxOrthoSize = Mathf.Max(_fitOrthoSize * 1.40f, 14f);
    }

    private void Update()
    {
        if (!_isOpen) return;

        float dt = Time.unscaledDeltaTime;
        float targetAnim = (_drawerOpen && _selectedEntity != null) ? 1f : 0f;
        _drawerAnim = Mathf.MoveTowards(_drawerAnim, targetAnim, dt * 6.0f);

        HandleTouchPinchZoom();

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        float panSpeed = _orthoSize * 1.65f;
        Vector2 move = Vector2.zero;
        if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) move.x -= 1f;
        if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) move.x += 1f;
        if (kb.upArrowKey.isPressed || kb.wKey.isPressed) move.y += 1f;
        if (kb.downArrowKey.isPressed || kb.sKey.isPressed) move.y -= 1f;
        if (move.sqrMagnitude > 0.001f)
        {
            _focusXY += move.normalized * (panSpeed * dt);
            ClampFocus();
        }

        if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) ZoomBy(0.78f);
        if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) ZoomBy(1.28f);
        if (kb.digit0Key.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) ResetFitView();
    }

    private void HandleTouchPinchZoom()
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null)
        {
            _pinchId0 = _pinchId1 = -1;
            _prevPinchDist = 0f;
            _isPinching = false;
            return;
        }

        int id0 = -1, id1 = -1;
        Vector2 p0 = Vector2.zero, p1 = Vector2.zero;
        var touches = ts.touches;
        float sw = Mathf.Max(1f, Screen.width);
        float sh = Mathf.Max(1f, Screen.height);
        float drawerCutX = (_drawerAnim > 0.05f && _selectedEntity != null) ? sw * 0.68f : sw;

        for (int i = 0; i < touches.Count; i++)
        {
            TouchControl t = touches[i];
            var phase = t.phase.ReadValue();
            if (phase != UnityEngine.InputSystem.TouchPhase.Began &&
                phase != UnityEngine.InputSystem.TouchPhase.Moved &&
                phase != UnityEngine.InputSystem.TouchPhase.Stationary)
                continue;

            Vector2 sp = t.position.ReadValue();
            if (sp.x > drawerCutX) continue;

            int tid = t.touchId.ReadValue();
            if (id0 < 0) { id0 = tid; p0 = sp; }
            else { id1 = tid; p1 = sp; break; }
        }

        if (id0 >= 0 && id1 >= 0)
        {
            _isPinching = true;
            _mouseDown = false;
            _dragging = false;
            float curDist = Vector2.Distance(p0, p1);
            if (id0 == _pinchId0 && id1 == _pinchId1 && _prevPinchDist > 4f && curDist > 4f)
            {
                float oldOrtho = _orthoSize;
                float newOrtho = Mathf.Clamp(oldOrtho * (_prevPinchDist / curDist), _minOrthoSize, _maxOrthoSize);
                if (Mathf.Abs(newOrtho - oldOrtho) > 0.001f)
                {
                    Vector2 mid = (p0 + p1) * 0.5f;
                    float aspect = sw / sh;
                    float nx = (mid.x / sw - 0.5f) * 2f;
                    float ny = (mid.y / sh - 0.5f) * 2f;
                    Vector2 anchorBefore = _focusXY + new Vector2(nx * oldOrtho * aspect, ny * oldOrtho);
                    _orthoSize = newOrtho;
                    _focusXY = anchorBefore - new Vector2(nx * newOrtho * aspect, ny * newOrtho);
                    ClampFocus();
                }
            }
            _pinchId0 = id0;
            _pinchId1 = id1;
            _prevPinchDist = curDist;
        }
        else
        {
            _pinchId0 = _pinchId1 = -1;
            _prevPinchDist = 0f;
            _isPinching = false;
        }
    }

    private void LateUpdate()
    {
        if (!_isOpen) return;
        ApplyCameraNow();
    }

    private void ApplyCameraNow()
    {
        if (_mainCam == null) return;
        if (_targetRoot != null && _targetRoot.GetComponent<Billboard25D>() != null)
            _targetRoot.rotation = _camRot;
        _mainCam.orthographic = true;
        _mainCam.orthographicSize = _orthoSize;
        _mainCam.clearFlags = CameraClearFlags.SolidColor;
        _mainCam.backgroundColor = _bgColor;
        _mainCam.transform.rotation = _camRot;
        Vector3 focusWorld = _originWorld + _camRight * _focusXY.x + _camUp * _focusXY.y;
        _mainCam.transform.position = focusWorld - _camFwd * 40f;
    }

    private void ZoomBy(float factor)
    {
        _orthoSize = Mathf.Clamp(_orthoSize * factor, _minOrthoSize, _maxOrthoSize);
        ClampFocus();
        ApplyCameraNow();
    }

    private void ResetFitView()
    {
        _orthoSize = _fitOrthoSize;
        _focusXY = new Vector2((_minX + _maxX) * 0.5f, (_minY + _maxY) * 0.5f);
        ApplyCameraNow();
    }

    private void ClampFocus()
    {
        float padX = Mathf.Max(4f, (_maxX - _minX) * 0.30f);
        float padY = Mathf.Max(4f, (_maxY - _minY) * 0.30f);
        _focusXY.x = Mathf.Clamp(_focusXY.x, _minX - padX, _maxX + padX);
        _focusXY.y = Mathf.Clamp(_focusXY.y, _minY - padY, _maxY + padY);
    }

    private Rect GetEntityScreenRect(MapEntityEntry e, float vw, float vh)
    {
        if (e == null || e.sr == null || _mainCam == null) return Rect.zero;
        Bounds b = e.sr.bounds;
        Vector3 c = b.center;
        Vector3 ex = b.extents;
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int ix = -1; ix <= 1; ix += 2)
            for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 wp = new Vector3(c.x + ex.x * ix, c.y + ex.y * iy, c.z + ex.z * iz);
                    Vector3 sp = _mainCam.WorldToScreenPoint(wp);
                    float vx = (sp.x / Mathf.Max(1f, Screen.width)) * vw;
                    float vy = ((Screen.height - sp.y) / Mathf.Max(1f, Screen.height)) * vh;
                    if (vx < minX) minX = vx;
                    if (vx > maxX) maxX = vx;
                    if (vy < minY) minY = vy;
                    if (vy > maxY) maxY = vy;
                }

        float w = Mathf.Max(22f, maxX - minX);
        float h = Mathf.Max(22f, maxY - minY);
        float cx = (minX + maxX) * 0.5f;
        float cy = (minY + maxY) * 0.5f;
        return new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);
    }

    private MapEntityEntry PickEntityAt(Vector2 mousePos, Rect viewRect, float vw, float vh)
    {
        if (!viewRect.Contains(mousePos)) return null;
        MapEntityEntry best = null;
        int bestOrder = int.MinValue;
        for (int i = 0; i < _entities.Count; i++)
        {
            MapEntityEntry e = _entities[i];
            if (e == null || e.sr == null || !e.sr.gameObject.activeInHierarchy) continue;
            Rect r = GetEntityScreenRect(e, vw, vh);
            Rect expanded = new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f);
            if (!expanded.Contains(mousePos)) continue;
            if (best == null || e.sr.sortingOrder >= bestOrder)
            {
                best = e;
                bestOrder = e.sr.sortingOrder;
            }
        }
        return best;
    }

    public void DrawFullScreenViewer(float vw, float vh, Action onClose)
    {
        if (!_isOpen) return;
        EnsureGUIStyles();

        float topH = 54f;
        float botH = 30f;
        Rect topBar = new Rect(0f, 0f, vw, topH);
        Rect viewRect = new Rect(0f, topH, vw, vh - topH - botH);
        Rect botBar = new Rect(0f, vh - botH, vw, botH);

        float drawerW = Mathf.Clamp(vw * 0.30f, 310f, 372f);
        float eased = Mathf.SmoothStep(0f, 1f, _drawerAnim);
        float drawerX = Mathf.Lerp(vw + 12f, vw - drawerW, eased);
        Rect drawerRect = new Rect(drawerX, topH, drawerW, viewRect.height);
        bool overDrawer = _drawerAnim > 0.05f && Event.current != null && drawerRect.Contains(Event.current.mousePosition);

        ApplyCameraNow();

        if (!overDrawer && Event.current != null)
        {
            _hoveredEntity = PickEntityAt(Event.current.mousePosition, viewRect, vw, vh);
        }
        else if (overDrawer)
        {
            _hoveredEntity = null;
        }

        // Draw subtle corner markers & hovered/selected highlight brackets over NPCs & Enemies
        DrawEntityOverlays(viewRect, vw, vh);

        // Handle zoom, pan & click-to-select (ignoring events inside the right drawer!)
        if (!overDrawer && !_isPinching)
        {
            HandleViewportInput(viewRect, vw, vh);
        }

        // Top toolbar
        GUI.DrawTexture(topBar, _texBar);
        GUI.DrawTexture(new Rect(0f, topH - 1.5f, vw, 1.5f), _texGoldDim);

        GUI.Label(new Rect(18f, 6f, vw - 520f, 24f), $"BẢN ĐỒ CHI TIẾT  —  {_mapTitle}", _titleSt);
        GUI.Label(new Rect(18f, 30f, vw - 520f, 18f),
            $"Kích thước: {_sizeTag}  •  NPC: {_npcCount}  •  Quái: {_enemyCount}{(_bossCount > 0 ? $" ({_bossCount} Boss)" : "")}  •  Nhấp vào nhân vật/quái để xem thông tin", _subSt);

        float rx = vw - 16f;
        if (GUI.Button(new Rect(rx - 94f, 12f, 94f, 30f), "Quay lại", _btnSt)) { onClose?.Invoke(); return; }
        rx -= 102f;
        if (GUI.Button(new Rect(rx - 86f, 12f, 86f, 30f), "Gần 1:1", _btnSt)) { _orthoSize = Mathf.Clamp(6.2f, _minOrthoSize, _maxOrthoSize); ClampFocus(); ApplyCameraNow(); }
        rx -= 92f;
        if (GUI.Button(new Rect(rx - 92f, 12f, 92f, 30f), "Vừa khung", _btnSt)) ResetFitView();
        rx -= 98f;
        if (GUI.Button(new Rect(rx - 34f, 12f, 34f, 30f), "+", _btnSt)) ZoomBy(0.76f);
        rx -= 38f;
        int zoomPct = Mathf.RoundToInt((_fitOrthoSize / Mathf.Max(0.1f, _orthoSize)) * 100f);
        GUI.DrawTexture(new Rect(rx - 58f, 14f, 56f, 26f), _texBorder);
        GUI.DrawTexture(new Rect(rx - 57f, 15f, 54f, 24f), _texBtn);
        GUI.Label(new Rect(rx - 58f, 12f, 56f, 30f), $"{zoomPct}%", _zoomSt);
        rx -= 62f;
        if (GUI.Button(new Rect(rx - 34f, 12f, 34f, 30f), "−", _btnSt)) ZoomBy(1.30f);

        // Slide-out right-side entity info drawer
        if (_drawerAnim > 0.005f && _selectedEntity != null)
        {
            DrawEntityDrawer(drawerRect, _selectedEntity);
        }

        // Bottom hint strip
        GUI.DrawTexture(botBar, _texBar);
        GUI.DrawTexture(new Rect(0f, botBar.y, vw, 1f), _texBorder);
        GUI.Label(botBar, "Nhấp vào NPC / Quái: Mở thông tin bên phải   •   Lăn chuột: Zoom   •   Kéo chuột / WASD: Di chuyển   •   F / 0: Vừa khung   •   Esc: Đóng", _hintSt);
    }

    private void DrawEntityOverlays(Rect viewRect, float vw, float vh)
    {
        Color prev = GUI.color;
        for (int i = 0; i < _entities.Count; i++)
        {
            MapEntityEntry e = _entities[i];
            if (e == null || e.sr == null || !e.sr.gameObject.activeInHierarchy) continue;
            Rect r = GetEntityScreenRect(e, vw, vh);
            if (!viewRect.Overlaps(r)) continue;

            bool isSel = _drawerOpen && _selectedEntity == e;
            bool isHov = _hoveredEntity == e;

            if (isSel || isHov)
            {
                Color col = e.isEnemy
                    ? (e.isBoss ? new Color(1f, 0.30f, 0.28f, 1f) : new Color(1f, 0.56f, 0.22f, 1f))
                    : (e.isCompanion ? new Color(0.36f, 0.90f, 1f, 1f) : new Color(0.38f, 0.94f, 0.58f, 1f));
                DrawCornerBrackets(r, col, isSel ? 2.6f : 2.0f, 9f);

                // Compact nameplate floating directly above hovered/selected sprite
                float nw = Mathf.Clamp(e.name.Length * 7.2f + 22f, 74f, 200f);
                Rect nr = new Rect(r.center.x - nw * 0.5f, Mathf.Max(viewRect.y + 4f, r.y - 22f), nw, 19f);
                GUI.color = new Color(0.04f, 0.06f, 0.11f, 0.88f);
                GUI.DrawTexture(nr, _texWhite);
                GUI.color = col;
                GUI.DrawTexture(new Rect(nr.x, nr.yMax - 2f, nr.width, 2f), _texWhite);
                GUI.color = prev;
                GUI.Label(nr, e.name, _badgeSt);
            }
            else
            {
                // Tiny subtle clickable marker dot at feet so user can spot interactive NPCs/enemies easily
                Color dot = e.isEnemy ? new Color(1f, 0.32f, 0.28f, 0.72f) : new Color(0.36f, 0.92f, 0.58f, 0.68f);
                GUI.color = dot;
                GUI.DrawTexture(new Rect(r.center.x - 3f, r.yMax - 2f, 6f, 6f), _texWhite);
                GUI.color = prev;
            }
        }
        GUI.color = prev;
    }

    private void DrawCornerBrackets(Rect r, Color col, float t, float len)
    {
        Color prev = GUI.color;
        GUI.color = col;
        float L = Mathf.Min(len, r.width * 0.35f, r.height * 0.35f);
        // TL
        GUI.DrawTexture(new Rect(r.x, r.y, L, t), _texWhite);
        GUI.DrawTexture(new Rect(r.x, r.y, t, L), _texWhite);
        // TR
        GUI.DrawTexture(new Rect(r.xMax - L, r.y, L, t), _texWhite);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, L), _texWhite);
        // BL
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, L, t), _texWhite);
        GUI.DrawTexture(new Rect(r.x, r.yMax - L, t, L), _texWhite);
        // BR
        GUI.DrawTexture(new Rect(r.xMax - L, r.yMax - t, L, t), _texWhite);
        GUI.DrawTexture(new Rect(r.xMax - t, r.yMax - L, t, L), _texWhite);
        GUI.color = prev;
    }

    private void DrawEntityDrawer(Rect dr, MapEntityEntry e)
    {
        Texture2D accent = e.isEnemy ? (e.isBoss ? _texRed : _texGold) : (e.isCompanion ? _texCyan : _texGreen);
        DrawFrame(dr, _texDrawer, accent, 2f);

        float pad = 14f;
        // Drawer Header
        GUI.Label(new Rect(dr.x + pad, dr.y + 12f, dr.width - pad * 2f - 66f, 28f), e.name, _drwTitleSt);
        if (GUI.Button(new Rect(dr.xMax - 68f, dr.y + 12f, 54f, 26f), "✕ Đóng", _btnSt))
        {
            _drawerOpen = false;
            return;
        }
        Color pillCol = e.isEnemy
            ? (e.isBoss ? new Color(0.76f, 0.16f, 0.16f) : new Color(0.68f, 0.34f, 0.14f))
            : (e.isCompanion ? new Color(0.18f, 0.56f, 0.72f) : (e.isMerchant ? new Color(0.62f, 0.44f, 0.14f) : new Color(0.24f, 0.52f, 0.34f)));
        DrawPill(new Rect(dr.x + pad, dr.y + 42f, 128f, 18f), e.role.ToUpperInvariant(), pillCol);
        GUI.Label(new Rect(dr.x + pad + 134f, dr.y + 42f, dr.width - pad * 2f - 134f, 18f), _mapTitle, _drwMutedSt);
        GUI.DrawTexture(new Rect(dr.x + pad, dr.y + 66f, dr.width - pad * 2f, 1.5f), _texGoldDim);

        // Scrollable Drawer Body
        Rect scrollView = new Rect(dr.x + pad, dr.y + 74f, dr.width - pad * 2f, dr.height - 86f);
        float cw = scrollView.width - 14f;
        _drawerScroll = TouchScrollView25D.BeginScrollView(scrollView, _drawerScroll, new Rect(0f, 0f, cw, Mathf.Max(scrollView.height, _lastDrawerContentH)));
        float y = 0f;

        // Animated Sprite Showcase (Static, Move/Walk, Attack when available)
        y = DrawDrawerAnimPreview(cw, y, e);

        // Local coordinates & ID
        Vector3 lp = e.transform != null ? e.transform.localPosition : Vector3.zero;
        GUI.Label(new Rect(0f, y, cw, 18f), $"ID: {e.objectName}  •  Local: ({lp.x:F2}, {lp.y:F2})", _drwMutedSt);
        y += 24f;

        // Stats Grid
        var tiles = new List<(string, string)>();
        if (e.isEnemy)
        {
            tiles.Add(("MÁU (HP)", e.hp.ToString("N0")));
            tiles.Add(("TẤN CÔNG", e.atk.ToString("N0")));
            tiles.Add(("EXP THƯỞNG", e.exp > 0 ? $"+{e.exp:N0}" : "—"));
            tiles.Add(("VÀNG (G)", e.gold > 0 ? $"+{e.gold:N0} G" : "—"));
            tiles.Add(("TỐC CHẠY", e.moveSpeed > 0f ? e.moveSpeed.ToString("F2") : "—"));
            tiles.Add(("TẦM PHÁT HIỆN", e.aggroRadius > 0f ? $"{e.aggroRadius:F1}m" : "—"));
            tiles.Add(("TẦM ĐÁNH", e.attackRadius > 0f ? $"{e.attackRadius:F2}m" : "—"));
            tiles.Add(("HỒI CHIÊU", e.attackCooldown > 0f ? $"{e.attackCooldown:F2}s" : "—"));
        }
        else
        {
            if (e.hp > 0) tiles.Add(("HP ĐẤU", e.hp.ToString("N0")));
            if (e.atk > 0) tiles.Add(("ATK", e.atk.ToString("N0")));
            if (e.moveSpeed > 0.01f) tiles.Add(("TỐC CHẠY", e.moveSpeed.ToString("F2")));
            if (e.interactRadius > 0.01f) tiles.Add(("TẦM TƯƠNG TÁC", $"{e.interactRadius:F2}m"));
        }
        if (tiles.Count > 0)
        {
            y = DrawStatGrid2Col(cw, y, tiles.ToArray());
        }

        if (e.isEnemy)
        {
            string resp = e.respawnMax > e.respawnMin + 0.1f ? $"{e.respawnMin:F0}s – {e.respawnMax:F0}s" : (e.respawnMin > 0f ? $"{e.respawnMin:F0}s" : "Theo lượt đấu");
            GUI.Label(new Rect(0f, y, cw, 18f), $"Hồi sinh: {resp}  •  Đòn đánh: {e.attackVerb}", _drwMutedSt);
            y += 24f;
        }
        else if (FriendshipSystem25D.Instance != null)
        {
            var fr = FriendshipSystem25D.Instance.FindFriend(e.objectName) ?? FriendshipSystem25D.Instance.FindFriend(e.name);
            if (fr != null)
            {
                GUI.Label(new Rect(0f, y, cw, 20f), $"ĐỘ THÂN THIỆN: {fr.affection} ♥ {(fr.invitedToGarden ? "(Ở Vườn Cây)" : "")}", _drwSecSt);
                y += 24f;
            }
        }

        if (!string.IsNullOrEmpty(e.dialogue))
        {
            GUI.Label(new Rect(0f, y, cw, 20f), "THOẠI MẪU", _drwSecSt); y += 22f;
            string q = $"“{e.dialogue}”";
            float dh = _drwLblSt.CalcHeight(new GUIContent(q), cw);
            GUI.Label(new Rect(0f, y, cw, dh + 6f), q, _drwLblSt);
            y += dh + 12f;
        }

        _lastDrawerContentH = Mathf.Max(scrollView.height, y + 18f);
        GUI.EndScrollView();
    }

    private float DrawDrawerAnimPreview(float cw, float y, MapEntityEntry e)
    {
        bool showWalk = e.hasWalkAnim || e.hasMultiDirIdle;
        bool showAtk = e.hasAttackAnim;

        // Direction & Play/Pause controls
        if (showWalk || showAtk)
        {
            if (GUI.Button(new Rect(0f, y, 60f, 22f), _previewPlay ? "⏸ Dừng" : "▶ Phát", _previewPlay ? _btnActiveSt : _btnSt))
                _previewPlay = !_previewPlay;
            float dx = 66f;
            float dw = (cw - dx - 12f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                if (GUI.Button(new Rect(dx + i * (dw + 4f), y, dw, 22f), DirLabels[i], _previewDir == i ? _btnActiveSt : _btnSt))
                    _previewDir = i;
            }
            y += 28f;
        }

        int cnt = 1 + (showWalk ? 1 : 0) + (showAtk ? 1 : 0);
        float gap = 6f;
        float cardW = (cw - gap * (cnt - 1)) / cnt;
        float cardH = cnt >= 3 ? 112f : 126f;
        float t = Time.realtimeSinceStartup;
        float x = 0f;

        Sprite staticSp = GameArchiveUI25D.GetIdleFrame(e.idleDirs, _previewDir) ?? e.portrait;
        DrawMiniAnimCard(new Rect(x, y, cardW, cardH), "ẢNH TĨNH", staticSp, _texGoldDim, e.hasMultiDirIdle ? DirLabels[_previewDir] : "Mặc định");
        x += cardW + gap;

        if (showWalk)
        {
            Sprite[] wf = GameArchiveUI25D.GetDirFrames(e.walkDirs, _previewDir);
            if (wf != null && wf.Length > 0)
            {
                int idx = _previewPlay ? (Mathf.FloorToInt(t * 7f) % wf.Length) : 0;
                DrawMiniAnimCard(new Rect(x, y, cardW, cardH), "DI CHUYỂN", wf[idx], _texCyan, $"{idx + 1}/{wf.Length}");
            }
            else
            {
                int dIdx = _previewPlay ? (Mathf.FloorToInt(t * 1.4f) % 4) : _previewDir;
                Sprite isP = GameArchiveUI25D.GetIdleFrame(e.idleDirs, dIdx) ?? e.portrait;
                DrawMiniAnimCard(new Rect(x, y, cardW, cardH), "4 HƯỚNG", isP, _texCyan, DirLabels[dIdx]);
            }
            x += cardW + gap;
        }

        if (showAtk)
        {
            Sprite[] af = GameArchiveUI25D.GetDirFrames(e.attackDirs, _previewDir);
            if (af != null && af.Length > 0)
            {
                int idx = _previewPlay ? (Mathf.FloorToInt(t * 8f) % af.Length) : 0;
                DrawMiniAnimCard(new Rect(x, y, cardW, cardH), "TẤN CÔNG", af[idx], _texRed, $"{idx + 1}/{af.Length}");
            }
        }

        return y + cardH + 12f;
    }

    private void DrawMiniAnimCard(Rect r, string title, Sprite sp, Texture2D border, string sub)
    {
        DrawFrame(r, _texStatBg, border, 1.2f);
        GUI.Label(new Rect(r.x + 2f, r.y + 3f, r.width - 4f, 15f), title, _statLblSt);
        Rect spBox = new Rect(r.x + 5f, r.y + 20f, r.width - 10f, r.height - 38f);
        if (sp != null && sp.texture != null)
        {
            Rect tr = sp.textureRect;
            float tw = sp.texture.width;
            float th = sp.texture.height;
            if (tw > 0f && th > 0f)
            {
                Rect uv = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
                float aspect = tr.width / Mathf.Max(1f, tr.height);
                float dw = spBox.width;
                float dh = dw / aspect;
                if (dh > spBox.height) { dh = spBox.height; dw = dh * aspect; }
                GUI.DrawTextureWithTexCoords(new Rect(spBox.x + (spBox.width - dw) * 0.5f, spBox.y + (spBox.height - dh) * 0.5f, dw, dh), sp.texture, uv, true);
            }
        }
        else GUI.Label(spBox, "—", _statValSt);
        GUI.Label(new Rect(r.x + 2f, r.yMax - 17f, r.width - 4f, 14f), sub, _statLblSt);
    }

    private float DrawStatGrid2Col(float width, float y, (string lbl, string val)[] tiles)
    {
        const int cols = 2;
        float gap = 6f;
        float tw = (width - gap) / cols;
        float th = 44f;
        for (int i = 0; i < tiles.Length; i++)
        {
            int r = i / cols;
            int c = i % cols;
            Rect tr = new Rect(c * (tw + gap), y + r * (th + gap), tw, th);
            DrawFrame(tr, _texCard, _texBorder, 1f);
            GUI.Label(new Rect(tr.x + 4f, tr.y + 4f, tr.width - 8f, 14f), tiles[i].lbl, _statLblSt);
            GUI.Label(new Rect(tr.x + 4f, tr.y + 18f, tr.width - 8f, 22f), tiles[i].val, _statValSt);
        }
        int rows = Mathf.CeilToInt(tiles.Length / (float)cols);
        return y + rows * (th + gap) + 8f;
    }

    private void DrawPill(Rect r, string text, Color bgCol)
    {
        Color prev = GUI.color;
        GUI.color = bgCol;
        GUI.DrawTexture(r, _texWhite);
        GUI.color = prev;
        GUI.Label(r, text, _badgeSt);
    }

    private static void DrawFrame(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, border);
        GUI.DrawTexture(new Rect(r.x + t, r.y + t, r.width - t * 2f, r.height - t * 2f), bg);
    }

    private void HandleViewportInput(Rect viewRect, float vw, float vh)
    {
        Event ev = Event.current;
        if (ev == null) return;

        bool inside = viewRect.Contains(ev.mousePosition);
        if (ev.type == EventType.ScrollWheel && inside)
        {
            float oldOrtho = _orthoSize;
            float factor = ev.delta.y > 0f ? 1.18f : 0.85f;
            float newOrtho = Mathf.Clamp(oldOrtho * factor, _minOrthoSize, _maxOrthoSize);
            if (Mathf.Abs(newOrtho - oldOrtho) > 0.001f)
            {
                float aspect = vw / Mathf.Max(1f, vh);
                float nx = (ev.mousePosition.x / Mathf.Max(1f, vw) - 0.5f) * 2f;
                float ny = (0.5f - ev.mousePosition.y / Mathf.Max(1f, vh)) * 2f;
                Vector2 cursorWorldBefore = _focusXY + new Vector2(nx * oldOrtho * aspect, ny * oldOrtho);
                _orthoSize = newOrtho;
                _focusXY = cursorWorldBefore - new Vector2(nx * newOrtho * aspect, ny * newOrtho);
                ClampFocus();
            }
            ev.Use();
        }
        else if (ev.type == EventType.MouseDown && inside && (ev.button == 0 || ev.button == 1 || ev.button == 2))
        {
            _mouseDown = true;
            _dragging = false;
            _mouseDownPos = ev.mousePosition;
            _lastMousePos = ev.mousePosition;
            _dragDist = 0f;
            ev.Use();
        }
        else if (ev.type == EventType.MouseDrag && _mouseDown)
        {
            Vector2 delta = ev.mousePosition - _lastMousePos;
            _lastMousePos = ev.mousePosition;
            _dragDist += delta.magnitude;
            if (_dragDist > 5f) _dragging = true;
            if (_dragging)
            {
                float worldPerPixel = (2f * _orthoSize) / Mathf.Max(1f, vh);
                _focusXY.x -= delta.x * worldPerPixel;
                _focusXY.y += delta.y * worldPerPixel;
                ClampFocus();
            }
            ev.Use();
        }
        else if (ev.type == EventType.MouseUp && _mouseDown)
        {
            bool wasClick = !_dragging && _dragDist <= 6f && ev.button == 0;
            _mouseDown = false;
            _dragging = false;
            if (wasClick)
            {
                MapEntityEntry hit = PickEntityAt(_mouseDownPos, viewRect, vw, vh);
                if (hit != null)
                {
                    _selectedEntity = hit;
                    _drawerOpen = true;
                    _drawerScroll = Vector2.zero;
                }
                else
                {
                    _drawerOpen = false;
                }
            }
            ev.Use();
        }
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
