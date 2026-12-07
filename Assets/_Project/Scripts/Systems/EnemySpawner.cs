using System.Collections.Generic;
using SurvivalArena.Combat;
using SurvivalArena.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalArena.Systems
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameObject gruntPrefab;
        [SerializeField] private Transform player;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0f)] private float minimumPlayerDistance = 8f;
        [SerializeField, Min(0f)] private float minimumEnemySpacing = 2f;
        [SerializeField, Min(0.1f)] private float sampleRadius = 1.5f;
        [SerializeField, Min(1)] private int maximumAttempts = 16;

        private GameObject staging;
        private NavMeshPath path;
        private int agentTypeId;
        private Health playerHealth;
        [SerializeField] private CombatEffects combatEffects;

        private void Awake()
        {
            NavMeshAgent prefabAgent = gruntPrefab != null ? gruntPrefab.GetComponent<NavMeshAgent>() : null;
            if (prefabAgent == null || gruntPrefab.GetComponent<Health>() == null ||
                gruntPrefab.GetComponent<EnemyController>() == null ||
                gruntPrefab.GetComponent<EnemyCombat>() == null || player == null ||
                player.GetComponent<Health>() == null || spawnPoints == null ||
                spawnPoints.Length == 0)
            {
                Debug.LogError("EnemySpawner is missing its Grunt, player, or spawn point references.", this);
                enabled = false;
                return;
            }

            staging = new GameObject("Enemy Spawn Staging");
            staging.transform.SetParent(transform, false);
            staging.SetActive(false);
            path = new NavMeshPath();
            playerHealth = player.GetComponent<Health>();
            agentTypeId = prefabAgent.agentTypeID;
        }

        public bool TrySpawn(float health, float damage, float speed,
            ICollection<Health> living, out Health spawned)
        {
            spawned = null;
            if (!isActiveAndEnabled || staging == null)
            {
                return false;
            }

            NavMeshQueryFilter filter = new NavMeshQueryFilter
            {
                agentTypeID = agentTypeId,
                areaMask = NavMesh.AllAreas
            };
            if (!NavMesh.SamplePosition(player.position, out NavMeshHit playerNav, 3f, filter))
            {
                return false;
            }

            int start = Random.Range(0, spawnPoints.Length);
            int attempts = Mathf.Min(maximumAttempts, spawnPoints.Length * 2);
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Transform point = spawnPoints[(start + attempt) % spawnPoints.Length];
                if (point == null)
                {
                    continue;
                }

                Vector3 desired = point.position;
                if (attempt >= spawnPoints.Length)
                {
                    desired += new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                }

                if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, sampleRadius, filter) ||
                    HorizontalDistanceSquared(hit.position, player.position) <
                    minimumPlayerDistance * minimumPlayerDistance ||
                    !NavMesh.CalculatePath(hit.position, playerNav.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                {
                    continue;
                }

                bool crowded = false;
                foreach (Health enemy in living)
                {
                    if (enemy != null && enemy.IsAlive &&
                        HorizontalDistanceSquared(enemy.transform.position, hit.position) <
                        minimumEnemySpacing * minimumEnemySpacing)
                    {
                        crowded = true;
                        break;
                    }
                }

                if (crowded || Physics.CheckSphere(hit.position + Vector3.up,
                        minimumEnemySpacing, 1 << gruntPrefab.layer,
                        QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                GameObject instance = Instantiate(gruntPrefab, staging.transform);
                instance.transform.SetPositionAndRotation(hit.position, Quaternion.identity);
                Health instanceHealth = instance.GetComponent<Health>();
                EnemyController controller = instance.GetComponent<EnemyController>();
                EnemyCombat combat = instance.GetComponent<EnemyCombat>();
                NavMeshAgent agent = instance.GetComponent<NavMeshAgent>();
                instanceHealth.ConfigureForSpawn(health);
                controller.ConfigureSpeed(speed);
                combat.ConfigureDamage(damage);
                controller.Initialize(player);
                combat.Initialize(playerHealth);
                instance.transform.SetParent(null, true);

                if (!agent.isOnNavMesh && !agent.Warp(hit.position))
                {
                    Debug.LogWarning("Spawned Grunt failed to bind to the NavMesh at " + hit.position,
                        instance);
                    instance.SetActive(false);
                    Destroy(instance);
                    continue;
                }

                if (combatEffects != null) combatEffects.Observe(instanceHealth);
                spawned = instanceHealth;
                return true;
            }

            return false;
        }

        private static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x;
            float z = a.z - b.z;
            return x * x + z * z;
        }
    }
}
