using System.IO;
using SurvivalArena.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class MainMenuSetup
    {
        private const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string ArenaPath = "Assets/_Project/Scenes/Arena.unity";

        [MenuItem("Tools/Survival Arena/Setup Main Menu")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before setting up the main menu.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaPath) == null)
            {
                Debug.LogError("Arena scene is missing.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene;
            if (File.Exists(MenuPath))
            {
                scene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            if (Object.FindFirstObjectByType<MainMenuController>() == null)
                new GameObject("Main Menu", typeof(MainMenuController));

            if (Object.FindFirstObjectByType<Camera>() == null)
            {
                var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener))
                    .GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.025f, 0.04f, 0.065f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, MenuPath))
            {
                Debug.LogError("Could not save MainMenu scene.");
                return;
            }

            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(ArenaPath, true)
            };
            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (entry.path != MenuPath && entry.path != ArenaPath)
                    scenes.Add(new EditorBuildSettingsScene(entry.path, false));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("MainMenu and Arena are configured. Open MainMenu and enter Play Mode.");
        }
    }
}
