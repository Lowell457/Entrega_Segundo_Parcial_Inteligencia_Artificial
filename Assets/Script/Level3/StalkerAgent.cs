using UnityEngine;

public class StalkerAgent : BaseAgent
{
    [Header("Stalker — Flee")]
    public float panicCooldown = 1.5f;
    public float fleeSpeedMultiplier = 2f;

    [Header("Stalker — Lurk (Arrive)")]
    public float lurkActivateRange = 8f;   // start lurking when this close with a clear line
    public float lurkDistance = 4f;        // how far back it hovers
    public float lurkSlowRadius = 3f;

    [Header("Detection (is the player looking at me?)")]
    public float visionHalfAngle = 35f;    // ~70° total FOV
    public float visionRange = 15f;
    public float eyeHeight = 1.5f;
    public LayerMask obstacleMask;         // assign in Inspector (your wall layer)

    private float panicTimer = 0f;
    private float pathUpdateTimer = 0f;
    private float cosHalfAngle;

    private void Start()
    {
        currentAgentState = AIState.Stalk;
        cosHalfAngle = Mathf.Cos(visionHalfAngle * Mathf.Deg2Rad);
    }

    protected override void Think() // DECISION-MAKING
    {
        if (player == null) return;

        if (IsPlayerLookingAtMe()) panicTimer = panicCooldown; // refresh while looked at
        else panicTimer -= Time.deltaTime;

        if (panicTimer > 0f)
        {
            currentAgentState = AIState.Fleeing;
            return;
        }

        currentAgentState = AIState.Stalk;

        pathUpdateTimer -= Time.deltaTime;
        if (pathUpdateTimer <= 0f)
        {
            currentPath = pathfinding.GetPath(player.position); // PATHFINDING: A* to player
            pathIndex = 0;
            pathUpdateTimer = 0.2f;
        }
    }

    protected override Vector3 CalculateSteeringForce() // STEERING
    {
        if (player == null) return Vector3.zero;

        // #3 Flee
        if (currentAgentState == AIState.Fleeing)
            return steering.Flee(player.position) * fleeSpeedMultiplier;

        if (currentAgentState == AIState.Stalk)
        {
            float dist = Vector3.Distance(transform.position, player.position);
            Vector3 dir = (player.position - transform.position).normalized;
            bool clearLine = !Physics.Raycast(transform.position + Vector3.up * eyeHeight,
                                              dir, dist, obstacleMask);

            // #2 Arrive: lurk at a standoff distance when it has a clear line and is close
            if (clearLine && dist < lurkActivateRange)
            {
                Vector3 dirFromPlayer = (transform.position - player.position).normalized;
                Vector3 standoff = player.position + dirFromPlayer * lurkDistance;
                return steering.Arrive(standoff, lurkSlowRadius);
            }

            // #1 Path Following: navigate the A* path toward the player (around walls / when far)
            return FollowPath();
        }

        return Vector3.zero;
    }

    private bool IsPlayerLookingAtMe()
    {
        Vector3 toStalker = transform.position - player.position;
        toStalker.y = 0f;
        float dist = toStalker.magnitude;
        if (dist > visionRange || dist < 0.001f) return false;

        Vector3 dirToStalker = toStalker / dist;
        Vector3 look = player.forward; look.y = 0f; look.Normalize();

        if (Vector3.Dot(look, dirToStalker) < cosHalfAngle) return false;

        Vector3 eyes = player.position + Vector3.up * eyeHeight;
        Vector3 target = transform.position + Vector3.up * (eyeHeight * 0.5f);
        Vector3 rayDir = target - eyes;
        float rayLen = rayDir.magnitude;

        if (Physics.Raycast(eyes, rayDir.normalized, rayLen - 0.1f, obstacleMask))
            return false;

        return true;
    }
}