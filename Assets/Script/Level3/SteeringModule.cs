using UnityEngine;
using UnityEngine.AI;

public class SteeringModule : MonoBehaviour
{
    public float maxSpeed = 5f;
    public float maxForce = 10f;
    private NavMeshAgent agent;

    void Awake() => agent = GetComponent<NavMeshAgent>();

    // 1. SEEK: drive straight at a point (used to follow A* path corners)
    public Vector3 Seek(Vector3 targetPos)
    {
        Vector3 desiredVelocity = (targetPos - transform.position).normalized * maxSpeed;
        return Vector3.ClampMagnitude(desiredVelocity - agent.velocity, maxForce);
    }

    // 2. FLEE: drive straight away from a threat
    public Vector3 Flee(Vector3 threatPos)
    {
        Vector3 desiredVelocity = (transform.position - threatPos).normalized * maxSpeed;
        return Vector3.ClampMagnitude(desiredVelocity - agent.velocity, maxForce);
    }

    // 3. WANDER: random ambient drifting (idle / search)
    private float wanderAngle = 0f;
    public Vector3 Wander()
    {
        float circleDistance = 2f;
        float circleRadius = 1.5f;
        wanderAngle += Random.Range(-0.5f, 0.5f);

        // FIX: when nearly stopped, fall back to facing dir so it doesn't stall in place
        Vector3 heading = agent.velocity.sqrMagnitude > 0.01f
            ? agent.velocity.normalized
            : transform.forward;

        Vector3 circleCenter = heading * circleDistance;
        Vector3 displacement = new Vector3(Mathf.Cos(wanderAngle), 0, Mathf.Sin(wanderAngle)) * circleRadius;
        Vector3 desiredVelocity = (circleCenter + displacement).normalized * maxSpeed;
        return Vector3.ClampMagnitude(desiredVelocity - agent.velocity, maxForce);
    }

    // 4. ARRIVE: like Seek but eases to a stop inside slowRadius (lurk / settle on a spot)
    public Vector3 Arrive(Vector3 targetPos, float slowRadius = 3f)
    {
        Vector3 toTarget = targetPos - transform.position;
        float dist = toTarget.magnitude;
        if (dist < 0.001f) return Vector3.ClampMagnitude(-agent.velocity, maxForce);

        float rampedSpeed = maxSpeed * (dist / slowRadius);
        float clippedSpeed = Mathf.Min(rampedSpeed, maxSpeed);
        Vector3 desiredVelocity = (toTarget / dist) * clippedSpeed;
        return Vector3.ClampMagnitude(desiredVelocity - agent.velocity, maxForce);
    }

    // 5. PURSUE: Seek the target's *predicted* future position (leads a moving player)
    private Vector3 lastTargetPos;
    private bool hasLastTargetPos;
    public Vector3 Pursue(Vector3 targetPos, float predictionScale = 0.4f)
    {
        Vector3 targetVel = Vector3.zero;
        if (hasLastTargetPos && Time.deltaTime > 0f)
            targetVel = (targetPos - lastTargetPos) / Time.deltaTime;
        targetVel = Vector3.ClampMagnitude(targetVel, maxSpeed * 2f); // kill first-frame spikes
        lastTargetPos = targetPos;
        hasLastTargetPos = true;

        float dist = Vector3.Distance(transform.position, targetPos);
        float prediction = predictionScale * (dist / Mathf.Max(maxSpeed, 0.01f));
        Vector3 futurePos = targetPos + targetVel * prediction;
        return Seek(futurePos);
    }
}