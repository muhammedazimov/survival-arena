using System;
using SurvivalArena.Combat;
using SurvivalArena.Player;
using SurvivalArena.Systems;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerInputHandler playerInput;
        [SerializeField] private WaveManager waves;
        [SerializeField] private ScoreManager score;
        [SerializeField, Min(0f)] private float waveRecovery = 20f;

        private GameState currentState = GameState.Ready;
        private GameState stateBeforePause;

        public GameState CurrentState => currentState;
        public event Action<GameState, GameState> OnStateChanged;

        private void Awake()
        {
            Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            playerInput.PauseRequested += TogglePause;
            playerHealth.OnDeath += HandlePlayerDeath;
            waves.OnWaveCompleted += HandleWaveCompleted;
            waves.OnIntermissionFinished += HandleIntermissionFinished;
        }

        private void Start()
        {
            if (currentState != GameState.Ready)
            {
                return;
            }

            score.BeginRun();
            ChangeState(GameState.Playing);
            waves.StartWave(1);
        }

        private void OnDisable()
        {
            playerInput.PauseRequested -= TogglePause;
            playerHealth.OnDeath -= HandlePlayerDeath;
            waves.OnWaveCompleted -= HandleWaveCompleted;
            waves.OnIntermissionFinished -= HandleIntermissionFinished;
            if (currentState == GameState.Paused)
            {
                Time.timeScale = 1f;
            }
        }

        private void HandleWaveCompleted(int completedWave)
        {
            if (currentState != GameState.Playing)
            {
                return;
            }

            playerHealth.Heal(waveRecovery);
            ChangeState(GameState.Intermission);
            waves.BeginIntermission();
        }

        private void HandleIntermissionFinished()
        {
            if (currentState != GameState.Intermission)
            {
                return;
            }

            ChangeState(GameState.Playing);
            waves.StartWave(waves.CurrentWave + 1);
        }

        private void HandlePlayerDeath(Health deadPlayer)
        {
            EndGame();
        }

        private void TogglePause()
        {
            if (currentState == GameState.Paused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (currentState != GameState.Playing && currentState != GameState.Intermission)
            {
                return;
            }

            stateBeforePause = currentState;
            playerInput.SetGameplayBlocked(true);
            playerController.enabled = false;
            playerCombat.enabled = false;
            waves.SetPaused(true);
            Time.timeScale = 0f;
            ChangeState(GameState.Paused);
        }

        public void Resume()
        {
            if (currentState != GameState.Paused)
            {
                return;
            }

            Time.timeScale = 1f;
            waves.SetPaused(false);
            playerInput.SetGameplayBlocked(false);
            if (playerHealth.IsAlive)
            {
                playerController.enabled = true;
                playerCombat.enabled = true;
            }

            ChangeState(stateBeforePause);
        }

        public void EndGame()
        {
            if (currentState == GameState.GameOver)
            {
                return;
            }

            if (currentState == GameState.Paused)
            {
                Time.timeScale = 1f;
            }

            waves.StopRun();
            playerController.enabled = false;
            playerCombat.enabled = false;
            playerInput.enabled = false;
            score.FinishRun();
            ChangeState(GameState.GameOver);
        }

        public void RestartGame()
        {
            if (currentState != GameState.GameOver && currentState != GameState.Paused)
            {
                return;
            }

            waves.StopRun();
            score.FinishRun();
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        public void ReturnToMainMenu()
        {
            if (currentState != GameState.GameOver && currentState != GameState.Paused)
            {
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Debug.LogError("MainMenu is missing. Run Setup Main Menu in the Editor.", this);
                return;
            }

            waves.StopRun();
            score.FinishRun();
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        private void ChangeState(GameState next)
        {
            if (next == currentState)
            {
                return;
            }

            GameState previous = currentState;
            currentState = next;
            OnStateChanged?.Invoke(previous, next);
        }
    }
}
