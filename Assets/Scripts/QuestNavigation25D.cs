using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Multi-zone Quest Navigation & Waypoint Guidance ("Dẫn đường nhiệm vụ").
/// Resolves any active StoryQuestManager25D objective to either:
///   - A live scene object/NPC/pickup in the current zone, OR
///   - The immediate next doorway/gate/road-exit along the shortest BFS path across all zones, OR
///   - The nearest TeleportPillar25D for teleport-only zones (Garden, Reserve Vault).
/// Renders a pulsing golden-cyan dotted guide trail from the player, a floating world beacon pin
/// when the target is on screen, and a screen-edge directional arrow when off screen.
/// </summary>
[DisallowMultipleComponent]
public class QuestNavigation25D : MonoBehaviour
{
    public static QuestNavigation25D Instance { get; private set; }

    public bool IsNavigating { get; private set; }
    public string ActiveQuestId { get; private set; } = "";
    public string ActiveObjectiveId { get; private set; } = "";
    public string CurrentGuidanceSummary { get; private set; } = "";

    private ZoneTransitionManager25D _zoneManager;
    private PlayerMover25D _playerMover;
    private GameHUD25D _hud;
    private Camera _cam;

    private bool _hasTargetWorld;
    private Vector3 _targetWorldPos;
    private string _targetBeaconLabel = "";
    private string _targetSubLabel = "";
    private bool _isPortalStep;
    private float _targetRefreshTimer;
    private float _lastDist;

    private Texture2D _texDotGold;
    private Texture2D _texDotCyan;
    private Texture2D _texDiamond;
    private Texture2D _texArrowTex;
    private Texture2D _texPillBg;
    private Texture2D _texPillBorder;
    private GUIStyle _beaconTitleStyle;
    private GUIStyle _beaconDistStyle;

    private static readonly BindingFlags LabelFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private static readonly (ZoneTransitionManager25D.ActiveZone a, ZoneTransitionManager25D.ActiveZone b)[] ZoneEdges =
    {
        // Real world
        (ZoneTransitionManager25D.ActiveZone.Rooftop, ZoneTransitionManager25D.ActiveZone.Hallway),
        (ZoneTransitionManager25D.ActiveZone.Hallway, ZoneTransitionManager25D.ActiveZone.MainHouse),
        (ZoneTransitionManager25D.ActiveZone.Hallway, ZoneTransitionManager25D.ActiveZone.Street),
        (ZoneTransitionManager25D.ActiveZone.Street, ZoneTransitionManager25D.ActiveZone.Neighborhood),
        (ZoneTransitionManager25D.ActiveZone.Street, ZoneTransitionManager25D.ActiveZone.BikeShopInterior),
        (ZoneTransitionManager25D.ActiveZone.Neighborhood, ZoneTransitionManager25D.ActiveZone.GroceryStore),
        (ZoneTransitionManager25D.ActiveZone.Neighborhood, ZoneTransitionManager25D.ActiveZone.GoldShop),
        (ZoneTransitionManager25D.ActiveZone.Street, ZoneTransitionManager25D.ActiveZone.GymStreet),
        (ZoneTransitionManager25D.ActiveZone.GymStreet, ZoneTransitionManager25D.ActiveZone.GymInterior),
        (ZoneTransitionManager25D.ActiveZone.GymStreet, ZoneTransitionManager25D.ActiveZone.HospitalInterior),
        (ZoneTransitionManager25D.ActiveZone.HospitalInterior, ZoneTransitionManager25D.ActiveZone.HospitalFloor2),
        (ZoneTransitionManager25D.ActiveZone.GymStreet, ZoneTransitionManager25D.ActiveZone.Park),
        (ZoneTransitionManager25D.ActiveZone.Park, ZoneTransitionManager25D.ActiveZone.EastStreet),
        (ZoneTransitionManager25D.ActiveZone.EastStreet, ZoneTransitionManager25D.ActiveZone.CompanyOffice),
        (ZoneTransitionManager25D.ActiveZone.EastStreet, ZoneTransitionManager25D.ActiveZone.NightclubInterior),

        // Cross-world portal (via Perona)
        (ZoneTransitionManager25D.ActiveZone.Street, ZoneTransitionManager25D.ActiveZone.FantasiaForest),

        // Fantasia
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaHouse),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaCity),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan),
        (ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan, ZoneTransitionManager25D.ActiveZone.FantasiaVanXuanPalace),
        (ZoneTransitionManager25D.ActiveZone.FantasiaVanXuan, ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaDragonCave),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm),
        (ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonRealm, ZoneTransitionManager25D.ActiveZone.FantasiaSkeletonCastle),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaIceForest),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaCave),
        (ZoneTransitionManager25D.ActiveZone.FantasiaCave, ZoneTransitionManager25D.ActiveZone.FantasiaCaveFloor2),
        (ZoneTransitionManager25D.ActiveZone.FantasiaForest, ZoneTransitionManager25D.ActiveZone.FantasiaJapan),
        (ZoneTransitionManager25D.ActiveZone.FantasiaJapan, ZoneTransitionManager25D.ActiveZone.FantasiaJapanCastle),
        (ZoneTransitionManager25D.ActiveZone.FantasiaJapan, ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine),
        (ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, ZoneTransitionManager25D.ActiveZone.FantasiaMikoHall),
        (ZoneTransitionManager25D.ActiveZone.FantasiaMikoShrine, ZoneTransitionManager25D.ActiveZone.FantasiaChina),
        (ZoneTransitionManager25D.ActiveZone.FantasiaJapan, ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage),
        (ZoneTransitionManager25D.ActiveZone.FantasiaNinjaVillage, ZoneTransitionManager25D.ActiveZone.FantasiaNinjaCastle),
        (ZoneTransitionManager25D.ActiveZone.FantasiaCity, ZoneTransitionManager25D.ActiveZone.FantasiaCastle),
        (ZoneTransitionManager25D.ActiveZone.FantasiaCity, ZoneTransitionManager25D.ActiveZone.FantasiaPrison),
        (ZoneTransitionManager25D.ActiveZone.FantasiaCity, ZoneTransitionManager25D.ActiveZone.FantasiaArena),
        (ZoneTransitionManager25D.ActiveZone.FantasiaCity, ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains),
        (ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains, ZoneTransitionManager25D.ActiveZone.FantasiaCentaurVillage),
        (ZoneTransitionManager25D.ActiveZone.FantasiaGrandPlains, ZoneTransitionManager25D.ActiveZone.FantasiaAmazon),
        (ZoneTransitionManager25D.ActiveZone.FantasiaArena, ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep),
        (ZoneTransitionManager25D.ActiveZone.FantasiaArenaKeep, ZoneTransitionManager25D.ActiveZone.FantasiaArenaBasement),
        (ZoneTransitionManager25D.ActiveZone.FantasiaArena, ZoneTransitionManager25D.ActiveZone.FantasiaDesert),
        (ZoneTransitionManager25D.ActiveZone.FantasiaDesert, ZoneTransitionManager25D.ActiveZone.FantasiaPyramidInterior),
        (ZoneTransitionManager25D.ActiveZone.FantasiaArena, ZoneTransitionManager25D.ActiveZone.FantasiaAmazon),
        (ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, ZoneTransitionManager25D.ActiveZone.FantasiaMinotaurCave),
        (ZoneTransitionManager25D.ActiveZone.FantasiaAmazon, ZoneTransitionManager25D.ActiveZone.FantasiaAmazonPyramid),
        (ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, ZoneTransitionManager25D.ActiveZone.FantasiaIceCity),
        (ZoneTransitionManager25D.ActiveZone.FantasiaIceForest, ZoneTransitionManager25D.ActiveZone.FantasiaChina),
        (ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, ZoneTransitionManager25D.ActiveZone.FantasiaBeach),
        (ZoneTransitionManager25D.ActiveZone.FantasiaIceCity, ZoneTransitionManager25D.ActiveZone.FantasiaBrutalCity),
        (ZoneTransitionManager25D.ActiveZone.FantasiaBeach, ZoneTransitionManager25D.ActiveZone.FantasiaChina),
    };

    private static readonly Dictionary<ZoneTransitionManager25D.ActiveZone, List<ZoneTransitionManager25D.ActiveZone>> Adj
        = BuildAdjacency();

    private static Dictionary<ZoneTransitionManager25D.ActiveZone, List<ZoneTransitionManager25D.ActiveZone>> BuildAdjacency()
    {
        var d = new Dictionary<ZoneTransitionManager25D.ActiveZone, List<ZoneTransitionManager25D.ActiveZone>>();
        for (int i = 0; i < ZoneEdges.Length; i++)
        {
            var e = ZoneEdges[i];
            if (!d.TryGetValue(e.a, out var la)) d[e.a] = la = new List<ZoneTransitionManager25D.ActiveZone>();
            if (!d.TryGetValue(e.b, out var lb)) d[e.b] = lb = new List<ZoneTransitionManager25D.ActiveZone>();
            if (!la.Contains(e.b)) la.Add(e.b);
            if (!lb.Contains(e.a)) lb.Add(e.a);
        }
        return d;
    }

    public static QuestNavigation25D EnsureInstance()
    {
        if (Instance != null) return Instance;
        QuestNavigation25D existing = FindAnyObjectByType<QuestNavigation25D>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("QuestNavigation25D");
        Instance = go.AddComponent<QuestNavigation25D>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() => EnsureInstance();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildTextures();
        ResolveRefs();
    }

    private void OnEnable()
    {
        StoryQuestManager25D.OnQuestCompleted += HandleQuestCompleted;
        StoryQuestManager25D.OnQuestUpdated += HandleQuestUpdated;
    }

    private void OnDisable()
    {
        StoryQuestManager25D.OnQuestCompleted -= HandleQuestCompleted;
        StoryQuestManager25D.OnQuestUpdated -= HandleQuestUpdated;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        DestroyTex(_texDotGold); DestroyTex(_texDotCyan);
        DestroyTex(_texDiamond); DestroyTex(_texArrowTex);
        DestroyTex(_texPillBg); DestroyTex(_texPillBorder);
    }

    private void ResolveRefs()
    {
        if (_zoneManager == null) _zoneManager = FindAnyObjectByType<ZoneTransitionManager25D>(FindObjectsInactive.Include);
        if (_playerMover == null) _playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_cam == null || !_cam.isActiveAndEnabled) _cam = Camera.main;
    }

    public void StartNavigation(string questId, string objectiveId = null, bool showToast = true)
    {
        if (string.IsNullOrEmpty(questId)) return;
        ResolveRefs();
        ActiveQuestId = questId;
        ActiveObjectiveId = objectiveId ?? "";
        IsNavigating = true;
        _targetRefreshTimer = 0f;
        RefreshTarget();

        if (showToast && _hud != null)
        {
            if (_hasTargetWorld)
                _hud.ShowToast($"➤ Đang dẫn đường: {CurrentGuidanceSummary}", 2.8f);
            else
                _hud.ShowToast("➤ Chưa tìm thấy tọa độ mục tiêu cụ thể của bước này.", 2.6f);
        }
    }

    public void StopNavigation(bool showToast = false)
    {
        bool was = IsNavigating;
        IsNavigating = false;
        ActiveQuestId = "";
        ActiveObjectiveId = "";
        CurrentGuidanceSummary = "";
        _hasTargetWorld = false;
        if (was && showToast && _hud != null)
            _hud.ShowToast("Đã tắt dẫn đường nhiệm vụ.", 1.8f);
    }

    public void ToggleNavigation(string questId, string objectiveId = null)
    {
        if (IsNavigating && ActiveQuestId == questId && (string.IsNullOrEmpty(objectiveId) || ActiveObjectiveId == objectiveId))
            StopNavigation(true);
        else
            StartNavigation(questId, objectiveId, true);
    }

    private void HandleQuestCompleted(QuestDef q)
    {
        if (IsNavigating && q != null && q.id == ActiveQuestId)
        {
            StopNavigation(false);
        }
    }

    private void HandleQuestUpdated(QuestDef q)
    {
        if (IsNavigating && q != null && q.id == ActiveQuestId)
        {
            _targetRefreshTimer = 0f;
        }
    }

    private void Update()
    {
        if (!IsNavigating) return;
        _targetRefreshTimer -= Time.unscaledDeltaTime;
        if (_targetRefreshTimer <= 0f)
        {
            _targetRefreshTimer = 0.25f;
            RefreshTarget();
        }
    }

    private void RefreshTarget()
    {
        ResolveRefs();
        _hasTargetWorld = false;
        if (_zoneManager == null || _playerMover == null || StoryQuestManager25D.Instance == null)
        {
            CurrentGuidanceSummary = "";
            return;
        }

        var sqm = StoryQuestManager25D.Instance;
        if (sqm.IsQuestCompleted(ActiveQuestId))
        {
            StopNavigation(false);
            return;
        }

        QuestObjectiveDef activeObj = sqm.GetNavigationObjective(ActiveQuestId, ActiveObjectiveId);
        if (activeObj == null)
        {
            StopNavigation(false);
            return;
        }

        // Keep ActiveObjectiveId synced if the pinned objective just completed
        if (!string.IsNullOrEmpty(ActiveObjectiveId) && ActiveObjectiveId != activeObj.id)
            ActiveObjectiveId = activeObj.id;

        if (!TryResolveObjectiveLocation(activeObj, out var targetZone, out var targetLocal, out string targetLabel))
        {
            CurrentGuidanceSummary = activeObj.label;
            return;
        }

        ZoneTransitionManager25D.ActiveZone curZone = _zoneManager.CurrentZone;
        GameObject curRoot = _zoneManager.GetZoneRoot(curZone);
        if (curRoot == null) return;

        if (curZone == targetZone)
        {
            _targetWorldPos = curRoot.transform.TransformPoint(new Vector3(targetLocal.x, targetLocal.y, 0f));
            _targetBeaconLabel = targetLabel;
            _targetSubLabel = activeObj.label;
            _isPortalStep = false;
            _hasTargetWorld = true;
            CurrentGuidanceSummary = targetLabel;
        }
        else
        {
            // Run BFS across zone graph to find immediate next doorway/portal
            if (TryFindNextZoneHop(curZone, targetZone, out var nextZone) &&
                _zoneManager.TryGetPortalToZone(curZone, nextZone, out Vector2 doorLocal, out string portalLabel))
            {
                _targetWorldPos = curRoot.transform.TransformPoint(new Vector3(doorLocal.x, doorLocal.y, 0f));
                _targetBeaconLabel = portalLabel;
                _targetSubLabel = $"→ {ZoneTransitionManager25D.GetZoneDisplayName(targetZone)}";
                _isPortalStep = true;
                _hasTargetWorld = true;
                CurrentGuidanceSummary = $"{portalLabel} ({targetLabel})";
            }
            else if (TryFindNearestTeleportPillar(curRoot.transform, _playerMover.transform.localPosition, out Vector2 tpLocal))
            {
                _targetWorldPos = curRoot.transform.TransformPoint(new Vector3(tpLocal.x, tpLocal.y, 0f));
                _targetBeaconLabel = "Trụ dịch chuyển";
                _targetSubLabel = $"→ {ZoneTransitionManager25D.GetZoneDisplayName(targetZone)}";
                _isPortalStep = true;
                _hasTargetWorld = true;
                CurrentGuidanceSummary = $"Trụ dịch chuyển → {ZoneTransitionManager25D.GetZoneDisplayName(targetZone)}";
            }
            else
            {
                CurrentGuidanceSummary = $"Đi tới {ZoneTransitionManager25D.GetZoneDisplayName(targetZone)}: {targetLabel}";
            }
        }

        if (_hasTargetWorld)
        {
            _lastDist = Vector2.Distance(_playerMover.transform.position, _targetWorldPos);
        }
    }

    private bool TryResolveObjectiveLocation(
        QuestObjectiveDef obj,
        out ZoneTransitionManager25D.ActiveZone foundZone,
        out Vector2 foundLocal,
        out string foundLabel)
    {
        foundZone = _zoneManager.CurrentZone;
        foundLocal = Vector2.zero;
        foundLabel = !string.IsNullOrEmpty(obj.navLabel) ? obj.navLabel : obj.label;

        ObjectiveType oType = QuestEnumUtil.ParseObjectiveType(obj.type);

        // 1. Optional explicit JSON override (navZone)
        if (!string.IsNullOrEmpty(obj.navZone) && Enum.TryParse(obj.navZone, true, out ZoneTransitionManager25D.ActiveZone explicitZone))
        {
            if (oType == ObjectiveType.VisitZone)
            {
                foundZone = explicitZone;
                foundLocal = _zoneManager.GetSafeFallbackSpawnLocal(explicitZone);
                foundLabel = !string.IsNullOrEmpty(obj.navLabel) ? obj.navLabel : ZoneTransitionManager25D.GetZoneDisplayName(explicitZone);
                return true;
            }
            string searchTarget = (oType == ObjectiveType.StoryFlag && !string.IsNullOrEmpty(obj.navTarget))
                ? obj.navTarget
                : obj.targetId;
            if (TryFindInZone(explicitZone, oType, searchTarget, out foundLocal, out string hitLbl))
            {
                foundZone = explicitZone;
                foundLabel = !string.IsNullOrEmpty(obj.navLabel) ? obj.navLabel : hitLbl;
                return true;
            }
        }

        // 2. Direct VisitZone objectives
        if (oType == ObjectiveType.VisitZone && Enum.TryParse(obj.targetId, true, out ZoneTransitionManager25D.ActiveZone vz))
        {
            foundZone = vz;
            foundLocal = _zoneManager.GetSafeFallbackSpawnLocal(vz);
            foundLabel = !string.IsNullOrEmpty(obj.navLabel) ? obj.navLabel : ZoneTransitionManager25D.GetZoneDisplayName(vz);
            return true;
        }

        // 3. Dedicated smart mappings for standard shop/gold objectives
        if (oType == ObjectiveType.BuyItem)
        {
            foundZone = ZoneTransitionManager25D.ActiveZone.GroceryStore;
            if (!TryFindComponentInZone<ShopNPC25D>(foundZone, out foundLocal))
                foundLocal = _zoneManager.GetSafeFallbackSpawnLocal(foundZone);
            foundLabel = "Tiệm tạp hoá";
            return true;
        }
        if (oType == ObjectiveType.ExchangeGold)
        {
            foundZone = ZoneTransitionManager25D.ActiveZone.GoldShop;
            if (!TryFindComponentInZone<GoldShopNPC25D>(foundZone, out foundLocal))
                foundLocal = _zoneManager.GetSafeFallbackSpawnLocal(foundZone);
            foundLabel = "Tiệm vàng";
            return true;
        }
        if (oType == ObjectiveType.HarvestCrop)
        {
            foundZone = ZoneTransitionManager25D.ActiveZone.FantasiaGarden;
            foundLocal = _zoneManager.GetSafeFallbackSpawnLocal(foundZone);
            foundLabel = "Vườn Cây";
            return true;
        }

        // 4. Search current zone FIRST, then scan all other zones!
        var curZone = _zoneManager.CurrentZone;
        if (TryFindInZone(curZone, oType, obj.targetId, out foundLocal, out string curLbl))
        {
            foundZone = curZone;
            foundLabel = !string.IsNullOrEmpty(obj.navLabel) ? obj.navLabel : curLbl;
            return true;
        }

        foreach (ZoneTransitionManager25D.ActiveZone z in Enum.GetValues(typeof(ZoneTransitionManager25D.ActiveZone)))
        {
            if (z == curZone) continue;
            if (TryFindInZone(z, oType, obj.targetId, out foundLocal, out string lbl))
            {
                foundZone = z;
                foundLabel = !string.IsNullOrEmpty(obj.navLabel) ? obj.navLabel : lbl;
                return true;
            }
        }

        // 5. Fallback for generic knife pickup
        if (oType == ObjectiveType.CollectItem && QuestEnumUtil.MatchesTarget(obj.targetId, "knife", "dao bếp"))
        {
            foundZone = ZoneTransitionManager25D.ActiveZone.MainHouse;
            foundLocal = _zoneManager.GetSafeFallbackSpawnLocal(foundZone);
            foundLabel = "Dao bếp";
            return true;
        }

        return false;
    }

    private bool TryFindInZone(
        ZoneTransitionManager25D.ActiveZone zone,
        ObjectiveType oType,
        string targetPattern,
        out Vector2 localPos,
        out string label)
    {
        localPos = Vector2.zero;
        label = "";
        GameObject root = _zoneManager.GetZoneRoot(zone);
        if (root == null) return false;

        if (oType == ObjectiveType.CollectItem)
        {
            var knives = root.GetComponentsInChildren<KnifePickup25D>(true);
            for (int i = 0; i < knives.Length; i++)
            {
                var k = knives[i];
                if (k == null || !k.gameObject.activeSelf) continue;
                if (QuestEnumUtil.MatchesTarget(targetPattern, "knife", k.gameObject.name))
                {
                    localPos = k.transform.localPosition;
                    label = "Dao bếp";
                    return true;
                }
            }
            return false;
        }

        if (oType == ObjectiveType.KillEnemy)
        {
            var enemies = root.GetComponentsInChildren<WolfEnemy25D>(true);
            float bestDist = float.MaxValue;
            bool any = false;
            Vector2 refPos = _playerMover != null ? (Vector2)_playerMover.transform.localPosition : Vector2.zero;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || !e.gameObject.activeSelf) continue;
                if (QuestEnumUtil.MatchesTarget(targetPattern, e.gameObject.name, e.EnemyName))
                {
                    Vector2 p = e.transform.localPosition;
                    float d = zone == _zoneManager.CurrentZone ? Vector2.Distance(refPos, p) : 0f;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        localPos = p;
                        label = string.IsNullOrEmpty(e.EnemyName) ? e.gameObject.name : e.EnemyName;
                        any = true;
                    }
                }
            }
            return any;
        }

        // TalkNpc / RecruitCompanion / WinDuel / AddFriend / ReachAffection -> scan NPC behaviours!
        MonoBehaviour[] mbs = root.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < mbs.Length; i++)
        {
            MonoBehaviour mb = mbs[i];
            if (mb == null || !mb.gameObject.activeSelf) continue;
            string tn = mb.GetType().Name;
            if (!IsSearchableNpcType(tn)) continue;

            string rawLbl = ReadStringField(mb, "promptLabel");
            string npcNm = ReadStringField(mb, "npcName");
            string disp = !string.IsNullOrEmpty(npcNm)
                ? npcNm
                : (!string.IsNullOrEmpty(rawLbl) ? rawLbl.Replace("[E] ", "").Trim() : mb.gameObject.name);

            if (QuestEnumUtil.MatchesTarget(targetPattern, mb.gameObject.name, disp))
            {
                localPos = mb.transform.localPosition;
                label = disp;
                return true;
            }
        }
        return false;
    }

    private static bool IsSearchableNpcType(string typeName)
    {
        return typeName.Contains("NPC") || typeName.Contains("Duelist") ||
               typeName.Contains("Merchant") || typeName.Contains("Owner") ||
               typeName.Contains("Doctor") || typeName.Contains("Mechanic");
    }

    private static string ReadStringField(object obj, string fieldName)
    {
        if (obj == null) return null;
        FieldInfo fi = obj.GetType().GetField(fieldName, LabelFlags);
        if (fi != null && fi.FieldType == typeof(string))
            return fi.GetValue(obj) as string;
        return null;
    }

    private bool TryFindComponentInZone<T>(ZoneTransitionManager25D.ActiveZone zone, out Vector2 localPos) where T : Component
    {
        localPos = Vector2.zero;
        GameObject root = _zoneManager.GetZoneRoot(zone);
        if (root == null) return false;
        T comp = root.GetComponentInChildren<T>(true);
        if (comp == null) return false;
        localPos = comp.transform.localPosition;
        return true;
    }

    private static bool TryFindNearestTeleportPillar(Transform root, Vector3 playerLocal, out Vector2 tpLocal)
    {
        tpLocal = Vector2.zero;
        if (root == null) return false;
        var pillars = root.GetComponentsInChildren<TeleportPillar25D>(true);
        float best = float.MaxValue;
        bool ok = false;
        for (int i = 0; i < pillars.Length; i++)
        {
            if (pillars[i] == null) continue;
            float d = Vector2.Distance(playerLocal, pillars[i].transform.localPosition);
            if (d < best)
            {
                best = d;
                tpLocal = pillars[i].transform.localPosition;
                ok = true;
            }
        }
        return ok;
    }

    private static bool TryFindNextZoneHop(
        ZoneTransitionManager25D.ActiveZone start,
        ZoneTransitionManager25D.ActiveZone goal,
        out ZoneTransitionManager25D.ActiveZone nextHop)
    {
        nextHop = start;
        if (start == goal) return false;
        var q = new Queue<ZoneTransitionManager25D.ActiveZone>();
        var parent = new Dictionary<ZoneTransitionManager25D.ActiveZone, ZoneTransitionManager25D.ActiveZone>();
        var visited = new HashSet<ZoneTransitionManager25D.ActiveZone> { start };
        q.Enqueue(start);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (!Adj.TryGetValue(cur, out var nbrs)) continue;
            for (int i = 0; i < nbrs.Count; i++)
            {
                var nb = nbrs[i];
                if (visited.Contains(nb)) continue;
                visited.Add(nb);
                parent[nb] = cur;
                if (nb == goal)
                {
                    var step = goal;
                    while (parent[step] != start) step = parent[step];
                    nextHop = step;
                    return true;
                }
                q.Enqueue(nb);
            }
        }
        return false;
    }

    // ==================== VISUAL GUIDANCE OVERLAY ====================

    private void OnGUI()
    {
        if (!IsNavigating || !_hasTargetWorld) return;
        if (GameTitleMenu25D.IsOverlayOpen) return;
        if (_hud != null && (_hud.IsHiddenForTitle || _hud.IsAnyPanelOpen)) return;
        if (GameMiniMap25D.IsMapOpen) return;
        if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen) return;
        if (FriendshipSystem25D.Instance != null && FriendshipSystem25D.Instance.IsMenuOpen) return;
        if (StoryQuestManager25D.Instance != null && StoryQuestManager25D.Instance.IsLogOpen) return;

        ResolveRefs();
        if (_cam == null || _playerMover == null) return;

        InitStyles();

        int prevDepth = GUI.depth;
        GUI.depth = -100;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        Vector3 pScr = _cam.WorldToScreenPoint(_playerMover.transform.position + Vector3.up * 0.35f);
        Vector3 tScr = _cam.WorldToScreenPoint(_targetWorldPos + Vector3.up * 0.45f);
        float scaleX = Screen.width > 0 ? vw / Screen.width : 1f;
        float scaleY = Screen.height > 0 ? vh / Screen.height : 1f;

        Vector2 pV = new Vector2(pScr.x * scaleX, (Screen.height - pScr.y) * scaleY);
        Vector2 tV = new Vector2(tScr.x * scaleX, (Screen.height - tScr.y) * scaleY);
        if (tScr.z < 0f)
        {
            tV = new Vector2(vw, vh) - tV;
        }

        bool onScreen = tScr.z > 0f && tV.x >= safe.x + 28f && tV.x <= safe.xMax - 28f && tV.y >= safe.y + 46f && tV.y <= safe.yMax - 36f;
        float distMeters = _lastDist;

        // 1. Subtle animated golden-cyan dotted guide trail from player toward destination
        Vector2 dir = tV - pV;
        float pxDist = dir.magnitude;
        if (pxDist > 42f)
        {
            Vector2 n = dir / pxDist;
            float maxTrail = Mathf.Min(pxDist - 24f, onScreen ? pxDist - 24f : 260f);
            float spacing = 26f;
            float phase = (Time.unscaledTime * 36f) % spacing;
            int idx = 0;
            for (float d = 34f + phase; d < maxTrail; d += spacing)
            {
                Vector2 pt = pV + n * d;
                if (pt.x < 12f || pt.x > vw - 12f || pt.y < 12f || pt.y > vh - 12f) continue;
                float fade = Mathf.Clamp01(1f - (d / (maxTrail + 36f)) * 0.55f);
                float r = idx % 2 == 0 ? 4.5f : 3.5f;
                Color old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.85f * fade);
                GUI.DrawTexture(new Rect(pt.x - r, pt.y - r, r * 2f, r * 2f), _isPortalStep ? _texDotCyan : _texDotGold);
                GUI.color = old;
                idx++;
            }
        }

        // 2. Floating world beacon pin (on-screen) OR edge-clamped directional arrow (off-screen)
        float bob = Mathf.Sin(Time.unscaledTime * 4.5f) * 4.5f;
        if (onScreen)
        {
            Vector2 pin = new Vector2(tV.x, Mathf.Max(safe.y + 62f, tV.y - 34f + bob));
            GUI.DrawTexture(new Rect(pin.x - 13f, pin.y - 13f, 26f, 26f), _texDiamond);
            DrawBeaconPill(new Vector2(pin.x, pin.y - 26f), _targetBeaconLabel, $"{distMeters:F1} m", safe);
        }
        else
        {
            Vector2 center = safe.center;
            Vector2 edgeDir = (tV - center);
            if (edgeDir.sqrMagnitude < 1f) edgeDir = Vector2.right;
            edgeDir.Normalize();

            float marginX = Mathf.Min(safe.width * 0.40f, safe.width * 0.5f - 82f);
            float marginY = Mathf.Min(safe.height * 0.36f, safe.height * 0.5f - 78f);
            float tx = Mathf.Abs(edgeDir.x) > 0.001f ? marginX / Mathf.Abs(edgeDir.x) : float.MaxValue;
            float ty = Mathf.Abs(edgeDir.y) > 0.001f ? marginY / Mathf.Abs(edgeDir.y) : float.MaxValue;
            float k = Mathf.Min(tx, ty);
            Vector2 anchor = center + edgeDir * k;

            float angleDeg = Mathf.Atan2(edgeDir.y, edgeDir.x) * Mathf.Rad2Deg;
            Matrix4x4 saveRot = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, anchor);
            GUI.DrawTexture(new Rect(anchor.x - 16f, anchor.y - 16f, 32f, 32f), _texArrowTex);
            GUI.matrix = saveRot;

            Vector2 pillPos = anchor - edgeDir * 30f;
            DrawBeaconPill(pillPos, _targetBeaconLabel, $"{distMeters:F1} m", safe);
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void DrawBeaconPill(Vector2 center, string title, string distTxt, Rect safe)
    {
        string text = string.IsNullOrEmpty(title) ? distTxt : $"{title}";
        float w = Mathf.Clamp(text.Length * 7.2f + 22f, 92f, Mathf.Min(220f, safe.width - 24f));
        float h = 34f;
        float x = Mathf.Clamp(center.x - w * 0.5f, safe.x + 12f, safe.xMax - w - 12f);
        float y = Mathf.Clamp(center.y - h * 0.5f, safe.y + 12f, safe.yMax - h - 12f);
        Rect r = new Rect(x, y, w, h);
        GUI.DrawTexture(r, _texPillBorder);
        GUI.DrawTexture(new Rect(r.x + 1.2f, r.y + 1.2f, r.width - 2.4f, r.height - 2.4f), _texPillBg);
        GUI.Label(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 16f), text, _beaconTitleStyle);
        GUI.Label(new Rect(r.x + 4f, r.y + 16f, r.width - 8f, 15f), distTxt, _beaconDistStyle);
    }

    private void BuildTextures()
    {
        _texDotGold = MakeCircle(20, new Color(1f, 0.86f, 0.36f, 1f), new Color(1f, 0.62f, 0.14f, 0.35f));
        _texDotCyan = MakeCircle(20, new Color(0.38f, 0.92f, 1f, 1f), new Color(0.14f, 0.64f, 0.92f, 0.35f));
        _texDiamond = MakeDiamond(40, new Color(1f, 0.86f, 0.34f, 1f), new Color(0.18f, 0.12f, 0.04f, 0.95f));
        _texArrowTex = MakeArrow(48, new Color(1f, 0.86f, 0.34f, 1f), new Color(0.14f, 0.10f, 0.03f, 0.95f));
        _texPillBg = MakeSolid(new Color(0.055f, 0.072f, 0.130f, 0.90f));
        _texPillBorder = MakeSolid(new Color(0.95f, 0.78f, 0.36f, 0.95f));
    }

    private void InitStyles()
    {
        if (_beaconTitleStyle != null) return;
        _beaconTitleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.92f, 0.58f, 1f) }
        };
        _beaconDistStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.56f, 0.92f, 1f, 1f) }
        };
    }

    private static Texture2D MakeSolid(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static Texture2D MakeCircle(int sz, Color core, Color halo)
    {
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                if (d > 1f) t.SetPixel(x, y, Color.clear);
                else if (d < 0.52f) t.SetPixel(x, y, core);
                else t.SetPixel(x, y, new Color(halo.r, halo.g, halo.b, halo.a * (1f - (d - 0.52f) / 0.48f)));
            }
        t.Apply();
        return t;
    }

    private static Texture2D MakeDiamond(int sz, Color fill, Color border)
    {
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float md = (Mathf.Abs(x - c) + Mathf.Abs(y - c)) / c;
                if (md > 0.94f) t.SetPixel(x, y, Color.clear);
                else if (md > 0.72f) t.SetPixel(x, y, border);
                else t.SetPixel(x, y, fill);
            }
        t.Apply();
        return t;
    }

    private static Texture2D MakeArrow(int sz, Color fill, Color border)
    {
        // Points strictly RIGHT (+X), rotated dynamically via GUIUtility.RotateAroundPivot
        Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float u = x / (float)(sz - 1);
                float v = (y / (float)(sz - 1)) - 0.5f;
                float halfH = (1f - u) * 0.52f;
                bool insideOuter = u >= 0.14f && u <= 0.94f && Mathf.Abs(v) <= halfH && !(u < 0.34f && Mathf.Abs(v) < 0.14f * (0.34f - u) / 0.20f);
                bool insideInner = u >= 0.22f && u <= 0.84f && Mathf.Abs(v) <= (0.86f - u) * 0.44f && !(u < 0.38f && Mathf.Abs(v) < 0.10f);
                if (insideInner) t.SetPixel(x, y, fill);
                else if (insideOuter) t.SetPixel(x, y, border);
                else t.SetPixel(x, y, Color.clear);
            }
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
