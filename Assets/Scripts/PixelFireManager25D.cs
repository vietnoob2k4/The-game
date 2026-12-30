using UnityEngine;

/// <summary>
/// Automatically discovers and animates ALL torches, braziers, bonfires, campfires, and fireplaces
/// across every map in Fantasia Chronicles when the game starts and whenever the player enters a new zone.
/// Zero manual scene wiring required — attaches PixelFireAnimator25D with matching pixel-art flame theme
/// (Warm orange-gold, Spectral Soul Cyan for Skeleton maps, or Sacred Emerald for Amazon Pyramid).
/// </summary>
[DisallowMultipleComponent]
public class PixelFireManager25D : MonoBehaviour
{
    public static PixelFireManager25D Instance { get; private set; }

    private ZoneTransitionManager25D _zoneMgr;
    private float _nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureExists()
    {
        if (Instance != null) return;
        GameObject sys = GameObject.Find("GameSystemRoot");
        if (sys != null)
        {
            if (sys.GetComponent<PixelFireManager25D>() == null)
                sys.AddComponent<PixelFireManager25D>();
            return;
        }
        GameObject go = new GameObject("PixelFireManager25D");
        DontDestroyOnLoad(go);
        go.AddComponent<PixelFireManager25D>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        _zoneMgr = FindAnyObjectByType<ZoneTransitionManager25D>();
        if (_zoneMgr != null)
            _zoneMgr.OnZoneEntered += HandleZoneEntered;
        ScanActiveZone();
    }

    private void OnDestroy()
    {
        if (_zoneMgr != null)
            _zoneMgr.OnZoneEntered -= HandleZoneEntered;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // Periodic lightweight catch-up scan in case a procedural map generated lazily after Awake
        if (Time.time >= _nextScanTime)
        {
            _nextScanTime = Time.time + 1.5f;
            ScanActiveZone();
        }
    }

    private void HandleZoneEntered(ZoneTransitionManager25D.ActiveZone zone)
    {
        ScanActiveZone();
    }

    public void ScanActiveZone()
    {
        Transform activeRoot = null;
        if (_zoneMgr != null) activeRoot = _zoneMgr.CurrentPlayerZoneRoot;

        if (activeRoot != null)
        {
            AttachFiresUnder(activeRoot);
        }
        else
        {
            SpriteRenderer[] all = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                TryAttachToRenderer(all[i], null);
        }
    }

    private static void AttachFiresUnder(Transform root)
    {
        if (root == null) return;
        string rootLow = root.name.ToLowerInvariant();
        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(false);
        for (int i = 0; i < renderers.Length; i++)
            TryAttachToRenderer(renderers[i], rootLow);
    }

    private static void TryAttachToRenderer(SpriteRenderer sr, string rootNameLow)
    {
        if (sr == null || sr.sprite == null) return;
        string goLow = sr.gameObject.name.ToLowerInvariant();
        // Skip internal fire child layers or trap jets
        if (goLow.StartsWith("_pixel") || goLow.StartsWith("trap_")) return;
        if (sr.GetComponent<PixelFireAnimator25D>() != null) return;

        string spLow = sr.sprite.name.ToLowerInvariant();
        bool isBrazier = goLow.Contains("brazier") || spLow.Contains("brazier");
        bool isTorch = goLow.Contains("torch") || spLow.Contains("torch");
        bool isBonfire = goLow.Contains("bonfire") || goLow.Contains("campfire") || spLow.Contains("campfire") || spLow.Contains("bonfire");
        bool isFireplace = goLow.Contains("fireplace") || spLow.Contains("fireplace");

        if (!isBrazier && !isTorch && !isBonfire && !isFireplace) return;

        // Determine matching pixel flame palette
        PixelFireAnimator25D.FireTheme theme = PixelFireAnimator25D.FireTheme.Warm;
        if (goLow.Contains("soul") || spLow.Contains("skeleton_brazier") || spLow.Contains("skel_brazier")
            || (rootNameLow != null && rootNameLow.Contains("skeleton")))
        {
            theme = PixelFireAnimator25D.FireTheme.SoulCyan;
        }
        else if (goLow.Contains("emerald") || spLow.Contains("amz_brazier")
            || (rootNameLow != null && rootNameLow.Contains("amazonpyramid")))
        {
            theme = PixelFireAnimator25D.FireTheme.Emerald;
        }

        PixelFireAnimator25D anim = sr.gameObject.AddComponent<PixelFireAnimator25D>();
        Bounds sb = sr.sprite.bounds;
        if (isBonfire)
        {
            anim.Configure(theme, 1.38f, new Vector2(sb.center.x, sb.min.y + sb.size.y * 0.36f), 5);
        }
        else if (isFireplace)
        {
            anim.Configure(theme, 0.72f, new Vector2(sb.center.x, sb.min.y + sb.size.y * 0.28f), 3);
        }
        else if (isTorch)
        {
            anim.Configure(theme, 0.92f, new Vector2(sb.center.x, sb.min.y + sb.size.y * 0.66f), 3);
        }
        else
        {
            // Braziers (Castle, Arena, Desert, Pyramid, Skeleton, Amazon, Demon, Dragon, Minotaur, Centaur)
            anim.Configure(theme, 1.05f, new Vector2(sb.center.x, sb.min.y + sb.size.y * 0.60f), 4);
        }
    }
}
