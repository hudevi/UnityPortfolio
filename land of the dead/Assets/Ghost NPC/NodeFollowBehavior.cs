using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

[RequireComponent(typeof(NavMeshAgent))]
public class NodeFollowBehavior : MonoBehaviour
{
    private NavMeshAgent agent;
    private int currentIndex;
    private int pathDirection = 1;

    [Header("Path Settings")]
    [SerializeField]
    private PathType pathType = PathType.Loop;

    [Header("Navigation Nodes")]
    [SerializeField]
    private List<GameObject> pathNodes = new List<GameObject>();

    [Header("Movement Settings")]
    [SerializeField, Min(0f)]
    private float arrivalThreshold = 0.5f;

    private Animator animator;

    private enum PathType
    {
        Loop,
        PingPong
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        if (agent == null)
        {
            Debug.LogError("NavMeshAgent component not found on " + gameObject.name);
            enabled = false;
            return;
        }

        if (pathNodes == null)
        {
            pathNodes = new List<GameObject>();
        }

        pathNodes.RemoveAll(node => node == null);

        if (pathNodes.Count == 0)
        {
            Debug.LogWarning($"NodeFollowBehavior on {gameObject.name} has no valid nodes to follow.");
            enabled = false;
            return;
        }

        currentIndex = Mathf.Clamp(currentIndex, 0, pathNodes.Count - 1);
        pathDirection = 1;
        SetDestinationToCurrentNode();
    }

    // Update is called once per frame
    void Update()
    {
        if (!enabled || agent == null || pathNodes.Count == 0)
        {
            return;
        }

        if (!agent.hasPath)
        {
            SetDestinationToCurrentNode();
            return;
        }

        if (agent.pathPending)
        {
            return;
        }

        float effectiveThreshold = Mathf.Max(arrivalThreshold, agent.stoppingDistance);

        if (agent.remainingDistance != Mathf.Infinity && agent.remainingDistance <= effectiveThreshold)
        {
            AdvanceToNextNode();
        }

        // Set the "speed" float parameter based on the agent's velocity
        if (animator != null)
        {
            float speed = agent.velocity.magnitude;
            animator.SetFloat("speed", speed);
        }
    }

    private void AdvanceToNextNode()
    {
        if (pathType == PathType.Loop)
        {
            currentIndex = (currentIndex + 1) % pathNodes.Count;
        }
        else
        {
            if (pathNodes.Count <= 1)
            {
                return;
            }

            if (pathDirection > 0 && currentIndex >= pathNodes.Count - 1)
            {
                pathDirection = -1;
            }
            else if (pathDirection < 0 && currentIndex <= 0)
            {
                pathDirection = 1;
            }

            currentIndex += pathDirection;
        }

        SetDestinationToCurrentNode();
    }

    private void SetDestinationToCurrentNode()
    {
        if (pathNodes.Count == 0)
        {
            return;
        }

        GameObject targetNode = pathNodes[currentIndex];
        if (targetNode == null)
        {
            pathNodes.RemoveAll(node => node == null);

            if (pathNodes.Count == 0)
            {
                Debug.LogWarning($"NodeFollowBehavior on {gameObject.name} has run out of valid nodes.");
                enabled = false;
                return;
            }

            currentIndex = Mathf.Clamp(currentIndex, 0, pathNodes.Count - 1);
            targetNode = pathNodes[currentIndex];
        }

        agent.SetDestination(targetNode.transform.position);
    }
}