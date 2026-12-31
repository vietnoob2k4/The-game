using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Autonomous 4-direction patrolling NPC for GymInterior (8-frame walk cycle per direction).
/// Walks smoothly between verified walkable waypoints, pauses briefly, depth-sorts every frame,
/// and supports pressing [E] nearby to pause and chat with a responsive dialogue box.
/// </summary>
[DisallowMultipleComponent]
public class GymPatrolNPC25D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameHUD25D hud;
    [SerializeField] private ApartmentWalkBounds25D walkBounds;

    [Header("Walk Sprites (8 frames per direction: SE, SW, NE, NW)")]
    [SerializeField] private Sprite[] walkSE;
    [SerializeField] private Sprite[] walkSW;
    [SerializeField] private Sprite[] walkNE;
    [SerializeField] private Sprite[] walkNW;

    [Header("Patrol Settings")]
    [SerializeField] private Vector2[] waypointsPx;
    [SerializeField] private Vector2[] waypointsLocal;
    [SerializeField, Min(0.1f)] private float moveSpeed = 1.05f;
    [SerializeField, Min(0.05f)] private float frameRate = 9f;
    [SerializeField, Min(0.2f)] private float pauseMin = 1.2f;
    [SerializeField, Min(0.2f)] private float pauseMax = 2.6f;
    [SerializeField] private float sortScale = 100f;

    [Header("Dialogue")]
    [SerializeField] private Sprite portraitSprite;
    [SerializeField, Min(0.3f)] private float interactRadius = 0.95f;
    [SerializeField] private string promptLabel = "[E] Trò chuyện";
    [SerializeField] private string[] dialogueLines;

    private int _wpIndex;
    private float _pauseTimer;
    private float _animTime;
    private int _facing; // 0=SE, 1=SW, 2=NE, 3=NW
    private bool _inRange;
    private int _lineIndex;

    private Texture2D _panelBg;
    private Texture2D _goldBorder;
    private GUIStyle _pillStyle;
    private GUIStyle _textStyle;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        _panelBg = MakeTex(new Color(0.10f, 0.11f, 0.15f, 0.94f));
        _goldBorder = MakeTex(new Color(0.90f, 0.72f, 0.34f, 1f));
        _pauseTimer = Random.Range(0.2f, 1.0f);
        UpdateDepthSort();
        ApplyFrame(0);
    }

    private void OnDestroy()
    {
        if (_panelBg != null) Destroy(_panelBg);
        if (_goldBorder != null) Destroy(_goldBorder);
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

        // Check proximity & dialogue input
        if (playerTransform != null &&
            ModernCityWorld25D.TryGetPlayerLocalInParent(transform.parent, playerTransform, out Vector2 playerInMyParent))
        {
            float dist = Vector2.Distance(
                playerInMyParent,
                new Vector2(transform.localPosition.x, transform.localPosition.y)
            );
            _inRange = dist <= interactRadius;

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
                    string shownLabel = !string.IsNullOrEmpty(promptLabel) && promptLabel.StartsWith("[E] ")
                        ? "[E] " + StoryDialogue25D.ResolveNpcDisplayName(this, ExtractNpcName())
                        : promptLabel;
                    InteractionMenu25D.EnsureInstance(hud).Register(this, shownLabel, () =>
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

        if (drawerOpen)
        {
            ApplyFrame(0);
            UpdateDepthSort();
            return;
        }

        // Patrol along waypoints (supports either pixel waypoints via walkBounds OR direct local waypoints)
        bool useLocal = waypointsLocal != null && waypointsLocal.Length >= 2;
        int wpCount = useLocal ? waypointsLocal.Length : (waypointsPx != null ? waypointsPx.Length : 0);
        if (wpCount < 2 || (!useLocal && walkBounds == null))
        {
            ApplyFrame(0);
            UpdateDepthSort();
            return;
        }

        if (_pauseTimer > 0f)
        {
            _pauseTimer -= Time.deltaTime;
            ApplyFrame(0);
            UpdateDepthSort();
            return;
        }

        Vector3 targetLocal = useLocal
            ? (Vector3)waypointsLocal[_wpIndex % wpCount]
            : walkBounds.PixelToLocal(waypointsPx[_wpIndex % wpCount].x, waypointsPx[_wpIndex % wpCount].y);
        Vector2 cur = new Vector2(transform.localPosition.x, transform.localPosition.y);
        Vector2 tgt = new Vector2(targetLocal.x, targetLocal.y);
        Vector2 to = tgt - cur;
        float distToWp = to.magnitude;

        if (distToWp <= 0.04f)
        {
            _wpIndex = (_wpIndex + 1) % wpCount;
            _pauseTimer = Random.Range(pauseMin, pauseMax);
            ApplyFrame(0);
            UpdateDepthSort();
            return;
        }

        Vector2 dir = to / distToWp;
        UpdateFacing(dir);
        float step = Mathf.Min(distToWp, moveSpeed * Time.deltaTime);
        Vector2 next = cur + dir * step;
        transform.localPosition = new Vector3(next.x, next.y, 0f);

        _animTime += Time.deltaTime * frameRate;
        int frame = Mathf.FloorToInt(_animTime) % 8;
        ApplyFrame(frame);
        UpdateDepthSort();
    }

    private void FaceToward(Vector3 targetLocal)
    {
        Vector2 dir = new Vector2(
            targetLocal.x - transform.localPosition.x,
            targetLocal.y - transform.localPosition.y
        );
        if (dir.sqrMagnitude > 0.0001f)
        {
            UpdateFacing(dir.normalized);
        }
    }

    private void UpdateFacing(Vector2 dir)
    {
        if (dir.y <= 0f)
            _facing = dir.x >= 0f ? 0 : 1; // SE / SW
        else
            _facing = dir.x >= 0f ? 2 : 3; // NE / NW
    }

    private void ApplyFrame(int index)
    {
        if (spriteRenderer == null) return;
        Sprite[] set = _facing == 0 ? walkSE : (_facing == 1 ? walkSW : (_facing == 2 ? walkNE : walkNW));
        if (set == null || set.Length == 0) return;
        spriteRenderer.sprite = set[Mathf.Clamp(index, 0, set.Length - 1)];
    }

    public void UpdateDepthSort()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -Mathf.RoundToInt(transform.localPosition.y * sortScale)
                + ModernCityWorld25D.GetSortOrderOffset(transform.parent);
        }
    }

    private void InitStyles()
    {
        if (_pillStyle != null) return;
        _pillStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(1f, 0.90f, 0.55f), background = _panelBg }
        };
        _textStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.96f, 0.96f, 0.98f) }
        };
    }

    private void OpenDrawer(NPCDrawer25D drawer)
    {
        string msg = (dialogueLines != null && dialogueLines.Length > 0)
            ? StripPrefix(dialogueLines[_lineIndex % dialogueLines.Length])
            : "Chào bạn!";

        var actions = new System.Collections.Generic.List<NPCDrawer25D.DrawerAction>
        {
            new NPCDrawer25D.DrawerAction("Nói chuyện", () => AdvanceLine(drawer), primary: true),
            new NPCDrawer25D.DrawerAction("Đóng", () => drawer.Close(this))
        };

        Sprite portrait = portraitSprite != null ? portraitSprite
            : ((walkSE != null && walkSE.Length > 0 && walkSE[0] != null) ? walkSE[0]
                : ((walkSW != null && walkSW.Length > 0 && walkSW[0] != null) ? walkSW[0]
                    : (spriteRenderer != null ? spriteRenderer.sprite : null)));
        drawer.Open(this, ExtractNpcName(), msg, portrait, actions);
    }

    private void AdvanceLine(NPCDrawer25D drawer)
    {
        if (dialogueLines == null || dialogueLines.Length == 0) return;
        _lineIndex = (_lineIndex + 1) % dialogueLines.Length;
        drawer.SetMessage(StripPrefix(dialogueLines[_lineIndex]));
    }

    private void OnGUI()
    {
        // Prompts are rendered by centralized InteractionMenu25D (right-side stacked list).
    }

    private void DrawBordered(Rect rect, Texture2D bg, Texture2D border, float thickness)
    {
        GUI.DrawTexture(rect, border);
        GUI.DrawTexture(new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f), bg);
    }

    private static Texture2D MakeTex(Color col)
    {
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, col);
        t.Apply();
        return t;
    }
}
