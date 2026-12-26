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

    private Vector2 _homePos;
    private bool _recruited;
    private bool _waiting;
    private bool _inRange;
    private bool _isAttacking;
    private float _attackAnimTime;
    private float _attackCooldownTimer;
    private bool _hitAppliedThisSwing;
    private WolfEnemy25D _currentTarget;
    private float _walkAnimTime;
    private int _facing; // 0=SE, 1=SW, 2=NE, 3=NW
    private int _lineIndex;
    private Texture2D _pillBg;
    private GUIStyle _pillStyle;

    public bool IsRecruited => _recruited;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (hud == null) hud = FindAnyObjectByType<GameHUD25D>();
        _homePos = new Vector2(transform.localPosition.x, transform.localPosition.y);
        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.90f));
        _pillBg.Apply();
        UpdateDepthSort();
        ApplyWalkFrame(0);
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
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
            if (NPCDrawer25D.Instance != null) NPCDrawer25D.Instance.Close(this);
            return;
        }

        if (_attackCooldownTimer > 0f) _attackCooldownTimer -= Time.deltaTime;

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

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
                    InteractionMenu25D.EnsureInstance(hud).Register(this, promptLabel, () =>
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

        if ((_recruited && !_waiting) || (!_recruited && fightBeforeRecruit))
        {
            // 1. Try engaging nearby enemies first (Goblin Slayer fights even before recruit)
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
            else if (_recruited && !_waiting && playerTransform != null && playerTransform.parent == transform.parent)
            {
                // 2. Otherwise follow behind the player (only once recruited)
                Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
                Vector2 pPos = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
                Vector2 toPlayer = pPos - pos;
                float dist = toPlayer.magnitude;

                if (dist > followDistance)
                {
                    Vector2 dir = toPlayer / dist;
                    float step = Mathf.Min(moveSpeed * Time.deltaTime, dist - followDistance * 0.9f);
                    pos += dir * Mathf.Max(0f, step);
                    transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                    FaceVector(dir);
                    _walkAnimTime += Time.deltaTime * walkFps;
                    ApplyWalkFrame(Mathf.FloorToInt(_walkAnimTime));
                }
                else
                {
                    _walkAnimTime = 0f;
                    FaceVector(toPlayer);
                    ApplyWalkFrame(0);
                }
            }
            else if (!_recruited && fightBeforeRecruit)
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
        WolfEnemy25D[] wolves = FindObjectsByType<WolfEnemy25D>(FindObjectsSortMode.None);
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

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Xin chào!";

        List<NPCDrawer25D.DrawerAction> actions = new List<NPCDrawer25D.DrawerAction>();
        if (!_recruited)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Mời đồng hành", () =>
            {
                _recruited = true;
                _waiting = false;
                drawer.SetMessage(recruitMessage);
                if (hud != null) hud.ShowToast($"{npcName} đã gia nhập đồng hành!");
            }, primary: true));
        }
        else if (!_waiting)
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Chờ tại đây", () =>
            {
                _waiting = true;
                drawer.SetMessage("Được rồi, tớ sẽ đứng canh ở đây. Khi nào cần cứ gọi nhé!");
                if (hud != null) hud.ShowToast($"{npcName} đang chờ tại đây.");
            }));
        }
        else
        {
            actions.Add(new NPCDrawer25D.DrawerAction("Đi cùng tớ", () =>
            {
                _waiting = false;
                drawer.SetMessage("Sẵn sàng rồi! Lên đường thôi.");
                if (hud != null) hud.ShowToast($"{npcName} tiếp tục đồng hành!");
            }, primary: true));
        }

        actions.Add(new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)));
        actions.Add(new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this)));

        Sprite portrait = (walkSW != null && walkSW.Length > 0 && walkSW[0] != null) ? walkSW[0]
            : ((walkSE != null && walkSE.Length > 0 && walkSE[0] != null) ? walkSE[0]
                : (spriteRenderer != null ? spriteRenderer.sprite : null));
        drawer.Open(this, npcName, msg, portrait, actions);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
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

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
