using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Camera follow controller for 2.5D views.
/// Defaults to classic pixel-art 2:1 dimetric isometric (Orthographic, Pitch 30, Yaw 45).
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class CameraFollow25D : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0.6f, 0f);

    [Header("Projection & Angle (2:1 Isometric defaults)")]
    [SerializeField] private bool orthographic = true;
    [SerializeField, Min(0.5f)] private float orthographicSize = 7.2f;
    [SerializeField, Range(1f, 89f)] private float fieldOfView = 35f;
    [SerializeField, Range(5f, 85f)] private float pitch = 30f;
    [SerializeField, Range(-180f, 180f)] private float yaw = 45f;
    [SerializeField, Min(5f)] private float distance = 28f;

    [Header("Follow Smoothing")]
    [SerializeField, Min(0f)] private float smoothTime = 0.15f;

    [Header("Zoom Controls (Scroll Wheel / + / -)")]
    [SerializeField] private bool enableZoom = true;
    [SerializeField, Min(0.5f)] private float minOrthoSize = 2.0f;
    [SerializeField, Min(1f)] private float maxOrthoSize = 12.0f;
    [SerializeField, Min(0.05f)] private float scrollZoomSpeed = 0.45f;
    [SerializeField, Min(0.5f)] private float keyZoomSpeed = 3.5f;

    private Camera _camera;
    private GameHUD25D _hud;
    private Vector3 _velocity;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    public float OrthographicSize
    {
        get => orthographicSize;
        set => orthographicSize = Mathf.Max(0.5f, value);
    }

    public float SmoothTime
    {
        get => smoothTime;
        set => smoothTime = Mathf.Max(0f, value);
    }

    public float ScrollZoomSpeed
    {
        get => scrollZoomSpeed;
        set => scrollZoomSpeed = Mathf.Max(0.05f, value);
    }

    public bool InputEnabled { get; set; } = true;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
    }

    private void Start()
    {
        ApplyViewNow();
    }

    private void LateUpdate()
    {
        if (Application.isPlaying && enableZoom && orthographic && InputEnabled)
        {
            HandleZoomInput();
        }

        ApplyProjection();

        Quaternion desiredRot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = desiredRot;

        if (target == null)
        {
            return;
        }

        Vector3 desiredPos = ComputeCameraPosition(desiredRot);
        if (!Application.isPlaying || smoothTime <= 0f)
        {
            transform.position = desiredPos;
            _velocity = Vector3.zero;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);
        }
    }

    [ContextMenu("Apply View Now")]
    public void ApplyViewNow()
    {
        ApplyProjection();
        Quaternion desiredRot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = desiredRot;

        if (target != null)
        {
            transform.position = ComputeCameraPosition(desiredRot);
        }
        _velocity = Vector3.zero;
    }

    private Vector3 ComputeCameraPosition(Quaternion rot)
    {
        Vector3 focus = target.position + focusOffset;
        Vector3 forward = rot * Vector3.forward;
        return focus - forward * distance;
    }

    private void HandleZoomInput()
    {
        // Do not zoom the world camera while scrolling inside modals, the World Map, or the title overlay
        if (GameTitleMenu25D.IsOverlayOpen || GameMiniMap25D.IsWorldMapOpen) return;
        if (_hud == null) _hud = FindAnyObjectByType<GameHUD25D>(FindObjectsInactive.Include);
        if (_hud != null && _hud.IsAnyPanelOpen) return;

        float delta = 0f;

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                // Normalize mouse wheel notches (New Input System reports ~120 per notch on Windows)
                float normalized = Mathf.Clamp(scrollY / 120f, -3f, 3f);
                delta -= normalized * scrollZoomSpeed;
            }
        }

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed)
            {
                delta -= keyZoomSpeed * Time.unscaledDeltaTime;
            }
            if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed)
            {
                delta += keyZoomSpeed * Time.unscaledDeltaTime;
            }
        }

        if (Mathf.Abs(delta) > 0.0001f)
        {
            orthographicSize = Mathf.Clamp(orthographicSize + delta, minOrthoSize, maxOrthoSize);
        }
    }

    private void ApplyProjection()
    {
        if (_camera == null)
        {
            _camera = GetComponent<Camera>();
        }
        if (_camera == null)
        {
            return;
        }

        _camera.orthographic = orthographic;
        if (orthographic)
        {
            _camera.orthographicSize = orthographicSize;
        }
        else
        {
            _camera.fieldOfView = fieldOfView;
        }
    }
}
