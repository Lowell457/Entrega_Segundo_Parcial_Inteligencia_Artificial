using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerNoiseEmitter : MonoBehaviour
{
    [Header("When am I 'moving'?")]
    [Tooltip("Speed below this counts as standing still (no noise).")]
    public float minMoveSpeed = 0.3f;

    [Header("Loudness scaling (match these to your movement speeds)")]
    public float walkSpeed = 5f;            // produces walkNoiseRadius
    public float sprintSpeed = 8f;          // produces runNoiseRadius
    public float walkNoiseRadius = 5f;
    public float runNoiseRadius = 12f;

    [Header("Footstep cadence")]
    public float walkStepInterval = 0.5f;
    public float runStepInterval = 0.3f;

    [Header("Debug")]
    public bool drawGizmo = true;

    private CharacterController controller;
    private float stepTimer;
    private float lastRadius;

    void Awake() => controller = GetComponent<CharacterController>();

    void Update()
    {
        // Horizontal speed only — ignore gravity on Y.
        Vector3 v = controller.velocity; v.y = 0f;
        float speed = v.magnitude;

        if (speed < minMoveSpeed)
        {
            stepTimer = 0f;     // reset so the first step after moving fires promptly
            lastRadius = 0f;
            return;
        }

        // 0..1 across the walk->sprint band (InverseLerp clamps for you).
        float t = Mathf.InverseLerp(walkSpeed, sprintSpeed, speed);
        float radius = Mathf.Lerp(walkNoiseRadius, runNoiseRadius, t);
        float interval = Mathf.Lerp(walkStepInterval, runStepInterval, t);

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            stepTimer = interval;
            lastRadius = radius;
            NoiseManager.EmitNoise(transform.position, radius); // <-- one footstep = one pulse
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmo || lastRadius <= 0f) return;
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, lastRadius);
    }
}