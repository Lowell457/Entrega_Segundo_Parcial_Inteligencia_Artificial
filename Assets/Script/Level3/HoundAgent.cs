using UnityEngine;
using UnityEngine.UIElements;

public class HoundAgent : BaseAgent, INoiseListener
{
    [Header("Hound Settings")]
    public float hearingRange = 1f;
    public float searchDuration = 10f;
    public float chaseLostSearchDuration = 5f;

    private Vector3 lastHeardLocation;
    private float searchTimer = 0f;

    public Vector3 GetListenerPosition() => transform.position;

    public float GetHearingRange() => Mathf.Max(0f, hearingRange);

    private void OnEnable() => NoiseManager.Register(this);
    private void OnDisable() => NoiseManager.Unregister(this);

    private void Start() => currentAgentState = AIState.Idle;

    // Call this from your noise/sound system.
    public void HearNoise(Vector3 noisePosition)
    {
        // A sleeping or searching hound reacts; a chasing one ignores distractions.
        if (currentAgentState == AIState.Idle || currentAgentState == AIState.Search)
        {
            currentAgentState = AIState.Investigate;
            lastHeardLocation = noisePosition;
            currentPath = pathfinding.GetPath(lastHeardLocation); // PATHFINDING: A* to noise
            pathIndex = 0;
        }
    }

    protected override void Think() // DECISION-MAKING
    {
        // Top priority: direct sight of the player overrides everything.
        if (CanSeePlayer())
        {
            currentAgentState = AIState.Chase;
        }
        else if (currentAgentState == AIState.Chase)
        {
            currentAgentState = AIState.Search;          // lost them -> sniff around
            searchTimer = chaseLostSearchDuration;
        }

        switch (currentAgentState)
        {
            case AIState.Investigate:
                if (currentPath == null || pathIndex >= currentPath.Length)
                {
                    currentAgentState = AIState.Search;  // reached the noise, start searching
                    searchTimer = searchDuration;
                }
                break;

            case AIState.Search:
                searchTimer -= Time.deltaTime;
                if (searchTimer <= 0f) currentAgentState = AIState.Idle; // give up, sleep
                break;
        }
    }

    protected override Vector3 CalculateSteeringForce() // STEERING
    {
        switch (currentAgentState)
        {
            case AIState.Chase: return steering.Pursue(player.position); // #3 Pursue
            case AIState.Investigate: return FollowPath();                     // #1 Path Following
            case AIState.Search: return steering.Wander() * 1.5f;         // #2 Wander
            default: return -agent.velocity * 5f;             // Idle: hard brake (asleep)
        }
    }
}