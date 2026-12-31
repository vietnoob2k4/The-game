using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Makes an NPC smoothly follow a leader NPC (e.g., Hibari following Sagiri)
/// using 4-direction 8-frame walk animations, depth sorting, and [E] dialogue.
/// </summary>
[DisallowMultipleComponent]
public class FollowNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform leaderTransform;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameHUD25D hud;

    [Header("Walk Sprites (8 frames per direction: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;

    [Header("Follow Settings")]
    [SerializeField, Min(0.1f)] private float followDistance = 0.56f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 1.0f;
    [SerializeField, Min(0.05f)] private float frameRate = 9f;
    [SerializeField] private float sortScale = 100f;

    [Header("Dialogue")]
    [SerializeField, Min(0.3f)] private float interactRadius = 0.72f;
    [SerializeField] private string promptLabel = "[E] Hibari";
    [SerializeField] private string[] dialogueLines;

    private float _animTime;
    private int _facing; // 0=SE, 1=SW, 2=NE, 3=NW
    private bool _inRange;
    private int _lineIndex;
    private Texture2D _pillBg;
    private GUIStyle _pillStyle;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.90f));
        _pillBg.Apply();
        UpdateDepthSort();
        ApplyFrame(0);
    }

    private void OnDestroy()
    {
        if (_pillBg != null) Destroy(_pillBg);
    }

    private string ExtractNpcName()
    {
        if (string.IsNullOrEmpty(promptLabel)) return name;
        return promptLabel.Replace("[E] ", "").Trim();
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

        NPCDrawer25D drawer = NPCDrawer25D.EnsureInstance(hud);
        bool drawerOpen = drawer.IsOwner(this);

        if (playerTransform != null &&
            ModernCityWorld25D.TryGetPlayerLocalInParent(transform.parent, playerTransform, out Vector2 playerInMyParent))
        {
            float distP = Vector2.Distance(
                playerInMyParent,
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
                        if (playerTransform != null &&
                            ModernCityWorld25D.TryGetPlayerLocalInParent(transform.parent, playerTransform, out Vector2 pNow))
                            FaceToward(new Vector3(pNow.x, pNow.y, 0f));
                        ApplyFrame(0);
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
            if (drawerOpen)
            {
                drawer.Close(this);
                drawerOpen = false;
            }
        }

        if (!drawerOpen && leaderTransform != null)
        {
            Vector2 pos = new Vector2(transform.localPosition.x, transform.localPosition.y);
            Vector2 target = new Vector2(leaderTransform.localPosition.x, leaderTransform.localPosition.y);
            Vector2 toLeader = target - pos;
            float dist = toLeader.magnitude;

            if (dist > followDistance)
            {
                Vector2 dir = toLeader / dist;
                float step = Mathf.Min(moveSpeed * Time.deltaTime, dist - followDistance * 0.9f);
                pos += dir * Mathf.Max(0f, step);
                transform.localPosition = new Vector3(pos.x, pos.y, 0f);
                FaceVector(dir);
                _animTime += Time.deltaTime * frameRate;
                ApplyFrame(Mathf.FloorToInt(_animTime));
            }
            else
            {
                _animTime = 0f;
                FaceVector(toLeader);
                ApplyFrame(0);
            }
        }

        UpdateDepthSort();
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Xin chào!";
        var actions = new List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer)),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };
        Sprite portrait = (walkSE != null && walkSE.Length > 0 && walkSE[0] != null) ? walkSE[0]
            : ((walkSW != null && walkSW.Length > 0 && walkSW[0] != null) ? walkSW[0]
                : (spriteRenderer != null ? spriteRenderer.sprite : null));
        drawer.Open(this, ExtractNpcName(), msg, portrait, actions);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    private void FaceToward(Vector3 worldOrLocal)
    {
        Vector2 diff = new Vector2(worldOrLocal.x - transform.localPosition.x, worldOrLocal.y - transform.localPosition.y);
        FaceVector(diff);
    }

    private void FaceVector(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        if (dir.y >= 0f) _facing = dir.x >= 0f ? 2 : 3;
        else _facing = dir.x >= 0f ? 0 : 1;
    }

    private void ApplyFrame(int rawIdx)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = _facing == 0 ? walkSE : (_facing == 1 ? walkSW : (_facing == 2 ? walkNE : walkNW));
        if (set == null || set.Length == 0) return;
        Sprite s = set[Mathf.Abs(rawIdx) % set.Length];
        if (s != null) spriteRenderer.sprite = s;
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale)
                + ModernCityWorld25D.GetSortOrderOffset(transform.parent);
        }
    }

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }
}
