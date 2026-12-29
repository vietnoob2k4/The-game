using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Global NPC Friendship system + Friends List Menu ([F]) + Garden Guest spawner.
/// Auto-bootstraps after scene load and automatically hooks NPCDrawer25D so EVERY
/// NPC in the game can be friended, viewed in the Friends List, and invited to stroll
/// freely around the Garden Sanctuary ("Vườn Cây").
/// </summary>
[DisallowMultipleComponent]
public class FriendshipSystem25D : MonoBehaviour
{
    public const int MaxGardenGuests = 12;

    [Serializable]
    public class FriendRecord
    {
        public string npcId;
        public string displayName;
        public string originMapLabel;
        public int affection = 10;
        public bool invitedToGarden;
    }

    [Serializable]
    public class FriendshipSaveData
    {
        public List<FriendRecord> friends = new List<FriendRecord>();
    }

    public static FriendshipSystem25D Instance { get; private set; }
    public static event Action<string, string> OnAnyFriendAdded;
    public static event Action<string, int> OnAnyAffectionChanged;

    private readonly List<FriendRecord> _friends = new List<FriendRecord>();
    private readonly Dictionary<string, Sprite> _portraitCache = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, GameObject> _activeGardenGuests = new Dictionary<string, GameObject>();

    private bool _menuOpen;
    private Vector2 _scroll;
    private ZoneTransitionManager25D _zoneManager;
    private GameHUD25D _hud;
    private PlayerInventoryStatus25D _inventory;
    private PlayerMover25D _playerMover;

    // UI textures
    private Texture2D _dimBg;
    private Texture2D _panelBg;
    private Texture2D _headerBg;
    private Texture2D _cardBg;
    private Texture2D _cardGuestBg;
    private Texture2D _borderGold;
    private Texture2D _borderSlate;
    private Texture2D _heartTrack;
    private Texture2D _heartFill;
    private Texture2D _btnBg;
    private Texture2D _btnHoverBg;
    private Texture2D _btnGreenBg;
    private Texture2D _btnGreenHoverBg;
    private Texture2D _btnRedBg;
    private Texture2D _btnRedHoverBg;
    private Texture2D _pillBg;
    private Texture2D _pillHoverBg;

    private GUIStyle _titleStyle;
    private GUIStyle _subStyle;
    private GUIStyle _nameStyle;
    private GUIStyle _metaStyle;
    private GUIStyle _badgeStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnGreenStyle;
    private GUIStyle _btnRedStyle;
    private GUIStyle _pillStyle;

    public IReadOnlyList<FriendRecord> Friends => _friends;
    public bool IsMenuOpen => _menuOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("FriendshipSystem25D");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<FriendshipSystem25D>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        CreateTextures();
        ResolveRefs();
        if (_zoneManager != null) _zoneManager.OnZoneEntered += HandleZoneEntered;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_zoneManager != null) _zoneManager.OnZoneEntered -= HandleZoneEntered;
        if (_menuOpen && _hud != null) _hud.SetExternalPanelOpen(false);
        DestroyTex(_dimBg); DestroyTex(_panelBg); DestroyTex(_headerBg);
        DestroyTex(_cardBg); DestroyTex(_cardGuestBg); DestroyTex(_borderGold);
        DestroyTex(_borderSlate); DestroyTex(_heartTrack); DestroyTex(_heartFill);
        DestroyTex(_btnBg); DestroyTex(_btnHoverBg); DestroyTex(_btnGreenBg);
        DestroyTex(_btnGreenHoverBg); DestroyTex(_btnRedBg); DestroyTex(_btnRedHoverBg);
        DestroyTex(_pillBg); DestroyTex(_pillHoverBg);
    }

    private void ResolveRefs()
    {
        if (_zoneManager == null) _zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_playerMover == null) _playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        if (zone == ZoneTransitionManager25D.ActiveZone.FantasiaGarden)
        {
            SyncGardenGuests();
        }
        else
        {
            ClearGardenGuests();
        }
    }

    private void Update()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.fKey.wasPressedThisFrame)
        {
            ResolveRefs();
            if (_menuOpen)
            {
                SetMenuOpen(false);
            }
            else if (_hud == null || !_hud.IsAnyPanelOpen)
            {
                SetMenuOpen(true);
            }
        }
        else if (_menuOpen && kb.escapeKey.wasPressedThisFrame)
        {
            SetMenuOpen(false);
        }
    }

    public void SetMenuOpen(bool open)
    {
        ResolveRefs();
        if (_menuOpen == open) return;
        _menuOpen = open;
        if (_hud != null) _hud.SetExternalPanelOpen(open);
    }

    public FriendRecord FindFriend(string npcId)
    {
        if (string.IsNullOrEmpty(npcId)) return null;
        for (int i = 0; i < _friends.Count; i++)
        {
            if (_friends[i].npcId == npcId) return _friends[i];
        }
        return null;
    }

    public bool IsFriend(string npcId) => FindFriend(npcId) != null;

    public int CountInvited()
    {
        int cnt = 0;
        for (int i = 0; i < _friends.Count; i++)
            if (_friends[i].invitedToGarden) cnt++;
        return cnt;
    }

    public bool AddFriend(string npcId, string displayName, string originMapLabel, Sprite portrait = null)
    {
        if (string.IsNullOrEmpty(npcId)) return false;
        FriendRecord existing = FindFriend(npcId);
        if (existing != null)
        {
            if (portrait != null) _portraitCache[npcId] = portrait;
            return false;
        }
        _friends.Add(new FriendRecord
        {
            npcId = npcId,
            displayName = string.IsNullOrEmpty(displayName) ? npcId : displayName,
            originMapLabel = string.IsNullOrEmpty(originMapLabel) ? "Fantasia" : originMapLabel,
            affection = 10,
            invitedToGarden = false
        });
        if (portrait != null) _portraitCache[npcId] = portrait;
        OnAnyFriendAdded?.Invoke(npcId, displayName);
        ResolveRefs();
        if (_hud != null) _hud.ShowToast($"Đã kết bạn với {displayName}! Nhấn [F] mở danh sách bạn bè.");
        return true;
    }

    public void RemoveFriend(string npcId)
    {
        for (int i = _friends.Count - 1; i >= 0; i--)
        {
            if (_friends[i].npcId == npcId)
            {
                string nm = _friends[i].displayName;
                _friends.RemoveAt(i);
                DespawnGuest(npcId);
                if (_hud != null) _hud.ShowToast($"Đã hủy kết bạn với {nm}.");
                break;
            }
        }
    }

    public void AddAffection(string npcId, int amount)
    {
        FriendRecord f = FindFriend(npcId);
        if (f == null) return;
        f.affection = Mathf.Clamp(f.affection + amount, 0, 100);
        OnAnyAffectionChanged?.Invoke(npcId, f.affection);
    }

    public void SetInvitedToGarden(string npcId, bool invited)
    {
        FriendRecord f = FindFriend(npcId);
        if (f == null) return;

        if (invited && !f.invitedToGarden && CountInvited() >= MaxGardenGuests)
        {
            if (_hud != null) _hud.ShowToast($"Vườn Cây chỉ đón tối đa {MaxGardenGuests} bạn cùng lúc!");
            return;
        }

        f.invitedToGarden = invited;
        if (invited) AddAffection(npcId, 5);
        ResolveRefs();
        if (_zoneManager != null && _zoneManager.CurrentZone == ZoneTransitionManager25D.ActiveZone.FantasiaGarden)
        {
            SyncGardenGuests();
        }
        if (_hud != null)
        {
            _hud.ShowToast(invited
                ? $"Đã mời {f.displayName} đến Vườn Cây!"
                : $"{f.displayName} đã quay về {f.originMapLabel}.");
        }
    }

    /// <summary>
    /// Automatically invoked by NPCDrawer25D.Open so every NPC supports friending & Garden invites.
    /// </summary>
    public static void AugmentDrawerActions(UnityEngine.Object owner, string npcName, Sprite portrait, List<NPCDrawer25D.DrawerAction> actions)
    {
        if (Instance == null || owner == null || actions == null) return;
        // Skip garden visitor instances (they already have custom gift/send-home options!)
        if (owner is GardenVisitorNPC25D) return;
        if (!(owner is Component comp)) return;

        string npcId = comp.gameObject.name;
        if (string.IsNullOrEmpty(npcId) || string.IsNullOrEmpty(npcName)) return;

        // Avoid duplicate buttons if already added
        for (int i = 0; i < actions.Count; i++)
        {
            if (actions[i].label != null && (actions[i].label.Contains("Kết bạn") || actions[i].label.Contains("Vườn Cây")))
                return;
        }

        if (portrait != null) Instance._portraitCache[npcId] = portrait;
        string mapLabel = Instance._zoneManager != null ? Instance._zoneManager.CurrentZoneLabel : "Fantasia";
        int insertAt = Mathf.Max(0, actions.Count - 1); // right before "Đóng"

        FriendRecord rec = Instance.FindFriend(npcId);
        if (rec == null)
        {
            actions.Insert(insertAt, new NPCDrawer25D.DrawerAction("Kết bạn ♥", () =>
            {
                Instance.AddFriend(npcId, npcName, mapLabel, portrait);
                NPCDrawer25D d = NPCDrawer25D.Instance;
                if (d != null)
                {
                    d.SetMessage($"Rất vui được làm bạn với bạn! Bạn có thể nhấn [F] và mời mình ghé thăm Vườn Cây bất cứ lúc nào nhé.");
                    var next = new List<NPCDrawer25D.DrawerAction>(actions);
                    for (int k = 0; k < next.Count; k++)
                    {
                        if (next[k].label == "Kết bạn ♥")
                        {
                            next[k] = new NPCDrawer25D.DrawerAction("Mời về Vườn Cây", () =>
                            {
                                Instance.SetInvitedToGarden(npcId, true);
                                d.SetMessage("Tuyệt quá! Mình sẽ ghé dạo quanh Vườn Cây của bạn ngay nhé ♥");
                            });
                            break;
                        }
                    }
                    d.ReplaceActions(next);
                }
            }));
        }
        else
        {
            string label = rec.invitedToGarden ? "Đưa khỏi Vườn Cây" : "Mời về Vườn Cây";
            bool wantInvite = !rec.invitedToGarden;
            actions.Insert(insertAt, new NPCDrawer25D.DrawerAction(label, () =>
            {
                Instance.SetInvitedToGarden(npcId, wantInvite);
                NPCDrawer25D d = NPCDrawer25D.Instance;
                if (d != null)
                {
                    d.SetMessage(wantInvite
                        ? "Mình nhận lời rồi nhé! Hẹn gặp bạn ở Vườn Cây ♥"
                        : "Mình về lại chỗ cũ nghỉ đây, cần thì gọi mình nhé!");
                    d.Close(owner);
                }
            }));
        }
    }

    public void SyncGardenGuests()
    {
        ResolveRefs();
        FantasiaGardenMap25D gMap = FindAnyObjectByType<FantasiaGardenMap25D>(FindObjectsInactive.Include);
        if (gMap == null) return;

        Transform container = gMap.transform.Find("GardenVisitors");
        if (container == null)
        {
            GameObject cGo = new GameObject("GardenVisitors");
            cGo.transform.SetParent(gMap.transform, false);
            container = cGo.transform;
        }

        HashSet<string> wanted = new HashSet<string>();
        int spawnIndex = 0;
        for (int i = 0; i < _friends.Count; i++)
        {
            FriendRecord f = _friends[i];
            if (!f.invitedToGarden) continue;
            wanted.Add(f.npcId);
            if (_activeGardenGuests.ContainsKey(f.npcId) && _activeGardenGuests[f.npcId] != null) continue;

            ExtractNpcSprites(f.npcId, out Sprite iSE, out Sprite iSW, out Sprite iNE, out Sprite iNW,
                              out Sprite[] wSE, out Sprite[] wSW, out Sprite[] wNE, out Sprite[] wNW);
            if (iSE == null && iSW == null && _portraitCache.TryGetValue(f.npcId, out Sprite cached))
                iSE = cached;
            if (iSE == null && iSW == null) continue;

            GameObject go = new GameObject($"GardenVisitor_{f.npcId}");
            go.transform.SetParent(container, false);
            Vector2 pos = gMap.GetGuestSpawnLocal(spawnIndex++);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            GardenVisitorNPC25D vis = go.AddComponent<GardenVisitorNPC25D>();
            vis.Initialize(
                f.npcId, f.displayName, gMap,
                _playerMover != null ? _playerMover.transform : null,
                _inventory, _hud,
                iSE, iSW, iNE, iNW, wSE, wSW, wNE, wNW, 0.68f);
            _activeGardenGuests[f.npcId] = go;
        }

        var toRemove = new List<string>();
        foreach (var kv in _activeGardenGuests)
        {
            if (!wanted.Contains(kv.Key) || kv.Value == null)
                toRemove.Add(kv.Key);
        }
        for (int i = 0; i < toRemove.Count; i++)
            DespawnGuest(toRemove[i]);
    }

    private void DespawnGuest(string npcId)
    {
        if (_activeGardenGuests.TryGetValue(npcId, out GameObject go))
        {
            if (go != null) Destroy(go);
            _activeGardenGuests.Remove(npcId);
        }
    }

    private void ClearGardenGuests()
    {
        foreach (var kv in _activeGardenGuests)
        {
            if (kv.Value != null) Destroy(kv.Value);
        }
        _activeGardenGuests.Clear();
    }

    private void ExtractNpcSprites(string npcId,
        out Sprite iSE, out Sprite iSW, out Sprite iNE, out Sprite iNW,
        out Sprite[] wSE, out Sprite[] wSW, out Sprite[] wNE, out Sprite[] wNW)
    {
        iSE = iSW = iNE = iNW = null;
        wSE = wSW = wNE = wNW = null;

        GameObject found = FindObjectByNameEvenInactive(npcId);
        if (found == null) return;

        SpriteRenderer sr = found.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null) iSE = sr.sprite;

        BindingFlags bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        MonoBehaviour[] comps = found.GetComponents<MonoBehaviour>();
        for (int i = 0; i < comps.Length; i++)
        {
            MonoBehaviour c = comps[i];
            if (c == null) continue;
            Type t = c.GetType();
            if (iSE == null) iSE = GetFieldVal<Sprite>(t, c, "idleSE", bf);
            if (iSW == null) iSW = GetFieldVal<Sprite>(t, c, "idleSW", bf);
            if (iNE == null) iNE = GetFieldVal<Sprite>(t, c, "idleNE", bf);
            if (iNW == null) iNW = GetFieldVal<Sprite>(t, c, "idleNW", bf);
            if (wSE == null) wSE = GetFieldVal<Sprite[]>(t, c, "walkSE", bf);
            if (wSW == null) wSW = GetFieldVal<Sprite[]>(t, c, "walkSW", bf);
            if (wNE == null) wNE = GetFieldVal<Sprite[]>(t, c, "walkNE", bf);
            if (wNW == null) wNW = GetFieldVal<Sprite[]>(t, c, "walkNW", bf);
        }
        if (iSE == null && wSE != null && wSE.Length > 0) iSE = wSE[0];
        if (iSW == null && wSW != null && wSW.Length > 0) iSW = wSW[0];
        if (iNE == null && wNE != null && wNE.Length > 0) iNE = wNE[0];
        if (iNW == null && wNW != null && wNW.Length > 0) iNW = wNW[0];
    }

    private static T GetFieldVal<T>(Type t, object obj, string fieldName, BindingFlags bf) where T : class
    {
        FieldInfo f = t.GetField(fieldName, bf);
        if (f != null && typeof(T).IsAssignableFrom(f.FieldType))
            return f.GetValue(obj) as T;
        return null;
    }

    private static GameObject FindObjectByNameEvenInactive(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            Transform tr = all[i];
            if (tr != null && tr.name == name && tr.gameObject.scene.IsValid())
                return tr.gameObject;
        }
        return null;
    }

    public FriendshipSaveData ExportSaveData()
    {
        var data = new FriendshipSaveData();
        for (int i = 0; i < _friends.Count; i++)
        {
            FriendRecord f = _friends[i];
            data.friends.Add(new FriendRecord
            {
                npcId = f.npcId,
                displayName = f.displayName,
                originMapLabel = f.originMapLabel,
                affection = f.affection,
                invitedToGarden = f.invitedToGarden
            });
        }
        return data;
    }

    public void ImportSaveData(FriendshipSaveData data)
    {
        _friends.Clear();
        ClearGardenGuests();
        if (data != null && data.friends != null)
        {
            for (int i = 0; i < data.friends.Count; i++)
            {
                FriendRecord f = data.friends[i];
                if (f == null || string.IsNullOrEmpty(f.npcId)) continue;
                _friends.Add(f);
            }
        }
        ResolveRefs();
        if (_zoneManager != null && _zoneManager.CurrentZone == ZoneTransitionManager25D.ActiveZone.FantasiaGarden)
            SyncGardenGuests();
    }

    public void ResetForNewGame()
    {
        _friends.Clear();
        ClearGardenGuests();
        SetMenuOpen(false);
    }

    private void CreateTextures()
    {
        _dimBg = MakeTex(new Color(0.02f, 0.03f, 0.05f, 0.68f));
        _panelBg = MakeTex(new Color(0.08f, 0.10f, 0.15f, 0.98f));
        _headerBg = MakeTex(new Color(0.12f, 0.16f, 0.24f, 1f));
        _cardBg = MakeTex(new Color(0.13f, 0.16f, 0.22f, 0.98f));
        _cardGuestBg = MakeTex(new Color(0.11f, 0.20f, 0.16f, 0.98f));
        _borderGold = MakeTex(new Color(0.92f, 0.74f, 0.34f, 1f));
        _borderSlate = MakeTex(new Color(0.28f, 0.34f, 0.44f, 1f));
        _heartTrack = MakeTex(new Color(0.06f, 0.07f, 0.10f, 1f));
        _heartFill = MakeTex(new Color(0.92f, 0.36f, 0.48f, 1f));
        _btnBg = MakeTex(new Color(0.22f, 0.28f, 0.38f, 1f));
        _btnHoverBg = MakeTex(new Color(0.30f, 0.38f, 0.50f, 1f));
        _btnGreenBg = MakeTex(new Color(0.18f, 0.48f, 0.32f, 1f));
        _btnGreenHoverBg = MakeTex(new Color(0.24f, 0.60f, 0.40f, 1f));
        _btnRedBg = MakeTex(new Color(0.46f, 0.18f, 0.20f, 1f));
        _btnRedHoverBg = MakeTex(new Color(0.60f, 0.24f, 0.26f, 1f));
        _pillBg = MakeTex(new Color(0.10f, 0.12f, 0.18f, 0.88f));
        _pillHoverBg = MakeTex(new Color(0.18f, 0.22f, 0.32f, 0.96f));
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.44f) } };
        _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.76f, 0.82f, 0.92f) } };
        _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        _metaStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.72f, 0.78f, 0.88f) } };
        _badgeStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.46f, 0.92f, 0.66f) } };
        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _btnBg }, hover = { textColor = Color.white, background = _btnHoverBg } };
        _btnGreenStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _btnGreenBg }, hover = { textColor = Color.white, background = _btnGreenHoverBg } };
        _btnRedStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _btnRedBg }, hover = { textColor = Color.white, background = _btnRedHoverBg } };
        _pillStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.98f, 0.86f, 0.50f), background = _pillBg }, hover = { textColor = Color.white, background = _pillHoverBg } };
    }

    private void OnGUI()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;
        if (_hud != null && _hud.IsHiddenForTitle) return;

        InitStyles();
        GUI.depth = -200;
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);

        // Compact persistent HUD shortcut pill [F] Bạn bè (bottom-right on desktop, below status on mobile)
        if (!_menuOpen && (_hud == null || !_hud.IsAnyPanelOpen))
        {
            Rect pillRect = MobileControls25D.IsVisible
                ? new Rect(14f, 160f, 132f, 30f)
                : new Rect(vw - 146f, vh - 42f, 132f, 30f);
            string lbl = _friends.Count > 0 ? $"♥ Bạn bè ({_friends.Count}) [F]" : "♥ Bạn bè [F]";
            DrawFrame(pillRect, _pillBg, _borderGold, 1f);
            if (GUI.Button(pillRect, lbl, _pillStyle))
                SetMenuOpen(true);
        }

        if (!_menuOpen)
        {
            GUI.matrix = prev;
            return;
        }

        GUI.DrawTexture(new Rect(0, 0, vw, vh), _dimBg);

        float pw = Mathf.Min(700f, vw - 40f);
        float ph = Mathf.Min(540f, vh - 60f);
        Rect panel = new Rect((vw - pw) * 0.5f, (vh - ph) * 0.5f, pw, ph);
        if (Event.current.type == EventType.MouseDown && !panel.Contains(Event.current.mousePosition))
            Event.current.Use();

        DrawFrame(panel, _panelBg, _borderGold, 2f);
        GUI.DrawTexture(new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, 64f), _headerBg);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 10f, panel.width - 120f, 26f), "DANH SÁCH BẠN BÈ", _titleStyle);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 36f, panel.width - 120f, 20f),
            $"Bạn đã kết: {_friends.Count}  •  Đang mời ở Vườn Cây: {CountInvited()}/{MaxGardenGuests}  •  Nhấn [F] / [ESC] đóng",
            _subStyle);

        if (GUI.Button(new Rect(panel.xMax - 88f, panel.y + 16f, 70f, 30f), "Đóng", _btnStyle))
            SetMenuOpen(false);

        Rect listOuter = new Rect(panel.x + 16f, panel.y + 78f, panel.width - 32f, panel.height - 142f);
        if (_friends.Count == 0)
        {
            GUIStyle emptyStyle = new GUIStyle(_subStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Label(listOuter,
                "Bạn chưa kết bạn với NPC nào.\nHãy lại gần bất kỳ cư dân/đồng hành nào, nhấn [E] mở hội thoại rồi chọn \"Kết bạn ♥\" nhé!",
                emptyStyle);
        }
        else
        {
            const float rowH = 82f;
            const float gap = 8f;
            Rect view = new Rect(0, 0, listOuter.width - 18f, _friends.Count * (rowH + gap));
            _scroll = GUI.BeginScrollView(listOuter, _scroll, view);
            for (int i = 0; i < _friends.Count; i++)
            {
                FriendRecord f = _friends[i];
                Rect card = new Rect(0, i * (rowH + gap), view.width, rowH);
                DrawFrame(card, f.invitedToGarden ? _cardGuestBg : _cardBg, f.invitedToGarden ? _borderGold : _borderSlate, 1f);

                // Portrait box
                Rect pBox = new Rect(card.x + 10f, card.y + 9f, 64f, 64f);
                DrawFrame(pBox, _heartTrack, _borderSlate, 1f);
                if (!_portraitCache.TryGetValue(f.npcId, out Sprite sp) || sp == null)
                {
                    ExtractNpcSprites(f.npcId, out Sprite ise, out Sprite isw, out _, out _, out _, out _, out _, out _);
                    sp = ise ?? isw;
                    if (sp != null) _portraitCache[f.npcId] = sp;
                }
                if (sp != null && sp.texture != null)
                {
                    Rect tr = sp.textureRect;
                    Rect uv = new Rect(tr.x / sp.texture.width, tr.y / sp.texture.height, tr.width / sp.texture.width, tr.height / sp.texture.height);
                    GUI.DrawTextureWithTexCoords(new Rect(pBox.x + 4, pBox.y + 4, pBox.width - 8, pBox.height - 8), sp.texture, uv);
                }

                float tx = pBox.xMax + 14f;
                GUI.Label(new Rect(tx, card.y + 8f, 260f, 22f), f.displayName, _nameStyle);
                GUI.Label(new Rect(tx, card.y + 30f, 280f, 18f), $"Nơi gặp: {f.originMapLabel}", _metaStyle);
                GUI.Label(new Rect(tx, card.y + 50f, 92f, 18f), $"♥ {f.affection}/100", _metaStyle);
                Rect bar = new Rect(tx + 76f, card.y + 55f, 120f, 8f);
                GUI.DrawTexture(bar, _heartTrack);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(f.affection / 100f), bar.height), _heartFill);

                if (f.invitedToGarden)
                    GUI.Label(new Rect(tx + 206f, card.y + 50f, 120f, 18f), "• Đang ở Vườn", _badgeStyle);

                float bx = card.xMax - 228f;
                if (GUI.Button(new Rect(bx, card.y + 24f, 134f, 34f),
                    f.invitedToGarden ? "Đưa về chỗ cũ" : "Mời về Vườn Cây",
                    f.invitedToGarden ? _btnStyle : _btnGreenStyle))
                {
                    SetInvitedToGarden(f.npcId, !f.invitedToGarden);
                }
                if (GUI.Button(new Rect(bx + 142f, card.y + 24f, 76f, 34f), "Hủy bạn", _btnRedStyle))
                {
                    RemoveFriend(f.npcId);
                    break;
                }
            }
            GUI.EndScrollView();
        }

        // Footer bar: quick teleport to Vườn Cây
        Rect footer = new Rect(panel.x + 16f, panel.yMax - 54f, panel.width - 32f, 40f);
        GUI.Label(new Rect(footer.x, footer.y + 10f, footer.width - 210f, 22f),
            "Vườn Cây chỉ có thể vào qua Trụ dịch chuyển (TP) hoặc nút bên phải.", _metaStyle);
        if (GUI.Button(new Rect(footer.xMax - 196f, footer.y + 4f, 196f, 32f), "Dịch chuyển tới Vườn Cây", _btnGreenStyle))
        {
            ResolveRefs();
            FantasiaGardenMap25D gMap = FindAnyObjectByType<FantasiaGardenMap25D>(FindObjectsInactive.Include);
            if (_zoneManager != null && gMap != null)
            {
                SetMenuOpen(false);
                _zoneManager.TeleportTo(ZoneTransitionManager25D.ActiveZone.FantasiaGarden, gMap.SpawnLocalPosition, PlayerSpriteAnimator25D.FacingDirection.SE, "Vườn Cây");
            }
        }

        GUI.matrix = prev;
    }

    private static void DrawFrame(Rect r, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(r, bg);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), border);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), border);
        GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), border);
        GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), border);
    }

    private static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
