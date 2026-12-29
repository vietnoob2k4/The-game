using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Heroic Centaur Gate Guard ("Nhân Mã Thủ Vệ") stationed in front of the Amazon Rainforest gate.
/// - Automatically warns the player when entering/approaching the dangerous jungle zone.
/// - Automatically intercepts and spear-attacks any WolfEnemy25D monster that approaches the gate.
/// - Supports [E] interaction via InteractionMenu25D & NPCDrawer25D for danger briefings & lore.
/// </summary>
[DisallowMultipleComponent]
public class AmazonCentaurGuardNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private FantasiaAmazonMap25D amazonMap;
    [SerializeField] private float sortScale = 100f;

    [Header("Identity & Dialogue")]
    [SerializeField] private string npcName = "Nhân Mã Thủ Vệ";
    [SerializeField] private string promptLabel = "[E] Nhân Mã Thủ Vệ (Canh cổng)";
    [SerializeField, Min(0.6f)] private float interactRadius = 1.65f;
    [SerializeField] private string dangerToastText = "Cảnh báo! Rừng Rậm Amazon phía trước rất nguy hiểm — Orc Rừng, Orc Giáp Sắt và Thủ lĩnh Orc Chùy đang lùng sục! Hãy chuẩn bị bình máu [Z].";
    [SerializeField] private string[] dialogueLines =
    {
        "Nhân Mã Thủ Vệ: Dừng lại đôi chút, lữ khách! Phía trước là vùng rừng sâu cực kỳ nguy hiểm.",
        "Nhân Mã Thủ Vệ: Chiến binh Orc Rừng tuần tra dọc đường mòn, còn Orc Giáp Sắt trấn giữ các cây cầu và lối vào Đền Mặt Trời.",
        "Nhân Mã Thủ Vệ: Sâu tận quảng trường phía Đông Nam có Thủ lĩnh Orc Chùy canh giữ. Hãy mang đủ bình máu (phím [Z]) rồi hãy tiến sâu!",
        "Nhân Mã Thủ Vệ: Cứ yên tâm, bất kỳ tên quái nào dám bén mảng lại gần cổng thành này đều sẽ lãnh mũi thương của ta!"
    };

    [Header("Guard Combat & Warning")]
    [SerializeField] private Vector2 gateAnchorLocal = new Vector2(20.68f, 10.34f);
    [SerializeField] private float warningRadius = 5.2f;
    [SerializeField] private float warningCooldown = 35f;
    [SerializeField] private float alertRadius = 9.0f;
    [SerializeField] private float gateAlertRadius = 11.5f;
    [SerializeField] private float leashRadius = 11.8f;
    [SerializeField] private float moveSpeed = 2.65f;
    [SerializeField] private float attackRange = 1.48f;
    [SerializeField] private int attackDamage = 32;
    [SerializeField] private float attackCooldown = 1.05f;
    [SerializeField] private float combatToastCooldown = 6f;

    [Header("Walk Frames (8 per direction)")]
    [SerializeField] private Sprite[] framesSE;
    [SerializeField] private Sprite[] framesSW;
    [SerializeField] private Sprite[] framesNE;
    [SerializeField] private Sprite[] framesNW;
    [SerializeField] private float walkFps = 10.5f;

    [Header("Attack Frames (8 per direction)")]
    [SerializeField] private Sprite[] attackSE;
    [SerializeField] private Sprite[] attackSW;
    [SerializeField] private Sprite[] attackNE;
    [SerializeField] private Sprite[] attackNW;
    [SerializeField] private float attackFps = 13f;

    private Vector2 _homePos;
    private int _facing = 1; // 0=SE, 1=SW, 2=NE, 3=NW (default SW watching down the jungle road)
    private float _walkTimer;
    private float _attackAnimTimer;
    private float _attackAnimDuration;
    private float _attackCdTimer;
    private float _warningCdTimer;
    private float _warningResetCheck;
    private float _alertBannerTimer;
    private float _combatToastTimer;
    private int _lineIndex;
    private bool _wasSameZone;
    private bool _inCombat;
    private bool _inRange;
    private WolfEnemy25D _targetEnemy;

    private readonly List<WolfEnemy25D> _cachedEnemies = new List<WolfEnemy25D>();
    private float _enemyScanTimer;

    private Texture2D _badgeBgTex;
    private Texture2D _badgeBorderTex;

    public string NpcName => npcName;
    public bool IsInCombat => _inCombat;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventoryStatus25D>(FindObjectsInactive.Include);
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (amazonMap == null && transform.parent != null)
            amazonMap = transform.parent.GetComponent<FantasiaAmazonMap25D>();

        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        if (amazonMap != null) gateAnchorLocal = amazonMap.ExitGateLocalPosition;

        _badgeBgTex = MakeTex(new Color(0.56f, 0.10f, 0.08f, 0.92f));
        _badgeBorderTex = MakeTex(new Color(1.0f, 0.80f, 0.25f, 0.95f));

        ApplyIdleSprite(1);
        UpdateDepthSort();
        RefreshEnemyCache();
    }

    private void OnDestroy()
    {
        if (_badgeBgTex != null) Destroy(_badgeBgTex);
        if (_badgeBorderTex != null) Destroy(_badgeBorderTex);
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
            _wasSameZone = false;
            _inRange = false;
            _inCombat = false;
            _targetEnemy = null;
            _warningCdTimer = 0f;
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        float dt = Time.deltaTime;
        if (_attackCdTimer > 0f) _attackCdTimer -= dt;
        if (_warningCdTimer > 0f) _warningCdTimer -= dt;
        if (_alertBannerTimer > 0f) _alertBannerTimer -= dt;
        if (_combatToastTimer > 0f) _combatToastTimer -= dt;

        _enemyScanTimer -= dt;
        if (_enemyScanTimer <= 0f)
        {
            _enemyScanTimer = 1.5f;
            RefreshEnemyCache();
        }

        Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        Vector2 toPlayer = pPos - pos;
        float distPlayer = toPlayer.magnitude;

        // Danger warning when player enters Amazon zone or approaches the gate guard
        if (!_wasSameZone)
        {
            _wasSameZone = true;
            if (distPlayer <= warningRadius * 1.4f && _warningCdTimer <= 0f)
                TriggerDangerWarning();
        }
        else if (distPlayer <= warningRadius && _warningCdTimer <= 0f)
        {
            TriggerDangerWarning();
        }
        else if (distPlayer > 11.5f)
        {
            _warningResetCheck += dt;
            if (_warningResetCheck > 4f && _warningCdTimer > 3f)
            {
                _warningCdTimer = 0f;
                _warningResetCheck = 0f;
            }
        }
        else
        {
            _warningResetCheck = 0f;
        }

        // Priority 1: Intercept & attack any monster approaching the gate or guard post
        _targetEnemy = FindThreatEnemy(pos);
        Vector2 moveDir = Vector2.zero;

        if (_targetEnemy != null)
        {
            _inCombat = true;
            Vector2 ePos = new Vector2(_targetEnemy.transform.localPosition.x, _targetEnemy.transform.localPosition.y);
            Vector2 toEnemy = ePos - pos;
            float distEnemy = toEnemy.magnitude;

            if (_attackAnimTimer > 0f)
            {
                SetFacingFromVector(toEnemy);
            }
            else if (distEnemy > attackRange * 0.9f)
            {
                moveDir = toEnemy.normalized;
                Vector2 delta = moveDir * (moveSpeed * dt);
                pos = (amazonMap != null) ? amazonMap.ClampMove(pos, delta) : (pos + delta);
            }
            else
            {
                SetFacingFromVector(toEnemy);
                if (_attackCdTimer <= 0f)
                {
                    PerformSpearAttack(_targetEnemy, toEnemy);
                }
            }
        }
        else
        {
            _inCombat = false;
            Vector2 toHome = _homePos - pos;
            if (_attackAnimTimer <= 0f && toHome.magnitude > 0.14f)
            {
                moveDir = toHome.normalized;
                Vector2 delta = moveDir * (moveSpeed * 0.85f * dt);
                pos = (amazonMap != null) ? amazonMap.ClampMove(pos, delta) : (pos + delta);
            }
            else if (_attackAnimTimer <= 0f)
            {
                pos = _homePos;
                if (distPlayer <= interactRadius * 1.8f)
                    SetFacingFromVector(toPlayer);
                else
                    _facing = 1; // SW watching the road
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

    private void TriggerDangerWarning()
    {
        _warningCdTimer = warningCooldown;
        _alertBannerTimer = 6.5f;
        if (hud != null)
            hud.ShowToast(dangerToastText);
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
            float distGate = Vector2.Distance(ePos, gateAnchorLocal);

            // Allow slight leash extension for current target
            float maxHome = (e == _targetEnemy) ? leashRadius : alertRadius;
            float maxGate = (e == _targetEnemy) ? (gateAlertRadius + 2.0f) : gateAlertRadius;

            if (distHome > maxHome && distGate > maxGate) continue;

            float dGuard = Vector2.Distance(ePos, guardPos);
            if (dGuard < bestDist)
            {
                bestDist = dGuard;
                best = e;
            }
        }
        return best;
    }

    private void PerformSpearAttack(WolfEnemy25D target, Vector2 toEnemy)
    {
        _attackCdTimer = attackCooldown;
        Sprite[] atkSet = GetAttackFrames(_facing);
        if (atkSet != null && atkSet.Length > 0 && attackFps > 0f)
        {
            _attackAnimDuration = atkSet.Length / attackFps;
            _attackAnimTimer = _attackAnimDuration;
        }

        Vector2 knock = toEnemy.sqrMagnitude > 0.0001f ? toEnemy.normalized : Vector2.down;
        target.TakeExternalDamage(attackDamage, knock, npcName, grantReward: false);

        if (_combatToastTimer <= 0f && hud != null)
        {
            _combatToastTimer = combatToastCooldown;
            hud.ShowToast($"{npcName} phóng thương chặn đứng {target.EnemyName} gần cổng!");
        }
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string baseMsg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Phía trước rất nguy hiểm, hãy cẩn thận!";

        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Nghe cảnh báo tiếp", () => AdvanceLine(drawer), primary: true),
            new NPCDrawer25D.DrawerAction("Thông tin quái vật", () =>
            {
                drawer.SetMessage("• Chiến binh Orc Rừng (HP 115, ATK 16): Tuần tra đường Bắc, làng bộ tộc & cầu Tây.\n"
                    + "• Orc Giáp Sắt (HP 175, ATK 21): Canh giữ cầu trung tâm, cầu Đông & lối vào Đền.\n"
                    + "• Thủ lĩnh Orc Chùy (Boss • HP 360, ATK 27): Quảng trường Đền Mặt Trời (Đông Nam).");
            }),
            new NPCDrawer25D.DrawerAction("Đã hiểu", () => drawer.Close(this))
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

    private string StripPrefix(string line)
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
                spriteRenderer.sprite = atkSet[idx];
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
            spriteRenderer.sprite = set[idx];
        }
        else
        {
            _walkTimer = 0f;
            spriteRenderer.sprite = set[0];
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
        if (!gameObject.activeInHierarchy || playerTransform == null || playerTransform.parent != transform.parent)
            return;
        if (!_inCombat && _alertBannerTimer <= 0f)
            return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        Vector3 worldTop = transform.position + transform.up * 1.15f;
        if (!ResponsiveGUI25D.WorldToVirtual(cam, worldTop, vw, vh, out Vector2 vPos))
        {
            ResponsiveGUI25D.End(prevMatrix);
            return;
        }

        string tag = _inCombat ? "! BẢO VỆ CỔNG !" : "! NGUY HIỂM !";
        float bw = _inCombat ? 126f : 104f;
        float bh = 22f;
        float sx = vPos.x - bw * 0.5f;
        float sy = vPos.y - 24f;

        GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, bw + 2f, bh + 2f), _badgeBorderTex);
        GUI.DrawTexture(new Rect(sx, sy, bw, bh), _badgeBgTex);

        GUIStyle st = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1.0f, 0.94f, 0.72f) }
        };
        GUI.Label(new Rect(sx, sy, bw, bh), tag, st);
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
