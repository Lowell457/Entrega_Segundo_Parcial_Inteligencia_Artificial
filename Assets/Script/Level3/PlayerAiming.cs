using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAiming : MonoBehaviour
{
    [SerializeField] private Camera cam;

    [Tooltip("Degrees/sec the player turns to face the cursor. Crank it high (or 0 = instant) so 'looking' feels responsive.")]
    [SerializeField] private float rotationSpeed = 1080f;

    // The stalker can read this instead of transform.forward if you want
    // detection to be instant while the mesh visually catches up.
    public Vector3 LookDirection { get; private set; }

    private void Awake()
    {
        if (cam == null) cam = Camera.main;
        LookDirection = transform.forward;
    }

    private void Update()
    {
        Vector3 aimDir = GetMouseAimDirection();
        if (aimDir.sqrMagnitude < 0.0001f) return;

        LookDirection = aimDir;

        Quaternion target = Quaternion.LookRotation(aimDir, Vector3.up);
        transform.rotation = rotationSpeed <= 0f
            ? target
            : Quaternion.RotateTowards(transform.rotation, target, rotationSpeed * Time.deltaTime);
    }

    private Vector3 GetMouseAimDirection()
    {
        if (Mouse.current == null || cam == null) return Vector3.zero;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(screenPos);

        // Intersect a flat plane at the player's height — no colliders needed.
        Plane ground = new Plane(Vector3.up, transform.position);
        if (!ground.Raycast(ray, out float enter)) return Vector3.zero;

        Vector3 worldPoint = ray.GetPoint(enter);
        Vector3 dir = worldPoint - transform.position;
        dir.y = 0f;
        return dir;
    }
}