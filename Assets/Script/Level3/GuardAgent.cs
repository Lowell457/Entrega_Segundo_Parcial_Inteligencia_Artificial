using UnityEngine;

public class GuardAgent : BaseAgent
{
    [Header("Guard Settings")]
    public Transform[] patrolPoints;
    public float arriveSlowRadius = 2.5f;
    public float investigateStopDistance = 1.0f;

    private int currentPatrolIndex = 0;
    private Vector3 lastKnownPlayerPos;

    private void Start()
    {
        currentAgentState = AIState.Patrol;
        SetNextPatrolPoint();
    }

    protected override void Think() // DECISION-MAKING
    {
        if (CanSeePlayer())
        {
            currentAgentState = AIState.Chase;
            lastKnownPlayerPos = player.position;        // remember where we saw them
        }
        else if (currentAgentState == AIState.Chase)
        {
            currentAgentState = AIState.Investigate;     // lost them -> go check that spot
        }

        // Patrol: when the current A* path is finished, move to the next point.
        if (currentAgentState == AIState.Patrol &&
            (currentPath == null || pathIndex >= currentPath.Length))
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % Mathf.Max(patrolPoints.Length, 1);
            SetNextPatrolPoint();
        }

        // Investigate: once we're on the spot, give up and resume patrol.
        if (currentAgentState == AIState.Investigate &&
            Vector3.Distance(transform.position, lastKnownPlayerPos) <= investigateStopDistance)
        {
            currentAgentState = AIState.Patrol;
            SetNextPatrolPoint();
        }
    }

    protected override Vector3 CalculateSteeringForce() // STEERING
    {
        switch (currentAgentState)
        {
            case AIState.Chase: return steering.Pursue(player.position);                 // #2 Pursue
            case AIState.Patrol: return FollowPath();                                      // #1 Path Following
            case AIState.Investigate: return steering.Arrive(lastKnownPlayerPos, arriveSlowRadius); // #3 Arrive
            default: return Vector3.zero;
        }
    }

    private void SetNextPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;
        currentPath = pathfinding.GetPath(patrolPoints[currentPatrolIndex].position); // PATHFINDING: A*
        pathIndex = 0;
    }
}