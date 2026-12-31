using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ranged Elf Archer Guard ("Thủ Vệ Cung Thủ Elf") stationed in front of the Elf Cave entrance
/// ("Hang Tiên") in FantasiaForestRoot at grid (68.4, 12.2).
/// - Keeps watch facing SW down the forest approach without blocking the cave doorway or exit spawn.
/// - Fires glowing emerald wind arrow projectiles at any WolfEnemy25D approaching the cave.
/// - Supports [E] interaction via InteractionMenu25D &amp; NPCDrawer25D (automatically hooks Friendship).
/// </summary>
[DisallowMultipleComponent]
public class ForestElfCaveGuardNPC25D : MonoBehaviour
{
    private sealed class ArrowProjectile
    {
        public GameObject go;
        public SpriteRenderer sr;
        public Vector2 pos;
        public Vector2 dir;
        public WolfEnemy25D target;
        public float speed;
        public float age;
        public float maxLife;
        public int damage;
        public bool hit;
    }

    private sealed class ImpactBurst
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float age;
        public float life;
    }

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private FantasiaForestMap25D forestMap;
    [SerializeField] private float sortScale = 100f;

    [Header("Identity & Dialogue")]
    [SerializeField] private string npcName = "Thủ Vệ Cung Thủ Elf";
    [SerializeField] private string promptLabel = "[E] Thủ Vệ Cung Thủ Elf (Canh Hang Tiên)";
    [SerializeField, Min(0.6f)] private float interactRadius = 1.55f;
    [SerializeField] private string[] dialogueLines =
    {
        "Thủ Vệ Cung Thủ Elf: Dừng lại đôi chút, lữ khách! Phía sau lưng ta là lối vào Hang Tiên — Hang Làng Elf cổ đại.",
        "Thủ Vệ Cung Thủ Elf: Khu vực phía Tây Bắc có bầy Sói hoang và Vua Sói lảng vảng. Nếu lũ quái dám bén mảng tới gần Hang Tiên, mũi tên gió của ta sẽ cản chúng ngay!",
        "Thủ Vệ Cung Thủ Elf: Ta luôn giữ vững vị trí trước cửa hang để bảo vệ đường rút lui cho dân làng và những nhà thám hiểm."
    };

    [Header("Guard Ranged Combat")]
    [SerializeField] private Vector2 caveAnchorLocal = new Vector2(22.33f, 0.96f);
    [SerializeField] private float alertRadius = 5.4f;
    [SerializeField] private float shootRange = 4.6f;
    [SerializeField] private float leashRadius = 2.6f;
    [SerializeField] private float moveSpeed = 2.15f;
    [SerializeField] private int attackDamage = 26;
    [SerializeField] private float attackCooldown = 1.25f;
    [SerializeField] private float arrowSpeed = 8.8f;
    [SerializeField] private float combatToastCooldown = 7.0f;

    [Header("Walk Frames (8 per direction: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] framesSE;
    [SerializeField] private Sprite[] framesSW;
    [SerializeField] private Sprite[] framesNE;
    [SerializeField] private Sprite[] framesNW;
    [SerializeField] private float walkFps = 9.5f;

    [Header("Attack Frames (8 per direction: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] attackSE;
    [SerializeField] private Sprite[] attackSW;
    [SerializeField] private Sprite[] attackNE;
    [SerializeField] private Sprite[] attackNW;
    [SerializeField] private float attackFps = 13.0f;

    private Vector2 _homePos;
    private int _facing = 1; // 0=SE, 1=SW, 2=NE, 3=NW (default SW watching toward wolves)
    private float _walkTimer;
    private float _attackAnimTimer;
    private float _attackAnimDuration;
    private float _attackCdTimer;
    private bool _arrowFiredThisAnim;
    private WolfEnemy25D _pendingArrowTarget;
    private float _combatToastTimer;
    private int _lineIndex;
    private bool _inCombat;
    private bool _inRange;
    private WolfEnemy25D _targetEnemy;

    private readonly List<WolfEnemy25D> _cachedEnemies = new List<WolfEnemy25D>();
    private readonly List<ArrowProjectile> _arrows = new List<ArrowProjectile>();
    private readonly List<ImpactBurst> _bursts = new List<ImpactBurst>();
    private float _enemyScanTimer;

    private Texture2D _arrowTex;
    private Sprite _arrowSprite;
    private Texture2D _burstTex;
    private Sprite _burstSprite;
    private Texture2D _badgeBgTex;
    private Texture2D _badgeBorderTex;
    private GUIStyle _badgeStyle;

    public string NpcName => npcName;
    public bool IsInCombat => _inCombat;

    public void ConfigureRuntime(
        Sprite[] walkSE, Sprite[] walkSW, Sprite[] walkNE, Sprite[] walkNW,
        Sprite[] atkSE, Sprite[] atkSW, Sprite[] atkNE, Sprite[] atkNW,
        Transform player, PlayerInventoryStatus25D inv, GameHUD25D gameHud,
        FantasiaForestMap25D map)
    {
        framesSE = walkSE; framesSW = walkSW; framesNE = walkNE; framesNW = walkNW;
        attackSE = atkSE; attackSW = atkSW; attackNE = atkNE; attackNW = atkNW;
        playerTransform = player;
        inventory = inv;
        hud = gameHud;
        forestMap = map;
        if (forestMap != null) caveAnchorLocal = forestMap.CaveEntranceDoorLocalPosition;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        ApplyIdleSprite(1);
        UpdateDepthSort();
        RefreshEnemyCache();
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (forestMap == null && transform.parent != null)
            forestMap = transform.parent.GetComponent<FantasiaForestMap25D>();

        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        if (forestMap != null) caveAnchorLocal = forestMap.CaveEntranceDoorLocalPosition;

        _arrowTex = BuildEmeraldArrowTexture();
        _arrowSprite = Sprite.Create(_arrowTex, new Rect(0, 0, _arrowTex.width, _arrowTex.height), new Vector2(0.55f, 0.5f), 48f);
        _burstTex = BuildBurstRingTexture(48);
        _burstSprite = Sprite.Create(_burstTex, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 64f);
        _badgeBgTex = MakeTex(new Color(0.08f, 0.28f, 0.20f, 0.92f));
        _badgeBorderTex = MakeTex(new Color(0.45f, 0.96f, 0.68f, 0.95f));

        ApplyIdleSprite(1);
        UpdateDepthSort();
        RefreshEnemyCache();
    }

    private void OnDestroy()
    {
        ClearProjectilesAndBursts();
        if (_arrowSprite != null) Destroy(_arrowSprite);
        if (_arrowTex != null) Destroy(_arrowTex);
        if (_burstSprite != null) Destroy(_burstSprite);
        if (_burstTex != null) Destroy(_burstTex);
        if (_badgeBgTex != null) Destroy(_badgeBgTex);
        if (_badgeBorderTex != null) Destroy(_badgeBorderTex);
    }

    private void ClearProjectilesAndBursts()
    {
        for (int i = 0; i < _arrows.Count; i++)
            if (_arrows[i].go != null) Destroy(_arrows[i].go);
        _arrows.Clear();
        for (int i = 0; i < _bursts.Count; i++)
            if (_bursts[i].go != null) Destroy(_bursts[i].go);
        _bursts.Clear();
    }

    private void RefreshEnemyCache()
    {
        _cachedEnemies.Clear();
        if (transform.parent == null) return;
        WolfEnemy25D[] all = transform.parent.GetComponentsInChildren<WolfEnemy25D>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].transform.parent == transform.parent)
                _cachedEnemies.Add(all[i]);
        }
    }

    private void Update()
    {
        bool sameZone = gameObject.activeInHierarchy &&
                        playerTransform != null &&
                        playerTransform.parent == transform.parent;

        if (!sameZone)
        {
            _inRange = false;
            _inCombat = false;
            _targetEnemy = null;
            _pendingArrowTarget = null;
            _arrowFiredThisAnim = false;
            _attackAnimTimer = 0f;
            if (_arrows.Count > 0 || _bursts.Count > 0) ClearProjectilesAndBursts();
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        float dt = Time.deltaTime;
        TickProjectiles(dt);
        TickBursts(dt);

        if (_attackCdTimer > 0f) _attackCdTimer -= dt;
        if (_combatToastTimer > 0f) _combatToastTimer -= dt;

        _enemyScanTimer -= dt;
        if (_enemyScanTimer <= 0f)
        {
            _enemyScanTimer = 1.0f;
            RefreshEnemyCache();
        }

        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        Vector2 toPlayer = pPos - pos;
        float distPlayer = toPlayer.magnitude;

        // Priority 1: Scan & shoot any WolfEnemy25D approaching the Elf Cave mouth
        _targetEnemy = FindThreatEnemy(pos);
        Vector2 moveDir = Vector2.zero;

        if (_attackAnimTimer > 0f)
        {
            // Keep tracking target & launch emerald wind arrow on draw-release frame (progress >= 0.48)
            float progress = _attackAnimDuration > 0f ? Mathf.Clamp01(1f - (_attackAnimTimer / _attackAnimDuration)) : 1f;
            if (_pendingArrowTarget != null && _pendingArrowTarget.IsAlive)
            {
                Vector2 te = new Vector2(_pendingArrowTarget.transform.localPosition.x, _pendingArrowTarget.transform.localPosition.y) - pos;
                SetFacingFromVector(te);
            }
            if (!_arrowFiredThisAnim && progress >= 0.48f)
            {
                _arrowFiredThisAnim = true;
                SpawnArrow(pos, _pendingArrowTarget);
            }
        }
        else if (_targetEnemy != null)
        {
            _inCombat = true;
            Vector2 ePos = new Vector2(_targetEnemy.transform.localPosition.x, _targetEnemy.transform.localPosition.y);
            Vector2 toEnemy = ePos - pos;
            float distEnemy = toEnemy.magnitude;

            if (distEnemy <= shootRange)
            {
                SetFacingFromVector(toEnemy);
                if (_attackCdTimer <= 0f)
                {
                    BeginBowShot(_targetEnemy);
                }
            }
            else if (Vector2.Distance(pos, _homePos) < leashRadius)
            {
                moveDir = toEnemy.normalized;
                Vector2 next = pos + moveDir * (moveSpeed * dt);
                if (Vector2.Distance(next, _homePos) <= leashRadius)
                    pos = next;
                else
                    SetFacingFromVector(toEnemy);
            }
            else
            {
                SetFacingFromVector(toEnemy);
            }
        }
        else
        {
            _inCombat = false;
            Vector2 toHome = _homePos - pos;
            if (toHome.magnitude > 0.12f)
            {
                moveDir = toHome.normalized;
                pos += moveDir * (moveSpeed * 0.85f * dt);
            }
            else
            {
                pos = _homePos;
                if (distPlayer <= interactRadius * 1.9f)
                    SetFacingFromVector(toPlayer);
                else
                    _facing = 1; // SW watching forest approach toward the wolves
            }
        }

        transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        UpdateDepthSort();
        UpdateAnimation(moveDir, dt);

        // Priority 2: Player [E] interaction when close
        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);
        _inRange = distPlayer <= interactRadius;

        if (!_inRange)
        {
            if (drawerOpen) drawer.Close(this);
            return;
        }

        if (drawerOpen)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                AdvanceLine(drawer);
        }
        else if (!_inCombat && (hud == null || !hud.IsAnyPanelOpen))
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, () => OpenDrawer(drawer));
        }
    }

    private WolfEnemy25D FindThreatEnemy(Vector2 guardPos)
    {
        WolfEnemy25D best = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < _cachedEnemies.Count; i++)
        {
            WolfEnemy25D e = _cachedEnemies[i];
            if (e == null || !e.IsAlive) continue;

            Vector2 ePos = new Vector2(e.transform.localPosition.x, e.transform.localPosition.y);
            float distHome = Vector2.Distance(ePos, _homePos);
            float distCave = Vector2.Distance(ePos, caveAnchorLocal);
            float maxAlert = (e == _targetEnemy) ? (alertRadius + 1.2f) : alertRadius;

            if (distHome > maxAlert && distCave > maxAlert) continue;

            float dGuard = Vector2.Distance(ePos, guardPos);
            if (dGuard < bestDist)
            {
                bestDist = dGuard;
                best = e;
            }
        }
        return best;
    }

    private void BeginBowShot(WolfEnemy25D target)
    {
        _attackCdTimer = attackCooldown;
        _pendingArrowTarget = target;
        _arrowFiredThisAnim = false;
        Sprite[] atkSet = GetAttackFrames(_facing);
        if (atkSet != null && atkSet.Length > 0 && attackFps > 0f)
        {
            _attackAnimDuration = atkSet.Length / attackFps;
            _attackAnimTimer = _attackAnimDuration;
        }
        else
        {
            _arrowFiredThisAnim = true;
            SpawnArrow(new Vector2(transform.localPosition.x, transform.localPosition.y), target);
        }
    }

    private void SpawnArrow(Vector2 originLocal, WolfEnemy25D target)
    {
        if (transform.parent == null || target == null || !target.IsAlive) return;

        Vector2 startPos = originLocal + new Vector2(0f, 0.38f);
        Vector2 targetPos = new Vector2(target.transform.localPosition.x, target.transform.localPosition.y) + new Vector2(0f, 0.30f);
        Vector2 dir = (targetPos - startPos);
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.left;
        dir.Normalize();

        GameObject go = new GameObject("ElfWindArrow_VFX");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(startPos.x, startPos.y, 0f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        go.transform.localScale = Vector3.one * 0.78f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _arrowSprite;
        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            sr.sharedMaterial = spriteRenderer.sharedMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(originLocal.y * sortScale) + 25;

        _arrows.Add(new ArrowProjectile
        {
            go = go,
            sr = sr,
            pos = startPos,
            dir = dir,
            target = target,
            speed = arrowSpeed,
            age = 0f,
            maxLife = 1.4f,
            damage = attackDamage,
            hit = false
        });

        // Subtle audio only when player is nearby
        if (playerTransform != null && Vector2.Distance(new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y), originLocal) < 11f)
            GameAudioManager25D.PlayMeleeSwing();

        if (_combatToastTimer <= 0f && hud != null && playerTransform != null &&
            Vector2.Distance(new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y), originLocal) < 9.5f)
        {
            _combatToastTimer = combatToastCooldown;
            hud.ShowToast($"{npcName} bắn tên gió bảo vệ Hang Tiên khỏi {target.EnemyName}!");
        }
    }

    private void TickProjectiles(float dt)
    {
        for (int i = _arrows.Count - 1; i >= 0; i--)
        {
            ArrowProjectile a = _arrows[i];
            if (a.go == null) { _arrows.RemoveAt(i); continue; }

            a.age += dt;
            if (a.target != null && a.target.IsAlive)
            {
                Vector2 targetPos = new Vector2(a.target.transform.localPosition.x, a.target.transform.localPosition.y) + new Vector2(0f, 0.30f);
                Vector2 toT = targetPos - a.pos;
                float dist = toT.magnitude;
                if (dist > 0.001f)
                {
                    a.dir = toT / dist;
                    a.go.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(a.dir.y, a.dir.x) * Mathf.Rad2Deg);
                }

                float step = a.speed * dt;
                if (dist <= step + 0.25f)
                {
                    a.hit = true;
                    a.target.TakeExternalDamage(a.damage, a.dir, npcName, grantReward: false);
                    SpawnImpactBurst(targetPos);
                    if (playerTransform != null && Vector2.Distance(new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y), targetPos) < 11f)
                        GameAudioManager25D.PlayHit(false);
                    Destroy(a.go);
                    _arrows.RemoveAt(i);
                    continue;
                }
                a.pos += a.dir * step;
            }
            else
            {
                a.pos += a.dir * (a.speed * dt);
            }

            a.go.transform.localPosition = new Vector3(a.pos.x, a.pos.y, 0f);
            if (a.sr != null)
                a.sr.sortingOrder = -Mathf.RoundToInt((a.pos.y - 0.30f) * sortScale) + 25;

            if (a.age >= a.maxLife)
            {
                Destroy(a.go);
                _arrows.RemoveAt(i);
            }
        }
    }

    private void SpawnImpactBurst(Vector2 localPos)
    {
        if (transform.parent == null || _burstSprite == null) return;
        GameObject go = new GameObject("ElfArrowBurst_VFX");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = Vector3.one * 0.25f;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _burstSprite;
        sr.color = new Color(0.45f, 1f, 0.72f, 0.95f);
        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            sr.sharedMaterial = spriteRenderer.sharedMaterial;
        sr.sortingOrder = -Mathf.RoundToInt((localPos.y - 0.30f) * sortScale) + 30;
        _bursts.Add(new ImpactBurst { go = go, sr = sr, age = 0f, life = 0.26f });
    }

    private void TickBursts(float dt)
    {
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            ImpactBurst b = _bursts[i];
            b.age += dt;
            if (b.go == null || b.age >= b.life)
            {
                if (b.go != null) Destroy(b.go);
                _bursts.RemoveAt(i);
                continue;
            }
            float t = b.age / b.life;
            float s = Mathf.Lerp(0.25f, 1.05f, 1f - (1f - t) * (1f - t));
            b.go.transform.localScale = Vector3.one * s;
            b.sr.color = new Color(0.45f, 1f, 0.72f, 0.95f * (1f - t));
        }
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string baseMsg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Ta đang canh gác trước Hang Tiên.";

        bool caveUnlocked = !ZoneTransitionManager25D.IsZoneLocked(ZoneTransitionManager25D.ActiveZone.FantasiaCave, out _, out _);
        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Trò chuyện tiếp", () => AdvanceLine(drawer), primary: true),
            new NPCDrawer25D.DrawerAction("Tình hình Hang Tiên", () =>
            {
                string lockNote = caveUnlocked
                    ? "Cửa Hang Tiên đang mở — hãy bước tới gần cửa hang để đi vào Hang Làng Elf!"
                    : "Hiện lối vào Hang Tiên đang tạm khóa (bật Allow Contents trong Cài đặt nếu muốn tiến vào).";
                drawer.SetMessage($"Phía Tây Bắc là lãnh địa của Sói hoang và Vua Sói.\n{lockNote}\nTa sẽ dùng tên gió đánh bật mọi quái vật dám lại gần!");
            }),
            new NPCDrawer25D.DrawerAction("Rời đi", () => drawer.Close(this))
        };

        Sprite portrait = (framesSW != null && framesSW.Length > 0)
            ? framesSW[0]
            : (spriteRenderer != null ? spriteRenderer.sprite : null);
        drawer.Open(this, npcName, baseMsg, portrait, actions);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    private static string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        return (colon > 0 && colon < 36) ? line.Substring(colon + 1).Trim() : line;
    }

    private void SetFacingFromVector(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        if (dir.y >= 0f) _facing = dir.x >= 0f ? 2 : 3;
        else _facing = dir.x >= 0f ? 0 : 1;
    }

    private Sprite[] GetWalkFrames(int face)
    {
        return face == 0 ? framesSE : (face == 1 ? framesSW : (face == 2 ? framesNE : framesNW));
    }

    private Sprite[] GetAttackFrames(int face)
    {
        return face == 0 ? attackSE : (face == 1 ? attackSW : (face == 2 ? attackNE : attackNW));
    }

    private void ApplyIdleSprite(int face)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = GetWalkFrames(face);
        if (set != null && set.Length > 0) spriteRenderer.sprite = set[0];
    }

    private void UpdateAnimation(Vector2 moveDir, float dt)
    {
        if (spriteRenderer == null) return;

        if (_attackAnimTimer > 0f)
        {
            _attackAnimTimer -= dt;
            Sprite[] atkSet = GetAttackFrames(_facing);
            if (atkSet != null && atkSet.Length > 0 && _attackAnimDuration > 0f)
            {
                float progress = Mathf.Clamp01(1f - (_attackAnimTimer / _attackAnimDuration));
                int idx = Mathf.Min(atkSet.Length - 1, Mathf.FloorToInt(progress * atkSet.Length));
                if (atkSet[idx] != null) spriteRenderer.sprite = atkSet[idx];
                return;
            }
        }

        bool moving = moveDir.sqrMagnitude > 0.0001f;
        if (moving) SetFacingFromVector(moveDir);

        Sprite[] set = GetWalkFrames(_facing);
        if (set == null || set.Length == 0) return;

        if (moving)
        {
            _walkTimer += dt * walkFps;
            int idx = Mathf.FloorToInt(_walkTimer) % set.Length;
            if (set[idx] != null) spriteRenderer.sprite = set[idx];
        }
        else
        {
            _walkTimer = 0f;
            if (set[0] != null) spriteRenderer.sprite = set[0];
        }
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }
    }

    private void OnGUI()
    {
        if (!_inCombat || !gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
            return;
        Camera cam = Camera.main;
        if (cam == null) return;

        if (_badgeStyle == null)
        {
            _badgeStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.88f, 1.0f, 0.90f) }
            };
        }

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Vector3 worldTop = transform.position + transform.up * 0.95f;
        if (!ResponsiveGUI25D.WorldToVirtual(cam, worldTop, vw, vh, out Vector2 vPos))
        {
            ResponsiveGUI25D.End(prevMatrix);
            return;
        }

        const float bw = 132f;
        const float bh = 20f;
        float sx = vPos.x - bw * 0.5f;
        float sy = vPos.y - 22f;
        GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, bw + 2f, bh + 2f), _badgeBorderTex);
        GUI.DrawTexture(new Rect(sx, sy, bw, bh), _badgeBgTex);
        GUI.Label(new Rect(sx, sy, bw, bh), "✦ CANH GÁC HANG TIÊN", _badgeStyle);
        ResponsiveGUI25D.End(prevMatrix);
    }

    private static Texture2D BuildEmeraldArrowTexture()
    {
        const int w = 36;
        const int h = 14;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float cy = (h - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dy = Mathf.Abs(y - cy);
                // Arrow shaft
                float shaftA = (x >= 4 && x <= 26 && dy <= 1.35f) ? 1f : 0f;
                // Glowing arrowhead pointing +X
                float headA = 0f;
                if (x >= 20 && x <= 34)
                {
                    float maxDy = (34f - x) * 0.42f;
                    if (dy <= maxDy) headA = 1f;
                    else if (dy <= maxDy + 1.8f) headA = Mathf.Clamp01(1f - (dy - maxDy) / 1.8f) * 0.55f;
                }
                // Fletching / wind trail
                float tailA = (x < 10 && dy <= 3.0f - x * 0.16f) ? Mathf.Clamp01(x / 8f) * 0.65f : 0f;
                float a = Mathf.Clamp01(Mathf.Max(shaftA, Mathf.Max(headA, tailA)));
                if (a <= 0.01f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float core = Mathf.Clamp01(1f - dy / 2.2f);
                Color c = Color.Lerp(new Color(0.18f, 0.88f, 0.56f, a), new Color(0.86f, 1f, 0.90f, a), core * 0.72f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildBurstRingTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float c = (size - 1) * 0.5f;
        float rOuter = size * 0.44f;
        float rInner = size * 0.24f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                float a = 0f;
                if (d >= rInner && d <= rOuter)
                {
                    float mid = (rInner + rOuter) * 0.5f;
                    float hw = (rOuter - rInner) * 0.5f;
                    a = Mathf.Clamp01(1f - Mathf.Abs(d - mid) / hw);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
