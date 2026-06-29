using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement; // Required for SceneManager

public enum AIState { Idle, Patrol, Chase, Panic, Investigate, Search, Stalk, Fleeing }

[RequireComponent(typeof(SteeringModule), typeof(PathfindingModule))]
public abstract class BaseAgent : MonoBehaviour
{
    protected NavMeshAgent agent;
    protected SteeringModule steering;
    protected PathfindingModule pathfinding;

    [Header("Sensors & AI")]
    public Transform player;
    public AIState currentAgentState;
    public float viewRadius = 10f;
    public float viewAngle = 90f;

    [Header("Capture Logistics")]
    public float captureDistance = 1.1f;
    public float verticalCaptureDistance = 2.25f;
    public AudioSource captureAlarmSource;
    public AudioClip captureAlarmClip;
    [Range(0f, 1f)] public float captureAlarmVolume = 1f;
    protected bool hasCapturedPlayer = false;

    protected Vector3[] currentPath;
    protected int pathIndex = 0;
    protected float waypointDistance = 1.5f;

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        steering = GetComponent<SteeringModule>();
        pathfinding = GetComponent<PathfindingModule>();
    }

    protected void Update()
    {
        // 1. CAPTURE CHECK
        if (TryCapturePlayerByDistance()) return;

        // 2. DECISION MAKING
        Think();

        // 3. APPLY STEERING FORCE (This was missing!)
        Vector3 steeringForce = CalculateSteeringForce();

        if (steeringForce != Vector3.zero)
        {
            // Apply the steering force as acceleration to the agent's velocity
            agent.velocity += steeringForce * Time.deltaTime;
        }
        else
        {
            // Optional: If no force is applied, slowly brake to a stop to avoid sliding
            agent.velocity = Vector3.Lerp(agent.velocity, Vector3.zero, Time.deltaTime * 5f);
        }

        // 4. ROTATION
        if (agent.velocity.sqrMagnitude > 0.1f)
        {
            transform.rotation = Quaternion.LookRotation(new Vector3(agent.velocity.x, 0, agent.velocity.z));
        }
    }

    protected abstract void Think();
    protected abstract Vector3 CalculateSteeringForce();

    // --- STEERING / VISION HELPERS ---

    protected Vector3 FollowPath()
    {
        if (currentPath == null || currentPath.Length == 0 || pathIndex >= currentPath.Length)
            return Vector3.zero;

        Vector3 currentWaypoint = currentPath[pathIndex];
        if (Vector3.Distance(transform.position, currentWaypoint) < waypointDistance)
        {
            pathIndex++;
            if (pathIndex >= currentPath.Length) return Vector3.zero;
        }
        return steering.Seek(currentPath[pathIndex]);
    }

    protected bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 eyeOffset = Vector3.up * 1.5f;
        Vector3 myEyes = transform.position + eyeOffset;
        Vector3 playerEyes = player.position + eyeOffset;
        Vector3 dirToPlayer = (playerEyes - myEyes).normalized;
        float distToPlayer = Vector3.Distance(myEyes, playerEyes);

        if (distToPlayer < viewRadius)
        {
            float angle = Vector3.Angle(transform.forward, new Vector3(dirToPlayer.x, 0, dirToPlayer.z));
            if (angle < viewAngle / 2f)
            {
                if (!Physics.Raycast(myEyes, dirToPlayer, distToPlayer, LayerMask.GetMask("Obstacle")))
                    return true;
            }
        }
        return false;
    }

    // --- INTEGRATED CAPTURE LOGIC ---

    private bool TryCapturePlayerByDistance()
    {
        if (hasCapturedPlayer || player == null) return true; // Keep true to freeze Update

        if (Mathf.Abs(player.position.y - transform.position.y) > verticalCaptureDistance) return false;

        Vector3 enemyPosition = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 playerPosition = new Vector3(player.position.x, 0f, player.position.z);

        if (Vector3.Distance(enemyPosition, playerPosition) > captureDistance) return false;

        CapturePlayer();
        return true;
    }

    private void OnCollisionEnter(Collision collision) => TryCapturePlayerFromObject(collision.gameObject);
    private void OnTriggerEnter(Collider other) => TryCapturePlayerFromObject(other.gameObject);

    private void TryCapturePlayerFromObject(GameObject touchedObject)
    {
        if (hasCapturedPlayer || touchedObject == null) return;
        Transform touchedTransform = touchedObject.transform;
        if (!touchedObject.CompareTag("Player") && (touchedTransform.root == null || !touchedTransform.root.CompareTag("Player"))) return;
        CapturePlayer();
    }

    private void CapturePlayer()
    {
        if (hasCapturedPlayer) return;

        hasCapturedPlayer = true;
        agent.velocity = Vector3.zero; // Stop physics movement

        if (captureAlarmSource != null && captureAlarmClip != null)
        {
            captureAlarmSource.PlayOneShot(captureAlarmClip, captureAlarmVolume);
        }

        FadeController fade = Object.FindAnyObjectByType<FadeController>();
        if (fade != null)
        {
            fade.FadeAndReload();
            return;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 eyeOffset = Vector3.up * 1.5f; // Must match the offset in your CanSeePlayer() method
        Vector3 myEyes = transform.position + eyeOffset;

        // 1. Draw the total view radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(myEyes, viewRadius);

        // 2. Draw the V-shape for the field of view angle
        Vector3 leftBoundary = Quaternion.Euler(0, -viewAngle / 2f, 0) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0, viewAngle / 2f, 0) * transform.forward;

        Gizmos.color = Color.blue;
        Gizmos.DrawRay(myEyes, leftBoundary * viewRadius);
        Gizmos.DrawRay(myEyes, rightBoundary * viewRadius);

        // 3. Draw a red/green laser to the player to verify the raycast is working
        if (player != null)
        {
            Vector3 playerEyes = player.position + eyeOffset;
            Gizmos.color = CanSeePlayer() ? Color.green : Color.red;
            Gizmos.DrawLine(myEyes, playerEyes);
        }
    }
#endif
}