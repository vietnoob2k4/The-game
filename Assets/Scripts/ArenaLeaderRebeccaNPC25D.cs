using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Rebecca — Leader & Matchmaker of the Grand Royal Colosseum Arena (FantasiaArenaRoot).
/// Press [E] to speak with Rebecca, open the Arena Fighter Roster to arrange live duels
/// in the center dueling ring against any registered gladiator (including Rebecca herself
/// with her golden-blue slash attack animation!). Rewards EXP and Fantasia Gold (G) only.
/// </summary>
[DisallowMultipleComponent]
public class ArenaLeaderRebeccaNPC25D : MonoBehaviour
{
    [Serializable]
    public class ArenaFighterEntry
    {
        public string fighterId = "";
        public string displayName = "";
        public string title = "";
        [Range(1, 5)] public int difficultyStars = 2;
        public int maxHp = 120;
        public int attackDamage = 12;
        public float moveSpeed = 1.95f;
        public float attackRange = 1.15f;
        public float attackCooldown = 1.15f;
        public float walkFps = 9f;
        public float attackFps = 13f;
        public float scale = 0.45f;
        public int firstWinExp = 150;
        public int firstWinGold = 90;
        public bool isSelfRebecca;
        public bool linksToLiveArenaChampion;
        public CompanionNPC25D linkedLiveNpc;

        public Sprite[] walkSE;
        public Sprite[] walkSW;
        public Sprite[] walkNE;
        public Sprite[] walkNW;
        public Sprite[] attackSE;
        public Sprite[] attackSW;
        public Sprite[] attackNE;
        public Sprite[] attackNW;
    }

    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private FantasiaArenaMap25D arenaMap;
    [SerializeField] private CompanionNPC25D arenaChampionRef;
    [SerializeField] private Material spriteMaterial;

    [Header("Rebecca Sprites (8x4: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;
    [SerializeField] private Sprite[] attackSE;
    [SerializeField] private Sprite[] attackSW;
    [SerializeField] private Sprite[] attackNE;
    [SerializeField] private Sprite[] attackNW;

    [Header("NPC & Matchmaker Settings")]
    [SerializeField] private string npcName = "Rebecca";
    [SerializeField] private string promptLabel = "[E] Rebecca (Lãnh đạo)";
    [SerializeField, Min(0.5f)] private float interactRadius = 1.45f;
    [SerializeField] private float sortScale = 100f;
    [SerializeField] private string[] dialogueLines =
    {
        "Rebecca: Chào mừng đến Đấu trường Hoàng gia! Ta là Rebecca, lãnh đạo kiêm người điều phối mọi trận đấu tại đây.",
        "Rebecca: Ngươi muốn thử sức với đấu sĩ nào? Chỉ cần chọn trong danh sách, ta sẽ sắp xếp ngay trên võ đài trung tâm!",
        "Rebecca: Nếu đủ gan, ngươi cũng có thể trực tiếp thách đấu với ta — nhưng kiếm và khiên này không nương tay đâu."
    };

    [Header("Registered Arena Roster")]
    [SerializeField] private ArenaFighterEntry[] roster;

    private readonly HashSet<string> _defeatedIds = new HashSet<string>();
    private Vector2 _homeLocalPos;
    private bool _homeInitialized;
    private bool _inRange;
    private int _lineIndex;
    private int _facing = 1; // 0=SE, 1=SW, 2=NE, 3=NW

    // Roster Modal UI state
    private bool _rosterOpen;
    private Vector2 _rosterScroll;

    // Rebecca self-duel state
    private bool _inSelfDuel;
    private ArenaFighterEntry _selfEntry;
    private int _selfHp;
    private int _selfMaxHp = 185;
    private bool _isAttacking;
    private float _attackAnimTime;
    private float _attackCooldownTimer;
    private bool _hitAppliedThisSwing;
    private float _walkAnimTime;
    private float _playerAttackCooldown;
    private float _hitFlashTimer;
    private Color _baseColor = Color.white;

    // Active spawned gladiator (for non-Rebecca / non-live-champion matches)
    private ArenaGladiatorDuelist25D _activeSpawnedDuelist;

    // UI textures & styles
    private Texture2D _overlayTex;
    private Texture2D _panelTex;
    private Texture2D _cardTex;
    private Texture2D _borderTex;
    private Texture2D _goldTex;
    private Texture2D _btnBgTex;
    private Texture2D _btnHoverTex;
    private Texture2D _winBadgeTex;
    private Texture2D _barBgTex;
    private Texture2D _barFillTex;
    private GUIStyle _titleStyle;
    private GUIStyle _subStyle;
    private GUIStyle _nameStyle;
    private GUIStyle _metaStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _closeBtnStyle;
    private GUIStyle _barLblStyle;
    private GUIStyle _surrenderStyle;

    public bool IsRosterOpen => _rosterOpen;
    public bool IsInSelfDuel => _inSelfDuel && _selfHp > 0;
    public int SelfHp => _selfHp;
    public int SelfMaxHp => _selfMaxHp;
    public SpriteRenderer SpriteRenderer => spriteRenderer;

    public bool TakeSkillDamage(int dmg, Vector2 knockDir, string skillLabel)
    {
        if (!_inSelfDuel || _selfHp <= 0) return false;
        _selfHp = Mathf.Max(0, _selfHp - Mathf.Max(1, dmg));
        _hitFlashTimer = 0.16f;
        if (knockDir.sqrMagnitude > 0.0001f)
        {
            transform.localPosition = new Vector3(
                transform.localPosition.x + knockDir.x,
                transform.localPosition.y + knockDir.y,
                0f);
        }
        if (_selfHp <= 0)
        {
            ArenaFighterEntry wonEntry = _selfEntry ?? CreateFallbackSelfEntry();
            ResetFromSelfDuel(notify: false);
            GrantArenaVictoryReward(wonEntry);
            return true;
        }
        if (hud != null) hud.ShowToast($"{skillLabel} trúng Rebecca (-{dmg} HP)");
        return true;
    }
    public bool IsMatchActive
    {
        get
        {
            if (_inSelfDuel || _activeSpawnedDuelist != null) return true;
            if (arenaChampionRef != null && arenaChampionRef.IsInDuel) return true;
            if (roster != null)
            {
                for (int i = 0; i < roster.Length; i++)
                {
                    if (roster[i] != null && roster[i].linkedLiveNpc != null && roster[i].linkedLiveNpc.IsInDuel)
                        return true;
                }
            }
            return false;
        }
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (arenaMap == null && transform.parent != null) arenaMap = transform.parent.GetComponent<FantasiaArenaMap25D>();
        if (spriteRenderer != null) _baseColor = spriteRenderer.color;
        if (spriteMaterial == null && spriteRenderer != null) spriteMaterial = spriteRenderer.sharedMaterial;

        _homeLocalPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _homeInitialized = true;

        _overlayTex = MakeTex(new Color(0.02f, 0.02f, 0.05f, 0.68f));
        _panelTex = MakeTex(new Color(0.08f, 0.08f, 0.13f, 0.96f));
        _cardTex = MakeTex(new Color(0.13f, 0.13f, 0.20f, 0.96f));
        _borderTex = MakeTex(new Color(0.42f, 0.44f, 0.56f, 0.95f));
        _goldTex = MakeTex(new Color(0.92f, 0.74f, 0.30f, 0.98f));
        _btnBgTex = MakeTex(new Color(0.22f, 0.48f, 0.34f, 1f));
        _btnHoverTex = MakeTex(new Color(0.28f, 0.60f, 0.42f, 1f));
        _winBadgeTex = MakeTex(new Color(0.20f, 0.44f, 0.24f, 0.95f));
        _barBgTex = MakeTex(new Color(0.08f, 0.07f, 0.12f, 0.92f));
        _barFillTex = MakeTex(new Color(0.18f, 0.68f, 0.78f, 0.96f));

        ApplyWalkFrame(0);
        UpdateDepthSort();
    }

    private void OnDestroy()
    {
        if (_overlayTex != null) Destroy(_overlayTex);
        if (_panelTex != null) Destroy(_panelTex);
        if (_cardTex != null) Destroy(_cardTex);
        if (_borderTex != null) Destroy(_borderTex);
        if (_goldTex != null) Destroy(_goldTex);
        if (_btnBgTex != null) Destroy(_btnBgTex);
        if (_btnHoverTex != null) Destroy(_btnHoverTex);
        if (_winBadgeTex != null) Destroy(_winBadgeTex);
        if (_barBgTex != null) Destroy(_barBgTex);
        if (_barFillTex != null) Destroy(_barFillTex);
    }

    private void OnDisable()
    {
        CloseRoster();
        if (_activeSpawnedDuelist != null)
        {
            _activeSpawnedDuelist.ForceCancel();
            _activeSpawnedDuelist = null;
        }
        if (_inSelfDuel)
        {
            ResetFromSelfDuel(notify: false);
        }
        if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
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
            return;
        }

        if (_rosterOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseRoster();
            }
            UpdateDepthSort();
            return;
        }

        if (_inSelfDuel)
        {
            UpdateSelfDuel();
            UpdateDepthSort();
            return;
        }

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (playerTransform != null && playerTransform.parent == transform.parent)
        {
            Vector2 diff = new Vector2(
                playerTransform.localPosition.x - transform.localPosition.x,
                playerTransform.localPosition.y - transform.localPosition.y
            );
            float dist = diff.magnitude;
            _inRange = dist <= interactRadius && !IsMatchActive;

            if (dist <= interactRadius * 1.45f)
            {
                FaceVector(diff);
            }
            else if (!_inSelfDuel)
            {
                _facing = 1; // SW overlooking center ring
            }
            ApplyWalkFrame(0);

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
                    InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, () => OpenDrawer(drawer));
                }
            }
            else if (drawerOpen)
            {
                drawer.Close(this);
            }
        }
        else
        {
            _inRange = false;
            if (drawerOpen) drawer.Close(this);
        }

        UpdateDepthSort();
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Ngươi muốn ta sắp xếp trận đấu với đấu sĩ nào?";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Sắp xếp trận đấu", () =>
            {
                drawer.Close(this);
                OpenRoster();
            }, primary: true),
            new NPCDrawer25D.DrawerAction("Thách đấu Rebecca", () =>
            {
                drawer.Close(this);
                ArenaFighterEntry self = FindSelfEntry();
                if (self != null) StartMatch(self);
                else StartSelfDuel(CreateFallbackSelfEntry());
            }),
            new NPCDrawer25D.DrawerAction("Thách đấu Hổ", () =>
            {
                drawer.Close(this);
                ArenaFighterEntry tiger = FindEntryById("arena_tiger");
                if (tiger != null) StartMatch(tiger);
                else if (hud != null) hud.ShowToast("Chưa tìm thấy dữ liệu Mãnh Hổ Đấu Trường!");
            }),
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = GetPortrait(walkSE, walkSW);
        drawer.Open(this, $"{npcName} (Lãnh đạo Đấu trường)", msg, portrait, actions);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    public void OpenRoster()
    {
        if (IsMatchActive)
        {
            if (hud != null) hud.ShowToast("Đang có trận đấu diễn ra trên võ đài!");
            return;
        }
        _rosterOpen = true;
        _rosterScroll = Vector2.zero;
        if (hud != null) hud.SetExternalPanelOpen(true);
    }

    public void CloseRoster()
    {
        if (!_rosterOpen) return;
        _rosterOpen = false;
        if (hud != null) hud.SetExternalPanelOpen(false);
    }

    private ArenaFighterEntry FindSelfEntry()
    {
        if (roster == null) return null;
        for (int i = 0; i < roster.Length; i++)
        {
            if (roster[i] != null && roster[i].isSelfRebecca) return roster[i];
        }
        return null;
    }

    private ArenaFighterEntry FindEntryById(string fighterId)
    {
        if (roster == null || string.IsNullOrEmpty(fighterId)) return null;
        for (int i = 0; i < roster.Length; i++)
        {
            if (roster[i] != null && roster[i].fighterId == fighterId) return roster[i];
        }
        return null;
    }

    private ArenaFighterEntry CreateFallbackSelfEntry()
    {
        return new ArenaFighterEntry
        {
            fighterId = "rebecca",
            displayName = "Rebecca",
            title = "Lãnh đạo Đấu trường",
            difficultyStars = 4,
            maxHp = 185,
            attackDamage = 17,
            moveSpeed = 2.05f,
            attackRange = 1.18f,
            attackCooldown = 1.08f,
            walkFps = 9f,
            attackFps = 14f,
            scale = 0.46f,
            firstWinExp = 280,
            firstWinGold = 180,
            isSelfRebecca = true
        };
    }

    private void StartMatch(ArenaFighterEntry entry)
    {
        if (entry == null) return;
        CloseRoster();

        if (IsMatchActive)
        {
            if (hud != null) hud.ShowToast("Đang có trận đấu diễn ra!");
            return;
        }
        if (playerTransform == null || playerTransform.parent != transform.parent)
        {
            return;
        }

        // Move both challengers cleanly into the center dueling ring (27, 27)
        Vector2 playerRingPos = arenaMap != null ? arenaMap.GridToLocal(25.0f, 27.0f) : new Vector2(-0.94f, 0f);
        Vector2 enemyRingPos = arenaMap != null ? arenaMap.GridToLocal(29.0f, 27.0f) : new Vector2(0.94f, 0f);
        playerTransform.localPosition = new Vector3(playerRingPos.x, playerRingPos.y, 0f);
        PlayerSpriteAnimator25D pAnim = playerTransform.GetComponent<PlayerSpriteAnimator25D>();
        if (pAnim != null) pAnim.SetFacing(PlayerSpriteAnimator25D.FacingDirection.SE);

        if (entry.isSelfRebecca)
        {
            StartSelfDuel(entry, enemyRingPos);
            return;
        }

        // If challenging a live Arena gladiator (e.g., Nữ Hoàng Đấu Trường or Darkness) who is right here
        // and not yet recruited, launch her real duel so winning also unlocks companion recruitment!
        CompanionNPC25D liveNpc = entry.linkedLiveNpc != null
            ? entry.linkedLiveNpc
            : (entry.linksToLiveArenaChampion ? arenaChampionRef : null);
        if (liveNpc != null &&
            liveNpc.gameObject.activeInHierarchy &&
            liveNpc.transform.parent == transform.parent &&
            !liveNpc.IsRecruited &&
            !liveNpc.IsInDuel)
        {
            if (hud != null)
            {
                hud.ShowToast($"Rebecca: Trận đấu với {entry.displayName} bắt đầu! Dùng [J/Space/Click trái] để đánh!");
            }
            liveNpc.StartArrangedDuel(enemyRingPos);
            return;
        }

        // Otherwise spawn a clean exhibition gladiator directly inside FantasiaArenaRoot
        if (_activeSpawnedDuelist != null)
        {
            _activeSpawnedDuelist.ForceCancel();
            _activeSpawnedDuelist = null;
        }

        GameObject go = new GameObject($"ArenaMatch_{entry.fighterId}");
        go.transform.SetParent(transform.parent, false);
        go.transform.localPosition = new Vector3(enemyRingPos.x, enemyRingPos.y, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * Mathf.Max(0.25f, entry.scale);

        ArenaGladiatorDuelist25D duelist = go.AddComponent<ArenaGladiatorDuelist25D>();
        duelist.Initialize(
            entry.fighterId,
            entry.displayName,
            entry.walkSE, entry.walkSW, entry.walkNE, entry.walkNW,
            entry.attackSE, entry.attackSW, entry.attackNE, entry.attackNW,
            entry.maxHp,
            entry.attackDamage,
            entry.moveSpeed,
            entry.attackRange,
            entry.attackCooldown,
            entry.walkFps,
            entry.attackFps,
            entry.firstWinExp,
            entry.firstWinGold,
            playerTransform,
            inventory,
            hud,
            spriteMaterial,
            (fid, won) => HandleSpawnedDuelFinished(entry, won)
        );
        _activeSpawnedDuelist = duelist;

        if (hud != null)
        {
            hud.ShowToast($"Rebecca: Trận đấu với {entry.displayName} bắt đầu tại võ đài! Dùng [J/Space/Click trái] để đánh!");
        }
    }

    private void HandleSpawnedDuelFinished(ArenaFighterEntry entry, bool won)
    {
        _activeSpawnedDuelist = null;
        if (!won || entry == null) return;
        GrantArenaVictoryReward(entry);
    }

    private void GrantArenaVictoryReward(ArenaFighterEntry entry)
    {
        bool firstWin = !_defeatedIds.Contains(entry.fighterId);
        _defeatedIds.Add(entry.fighterId);
        int exp = firstWin ? entry.firstWinExp : 45;
        int gold = firstWin ? entry.firstWinGold : 30;
        bool leveledUp = inventory != null && inventory.AddExpAndGold(exp, gold);
        if (hud != null)
        {
            string tag = firstWin ? "Thắng trận đầu!" : "Tái đấu giao hữu!";
            string lv = leveledUp ? " • LÊN CẤP!" : "";
            hud.ShowToast($"{tag} Hạ gục {entry.displayName}: +{exp} EXP • +{gold:N0} G{lv}");
        }
    }

    private void StartSelfDuel(ArenaFighterEntry entry, Vector2? ringPos = null)
    {
        if (!_homeInitialized)
        {
            _homeLocalPos = new Vector2(transform.localPosition.x, transform.localPosition.y);
            _homeInitialized = true;
        }
        _selfEntry = entry;
        _selfMaxHp = GameSaveSystem25D.ScaleEnemyHp(entry.maxHp);
        _selfHp = _selfMaxHp;
        _inSelfDuel = true;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _hitAppliedThisSwing = false;
        _attackCooldownTimer = 0.55f;
        _playerAttackCooldown = 0.15f;
        _hitFlashTimer = 0f;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        if (ringPos.HasValue)
        {
            transform.localPosition = new Vector3(ringPos.Value.x, ringPos.Value.y, 0f);
        }
        _facing = 1;
        ApplyWalkFrame(0);
        if (hud != null)
        {
            hud.ShowToast("Rebecca: \"Để ta trực tiếp kiểm tra bản lĩnh của ngươi!\" — Dùng [J/Space/Click trái] để đánh!");
        }
    }

    private void ResetFromSelfDuel(bool notify)
    {
        _inSelfDuel = false;
        _isAttacking = false;
        _attackAnimTime = 0f;
        _hitFlashTimer = 0f;
        if (spriteRenderer != null) spriteRenderer.color = _baseColor;
        transform.localPosition = new Vector3(_homeLocalPos.x, _homeLocalPos.y, 0f);
        _facing = 1;
        ApplyWalkFrame(0);
        if (notify && hud != null)
        {
            hud.ShowToast("Trận tỷ thí với Rebecca đã kết thúc.");
        }
    }

    private void UpdateSelfDuel()
    {
        bool valid = playerTransform != null &&
                     playerTransform.parent == transform.parent &&
                     playerTransform.gameObject.activeInHierarchy &&
                     (inventory == null || !inventory.IsDead);
        if (!valid)
        {
            ResetFromSelfDuel(notify: false);
            return;
        }

        if (_attackCooldownTimer > 0f) _attackCooldownTimer -= Time.deltaTime;
        if (_playerAttackCooldown > 0f) _playerAttackCooldown -= Time.deltaTime;

        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _hitFlashTimer > 0f ? new Color(1f, 0.45f, 0.55f, 1f) : _baseColor;
            }
        }

        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        Vector2 toPlayer = pPos - pos;
        float distP = toPlayer.magnitude;

        if (CheckPlayerHitOnRebecca(toPlayer, distP))
        {
            return;
        }

        float atkFps = _selfEntry != null ? Mathf.Max(1f, _selfEntry.attackFps) : 14f;
        float walkFps = _selfEntry != null ? Mathf.Max(1f, _selfEntry.walkFps) : 9f;
        float atkRange = _selfEntry != null ? _selfEntry.attackRange : 1.18f;
        float atkCd = _selfEntry != null ? _selfEntry.attackCooldown : 1.08f;
        int atkDmg = GameSaveSystem25D.ScaleEnemyAtk(_selfEntry != null ? _selfEntry.attackDamage : 17);
        float moveSpd = _selfEntry != null ? _selfEntry.moveSpeed : 2.05f;

        if (_isAttacking)
        {
            _attackAnimTime += Time.deltaTime * atkFps;
            int frame = Mathf.FloorToInt(_attackAnimTime);
            if (!_hitAppliedThisSwing && frame >= 3)
            {
                _hitAppliedThisSwing = true;
                float hitDist = Vector2.Distance(
                    new Vector2(transform.localPosition.x, transform.localPosition.y),
                    new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y)
                );
                if (hitDist <= atkRange * 1.40f && inventory != null && !inventory.IsDead)
                {
                    int dmg = inventory.TakeDamage(atkDmg);
                    if (hud != null) hud.ShowToast($"Rebecca chém trúng (-{dmg} HP){inventory.FormatIncomingHitTag()}!");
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

        if (distP <= atkRange)
        {
            FaceVector(toPlayer);
            if (_attackCooldownTimer <= 0f)
            {
                _isAttacking = true;
                _attackAnimTime = 0f;
                _hitAppliedThisSwing = false;
                _attackCooldownTimer = atkCd;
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
            pos += dir * (moveSpd * Time.deltaTime);
            transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            FaceVector(dir);
            _walkAnimTime += Time.deltaTime * walkFps;
            ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
        }
    }

    private PlayerSpriteAnimator25D _cachedPlayerAnimator;

    private bool CheckPlayerHitOnRebecca(Vector2 toPlayer, float dist)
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
                     (!MobileControls25D.IsPointerOverControl && mouse != null && mouse.leftButton.wasPressedThisFrame) ||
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
        _selfHp = Mathf.Max(0, _selfHp - dmg);
        _hitFlashTimer = 0.16f;

        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Vector2 knock = -toPlayer.normalized * 0.18f;
            transform.localPosition = new Vector3(
                transform.localPosition.x + knock.x,
                transform.localPosition.y + knock.y,
                0f
            );
        }

        if (_selfHp <= 0)
        {
            ArenaFighterEntry wonEntry = _selfEntry ?? CreateFallbackSelfEntry();
            ResetFromSelfDuel(notify: false);
            GrantArenaVictoryReward(wonEntry);
            return true;
        }

        if (hud != null) hud.ShowToast($"Đánh trúng Rebecca (-{dmg} HP)");
        return false;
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

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale);
        }
    }

    private Sprite GetPortrait(Sprite[] sw, Sprite[] se)
    {
        if (sw != null && sw.Length > 0 && sw[0] != null) return sw[0];
        if (se != null && se.Length > 0 && se[0] != null) return se[0];
        return null;
    }

    private void InitStyles()
    {
        if (_titleStyle != null) return;
        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(1f, 0.88f, 0.45f) }
        };
        _subStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.84f, 0.86f, 0.94f) }
        };
        _nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = Color.white }
        };
        _metaStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(0.84f, 0.88f, 0.95f) }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBgTex },
            hover = { textColor = Color.white, background = _btnHoverTex },
            active = { textColor = Color.white, background = _btnHoverTex }
        };
        _closeBtnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.95f, 0.92f, 0.92f), background = _cardTex },
            hover = { textColor = Color.white, background = _borderTex }
        };
        _barLblStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.92f, 0.72f) }
        };
        _surrenderStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.85f, 0.82f), background = _cardTex },
            hover = { textColor = Color.white, background = _borderTex }
        };
    }

    private void OnGUI()
    {
        if (!gameObject.activeInHierarchy) return;
        InitStyles();

        if (_inSelfDuel)
        {
            DrawSelfDuelBar();
        }
        if (_rosterOpen)
        {
            DrawRosterModal();
        }
    }

    private void DrawSelfDuelBar()
    {
        float bw = 380f;
        float bh = 18f;
        float sx = (Screen.width - bw) * 0.5f;
        float sy = 28f;
        float ratio = Mathf.Clamp01(_selfHp / (float)Mathf.Max(1, _selfMaxHp));

        GUI.DrawTexture(new Rect(sx - 3f, sy - 3f, bw + 6f, bh + 6f), _goldTex);
        GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, bw + 2f, bh + 2f), _barBgTex);
        GUI.DrawTexture(new Rect(sx, sy, bw * ratio, bh), _barFillTex);
        GUI.Label(new Rect(sx, sy - 20f, bw, 19f), $"THÁCH ĐẤU LÃNH ĐẠO: Rebecca  ({_selfHp}/{_selfMaxHp})", _barLblStyle);

        if (GUI.Button(new Rect((Screen.width - 104f) * 0.5f, sy + bh + 8f, 104f, 24f), "Hủy trận", _surrenderStyle))
        {
            ResetFromSelfDuel(notify: true);
        }
    }

    private void DrawRosterModal()
    {
        Matrix4x4 prev = ResponsiveGUI25D.Begin(out float vw, out float vh);
        GUI.DrawTexture(new Rect(0f, 0f, vw, vh), _overlayTex);

        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);
        Rect panel = ResponsiveGUI25D.FitModal(safe, 760f, 560f, safe.width < 680f ? 8f : 18f);
        float panelW = panel.width;
        float panelH = panel.height;

        DrawBox(panel, _panelTex, _goldTex, 2f);

        float pad = 18f;
        GUI.Label(new Rect(panel.x + pad, panel.y + 12f, panelW - 140f, 28f), "SẮP XẾP TRẬN ĐẤU — ĐẤU TRƯỜNG HOÀNG GIA", _titleStyle);
        string sub = inventory != null
            ? $"Chọn đấu sĩ để Rebecca đưa lên võ đài trung tâm  •  Vàng hiện có: {inventory.FantasiaGold:N0} G"
            : "Chọn đấu sĩ để Rebecca đưa lên võ đài trung tâm";
        GUI.Label(new Rect(panel.x + pad, panel.y + 40f, panelW - 140f, 20f), sub, _subStyle);

        if (GUI.Button(new Rect(panel.xMax - pad - 88f, panel.y + 16f, 88f, 30f), "Đóng", _closeBtnStyle))
        {
            CloseRoster();
            ResponsiveGUI25D.End(prev);
            return;
        }

        float listTop = panel.y + 72f;
        float listH = panel.yMax - pad - listTop;
        int count = roster != null ? roster.Length : 0;
        const float cardH = 74f;
        const float gap = 8f;
        float contentH = Mathf.Max(listH, count * (cardH + gap));
        Rect viewRect = new Rect(panel.x + pad, listTop, panelW - pad * 2f, listH);
        float innerW = panelW - pad * 2f - (contentH > listH ? 18f : 0f);

        _rosterScroll = TouchScrollView25D.BeginScrollView(viewRect, _rosterScroll, new Rect(0f, 0f, innerW, contentH));
        for (int i = 0; i < count; i++)
        {
            ArenaFighterEntry entry = roster[i];
            if (entry == null) continue;
            Rect card = new Rect(0f, i * (cardH + gap), innerW, cardH);
            CompanionNPC25D badgeNpc = entry.linkedLiveNpc != null
                ? entry.linkedLiveNpc
                : (entry.linksToLiveArenaChampion ? arenaChampionRef : null);
            bool won = _defeatedIds.Contains(entry.fighterId) || (badgeNpc != null && badgeNpc.IsDuelWon);
            DrawBox(card, _cardTex, won ? _winBadgeTex : _borderTex, 1.5f);

            // Portrait
            Sprite portrait = entry.isSelfRebecca ? GetPortrait(walkSW, walkSE) : GetPortrait(entry.walkSW, entry.walkSE);
            Rect pr = new Rect(card.x + 8f, card.y + 7f, 60f, 60f);
            DrawBox(pr, _barBgTex, _borderTex, 1f);
            if (portrait != null && portrait.texture != null)
            {
                Texture tex = portrait.texture;
                Rect sr = portrait.textureRect;
                float aspect = sr.width / Mathf.Max(1f, sr.height);
                float inner = 54f;
                float dw = aspect >= 1f ? inner : inner * aspect;
                float dh = aspect >= 1f ? inner / aspect : inner;
                Rect dr = new Rect(pr.x + (60f - dw) * 0.5f, pr.y + (60f - dh) * 0.5f, dw, dh);
                Rect uv = new Rect(sr.x / tex.width, sr.y / tex.height, sr.width / tex.width, sr.height / tex.height);
                GUI.DrawTextureWithTexCoords(dr, tex, uv, true);
            }

            // Text details
            float tx = pr.xMax + 12f;
            float textW = Mathf.Max(120f, card.xMax - tx - 122f);
            string stars = new string('★', Mathf.Clamp(entry.difficultyStars, 1, 5));
            string badge = won ? "  [Đã thắng]" : "";
            GUI.Label(new Rect(tx, card.y + 10f, textW, 22f), $"{entry.displayName}  —  {entry.title}{badge}", _nameStyle);

            int showExp = won ? 45 : entry.firstWinExp;
            int showGold = won ? 30 : entry.firstWinGold;
            string stats = $"Độ khó: {stars}   •   HP {entry.maxHp}   •   ATK {entry.attackDamage}   •   Thưởng: +{showExp} EXP, +{showGold:N0} G";
            GUI.Label(new Rect(tx, card.y + 38f, textW, 22f), stats, _metaStyle);

            if (GUI.Button(new Rect(card.xMax - 110f, card.y + 20f, 96f, 34f), won ? "Tái đấu" : "Chọn đấu", _btnStyle))
            {
                GUI.EndScrollView();
                ResponsiveGUI25D.End(prev);
                StartMatch(entry);
                return;
            }
        }
        GUI.EndScrollView();
        ResponsiveGUI25D.End(prev);
    }

    private static void DrawBox(Rect rect, Texture2D bg, Texture2D border, float t)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + t, rect.y + t, rect.width - t * 2f, rect.height - t * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
