using System.Linq;
using SurvivalArena.Combat;
using SurvivalArena.Player;
using SurvivalArena.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class CombatEffectsSetup
    {
        [MenuItem("Tools/Survival Arena/Setup Combat VFX")]
        public static void Setup()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                scene.path != "Assets/_Project/Scenes/Arena.unity")
            {
                Debug.LogWarning("Open Arena.unity in Edit Mode first.");
                return;
            }
            var roots = scene.GetRootGameObjects();
            if (roots.Any(g => g.name == "Combat VFX"))
            {
                Debug.LogWarning("Combat VFX already exists.");
                return;
            }
            var player = roots.FirstOrDefault(g => g.name == "Player");
            var cameraRoot = roots.FirstOrDefault(g => g.name == "Main Camera");
            var systems = roots.FirstOrDefault(g => g.name == "Systems");
            var spawner = systems != null ? systems.GetComponentInChildren<EnemySpawner>(true) : null;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/TorchEmbers.mat");
            if (player == null || cameraRoot == null || spawner == null || material == null ||
                !player.TryGetComponent<Health>(out var health) ||
                !cameraRoot.TryGetComponent<Camera>(out var camera) ||
                !cameraRoot.TryGetComponent<ThirdPersonCamera>(out var follow))
            {
                Debug.LogError("Missing player, camera, spawner or ember material.");
                return;
            }

            var root = new GameObject("Combat VFX");
            SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, "Setup Combat VFX");
            var effects = root.AddComponent<CombatEffects>();
            var settings = new SerializedObject(effects);
            settings.FindProperty("player").objectReferenceValue = health;
            settings.FindProperty("viewCamera").objectReferenceValue = camera;
            settings.FindProperty("followCamera").objectReferenceValue = follow;
            settings.FindProperty("particleMaterial").objectReferenceValue = material;
            settings.ApplyModifiedPropertiesWithoutUndo();
            Undo.RecordObject(spawner, "Connect Combat VFX");
            var spawnSettings = new SerializedObject(spawner);
            spawnSettings.FindProperty("combatEffects").objectReferenceValue = effects;
            spawnSettings.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            Debug.Log("Combat VFX installed. Test hit, miss, death and pause in Play Mode.");
        }
    }
}
