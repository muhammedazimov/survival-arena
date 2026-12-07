using System;
using System.Collections.Generic;
using SurvivalArena.Combat;
using SurvivalArena.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalArena.Systems
{
    public sealed class WaveManager : MonoBehaviour
    {
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private Health playerHealth;
        [SerializeField, Min(1)] private int firstWaveCount = 3;
        [SerializeField, Min(0)] private int additionalEnemiesPerWave = 2;
        [SerializeField, Min(1)] private int maximumLivingEnemies = 30;
        [SerializeField, Min(0.01f)] private float spawnInterval = 0.35f;
        [SerializeField, Min(0f)] private float intermissionDuration = 5f;
        [SerializeField, Min(1f)] private float firstWaveHealth = 50f;
        [SerializeField, Min(0f)] private float healthIncreasePerWave = 5f;
        [SerializeField, Min(0f)] private float firstWaveDamage = 10f;
        [SerializeField, Min(0f)] private float damageIncreasePerWave = 1f;
        [SerializeField, Min(0f)] private float firstWaveSpeed = 3.5f;
        [SerializeField, Min(0f)] private float speedIncreasePerWave = 0.1f;
        [SerializeField, Min(0f)] private float maximumSpeed = 6f;

        private readonly HashSet<Health> living = new HashSet<Health>();
        private bool running;
        private bool paused;
        private bool spawning;
        private bool intermission;
        private bool completionPublished;
        private float nextSpawnAt;
        private float intermissionEndsAt;

        public int CurrentWave { get; private set; }
        public int TotalEnemies { get; private set; }
        public int SpawnedCount { get; private set; }
        public int RemainingToSpawn => Math.Max(0, TotalEnemies - SpawnedCount);
        public int LivingEnemies => living.Count;
        public int RemainingEnemies => LivingEnemies + RemainingToSpawn;
        public float IntermissionRemaining => intermission ? Mathf.Max(0f, intermissionEndsAt - Time.time) : 0f;

        public event Action<int> OnWaveStarted;
        public event Action<int> OnWaveCompleted;
        public event Action<Health> OnEnemyDefeated;
        public event Action<int, int, int> OnEnemyCountsChanged;
        public event Action<float> OnIntermissionStarted;
        public event Action OnIntermissionFinished;

        private void Update()
        {
            if (!running || paused || !playerHealth.IsAlive)
            {
                return;
            }

            if (intermission)
            {
                if (Time.time >= intermissionEndsAt)
                {
                    intermission = false;
                    OnIntermissionFinished?.Invoke();
                }

                return;
            }

            if (!spawning || RemainingToSpawn == 0 || living.Count >= maximumLivingEnemies ||
                Time.time < nextSpawnAt)
            {
                return;
            }

            nextSpawnAt = Time.time + spawnInterval;
            float tier = CurrentWave - 1;
            float health = firstWaveHealth + healthIncreasePerWave * tier;
            float damage = firstWaveDamage + damageIncreasePerWave * tier;
            float speed = Mathf.Min(maximumSpeed, firstWaveSpeed + speedIncreasePerWave * tier);
            if (!spawner.TrySpawn(health, damage, speed, living, out Health enemy))
            {
                return;
            }

            if (!living.Add(enemy))
            {
                Destroy(enemy.gameObject);
                return;
            }

            enemy.OnDeath += HandleEnemyDeath;
            SpawnedCount++;
            PublishCounts();
            CheckWaveCompletion();
        }

        public void StartWave(int wave)
        {
            if (running && (spawning || intermission) || wave < 1 || living.Count > 0 ||
                CurrentWave > 0 && wave != CurrentWave + 1)
            {
                throw new InvalidOperationException("Wave transition is invalid.");
            }

            CurrentWave = wave;
            TotalEnemies = firstWaveCount + additionalEnemiesPerWave * (wave - 1);
            SpawnedCount = 0;
            completionPublished = false;
            running = true;
            paused = false;
            spawning = true;
            nextSpawnAt = Time.time;
            OnWaveStarted?.Invoke(wave);
            PublishCounts();
        }

        public void BeginIntermission()
        {
            if (!running || spawning || intermission || !completionPublished)
            {
                throw new InvalidOperationException("Intermission transition is invalid.");
            }

            intermission = true;
            intermissionEndsAt = Time.time + intermissionDuration;
            OnIntermissionStarted?.Invoke(intermissionDuration);
        }

        public void SetPaused(bool value)
        {
            paused = value;
            foreach (Health enemy in living)
            {
                if (enemy != null && enemy.IsAlive)
                {
                    EnemyCombat combat = enemy.GetComponent<EnemyCombat>();
                    if (combat != null)
                    {
                        combat.enabled = !value;
                    }
                }
            }
        }

        public void StopRun()
        {
            running = false;
            paused = false;
            spawning = false;
            intermission = false;
            foreach (Health enemy in living)
            {
                if (enemy == null)
                {
                    continue;
                }

                enemy.OnDeath -= HandleEnemyDeath;
                EnemyCombat combat = enemy.GetComponent<EnemyCombat>();
                EnemyController controller = enemy.GetComponent<EnemyController>();
                NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
                if (combat != null) combat.enabled = false;
                if (controller != null) controller.enabled = false;
                if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            }

        }

        private void OnDisable()
        {
            foreach (Health enemy in living)
            {
                if (enemy != null) enemy.OnDeath -= HandleEnemyDeath;
            }

            living.Clear();
        }

        private void HandleEnemyDeath(Health enemy)
        {
            if (!living.Remove(enemy))
            {
                return;
            }

            enemy.OnDeath -= HandleEnemyDeath;
            if (!running)
            {
                return;
            }

            OnEnemyDefeated?.Invoke(enemy);
            PublishCounts();
            CheckWaveCompletion();
        }

        private void CheckWaveCompletion()
        {
            if (!running || completionPublished || RemainingToSpawn != 0 || living.Count != 0)
            {
                return;
            }

            spawning = false;
            completionPublished = true;
            OnWaveCompleted?.Invoke(CurrentWave);
        }

        private void PublishCounts()
        {
            OnEnemyCountsChanged?.Invoke(SpawnedCount, RemainingToSpawn, living.Count);
        }
    }
}
