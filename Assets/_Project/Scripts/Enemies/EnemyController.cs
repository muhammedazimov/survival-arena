using SurvivalArena.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalArena.Enemies
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class EnemyController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0f)] private float moveSpeed = 3.5f;
        [SerializeField, Min(0f)] private float stoppingDistance = 1.5f;
        [SerializeField, Min(0f)] private float acceleration = 12f;
        [SerializeField, Min(0f)] private float angularSpeed = 360f;
        [SerializeField, Min(0.05f)] private float pathUpdateInterval = 0.2f;
        [SerializeField, Min(0.5f)] private float targetSampleRadius = 3f;

        private NavMeshAgent agent;
        private Health targetHealth;
        private Vector3 lastDestination;
        private float nextPathUpdate;
        private float bindingCheckAt;
        private bool hasDestination;
        private bool bindingChecked;
        private bool attacking;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            targetHealth = target != null ? target.GetComponent<Health>() : null;
            agent.speed = moveSpeed;
            agent.stoppingDistance = stoppingDistance;
            agent.acceleration = acceleration;
            agent.angularSpeed = angularSpeed;
        }

        private void OnEnable()
        {
            attacking = false;
            hasDestination = false;
            bindingChecked = false;
            bindingCheckAt = Time.time + 0.25f;
            // Spread path requests from multiple enemies across the update interval.
            nextPathUpdate = Time.time + Random.Range(0f, pathUpdateInterval);
        }

        private void Update()
        {
            if (agent == null)
            {
                return;
            }

            if (!agent.isOnNavMesh)
            {
                if (!bindingChecked && Time.time >= bindingCheckAt)
                {
                    bindingChecked = true;
                    NavMeshQueryFilter bindingFilter = new NavMeshQueryFilter
                    {
                        agentTypeID = agent.agentTypeID,
                        areaMask = agent.areaMask
                    };
                    bool nearbyMesh = NavMesh.SamplePosition(transform.position,
                        out NavMeshHit bindingHit, 1f, bindingFilter);
                    Debug.LogError($"Enemy agent is not bound to a NavMesh in Play Mode. " +
                        $"Agent type: {agent.agentTypeID}, position: {transform.position}, " +
                        $"nearby matching NavMesh: {nearbyMesh}" +
                        (nearbyMesh ? $", nearest point: {bindingHit.position}." : "."), this);
                }

                return;
            }

            bindingChecked = true;

            if (attacking)
            {
                return;
            }

            if (target == null || targetHealth != null && !targetHealth.IsAlive)
            {
                if (hasDestination)
                {
                    agent.ResetPath();
                    hasDestination = false;
                }

                return;
            }

            if (Time.time < nextPathUpdate || agent.pathPending)
            {
                return;
            }

            nextPathUpdate = Time.time + pathUpdateInterval;

            if (hasDestination && agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                agent.ResetPath();
                hasDestination = false;
                nextPathUpdate = Time.time + 1f;
                return;
            }

            NavMeshQueryFilter filter = new NavMeshQueryFilter
            {
                agentTypeID = agent.agentTypeID,
                areaMask = agent.areaMask
            };

            if (!NavMesh.SamplePosition(target.position, out NavMeshHit hit, targetSampleRadius, filter))
            {
                if (hasDestination)
                {
                    agent.ResetPath();
                    hasDestination = false;
                }

                return;
            }

            if (hasDestination && agent.hasPath &&
                (hit.position - lastDestination).sqrMagnitude < 0.25f)
            {
                return;
            }

            if (agent.SetDestination(hit.position))
            {
                lastDestination = hit.position;
                hasDestination = true;
            }
            else
            {
                agent.ResetPath();
                hasDestination = false;
                nextPathUpdate = Time.time + 1f;
            }
        }

        public void Initialize(Transform playerTarget)
        {
            target = playerTarget;
            targetHealth = target != null ? target.GetComponent<Health>() : null;
            hasDestination = false;
            nextPathUpdate = Time.time;

            if (agent != null && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
        }

        public void ConfigureSpeed(float speed)
        {
            moveSpeed = Mathf.Max(0f, speed);
            if (agent != null)
            {
                agent.speed = moveSpeed;
            }
        }

        public void SetAttacking(bool value)
        {
            if (attacking == value)
            {
                if (value && agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.updateRotation = false;
                }

                return;
            }

            attacking = value;
            hasDestination = false;
            nextPathUpdate = Time.time;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = value;
                agent.ResetPath();
                agent.updateRotation = !value;
            }
        }
    }
}
