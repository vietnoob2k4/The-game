using UnityEngine;

/// <summary>
/// Animates golden wheat plots with a gentle continuous ambient wind frame cycle.
/// Walk-through rustle, parting push, tilt, color flash, and chaff particles are disabled.
/// </summary>
[DisallowMultipleComponent]
public class WheatSway25D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] swayFrames;
    [SerializeField, Min(0.2f)] private float fps = 2.6f;

    private float _phaseOffset;
    private float _frameTime;
    private bool _initialized;

    public void Setup(SpriteRenderer sr, Sprite[] frames, float phase)
    {
        spriteRenderer = sr;
        swayFrames = frames;
        _phaseOffset = phase;
        _initialized = true;
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (!_initialized && Mathf.Approximately(_phaseOffset, 0f))
        {
            Vector3 p = transform.localPosition;
            _phaseOffset = p.x * 0.65f + p.y * 0.45f;
        }
        _initialized = true;
    }

    private void Update()
    {
        if (spriteRenderer == null || swayFrames == null || swayFrames.Length < 2) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        _frameTime += dt * fps;
        int idx = Mathf.FloorToInt(_frameTime + _phaseOffset) % swayFrames.Length;
        if (idx < 0) idx += swayFrames.Length;

        Sprite s = swayFrames[idx];
        if (s != null && spriteRenderer.sprite != s)
        {
            spriteRenderer.sprite = s;
        }
    }
}
