using UnityEngine;
using UnityEngine.AI;

public class PathfindingModule : MonoBehaviour
{
    public Vector3[] GetPath(Vector3 targetPosition)
    {
        NavMeshPath path = new NavMeshPath();

        Vector3 startPos = transform.position;
        Vector3 endPos = targetPosition;

        // Automatically snap the start and end points to the nearest NavMesh surface (searches up to 5 units)
        if (NavMesh.SamplePosition(startPos, out NavMeshHit startHit, 5f, NavMesh.AllAreas)) startPos = startHit.position;
        if (NavMesh.SamplePosition(endPos, out NavMeshHit endHit, 5f, NavMesh.AllAreas)) endPos = endHit.position;

        // Calculate the path using the snapped coordinates
        if (NavMesh.CalculatePath(startPos, endPos, NavMesh.AllAreas, path))
        {
            if (path.status == NavMeshPathStatus.PathComplete)
            {
                return path.corners;
            }
        }

        Debug.LogWarning("Pathfinding Failed: Target might be completely unreachable.");
        return null;
    }
}