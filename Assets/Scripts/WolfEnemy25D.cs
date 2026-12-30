using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Basic Fantasia wolf monster with 4-direction isometric patrol, player chase,
/// simple melee combat (take damage from J/Space/Click punch or K/RightClick melee),
/// floating health bar when damaged, EXP/money drops, and respawn.
/// </summary>
[DisallowMultipleComponent]
public class WolfEnemy25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;

    [Header("Animation Frames (8 per direction)")]
    [SerializeField] private Sprite[] framesSE;
    [SerializeField] private Sprite[] framesSW;
    [SerializeField] private Sprite[] framesNE;
    [SerializeField] private Sprite[] framesNW;
    [SerializeField] private float fps = 9f;

    [Header("Attack Animation Frames (Optional, 8 per direction)")]
    [SerializeField] private Sprite[] attackSE;
    [SerializeField] private Sprite[] attackSW;
    [SerializeField] private Sprite[] attackNE;
    [SerializeField] private Sprite[] attackNW;
    [SerializeField] private float attackFps = 13f;

    [Header("Stats")]
    [SerializeField] private string enemyName = "Sói hoang";
    [SerializeField] private string attackVerb = "cắn";
    [SerializeField] private bool isBoss;
    [SerializeField] private int maxHp = 35;
    [SerializeField] private int attackDamage = 8;
    [SerializeField] private int expReward = 25;
    [SerializeField] private int goldReward = 50;
    [SerializeField] private float respawnSeconds = 15f;
    [SerializeField] private float respawnMaxSeconds = 0f;

    [Header("Behavior")]
    [SerializeField] private float moveSpeed = 1.45f;
    [SerializeField] private float patrolRadius = 1.8f;
    [SerializeField] private float aggroRadius = 3.2f;
    [SerializeField] private float leashRadius = 6.5f;
    [SerializeField] private float biteRadius = 0.68f;
    [SerializeField] private float biteCooldown = 1.35f;
    [SerializeField] private float sortScale = 100f;

    private Vector2 _homePos;
    private Vector2 _patrolTarget;
    private float _patrolWaitTimer;
    private float _animTimer;
    private float _attackAnimTimer;
    private float _attackAnimDuration;
    private float _biteTimer;
    private float _hitFlashTimer;
    private float _playerAttackCooldown;
    private float _respawnTimer;
    private int _hp;
    private int _effectiveMaxHp;
    private int _effectiveAttackDamage;
    private bool _dead;
    private int _facing; // 0=SE, 1=SW, 2=NE, 3=NW
    private Color _baseColor = Color.white;
    private Texture2D _barBgTex;
    private Texture2D _barFillTex;

    public bool IsAlive => !_dead && gameObject.activeInHierarchy;
    public string EnemyName => enemyName;
    public int CurrentHp => _hp;
    public int MaxHp => _effectiveMaxHp > 0 ? _effectiveMaxHp : GameSaveSystem25D.ScaleEnemyHp(maxHp);
    public int EffectiveAttackDamage => _effectiveAttackDamage > 0 ? _effectiveAttackDamage : GameSaveSystem25D.ScaleEnemyAtk(attackDamage);
    public int BaseMaxHp => maxHp;
    public int BaseAttackDamage => attackDamage;
    public bool IsBoss => isBoss;
    public SpriteRenderer SpriteRenderer => spriteRenderer;
    public static event System.Action<string, string, bool> OnAnyEnemyDefeated;

    /// <summary>
    /// Configures a procedurally spawned WolfEnemy25D instance (normal monster or boss)
    /// without requiring Editor-only SerializedObject wiring.
    /// </summary>
    public void ConfigureRuntime(
        string displayName,
        string verb,
        bool boss,
        int hp,
        int damage,
        int exp,
        int gold,
        float speed,
        float patrolRad,
        float aggroRad,
        float leashRad,
        float hitRad,
        float hitCooldown,
        float respawnMin,
        float respawnMax,
        Sprite[] walkSE, Sprite[] walkSW, Sprite[] walkNE, Sprite[] walkNW,
        Sprite[] atkSE, Sprite[] atkSW, Sprite[] atkNE, Sprite[] atkNW,
        float walkFps = 9f,
        float atkFps = 13f,
        SpriteRenderer sr = null,
        Transform player = null,
        PlayerInventoryStatus25D inv = null,
        GameHUD25D gameHud = null)
    {
        enemyName = displayName;
        attackVerb = verb;
        isBoss = boss;
        maxHp = Mathf.Max(1, hp);
        attackDamage = Mathf.Max(1, damage);
        _effectiveMaxHp = GameSaveSystem25D.ScaleEnemyHp(maxHp);
        _effectiveAttackDamage = GameSaveSystem25D.ScaleEnemyAtk(attackDamage);
        _hp = _effectiveMaxHp;
        expReward = Mathf.Max(0, exp);
        goldReward = Mathf.Max(0, gold);
        moveSpeed = speed;
        patrolRadius = patrolRad;
        aggroRadius = aggroRad;
        leashRadius = leashRad;
        biteRadius = hitRad;
        biteCooldown = hitCooldown;
        respawnSeconds = respawnMin;
        respawnMaxSeconds = respawnMax;

        framesSE = walkSE; framesSW = walkSW; framesNE = walkNE; framesNW = walkNW;
        attackSE = atkSE; attackSW = atkSW; attackNE = atkNE; attackNW = atkNW;
        fps = walkFps;
        attackFps = atkFps;

        if (sr != null) spriteRenderer = sr;
        if (player != null) playerTransform = player;
        if (inv != null) inventory = inv;
        if (gameHud != null) hud = gameHud;

        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _patrolTarget = _homePos;
        if (spriteRenderer != null && framesSW != null && framesSW.Length > 0)
        {
            spriteRenderer.sprite = framesSW[0];
        }
        UpdateDepthSort();
    }

    public void TakeExternalDamage(int dmg, Vector2 knockDir, string attackerName = "Đồng hành", bool grantReward = true)
    {
        if (_dead) return;
        _hp -= Mathf.Max(1, dmg);
        _hitFlashTimer = 0.16f;
        GameAudioManager25D.PlayHit(false);
        if (knockDir.sqrMagnitude > 0.0001f)
        {
            Vector2 knock = knockDir.normalized * 0.24f;
            transform.localPosition = new Vector3(
                transform.localPosition.x + knock.x,
                transform.localPosition.y + knock.y,
                0f
            );
        }

        if (_hp <= 0)
        {
            _dead = true;
            _respawnTimer = GetRespawnDuration();
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            OnAnyEnemyDefeated?.Invoke(gameObject.name, enemyName, isBoss);
            if (grantReward)
            {
                bool leveledUp = inventory != null && inventory.AddExpAndGold(expReward, goldReward);
                if (hud != null)
                {
                    string bossNote = isBoss ? " • Boss hồi sinh sau ~3-5 phút" : "";
                    string msg = leveledUp
                        ? $"{attackerName} hạ {enemyName}! +{expReward} EXP • LÊN CẤP!{bossNote}"
                        : $"{attackerName} hạ {enemyName}! +{expReward} EXP • +{goldReward:N0} G{bossNote}";
                    hud.ShowToast(msg);
                }
            }
        }
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        if (spriteRenderer != null) _baseColor = spriteRenderer.color;

        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _patrolTarget = _homePos;
        _effectiveMaxHp = GameSaveSystem25D.ScaleEnemyHp(maxHp);
        _effectiveAttackDamage = GameSaveSystem25D.ScaleEnemyAtk(attackDamage);
        _hp = _effectiveMaxHp;

        _barBgTex = MakeTex(new Color(0.08f, 0.08f, 0.10f, 0.85f));
        _barFillTex = MakeTex(new Color(0.86f, 0.24f, 0.22f, 0.95f));
        UpdateDepthSort();
    }

    private void OnEnable()
    {
        GameSaveSystem25D.OnDifficultyChanged += HandleDifficultyChanged;
        ApplyDifficultyScaling(preserveRatio: true);
    }

    private void OnDisable()
    {
        GameSaveSystem25D.OnDifficultyChanged -= HandleDifficultyChanged;
    }

    private void HandleDifficultyChanged(GameSaveSystem25D.GameDifficulty _)
    {
        ApplyDifficultyScaling(preserveRatio: true);
    }

    public void ApplyDifficultyScaling(bool preserveRatio)
    {
        int oldMax = _effectiveMaxHp > 0 ? _effectiveMaxHp : GameSaveSystem25D.ScaleEnemyHp(maxHp);
        int newMax = GameSaveSystem25D.ScaleEnemyHp(maxHp);
        int newAtk = GameSaveSystem25D.ScaleEnemyAtk(attackDamage);
        if (_effectiveMaxHp == newMax && _effectiveAttackDamage == newAtk) return;

        _effectiveMaxHp = newMax;
        _effectiveAttackDamage = newAtk;

        if (_dead) return;
        if (!preserveRatio || oldMax <= 0 || _hp >= oldMax)
        {
            _hp = newMax;
        }
        else
        {
            float ratio = Mathf.Clamp01(_hp / (float)oldMax);
            _hp = Mathf.Clamp(Mathf.RoundToInt(newMax * ratio), 1, newMax);
        }
    }

    private void OnDestroy()
    {
        if (_barBgTex != null) Destroy(_barBgTex);
        if (_barFillTex != null) Destroy(_barFillTex);
    }

    private void Update()
    {
        if (_dead)
        {
            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                Respawn();
            }
            return;
        }

        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _hitFlashTimer > 0f ? new Color(1f, 0.42f, 0.42f, 1f) : _baseColor;
            }
        }

        if (_biteTimer > 0f) _biteTimer -= Time.deltaTime;
        if (_playerAttackCooldown > 0f) _playerAttackCooldown -= Time.deltaTime;

        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 moveDir = Vector2.zero;

        bool canSeePlayer = IsSameZoneAsPlayer() &&
                            playerTransform.gameObject.activeInHierarchy &&
                            (inventory == null || !inventory.IsDead);

        if (canSeePlayer)
        {
            Vector2 pPos = GetPlayerPosInEnemyParentSpace();
            Vector2 toPlayer = pPos - pos;
            float distPlayer = toPlayer.magnitude;
            float distHome = Vector2.Distance(pos, _homePos);

            // Check if player hit the wolf with Punch or Melee
            CheckPlayerHit(toPlayer, distPlayer);

            if (distPlayer <= aggroRadius && distHome <= leashRadius)
            {
                if (_attackAnimTimer > 0f)
                {
                    SetFacingFromVector(toPlayer);
                }
                else if (distPlayer > biteRadius * 0.85f)
                {
                    moveDir = toPlayer.normalized;
                    pos += moveDir * (moveSpeed * Time.deltaTime);
                }
                else
                {
                    SetFacingFromVector(toPlayer);
                    if (_biteTimer <= 0f)
                    {
                        _biteTimer = biteCooldown;
                        Sprite[] atkSet = GetAttackFramesForFacing();
                        if (atkSet != null && atkSet.Length > 0 && attackFps > 0f)
                        {
                            _attackAnimDuration = atkSet.Length / attackFps;
                            _attackAnimTimer = _attackAnimDuration;
                        }
                        if (inventory != null)
                        {
                            GameAudioManager25D.PlayEnemyAttack();
                            int dmg = inventory.TakeDamage(EffectiveAttackDamage);
                            string tag = inventory.FormatIncomingHitTag();
                            if (hud != null) hud.ShowToast($"{enemyName} {attackVerb} bạn (-{dmg} HP){tag}!");
                        }
                    }
                }
            }
            else
            {
                moveDir = UpdatePatrol(ref pos);
            }
        }
        else
        {
            moveDir = UpdatePatrol(ref pos);
        }

        transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        UpdateDepthSort();
        UpdateAnimation(moveDir);
    }

    private Vector2 UpdatePatrol(ref Vector2 pos)
    {
        if (_patrolWaitTimer > 0f)
        {
            _patrolWaitTimer -= Time.deltaTime;
            return Vector2.zero;
        }

        Vector2 toTarget = _patrolTarget - pos;
        if (toTarget.magnitude < 0.12f)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float rad = Random.Range(0.4f, patrolRadius);
            _patrolTarget = _homePos + new Vector2(Mathf.Cos(angle) * rad, Mathf.Sin(angle) * rad * 0.55f);
            _patrolWaitTimer = Random.Range(0.9f, 2.4f);
            return Vector2.zero;
        }

        Vector2 dir = toTarget.normalized;
        pos += dir * (moveSpeed * 0.58f * Time.deltaTime);
        return dir;
    }

    private PlayerSpriteAnimator25D _cachedPlayerAnimator;

    private void CheckPlayerHit(Vector2 toPlayer, float dist)
    {
        if (_playerAttackCooldown > 0f) return;
        if (_cachedPlayerAnimator == null && playerTransform != null)
            _cachedPlayerAnimator = playerTransform.GetComponent<PlayerSpriteAnimator25D>();
        float maxReach = _cachedPlayerAnimator != null
            ? _cachedPlayerAnimator.GetEffectiveMeleeReach(isBoss)
            : (isBoss ? 0.97f : 0.72f);
        if (dist > maxReach) return;
        if (hud != null && hud.IsAnyPanelOpen) return;
        if (TargetLockSystem25D.ConsumedWorldClickThisFrame || TargetLockSystem25D.ShouldIgnoreManualHitFor(this)) return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool punch = (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                     (!MobileControls25D.IsPointerOverControl && mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                     MobileControls25D.AttackPressedThisFrame;
        bool melee = (kb != null && kb.kKey.wasPressedThisFrame) ||
                     (!MobileControls25D.IsPointerOverControl && mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                     MobileControls25D.MeleePressedThisFrame;

        bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
        bool isMeleeHit = melee || (punch && hasWeapon);
        if (!punch && !melee) return;
        if (melee && !hasWeapon) return;

        _playerAttackCooldown = 0.28f;
        int atk = inventory != null ? inventory.TotalAttack : 5;
        int dmg = isMeleeHit ? atk + 4 : atk;
        _hp -= dmg;
        _hitFlashTimer = 0.16f;
        GameAudioManager25D.PlayHit(isMeleeHit);

        // Small knockback away from player
        Vector2 knock = -toPlayer.normalized * 0.28f;
        transform.localPosition = new Vector3(
            transform.localPosition.x + knock.x,
            transform.localPosition.y + knock.y,
            0f
        );

        if (_hp <= 0)
        {
            _dead = true;
            _respawnTimer = GetRespawnDuration();
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            OnAnyEnemyDefeated?.Invoke(gameObject.name, enemyName, isBoss);
            bool leveledUp = inventory != null && inventory.AddExpAndGold(expReward, goldReward);
            if (hud != null)
            {
                string bossNote = isBoss ? " • Boss hồi sinh sau ~3-5 phút" : "";
                string msg = leveledUp
                    ? $"Hạ gục {enemyName}! +{expReward} EXP • LÊN CẤP!{bossNote}"
                    : $"Hạ gục {enemyName}! +{expReward} EXP • +{goldReward:N0} G{bossNote}";
                hud.ShowToast(msg);
            }
        }
        else if (hud != null)
        {
            hud.ShowToast($"Đánh trúng {enemyName} (-{dmg} HP)");
        }
    }

    private float GetRespawnDuration()
    {
        return respawnMaxSeconds > respawnSeconds
            ? Random.Range(respawnSeconds, respawnMaxSeconds)
            : respawnSeconds;
    }

    private void Respawn()
    {
        _dead = false;
        _effectiveMaxHp = GameSaveSystem25D.ScaleEnemyHp(maxHp);
        _effectiveAttackDamage = GameSaveSystem25D.ScaleEnemyAtk(attackDamage);
        _hp = _effectiveMaxHp;
        float jitter = isBoss ? 0.15f : 0.45f;
        Vector2 spawnPos = _homePos + new Vector2(Random.Range(-jitter, jitter), Random.Range(-jitter * 0.5f, jitter * 0.5f));
        transform.localPosition = new Vector3(spawnPos.x, spawnPos.y, 0f);
        _patrolTarget = _homePos;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = _baseColor;
        }
        UpdateDepthSort();
        if (isBoss && hud != null && IsSameZoneAsPlayer() && playerTransform.gameObject.activeInHierarchy)
        {
            hud.ShowToast($"{enemyName} đã hồi sinh!");
        }
    }

    private void SetFacingFromVector(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        if (dir.y >= 0f) _facing = dir.x >= 0f ? 2 : 3;
        else _facing = dir.x >= 0f ? 0 : 1;
    }

    private Sprite[] GetAttackFramesForFacing()
    {
        return _facing == 0 ? attackSE : (_facing == 1 ? attackSW : (_facing == 2 ? attackNE : attackNW));
    }

    private void UpdateAnimation(Vector2 moveDir)
    {
        if (spriteRenderer == null) return;

        if (_attackAnimTimer > 0f)
        {
            _attackAnimTimer -= Time.deltaTime;
            Sprite[] atkSet = GetAttackFramesForFacing();
            if (atkSet != null && atkSet.Length > 0 && _attackAnimDuration > 0f)
            {
                float progress = Mathf.Clamp01(1f - (_attackAnimTimer / _attackAnimDuration));
                int idx = Mathf.Min(atkSet.Length - 1, Mathf.FloorToInt(progress * atkSet.Length));
                spriteRenderer.sprite = atkSet[idx];
                return;
            }
        }

        bool moving = moveDir.sqrMagnitude > 0.0001f;
        if (moving) SetFacingFromVector(moveDir);

        Sprite[] set = _facing == 0 ? framesSE : (_facing == 1 ? framesSW : (_facing == 2 ? framesNE : framesNW));
        if (set == null || set.Length == 0) return;

        if (moving)
        {
            _animTimer += Time.deltaTime * fps;
            int idx = Mathf.FloorToInt(_animTimer) % set.Length;
            spriteRenderer.sprite = set[idx];
        }
        else
        {
            _animTimer = 0f;
            spriteRenderer.sprite = set[0];
        }
    }

    private bool IsSameZoneAsPlayer()
    {
        if (playerTransform == null) return false;
        return playerTransform.parent == transform.parent || playerTransform.root == transform.root;
    }

    private Vector2 GetPlayerPosInEnemyParentSpace()
    {
        if (playerTransform == null) return Vector2.zero;
        if (playerTransform.parent == transform.parent)
            return new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        if (transform.parent != null)
        {
            Vector3 local = transform.parent.InverseTransformPoint(playerTransform.position);
            return new Vector2(local.x, local.y);
        }
        return new Vector2(playerTransform.position.x, playerTransform.position.y);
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
        if (_dead || !gameObject.activeInHierarchy) return;
        int curMaxHp = MaxHp;
        if (!isBoss && _hp >= curMaxHp) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        if (isBoss)
        {
            if (!IsSameZoneAsPlayer())
            {
                ResponsiveGUI25D.End(prevMatrix);
                return;
            }
            Vector2 pPos = GetPlayerPosInEnemyParentSpace();
            float dist = Vector2.Distance(pPos, new Vector2(transform.localPosition.x, transform.localPosition.y));
            if (dist > aggroRadius * 2.2f && _hp >= curMaxHp)
            {
                ResponsiveGUI25D.End(prevMatrix);
                return;
            }

            float bwBoss = Mathf.Min(360f, safe.width - 40f);
            float bhBoss = 18f;
            float sxBoss = safe.x + (safe.width - bwBoss) * 0.5f;
            float syBoss = safe.y + 24f;
            float ratioBoss = Mathf.Clamp01(_hp / (float)curMaxHp);

            GUI.DrawTexture(new Rect(sxBoss - 2f, syBoss - 2f, bwBoss + 4f, bhBoss + 4f), _barBgTex);
            GUI.DrawTexture(new Rect(sxBoss, syBoss, bwBoss * ratioBoss, bhBoss), _barFillTex);
            GUIStyle bossLabel = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.92f, 0.65f) }
            };
            string diffTag = GameSaveSystem25D.GetDifficultyLabel(GameSaveSystem25D.CurrentDifficulty);
            GUI.Label(new Rect(sxBoss, syBoss - 18f, bwBoss, 18f), $"BOSS: {enemyName} [{diffTag}]  ({_hp}/{curMaxHp})", bossLabel);
            ResponsiveGUI25D.End(prevMatrix);
            return;
        }

        Vector3 worldTop = transform.position + transform.up * 0.9f;
        if (!ResponsiveGUI25D.WorldToVirtual(cam, worldTop, vw, vh, out Vector2 vPos))
        {
            ResponsiveGUI25D.End(prevMatrix);
            return;
        }

        float bw = 46f;
        float bh = 6f;
        float sx = vPos.x - bw * 0.5f;
        float sy = vPos.y - 10f;
        float ratio = Mathf.Clamp01(_hp / (float)curMaxHp);

        GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, bw + 2f, bh + 2f), _barBgTex);
        GUI.DrawTexture(new Rect(sx, sy, bw * ratio, bh), _barFillTex);
        ResponsiveGUI25D.End(prevMatrix);
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
