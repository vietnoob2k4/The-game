using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Strolling medieval townsfolk NPC inside Fantasia Capital City using the user's
/// 4-direction male and female villager walk sheets (row order SW, SE, NE, NW).
/// </summary>
[DisallowMultipleComponent]
public class CityStrollerNPC25D : MonoBehaviour
{
    [SerializeField] private string npcName = "Người dân kinh thành";
    [SerializeField] private string resourceSheetPath = "FantasiaCity/CityVillager_Male_WalkSheet";
    [SerializeField] private string[] dialogueLines =
    {
        "Chào lữ khách! Kinh thành hôm nay nhộn nhịp lắm.",
        "Nghe nói ở ngã tư phía tây vừa có thương nhân ngựa mới đến đấy!"
    };
    [SerializeField] private FantasiaCityMap25D cityMap;
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private float moveSpeed = 0.68f;
    [SerializeField] private float wanderRadius = 2.6f;
    [SerializeField] private float npcScale = 0.48f;
    [SerializeField] private float fps = 8f;
    [SerializeField] private float sortScale = 100f;

    private SpriteRenderer _sr;
    private Transform _playerTransform;
    private GameHUD25D _hud;
    private Sprite[][] _walkFrames; // 0=SW, 1=SE, 2=NE, 3=NW
    private readonly List<Sprite> _createdSprites = new List<Sprite>();

    private Vector2 _homeLocal;
    private Vector2 _targetLocal;
    private float _pauseTimer;
    private float _animTime;
    private int _facing = 1;
    private int _lineIdx;

    public string NpcName => npcName;

    public void Initialize(string displayName, string sheetPath, string[] lines, FantasiaCityMap25D map, Material mat, float scale = 0.48f)
    {
        npcName = displayName;
        resourceSheetPath = sheetPath;
        if (lines != null && lines.Length > 0) dialogueLines = lines;
        cityMap = map;
        spriteMaterial = mat;
        npcScale = scale;

        _homeLocal = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _targetLocal = _homeLocal;
        ResolveRefs();
        EnsureSprites();
        EnsureRenderer();
        ApplyFrame(0);
        UpdateDepthSort();
    }

    private void Awake()
    {
        _homeLocal = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _targetLocal = _homeLocal;
        _pauseTimer = Random.Range(0.8f, 2.6f);
        _lineIdx = Random.Range(0, dialogueLines != null ? Mathf.Max(1, dialogueLines.Length) : 1);
        ResolveRefs();
        EnsureSprites();
        EnsureRenderer();
        ApplyFrame(0);
        UpdateDepthSort();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < _createdSprites.Count; i++)
            if (_createdSprites[i] != null) Destroy(_createdSprites[i]);
        _createdSprites.Clear();
    }

    private void ResolveRefs()
    {
        if (cityMap == null) cityMap = GetComponentInParent<FantasiaCityMap25D>();
        if (_playerTransform == null)
        {
            PlayerMover25D m = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
            if (m != null) _playerTransform = m.transform;
        }
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void EnsureSprites()
    {
        if (_walkFrames != null || string.IsNullOrEmpty(resourceSheetPath)) return;
        Texture2D tex = Resources.Load<Texture2D>(resourceSheetPath);
        if (tex == null) return;
        tex.filterMode = FilterMode.Bilinear;
        int cw = tex.width / 8;
        int ch = tex.height / 4;
        _walkFrames = new Sprite[4][];
        for (int r = 0; r < 4; r++)
        {
            int ry = tex.height - (r + 1) * ch;
            _walkFrames[r] = new Sprite[8];
            for (int c = 0; c < 8; c++)
            {
                Sprite sp = Sprite.Create(tex, new Rect(c * cw, ry, cw, ch), new Vector2(0.5f, 14f / 189f), 100f);
                _createdSprites.Add(sp);
                _walkFrames[r][c] = sp;
            }
        }
    }

    private void EnsureRenderer()
    {
        if (_sr == null)
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
        }
        if (spriteMaterial != null) _sr.sharedMaterial = spriteMaterial;
        transform.localScale = Vector3.one * npcScale;
    }

    private void Update()
    {
        ResolveRefs();
        UpdateDepthSort();
        if (!gameObject.activeInHierarchy) return;

        bool sameParent = _playerTransform != null && (_playerTransform.parent == transform.parent || _playerTransform.root == transform.root);
        float dist = 999f;
        Vector2 toPlayer = Vector2.zero;
        if (sameParent)
        {
            toPlayer = new Vector2(_playerTransform.localPosition.x - transform.localPosition.x,
                                   _playerTransform.localPosition.y - transform.localPosition.y);
            dist = toPlayer.magnitude;
        }

        NPCDrawer25D drawer = NPCDrawer25D.Instance;
        bool drawerOpen = drawer != null && drawer.IsOwner(this);

        if (sameParent && dist <= 1.35f)
        {
            FaceVector(toPlayer);
            ApplyFrame(0);
            if (!drawerOpen && (_hud == null || !_hud.IsAnyPanelOpen))
            {
                InteractionMenu25D.EnsureInstance(_hud).Register(this, npcName, OpenChat);
            }
            return;
        }
        if (drawerOpen) drawer.Close(this);

        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 diff = _targetLocal - cur;
        if (diff.sqrMagnitude <= 0.04f)
        {
            _pauseTimer -= Time.deltaTime;
            ApplyFrame(0);
            if (_pauseTimer <= 0f)
            {
                PickWanderTarget();
                _pauseTimer = Random.Range(1.8f, 4.0f);
            }
            return;
        }

        Vector2 dir = diff.normalized;
        Vector2 next = cur + dir * (moveSpeed * Time.deltaTime);
        if (cityMap != null && !cityMap.IsWalkableLocal(next))
        {
            PickWanderTarget();
            _pauseTimer = 1.0f;
            ApplyFrame(0);
            return;
        }

        transform.localPosition = new Vector3(next.x, next.y, 0f);
        FaceVector(dir);
        _animTime += Time.deltaTime;
        int idx = _walkFrames != null ? Mathf.FloorToInt(_animTime * fps) % 8 : 0;
        ApplyFrame(idx);
    }

    private void PickWanderTarget()
    {
        for (int i = 0; i < 12; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float rad = Random.Range(0.5f, wanderRadius);
            Vector2 cand = _homeLocal + new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.55f);
            if (cityMap == null || cityMap.IsWalkableLocal(cand))
            {
                _targetLocal = cand;
                return;
            }
        }
    }

    private void OpenChat()
    {
        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(_hud);
        Sprite portrait = _walkFrames != null ? _walkFrames[1][0] : (_sr != null ? _sr.sprite : null);
        string line = dialogueLines != null && dialogueLines.Length > 0 ? dialogueLines[_lineIdx % dialogueLines.Length] : "Chào bạn!";
        _lineIdx++;
        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Trò chuyện tiếp", () =>
            {
                drawer.SetMessage(dialogueLines[_lineIdx % dialogueLines.Length]);
                _lineIdx++;
            }, primary: true),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };
        drawer.Open(this, npcName, line, portrait, actions);
    }

    private void FaceVector(Vector2 d)
    {
        if (d.sqrMagnitude < 0.0001f) return;
        if (d.y >= 0f) _facing = d.x >= 0f ? 2 : 3;
        else _facing = d.x >= 0f ? 1 : 0;
    }

    private void ApplyFrame(int frameIdx)
    {
        if (_sr == null || _walkFrames == null) return;
        Sprite s = _walkFrames[Mathf.Clamp(_facing, 0, 3)][Mathf.Abs(frameIdx) % 8];
        if (s != null && _sr.sprite != s) _sr.sprite = s;
    }

    public void UpdateDepthSort()
    {
        if (_sr != null) _sr.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
    }
}
