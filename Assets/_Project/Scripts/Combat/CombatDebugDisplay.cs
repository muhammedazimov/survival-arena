using SurvivalArena.Core;
using SurvivalArena.Systems;
using SurvivalArena.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace SurvivalArena.Combat
{
    [RequireComponent(typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class CombatDebugDisplay : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private WaveManager waves;
        [SerializeField] private ScoreManager score;

        private Health playerHealth;
        private GameObject hudRoot;
        private GameObject hud;
        private GameObject pausePanel;
        private GameObject finalPanel;
        private GameObject ownedEventSystem;
        private Text healthText, waveText, enemyText, scoreText, bestText, bannerText;
        private Text captureHint;
        private Text finalWave, finalScore, finalBest, recordText;
        private Image healthFill;
        private CanvasGroup banner;
        private float nextRefreshAt;
        private float waveBannerUntil;
        private int previousWave = -1;
        private int startingBest;

        private void Start()
        {
            playerHealth = GetComponent<Health>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (game == null || waves == null || score == null || font == null)
            {
                Debug.LogError("HUD is missing a required reference or font.", this);
                enabled = false;
                return;
            }
            startingBest = ScoreManager.SavedHighScore;
            BuildHud(font);
            Refresh();
        }

        private void Update()
        {
            if (hudRoot == null) return;
            if (Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.1f;
                Refresh();
            }
            if (banner != null && game.CurrentState == GameState.Playing)
                banner.alpha = Mathf.Clamp01((waveBannerUntil - Time.time) / 0.4f);
        }

        private void BuildHud(Font font)
        {
            hudRoot = ArenaTheme.CanvasRoot("Survival Arena HUD", 100);
            var layer = ArenaTheme.Rect(hudRoot.transform, "Gameplay", ArenaTheme.Center,
                ArenaTheme.Center, Vector2.zero, Vector2.zero);
            ArenaTheme.Stretch(layer);
            hud = layer.gameObject;

            var health = ArenaTheme.Panel(layer, "Health", new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(280f, 92f));
            ArenaTheme.Label(health, font, "HEALTH", 16, ArenaTheme.Gold,
                new Vector2(-5f, 24f), new Vector2(246f, 25f), TextAnchor.MiddleLeft, FontStyle.Bold);
            var bar = ArenaTheme.Rect(health, "Health Track", ArenaTheme.Center, ArenaTheme.Center,
                new Vector2(0f, -13f), new Vector2(246f, 30f));
            ArenaTheme.Fill(bar, new Color32(67, 30, 33, 255));
            var fill = ArenaTheme.Rect(bar, "Health Fill", ArenaTheme.Center, ArenaTheme.Center,
                Vector2.zero, Vector2.zero);
            ArenaTheme.Stretch(fill);
            healthFill = ArenaTheme.Fill(fill, ArenaTheme.Health);
            healthText = ArenaTheme.Label(bar, font, "", 18, Color.white, Vector2.zero,
                new Vector2(240f, 29f), style: FontStyle.Bold);
            var outline = healthText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);

            var wave = ArenaTheme.Panel(layer, "Wave", new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(240f, 92f));
            waveText = ArenaTheme.Label(wave, font, "", 29, ArenaTheme.Gold,
                new Vector2(0f, 16f), new Vector2(230f, 43f), style: FontStyle.Bold);
            enemyText = ArenaTheme.Label(wave, font, "", 15, ArenaTheme.Text,
                new Vector2(0f, -21f), new Vector2(230f, 35f));

            var points = ArenaTheme.Panel(layer, "Score", Vector2.one, Vector2.one,
                new Vector2(-20f, -20f), new Vector2(230f, 112f));
            ArenaTheme.Label(points, font, "SCORE", 15, ArenaTheme.Gold,
                new Vector2(0f, 35f), new Vector2(210f, 22f));
            scoreText = ArenaTheme.Label(points, font, "", 32, ArenaTheme.Text,
                new Vector2(0f, 4f), new Vector2(212f, 43f), style: FontStyle.Bold);
            bestText = ArenaTheme.Label(points, font, "", 15, ArenaTheme.Muted,
                new Vector2(0f, -34f), new Vector2(212f, 24f));

            var notice = ArenaTheme.Panel(layer, "Wave Announcement", new Vector2(0.5f, 0.72f),
                ArenaTheme.Center, Vector2.zero, new Vector2(420f, 66f));
            bannerText = ArenaTheme.Label(notice, font, "", 25, ArenaTheme.Gold, Vector2.zero,
                new Vector2(410f, 60f), style: FontStyle.Bold);
            banner = notice.parent.gameObject.AddComponent<CanvasGroup>();
            banner.interactable = false;
            banner.blocksRaycasts = false;

            var hint = ArenaTheme.Rect(layer, "Controls", new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(920f, 30f));
            ArenaTheme.Fill(hint, new Color(0.04f, 0.05f, 0.07f, 0.75f));
            captureHint = ArenaTheme.Label(hint, font, "WASD Move / Mouse Aim / Shift Sprint / Space Jump / LMB Attack / Esc Pause",
                15, ArenaTheme.Text, Vector2.zero, new Vector2(910f, 28f));

            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
                ownedEventSystem = new GameObject("Arena EventSystem", typeof(EventSystem),
                    typeof(InputSystemUIInputModule));

            var paused = Modal(font, "Pause", "PAUSED", new Vector2(460f, 380f));
            pausePanel = paused.parent.parent.gameObject;
            ArenaTheme.Label(paused, font, "Take a moment, warrior.", 19, ArenaTheme.Muted,
                new Vector2(0f, 86f), new Vector2(420f, 30f));
            ArenaTheme.Button(paused, font, "RESUME", 20f, game.Resume, true);
            ArenaTheme.Button(paused, font, "RESTART", -48f, game.RestartGame);
            ArenaTheme.Button(paused, font, "MAIN MENU", -116f, game.ReturnToMainMenu);
            pausePanel.SetActive(false);

            var over = Modal(font, "Game Over", "GAME OVER", new Vector2(520f, 470f));
            finalPanel = over.parent.parent.gameObject;
            finalWave = ArenaTheme.Label(over, font, "", 20, ArenaTheme.Muted,
                new Vector2(0f, 120f), new Vector2(480f, 30f));
            finalScore = ArenaTheme.Label(over, font, "", 46, ArenaTheme.Gold,
                new Vector2(0f, 61f), new Vector2(480f, 76f), style: FontStyle.Bold);
            finalBest = ArenaTheme.Label(over, font, "", 18, ArenaTheme.Text,
                new Vector2(0f, 11f), new Vector2(480f, 30f));
            recordText = ArenaTheme.Label(over, font, "", 18, ArenaTheme.Gold,
                new Vector2(0f, -25f), new Vector2(480f, 30f), style: FontStyle.Bold);
            ArenaTheme.Button(over, font, "PLAY AGAIN", -101f, game.RestartGame, true);
            ArenaTheme.Button(over, font, "MAIN MENU", -169f, game.ReturnToMainMenu);
            finalPanel.SetActive(false);
        }

        private RectTransform Modal(Font font, string name, string title, Vector2 size)
        {
            var shade = ArenaTheme.Rect(hudRoot.transform, name + " Overlay", ArenaTheme.Center,
                ArenaTheme.Center, Vector2.zero, Vector2.zero);
            ArenaTheme.Stretch(shade);
            ArenaTheme.Fill(shade, new Color(0.02f, 0.025f, 0.04f, 0.76f), true);
            var panel = ArenaTheme.Panel(shade, name, ArenaTheme.Center, ArenaTheme.Center, Vector2.zero, size);
            ArenaTheme.Label(panel, font, title, 39, ArenaTheme.Gold,
                new Vector2(0f, size.y * 0.5f - 54f), new Vector2(size.x - 30f, 65f),
                style: FontStyle.Bold);
            return panel;
        }

        private void Refresh()
        {
            if (healthText == null) return;
            float fraction = Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaximumHealth);
            healthFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
            healthFill.color = fraction <= 0.3f ? new Color32(235, 64, 50, 255) : ArenaTheme.Health;
            ArenaTheme.Set(healthText, $"{playerHealth.CurrentHealth:0} / {playerHealth.MaximumHealth:0}");
            ArenaTheme.Set(waveText, $"WAVE {waves.CurrentWave:00}");
            ArenaTheme.Set(enemyText, $"{waves.RemainingEnemies} ENEMIES LEFT");
            ArenaTheme.Set(scoreText, score.CurrentScore.ToString("N0"));
            ArenaTheme.Set(bestText, $"BEST  {score.HighScore:N0}");

            var state = game.CurrentState;
#if UNITY_WEBGL && !UNITY_EDITOR
            ArenaTheme.Set(captureHint, SurvivalArena.Player.PlayerInputHandler.PointerCaptured ?
                "WASD Move / Mouse Aim / Shift Sprint / Space Jump / LMB Attack / Esc Pause" :
                "CLICK INSIDE THE GAME TO CAPTURE THE MOUSE");
#endif
            if (waves.CurrentWave != previousWave && waves.CurrentWave > 0)
            {
                previousWave = waves.CurrentWave;
                waveBannerUntil = Time.time + 1.8f;
            }
            if (state == GameState.Intermission)
            {
                banner.alpha = 1f;
                ArenaTheme.Set(bannerText, $"WAVE CLEARED  /  NEXT IN {Mathf.CeilToInt(waves.IntermissionRemaining)}s");
            }
            else
            {
                ArenaTheme.Set(bannerText, $"WAVE {waves.CurrentWave:00}  /  FIGHT!");
                banner.alpha = Mathf.Clamp01((waveBannerUntil - Time.time) / 0.4f);
            }

            bool paused = state == GameState.Paused;
            bool over = state == GameState.GameOver;
            hud.SetActive(!paused && !over);
            pausePanel.SetActive(paused);
            finalPanel.SetActive(over);
            if (over)
            {
                // CurrentWave is the wave reached, not necessarily completed.
                ArenaTheme.Set(finalWave, $"WAVE REACHED  {waves.CurrentWave:00}");
                ArenaTheme.Set(finalScore, score.CurrentScore.ToString("N0"));
                ArenaTheme.Set(finalBest, $"FINAL SCORE  /  BEST {score.HighScore:N0}");
                ArenaTheme.Set(recordText, score.CurrentScore > startingBest ? "NEW PERSONAL BEST" : "");
            }
        }

        private void OnDestroy()
        {
            if (ownedEventSystem != null) Destroy(ownedEventSystem);
            if (hudRoot != null) Destroy(hudRoot);
        }

        private void OnEnable()
        {
            if (hudRoot != null) hudRoot.SetActive(true);
        }

        private void OnDisable()
        {
            if (hudRoot != null) hudRoot.SetActive(false);
        }
    }
}
