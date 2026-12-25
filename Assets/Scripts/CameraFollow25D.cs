using UnityEngine;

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

    private Camera _camera;
    private Vector3 _velocity;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    private void Awake()
    {
        _camera = GetComponent<Camera>();
    }

    private void Start()
    {
        ApplyViewNow();
    }

    private void LateUpdate()
    {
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
