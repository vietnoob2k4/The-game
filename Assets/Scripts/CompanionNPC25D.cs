using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Recruitable combat companion NPC (e.g., Boudica outside the Fantasia cottage).
/// Press [E] to talk and invite her to join. When following, she runs beside the
/// player and automatically slashes nearby WolfEnemy25D monsters with her sword animation.
/// </summary>
[DisallowMultipleComponent]
public class CompanionNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;

    [Header("Walk Sprites (8 frames per direction: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;

    [Header("Attack Sprites (8 frames per direction: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] attackSE;
    [SerializeField] private Sprite[] attackSW;
    [SerializeField] private Sprite[] attackNE;
    [SerializeField] private Sprite[] attackNW;

    [Header("Companion & Combat Settings")]
    [SerializeField] private string npcName = "Boudica";
    [SerializeField] private string promptLabel = "[E] Boudica";
    [SerializeField] private float followDistance = 0.80f;
    [SerializeField] private float moveSpeed = 2.05f;
    [SerializeField] private float walkFps = 9f;
    [SerializeField] private float attackFps = 13f;
    [SerializeField] private int attackDamage = 12;
    [SerializeField] private float combatSearchRadius = 3.8f;
    [SerializeField] private float attackRange = 0.95f;
    [SerializeField] private float attackCooldown = 1.05f;
    [SerializeField] private float interactRadius = 0.95f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private bool fightBeforeRecruit;
    [SerializeField] private float guardRadius = 3.6f;
    [SerializeField] private string preferredTargetName = "";
    [SerializeField] private string recruitMessage = "Được thôi! Từ giờ tớ sẽ đi cùng và bảo vệ cậu trong rừng Fantasia.";
    [SerializeField] private string[] dialogueLines =
    {
        "Boudica: Xin chào! Cậu sống ở ngôi nhà gỗ trong rừng này à?",
        "Boudica: Khu rừng Fantasia dạo này có khá nhiều sói hoang. Cần tớ đi cùng bảo vệ không?",
        "Boudica: Kiếm của tớ luôn sẵn sàng chiến đấu!"
    };

    [Header("Duel Challenge Before Recruit (Optional)")]
    [SerializeField] private bool requireDuelToRecruit;
    [SerializeField] private int duelMaxHp = 160;
    [SerializeField] private int duelAttackDamage = 15;
    [SerializeField] private float duelMoveSpeed = 2.05f;
    [SerializeField] private float duelAttackRange = 1.15f;
    [SerializeField] private float duelAttackCooldown = 1.15f;
    [SerializeField] private int duelExpReward = 250;
    [SerializeField] private int duelGoldReward = 150;
    [SerializeField] private string duelLockedRecruitMessage = "Muốn ta đi cùng ư? Hãy chứng minh bản lĩnh bằng cách đánh bại ta trên võ đài này trước đã!";
    [SerializeField] private string duelStartMessage = "Khá lắm! Để ta xem thực lực của ngươi đến đâu!";
    [SerializeField] private string duelVictoryDialogue = "Ấn tượng thật! Ngươi đã đánh bại ta một cách đường đường chính chính. Nếu ngươi muốn, ta sẵn sàng đồng hành cùng ngươi!";
    [SerializeField] private string[] postDuelDialogueLines;

    [Header("Idle Patrol Before Recruit (Optional)")]
    [SerializeField] private Vector2[] idlePatrolWaypoints;
    [SerializeField] private float idlePatrolSpeed = 1.05f;
    [SerializeField] private float idlePatrolPauseMin = 0.8f;
    [SerializeField] private float idlePatrolPauseMax = 1.8f;

    [Header("Healer Support Mode (Does NOT attack monsters)")]
    [SerializeField] private bool isHealerOnly;
    [SerializeField] private int healAmount = 28;
    [SerializeField] private int healStaminaAmount = 12;
    [SerializeField] private float healCooldown = 6.5f;
    [SerializeField] private float healHpThresholdRatio = 0.85f;
    [SerializeField] private float healFps = 10f;

    private Vector2 _homePos;
    private Transform _originalParent;
    private Vector2 _originalHomePos;
    private float _originalScale;
    private float _originalHomePlayerScale;
    private bool _originalHomeCaptured;
    private int _patrolIndex;
    private float _patrolPauseTimer;
    private bool _recruited;
    private bool _waiting;
    private bool _inRange;
    private bool _isAttacking;
    private float _attackAnimTime;
    private float _attackCooldownTimer;
    private bool _hitAppliedThisSwing;
    private bool _isCastingHeal;
    private float _healAnimTime;
    private float _healCooldownTimer;
    private bool _healAppliedThisCast;
    private WolfEnemy25D _currentTarget;
    private Sprite _holyRingSprite;
    private Texture2D _holyRingTex;
    private sealed class HealRingFx
    {
        public GameObject go;
        public SpriteRenderer sr;
        public float age;
        public float life;
    }
    private readonly List<HealRingFx> _activeHealRings = new List<HealRingFx>();
    private float _walkAnimTime;
    private int _facing; // 0=SE, 1=SW, 2=NE, 3=NW
    private int _lineIndex;
    private Texture2D _pillBg;
    private GUIStyle _pillStyle;

    // Duel runtime state
    private bool _inDuel;
    private bool _duelWon;
    private int _duelHp;
    private float _duelHitFlashTimer;
    private float _playerAttackCooldown;
    private Color _baseColor = Color.white;
    private Texture2D _duelBarBgTex;
    private Texture2D _duelBarFillTex;
    private Texture2D _duelBarBorderTex;

    public const int MaxRecruitedCompanions = 4;

    private static readonly List<CompanionNPC25D> ActiveInstances = new List<CompanionNPC25D>();
    private static readonly List<CompanionNPC25D> _scratchFollowers = new List<CompanionNPC25D>();

    private static readonly Vector2[] FormationSlots =
    {
        new Vector2(-1.06f, -0.22f),
        new Vector2( 1.06f, -0.22f),
        new Vector2(-0.70f,  0.74f),
        new Vector2( 0.70f,  0.74f),
    };

    private static int _nextOrderId = 1;
    private int _orderId;

    private void OnEnable()
    {
        if (_orderId == 0) _orderId = _nextOrderId++;
        if (!ActiveInstances.Contains(this)) ActiveInstances.Add(this);
    }

    private void OnDisable()
    {
        ActiveInstances.Remove(this);
    }

    public bool IsRecruited => _recruited;
    public bool IsWaiting => _waiting;
    public bool IsInDuel => _inDuel;
    public int DuelHp => _duelHp;
    public int DuelMaxHp => GameSaveSystem25D.ScaleEnemyHp(duelMaxHp);
    public SpriteRenderer SpriteRenderer => spriteRenderer;
    public string NpcName => npcName;
    public string GameObjectName => gameObject.name;
    public int AttackDamage => isHealerOnly ? 0 : attackDamage;
    public bool IsHealerOnly => isHealerOnly;
    public int HealAmount => healAmount;
    public bool RequiresDuelBeforeRecruit => requireDuelToRecruit && !_duelWon;

    public void ConfigureHealerCompanion(
        string displayName, string prompt,
        Sprite[] wSE, Sprite[] wSW, Sprite[] wNE, Sprite[] wNW,
        Sprite[] hSE, Sprite[] hSW, Sprite[] hNE, Sprite[] hNW,
        Transform playerTf, PlayerInventoryStatus25D inv, GameHUD25D gameHud,
        int customHealAmount = 28, int customHealStamina = 12, float customHealCooldown = 6.5f,
        string customRecruitMsg = null, string[] customDialogue = null)
    {
        npcName = displayName;
        promptLabel = prompt;
        walkSE = wSE; walkSW = wSW; walkNE = wNE; walkNW = wNW;
        attackSE = hSE; attackSW = hSW; attackNE = hNE; attackNW = hNW;
        playerTransform = playerTf;
        inventory = inv;
        hud = gameHud;
        isHealerOnly = true;
        attackDamage = 0;
        fightBeforeRecruit = false;
        requireDuelToRecruit = false;
        healAmount = customHealAmount;
        healStaminaAmount = customHealStamina;
        healCooldown = customHealCooldown;
        healHpThresholdRatio = 0.85f;
        healFps = 10f;
        followDistance = 0.90f;
        moveSpeed = 2.00f;
        interactRadius = 1.05f;
        recruitMessage = !string.IsNullOrEmpty(customRecruitMsg)
            ? customRecruitMsg
            : "Được thôi! Em sẽ đi cùng và dùng Thánh Quang hồi máu bảo vệ anh, nhưng em không biết đánh quái đâu nhé.";
        dialogueLines = (customDialogue != null && customDialogue.Length > 0)
            ? customDialogue
            : new[]
            {
                $"{displayName}: Xin chào! Em là tu sĩ mới đến Làng Khởi Đầu để chữa lành cho mọi người.",
                $"{displayName}: Nếu anh sắp vào rừng săn quái, em có thể đi cùng để hồi máu bằng Thánh Quang!",
                $"{displayName}: Em không thể tấn công quái, nhưng cứ để việc hồi phục HP và Thể lực cho em lo nhé."
            };
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    public void ConfigureCombatCompanion(
        string displayName, string prompt,
        Sprite[] wSE, Sprite[] wSW, Sprite[] wNE, Sprite[] wNW,
        Sprite[] aSE, Sprite[] aSW, Sprite[] aNE, Sprite[] aNW,
        Transform playerTf, PlayerInventoryStatus25D inv, GameHUD25D gameHud,
        int customAttackDamage = 20, float customMoveSpeed = 2.10f,
        float customAttackRange = 1.15f, float customAttackCooldown = 1.05f,
        string customRecruitMsg = null, string[] customDialogue = null)
    {
        npcName = displayName;
        promptLabel = prompt;
        walkSE = wSE; walkSW = wSW; walkNE = wNE; walkNW = wNW;
        attackSE = aSE; attackSW = aSW; attackNE = aNE; attackNW = aNW;
        playerTransform = playerTf;
        inventory = inv;
        hud = gameHud;
        isHealerOnly = false;
        attackDamage = customAttackDamage;
        combatSearchRadius = 4.5f;
        attackRange = customAttackRange;
        attackCooldown = customAttackCooldown;
        followDistance = 0.88f;
        moveSpeed = customMoveSpeed;
        walkFps = 9.5f;
        attackFps = 13.5f;
        interactRadius = 1.25f;
        fightBeforeRecruit = false;
        requireDuelToRecruit = false;
        recruitMessage = !string.IsNullOrEmpty(customRecruitMsg)
            ? customRecruitMsg
            : "Vinh hạnh của ta! Thanh kiếm và tấm khiên bạch kim này sẽ sát cánh bảo vệ ngươi trên mọi nẻo đường Fantasia!";
        dialogueLines = (customDialogue != null && customDialogue.Length > 0)
            ? customDialogue
            : new[]
            {
                $"{displayName}: Chào lữ khách! Ta là hiệp sĩ tự do đang rèn luyện kiếm khiên tại Đấu trường Hoàng gia.",
                $"{displayName}: Nếu ngươi cần một người đồng hành vững chắc ở tiền tuyến, cứ lên tiếng mời ta nhé!"
            };
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        _facing = 1;
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }
    public Sprite GetPortraitSprite()
    {
        if (walkSE != null && walkSE.Length > 0 && walkSE[0] != null) return walkSE[0];
        if (walkSW != null && walkSW.Length > 0 && walkSW[0] != null) return walkSW[0];
        return spriteRenderer != null ? spriteRenderer.sprite : null;
    }

    public static Vector2 GetFormationOffset(int slotIndex)
    {
        if (slotIndex < 0) slotIndex = 0;
        return FormationSlots[slotIndex % FormationSlots.Length];
    }

    public bool TryJoinParty(Transform zoneParent, Vector2 spawnLocalPos, bool relocateNow, out string failReason)
    {
        failReason = null;
        if (RequiresDuelBeforeRecruit)
        {
            failReason = $"Phải thách đấu thắng {npcName} trước khi lập tổ đội!";
            return false;
        }
        if (_recruited)
        {
            _waiting = false;
            if (relocateNow && zoneParent != null)
            {
                RelocateToZone(zoneParent, spawnLocalPos);
            }
            return true;
        }
        if (CountRecruitedCompanions() >= MaxRecruitedCompanions)
        {
            failReason = $"Tổ đội đã đầy ({MaxRecruitedCompanions}/{MaxRecruitedCompanions})! Hãy cho 1 đồng hành rời đội trước.";
            return false;
        }

        EnsureOriginalHomeCaptured();
        _recruited = true;
        _waiting = false;
        if (relocateNow && zoneParent != null)
        {
            RelocateToZone(zoneParent, spawnLocalPos);
        }
        OnAnyCompanionRecruited?.Invoke(gameObject.name, npcName);
        return true;
    }

    public void SetWaitingState(bool waiting)
    {
        if (!_recruited) return;
        _waiting = waiting;
        if (waiting)
        {
            _currentTarget = null;
            _isAttacking = false;
            _attackAnimTime = 0f;
            _walkAnimTime = 0f;
            ApplyWalkFrame(0);
        }
    }

    public bool TakeSkillDamage(int dmg, Vector2 knockDir, string skillLabel)
    {
        if (!_inDuel || _duelHp <= 0) return false;
        _duelHp = Mathf.Max(0, _duelHp - Mathf.Max(1, dmg));
        _duelHitFlashTimer = 0.16f;
        if (knockDir.sqrMagnitude > 0.0001f)
        {
            transform.localPosition = new Vector3(
                transform.localPosition.x + knockDir.x,
                transform.localPosition.y + knockDir.y,
                0f);
        }
        if (_duelHp <= 0)
        {
            OnDuelVictory(NPCDrawer25D.Instance);
            return true;
        }
        if (hud != null) hud.ShowToast($"{skillLabel} trúng {npcName} (-{dmg} HP)");
        return true;
    }
    public bool IsDuelWon => _duelWon;
    public static event System.Action<string, string> OnAnyCompanionRecruited;
    public static event System.Action<string, string> OnAnyDuelWon;
    public bool IsActivelyFollowing => _recruited && !_waiting && !_inDuel;

    public void ApplySaveState(bool recruited, bool waiting, bool duelWon)
    {
        _recruited = recruited;
        _waiting = waiting;
        _duelWon = duelWon;
        _inDuel = false;
        _currentTarget = null;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _duelHp = duelMaxHp;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    public void SetOriginalHome(Transform originalParent, Vector2 originalHomePos)
    {
        _originalParent = originalParent;
        _originalHomePos = originalHomePos;
        if (_originalScale <= 0.01f && transform.parent == originalParent)
        {
            _originalScale = Mathf.Abs(transform.localScale.x);
        }
        _originalHomePlayerScale = ZoneTransitionManager25D.GetExpectedPlayerScaleForRoot(originalParent, 0.38f);
        _originalHomeCaptured = true;
    }

    private void EnsureOriginalHomeCaptured()
    {
        if (_originalHomeCaptured) return;
        _originalParent = transform.parent;
        _originalHomePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _originalScale = Mathf.Abs(transform.localScale.x);
        _originalHomePlayerScale = ZoneTransitionManager25D.GetExpectedPlayerScaleForRoot(_originalParent, 0.38f);
        _originalHomeCaptured = true;
    }

    public void DismissToDefaultPosition()
    {
        EnsureOriginalHomeCaptured();
        _recruited = false;
        _waiting = false;
        _currentTarget = null;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _isCastingHeal = false;
        _healAnimTime = 0f;
        _walkAnimTime = 0f;
        _patrolIndex = 0;
        _patrolPauseTimer = 0f;
        if (_originalParent != null && transform.parent != _originalParent)
        {
            transform.SetParent(_originalParent, false);
        }
        transform.localPosition = new Vector3(_originalHomePos.x, _originalHomePos.y, 0f);
        if (_originalScale > 0.01f)
            transform.localScale = new Vector3(_originalScale, _originalScale, 1f);
        _homePos = _originalHomePos;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    public void ResetForNewGame(Transform originalParent, Vector2 originalHomePos)
    {
        SetOriginalHome(originalParent, originalHomePos);
        if (originalParent != null && transform.parent != originalParent)
        {
            transform.SetParent(originalParent, false);
        }
        transform.localPosition = new Vector3(originalHomePos.x, originalHomePos.y, 0f);
        if (_originalScale > 0.01f)
            transform.localScale = new Vector3(_originalScale, _originalScale, 1f);
        _homePos = originalHomePos;
        _recruited = false;
        _waiting = false;
        _duelWon = false;
        _inDuel = false;
        _currentTarget = null;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _isCastingHeal = false;
        _healAnimTime = 0f;
        _healCooldownTimer = 0f;
        _walkAnimTime = 0f;
        _duelHp = duelMaxHp;
        _patrolIndex = 0;
        _patrolPauseTimer = 0f;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    public static int CountRecruitedCompanions()
    {
        CompanionNPC25D[] all = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Include);
        int count = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].IsRecruited) count++;
        }
        return count;
    }

    public void RelocateToZone(Transform newParent, Vector2 newLocalPos)
    {
        if (newParent == null) return;
        EnsureOriginalHomeCaptured();
        transform.SetParent(newParent, false);
        transform.localPosition = new Vector3(newLocalPos.x, newLocalPos.y, 0f);
        transform.localRotation = Quaternion.identity;
        // Keep each companion's height ratio relative to the player identical across all maps
        // (e.g. FantasiaCity 0.38 <-> FantasiaCastle/ArenaKeep/Prison 0.64).
        float destPlayerScale = ZoneTransitionManager25D.GetExpectedPlayerScaleForRoot(newParent, _originalHomePlayerScale);
        if (destPlayerScale > 0.01f && _originalHomePlayerScale > 0.01f && _originalScale > 0.01f)
        {
            float scaled = _originalScale * (destPlayerScale / _originalHomePlayerScale);
            transform.localScale = new Vector3(scaled, scaled, 1f);
        }
        _homePos = newLocalPos;
        _currentTarget = null;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _walkAnimTime = 0f;
        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (spriteRenderer != null) _baseColor = spriteRenderer.color;
        EnsureOriginalHomeCaptured();
        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _duelHp = duelMaxHp;
        _pillBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.90f));
        _duelBarBgTex = MakeTex(new Color(0.08f, 0.07f, 0.12f, 0.90f));
        _duelBarFillTex = MakeTex(new Color(0.92f, 0.22f, 0.50f, 0.96f));
        _duelBarBorderTex = MakeTex(new Color(0.94f, 0.78f, 0.34f, 0.95f));
        UpdateDepthSort();
        ApplyWalkFrame(0);
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
        if (_duelBarBgTex != null) Destroy(_duelBarBgTex);
        if (_duelBarFillTex != null) Destroy(_duelBarFillTex);
        if (_duelBarBorderTex != null) Destroy(_duelBarBorderTex);
        if (_holyRingSprite != null) Destroy(_holyRingSprite);
        if (_holyRingTex != null) Destroy(_holyRingTex);
        for (int i = 0; i < _activeHealRings.Count; i++)
        {
            if (_activeHealRings[i].go != null) Destroy(_activeHealRings[i].go);
        }
        _activeHealRings.Clear();
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }

    private string StripPrefix(string line)
    {
        if (string.IsNullOrEmpty(line)) return "";
        int colon = line.IndexOf(':');
        return (colon > 0 && colon < 32) ? line.Substring(colon + 1).Trim() : line;
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy)
        {
            _inRange = false;
            if (_inDuel) CancelDuelReset(silent: true);
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        if (_attackCooldownTimer > 0f) _attackCooldownTimer -= Time.deltaTime;
        if (_healCooldownTimer > 0f) _healCooldownTimer -= Time.deltaTime;
        if (_playerAttackCooldown > 0f) _playerAttackCooldown -= Time.deltaTime;
        TickHolyHealRings(Time.deltaTime);

        if (_duelHitFlashTimer > 0f)
        {
            _duelHitFlashTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _duelHitFlashTimer > 0f ? new Color(1f, 0.45f, 0.55f, 1f) : _baseColor;
            }
        }

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        // Active Arena Duel combat mode
        if (_inDuel)
        {
            _inRange = false;
            if (drawerOpen) drawer.Close(this);
            UpdateDuelCombat(drawer);
            UpdateDepthSort();
            return;
        }

        if (playerTransform != null && playerTransform.parent == transform.parent)
        {
            float distP = Vector2.Distance(
                new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
                new Vector2(transform.localPosition.x, transform.localPosition.y)
            );
            _inRange = distP <= interactRadius;

            if (_inRange)
            {
                if (drawerOpen)
                {
                    if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                    {
                        AdvanceLine(drawer);
                    }
                }
                else if (hud == null || !hud.IsAnyPanelOpen)
                {
                    string shownName = StoryDialogue25D.ResolveNpcDisplayName(this, npcName);
                    string shownLabel = !string.IsNullOrEmpty(promptLabel) && promptLabel.StartsWith("[E] ")
                        ? "[E] " + shownName
                        : promptLabel;
                    InteractionMenu25D.EnsureInstance(hud).Register(this, shownLabel, () =>
                    {
                        if (playerTransform != null)
                        {
                            FaceVector(new Vector2(
                                playerTransform.localPosition.x - transform.localPosition.x,
                                playerTransform.localPosition.y - transform.localPosition.y
                            ));
                        }
                        ApplyWalkFrame(0);
                        OpenDrawer(drawer);
                    });
                }
            }
            else if (drawerOpen)
            {
                drawer.Close(this);
                drawerOpen = false;
            }
        }
        else
        {
            _inRange = false;
            if (drawerOpen) drawer.Close(this);
        }

        if (drawerOpen)
        {
            UpdateDepthSort();
            return;
        }

        // Handle ongoing healer staff cast animation
        if (_isCastingHeal)
        {
            _healAnimTime += Time.deltaTime * healFps;
            int frame = Mathf.FloorToInt(_healAnimTime);
            if (!_healAppliedThisCast && frame >= 3)
            {
                _healAppliedThisCast = true;
                ApplyHealToPlayer();
            }
            if (frame >= 8)
            {
                _isCastingHeal = false;
                _healAnimTime = 0f;
                ApplyWalkFrame(0);
            }
            else
            {
                ApplyAttackFrame(frame);
            }
            UpdateDepthSort();
            return;
        }

        // Handle ongoing sword slash animation
        if (_isAttacking)
        {
            _attackAnimTime += Time.deltaTime * attackFps;
            int frame = Mathf.FloorToInt(_attackAnimTime);
            if (!_hitAppliedThisSwing && frame >= 3)
            {
                _hitAppliedThisSwing = true;
                if (_currentTarget != null && _currentTarget.IsAlive)
                {
                    Vector2 dir = new Vector2(
                        _currentTarget.transform.localPosition.x - transform.localPosition.x,
                        _currentTarget.transform.localPosition.y - transform.localPosition.y
                    );
                    if (dir.magnitude <= attackRange * 1.45f)
                    {
                        _currentTarget.TakeExternalDamage(attackDamage, dir, npcName, grantReward: _recruited);
                    }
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

        if (_recruited && !_waiting && playerTransform != null && playerTransform.parent == transform.parent)
        {
            Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
            Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
            bool hasSlot = TryGetFormationTarget(pPos, out Vector2 slotTarget);
            Vector2 followTarget = hasSlot ? slotTarget : pPos;
            float arrivalDist = hasSlot ? 0.14f : followDistance;
            Vector2 toTarget = followTarget - pos;
            float distToTarget = toTarget.magnitude;
            float distToPlayer = Vector2.Distance(pos, pPos);
            float leashDist = Mathf.Max(followDistance * 1.6f, 1.85f);

            // 1. Always prioritize staying with / catching up to the player's formation slot first!
            if (distToPlayer > leashDist && distToTarget > arrivalDist)
            {
                _currentTarget = null;
                Vector2 dir = toTarget / distToTarget;
                float moveCap = hasSlot ? distToTarget : Mathf.Max(0f, distToTarget - followDistance * 0.9f);
                float step = Mathf.Min(moveSpeed * Time.deltaTime, moveCap);
                pos += dir * Mathf.Max(0f, step);
                transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                FaceVector(dir);
                _walkAnimTime += Time.deltaTime * walkFps;
                ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
            }
            else
            {
                // Healer-only companions NEVER chase or attack monsters; they support & heal the player!
                if (isHealerOnly)
                {
                    bool playerLowHp = inventory != null && !inventory.IsDead &&
                        inventory.Hp < Mathf.RoundToInt(inventory.MaxHp * healHpThresholdRatio);
                    if (playerLowHp && _healCooldownTimer <= 0f && distToPlayer <= followDistance * 2.6f + 1.5f)
                    {
                        FaceVector(pPos - pos);
                        StartHealCast();
                        UpdateDepthSort();
                        return;
                    }
                    _currentTarget = null;
                    if (distToTarget > arrivalDist)
                    {
                        Vector2 dir = toTarget / distToTarget;
                        float moveCap = hasSlot ? distToTarget : Mathf.Max(0f, distToTarget - followDistance * 0.9f);
                        float step = Mathf.Min(moveSpeed * Time.deltaTime, moveCap);
                        pos += dir * Mathf.Max(0f, step);
                        transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                        FaceVector(dir);
                        _walkAnimTime += Time.deltaTime * walkFps;
                        ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                    }
                    else
                    {
                        _walkAnimTime = 0f;
                        FaceVector(pPos - pos);
                        ApplyWalkFrame(0);
                    }
                    UpdateDepthSort();
                    return;
                }

                // 2. Only engage monsters that are right next to the player while keeping close
                WolfEnemy25D wolf = FindNearestWolf();
                float maxEnemyDistFromPlayer = Mathf.Max(followDistance * 2.2f, 2.2f);
                bool wolfCloseToPlayer = wolf != null &&
                    Vector2.Distance(pPos, new Vector2(wolf.transform.localPosition.x, wolf.transform.localPosition.y)) <= maxEnemyDistFromPlayer;

                if (wolfCloseToPlayer)
                {
                    _currentTarget = wolf;
                    Vector2 wPos = new Vector2(wolf.transform.localPosition.x, wolf.transform.localPosition.y);
                    Vector2 toWolf = wPos - pos;
                    float distW = toWolf.magnitude;

                    if (distW <= attackRange)
                    {
                        FaceVector(toWolf);
                        if (_attackCooldownTimer <= 0f)
                        {
                            _isAttacking = true;
                            _attackAnimTime = 0f;
                            _hitAppliedThisSwing = false;
                            _attackCooldownTimer = attackCooldown;
                            ApplyAttackFrame(0);
                        }
                        else
                        {
                            ApplyWalkFrame(0);
                        }
                    }
                    else
                    {
                        Vector2 dir = toWolf / distW;
                        pos += dir * (moveSpeed * Time.deltaTime);
                        transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                        FaceVector(dir);
                        _walkAnimTime += Time.deltaTime * walkFps;
                        ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                    }
                }
                else if (distToTarget > arrivalDist)
                {
                    _currentTarget = null;
                    Vector2 dir = toTarget / distToTarget;
                    float moveCap = hasSlot ? distToTarget : Mathf.Max(0f, distToTarget - followDistance * 0.9f);
                    float step = Mathf.Min(moveSpeed * Time.deltaTime, moveCap);
                    pos += dir * Mathf.Max(0f, step);
                    transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    FaceVector(dir);
                    _walkAnimTime += Time.deltaTime * walkFps;
                    ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                }
                else
                {
                    _currentTarget = null;
                    _walkAnimTime = 0f;
                    FaceVector(pPos - pos);
                    ApplyWalkFrame(0);
                }
            }
        }
        else if (!_recruited && fightBeforeRecruit)
        {
            // Guard mode before recruit (e.g., Goblin Slayer fighting goblins at camp)
            WolfEnemy25D wolf = FindNearestWolf();
            if (wolf != null)
            {
                _currentTarget = wolf;
                Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
                Vector2 wPos = new Vector2(wolf.transform.localPosition.x, wolf.transform.localPosition.y);
                Vector2 toWolf = wPos - pos;
                float distW = toWolf.magnitude;

                if (distW <= attackRange)
                {
                    FaceVector(toWolf);
                    if (_attackCooldownTimer <= 0f)
                    {
                        _isAttacking = true;
                        _attackAnimTime = 0f;
                        _hitAppliedThisSwing = false;
                        _attackCooldownTimer = attackCooldown;
                        ApplyAttackFrame(0);
                    }
                    else
                    {
                        ApplyWalkFrame(0);
                    }
                }
                else
                {
                    Vector2 dir = toWolf / distW;
                    pos += dir * (moveSpeed * Time.deltaTime);
                    transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    FaceVector(dir);
                    _walkAnimTime += Time.deltaTime * walkFps;
                    ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                }
            }
            else
            {
                // Return to guard spot while waiting for goblins to respawn
                Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
                Vector2 toHome = _homePos - pos;
                float distH = toHome.magnitude;
                if (distH > 0.18f)
                {
                    Vector2 dir = toHome / distH;
                    pos += dir * (moveSpeed * 0.72f * Time.deltaTime);
                    transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    FaceVector(dir);
                    _walkAnimTime += Time.deltaTime * walkFps;
                    ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                }
                else
                {
                    _walkAnimTime = 0f;
                    ApplyWalkFrame(0);
                }
            }
        }
        else if (!_recruited && idlePatrolWaypoints != null && idlePatrolWaypoints.Length >= 2)
        {
            if (_inRange && playerTransform != null)
            {
                FaceVector(new Vector2(
                    playerTransform.localPosition.x - transform.localPosition.x,
                    playerTransform.localPosition.y - transform.localPosition.y
                ));
                ApplyWalkFrame(0);
            }
            else if (_patrolPauseTimer > 0f)
            {
                _patrolPauseTimer -= Time.deltaTime;
                _walkAnimTime = 0f;
                ApplyWalkFrame(0);
            }
            else
            {
                Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
                Vector2 target = idlePatrolWaypoints[_patrolIndex % idlePatrolWaypoints.Length];
                Vector2 toTarget = target - pos;
                float d = toTarget.magnitude;
                if (d <= 0.14f)
                {
                    _patrolIndex = (_patrolIndex + 1) % idlePatrolWaypoints.Length;
                    _patrolPauseTimer = Random.Range(idlePatrolPauseMin, idlePatrolPauseMax);
                    _walkAnimTime = 0f;
                    ApplyWalkFrame(0);
                }
                else
                {
                    Vector2 dir = toTarget / d;
                    pos += dir * (idlePatrolSpeed * Time.deltaTime);
                    transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    FaceVector(dir);
                    _walkAnimTime += Time.deltaTime * walkFps;
                    ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                }
            }
        }
        else if (playerTransform != null && _inRange)
        {
            FaceVector(new Vector2(
                playerTransform.localPosition.x - transform.localPosition.x,
                playerTransform.localPosition.y - transform.localPosition.y
            ));
            ApplyWalkFrame(0);
        }

        UpdateDepthSort();
    }

    private WolfEnemy25D FindNearestWolf()
    {
        WolfEnemy25D locked = TargetLockSystem25D.LockedWolf;
        if (_recruited && locked != null && locked.IsAlive && locked.transform.parent == transform.parent)
        {
            Vector2 lockedPos = new Vector2(locked.transform.localPosition.x, locked.transform.localPosition.y);
            if (Vector2.Distance(new Vector2(transform.localPosition.x, transform.localPosition.y), lockedPos) <= combatSearchRadius * 1.4f)
            {
                return locked;
            }
        }

        WolfEnemy25D[] wolves = FindObjectsByType<WolfEnemy25D>();
        WolfEnemy25D best = null;
        WolfEnemy25D bestPreferred = null;
        float bestDist = combatSearchRadius;
        float bestPreferredDist = combatSearchRadius;
        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        bool hasPreferred = !string.IsNullOrEmpty(preferredTargetName);

        for (int i = 0; i < wolves.Length; i++)
        {
            WolfEnemy25D w = wolves[i];
            if (w == null || !w.IsAlive || w.transform.parent != transform.parent) continue;
            Vector2 wPos = new Vector2(w.transform.localPosition.x, w.transform.localPosition.y);
            if (!_recruited && fightBeforeRecruit && Vector2.Distance(_homePos, wPos) > guardRadius) continue;

            float d = Vector2.Distance(pos, wPos);
            if (hasPreferred && w.EnemyName == preferredTargetName)
            {
                if (d < bestPreferredDist)
                {
                    bestPreferredDist = d;
                    bestPreferred = w;
                }
            }
            if (d < bestDist)
            {
                bestDist = d;
                best = w;
            }
        }
        return bestPreferred != null ? bestPreferred : best;
    }

    public void StartArrangedDuel(Vector2 enemyRingLocalPos)
    {
        if (_inDuel || _recruited) return;
        transform.localPosition = new Vector3(enemyRingLocalPos.x, enemyRingLocalPos.y, 0f);
        StartDuel(NPCDrawer25D.Instance);
    }

    private void StartDuel(NPCDrawer25D drawer)
    {
        if (drawer != null) drawer.Close(this);
        _inDuel = true;
        _recruited = false;
        _waiting = false;
        _duelHp = GameSaveSystem25D.ScaleEnemyHp(duelMaxHp);
        _isAttacking = false;
        _attackAnimTime = 0f;
        _hitAppliedThisSwing = false;
        _attackCooldownTimer = 0.45f;
        _playerAttackCooldown = 0.15f;
        _duelHitFlashTimer = 0f;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        if (hud != null)
        {
            string shout = !string.IsNullOrEmpty(duelStartMessage)
                ? $"{npcName}: \"{duelStartMessage}\" — Dùng [J/Space/K] hoặc chạm vào đối thủ để đánh!"
                : $"Thách đấu {npcName} bắt đầu! Dùng [J/Space/K] hoặc chạm vào đối thủ để đánh!";
            hud.ShowToast(shout);
        }
    }

    private void CancelDuelReset(bool silent)
    {
        _inDuel = false;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _duelHp = GameSaveSystem25D.ScaleEnemyHp(duelMaxHp);
        _duelHitFlashTimer = 0f;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        transform.localPosition = new Vector3(_homePos.x, _homePos.y, 0f);
        ApplyWalkFrame(0);
        if (!silent && hud != null)
        {
            hud.ShowToast($"Trận thách đấu với {npcName} đã kết thúc.");
        }
    }

    private void UpdateDuelCombat(NPCDrawer25D drawer)
    {
        bool validOpponent = playerTransform != null &&
                             playerTransform.parent == transform.parent &&
                             playerTransform.gameObject.activeInHierarchy &&
                             (inventory == null || !inventory.IsDead);
        if (!validOpponent)
        {
            CancelDuelReset(silent: inventory != null && inventory.IsDead);
            return;
        }

        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        Vector2 toPlayer = pPos - pos;
        float distP = toPlayer.magnitude;

        // 1. Check player melee/punch hit against the champion
        if (CheckPlayerDuelHit(toPlayer, distP, drawer))
        {
            return;
        }

        // 2. Continue champion attack animation and apply hit on slash impact frame
        if (_isAttacking)
        {
            _attackAnimTime += Time.deltaTime * attackFps;
            int frame = Mathf.FloorToInt(_attackAnimTime);
            if (!_hitAppliedThisSwing && frame >= 3)
            {
                _hitAppliedThisSwing = true;
                float hitDist = Vector2.Distance(
                    new Vector2(transform.localPosition.x, transform.localPosition.y),
                    new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y)
                );
                if (hitDist <= duelAttackRange * 1.40f && inventory != null && !inventory.IsDead)
                {
                    int dmg = inventory.TakeDamage(GameSaveSystem25D.ScaleEnemyAtk(duelAttackDamage));
                    if (hud != null) hud.ShowToast($"{npcName} tấn công (-{dmg} HP){inventory.FormatIncomingHitTag()}!");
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
            return;
        }

        // 3. Chase or initiate combo slash
        if (distP <= duelAttackRange)
        {
            FaceVector(toPlayer);
            if (_attackCooldownTimer <= 0f)
            {
                _isAttacking = true;
                _attackAnimTime = 0f;
                _hitAppliedThisSwing = false;
                _attackCooldownTimer = duelAttackCooldown;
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
            pos += dir * (duelMoveSpeed * Time.deltaTime);
            transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            FaceVector(dir);
            _walkAnimTime += Time.deltaTime * walkFps;
            ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
        }
    }

    private PlayerSpriteAnimator25D _cachedPlayerAnimator;

    private bool CheckPlayerDuelHit(Vector2 toPlayer, float dist, NPCDrawer25D drawer)
    {
        if (_playerAttackCooldown > 0f) return false;
        if (_cachedPlayerAnimator == null && playerTransform != null)
            _cachedPlayerAnimator = playerTransform.GetComponent<PlayerSpriteAnimator25D>();
        float maxReach = _cachedPlayerAnimator != null ? _cachedPlayerAnimator.GetEffectiveMeleeReach(false) : 0.72f;
        if (dist > maxReach) return false;
        if (hud != null && hud.IsAnyPanelOpen) return false;
        if (TargetLockSystem25D.ConsumedWorldClickThisFrame || TargetLockSystem25D.ShouldIgnoreManualHitFor(this)) return false;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool punch = (kb != null && (kb.jKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                     MobileControls25D.AttackPressedThisFrame;
        bool melee = (kb != null && kb.kKey.wasPressedThisFrame) ||
                     (!MobileControls25D.IsPointerOverControl && mouse != null && mouse.rightButton.wasPressedThisFrame) ||
                     MobileControls25D.MeleePressedThisFrame;

        bool hasWeapon = inventory != null && inventory.HasEquippedWeapon;
        bool isMeleeHit = melee || (punch && hasWeapon);
        if (!punch && !melee) return false;
        if (melee && !hasWeapon) return false;

        _playerAttackCooldown = 0.28f;
        int atk = inventory != null ? inventory.TotalAttack : 5;
        int dmg = isMeleeHit ? atk + 4 : atk;
        _duelHp = Mathf.Max(0, _duelHp - dmg);
        _duelHitFlashTimer = 0.16f;

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Vector2 knock = -toPlayer.normalized * 0.20f;
            transform.localPosition = new Vector3(
                transform.localPosition.x + knock.x,
                transform.localPosition.y + knock.y,
                0f
            );
        }

        if (_duelHp <= 0)
        {
            OnDuelVictory(drawer);
            return true;
        }

        if (hud != null) hud.ShowToast($"Đánh trúng {npcName} (-{dmg} HP)");
        return false;
    }

    private void OnDuelVictory(NPCDrawer25D drawer)
    {
        bool firstWin = !_duelWon;
        _inDuel = false;
        _duelWon = true;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _duelHitFlashTimer = 0f;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        if (playerTransform != null)
        {
            FaceVector(new Vector2(
                playerTransform.localPosition.x - transform.localPosition.x,
                playerTransform.localPosition.y - transform.localPosition.y
            ));
        }
        ApplyWalkFrame(0);

        if (firstWin)
        {
            OnAnyDuelWon?.Invoke(gameObject.name, npcName);
            bool leveledUp = inventory != null && inventory.AddExpAndGold(duelExpReward, duelGoldReward);
            if (hud != null)
            {
                string msg = leveledUp
                    ? $"Chiến thắng {npcName}! +{duelExpReward} EXP • +{duelGoldReward:N0} G • LÊN CẤP! Đã mở khóa Mời đồng hành!"
                    : $"Chiến thắng {npcName}! +{duelExpReward} EXP • +{duelGoldReward:N0} G — Đã mở khóa Mời đồng hành!";
                hud.ShowToast(msg);
            }
        }
        else
        {
            if (inventory != null) inventory.AddExpAndGold(40, 25);
            if (hud != null) hud.ShowToast($"Chiến thắng trận tái đấu với {npcName}! (+40 EXP • +25 G)");
        }

        if (drawer != null)
        {
            OpenDrawer(drawer, overrideMessage: duelVictoryDialogue);
        }
    }

    private string[] GetActiveDialogueLines()
    {
        if (requireDuelToRecruit && _duelWon && postDuelDialogueLines != null && postDuelDialogueLines.Length > 0)
        {
            return postDuelDialogueLines;
        }
        return dialogueLines;
    }

    private void OpenDrawer(NPCDrawer25D drawer, string overrideMessage = null)
    {
        string[] activeLines = GetActiveDialogueLines();
        int currentCount = CountRecruitedCompanions();
        string baseMsg = !string.IsNullOrEmpty(overrideMessage)
            ? overrideMessage
            : ((activeLines != null && activeLines.Length > 0)
                ? StripPrefix(activeLines[_lineIndex % activeLines.Length])
                : "Xin chào!");
        string msg = $"{baseMsg}\n(Đồng hành hiện tại: {currentCount}/{MaxRecruitedCompanions})";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();
        bool duelLocked = requireDuelToRecruit && !_duelWon;

        if (duelLocked)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Thách đấu!", () => StartDuel(drawer), primary: true));
            actions.Add(new NPCDrawer25D.DrawerAction("Mời đồng hành (Cần thắng)", () =>
            {
                drawer.SetMessage(duelLockedRecruitMessage);
                if (hud != null) hud.ShowToast($"Phải thách đấu thắng {npcName} mới có thể mời đồng hành!");
            }));
        }
        else if (!_recruited)
        {
            bool teamFull = currentCount >= MaxRecruitedCompanions;
            string inviteLabel = teamFull
                ? $"Mời đồng hành (Đầy {currentCount}/{MaxRecruitedCompanions})"
                : "Mời đồng hành";
            actions.Add(new NPCDrawer25D.DrawerAction(inviteLabel, () =>
            {
                int latestCount = CountRecruitedCompanions();
                if (latestCount >= MaxRecruitedCompanions)
                {
                    string fullMsg = $"Đã đạt giới hạn tối đa {MaxRecruitedCompanions}/{MaxRecruitedCompanions} đồng hành! Hãy cho một đồng hành rời nhóm trước khi mời {npcName}.";
                    drawer.SetMessage(fullMsg);
                    if (hud != null) hud.ShowToast($"Nhóm đã đầy ({MaxRecruitedCompanions}/{MaxRecruitedCompanions})! Hãy cho 1 đồng hành rời nhóm trước.");
                    return;
                }
                _recruited = true;
                _waiting = false;
                OnAnyCompanionRecruited?.Invoke(gameObject.name, npcName);
                int newCount = latestCount + 1;
                if (hud != null) hud.ShowToast($"{npcName} đã gia nhập đồng hành! ({newCount}/{MaxRecruitedCompanions})");
                OpenDrawer(drawer, overrideMessage: recruitMessage);
            }, primary: !teamFull));
            if (requireDuelToRecruit)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Tái đấu giao hữu", () => StartDuel(drawer)));
            }
        }
        else if (!_waiting)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Chờ tại đây", () =>
            {
                _waiting = true;
                if (hud != null) hud.ShowToast($"{npcName} đang chờ tại đây.");
                OpenDrawer(drawer, overrideMessage: "Được rồi, ta sẽ đứng canh ở đây. Khi nào cần cứ gọi!");
            }));
            actions.Add(new NPCDrawer25D.DrawerAction("Cho rời nhóm", () =>
            {
                DismissToDefaultPosition();
                int leftCount = CountRecruitedCompanions();
                drawer.Close(this);
                if (hud != null) hud.ShowToast($"{npcName} đã rời nhóm và trở về vị trí mặc định ({leftCount}/{MaxRecruitedCompanions}).");
            }));
        }
        else
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Đi cùng tớ", () =>
            {
                _waiting = false;
                if (hud != null) hud.ShowToast($"{npcName} tiếp tục đồng hành!");
                OpenDrawer(drawer, overrideMessage: "Sẵn sàng rồi! Lên đường thôi.");
            }, primary: true));
            actions.Add(new NPCDrawer25D.DrawerAction("Cho rời nhóm", () =>
            {
                DismissToDefaultPosition();
                int leftCount = CountRecruitedCompanions();
                drawer.Close(this);
                if (hud != null) hud.ShowToast($"{npcName} đã rời nhóm và trở về vị trí mặc định ({leftCount}/{MaxRecruitedCompanions}).");
            }));
            if (requireDuelToRecruit)
            {
                actions.Add(new NPCDrawer25D.DrawerAction("Tái đấu giao hữu", () => StartDuel(drawer)));
            }
        }

        if (isHealerOnly)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Hồi máu cho tôi", () =>
            {
                if (inventory == null || inventory.IsDead) return;
                if (inventory.Hp >= inventory.MaxHp && inventory.Stamina >= inventory.MaxStamina)
                {
                    drawer.SetMessage("HP và Thể lực của anh vẫn đang đầy rồi ạ!");
                    return;
                }
                if (_healCooldownTimer > 0f)
                {
                    drawer.SetMessage($"Em đang gom lại linh lực, chờ khoảng {_healCooldownTimer:F1}s nữa nhé!");
                    return;
                }
                drawer.Close(this);
                if (playerTransform != null)
                {
                    FaceVector(new Vector2(
                        playerTransform.localPosition.x - transform.localPosition.x,
                        playerTransform.localPosition.y - transform.localPosition.y));
                }
                StartHealCast();
            }, primary: inventory != null && inventory.Hp < inventory.MaxHp));
        }
        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = (walkSE != null && walkSE.Length > 0 && walkSE[0] != null) ? walkSE[0]
            : ((walkSW != null && walkSW.Length > 0 && walkSW[0] != null) ? walkSW[0]
                : (spriteRenderer != null ? spriteRenderer.sprite : null));
        drawer.Open(this, StoryDialogue25D.ResolveNpcDisplayName(this, npcName), msg, portrait, actions);
    }

    private void StartHealCast()
    {
        _isCastingHeal = true;
        _healAnimTime = 0f;
        _healAppliedThisCast = false;
        _healCooldownTimer = healCooldown;
        ApplyAttackFrame(0);
    }

    private void ApplyHealToPlayer()
    {
        if (inventory == null || inventory.IsDead) return;
        int beforeHp = inventory.Hp;
        int beforeStam = inventory.Stamina;
        inventory.RestoreVitals(healAmount, healStaminaAmount, 0);
        int gainedHp = inventory.Hp - beforeHp;
        int gainedStam = inventory.Stamina - beforeStam;
        if (playerTransform != null && playerTransform.parent == transform.parent)
        {
            SpawnHolyHealRing(new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y));
        }
        if (hud != null)
        {
            string note = gainedStam > 0 ? $" • +{gainedStam} TL" : "";
            hud.ShowToast($"✨ {npcName} niệm Thánh Quang hồi phục! (+{(gainedHp > 0 ? gainedHp : healAmount)} HP{note})", 2.8f);
        }
    }

    private void SpawnHolyHealRing(Vector2 localPos)
    {
        if (transform.parent == null) return;
        if (_holyRingSprite == null)
        {
            const int sz = 64;
            _holyRingTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.72f) / 0.24f);
                    float core = Mathf.Clamp01((0.55f - d) / 0.55f) * 0.35f;
                    float a = Mathf.Clamp01(ring * 0.92f + core);
                    _holyRingTex.SetPixel(x, y, new Color(1f, 0.92f, 0.48f, a));
                }
            }
            _holyRingTex.Apply();
            _holyRingSprite = Sprite.Create(_holyRingTex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
        }

        GameObject go = new GameObject("HolyHealRingFX");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y + 0.16f, 0f);
        go.transform.localScale = Vector3.one * 0.45f;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _holyRingSprite;
        sr.color = new Color(1f, 0.94f, 0.56f, 0.90f);
        if (spriteRenderer != null && spriteRenderer.sharedMaterial != null)
            sr.sharedMaterial = spriteRenderer.sharedMaterial;
        sr.sortingOrder = -Mathf.RoundToInt(localPos.y * sortScale) + 25;
        _activeHealRings.Add(new HealRingFx { go = go, sr = sr, age = 0f, life = 0.65f });
    }

    private void TickHolyHealRings(float dt)
    {
        for (int i = _activeHealRings.Count - 1; i >= 0; i--)
        {
            HealRingFx fx = _activeHealRings[i];
            fx.age += dt;
            if (fx.go == null || fx.age >= fx.life)
            {
                if (fx.go != null) Destroy(fx.go);
                _activeHealRings.RemoveAt(i);
                continue;
            }
            float t = fx.age / fx.life;
            fx.go.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.85f, 1f - (1f - t) * (1f - t));
            fx.sr.color = new Color(1f, 0.94f, 0.56f, (1f - t) * 0.90f);
        }
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        string[] activeLines = GetActiveDialogueLines();
        if (activeLines == null || activeLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % activeLines.Length;
        drawer.SetMessage(StripPrefix(activeLines[_lineIndex]));
    }

    private void FaceVector(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        if (dir.y >= 0f) _facing = dir.x >= 0f ? 2 : 3;
        else _facing = dir.x >= 0f ? 0 : 1;
    }

    private void ApplyWalkFrame(int rawIdx)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = _facing == 0 ? walkSE : (_facing == 1 ? walkSW : (_facing == 2 ? walkNE : walkNW));
        if (set == null || set.Length == 0) return;
        Sprite s = set[Mathf.Abs(rawIdx) % set.Length];
        if (s != null) spriteRenderer.sprite = s;
    }

    private void ApplyAttackFrame(int rawIdx)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = _facing == 0 ? attackSE : (_facing == 1 ? attackSW : (_facing == 2 ? attackNE : attackNW));
        if (set == null || set.Length == 0) { ApplyWalkFrame(0); return; }
        Sprite s = set[Mathf.Clamp(rawIdx, 0, set.Length - 1)];
        if (s != null) spriteRenderer.sprite = s;
    }

    private void LateUpdate()
    {
        if (!IsActivelyFollowing || !gameObject.activeInHierarchy) return;
        ApplyCompanionSeparation(Time.deltaTime);
        UpdateDepthSort();
    }

    private bool TryGetFormationTarget(Vector2 playerPos, out Vector2 slotTarget)
    {
        _scratchFollowers.Clear();
        Transform myParent = transform.parent;
        for (int i = 0; i < ActiveInstances.Count; i++)
        {
            CompanionNPC25D c = ActiveInstances[i];
            if (c != null && c.gameObject.activeInHierarchy && c.transform.parent == myParent && c.IsActivelyFollowing)
            {
                _scratchFollowers.Add(c);
            }
        }

        int count = _scratchFollowers.Count;
        if (count < 2)
        {
            slotTarget = playerPos;
            return false;
        }

        _scratchFollowers.Sort((a, b) => a._orderId.CompareTo(b._orderId));
        int idx = _scratchFollowers.IndexOf(this);
        if (idx < 0)
        {
            slotTarget = playerPos;
            return false;
        }

        float scaleFactor = Mathf.Clamp(Mathf.Abs(transform.localScale.x) / 0.46f, 0.95f, 1.55f);
        Vector2 offset;
        if (idx < FormationSlots.Length && count <= FormationSlots.Length)
        {
            offset = FormationSlots[idx] * scaleFactor;
        }
        else
        {
            float angle = (Mathf.PI * 2f * idx) / count + Mathf.PI * 0.25f;
            offset = new Vector2(Mathf.Cos(angle) * 1.15f, Mathf.Sin(angle) * 0.72f) * scaleFactor;
        }

        slotTarget = playerPos + offset;
        return true;
    }

    public void ApplyCompanionSeparation(float dt)
    {
        Transform myParent = transform.parent;
        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 push = Vector2.zero;
        float myScale = Mathf.Abs(transform.localScale.x);

        // Separate smoothly & firmly from all other companions in the same zone
        for (int i = 0; i < ActiveInstances.Count; i++)
        {
            CompanionNPC25D other = ActiveInstances[i];
            if (other == null || other == this || !other.gameObject.activeInHierarchy || other.transform.parent != myParent)
                continue;
            if (other._inDuel) continue;

            Vector2 otherPos = new Vector2(other.transform.localPosition.x, other.transform.localPosition.y);
            Vector2 diff = pos - otherPos;
            float otherScale = Mathf.Abs(other.transform.localScale.x);
            float minSep = Mathf.Max(0.86f, (myScale + otherScale) * 0.95f);

            float dist = diff.magnitude;
            if (dist >= minSep) continue;

            Vector2 dir;
            if (dist > 0.0001f)
            {
                dir = diff / dist;
            }
            else
            {
                // Deterministic tie-breaker so identical-position spawns cleanly split apart
                float angle = ((_orderId * 73) % 360) * Mathf.Deg2Rad;
                if (_orderId < other._orderId) angle += Mathf.PI;
                dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            float share = other.IsActivelyFollowing ? 0.5f : 1.0f;
            push += dir * ((minSep - dist) * share);
        }

        // Also keep a small buffer from the player sprite when not attacking
        if (!_isAttacking && playerTransform != null && playerTransform.parent == myParent)
        {
            Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
            Vector2 diffP = pos - pPos;
            float minPlayerSep = Mathf.Max(0.58f, myScale * 1.15f);
            float distP = diffP.magnitude;
            if (distP < minPlayerSep)
            {
                Vector2 dirP = distP > 0.0001f ? diffP / distP : new Vector2(-1f, -0.25f).normalized;
                push += dirP * (minPlayerSep - distP);
            }
        }

        if (push.sqrMagnitude > 0.000001f)
        {
            // Respond immediately to deep overlaps while staying smooth during movement
            float maxStep = dt > 0f ? Mathf.Max(push.magnitude * 0.55f, 3.0f * dt) : push.magnitude;
            if (push.magnitude > maxStep) push = push.normalized * maxStep;
            pos += push;
            transform.localPosition = new Vector3(pos.x, pos.y, 0f);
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
        // Interaction prompts are rendered by centralized InteractionMenu25D.
        // During an Arena Duel, display a dramatic top-center champion HP bar!
        if (!_inDuel || !gameObject.activeInHierarchy) return;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        float bw = Mathf.Min(380f, safe.width - 40f);
        float bh = 18f;
        float sx = safe.x + (safe.width - bw) * 0.5f;
        float sy = safe.y + 28f;
        int curDuelMaxHp = GameSaveSystem25D.ScaleEnemyHp(duelMaxHp);
        float ratio = Mathf.Clamp01(_duelHp / (float)Mathf.Max(1, curDuelMaxHp));

        if (_duelBarBorderTex != null) GUI.DrawTexture(new Rect(sx - 3f, sy - 3f, bw + 6f, bh + 6f), _duelBarBorderTex);
        if (_duelBarBgTex != null) GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, bw + 2f, bh + 2f), _duelBarBgTex);
        if (_duelBarFillTex != null) GUI.DrawTexture(new Rect(sx, sy, bw * ratio, bh), _duelBarFillTex);

        GUIStyle lbl = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.92f, 0.72f) }
        };
        GUI.Label(new Rect(sx, sy - 20f, bw, 19f), $"THÁCH ĐẤU: {npcName}  ({_duelHp}/{curDuelMaxHp})", lbl);
        ResponsiveGUI25D.End(prevMatrix);
    }
}
