using SurvivalArena.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalArena.Enemies
{
    [RequireComponent(typeof(Health), typeof(EnemyController), typeof(EnemyCombat))]
    public sealed class EnemyDeathHandler : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float removalDelay = 1f;

        private Health health;
        private NavMeshAgent agent;
        private EnemyController controller;
        private EnemyCombat combat;
        private Collider[] colliders;

        private void Awake()
        {
            health = GetComponent<Health>();
            agent = GetComponent<NavMeshAgent>();
            controller = GetComponent<EnemyController>();
            combat = GetComponent<EnemyCombat>();
            colliders = GetComponentsInChildren<Collider>();
        }

        private void OnEnable()
        {
            health.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            health.OnDeath -= HandleDeath;
        }

        private void HandleDeath(Health deadHealth)
        {
            combat.enabled = false;
            controller.enabled = false;
            agent.enabled = false;
            foreach (Collider collider in colliders)
            {
                collider.enabled = false;
            }

            Destroy(gameObject, removalDelay);
        }
    }
}
