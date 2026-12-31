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
    private readonly Dictionary<string, CompanionNPC25D> _companionById = new Dictionary<string, CompanionNPC25D>();
    private readonly List<CompanionNPC25D> _allCompanions = new List<CompanionNPC25D>();

    private bool _menuOpen;
    private int _activeTab; // 0 = Bạn bè, 1 = Tổ đội nhanh
    private Vector2 _scroll;
    private Vector2 _partyScroll;
    private ZoneTransitionManager25D _zoneManager;
    private GameHUD25D _hud;
    private PlayerInventoryStatus25D _inventory;
    private PlayerMover25D _playerMover;

    // Last rendered HUD shortcut rects (virtual GUI coordinates) for click-through protection
    private Rect _lastFriendPillRect;
    private Rect _lastPartyPillRect;
    private float _lastGuiScale = 1f;
    private bool _shortcutsVisible;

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
    private Texture2D _btnGoldBg;
    private Texture2D _btnGoldHoverBg;
    private Texture2D _tabActiveBg;
    private Texture2D _slotEmptyBg;
    private Texture2D _slotActiveBg;
    private Texture2D _slotWaitBg;
    private Texture2D _pillBg;
    private Texture2D _pillHoverBg;

    private GUIStyle _titleStyle;
    private GUIStyle _subStyle;
    private GUIStyle _nameStyle;
    private GUIStyle _metaStyle;
    private GUIStyle _badgeStyle;
    private GUIStyle _badgeAmberStyle;
    private GUIStyle _badgeRoseStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnGreenStyle;
    private GUIStyle _btnRedStyle;
    private GUIStyle _btnGoldStyle;
    private GUIStyle _tabStyle;
    private GUIStyle _tabActiveStyle;
    private GUIStyle _pillStyle;

    public IReadOnlyList<FriendRecord> Friends => _friends;
    public bool IsMenuOpen => _menuOpen;

    public static bool IsScreenPointOverShortcuts(Vector2 screenPos)
    {
        if (Instance == null || !Instance._shortcutsVisible || Instance._menuOpen || Instance._lastGuiScale <= 0.001f)
            return false;
        Vector2 guiPos = new Vector2(screenPos.x / Instance._lastGuiScale, (Screen.height - screenPos.y) / Instance._lastGuiScale);
        return Instance._lastFriendPillRect.Contains(guiPos) || Instance._lastPartyPillRect.Contains(guiPos);
    }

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
        DestroyTex(_btnGoldBg); DestroyTex(_btnGoldHoverBg);
        DestroyTex(_tabActiveBg); DestroyTex(_slotEmptyBg); DestroyTex(_slotActiveBg); DestroyTex(_slotWaitBg);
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
            if (_menuOpen && _activeTab == 0)
            {
                SetMenuOpen(false);
            }
            else if (_menuOpen)
            {
                _activeTab = 0;
                RefreshCompanionCache();
            }
            else if (_hud == null || !_hud.IsAnyPanelOpen)
            {
                OpenTab(0);
            }
        }
        else if (kb.pKey.wasPressedThisFrame)
        {
            ResolveRefs();
            if (_menuOpen && _activeTab == 1)
            {
                SetMenuOpen(false);
            }
            else if (_menuOpen)
            {
                _activeTab = 1;
                RefreshCompanionCache();
            }
            else if (_hud == null || !_hud.IsAnyPanelOpen)
            {
                OpenTab(1);
            }
        }
        else if (_menuOpen && kb.escapeKey.wasPressedThisFrame)
        {
            SetMenuOpen(false);
        }
    }

    public void OpenTab(int tab)
    {
        _activeTab = Mathf.Clamp(tab, 0, 1);
        RefreshCompanionCache();
        SetMenuOpen(true);
    }

    public void SetMenuOpen(bool open)
    {
        ResolveRefs();
        if (open) RefreshCompanionCache();
        if (_menuOpen == open) return;
        _menuOpen = open;
        if (_hud != null) _hud.SetExternalPanelOpen(open);
    }

    private void RefreshCompanionCache()
    {
        _companionById.Clear();
        _allCompanions.Clear();
        CompanionNPC25D[] all = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
        for (int i = 0; i < all.Length; i++)
        {
            CompanionNPC25D c = all[i];
            if (c == null) continue;
            _allCompanions.Add(c);
            string id = c.GameObjectName;
            if (!string.IsNullOrEmpty(id) && !_companionById.ContainsKey(id))
                _companionById[id] = c;
            Sprite port = c.GetPortraitSprite();
            if (port != null && !_portraitCache.ContainsKey(id))
                _portraitCache[id] = port;
        }
    }

    private CompanionNPC25D FindCompanion(string npcId)
    {
        if (string.IsNullOrEmpty(npcId)) return null;
        if (_companionById.Count == 0) RefreshCompanionCache();
        if (_companionById.TryGetValue(npcId, out CompanionNPC25D c) && c != null)
            return c;
        return null;
    }

    private int CountRecruitedCompanions()
    {
        int cnt = 0;
        for (int i = 0; i < _allCompanions.Count; i++)
            if (_allCompanions[i] != null && _allCompanions[i].IsRecruited) cnt++;
        return cnt;
    }

    private void GetCurrentSpawnContext(out bool canRelocateHere, out Transform zoneRoot, out Vector2 playerLocal)
    {
        ResolveRefs();
        zoneRoot = _playerMover != null ? _playerMover.transform.parent : null;
        playerLocal = _playerMover != null
            ? new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y)
            : Vector2.zero;
        canRelocateHere = _zoneManager != null && _zoneManager.IsInFantasiaCombatZone && zoneRoot != null;
    }

    private void TryQuickInviteCompanion(CompanionNPC25D comp)
    {
        if (comp == null) return;
        GetCurrentSpawnContext(out bool canRelocate, out Transform zoneRoot, out Vector2 pPos);
        int slotIdx = CountRecruitedCompanions();
        Vector2 spawnPos = pPos + CompanionNPC25D.GetFormationOffset(slotIdx);

        if (!comp.TryJoinParty(zoneRoot, spawnPos, canRelocate, out string failReason))
        {
            if (_hud != null) _hud.ShowToast(failReason);
            return;
        }

        int newCount = CountRecruitedCompanions();
        if (_hud != null)
        {
            string note = canRelocate
                ? $"đã xuất hiện bên cạnh bạn!"
                : "sẽ xuất hiện khi bạn vào Fantasia.";
            _hud.ShowToast($"{comp.NpcName} đã vào tổ đội ({newCount}/{CompanionNPC25D.MaxRecruitedCompanions}) — {note}");
        }
    }

    private void AutoFillQuickParty()
    {
        RefreshCompanionCache();
        int current = CountRecruitedCompanions();
        if (current >= CompanionNPC25D.MaxRecruitedCompanions)
        {
            if (_hud != null) _hud.ShowToast($"Tổ đội đã đầy ({CompanionNPC25D.MaxRecruitedCompanions}/{CompanionNPC25D.MaxRecruitedCompanions})!");
            return;
        }

        // Gather eligible friended companions not yet in party, sorted by affection DESC then ATK DESC
        var candidates = new List<(CompanionNPC25D comp, int affection)>();
        for (int i = 0; i < _friends.Count; i++)
        {
            FriendRecord f = _friends[i];
            if (f == null) continue;
            CompanionNPC25D comp = FindCompanion(f.npcId);
            if (comp == null || comp.IsRecruited || comp.RequiresDuelBeforeRecruit) continue;
            candidates.Add((comp, f.affection));
        }

        candidates.Sort((a, b) =>
        {
            int cmp = b.affection.CompareTo(a.affection);
            if (cmp != 0) return cmp;
            return b.comp.AttackDamage.CompareTo(a.comp.AttackDamage);
        });

        if (candidates.Count == 0)
        {
            if (_hud != null) _hud.ShowToast("Không còn đồng hành đã kết bạn nào sẵn sàng vào đội!");
            return;
        }

        GetCurrentSpawnContext(out bool canRelocate, out Transform zoneRoot, out Vector2 pPos);
        int added = 0;
        var names = new List<string>();
        for (int i = 0; i < candidates.Count && current < CompanionNPC25D.MaxRecruitedCompanions; i++)
        {
            CompanionNPC25D comp = candidates[i].comp;
            Vector2 spawnPos = pPos + CompanionNPC25D.GetFormationOffset(current);
            if (comp.TryJoinParty(zoneRoot, spawnPos, canRelocate, out _))
            {
                current++;
                added++;
                names.Add(comp.NpcName);
            }
        }

        if (_hud != null && added > 0)
        {
            string locNote = canRelocate ? " (đã triệu hồi cạnh bạn)" : " (sẽ đi cùng khi vào Fantasia)";
            _hud.ShowToast($"Đã lập tổ đội nhanh +{added}: {string.Join(", ", names)} ({current}/{CompanionNPC25D.MaxRecruitedCompanions}){locNote}");
        }
    }

    private void SummonPartyHere()
    {
        RefreshCompanionCache();
        GetCurrentSpawnContext(out bool canRelocate, out Transform zoneRoot, out Vector2 pPos);
        if (!canRelocate)
        {
            if (_hud != null) _hud.ShowToast("Chỉ triệu hồi trực tiếp khi ở khu vực Fantasia — đội sẽ tự theo bạn khi vào cổng!");
            return;
        }

        int slot = 0;
        for (int i = 0; i < _allCompanions.Count; i++)
        {
            CompanionNPC25D c = _allCompanions[i];
            if (c == null || !c.IsRecruited) continue;
            c.SetWaitingState(false);
            c.RelocateToZone(zoneRoot, pPos + CompanionNPC25D.GetFormationOffset(slot));
            slot++;
        }

        if (_hud != null)
        {
            _hud.ShowToast(slot > 0
                ? $"Đã gọi toàn bộ tổ đội ({slot}/{CompanionNPC25D.MaxRecruitedCompanions}) tới cạnh bạn!"
                : "Tổ đội đang trống — hãy thêm đồng hành trước.");
        }
    }

    private void DisbandParty()
    {
        RefreshCompanionCache();
        int removed = 0;
        for (int i = 0; i < _allCompanions.Count; i++)
        {
            CompanionNPC25D c = _allCompanions[i];
            if (c == null || !c.IsRecruited) continue;
            c.DismissToDefaultPosition();
            removed++;
        }
        if (_hud != null)
        {
            _hud.ShowToast(removed > 0
                ? $"Đã giải tán tổ đội ({removed} đồng hành đã quay về vị trí cũ)."
                : "Tổ đội hiện đang trống.");
        }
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
        if (amount > 0) GameAudioManager25D.PlayFriendHeart();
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

        // Parent visitors directly under FantasiaGardenRoot so GardenVisitorNPC25D shares
        // the exact same parent & localPosition coordinate space as playerTransform!
        Transform container = gMap.transform;
        Transform legacyContainer = gMap.transform.Find("GardenVisitors");
        if (legacyContainer != null)
        {
            while (legacyContainer.childCount > 0)
                legacyContainer.GetChild(0).SetParent(container, true);
            Destroy(legacyContainer.gameObject);
        }

        HashSet<string> wanted = new HashSet<string>();
        int spawnIndex = 0;
        for (int i = 0; i < _friends.Count; i++)
        {
            FriendRecord f = _friends[i];
            if (!f.invitedToGarden) continue;
            wanted.Add(f.npcId);
            if (_activeGardenGuests.TryGetValue(f.npcId, out GameObject existingGuest) && existingGuest != null)
            {
                if (existingGuest.transform.parent != container)
                    existingGuest.transform.SetParent(container, false);
                continue;
            }

            ExtractNpcSprites(f.npcId, out Sprite iSE, out Sprite iSW, out Sprite iNE, out Sprite iNW,
                              out Sprite[] wSE, out Sprite[] wSW, out Sprite[] wNE, out Sprite[] wNW);
            if (iSE == null && iSW == null && _portraitCache.TryGetValue(f.npcId, out Sprite cached))
                iSE = cached;
            if (iSE == null && iSW == null) continue;

            Sprite refSprite = iSE != null ? iSE : (iSW != null ? iSW : (iNE != null ? iNE : iNW));
            float guestScale = ComputeGuestScale(refSprite);

            GameObject go = new GameObject($"GardenVisitor_{f.npcId}");
            go.transform.SetParent(container, false);
            Vector2 pos = gMap.GetGuestSpawnLocal(spawnIndex++);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            GardenVisitorNPC25D vis = go.AddComponent<GardenVisitorNPC25D>();
            vis.Initialize(
                f.npcId, f.displayName, gMap,
                _playerMover != null ? _playerMover.transform : null,
                _inventory, _hud,
                iSE, iSW, iNE, iNW, wSE, wSW, wNE, wNW, guestScale);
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

    private float ComputeGuestScale(Sprite guestSprite)
    {
        // Match the player's Fantasia scale (0.38f) and compensate if a guest uses a different sheet PPU/height.
        const float defaultFantasiaScale = 0.38f;
        float targetScale = defaultFantasiaScale;
        if (_playerMover != null && _zoneManager != null &&
            _zoneManager.CurrentZone == ZoneTransitionManager25D.ActiveZone.FantasiaGarden)
        {
            float pScale = Mathf.Abs(_playerMover.transform.localScale.y);
            if (pScale > 0.05f) targetScale = pScale;
        }
        if (_playerMover != null && guestSprite != null)
        {
            SpriteRenderer pSr = _playerMover.GetComponentInChildren<SpriteRenderer>(true);
            if (pSr != null && pSr.sprite != null)
            {
                float pChildScale = pSr.transform != _playerMover.transform ? Mathf.Abs(pSr.transform.localScale.y) : 1f;
                float pUnitH = pSr.sprite.bounds.size.y * pChildScale;
                float gUnitH = guestSprite.bounds.size.y;
                if (pUnitH > 0.01f && gUnitH > 0.01f)
                {
                    targetScale = (pUnitH * targetScale / gUnitH) * 0.98f;
                }
            }
        }
        return Mathf.Clamp(targetScale, 0.20f, 0.46f);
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
                if (f.npcId == "OfficeThao_NPC") f.displayName = "Ruri";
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
        _btnGoldBg = MakeTex(new Color(0.62f, 0.44f, 0.12f, 1f));
        _btnGoldHoverBg = MakeTex(new Color(0.76f, 0.54f, 0.16f, 1f));
        _tabActiveBg = MakeTex(new Color(0.22f, 0.34f, 0.50f, 1f));
        _slotEmptyBg = MakeTex(new Color(0.10f, 0.12f, 0.17f, 0.90f));
        _slotActiveBg = MakeTex(new Color(0.11f, 0.22f, 0.18f, 0.98f));
        _slotWaitBg = MakeTex(new Color(0.22f, 0.19f, 0.11f, 0.98f));
        _pillBg = MakeTex(new Color(0.10f, 0.12f, 0.18f, 0.88f));
        _pillHoverBg = MakeTex(new Color(0.18f, 0.22f, 0.32f, 0.96f));
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.84f, 0.44f) } };
        _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.76f, 0.82f, 0.92f) } };
        _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
        _metaStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.72f, 0.78f, 0.88f) } };
        _badgeStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.46f, 0.92f, 0.66f) } };
        _badgeAmberStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.80f, 0.36f) } };
        _badgeRoseStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.98f, 0.48f, 0.56f) } };
        _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = Color.white, background = _btnBg }, hover = { textColor = Color.white, background = _btnHoverBg } };
        _btnGreenStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _btnGreenBg }, hover = { textColor = Color.white, background = _btnGreenHoverBg } };
        _btnRedStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _btnRedBg }, hover = { textColor = Color.white, background = _btnRedHoverBg } };
        _btnGoldStyle = new GUIStyle(_btnStyle) { normal = { textColor = Color.white, background = _btnGoldBg }, hover = { textColor = Color.white, background = _btnGoldHoverBg } };
        _tabStyle = new GUIStyle(_btnStyle) { fontSize = 12, normal = { textColor = new Color(0.78f, 0.84f, 0.92f), background = _cardBg }, hover = { textColor = Color.white, background = _btnHoverBg } };
        _tabActiveStyle = new GUIStyle(_btnStyle) { fontSize = 12, normal = { textColor = new Color(0.98f, 0.86f, 0.48f), background = _tabActiveBg }, hover = { textColor = new Color(1f, 0.92f, 0.62f), background = _tabActiveBg } };
        _pillStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.98f, 0.86f, 0.50f), background = _pillBg }, hover = { textColor = Color.white, background = _pillHoverBg } };
    }

    private void OnGUI()
    {
        if (GameTitleMenu25D.IsOverlayOpen) { _shortcutsVisible = false; return; }
        if (_hud != null && _hud.IsHiddenForTitle) { _shortcutsVisible = false; return; }

        InitStyles();
        GUI.depth = -200;
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        // Compact persistent HUD shortcuts: [F] Bạn bè + [P] Tổ đội nhanh
        if (!_menuOpen && (_hud == null || !_hud.IsAnyPanelOpen))
        {
            _shortcutsVisible = true;
            if (_allCompanions.Count == 0) RefreshCompanionCache();
            int teamCount = CountRecruitedCompanions();

            if (MobileControls25D.IsVisible)
            {
                float topY = GameHUD25D.LastTopLeftCardRect.width > 0f
                    ? GameHUD25D.LastTopLeftCardRect.yMax + 8f
                    : safe.y + 158f;
                float pillW = Mathf.Min(128f, (safe.width * 0.44f - 6f) * 0.5f);
                pillW = Mathf.Max(92f, pillW);
                _lastFriendPillRect = new Rect(safe.x + 14f, topY, pillW, 30f);
                _lastPartyPillRect = new Rect(_lastFriendPillRect.xMax + 6f, topY, pillW, 30f);
            }
            else
            {
                float pillW = safe.width < 900f ? 112f : 132f;
                float pillY = safe.width < 900f ? (safe.yMax - 84f) : (safe.yMax - 42f);
                _lastFriendPillRect = new Rect(safe.xMax - pillW - 14f, pillY, pillW, 30f);
                _lastPartyPillRect = new Rect(_lastFriendPillRect.x - pillW - 6f, pillY, pillW, 30f);
            }

            string friendLbl = _friends.Count > 0 ? $"♥ Bạn bè ({_friends.Count}) [F]" : "♥ Bạn bè [F]";
            string partyLbl = $"Tổ đội ({teamCount}/{CompanionNPC25D.MaxRecruitedCompanions}) [P]";

            DrawFrame(_lastFriendPillRect, _pillBg, _borderGold, 1f);
            if (GUI.Button(_lastFriendPillRect, friendLbl, _pillStyle))
                OpenTab(0);

            DrawFrame(_lastPartyPillRect, _pillBg, _borderGold, 1f);
            if (GUI.Button(_lastPartyPillRect, partyLbl, _pillStyle))
                OpenTab(1);
        }
        else
        {
            _shortcutsVisible = false;
        }

        if (!_menuOpen)
        {
            GUI.matrix = prev;
            return;
        }

        GUI.DrawTexture(new Rect(0, 0, vw, vh), _dimBg);

        Rect panel = ResponsiveGUI25D.FitModal(safe, 780f, 600f, safe.width < 680f ? 8f : 14f);
        if (Event.current.type == EventType.MouseDown && !panel.Contains(Event.current.mousePosition))
            Event.current.Use();

        int curTeam = CountRecruitedCompanions();
        DrawFrame(panel, _panelBg, _borderGold, 2f);
        GUI.DrawTexture(new Rect(panel.x + 2f, panel.y + 2f, panel.width - 4f, 66f), _headerBg);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 10f, panel.width - 120f, 26f),
            _activeTab == 0 ? "DANH SÁCH BẠN BÈ" : "TỔ ĐỘI NHANH (ĐỒNG HÀNH)", _titleStyle);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 36f, panel.width - 120f, 20f),
            $"Bạn: {_friends.Count}  •  Tổ đội: {curTeam}/{CompanionNPC25D.MaxRecruitedCompanions}  •  Vườn Cây: {CountInvited()}/{MaxGardenGuests}  •  [F] Bạn bè  •  [P] Tổ đội  •  [ESC] Đóng",
            _subStyle);

        if (GUI.Button(new Rect(panel.xMax - 88f, panel.y + 16f, 70f, 32f), "Đóng", _btnStyle))
            SetMenuOpen(false);

        // Tab switcher bar
        float tabY = panel.y + 74f;
        float tabW = (panel.width - 40f) * 0.5f;
        if (GUI.Button(new Rect(panel.x + 16f, tabY, tabW, 32f),
            $"♥ Bạn bè ({_friends.Count}) [F]", _activeTab == 0 ? _tabActiveStyle : _tabStyle))
        {
            _activeTab = 0;
        }
        if (GUI.Button(new Rect(panel.x + 24f + tabW, tabY, tabW, 32f),
            $"Tổ đội nhanh ({curTeam}/{CompanionNPC25D.MaxRecruitedCompanions}) [P]", _activeTab == 1 ? _tabActiveStyle : _tabStyle))
        {
            _activeTab = 1;
            RefreshCompanionCache();
        }

        Rect contentRect = new Rect(panel.x + 16f, tabY + 42f, panel.width - 32f, panel.height - 178f);
        if (_activeTab == 0)
            DrawFriendsListTab(contentRect);
        else
            DrawQuickPartyTab(contentRect);

        // Footer bar: quick teleport to Vườn Cây (stacks cleanly on narrow screens)
        bool narrowFooter = panel.width < 520f;
        float footerH = narrowFooter ? 68f : 40f;
        Rect footer = new Rect(panel.x + 16f, panel.yMax - footerH - 12f, panel.width - 32f, footerH);
        string footerHint = _activeTab == 0
            ? "Vườn Cây chỉ có thể vào qua Trụ dịch chuyển (TP) hoặc nút bên dưới."
            : ((_zoneManager != null && _zoneManager.IsInFantasiaCombatZone)
                ? "Đang ở khu chiến đấu Fantasia — đồng hành sẽ xuất hiện ngay cạnh bạn!"
                : "Đang ở ngoài khu chiến đấu — tổ đội sẽ tự theo bạn khi vào Fantasia.");
        Rect tpBtn;
        if (narrowFooter)
        {
            GUI.Label(new Rect(footer.x, footer.y + 2f, footer.width, 28f), footerHint, _metaStyle);
            tpBtn = new Rect(footer.x, footer.yMax - 32f, footer.width, 32f);
        }
        else
        {
            GUI.Label(new Rect(footer.x, footer.y + 10f, footer.width - 210f, 22f), footerHint, _metaStyle);
            tpBtn = new Rect(footer.xMax - 196f, footer.y + 4f, 196f, 32f);
        }
        bool gardenLocked = ZoneTransitionManager25D.IsZoneLocked(ZoneTransitionManager25D.ActiveZone.FantasiaGarden, out _, out string gardenLockToast);
        if (GUI.Button(tpBtn, gardenLocked ? "🔒 Vườn Cây (Gặp Perona)" : "Dịch chuyển tới Vườn Cây", gardenLocked ? _btnStyle : _btnGreenStyle))
        {
            if (gardenLocked)
            {
                if (_hud != null) _hud.ShowToast(gardenLockToast, 3.2f);
            }
            else
            {
                ResolveRefs();
                FantasiaGardenMap25D gMap = FindAnyObjectByType<FantasiaGardenMap25D>(FindObjectsInactive.Include);
                if (_zoneManager != null && gMap != null)
                {
                    SetMenuOpen(false);
                    _zoneManager.TeleportTo(ZoneTransitionManager25D.ActiveZone.FantasiaGarden, gMap.SpawnLocalPosition, PlayerSpriteAnimator25D.FacingDirection.SE, "Vườn Cây");
                }
            }
        }

        GUI.matrix = prev;
    }

    private void DrawFriendsListTab(Rect listOuter)
    {
        if (_friends.Count == 0)
        {
            GUIStyle emptyStyle = new GUIStyle(_subStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Label(listOuter,
                "Bạn chưa kết bạn với NPC nào.\nHãy lại gần bất kỳ cư dân/đồng hành nào, nhấn [E] mở hội thoại rồi chọn \"Kết bạn ♥\" nhé!",
                emptyStyle);
            return;
        }

        bool stackedCard = listOuter.width < 600f;
        float rowH = stackedCard ? 122f : 84f;
        const float gap = 8f;
        Rect view = new Rect(0, 0, listOuter.width - 18f, _friends.Count * (rowH + gap));
        _scroll = TouchScrollView25D.BeginScrollView(listOuter, _scroll, view);
        for (int i = 0; i < _friends.Count; i++)
        {
            FriendRecord f = _friends[i];
            CompanionNPC25D comp = FindCompanion(f.npcId);
            Rect card = new Rect(0, i * (rowH + gap), view.width, rowH);
            DrawFrame(card, f.invitedToGarden ? _cardGuestBg : _cardBg, f.invitedToGarden ? _borderGold : _borderSlate, 1f);

            // Portrait box
            Rect pBox = new Rect(card.x + 10f, card.y + 10f, 64f, 64f);
            DrawPortrait(pBox, f.npcId, comp);

            float tx = pBox.xMax + 14f;
            float rightReserve = stackedCard ? 10f : (comp != null ? 332f : 234f);
            GUI.Label(new Rect(tx, card.y + 8f, Mathf.Max(100f, card.width - tx - rightReserve), 22f), f.displayName, _nameStyle);
            string mapMeta = comp != null
                ? $"Nơi gặp: {f.originMapLabel}  •  Đồng hành (ATK {comp.AttackDamage})"
                : $"Nơi gặp: {f.originMapLabel}";
            GUI.Label(new Rect(tx, card.y + 30f, Mathf.Max(100f, card.width - tx - rightReserve), 18f), mapMeta, _metaStyle);
            GUI.Label(new Rect(tx, card.y + 52f, 80f, 18f), $"♥ {f.affection}/100", _metaStyle);
            float barW = Mathf.Clamp(card.width - tx - rightReserve - 84f, 60f, 110f);
            Rect bar = new Rect(tx + 72f, card.y + 57f, barW, 8f);
            GUI.DrawTexture(bar, _heartTrack);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(f.affection / 100f), bar.height), _heartFill);

            if (f.invitedToGarden && barW >= 70f)
                GUI.Label(new Rect(bar.xMax + 8f, card.y + 52f, 96f, 18f), "• Vườn Cây", _badgeStyle);

            float by = stackedCard ? (card.y + 82f) : (card.y + 25f);
            float bx = stackedCard ? (card.x + 10f) : (card.xMax - 224f);
            if (stackedCard)
            {
                float availBW = card.width - 20f;
                int btnCnt = comp != null ? 3 : 2;
                float bw = (availBW - 6f * (btnCnt - 1)) / btnCnt;
                float cx = bx;
                if (comp != null)
                {
                    if (comp.IsRecruited)
                    {
                        if (GUI.Button(new Rect(cx, by, bw, 30f), "Rời đội", _btnGoldStyle))
                        {
                            comp.DismissToDefaultPosition();
                            if (_hud != null) _hud.ShowToast($"{comp.NpcName} đã rời tổ đội.");
                        }
                    }
                    else if (comp.RequiresDuelBeforeRecruit)
                    {
                        if (GUI.Button(new Rect(cx, by, bw, 30f), "Cần đấu", _btnStyle))
                        {
                            if (_hud != null) _hud.ShowToast($"Phải thách đấu thắng {comp.NpcName} trước khi lập tổ đội!");
                        }
                    }
                    else
                    {
                        if (GUI.Button(new Rect(cx, by, bw, 30f), "+ Vào đội", _btnGoldStyle))
                            TryQuickInviteCompanion(comp);
                    }
                    cx += bw + 6f;
                }
                if (GUI.Button(new Rect(cx, by, bw, 30f),
                    f.invitedToGarden ? "Về chỗ cũ" : "Mời Vườn",
                    f.invitedToGarden ? _btnStyle : _btnGreenStyle))
                {
                    SetInvitedToGarden(f.npcId, !f.invitedToGarden);
                }
                cx += bw + 6f;
                if (GUI.Button(new Rect(cx, by, bw, 30f), "Hủy bạn", _btnRedStyle))
                {
                    RemoveFriend(f.npcId);
                    break;
                }
                continue;
            }
            if (comp != null)
            {
                float qx = bx - 98f;
                if (comp.IsRecruited)
                {
                    if (GUI.Button(new Rect(qx, by, 92f, 34f), "Rời đội", _btnGoldStyle))
                    {
                        comp.DismissToDefaultPosition();
                        if (_hud != null) _hud.ShowToast($"{comp.NpcName} đã rời tổ đội.");
                    }
                }
                else if (comp.RequiresDuelBeforeRecruit)
                {
                    if (GUI.Button(new Rect(qx, by, 92f, 34f), "Cần đấu", _btnStyle))
                    {
                        if (_hud != null) _hud.ShowToast($"Phải thách đấu thắng {comp.NpcName} trước khi lập tổ đội!");
                    }
                }
                else
                {
                    if (GUI.Button(new Rect(qx, by, 92f, 34f), "+ Vào đội", _btnGoldStyle))
                        TryQuickInviteCompanion(comp);
                }
            }

            if (GUI.Button(new Rect(bx, by, 134f, 34f),
                f.invitedToGarden ? "Đưa về chỗ cũ" : "Mời về Vườn Cây",
                f.invitedToGarden ? _btnStyle : _btnGreenStyle))
            {
                SetInvitedToGarden(f.npcId, !f.invitedToGarden);
            }
            if (GUI.Button(new Rect(bx + 140f, by, 76f, 34f), "Hủy bạn", _btnRedStyle))
            {
                RemoveFriend(f.npcId);
                break;
            }
        }
        GUI.EndScrollView();
    }

    private void DrawQuickPartyTab(Rect area)
    {
        // 1. Active 4-Slot Squad Strip (4 columns wide, 2x2 on narrow mobile)
        var recruited = new List<CompanionNPC25D>();
        for (int i = 0; i < _allCompanions.Count; i++)
        {
            if (_allCompanions[i] != null && _allCompanions[i].IsRecruited)
                recruited.Add(_allCompanions[i]);
        }

        int slotCols = area.width >= 560f ? 4 : 2;
        int slotRows = Mathf.CeilToInt(CompanionNPC25D.MaxRecruitedCompanions / (float)slotCols);
        const float slotGap = 8f;
        float slotW = (area.width - slotGap * (slotCols - 1)) / slotCols;
        float slotH = slotRows == 1 ? 104f : 82f;

        for (int s = 0; s < CompanionNPC25D.MaxRecruitedCompanions; s++)
        {
            int r = s / slotCols;
            int c = s % slotCols;
            Rect sr = new Rect(area.x + c * (slotW + slotGap), area.y + r * (slotH + slotGap), slotW, slotH);

            if (s < recruited.Count)
            {
                CompanionNPC25D comp = recruited[s];
                FriendRecord fr = FindFriend(comp.GameObjectName);
                DrawFrame(sr, comp.IsWaiting ? _slotWaitBg : _slotActiveBg, _borderGold, 1.5f);

                Rect pBox = new Rect(sr.x + 8f, sr.y + 8f, 44f, 44f);
                DrawPortrait(pBox, comp.GameObjectName, comp);

                float tx = pBox.xMax + 8f;
                float tw = sr.width - (tx - sr.x) - 6f;
                GUI.Label(new Rect(tx, sr.y + 6f, tw, 18f), comp.NpcName, _nameStyle);
                string statTxt = fr != null ? $"ATK {comp.AttackDamage} • ♥{fr.affection}" : $"ATK {comp.AttackDamage} • Chưa KB";
                GUI.Label(new Rect(tx, sr.y + 24f, tw, 16f), statTxt, _metaStyle);
                GUI.Label(new Rect(tx, sr.y + 40f, tw, 16f), comp.IsWaiting ? "Đang chờ" : "Đi cùng", comp.IsWaiting ? _badgeAmberStyle : _badgeStyle);

                float btnY = sr.yMax - 30f;
                float halfW = (sr.width - 20f) * 0.5f;
                if (GUI.Button(new Rect(sr.x + 8f, btnY, halfW, 24f), comp.IsWaiting ? "Gọi đi" : "Chờ", _btnStyle))
                {
                    GetCurrentSpawnContext(out bool canRelocate, out Transform zRoot, out Vector2 pPos);
                    if (comp.IsWaiting)
                    {
                        comp.SetWaitingState(false);
                        if (canRelocate) comp.RelocateToZone(zRoot, pPos + CompanionNPC25D.GetFormationOffset(s));
                        if (_hud != null) _hud.ShowToast($"{comp.NpcName} tiếp tục đi cùng!");
                    }
                    else
                    {
                        comp.SetWaitingState(true);
                        if (_hud != null) _hud.ShowToast($"{comp.NpcName} đang chờ tại chỗ.");
                    }
                }
                if (GUI.Button(new Rect(sr.x + 12f + halfW, btnY, halfW, 24f), "Rời", _btnRedStyle))
                {
                    comp.DismissToDefaultPosition();
                    if (_hud != null) _hud.ShowToast($"{comp.NpcName} đã rời tổ đội.");
                    break;
                }
            }
            else
            {
                DrawFrame(sr, _slotEmptyBg, _borderSlate, 1f);
                GUIStyle emptySlotSt = new GUIStyle(_metaStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(sr, $"Ô trống #{s + 1}", emptySlotSt);
            }
        }

        // 2. Quick action buttons bar
        float barY = area.y + slotRows * (slotH + slotGap) + 4f;
        float thirdW = (area.width - 16f) / 3f;
        if (GUI.Button(new Rect(area.x, barY, thirdW, 34f), "Lập nhanh (đầy 4)", _btnGoldStyle))
            AutoFillQuickParty();
        if (GUI.Button(new Rect(area.x + thirdW + 8f, barY, thirdW, 34f), "Gọi cả đội tới đây", _btnGreenStyle))
            SummonPartyHere();
        if (GUI.Button(new Rect(area.x + (thirdW + 8f) * 2f, barY, thirdW, 34f), "Giải tán đội", _btnRedStyle))
            DisbandParty();

        // 3. List of friended NPCs that are recruitable companions (CompanionNPC25D)
        float listY = barY + 44f;
        GUI.Label(new Rect(area.x, listY, area.width, 20f),
            "Bạn bè có thể đồng hành (ưu tiên độ thân thiết ♥ cao khi Lập nhanh):", _subStyle);

        Rect listOuter = new Rect(area.x, listY + 24f, area.width, Mathf.Max(80f, area.yMax - (listY + 24f)));

        var eligibleFriends = new List<(FriendRecord friend, CompanionNPC25D comp)>();
        for (int i = 0; i < _friends.Count; i++)
        {
            FriendRecord f = _friends[i];
            CompanionNPC25D comp = FindCompanion(f.npcId);
            if (comp != null) eligibleFriends.Add((f, comp));
        }
        eligibleFriends.Sort((a, b) =>
        {
            int ra = a.comp.IsRecruited ? 0 : (a.comp.RequiresDuelBeforeRecruit ? 2 : 1);
            int rb = b.comp.IsRecruited ? 0 : (b.comp.RequiresDuelBeforeRecruit ? 2 : 1);
            if (ra != rb) return ra.CompareTo(rb);
            int aff = b.friend.affection.CompareTo(a.friend.affection);
            if (aff != 0) return aff;
            return b.comp.AttackDamage.CompareTo(a.comp.AttackDamage);
        });

        if (eligibleFriends.Count == 0)
        {
            GUIStyle emptyStyle = new GUIStyle(_subStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Label(listOuter,
                "Chưa có bạn bè nào có thể đồng hành.\nHãy trò chuyện [E] với các chiến binh (như Boudica, Goblin Slayer, đấu sĩ Đấu trường...), chọn \"Kết bạn ♥\" để thêm vào tổ đội nhanh!",
                emptyStyle);
            return;
        }

        const float rowH = 74f;
        const float gap = 8f;
        Rect view = new Rect(0, 0, listOuter.width - 18f, eligibleFriends.Count * (rowH + gap));
        _partyScroll = TouchScrollView25D.BeginScrollView(listOuter, _partyScroll, view);
        for (int i = 0; i < eligibleFriends.Count; i++)
        {
            var (f, comp) = eligibleFriends[i];
            Rect card = new Rect(0, i * (rowH + gap), view.width, rowH);
            bool inParty = comp.IsRecruited;
            bool locked = comp.RequiresDuelBeforeRecruit;
            DrawFrame(card, inParty ? (comp.IsWaiting ? _slotWaitBg : _cardGuestBg) : _cardBg, inParty ? _borderGold : _borderSlate, 1f);

            Rect pBox = new Rect(card.x + 10f, card.y + 9f, 56f, 56f);
            DrawPortrait(pBox, f.npcId, comp);

            float tx = pBox.xMax + 12f;
            float maxTextW = Mathf.Max(120f, card.width - tx - 210f);
            GUI.Label(new Rect(tx, card.y + 8f, maxTextW, 20f), comp.NpcName, _nameStyle);
            GUI.Label(new Rect(tx, card.y + 29f, maxTextW, 17f), $"Nơi gặp: {f.originMapLabel}  •  ATK {comp.AttackDamage}  •  ♥ {f.affection}/100", _metaStyle);

            if (inParty)
                GUI.Label(new Rect(tx, card.y + 48f, maxTextW, 17f), comp.IsWaiting ? "• Đang trong đội (Chờ tại chỗ)" : "• Đang đồng hành bên cạnh", comp.IsWaiting ? _badgeAmberStyle : _badgeStyle);
            else if (locked)
                GUI.Label(new Rect(tx, card.y + 48f, maxTextW, 17f), "• Cần thắng thách đấu tại Đấu trường trước", _badgeRoseStyle);
            else
                GUI.Label(new Rect(tx, card.y + 48f, maxTextW, 17f), "• Sẵn sàng vào đội", _badgeStyle);

            float bx = card.xMax - 196f;
            if (inParty)
            {
                if (GUI.Button(new Rect(bx, card.y + 20f, 90f, 34f), comp.IsWaiting ? "Gọi đi" : "Chờ", _btnStyle))
                {
                    GetCurrentSpawnContext(out bool canRelocate, out Transform zRoot, out Vector2 pPos);
                    if (comp.IsWaiting)
                    {
                        comp.SetWaitingState(false);
                        if (canRelocate) comp.RelocateToZone(zRoot, pPos + CompanionNPC25D.GetFormationOffset(i));
                    }
                    else comp.SetWaitingState(true);
                }
                if (GUI.Button(new Rect(bx + 98f, card.y + 20f, 88f, 34f), "Rời đội", _btnRedStyle))
                {
                    comp.DismissToDefaultPosition();
                    if (_hud != null) _hud.ShowToast($"{comp.NpcName} đã rời tổ đội.");
                }
            }
            else if (locked)
            {
                if (GUI.Button(new Rect(bx + 36f, card.y + 20f, 150f, 34f), "Cần thắng đấu trước", _btnStyle))
                {
                    if (_hud != null) _hud.ShowToast($"Hãy thách đấu thắng {comp.NpcName} trước rồi quay lại lập đội nhé!");
                }
            }
            else
            {
                if (GUI.Button(new Rect(bx + 56f, card.y + 20f, 130f, 34f), "+ Vào đội", _btnGoldStyle))
                    TryQuickInviteCompanion(comp);
            }
        }
        GUI.EndScrollView();
    }

    private void DrawPortrait(Rect pBox, string npcId, CompanionNPC25D comp)
    {
        DrawFrame(pBox, _heartTrack, _borderSlate, 1f);
        Sprite sp = NpcAvatarLoader25D.GetCustomAvatar(npcId);
        if (sp == null && (!_portraitCache.TryGetValue(npcId, out sp) || sp == null))
        {
            if (comp != null) sp = comp.GetPortraitSprite();
            if (sp == null)
            {
                ExtractNpcSprites(npcId, out Sprite ise, out Sprite isw, out _, out _, out _, out _, out _, out _);
                sp = ise ?? isw;
            }
            if (sp != null) _portraitCache[npcId] = sp;
        }
        if (sp != null && sp.texture != null)
        {
            Rect tr = sp.textureRect;
            float tw = sp.texture.width;
            float th = sp.texture.height;
            if (tw <= 0f || th <= 0f || tr.width <= 0f || tr.height <= 0f) return;
            Rect uv = new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th);
            float availW = pBox.width - 6f;
            float availH = pBox.height - 6f;
            float aspect = tr.width / Mathf.Max(1f, tr.height);
            float dw = availW;
            float dh = dw / Mathf.Max(0.01f, aspect);
            if (dh > availH)
            {
                dh = availH;
                dw = dh * aspect;
            }
            Rect dst = new Rect(pBox.x + (pBox.width - dw) * 0.5f, pBox.y + (pBox.height - dh) * 0.5f, dw, dh);
            GUI.DrawTextureWithTexCoords(dst, sp.texture, uv, true);
        }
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
