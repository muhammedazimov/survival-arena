using SurvivalArena.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace SurvivalArena.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        private GameObject home;
        private GameObject instructions;
        private bool loading;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                Debug.LogError("Main menu font is unavailable.", this);
                return;
            }
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("Main Menu EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var root = ArenaTheme.CanvasRoot("Main Menu Canvas", 100);
            root.transform.SetParent(transform, false);
            var backdrop = ArenaTheme.Rect(root.transform, "Background", ArenaTheme.Center,
                ArenaTheme.Center, Vector2.zero, Vector2.zero);
            ArenaTheme.Stretch(backdrop);
            ArenaTheme.Fill(backdrop, ArenaTheme.Background);
            var top = ArenaTheme.Rect(backdrop, "Top Rule", new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(620f, 2f));
            ArenaTheme.Fill(top, ArenaTheme.Gold);

            var panel = ArenaTheme.Panel(backdrop, "Home", ArenaTheme.Center, ArenaTheme.Center,
                Vector2.zero, new Vector2(540f, 600f));
            home = panel.parent.gameObject;
            ArenaTheme.Label(panel, font, "THE LAST STAND", 16, ArenaTheme.Muted,
                new Vector2(0f, 245f), new Vector2(500f, 30f));
            ArenaTheme.Label(panel, font, "SURVIVAL", 62, ArenaTheme.Gold,
                new Vector2(0f, 190f), new Vector2(500f, 80f), style: FontStyle.Bold);
            ArenaTheme.Label(panel, font, "A R E N A", 38, ArenaTheme.Gold,
                new Vector2(0f, 132f), new Vector2(500f, 58f), style: FontStyle.Bold);
            ArenaTheme.Label(panel, font, "FIGHT. SURVIVE. REPEAT.", 18, ArenaTheme.Muted,
                new Vector2(0f, 87f), new Vector2(500f, 32f));
            ArenaTheme.Button(panel, font, "PLAY GAME", 20f, Play, true, 400f);
            ArenaTheme.Button(panel, font, "HOW TO PLAY", -50f, () => ShowInstructions(true), false, 400f);
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                ArenaTheme.Button(panel, font, "QUIT GAME", -120f, () => Application.Quit(), false, 400f);
            ArenaTheme.Label(panel, font, "PERSONAL BEST", 15, ArenaTheme.Muted,
                new Vector2(0f, -194f), new Vector2(480f, 25f));
            ArenaTheme.Label(panel, font, ScoreManager.SavedHighScore.ToString("N0"), 34, ArenaTheme.Gold,
                new Vector2(0f, -231f), new Vector2(480f, 44f), style: FontStyle.Bold);
            ArenaTheme.Label(backdrop, font, "SURVIVAL ARENA  /  v0.1.0", 14, ArenaTheme.Muted,
                new Vector2(0f, -334f), new Vector2(600f, 24f));

            var guide = ArenaTheme.Panel(backdrop, "How To Play", ArenaTheme.Center, ArenaTheme.Center,
                Vector2.zero, new Vector2(680f, 620f));
            instructions = guide.parent.gameObject;
            ArenaTheme.Label(guide, font, "HOW TO PLAY", 38, ArenaTheme.Gold,
                new Vector2(0f, 249f), new Vector2(620f, 60f), style: FontStyle.Bold);
            ArenaTheme.Label(guide, font,
                "WASD   /   Move, backpedal and strafe\nMouse   /   Aim and orbit camera\nLeft Shift   /   Sprint\nSpace   /   Jump\nLeft Click   /   Attack toward camera heading\nEscape   /   Pause or resume",
                23, ArenaTheme.Text, new Vector2(0f, 75f), new Vector2(620f, 240f));
            ArenaTheme.Label(guide, font,
                "Defeat every enemy to advance.\nEach wave gets harder. Recover 20 HP between waves.\nEarn 100 points per kill and a wave bonus.",
                20, ArenaTheme.Muted, new Vector2(0f, -116f), new Vector2(620f, 110f));
            ArenaTheme.Button(guide, font, "BACK", -239f, () => ShowInstructions(false), true);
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
    }
}
