using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Temporary exhibition gladiator spawned in the center dueling ring of FantasiaArenaRoot
/// by Rebecca (Arena Leader) for an arranged match. Uses full 8x4 walk and attack sheets,
/// top-center HP bar, hit flash, knockback, surrender button, and auto-cleanup when finished.
/// </summary>
[DisallowMultipleComponent]
public class ArenaGladiatorDuelist25D : MonoBehaviour
{
    private SpriteRenderer _sr;
    private Transform _playerTransform;
    private PlayerInventoryStatus25D _inventory;
    private GameHUD25D _hud;

    private string _fighterId = "";
    private string _fighterName = "Đấu sĩ";
    private Sprite[] _walkSE;
    private Sprite[] _walkSW;
    private Sprite[] _walkNE;
    private Sprite[] _walkNW;
    private Sprite[] _attackSE;
    private Sprite[] _attackSW;
    private Sprite[] _attackNE;
    private Sprite[] _attackNW;

    private int _baseMaxHp = 120;
    private int _baseAttackDamage = 12;
    private int _maxHp = 120;
    private int _hp = 120;
    private int _attackDamage = 12;
    private float _moveSpeed = 1.95f;
    private float _attackRange = 1.15f;
    private float _attackCooldown = 1.15f;
    private float _walkFps = 9f;
    private float _attackFps = 13f;
    private int _expReward = 120;
    private int _goldReward = 70;
    private float _sortScale = 100f;

    private bool _active;
    private bool _isAttacking;
    private float _attackAnimTime;
    private float _attackCooldownTimer = 0.55f;
    private bool _hitAppliedThisSwing;
    private float _walkAnimTime;
    private float _playerAttackCooldown = 0.15f;
    private float _hitFlashTimer;
    private int _facing = 1; // 0=SE, 1=SW, 2=NE, 3=NW
    private Color _baseColor = Color.white;

    private Action<string, bool> _onMatchFinished;

    private Texture2D _barBgTex;
    private Texture2D _barFillTex;
    private Texture2D _barBorderTex;
    private Texture2D _btnBgTex;
    private Texture2D _btnHoverTex;
    private GUIStyle _lblStyle;
    private GUIStyle _btnStyle;

    public string FighterName => _fighterName;
    public int CurrentHp => _hp;
    public int MaxHp => _maxHp;
    public bool IsActiveDuel => _active && _hp > 0;
    public SpriteRenderer SpriteRenderer => _sr;
    public static event Action<string, string> OnAnyArenaVictory;

    public bool TakeSkillDamage(int dmg, Vector2 knockDir, string skillLabel)
    {
        if (!_active || _hp <= 0) return false;
        _hp = Mathf.Max(0, _hp - Mathf.Max(1, dmg));
        _hitFlashTimer = 0.16f;
        GameAudioManager25D.PlayHit(true);
        if (knockDir.sqrMagnitude > 0.0001f)
        {
            transform.localPosition = new Vector3(
                transform.localPosition.x + knockDir.x,
                transform.localPosition.y + knockDir.y,
                0f);
        }
        if (_hp <= 0)
        {
            FinishMatch(won: true, notify: true);
            return true;
        }
        if (_hud != null) _hud.ShowToast($"{skillLabel} trúng {_fighterName} (-{dmg} HP)");
        return true;
    }

    public void Initialize(
        string fighterId,
        string fighterName,
        Sprite[] walkSE, Sprite[] walkSW, Sprite[] walkNE, Sprite[] walkNW,
        Sprite[] atkSE, Sprite[] atkSW, Sprite[] atkNE, Sprite[] atkNW,
        int maxHp,
        int attackDamage,
        float moveSpeed,
        float attackRange,
        float attackCooldown,
        float walkFps,
        float attackFps,
        int expReward,
        int goldReward,
        Transform playerTransform,
        PlayerInventoryStatus25D inventory,
        GameHUD25D hud,
        Material spriteMat,
        Action<string, bool> onMatchFinished)
    {
        _fighterId = fighterId ?? "";
        _fighterName = string.IsNullOrEmpty(fighterName) ? "Đấu sĩ" : fighterName;
        _walkSE = walkSE; _walkSW = walkSW; _walkNE = walkNE; _walkNW = walkNW;
        _attackSE = atkSE; _attackSW = atkSW; _attackNE = atkNE; _attackNW = atkNW;
        _baseMaxHp = Mathf.Max(1, maxHp);
        _baseAttackDamage = Mathf.Max(1, attackDamage);
        _maxHp = GameSaveSystem25D.ScaleEnemyHp(_baseMaxHp);
        _hp = _maxHp;
        _attackDamage = GameSaveSystem25D.ScaleEnemyAtk(_baseAttackDamage);
        _moveSpeed = Mathf.Max(0.4f, moveSpeed);
        _attackRange = Mathf.Max(0.5f, attackRange);
        _attackCooldown = Mathf.Max(0.4f, attackCooldown);
        _walkFps = Mathf.Max(1f, walkFps);
        _attackFps = Mathf.Max(1f, attackFps);
        _expReward = Mathf.Max(0, expReward);
        _goldReward = Mathf.Max(0, goldReward);
        _playerTransform = playerTransform;
        _inventory = inventory;
        _hud = hud;
        _onMatchFinished = onMatchFinished;

        _sr = GetComponent<SpriteRenderer>();
        if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
        if (spriteMat != null) _sr.sharedMaterial = spriteMat;
        _baseColor = _sr.color;

        _barBgTex = MakeTex(new Color(0.08f, 0.07f, 0.12f, 0.92f));
        _barFillTex = MakeTex(new Color(0.92f, 0.24f, 0.42f, 0.96f));
        _barBorderTex = MakeTex(new Color(0.94f, 0.78f, 0.34f, 0.95f));
        _btnBgTex = MakeTex(new Color(0.18f, 0.14f, 0.20f, 0.92f));
        _btnHoverTex = MakeTex(new Color(0.32f, 0.20f, 0.26f, 0.98f));

        _active = true;
        _facing = 1; // SW toward player on west side of ring
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    public void ForceCancel()
    {
        if (!_active) return;
        FinishMatch(won: false, notify: false);
    }

    private void OnEnable()
    {
        GameSaveSystem25D.OnDifficultyChanged += HandleDifficultyChanged;
    }

    private void OnDisable()
    {
        GameSaveSystem25D.OnDifficultyChanged -= HandleDifficultyChanged;
    }

    private void HandleDifficultyChanged(GameSaveSystem25D.GameDifficulty _)
    {
        int oldMax = Mathf.Max(1, _maxHp);
        int newMax = GameSaveSystem25D.ScaleEnemyHp(_baseMaxHp);
        _attackDamage = GameSaveSystem25D.ScaleEnemyAtk(_baseAttackDamage);
        if (_maxHp != newMax)
        {
            float ratio = Mathf.Clamp01(_hp / (float)oldMax);
            _maxHp = newMax;
            _hp = _hp >= oldMax ? newMax : Mathf.Clamp(Mathf.RoundToInt(newMax * ratio), 1, newMax);
        }
    }

    private void OnDestroy()
    {
        if (_barBgTex != null) Destroy(_barBgTex);
        if (_barFillTex != null) Destroy(_barFillTex);
        if (_barBorderTex != null) Destroy(_barBorderTex);
        if (_btnBgTex != null) Destroy(_btnBgTex);
        if (_btnHoverTex != null) Destroy(_btnHoverTex);
    }

    private void Update()
    {
        if (!_active) return;

        bool validOpponent = gameObject.activeInHierarchy &&
                             _playerTransform != null &&
                             _playerTransform.parent == transform.parent &&
                             _playerTransform.gameObject.activeInHierarchy &&
                             (_inventory == null || !_inventory.IsDead);
        if (!validOpponent)
        {
            FinishMatch(won: false, notify: false);
            return;
        }

        if (_attackCooldownTimer > 0f) _attackCooldownTimer -= Time.deltaTime;
        if (_playerAttackCooldown > 0f) _playerAttackCooldown -= Time.deltaTime;

        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (_sr != null)
            {
                _sr.color = _hitFlashTimer > 0f ? new Color(1f, 0.45f, 0.55f, 1f) : _baseColor;
            }
        }

        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 pPos = new Vector2(_playerTransform.localPosition.x, _playerTransform.localPosition.y);
        Vector2 toPlayer = pPos - pos;
        float distP = toPlayer.magnitude;

        if (CheckPlayerHit(toPlayer, distP))
        {
            return;
        }

        if (_isAttacking)
        {
            _attackAnimTime += Time.deltaTime * _attackFps;
            int frame = Mathf.FloorToInt(_attackAnimTime);
            if (!_hitAppliedThisSwing && frame >= 3)
            {
                _hitAppliedThisSwing = true;
                float hitDist = Vector2.Distance(
                    new Vector2(transform.localPosition.x, transform.localPosition.y),
                    new Vector2(_playerTransform.localPosition.x, _playerTransform.localPosition.y)
                );
                if (hitDist <= _attackRange * 1.40f && _inventory != null && !_inventory.IsDead)
                {
                    GameAudioManager25D.PlayEnemyAttack();
                    int dmg = _inventory.TakeDamage(_attackDamage);
                    if (_hud != null) _hud.ShowToast($"{_fighterName} tấn công (-{dmg} HP){_inventory.FormatIncomingHitTag()}!");
                }
            }

            if (frame >= 8)
            {
                _isAttacking = false;
                _attackAnimTime = 0f;
                ApplyWalkFrame(0);
            }
            else
            {
                ApplyAttackFrame(frame);
            }
            UpdateDepthSort();
            return;
        }

        if (distP <= _attackRange)
        {
            FaceVector(toPlayer);
            if (_attackCooldownTimer <= 0f)
            {
                _isAttacking = true;
                _attackAnimTime = 0f;
                _hitAppliedThisSwing = false;
                _attackCooldownTimer = _attackCooldown;
                ApplyAttackFrame(0);
            }
            else
            {
                ApplyWalkFrame(0);
            }
        }
        else
        {
            Vector2 dir = toPlayer / distP;
            pos += dir * (_moveSpeed * Time.deltaTime);
            transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            FaceVector(dir);
            _walkAnimTime += Time.deltaTime * _walkFps;
            ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
        }

        UpdateDepthSort();
    }

    private PlayerSpriteAnimator25D _cachedPlayerAnimator;

    private bool CheckPlayerHit(Vector2 toPlayer, float dist)
    {
        if (_playerAttackCooldown > 0f) return false;
        if (_cachedPlayerAnimator == null && _playerTransform != null)
            _cachedPlayerAnimator = _playerTransform.GetComponent<PlayerSpriteAnimator25D>();
        float maxReach = _cachedPlayerAnimator != null ? _cachedPlayerAnimator.GetEffectiveMeleeReach(false) : 0.72f;
        if (dist > maxReach) return false;
        if (_hud != null && _hud.IsAnyPanelOpen) return false;
        if (TargetLockSystem25D.ConsumedWorldClickThisFrame || TargetLockSystem25D.ShouldIgnoreManualHitFor(this)) return false;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool punch = (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                     (!MobileControls25D.IsPointerOverControl && mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                     MobileControls25D.AttackPressedThisFrame;
        bool melee = (kb != null && kb.kKey.wasPressedThisFrame) ||
                     (!MobileControls25D.IsPointerOverControl && mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                     MobileControls25D.MeleePressedThisFrame;

        bool hasWeapon = _inventory != null && _inventory.HasEquippedWeapon;
        bool isMeleeHit = melee || (punch && hasWeapon);
        if (!punch && !melee) return false;
        if (melee && !hasWeapon) return false;

        _playerAttackCooldown = 0.28f;
        int atk = _inventory != null ? _inventory.TotalAttack : 5;
        int dmg = isMeleeHit ? atk + 4 : atk;
        _hp = Mathf.Max(0, _hp - dmg);
        _hitFlashTimer = 0.16f;
        GameAudioManager25D.PlayHit(isMeleeHit);

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Vector2 knock = -toPlayer.normalized * 0.20f;
            transform.localPosition = new Vector3(
                transform.localPosition.x + knock.x,
                transform.localPosition.y + knock.y,
                0f
            );
        }

        if (_hp <= 0)
        {
            FinishMatch(won: true, notify: true);
            return true;
        }

        if (_hud != null) _hud.ShowToast($"Đánh trúng {_fighterName} (-{dmg} HP)");
        return false;
    }

    private void FinishMatch(bool won, bool notify)
    {
        if (!_active) return;
        _active = false;
        Action<string, bool> cb = _onMatchFinished;
        _onMatchFinished = null;

        if (notify && _hud != null)
        {
            if (won)
            {
                GameAudioManager25D.PlayQuestProgress();
                _hud.ShowToast($"Chiến thắng {_fighterName} trên võ đài!");
                OnAnyArenaVictory?.Invoke(_fighterId, _fighterName);
            }
            else
            {
                _hud.ShowToast($"Trận đấu với {_fighterName} đã kết thúc.");
            }
        }

        cb?.Invoke(_fighterId, won);
        Destroy(gameObject);
    }

    private void FaceVector(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        if (dir.y >= 0f) _facing = dir.x >= 0f ? 2 : 3;
        else _facing = dir.x >= 0f ? 0 : 1;
    }

    private void ApplyWalkFrame(int rawIdx)
    {
        if (_sr == null) return;
        Sprite[] set = _facing == 0 ? _walkSE : (_facing == 1 ? _walkSW : (_facing == 2 ? _walkNE : _walkNW));
        if (set == null || set.Length == 0) return;
        Sprite s = set[Mathf.Abs(rawIdx) % set.Length];
        if (s != null) _sr.sprite = s;
    }

    private void ApplyAttackFrame(int rawIdx)
    {
        if (_sr == null) return;
        Sprite[] set = _facing == 0 ? _attackSE : (_facing == 1 ? _attackSW : (_facing == 2 ? _attackNE : _attackNW));
        if (set == null || set.Length == 0) { ApplyWalkFrame(0); return; }
        Sprite s = set[Mathf.Clamp(rawIdx, 0, set.Length - 1)];
        if (s != null) _sr.sprite = s;
    }

    private void UpdateDepthSort()
    {
        if (_sr != null)
        {
            _sr.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * _sortScale);
        }
    }

    private void OnGUI()
    {
        if (!_active || !gameObject.activeInHierarchy) return;

        if (_lblStyle == null)
        {
            _lblStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.92f, 0.72f) }
            };
            _btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.85f, 0.82f), background = _btnBgTex },
                hover = { textColor = Color.white, background = _btnHoverTex },
                active = { textColor = Color.white, background = _btnHoverTex }
            };
        }

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        float bw = Mathf.Min(380f, safe.width - 40f);
        float bh = 18f;
        float sx = safe.x + (safe.width - bw) * 0.5f;
        float sy = safe.y + 28f;
        float ratio = Mathf.Clamp01(_hp / (float)Mathf.Max(1, _maxHp));

        if (_barBorderTex != null) GUI.DrawTexture(new Rect(sx - 3f, sy - 3f, bw + 6f, bh + 6f), _barBorderTex);
        if (_barBgTex != null) GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, bw + 2f, bh + 2f), _barBgTex);
        if (_barFillTex != null) GUI.DrawTexture(new Rect(sx, sy, bw * ratio, bh), _barFillTex);

        GUI.Label(new Rect(sx, sy - 20f, bw, 19f), $"ĐẤU TRƯỜNG: {_fighterName}  ({_hp}/{_maxHp})", _lblStyle);

        if (GUI.Button(new Rect(safe.center.x - 52f, sy + bh + 8f, 104f, 24f), "Hủy trận", _btnStyle))
        {
            FinishMatch(won: false, notify: true);
        }
        ResponsiveGUI25D.End(prevMatrix);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
