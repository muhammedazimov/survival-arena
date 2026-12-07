using SurvivalArena.Core;
using SurvivalArena.Systems;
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
        private Text healthText;
        private Text statsText;
        private Text gameOverText;
        private GameObject pausePanel;
        private GameObject ownedEventSystem;
        private RawImage healthFill;
        private float nextRefreshAt;

        private void Start()
        {
            playerHealth = GetComponent<Health>();
            if (game == null || waves == null || score == null)
            {
                Debug.LogError("Prototype HUD is missing its game, wave, or score reference.", this);
                enabled = false;
                return;
            }

            BuildHud();
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshAt)
            {
                return;
            }

            nextRefreshAt = Time.unscaledTime + 0.1f;
            Refresh();
        }

        private void BuildHud()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                Debug.LogError("The built-in UI font is unavailable.", this);
                enabled = false;
                return;
            }

            hudRoot = new GameObject("Prototype HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = hudRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = hudRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RawImage panel = Image(hudRoot.transform, "Status Panel",
                new Color(0.025f, 0.04f, 0.065f, 0.86f));
            Place(panel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(470f, 325f));

            Text title = Label(panel.transform, "Title", font, 27, FontStyle.Bold,
                TextAnchor.MiddleLeft);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(435f, 38f));
            title.text = "SURVIVAL ARENA";

            Text healthLabel = Label(panel.transform, "Health Label", font, 22,
                FontStyle.Normal, TextAnchor.MiddleLeft);
            Place(healthLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(18f, -59f), new Vector2(430f, 30f));
            healthLabel.text = "PLAYER HEALTH";

            RawImage border = Image(panel.transform, "Health Bar Border",
                new Color(0.78f, 0.82f, 0.88f, 1f));
            Place(border.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(18f, -94f), new Vector2(434f, 42f));
            RawImage bar = Image(border.transform, "Health Bar Background",
                new Color(0.12f, 0.15f, 0.18f, 1f));
            Stretch(bar.rectTransform, 3f);
            healthFill = Image(bar.transform, "Health Fill",
                new Color(0.22f, 0.85f, 0.4f, 1f));
            Stretch(healthFill.rectTransform, 0f);

            healthText = Label(border.transform, "Health Value", font, 24,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(healthText.rectTransform, 0f);
            Outline healthOutline = healthText.gameObject.AddComponent<Outline>();
            healthOutline.effectColor = Color.black;
            healthOutline.effectDistance = new Vector2(1.5f, -1.5f);

            statsText = Label(panel.transform, "Run Statistics", font, 23,
                FontStyle.Normal, TextAnchor.UpperLeft);
            statsText.lineSpacing = 1.12f;
            Place(statsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(18f, -155f), new Vector2(438f, 162f));

            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
            {
                ownedEventSystem = new GameObject("Arena EventSystem", typeof(EventSystem),
                    typeof(InputSystemUIInputModule));
            }

            RawImage paused = Image(hudRoot.transform, "Pause Panel", new Color(0.025f, 0.04f, 0.065f, 0.97f));
            Place(paused.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 390f));
            pausePanel = paused.gameObject;
            Text pauseTitle = Label(paused.transform, "Pause Title", font, 40, FontStyle.Bold, TextAnchor.MiddleCenter);
            Place(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(400f, 60f));
            pauseTitle.text = "PAUSED";
            AddButton(paused.transform, font, "RESUME", -100f, game.Resume);
            AddButton(paused.transform, font, "RESTART", -180f, game.RestartGame);
            AddButton(paused.transform, font, "MAIN MENU", -260f, game.ReturnToMainMenu);
            pausePanel.SetActive(false);

            RawImage finalPanel = Image(hudRoot.transform, "Game Over Panel",
                new Color(0.025f, 0.04f, 0.065f, 0.9f));
            Place(finalPanel.rectTransform, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(520f, 400f));
            gameOverText = Label(finalPanel.transform, "Final Score", font, 36,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Place(gameOverText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(490f, 190f));
            gameOverText.fontSize = 30;
            AddButton(finalPanel.transform, font, "PLAY AGAIN", -220f, game.RestartGame);
            AddButton(finalPanel.transform, font, "MAIN MENU", -300f, game.ReturnToMainMenu);
            finalPanel.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (healthText == null || statsText == null)
            {
                return;
            }

            float fraction = playerHealth.MaximumHealth > 0f
                ? Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaximumHealth) : 0f;
            healthFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
            healthFill.color = fraction <= 0.3f
                ? new Color(0.9f, 0.22f, 0.2f, 1f)
                : new Color(0.22f, 0.85f, 0.4f, 1f);
            SetText(healthText,
                $"{playerHealth.CurrentHealth:0} / {playerHealth.MaximumHealth:0}");

            string details = $"State: {game.CurrentState}     Wave: {waves.CurrentWave}\n" +
                $"Alive: {waves.LivingEnemies}     To spawn: {waves.RemainingToSpawn}\n" +
                $"Score: {score.CurrentScore}\nBest: {score.HighScore}";
            if (game.CurrentState == GameState.Intermission ||
                game.CurrentState == GameState.Paused && waves.IntermissionRemaining > 0f)
            {
                details += $"\nNext wave: {waves.IntermissionRemaining:0.0}s";
            }

            SetText(statsText, details);
            pausePanel.SetActive(game.CurrentState == GameState.Paused);
            bool gameOver = game.CurrentState == GameState.GameOver;
            GameObject finalPanel = gameOverText.transform.parent.gameObject;
            if (finalPanel.activeSelf != gameOver)
            {
                finalPanel.SetActive(gameOver);
            }

            if (gameOver)
            {
                SetText(gameOverText, $"GAME OVER\nWAVE {waves.CurrentWave}\nFINAL SCORE: {score.CurrentScore}\nBEST: {score.HighScore}");
            }
        }

        private static void AddButton(Transform parent, Font font, string caption, float y,
            UnityEngine.Events.UnityAction action)
        {
            GameObject child = new GameObject(caption, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(Button));
            child.transform.SetParent(parent, false);
            var background = child.GetComponent<UnityEngine.UI.Image>();
            background.color = new Color(0.72f, 0.53f, 0.24f, 1f);
            Place(background.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(340f, 60f));
            Button button = child.GetComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(action);
            Text label = Label(child.transform, "Label", font, 26, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform, 0f);
            label.text = caption;
            label.color = Color.black;
        }

        private static void SetText(Text label, string value)
        {
            if (label.text != value)
            {
                label.text = value;
            }
        }

        private static RawImage Image(Transform parent, string name, Color color)
        {
            GameObject child = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            child.transform.SetParent(parent, false);
            RawImage image = child.GetComponent<RawImage>();
            image.texture = Texture2D.whiteTexture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(Transform parent, string name, Font font, int size,
            FontStyle style, TextAnchor alignment)
        {
            GameObject child = new GameObject(name, typeof(RectTransform), typeof(Text));
            child.transform.SetParent(parent, false);
            Text label = child.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private void OnDestroy()
        {
            if (ownedEventSystem != null) Destroy(ownedEventSystem);
            if (hudRoot != null)
            {
                Destroy(hudRoot);
            }
        }

        private void OnEnable()
        {
            if (hudRoot != null)
            {
                hudRoot.SetActive(true);
            }
        }

        private void OnDisable()
        {
            if (hudRoot != null)
            {
                hudRoot.SetActive(false);
            }
        }
    }
}
