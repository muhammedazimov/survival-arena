using System;
using System.Collections.Generic;
using SurvivalArena.Combat;
using UnityEngine;

namespace SurvivalArena.Systems
{
    public sealed class ScoreManager : MonoBehaviour
    {
        private const string HighScoreKey = "SurvivalArena.HighScore";

        [SerializeField] private WaveManager waves;
        [SerializeField, Min(0)] private int enemyPoints = 100;
        [SerializeField, Min(0)] private int waveBonusMultiplier = 250;

        private readonly HashSet<Health> scoredEnemies = new HashSet<Health>();
        private readonly HashSet<int> scoredWaves = new HashSet<int>();
        private int storedHighScore;
        private bool runActive;
        private bool finalized;

        public static int SavedHighScore => Math.Max(0, PlayerPrefs.GetInt(HighScoreKey, 0));
        public int CurrentScore { get; private set; }
        public int HighScore => Math.Max(storedHighScore, CurrentScore);
        public event Action<int, int> OnScoreChanged;

        private void Awake()
        {
            storedHighScore = SavedHighScore;
        }

        private void OnEnable()
        {
            waves.OnEnemyDefeated += HandleEnemyDefeated;
            waves.OnWaveCompleted += HandleWaveCompleted;
        }

        private void OnDisable()
        {
            waves.OnEnemyDefeated -= HandleEnemyDefeated;
            waves.OnWaveCompleted -= HandleWaveCompleted;
        }

        public void BeginRun()
        {
            CurrentScore = 0;
            scoredEnemies.Clear();
            scoredWaves.Clear();
            finalized = false;
            runActive = true;
            OnScoreChanged?.Invoke(CurrentScore, HighScore);
        }

        public void FinishRun()
        {
            if (finalized)
            {
                return;
            }

            finalized = true;
            runActive = false;
            if (CurrentScore > storedHighScore)
            {
                storedHighScore = CurrentScore;
                PlayerPrefs.SetInt(HighScoreKey, storedHighScore);
                PlayerPrefs.Save();
            }

            OnScoreChanged?.Invoke(CurrentScore, HighScore);
        }

        private void HandleEnemyDefeated(Health enemy)
        {
            if (runActive && scoredEnemies.Add(enemy))
            {
                AddPoints(enemyPoints);
            }
        }

        private void HandleWaveCompleted(int wave)
        {
            if (runActive && scoredWaves.Add(wave))
            {
                AddPoints((long)waveBonusMultiplier * wave);
            }
        }

        private void AddPoints(long amount)
        {
            CurrentScore = (int)Math.Min(int.MaxValue, (long)CurrentScore + amount);
            OnScoreChanged?.Invoke(CurrentScore, HighScore);
        }
    }
}
