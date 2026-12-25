using UnityEngine;

/// <summary>
/// Keeps a 2D sprite facing the active camera in a 2.5D (3D world + 2D sprite) scene.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class Billboard25D : MonoBehaviour
{
    public enum BillboardMode
    {
        /// <summary>Matches the camera's full rotation (classic HD-2D look, avoids foreshortening).</summary>
        FaceCamera,
        /// <summary>Rotates around the Y axis only so the sprite stands strictly vertical.</summary>
        UprightYOnly
    }

    [SerializeField] private BillboardMode mode = BillboardMode.FaceCamera;
    [SerializeField] private Camera targetCamera;

    private void LateUpdate()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null)
        {
            return;
        }

        Quaternion desired;
        if (mode == BillboardMode.FaceCamera)
        {
            desired = cam.transform.rotation;
        }
        else
        {
            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                return;
            }
            desired = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        if (Quaternion.Angle(transform.rotation, desired) > 0.01f)
        {
            transform.rotation = desired;
        }
    }
}
