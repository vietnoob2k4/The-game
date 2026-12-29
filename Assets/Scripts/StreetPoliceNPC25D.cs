using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Patrolling Vietnamese neighborhood police officer NPC for each outdoor
/// ModularCityMap25D district (Street, Neighborhood, GymStreet, Park, EastStreet).
/// Uses Assets/Resources/CityStreet/PoliceOfficer_WalkSheet.png (8x4: SW, SE, NE, NW).
/// </summary>
[DisallowMultipleComponent]
public class StreetPoliceNPC25D : MonoBehaviour
{
    public const string DefaultSheetPath = "CityStreet/PoliceOfficer_WalkSheet";

    [SerializeField] private string npcName = "Cảnh sát khu vực";
    [SerializeField] private string resourceSheetPath = DefaultSheetPath;
    [SerializeField] private string[] dialogueLines =
    {
        "Chào bạn! Tôi đang tuần tra giữ gìn an ninh trật tự khu phố.",
        "Đi qua đường nhớ chú ý vạch kẻ và đèn tín hiệu giao thông nhé!"
    };
    [SerializeField] private ModularCityMap25D cityMap;
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private float patrolGridY = 6.2f;
    [SerializeField] private float patrolMinGridX = 6.0f;
    [SerializeField] private float patrolMaxGridX = 24.0f;
    [SerializeField] private float moveSpeed = 1.05f;
    [SerializeField] private float endPauseDuration = 1.8f;
    [SerializeField] private float npcScale = 1.00f;
    [SerializeField] private float fps = 8.5f;
    [SerializeField] private float sortScale = 100f;

    private SpriteRenderer _sr;
    private Transform _playerTransform;
    private GameHUD25D _hud;
    private Sprite[][] _walkFrames; // 0=SW, 1=SE, 2=NE, 3=NW
    private readonly List<Sprite> _createdSprites = new List<Sprite>();

    private bool _movingRight = true;
    private float _pauseTimer;
    private float _animTime;
    private int _facing = 1; // SE default
    private int _lineIdx;

    public string NpcName => npcName;

    public void Initialize(
        string displayName,
        string[] lines,
        ModularCityMap25D map,
        Material mat,
        float minGridX,
        float maxGridX,
        float gridY,
        bool startMovingRight = true,
        float scale = 1.00f)
    {
        npcName = displayName;
        resourceSheetPath = DefaultSheetPath;
        if (lines != null && lines.Length > 0) dialogueLines = lines;
        cityMap = map;
        spriteMaterial = mat;
        patrolMinGridX = Mathf.Min(minGridX, maxGridX);
        patrolMaxGridX = Mathf.Max(minGridX, maxGridX);
        patrolGridY = gridY;
        _movingRight = startMovingRight;
        npcScale = scale;

        ResolveRefs();
        EnsureSprites();
        EnsureRenderer();
        _facing = _movingRight ? 1 : 0;
        ApplyFrame(0);
        UpdateDepthSort();
    }

    private void Awake()
    {
        _lineIdx = 0;
        _pauseTimer = 0.6f;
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
        if (cityMap == null) cityMap = GetComponentInParent<ModularCityMap25D>();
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
        if (!gameObject.activeInHierarchy || cityMap == null) return;

        bool sameParent = _playerTransform != null &&
                          (_playerTransform.parent == transform.parent || _playerTransform.root == transform.root);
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

        if (sameParent && dist <= 1.45f)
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

        if (_pauseTimer > 0f)
        {
            _pauseTimer -= Time.deltaTime;
            ApplyFrame(0);
            return;
        }

        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
        float targetGx = _movingRight ? patrolMaxGridX : patrolMinGridX;
        Vector2 target = cityMap.GridToLocal(targetGx, patrolGridY);
        Vector2 diff = target - cur;

        if (diff.sqrMagnitude <= 0.03f)
        {
            _movingRight = !_movingRight;
            _pauseTimer = endPauseDuration;
            ApplyFrame(0);
            return;
        }

        Vector2 dir = diff.normalized;
        float step = Mathf.Min(diff.magnitude, moveSpeed * Time.deltaTime);
        Vector2 next = cur + dir * step;

        if (!cityMap.IsWalkableLocal(next))
        {
            _movingRight = !_movingRight;
            _pauseTimer = endPauseDuration * 0.6f;
            ApplyFrame(0);
            return;
        }

        transform.localPosition = new Vector3(next.x, next.y, 0f);
        FaceVector(dir);
        _animTime += Time.deltaTime;
        int idx = _walkFrames != null ? Mathf.FloorToInt(_animTime * fps) % 8 : 0;
        ApplyFrame(idx);
    }

    private void OpenChat()
    {
        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(_hud);
        Sprite portrait = _walkFrames != null ? _walkFrames[1][0] : (_sr != null ? _sr.sprite : null);
        string line = dialogueLines != null && dialogueLines.Length > 0
            ? dialogueLines[_lineIdx % dialogueLines.Length]
            : "Chào bạn! Tôi đang tuần tra khu phố.";
        _lineIdx++;
        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Hỏi thêm", () =>
            {
                if (dialogueLines != null && dialogueLines.Length > 0)
                {
                    drawer.SetMessage(dialogueLines[_lineIdx % dialogueLines.Length]);
                    _lineIdx++;
                }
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
