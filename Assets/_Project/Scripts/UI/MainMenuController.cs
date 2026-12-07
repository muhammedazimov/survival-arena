using System;
using SurvivalArena.Systems;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SurvivalArena.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly Color Background = new Color(0.025f, 0.04f, 0.065f);
        private static readonly Color Panel = new Color(0.065f, 0.09f, 0.12f);
        private static readonly Color Gold = new Color(0.85f, 0.66f, 0.34f);
        private Font font;
        private GameObject home;
        private GameObject instructions;
        private bool loading;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                Debug.LogError("Main menu font is unavailable.", this);
                return;
            }

            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("Main Menu EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var root = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Image backdrop = Block(root.transform, "Background", Background);
            Stretch(backdrop.rectTransform);
            home = Block(backdrop.transform, "Home", Panel).gameObject;
            Place((RectTransform)home.transform, Vector2.zero, new Vector2(540f, 640f));
            Label(home.transform, "SURVIVAL ARENA", 48, Gold, new Vector2(0f, 250f), new Vector2(520f, 75f));
            Label(home.transform, "FIGHT  /  SURVIVE  /  REPEAT", 20, Color.white,
                new Vector2(0f, 190f), new Vector2(500f, 40f));
            Label(home.transform, $"HIGH SCORE  {ScoreManager.SavedHighScore:N0}", 27, Gold,
                new Vector2(0f, 115f), new Vector2(480f, 48f));
            AddButton(home.transform, "PLAY", 30f, Play, true);
            AddButton(home.transform, "HOW TO PLAY", -56f, () => ShowInstructions(true), false);
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                AddButton(home.transform, "QUIT", -142f, Quit, false);
            Label(home.transform, "v0.1.0", 17, Color.gray, new Vector2(0f, -278f), new Vector2(480f, 32f));

            instructions = Block(backdrop.transform, "How To Play", Panel).gameObject;
            Place((RectTransform)instructions.transform, Vector2.zero, new Vector2(660f, 640f));
            Label(instructions.transform, "HOW TO PLAY", 42, Gold,
                new Vector2(0f, 252f), new Vector2(620f, 60f));
            Label(instructions.transform,
                "WASD  -  Move\nMouse  -  Orbit camera\nLeft Shift  -  Sprint\nSpace  -  Jump\nLeft Click  -  Melee attack in your facing direction\nEscape  -  Pause / Resume",
                25, Color.white, new Vector2(0f, 73f), new Vector2(620f, 250f));
            Label(instructions.transform,
                "Defeat every enemy to advance.\nEach wave gets harder. Recover 20 HP between waves.\nEarn 100 points per kill and a wave bonus.",
                22, Gold, new Vector2(0f, -133f), new Vector2(620f, 120f));
            AddButton(instructions.transform, "BACK", -246f, () => ShowInstructions(false), true);
            instructions.SetActive(false);
        }

        private void ShowInstructions(bool show)
        {
            home.SetActive(!show);
            instructions.SetActive(show);
        }

        private void Play()
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded("Arena"))
            {
                Debug.LogError("Arena is missing from the build scene list.", this);
                return;
            }
            loading = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Arena");
        }

        private static void Quit()
        {
            Application.Quit();
        }

        private static Image Block(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(Transform parent, string caption, int size, Color color,
            Vector2 position, Vector2 dimensions)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = caption;
            text.raycastTarget = false;
            Place(text.rectTransform, position, dimensions);
            return text;
        }

        private void AddButton(Transform parent, string caption, float y, UnityAction action, bool primary)
        {
            var image = Block(parent, caption, primary ? Gold : new Color(0.18f, 0.23f, 0.29f));
            Place(image.rectTransform, new Vector2(0f, y), new Vector2(400f, 64f));
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Label(image.transform, caption, 28, primary ? Background : Color.white,
                Vector2.zero, new Vector2(390f, 60f));
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
