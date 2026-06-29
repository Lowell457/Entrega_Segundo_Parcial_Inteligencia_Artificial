using UnityEngine;
using UnityEngine.AI;

public class MoveTest : MonoBehaviour
{
    public Transform target; // Drag your player here in the inspector
    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Update()
    {
        if (target != null)
        {
            agent.SetDestination(target.position);
        }
    }
}