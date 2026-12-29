using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Collectible knife pickup placed inside MainHouse.
/// Gently bobs in place; press E when near to add the knife to the player's Inventory.
/// </summary>
[DisallowMultipleComponent]
public class KnifePickup25D : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerInventoryStatus25D inventory;
    [SerializeField] private Texture2D knifeIconTexture;
    [SerializeField] private GameHUD25D hud;
    [SerializeField, Min(0.2f)] private float interactRadius = 0.85f;
    [SerializeField] private float bobAmplitude = 0.04f;
    [SerializeField] private float bobSpeed = 2.6f;

    private Vector3 _baseLocalPos;
    private bool _inRange;
    private bool _collected;
    private GUIStyle _pillStyle;
    private Texture2D _pillBg;

    public static event System.Action OnAnyKnifeCollected;

    public Texture2D KnifeIconTexture => knifeIconTexture;

    private void Awake()
    {
        Vector3 lp = transform.localPosition;
        if (Mathf.Abs(lp.z) > 0.0001f)
        {
            lp.z = 0f;
            transform.localPosition = lp;
        }
        _baseLocalPos = lp;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = -Mathf.RoundToInt(_baseLocalPos.y * 100f) + 40;
        }
        _pillBg = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        _pillBg.SetPixel(0, 0, new Color(0.10f, 0.11f, 0.15f, 0.88f));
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
        if (_collected || !gameObject.activeInHierarchy)
        {
            _inRange = false;
            return;
        }

        // Gentle gleam bob
        float offset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.localPosition = _baseLocalPos + new Vector3(0f, offset, 0f);

        if (playerTransform == null) return;
        float dist = Vector2.Distance(
            new Vector2(playerTransform.localPosition.x, playerTransform.localPosition.y),
            new Vector2(_baseLocalPos.x, _baseLocalPos.y)
        );
        _inRange = dist <= Mathf.Max(interactRadius, 1.05f);

        if (_inRange && (hud == null || !hud.IsAnyPanelOpen))
        {
            InteractionMenu25D.EnsureInstance(hud).Register(this, "Nhặt Dao bếp", Collect);
        }
    }

    private void Collect()
    {
        if (inventory != null)
        {
            inventory.AddItem(new PlayerInventoryStatus25D.InventoryItem
            {
                id = "knife",
                displayName = "Dao bếp",
                description = "Con dao sắc lấy từ trong nhà. Trang bị trong túi đồ [I] để tăng sát thương và chém quái.",
                category = PlayerInventoryStatus25D.ItemCategory.Weapon,
                quantity = 1,
                attackBonus = 12,
                icon = knifeIconTexture
            });
        }

        _collected = true;
        _inRange = false;
        if (hud != null)
        {
            hud.ShowToast("Đã nhặt: Dao bếp (+12 ATK) — Nhấn [I] để trang bị!");
        }
        OnAnyKnifeCollected?.Invoke();
        gameObject.SetActive(false);
    }

    private void OnGUI()
    {
        // Interaction prompt is rendered by centralized Genshin-style InteractionMenu25D.
    }
}
