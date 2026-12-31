using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Automatically fades foreground obstacles (buildings, trees, roofs, tents, pyramids, rocks,
/// pillars, gate arches, walls, etc.) whenever they are rendered in front of and overlap
/// the player, enemies/monsters, or companions on screen.
///
/// Auto-spawns at runtime via RuntimeInitializeOnLoadMethod so no scene edits are required.
/// </summary>
[DisallowMultipleComponent]
public class SpriteOcclusionFader25D : MonoBehaviour
{
    public static SpriteOcclusionFader25D Instance { get; private set; }

    [Header("Opacity Settings")]
    [SerializeField, Range(0.10f, 0.85f)] private float occludedAlpha = 0.36f;
    [SerializeField, Min(0.5f)] private float fadeOutSpeed = 5.5f;
    [SerializeField, Min(0.5f)] private float fadeInSpeed = 3.8f;

    [Header("Protected Targets")]
    [SerializeField] private bool protectPlayer = true;
    [SerializeField] private bool protectEnemies = true;
    [SerializeField] private bool protectCompanions = true;

    [Header("Detection Tuning")]
    [SerializeField, Min(0.1f)] private float cacheRefreshInterval = 0.50f;
    [SerializeField] private int minObstacleSortingOrder = -4999;
    [SerializeField, Range(0f, 0.4f)] private float subjectInsetX = 0.22f;
    [SerializeField, Range(0f, 0.4f)] private float subjectInsetTop = 0.14f;
    [SerializeField, Range(0f, 0.3f)] private float subjectInsetBottom = 0.06f;
    [SerializeField, Min(0.05f)] private float minObstacleSpan = 0.30f;

    private struct CamRect
    {
        public float minX, maxX, minY, maxY;
        public bool Overlaps(CamRect o)
        {
            return maxX > o.minX && minX < o.maxX && maxY > o.minY && minY < o.maxY;
        }
    }

    private struct SubjectEntry
    {
        public SpriteRenderer renderer;
        public WolfEnemy25D enemy; // optional alive-check guard
    }

    private struct VisibleOccluder
    {
        public SpriteRenderer renderer;
        public CamRect rect;
        public int sortingLayerID;
        public int sortingOrder;
    }

    private Camera _cam;
    private PlayerMover25D _player;
    private Transform _activeRoot;
    private float _refreshTimer;

    private readonly List<Transform> _scanRoots = new List<Transform>(8);
    private readonly List<SubjectEntry> _subjects = new List<SubjectEntry>(32);
    private readonly List<SpriteRenderer> _occluders = new List<SpriteRenderer>(256);
    private readonly List<VisibleOccluder> _visibleOccluders = new List<VisibleOccluder>(128);
    private readonly HashSet<SpriteRenderer> _excludedRenderers = new HashSet<SpriteRenderer>();
    private readonly HashSet<SpriteRenderer> _currentlyBlocking = new HashSet<SpriteRenderer>();
    private readonly Dictionary<SpriteRenderer, float> _baseAlpha = new Dictionary<SpriteRenderer, float>(32);
    private readonly List<SpriteRenderer> _keyBuffer = new List<SpriteRenderer>(32);
    private readonly List<SpriteRenderer> _removeBuffer = new List<SpriteRenderer>(16);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        SpriteOcclusionFader25D existing = FindAnyObjectByType<SpriteOcclusionFader25D>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            return;
        }

        GameObject go = new GameObject("SpriteOcclusionFader25D");
        go.AddComponent<SpriteOcclusionFader25D>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _cam = Camera.main;
        _player = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        RebuildCache();
    }

    private void OnDisable()
    {
        RestoreAllImmediate();
    }

    private void OnDestroy()
    {
        RestoreAllImmediate();
        if (Instance == this) Instance = null;
    }

    private void LateUpdate()
    {
        if (GameTitleMenu25D.IsOverlayOpen) return;

        if (_cam == null) _cam = Camera.main;
        if (_player == null) _player = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_cam == null || _player == null) return;

        Transform root = _player.transform.root;
        _refreshTimer -= Time.unscaledDeltaTime;
        if (root != _activeRoot)
        {
            if (!ModernCityWorld25D.AreConnectedCityRoots(root, _activeRoot))
            {
                RestoreAllImmediate();
            }
            _activeRoot = root;
            RebuildCache();
        }
        else if (_refreshTimer <= 0f)
        {
            RebuildCache();
        }

        UpdateOcclusion(Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime);
    }

    private void RebuildCache()
    {
        _refreshTimer = cacheRefreshInterval;
        _subjects.Clear();
        _occluders.Clear();
        _excludedRenderers.Clear();

        if (_player == null) return;
        _activeRoot = _player.transform.root;
        if (_activeRoot == null) return;

        _scanRoots.Clear();
        if (ModernCityWorld25D.IsConnectedCityRoot(_activeRoot))
        {
            ModernCityWorld25D.GetConnectedRoots(_scanRoots);
        }
        if (_scanRoots.Count == 0)
        {
            _scanRoots.Add(_activeRoot);
        }

        // 1. Identify all character/NPC/enemy/companion/vehicle hierarchies so we NEVER fade characters or weapons/VFX.
        for (int rIdx = 0; rIdx < _scanRoots.Count; rIdx++)
        {
            Transform scanRoot = _scanRoots[rIdx];
            if (scanRoot == null) continue;
            MonoBehaviour[] behaviours = scanRoot.GetComponentsInChildren<MonoBehaviour>(false);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour mb = behaviours[i];
                if (mb == null) continue;

                if (mb is PlayerMover25D pm)
                {
                    ExcludeHierarchy(pm.transform);
                    if (protectPlayer)
                    {
                        SpriteRenderer psr = pm.GetComponentInChildren<SpriteRenderer>();
                        if (psr != null) _subjects.Add(new SubjectEntry { renderer = psr });
                    }
                }
                else if (mb is WolfEnemy25D wolf)
                {
                    ExcludeHierarchy(wolf.transform);
                    if (protectEnemies)
                    {
                        SpriteRenderer wsr = wolf.GetComponentInChildren<SpriteRenderer>();
                        if (wsr != null) _subjects.Add(new SubjectEntry { renderer = wsr, enemy = wolf });
                    }
                }
                else if (mb is ArenaGladiatorDuelist25D duelist)
                {
                    ExcludeHierarchy(duelist.transform);
                    if (protectEnemies)
                    {
                        SpriteRenderer dsr = duelist.GetComponentInChildren<SpriteRenderer>();
                        if (dsr != null) _subjects.Add(new SubjectEntry { renderer = dsr });
                    }
                }
                else if (mb is CompanionNPC25D comp)
                {
                    ExcludeHierarchy(comp.transform);
                    if (protectCompanions)
                    {
                        SpriteRenderer csr = comp.GetComponentInChildren<SpriteRenderer>();
                        if (csr != null) _subjects.Add(new SubjectEntry { renderer = csr });
                    }
                }
                else if (mb is FollowNPC25D follower)
                {
                    ExcludeHierarchy(follower.transform);
                    if (protectCompanions)
                    {
                        SpriteRenderer fsr = follower.GetComponentInChildren<SpriteRenderer>();
                        if (fsr != null) _subjects.Add(new SubjectEntry { renderer = fsr });
                    }
                }
                else
                {
                    string typeName = mb.GetType().Name;
                    if (typeName.EndsWith("NPC25D") || typeName.EndsWith("Enemy25D") ||
                        typeName.EndsWith("Duelist25D") || typeName == "MotorcycleRide25D" ||
                        typeName == "CarRide25D")
                    {
                        ExcludeHierarchy(mb.transform);
                    }
                }
            }
        }

        // Fallback if Player is not parented under _activeRoot for any reason
        if (protectPlayer && _player.transform.root != _activeRoot)
        {
            ExcludeHierarchy(_player.transform);
            SpriteRenderer psr = _player.GetComponentInChildren<SpriteRenderer>();
            if (psr != null) _subjects.Add(new SubjectEntry { renderer = psr });
        }

        // 2. Collect all potential foreground obstacle SpriteRenderers inside the active zone(s).
        for (int rIdx = 0; rIdx < _scanRoots.Count; rIdx++)
        {
            Transform scanRoot = _scanRoots[rIdx];
            if (scanRoot == null) continue;
            SpriteRenderer[] allRenderers = scanRoot.GetComponentsInChildren<SpriteRenderer>(false);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                SpriteRenderer sr = allRenderers[i];
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                if (sr.sortingOrder < minObstacleSortingOrder) continue;
                if (_excludedRenderers.Contains(sr)) continue;
                if (IsNonObstacleHierarchy(sr.transform, scanRoot)) continue;
                if (IsNonObstacleName(sr.name)) continue;

                _occluders.Add(sr);
            }
        }
    }

    private void ExcludeHierarchy(Transform root)
    {
        SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srs.Length; i++)
        {
            if (srs[i] != null) _excludedRenderers.Add(srs[i]);
        }
    }

    private static bool IsNonObstacleHierarchy(Transform tf, Transform stopRoot)
    {
        Transform cur = tf.parent;
        while (cur != null && cur != stopRoot)
        {
            string n = cur.name;
            if (n == "Terrain" || n == "Floor" || n == "Ground" || n == "Water" || n == "FloorTiles")
                return true;
            cur = cur.parent;
        }
        return false;
    }

    private static bool IsNonObstacleName(string objName)
    {
        if (string.IsNullOrEmpty(objName)) return false;
        string n = objName.ToLowerInvariant();
        return n.Contains("shadow") || n.Contains("rug") || n.Contains("carpet") ||
               n.Contains("petal") || n.Contains("snowflake") || n.Contains("raindrop") ||
               n.Contains("sparkle") || n.Contains("ember") || n.Contains("slashvfx") ||
               n.Contains("heldweapon") || n.Contains("_vfx") || n.Contains("thresholdstep");
    }

    private void UpdateOcclusion(float dt)
    {
        _currentlyBlocking.Clear();
        _visibleOccluders.Clear();

        Transform camTf = _cam.transform;
        Vector3 camPos = camTf.position;
        Vector3 camRight = camTf.right;
        Vector3 camUp = camTf.up;

        float halfH = _cam.orthographic ? _cam.orthographicSize : 8f;
        float halfW = halfH * _cam.aspect;
        CamRect viewRect = new CamRect
        {
            minX = -halfW - 0.5f,
            maxX = halfW + 0.5f,
            minY = -halfH - 0.5f,
            maxY = halfH + 0.5f
        };

        // Precompute camera-space rects once for on-screen occluders only.
        for (int i = 0; i < _occluders.Count; i++)
        {
            SpriteRenderer sr = _occluders[i];
            if (sr == null || !sr.enabled || !sr.gameObject.activeInHierarchy || sr.sprite == null) continue;

            CamRect r = ComputeCamRect(sr, camPos, camRight, camUp);
            if (!r.Overlaps(viewRect)) continue;
            if ((r.maxX - r.minX) < minObstacleSpan && (r.maxY - r.minY) < minObstacleSpan) continue;

            _visibleOccluders.Add(new VisibleOccluder
            {
                renderer = sr,
                rect = r,
                sortingLayerID = sr.sortingLayerID,
                sortingOrder = sr.sortingOrder
            });
        }

        // Test every visible protected subject (player, monsters, companions) against foreground occluders.
        for (int s = 0; s < _subjects.Count; s++)
        {
            SubjectEntry sub = _subjects[s];
            SpriteRenderer ssr = sub.renderer;
            if (ssr == null || !ssr.enabled || !ssr.gameObject.activeInHierarchy || ssr.sprite == null) continue;
            if (sub.enemy != null && !sub.enemy.IsAlive) continue;

            CamRect srRect = ComputeCamRect(ssr, camPos, camRight, camUp);
            if (!srRect.Overlaps(viewRect)) continue;

            float sw = srRect.maxX - srRect.minX;
            float sh = srRect.maxY - srRect.minY;
            CamRect bodyRect = new CamRect
            {
                minX = srRect.minX + sw * subjectInsetX,
                maxX = srRect.maxX - sw * subjectInsetX,
                minY = srRect.minY + sh * subjectInsetBottom,
                maxY = srRect.maxY - sh * subjectInsetTop
            };

            int subLayer = ssr.sortingLayerID;
            int subOrder = ssr.sortingOrder;

            for (int o = 0; o < _visibleOccluders.Count; o++)
            {
                VisibleOccluder occ = _visibleOccluders[o];
                if (occ.sortingLayerID != subLayer) continue;
                if (occ.sortingOrder <= subOrder) continue;
                if (occ.rect.Overlaps(bodyRect))
                {
                    _currentlyBlocking.Add(occ.renderer);
                }
            }
        }

        // Fade down all currently blocking obstacles smoothly while preserving their RGB color.
        foreach (SpriteRenderer sr in _currentlyBlocking)
        {
            if (sr == null) continue;
            if (!_baseAlpha.TryGetValue(sr, out float origA))
            {
                origA = sr.color.a;
                _baseAlpha[sr] = origA;
            }
            float targetA = Mathf.Min(origA, occludedAlpha);
            Color c = sr.color;
            c.a = Mathf.MoveTowards(c.a, targetA, fadeOutSpeed * dt);
            sr.color = c;
        }

        // Fade back up any obstacle that is no longer blocking any subject, and forget once restored.
        if (_baseAlpha.Count > 0)
        {
            _keyBuffer.Clear();
            _removeBuffer.Clear();
            foreach (KeyValuePair<SpriteRenderer, float> kv in _baseAlpha)
            {
                _keyBuffer.Add(kv.Key);
            }

            for (int i = 0; i < _keyBuffer.Count; i++)
            {
                SpriteRenderer sr = _keyBuffer[i];
                if (sr == null)
                {
                    _removeBuffer.Add(sr);
                    continue;
                }
                if (_currentlyBlocking.Contains(sr)) continue;

                float origA = _baseAlpha[sr];
                Color c = sr.color;
                c.a = Mathf.MoveTowards(c.a, origA, fadeInSpeed * dt);
                if (Mathf.Abs(c.a - origA) <= 0.005f)
                {
                    c.a = origA;
                    sr.color = c;
                    _removeBuffer.Add(sr);
                }
                else
                {
                    sr.color = c;
                }
            }

            for (int i = 0; i < _removeBuffer.Count; i++)
            {
                _baseAlpha.Remove(_removeBuffer[i]);
            }
        }
    }

    private void RestoreAllImmediate()
    {
        if (_baseAlpha.Count == 0) return;
        foreach (KeyValuePair<SpriteRenderer, float> kv in _baseAlpha)
        {
            if (kv.Key == null) continue;
            Color c = kv.Key.color;
            c.a = kv.Value;
            kv.Key.color = c;
        }
        _baseAlpha.Clear();
        _currentlyBlocking.Clear();
    }

    private static CamRect ComputeCamRect(SpriteRenderer sr, Vector3 camPos, Vector3 camRight, Vector3 camUp)
    {
        Bounds sb = sr.sprite.bounds;
        float minLX = sr.flipX ? -sb.max.x : sb.min.x;
        float maxLX = sr.flipX ? -sb.min.x : sb.max.x;
        float minLY = sr.flipY ? -sb.max.y : sb.min.y;
        float maxLY = sr.flipY ? -sb.min.y : sb.max.y;

        Transform tf = sr.transform;
        Vector3 p0 = tf.TransformPoint(new Vector3(minLX, minLY, 0f)) - camPos;
        Vector3 p1 = tf.TransformPoint(new Vector3(maxLX, minLY, 0f)) - camPos;
        Vector3 p2 = tf.TransformPoint(new Vector3(minLX, maxLY, 0f)) - camPos;
        Vector3 p3 = tf.TransformPoint(new Vector3(maxLX, maxLY, 0f)) - camPos;

        float x0 = Vector3.Dot(p0, camRight); float y0 = Vector3.Dot(p0, camUp);
        float x1 = Vector3.Dot(p1, camRight); float y1 = Vector3.Dot(p1, camUp);
        float x2 = Vector3.Dot(p2, camRight); float y2 = Vector3.Dot(p2, camUp);
        float x3 = Vector3.Dot(p3, camRight); float y3 = Vector3.Dot(p3, camUp);

        return new CamRect
        {
            minX = Mathf.Min(Mathf.Min(x0, x1), Mathf.Min(x2, x3)),
            maxX = Mathf.Max(Mathf.Max(x0, x1), Mathf.Max(x2, x3)),
            minY = Mathf.Min(Mathf.Min(y0, y1), Mathf.Min(y2, y3)),
            maxY = Mathf.Max(Mathf.Max(y0, y1), Mathf.Max(y2, y3))
        };
    }
}
