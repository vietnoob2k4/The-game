using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Allows the player to press E near the bedroom wardrobe to toggle between
/// the Black Tactical outfit and the Brown Jacket outfit.
/// </summary>
[DisallowMultipleComponent]
public class WardrobeInteract25D : MonoBehaviour
{
    [SerializeField] private ApartmentWalkBounds25D houseBounds;
    [SerializeField] private MainHouseMap25D houseTileMap;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerSpriteAnimator25D playerAnimator;
    [SerializeField] private Vector2 wardrobePointPx = new Vector2(655f, 290f);
    [SerializeField, Min(0.2f)] private float interactRadius = 0.72f;

    private bool _inRange;
    private string _toastText;
    private float _toastTimer;
    private GUIStyle _pillStyle;
    private Texture2D _pillBg;

    private void Awake()
    {
        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.85f));
        _pillBg.Apply();
    }

    private void OnDestroy()
    {
        if (_pillBg != null)
        {
            Destroy(_pillBg);
        }
    }

    private void Update()
    {
        if (_toastTimer > 0f)
        {
            _toastTimer -= Time.deltaTime;
        }

        if ((houseTileMap == null && houseBounds == null) || playerTransform == null || playerAnimator == null || !gameObject.activeInHierarchy)
        {
            _inRange = false;
            return;
        }

        Vector3 targetLocal = houseTileMap != null
            ? (Vector3)houseTileMap.WardrobeLocalPosition
            : houseBounds.PixelToLocal(wardrobePointPx.x, wardrobePointPx.y);
        Vector2 playerLocal = new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y);
        float effectiveRadius = houseTileMap != null ? Mathf.Max(interactRadius, 1.15f) : interactRadius;
        _inRange = Vector2.Distance(playerLocal, new Vector2(targetLocal.x, targetLocal.y)) <= effectiveRadius;

        if (_inRange)
        {
            InteractionMenu25D.EnsureInstance().Register(this, "Đổi trang phục", CycleOutfit);
        }
    }

    private void CycleOutfit()
    {
        if (playerAnimator == null) return;
        PlayerSpriteAnimator25D.OutfitType outfit = playerAnimator.ToggleOutfit();
        _toastText = outfit == PlayerSpriteAnimator25D.OutfitType.BrownJacket
            ? "Đã đổi trang phục: Áo khoác nâu"
            : (outfit == PlayerSpriteAnimator25D.OutfitType.CodeHoodie
                ? "Đã đổi trang phục: Hoodie I ♥ CODE"
                : "Đã đổi trang phục: Đồ chiến thuật đen");
        _toastTimer = 2.0f;
    }

    private void OnGUI()
    {
        // Prompt is rendered by InteractionMenu25D; only show brief outfit toast here.
        if (_toastTimer <= 0f || string.IsNullOrEmpty(_toastText))
        {
            return;
        }

        if (_pillStyle == null)
        {
            _pillStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white, background = _pillBg },
                padding = new RectOffset(14, 14, 8, 8)
            };
        }

        Matrix4x4 prevMatrix = ResponsiveGUI25D.Begin(out float vw, out float vh);
        float w = Mathf.Min(320f, vw - 24f);
        float h = 38f;
        GUI.Box(new Rect((vw - w) * 0.5f, vh - 86f, w, h), _toastText, _pillStyle);
        ResponsiveGUI25D.End(prevMatrix);
    }
}
