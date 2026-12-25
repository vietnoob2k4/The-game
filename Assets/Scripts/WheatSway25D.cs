using UnityEngine;

/// <summary>
/// Gently animates golden wheat plots by cycling wind-sway sprite frames
/// with a spatial phase offset so wind ripples naturally across the field.
/// </summary>
[DisallowMultipleComponent]
public class WheatSway25D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] swayFrames;
    [SerializeField, Min(0.2f)] private float fps = 2.6f;

    private float _phaseOffset;

    public void Setup(SpriteRenderer sr, Sprite[] frames, float phase)
    {
        spriteRenderer = sr;
        swayFrames = frames;
        _phaseOffset = phase;
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (Mathf.Approximately(_phaseOffset, 0f))
        {
            _phaseOffset = transform.localPosition.x * 0.65f + transform.localPosition.y * 0.45f;
        }
    }

    private void Update()
    {
        if (spriteRenderer == null || swayFrames == null || swayFrames.Length < 2) return;
        int idx = Mathf.FloorToInt((Time.time * fps + _phaseOffset)) % swayFrames.Length;
        if (idx < 0) idx += swayFrames.Length;
        Sprite s = swayFrames[idx];
        if (s != null && spriteRenderer.sprite != s)
        {
            spriteRenderer.sprite = s;
        }
    }
}
