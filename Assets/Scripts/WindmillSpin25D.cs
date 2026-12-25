using UnityEngine;

/// <summary>
/// Continuously spins the windmill sail rotor smoothly around its local Z axis.
/// </summary>
[DisallowMultipleComponent]
public class WindmillSpin25D : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 26f;

    private void Update()
    {
        transform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime, Space.Self);
    }
}
