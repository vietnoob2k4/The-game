using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Tap/click target-locking and focus-attack system for PC &amp; Mobile:
/// - Click/tap a monster (WolfEnemy25D, ArenaGladiatorDuelist25D, Rebecca self-duel, or Companion duel)
///   to lock onto it (golden-crimson ground reticle + overhead chevron + top-center HP card).
/// - Press Attack (J/Space/K/LeftClick/Mobile CHÉM/ĐÁNH/KIẾM) or tap the locked monster / card button
///   to begin focus-attacking: automatically moves toward the target (via PlayerMover25D wall clamping)
///   and attacks repeatedly until defeated, cancelled by manual movement, or unlocked ([×] / ESC).
/// </summary>
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public class TargetLockSystem25D : MonoBehaviour
{
    public static TargetLockSystem25D Instance { get; private set; }
    public static Component LockedTarget => Instance != null ? Instance._lockedTarget : null;
    public static WolfEnemy25D LockedWolf => Instance != null ? Instance._lockedTarget as WolfEnemy25D : null;
    public static bool IsFocusAttacking => Instance != null && Instance._isFocusAttacking && Instance._lockedTarget != null;
    public static bool ConsumedWorldClickThisFrame => _consumedClickFrame == Time.frameCount;

    private static int _consumedClickFrame = -1;

    private PlayerMover25D _playerMover;
    private PlayerSpriteAnimator25D _playerAnimator;
    private PlayerInventoryStatus25D _inventory;
    private PlayerSkillSystem25D _skillSystem;
    private GameHUD25D _hud;

    private Component _lockedTarget;
    private bool _isFocusAttacking;
    private float _focusSwingCooldown;
    private float _stuckTimer;
    private float _bestDistSinceStart = float.MaxValue;
    private bool _hasFocusMoveRequest;
    private Vector2 _focusMoveDir;

    // World reticle & overhead arrow (procedural RGBA sprites, zero colliders)
    private GameObject _ringGo;
    private SpriteRenderer _ringSr;
    private Texture2D _ringTex;
    private Sprite _ringSprite;
    private GameObject _arrowGo;
    private SpriteRenderer _arrowSr;
    private Texture2D _arrowTex;
    private Sprite _arrowSprite;

    // Top-center Target Lock UI card
    private Rect _cardRect;
    private float _lastGuiScale = 1f;
    private Texture2D _bgTex;
    private Texture2D _barTrackTex;
    private Texture2D _hpFillTex;
    private Texture2D _goldBorderTex;
    private Texture2D _redBorderTex;
    private Texture2D _badgeLockTex;
    private Texture2D _badgeFocusTex;
    private Texture2D _btnBgTex;
    private Texture2D _btnHoverTex;
    private Texture2D _btnAtkBgTex;
    private Texture2D _btnAtkHoverTex;
    private GUIStyle _nameStyle;
    private GUIStyle _metaStyle;
    private GUIStyle _badgeStyle;
    private GUIStyle _hpLblStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _btnAtkStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureOnLoad()
    {
        if (Instance != null) return;
        GameObject sys = GameObject.Find("GameSystemRoot");
        if (sys != null)
        {
            if (sys.GetComponent<TargetLockSystem25D>() == null)
                sys.AddComponent<TargetLockSystem25D>();
            return;
        }
        GameObject go = new GameObject("TargetLockSystem25D");
        DontDestroyOnLoad(go);
        go.AddComponent<TargetLockSystem25D>();
    }

    public static bool IsScreenPointOverTargetUI(Vector2 screenPos)
    {
        if (Instance == null || Instance._lockedTarget == null || Instance._lastGuiScale <= 0.001f) return false;
        if (Instance._cardRect.width <= 0f) return false;
        Vector2 vp = new Vector2(screenPos.x / Instance._lastGuiScale, (Screen.height - screenPos.y) / Instance._lastGuiScale);
        return Instance._cardRect.Contains(vp);
    }

    public static bool ShouldIgnoreManualHitFor(Component candidate)
    {
        // While any target is locked, TargetLockSystem25D exclusively owns facing, swing timing, and damage
        // so we never double-hit on the first attack press or hit an unintended nearby monster.
        return Instance != null && Instance._lockedTarget != null;
    }

    public static void StopFocusChase()
    {
        if (Instance == null) return;
        Instance._isFocusAttacking = false;
        Instance._hasFocusMoveRequest = false;
        Instance._stuckTimer = 0f;
        Instance._bestDistSinceStart = float.MaxValue;
    }

    public static bool TryGetFocusMoveInput(out Vector2 moveDirNormalized)
    {
        if (Instance != null && Instance._isFocusAttacking && Instance._hasFocusMoveRequest && Instance._lockedTarget != null)
        {
            moveDirNormalized = Instance._focusMoveDir;
            return true;
        }
        moveDirNormalized = Vector2.zero;
        return false;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveRefs();
        BuildTextures();
        EnsureWorldIndicators();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (_ringGo != null) Destroy(_ringGo);
        if (_arrowGo != null) Destroy(_arrowGo);
        if (_ringSprite != null) Destroy(_ringSprite);
        if (_arrowSprite != null) Destroy(_arrowSprite);
        DestroyTex(_ringTex);
        DestroyTex(_arrowTex);
        DestroyTex(_bgTex);
        DestroyTex(_barTrackTex);
        DestroyTex(_hpFillTex);
        DestroyTex(_goldBorderTex);
        DestroyTex(_redBorderTex);
        DestroyTex(_badgeLockTex);
        DestroyTex(_badgeFocusTex);
        DestroyTex(_btnBgTex);
        DestroyTex(_btnHoverTex);
        DestroyTex(_btnAtkBgTex);
        DestroyTex(_btnAtkHoverTex);
    }

    private void ResolveRefs()
    {
        if (_playerMover == null) _playerMover = FindAnyObjectByType<PlayerMover25D>(FindObjectsInactive.Include);
        if (_playerAnimator == null && _playerMover != null) _playerAnimator = _playerMover.GetComponent<PlayerSpriteAnimator25D>();
        if (_inventory == null && _playerMover != null) _inventory = _playerMover.GetComponent<PlayerInventoryStatus25D>();
        if (_inventory == null) _inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (_skillSystem == null && _playerMover != null) _skillSystem = _playerMover.GetComponent<PlayerSkillSystem25D>();
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        ResolveRefs();

        if (_focusSwingCooldown > 0f) _focusSwingCooldown -= Time.deltaTime;

        bool blocked = GameTitleMenu25D.IsOverlayOpen ||
                       (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen) ||
                       (_hud != null && _hud.IsAnyPanelOpen) ||
                       (_inventory != null && _inventory.IsDead);

        if (blocked)
        {
            _hasFocusMoveRequest = false;
            HideIndicators();
            if (_inventory != null && _inventory.IsDead) ClearLock(false);
            return;
        }

        // Validate locked target is still alive and in the same zone
        if (_lockedTarget != null && !IsValidTarget(_lockedTarget))
        {
            ClearLock(false);
        }

        // [Esc] unlocks target cleanly when no modal/panel is open
        Keyboard kb = Keyboard.current;
        if (_lockedTarget != null && kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            ClearLock(true);
            return;
        }

        // Poll tap/click on monsters in world space
        PollWorldPointerLock();

        // Execute focus-chase / auto-attack state
        UpdateFocusCombat();

        // Update reticle & arrow visuals in LateUpdate so positions match final moved transforms
    }

    private void LateUpdate()
    {
        if (_lockedTarget == null || !IsValidTarget(_lockedTarget) || GameTitleMenu25D.IsOverlayOpen || (_hud != null && _hud.IsAnyPanelOpen))
        {
            HideIndicators();
            return;
        }
        UpdateWorldIndicators();
    }

    public void LockTarget(Component target, bool startFocus = false)
    {
        if (target == null || !IsValidTarget(target)) return;
        bool changed = _lockedTarget != target;
        _lockedTarget = target;
        _isFocusAttacking = startFocus;
        _hasFocusMoveRequest = false;
        _stuckTimer = 0f;
        _bestDistSinceStart = float.MaxValue;

        if (startFocus)
        {
            if (_hud != null) _hud.ShowToast($"Tập trung tấn công: {GetTargetName(target)}!", 1.8f);
        }
        else if (changed && _hud != null)
        {
            _hud.ShowToast($"Đã khoá mục tiêu: {GetTargetName(target)} • Nhấn Tấn công để đánh!", 2.2f);
        }
    }

    public void ClearLock(bool showToast = false)
    {
        if (_lockedTarget == null && !_isFocusAttacking) return;
        string oldName = _lockedTarget != null ? GetTargetName(_lockedTarget) : "";
        _lockedTarget = null;
        _isFocusAttacking = false;
        _hasFocusMoveRequest = false;
        _stuckTimer = 0f;
        _bestDistSinceStart = float.MaxValue;
        _cardRect = Rect.zero;
        HideIndicators();
        if (showToast && _hud != null && !string.IsNullOrEmpty(oldName))
        {
            _hud.ShowToast($"Đã bỏ khoá: {oldName}", 1.5f);
        }
    }

    public bool EnsureTargetForAttackOrSkill(bool startFocus, bool faceTarget)
    {
        ResolveRefs();
        if (_playerMover == null || _playerMover.IsRiding) return false;

        // 1. Always prioritize an already-locked valid target
        if (_lockedTarget != null && IsValidTarget(_lockedTarget))
        {
            if (faceTarget)
            {
                Vector2 pPos = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);
                FacePlayerToward(GetTargetLocalPosInPlayerParent(_lockedTarget) - pPos);
            }
            if (startFocus) StartFocusAttack();
            return true;
        }

        // 2. Otherwise auto-pick the nearest enemy if the Setting is enabled
        if (!GameSaveSystem25D.IsAutoSelectTargetEnabled) return false;

        Component nearest = FindNearestEnemy();
        if (nearest == null) return false;

        LockTarget(nearest, startFocus: startFocus);
        if (faceTarget && _playerMover != null)
        {
            Vector2 pPos = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);
            FacePlayerToward(GetTargetLocalPosInPlayerParent(nearest) - pPos);
        }
        return true;
    }

    public bool TryGetLockedVector(out Vector2 toTarget, out float dist)
    {
        toTarget = Vector2.zero;
        dist = 0f;
        if (_lockedTarget == null || _playerMover == null || !IsValidTarget(_lockedTarget)) return false;
        Vector2 pPos = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);
        toTarget = GetTargetLocalPosInPlayerParent(_lockedTarget) - pPos;
        dist = toTarget.magnitude;
        return dist > 0.0001f;
    }

    public Component FindNearestEnemy(float maxRange = 14f)
    {
        if (_playerMover == null) return null;
        Transform playerParent = _playerMover.transform.parent;
        Vector2 pPos = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);
        Component best = null;
        float bestDist = maxRange;

        void Consider(Component comp)
        {
            if (comp == null || !IsValidTarget(comp)) return;
            float d = Vector2.Distance(pPos, GetTargetLocalPosInPlayerParent(comp));
            if (d < bestDist)
            {
                bestDist = d;
                best = comp;
            }
        }

        WolfEnemy25D[] wolves = FindObjectsByType<WolfEnemy25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < wolves.Length; i++)
        {
            if (wolves[i] != null && wolves[i].IsAlive && IsSameZone(wolves[i].transform, playerParent))
                Consider(wolves[i]);
        }

        ArenaGladiatorDuelist25D[] gladiators = FindObjectsByType<ArenaGladiatorDuelist25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < gladiators.Length; i++)
        {
            if (gladiators[i] != null && gladiators[i].IsActiveDuel && IsSameZone(gladiators[i].transform, playerParent))
                Consider(gladiators[i]);
        }

        ArenaLeaderRebeccaNPC25D[] leaders = FindObjectsByType<ArenaLeaderRebeccaNPC25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < leaders.Length; i++)
        {
            if (leaders[i] != null && leaders[i].IsInSelfDuel && IsSameZone(leaders[i].transform, playerParent))
                Consider(leaders[i]);
        }

        CompanionNPC25D[] comps = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < comps.Length; i++)
        {
            if (comps[i] != null && comps[i].IsInDuel && IsSameZone(comps[i].transform, playerParent))
                Consider(comps[i]);
        }

        return best;
    }

    public void StartFocusAttack()
    {
        if (_playerMover != null && _playerMover.IsRiding)
        {
            if (_hud != null) _hud.ShowToast("Hãy xuống xe trước khi tập trung tấn công!");
            return;
        }
        if (_lockedTarget == null || !IsValidTarget(_lockedTarget))
        {
            ClearLock(false);
            return;
        }
        if (!_isFocusAttacking)
        {
            _isFocusAttacking = true;
            _stuckTimer = 0f;
            _bestDistSinceStart = float.MaxValue;
            if (_hud != null) _hud.ShowToast($"Tập trung tấn công: {GetTargetName(_lockedTarget)}!", 1.8f);
        }
    }

    private void PollWorldPointerLock()
    {
        if (_playerMover == null || Camera.main == null) return;

        bool hasTap = false;
        Vector2 screenPos = Vector2.zero;

        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl t = touches[i];
                if (t.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    hasTap = true;
                    screenPos = t.position.ReadValue();
                    break;
                }
            }
        }

        if (!hasTap)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                hasTap = true;
                screenPos = mouse.position.ReadValue();
            }
        }

        if (!hasTap) return;

        // Ignore taps/clicks on any UI element
        if (MobileControls25D.IsPointerOverControl ||
            IsScreenPointOverTargetUI(screenPos) ||
            (_hud != null && _hud.IsScreenPointOverHudControls(screenPos)) ||
            (_skillSystem != null && _skillSystem.IsScreenPointOverSkillBar(screenPos)) ||
            DayNightSystem25D.IsScreenPointOverClock(screenPos) ||
            GameMiniMap25D.IsScreenPointOverMiniMap(screenPos) ||
            FriendshipSystem25D.IsScreenPointOverShortcuts(screenPos) ||
            StoryQuestManager25D.IsScreenPointOverQuestUI(screenPos) ||
            IsScreenPointOverInteractionRow(screenPos))
        {
            return;
        }

        Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
        Vector2 world2D = new Vector2(world.x, world.y);

        Component hit = FindEnemyAtWorldPoint(world2D);
        if (hit == null) return;

        // Consume this click so PlayerMover25D/enemies don't execute a stray punch from far away
        _consumedClickFrame = Time.frameCount;

        if (_lockedTarget == hit)
        {
            // Second tap/click on the already-locked monster immediately starts focus attack
            StartFocusAttack();
        }
        else
        {
            LockTarget(hit, startFocus: false);
        }
    }

    private static bool IsScreenPointOverInteractionRow(Vector2 screenPos)
    {
        if (InteractionMenu25D.Instance == null) return false;
        float sx = Screen.width / 1280f;
        float sy = Screen.height / 720f;
        float scale = Mathf.Clamp(Mathf.Min(sx, sy) * Mathf.Clamp(ResponsiveGUI25D.UserScaleMultiplier, 0.75f, 1.35f), 0.50f, 2.40f);
        Vector2 vp = new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
        return InteractionMenu25D.Instance.ContainsVirtualPoint(vp);
    }

    private Component FindEnemyAtWorldPoint(Vector2 world2D)
    {
        Transform playerParent = _playerMover.transform.parent;
        Component best = null;
        float bestDist = float.MaxValue;
        int bestSort = int.MinValue;

        void Consider(Component comp, SpriteRenderer sr, float extraPad)
        {
            if (comp == null || sr == null || !sr.enabled) return;
            Bounds b = sr.bounds;
            float padX = Mathf.Max(0.24f, extraPad);
            float padY = Mathf.Max(0.24f, extraPad);
            if (world2D.x < b.min.x - padX || world2D.x > b.max.x + padX ||
                world2D.y < b.min.y - padY || world2D.y > b.max.y + padY)
                return;

            float d = Vector2.Distance(world2D, b.center);
            int sort = sr.sortingOrder;
            if (d < bestDist - 0.12f || (Mathf.Abs(d - bestDist) <= 0.12f && sort > bestSort))
            {
                best = comp;
                bestDist = d;
                bestSort = sort;
            }
        }

        WolfEnemy25D[] wolves = FindObjectsByType<WolfEnemy25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < wolves.Length; i++)
        {
            WolfEnemy25D w = wolves[i];
            if (w == null || !w.IsAlive || !IsSameZone(w.transform, playerParent)) continue;
            Consider(w, w.SpriteRenderer, w.IsBoss ? 0.34f : 0.26f);
        }

        ArenaGladiatorDuelist25D[] gladiators = FindObjectsByType<ArenaGladiatorDuelist25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < gladiators.Length; i++)
        {
            ArenaGladiatorDuelist25D g = gladiators[i];
            if (g == null || !g.IsActiveDuel || !IsSameZone(g.transform, playerParent)) continue;
            Consider(g, g.SpriteRenderer, 0.26f);
        }

        ArenaLeaderRebeccaNPC25D[] leaders = FindObjectsByType<ArenaLeaderRebeccaNPC25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < leaders.Length; i++)
        {
            ArenaLeaderRebeccaNPC25D l = leaders[i];
            if (l == null || !l.IsInSelfDuel || !IsSameZone(l.transform, playerParent)) continue;
            Consider(l, l.SpriteRenderer, 0.26f);
        }

        CompanionNPC25D[] comps = FindObjectsByType<CompanionNPC25D>(FindObjectsInactive.Exclude);
        for (int i = 0; i < comps.Length; i++)
        {
            CompanionNPC25D c = comps[i];
            if (c == null || !c.IsInDuel || !IsSameZone(c.transform, playerParent)) continue;
            Consider(c, c.SpriteRenderer, 0.26f);
        }

        return best;
    }

    private void UpdateFocusCombat()
    {
        _hasFocusMoveRequest = false;
        if (!_isFocusAttacking || _lockedTarget == null || _playerMover == null || _playerMover.IsRiding) return;

        Vector2 pPos = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);
        Vector2 tPos = GetTargetLocalPosInPlayerParent(_lockedTarget);
        Vector2 toTarget = tPos - pPos;
        float dist = toTarget.magnitude;
        float reach = GetAttackReach(_lockedTarget);

        if (dist > reach)
        {
            _hasFocusMoveRequest = true;
            // Convert iso delta into PlayerMover normalized input (undoing verticalSpeedScale=0.58 roughly so direction matches screen path)
            Vector2 moveVec = new Vector2(toTarget.x, toTarget.y / 0.58f);
            _focusMoveDir = moveVec.sqrMagnitude > 0.0001f ? moveVec.normalized : toTarget.normalized;

            // Stuck guard (prevents running endlessly into walls/rivers)
            if (dist < _bestDistSinceStart - 0.08f)
            {
                _bestDistSinceStart = dist;
                _stuckTimer = 0f;
            }
            else if (_playerAnimator == null || !_playerAnimator.IsAttacking)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer >= 1.8f)
                {
                    string nm = GetTargetName(_lockedTarget);
                    StopFocusChase();
                    if (_hud != null) _hud.ShowToast($"Bị cản đường khi tiến tới {nm} — hãy di chuyển gần hơn!");
                }
            }
            return;
        }

        // Within melee range: face locked target and attack on cooldown!
        _stuckTimer = 0f;
        _bestDistSinceStart = dist;

        if (_playerAnimator != null)
        {
            FacePlayerToward(toTarget);
            if (!_playerAnimator.IsAttacking && _focusSwingCooldown <= 0f)
            {
                bool hasWeapon = _inventory != null && _inventory.HasEquippedWeapon;
                if (hasWeapon) _playerAnimator.PlayMelee();
                else _playerAnimator.PlayPunch();

                float spd = hasWeapon ? Mathf.Max(0.4f, _playerAnimator.CurrentWeaponAttackSpeed) : 1.0f;
                _focusSwingCooldown = hasWeapon ? Mathf.Clamp(0.46f / spd, 0.30f, 0.65f) : 0.44f;

                ApplyFocusAttackDamage(_lockedTarget, toTarget, hasWeapon);
            }
        }
    }

    private void FacePlayerToward(Vector2 toTarget)
    {
        if (_playerAnimator == null || toTarget.sqrMagnitude < 0.0001f) return;
        PlayerSpriteAnimator25D.FacingDirection desired = toTarget.y >= 0f
            ? (toTarget.x >= 0f ? PlayerSpriteAnimator25D.FacingDirection.NE : PlayerSpriteAnimator25D.FacingDirection.NW)
            : (toTarget.x >= 0f ? PlayerSpriteAnimator25D.FacingDirection.SE : PlayerSpriteAnimator25D.FacingDirection.SW);
        if (!_playerAnimator.IsAttacking && _playerAnimator.CurrentFacing != desired)
        {
            _playerAnimator.SetFacing(desired);
        }
    }

    private void ApplyFocusAttackDamage(Component target, Vector2 toTarget, bool hasWeapon)
    {
        int atk = _inventory != null ? _inventory.TotalAttack : 5;
        int dmg = hasWeapon ? atk + 4 : atk;
        Vector2 knockDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;

        if (target is WolfEnemy25D wolf)
        {
            string nm = wolf.EnemyName;
            wolf.TakeExternalDamage(dmg, knockDir, "Bạn", grantReward: true);
            if (wolf.IsAlive && _hud != null)
            {
                _hud.ShowToast($"Đánh trúng {nm} (-{dmg} HP)", 1.5f);
            }
            if (!wolf.IsAlive) ClearLock(false);
        }
        else if (target is ArenaGladiatorDuelist25D glad)
        {
            glad.TakeSkillDamage(dmg, knockDir * 0.20f, "Tấn công");
            if (!glad.IsActiveDuel) ClearLock(false);
        }
        else if (target is ArenaLeaderRebeccaNPC25D reb)
        {
            reb.TakeSkillDamage(dmg, knockDir * 0.18f, "Tấn công");
            if (!reb.IsInSelfDuel) ClearLock(false);
        }
        else if (target is CompanionNPC25D comp)
        {
            comp.TakeSkillDamage(dmg, knockDir * 0.20f, "Tấn công");
            if (!comp.IsInDuel) ClearLock(false);
        }
    }

    private float GetAttackReach(Component target)
    {
        float weaponReach = _playerAnimator != null ? _playerAnimator.CurrentWeaponAttackRange : 1.35f;
        float clamped = Mathf.Clamp(weaponReach * 0.85f, 1.05f, 1.48f);
        if (target is WolfEnemy25D w && w.IsBoss) clamped = Mathf.Max(clamped, 1.38f);
        return clamped;
    }

    private bool IsValidTarget(Component target)
    {
        if (target == null || _playerMover == null) return false;
        Transform playerParent = _playerMover.transform.parent;
        if (!target.gameObject.activeInHierarchy || !IsSameZone(target.transform, playerParent)) return false;

        if (target is WolfEnemy25D w) return w.IsAlive;
        if (target is ArenaGladiatorDuelist25D g) return g.IsActiveDuel;
        if (target is ArenaLeaderRebeccaNPC25D r) return r.IsInSelfDuel;
        if (target is CompanionNPC25D c) return c.IsInDuel;
        return false;
    }

    private static bool IsSameZone(Transform a, Transform playerParent)
    {
        if (a == null || playerParent == null) return false;
        return a.parent == playerParent || a.root == playerParent.root;
    }

    private Vector2 GetTargetLocalPosInPlayerParent(Component target)
    {
        Transform pParent = _playerMover != null ? _playerMover.transform.parent : null;
        if (pParent != null && target.transform.parent == pParent)
            return new Vector2(target.transform.localPosition.x, target.transform.localPosition.y);
        if (pParent != null)
        {
            Vector3 loc = pParent.InverseTransformPoint(target.transform.position);
            return new Vector2(loc.x, loc.y);
        }
        return new Vector2(target.transform.position.x, target.transform.position.y);
    }

    private static string GetTargetName(Component target)
    {
        if (target is WolfEnemy25D w) return w.EnemyName;
        if (target is ArenaGladiatorDuelist25D g) return g.FighterName;
        if (target is ArenaLeaderRebeccaNPC25D) return "Rebecca";
        if (target is CompanionNPC25D c) return c.NpcName;
        return "Mục tiêu";
    }

    private static void GetTargetVitals(Component target, out int hp, out int maxHp, out bool hasTopBossBar)
    {
        hp = 0; maxHp = 1; hasTopBossBar = false;
        if (target is WolfEnemy25D w) { hp = w.CurrentHp; maxHp = Mathf.Max(1, w.MaxHp); hasTopBossBar = w.IsBoss; }
        else if (target is ArenaGladiatorDuelist25D g) { hp = g.CurrentHp; maxHp = Mathf.Max(1, g.MaxHp); hasTopBossBar = true; }
        else if (target is ArenaLeaderRebeccaNPC25D r) { hp = r.SelfHp; maxHp = Mathf.Max(1, r.SelfMaxHp); hasTopBossBar = true; }
        else if (target is CompanionNPC25D c) { hp = c.DuelHp; maxHp = Mathf.Max(1, c.DuelMaxHp); hasTopBossBar = true; }
    }

    private static SpriteRenderer GetTargetSpriteRenderer(Component target)
    {
        if (target is WolfEnemy25D w) return w.SpriteRenderer;
        if (target is ArenaGladiatorDuelist25D g) return g.SpriteRenderer;
        if (target is ArenaLeaderRebeccaNPC25D r) return r.SpriteRenderer;
        if (target is CompanionNPC25D c) return c.SpriteRenderer;
        return target != null ? target.GetComponent<SpriteRenderer>() : null;
    }

    private void EnsureWorldIndicators()
    {
        if (_ringGo == null)
        {
            _ringGo = new GameObject("TargetLockRing_Runtime");
            _ringSr = _ringGo.AddComponent<SpriteRenderer>();
            _ringSr.sprite = _ringSprite;
            _ringSr.enabled = false;
        }
        if (_arrowGo == null)
        {
            _arrowGo = new GameObject("TargetLockArrow_Runtime");
            _arrowSr = _arrowGo.AddComponent<SpriteRenderer>();
            _arrowSr.sprite = _arrowSprite;
            _arrowSr.enabled = false;
        }
    }

    private void HideIndicators()
    {
        if (_ringSr != null) _ringSr.enabled = false;
        if (_arrowSr != null) _arrowSr.enabled = false;
    }

    private void UpdateWorldIndicators()
    {
        EnsureWorldIndicators();
        SpriteRenderer tSr = GetTargetSpriteRenderer(_lockedTarget);
        if (tSr == null || !tSr.enabled)
        {
            HideIndicators();
            return;
        }

        Transform tParent = _lockedTarget.transform.parent;
        if (_ringGo.transform.parent != tParent) _ringGo.transform.SetParent(tParent, false);
        if (_arrowGo.transform.parent != tParent) _arrowGo.transform.SetParent(tParent, false);
        if (tSr.sharedMaterial != null)
        {
            _ringSr.sharedMaterial = tSr.sharedMaterial;
            _arrowSr.sharedMaterial = tSr.sharedMaterial;
        }

        Bounds b = tSr.bounds;
        Vector3 footWorld = new Vector3(b.center.x, b.min.y + 0.08f, b.center.z);
        Vector3 headWorld = new Vector3(b.center.x, b.max.y + 0.16f + Mathf.Sin(Time.unscaledTime * 5.2f) * 0.06f, b.center.z);

        Vector3 footLocal = tParent != null ? tParent.InverseTransformPoint(footWorld) : footWorld;
        Vector3 headLocal = tParent != null ? tParent.InverseTransformPoint(headWorld) : headWorld;

        float widthRef = Mathf.Clamp(b.size.x * 1.15f, 0.72f, 2.40f);
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * (_isFocusAttacking ? 8.5f : 4.2f)) * (_isFocusAttacking ? 0.09f : 0.05f);
        Color ringCol = _isFocusAttacking
            ? new Color(1.0f, 0.30f, 0.24f, 0.96f)
            : new Color(1.0f, 0.80f, 0.24f, 0.92f);

        _ringGo.transform.localPosition = new Vector3(footLocal.x, footLocal.y, 0f);
        _ringGo.transform.localScale = new Vector3(widthRef * pulse, widthRef * 0.92f * pulse, 1f);
        _ringSr.color = ringCol;
        _ringSr.sortingLayerID = tSr.sortingLayerID;
        _ringSr.sortingOrder = tSr.sortingOrder - 1;
        _ringSr.enabled = true;

        _arrowGo.transform.localPosition = new Vector3(headLocal.x, headLocal.y, 0f);
        _arrowGo.transform.localScale = Vector3.one * (Mathf.Clamp(widthRef * 0.55f, 0.42f, 0.76f) * pulse);
        _arrowSr.color = ringCol;
        _arrowSr.sortingLayerID = tSr.sortingLayerID;
        _arrowSr.sortingOrder = tSr.sortingOrder + 5;
        _arrowSr.enabled = true;
    }

    private void InitStyles()
    {
        if (_nameStyle != null) return;
        _nameStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            normal = { textColor = new Color(1f, 0.94f, 0.76f) }
        };
        _metaStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
            normal = { textColor = new Color(0.84f, 0.88f, 0.96f) }
        };
        _badgeStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 9,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        _hpLblStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white }
        };
        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = Color.white, background = _btnBgTex },
            hover = { textColor = new Color(1f, 0.92f, 0.65f), background = _btnHoverTex },
            active = { textColor = Color.white, background = _btnHoverTex }
        };
        _btnAtkStyle = new GUIStyle(_btnStyle)
        {
            normal = { textColor = Color.white, background = _btnAtkBgTex },
            hover = { textColor = new Color(1f, 0.94f, 0.72f), background = _btnAtkHoverTex },
            active = { textColor = Color.white, background = _btnAtkHoverTex }
        };
    }

    private void OnGUI()
    {
        if (_lockedTarget == null || !IsValidTarget(_lockedTarget) || GameTitleMenu25D.IsOverlayOpen || (_hud != null && _hud.IsAnyPanelOpen))
        {
            _cardRect = Rect.zero;
            return;
        }
        if (NPCDrawer25D.Instance != null && NPCDrawer25D.Instance.IsOpen)
        {
            _cardRect = Rect.zero;
            return;
        }

        InitStyles();
        int prevDepth = GUI.depth;
        GUI.depth = -210;
        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        _lastGuiScale = ResponsiveGUI25D.LastScale;
        Rect safe = ResponsiveGUI25D.GetSafeRect(vw, vh);

        GetTargetVitals(_lockedTarget, out int hp, out int maxHp, out bool hasTopBossBar);
        string tName = GetTargetName(_lockedTarget);
        float dist = 0f;
        if (_playerMover != null)
        {
            Vector2 pPos = new Vector2(_playerMover.transform.localPosition.x, _playerMover.transform.localPosition.y);
            dist = Vector2.Distance(pPos, GetTargetLocalPosInPlayerParent(_lockedTarget));
        }

        float cw = Mathf.Clamp(safe.width * 0.28f, 224f, 340f);
        float ch = 56f;
        float cx = safe.x + (safe.width - cw) * 0.5f;
        float cy = safe.y + (hasTopBossBar ? 62f : 12f);
        if (safe.width < 920f && !hasTopBossBar && GameHUD25D.LastTopLeftCardRect.width > 0f && cx < GameHUD25D.LastTopLeftCardRect.xMax + 8f)
        {
            cy = GameHUD25D.LastTopLeftCardRect.yMax + 8f;
        }
        _cardRect = new Rect(cx, cy, cw, ch);

        Texture2D border = _isFocusAttacking ? _redBorderTex : _goldBorderTex;
        GUI.DrawTexture(_cardRect, border);
        GUI.DrawTexture(new Rect(cx + 1.5f, cy + 1.5f, cw - 3f, ch - 3f), _bgTex);

        // Badge pill + name + distance
        Rect badgeR = new Rect(cx + 8f, cy + 6f, _isFocusAttacking ? 68f : 56f, 16f);
        GUI.DrawTexture(badgeR, _isFocusAttacking ? _badgeFocusTex : _badgeLockTex);
        GUI.Label(badgeR, _isFocusAttacking ? "TẬP TRUNG" : "ĐÃ KHOÁ", _badgeStyle);

        float nameX = badgeR.xMax + 6f;
        float rightBtnsW = _isFocusAttacking ? 34f : 86f;
        GUI.Label(new Rect(nameX, cy + 4f, cw - (nameX - cx) - rightBtnsW - 36f, 20f), tName, _nameStyle);
        GUI.Label(new Rect(cx + cw - rightBtnsW - 44f, cy + 5f, 38f, 18f), $"{dist:F1}m", _metaStyle);

        // HP Bar
        Rect hpR = new Rect(cx + 8f, cy + 29f, cw - rightBtnsW - 18f, 18f);
        GUI.DrawTexture(hpR, _barTrackTex);
        float ratio = Mathf.Clamp01(hp / (float)Mathf.Max(1, maxHp));
        if (ratio > 0f)
        {
            GUI.DrawTexture(new Rect(hpR.x + 1f, hpR.y + 1f, (hpR.width - 2f) * ratio, hpR.height - 2f), _hpFillTex);
        }
        GUI.Label(hpR, $"{Mathf.Max(0, hp)} / {maxHp}", _hpLblStyle);

        // Action buttons: optional [ĐÁNH] + [×] unlock
        float btnY = cy + 13f;
        float btnH = 30f;
        if (!_isFocusAttacking)
        {
            Rect atkBtnR = new Rect(cx + cw - 82f, btnY, 46f, btnH);
            if (GUI.Button(atkBtnR, "ĐÁNH", _btnAtkStyle))
            {
                StartFocusAttack();
            }
        }
        Rect closeBtnR = new Rect(cx + cw - 32f, btnY, 24f, btnH);
        if (GUI.Button(closeBtnR, "×", _btnStyle))
        {
            ClearLock(true);
        }

        ResponsiveGUI25D.End(prevMatrix);
        GUI.depth = prevDepth;
    }

    private void BuildTextures()
    {
        _ringTex = BuildReticleRingTexture(128, 72);
        _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, 128, 72), new Vector2(0.5f, 0.5f), 100f);
        _arrowTex = BuildChevronTexture(48, 40);
        _arrowSprite = Sprite.Create(_arrowTex, new Rect(0, 0, 48, 40), new Vector2(0.5f, 0.5f), 100f);

        _bgTex = MakeTex(new Color(0.07f, 0.08f, 0.13f, 0.94f));
        _barTrackTex = MakeTex(new Color(0.04f, 0.05f, 0.08f, 1f));
        _hpFillTex = MakeTex(new Color(0.88f, 0.24f, 0.24f, 0.96f));
        _goldBorderTex = MakeTex(new Color(0.96f, 0.78f, 0.28f, 1f));
        _redBorderTex = MakeTex(new Color(1.0f, 0.34f, 0.26f, 1f));
        _badgeLockTex = MakeTex(new Color(0.68f, 0.48f, 0.10f, 0.96f));
        _badgeFocusTex = MakeTex(new Color(0.76f, 0.18f, 0.16f, 0.98f));
        _btnBgTex = MakeTex(new Color(0.20f, 0.24f, 0.32f, 0.96f));
        _btnHoverTex = MakeTex(new Color(0.32f, 0.38f, 0.48f, 1f));
        _btnAtkBgTex = MakeTex(new Color(0.70f, 0.18f, 0.16f, 0.98f));
        _btnAtkHoverTex = MakeTex(new Color(0.88f, 0.26f, 0.22f, 1f));
    }

    private static Texture2D BuildReticleRingTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float cx = (w - 1) * 0.5f;
        float cy = (h - 1) * 0.5f;
        float rx = w * 0.42f;
        float ry = h * 0.40f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x - cx) / rx;
                float ny = (y - cy) / ry;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = 0f;
                // Crisp outer ellipse ring
                float ring = 1f - Mathf.Abs(d - 1.0f) / 0.16f;
                if (ring > 0f) a = Mathf.Max(a, ring);
                // Soft inner floor glow
                if (d < 0.92f) a = Mathf.Max(a, 0.14f * (1f - d * 0.5f));
                // 4 cardinal crosshair notches
                if ((Mathf.Abs(nx) < 0.08f && d > 0.72f && d < 1.24f) ||
                    (Mathf.Abs(ny) < 0.10f && d > 0.74f && d < 1.22f))
                {
                    a = Mathf.Max(a, 0.95f);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D BuildChevronTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float cx = (w - 1) * 0.5f;
        for (int y = 0; y < h; y++)
        {
            // y=0 is bottom tip, y=h-1 is top wide bar
            float t = y / (float)(h - 1);
            float halfW = Mathf.Lerp(1.5f, w * 0.42f, t);
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x - cx);
                float a = 0f;
                if (dx <= halfW && t >= 0.08f && t <= 0.94f)
                {
                    // Dark outline around crisp downward triangle
                    bool edge = dx > halfW - 3.5f || t > 0.80f || t < 0.18f;
                    tex.SetPixel(x, y, edge ? new Color(0.25f, 0.06f, 0.06f, 0.95f) : new Color(1f, 1f, 1f, 0.98f));
                }
                else
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
        }
        tex.Apply();
        return tex;
    }

    private static Texture2D MakeTex(Color c)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private static void DestroyTex(Texture2D t)
    {
        if (t != null) Destroy(t);
    }
}
