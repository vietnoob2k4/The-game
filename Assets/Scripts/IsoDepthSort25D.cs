using UnityEngine;

/// <summary>
/// Sorts 2.5D isometric sprites back-to-front along the camera's ground depth axis (X + Z)
/// so characters walk cleanly behind and in front of furniture without wall clipping.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class IsoDepthSort25D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private int orderOffset = 0;
    [SerializeField] private float sortScale = 20f;

    private int _lastOrder = int.MinValue;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        UpdateSortOrder();
    }

    private void LateUpdate()
    {
        UpdateSortOrder();
    }

    public void UpdateSortOrder()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        // Camera yaw 45 looks toward (+X, +Z), so larger (x + z) is farther back.
        int order = -Mathf.RoundToInt((transform.position.x + transform.position.z) * sortScale) + orderOffset;
        if (order != _lastOrder)
        {
            spriteRenderer.sortingOrder = order;
            _lastOrder = order;
        }
    }
}
