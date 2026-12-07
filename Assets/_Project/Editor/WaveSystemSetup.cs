using System;
using System.IO;
using SurvivalArena.Combat;
using SurvivalArena.Core;
using SurvivalArena.Enemies;
using SurvivalArena.Player;
using SurvivalArena.Systems;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class WaveSystemSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Arena.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Grunt.prefab";
        private const string NavMeshPath = "Assets/_Project/Scenes/ArenaNavMesh.asset";

        private static readonly Vector3[] Positions =
        {
            new Vector3(-15f, 0f, -15f),
            new Vector3(0f, 0f, -15f),
            new Vector3(15f, 0f, -15f),
            new Vector3(-15f, 0f, 0f),
            new Vector3(15f, 0f, 0f),
            new Vector3(-15f, 0f, 15f),
            new Vector3(0f, 0f, 15f),
            new Vector3(15f, 0f, 15f)
        };

        [MenuItem("Tools/Survival Arena/Setup Wave and Score Systems")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before setting up waves and scoring.");
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            try
            {
                if (scene.isDirty && !EditorUtility.DisplayDialog("Setup Wave and Score Systems",
                        "Arena has unsaved changes. Setup will save them with the wave system. Continue?",
                        "Setup and Save", "Cancel"))
                {
                    return;
                }

                PlayerInputHandler input = FindUnique<PlayerInputHandler>(scene);
                Health playerHealth = input.GetComponent<Health>();
                PlayerController movement = input.GetComponent<PlayerController>();
                PlayerCombat combat = input.GetComponent<PlayerCombat>();
                CombatDebugDisplay display = input.GetComponent<CombatDebugDisplay>();
                ThirdPersonCamera camera = FindUnique<ThirdPersonCamera>(scene);
                NavMeshSurface surface = FindUnique<NavMeshSurface>(scene);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(
                    "Assets/_Project/Input/Gameplay.inputactions");
                NavMeshData bakedData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
                NavMeshAgent prefabAgent = prefab != null ? prefab.GetComponent<NavMeshAgent>() : null;
                if (playerHealth == null || movement == null || combat == null || display == null ||
                    prefabAgent == null || prefab.GetComponent<Health>() == null ||
                    prefab.GetComponent<EnemyController>() == null ||
                    prefab.GetComponent<EnemyCombat>() == null ||
                    surface.navMeshData != bakedData || bakedData == null ||
                    prefabAgent.agentTypeID != surface.agentTypeID ||
                    prefab.layer != LayerMask.NameToLayer("Enemy") ||
                    actions == null || Reference(input, "actions") != actions ||
                    Reference(camera, "target") != input.transform ||
                    Reference(camera, "input") != input ||
                    Reference(movement, "cameraTransform") != camera.transform)
                {
                    throw new InvalidOperationException("Arena player, camera, Grunt, or baked navigation references are invalid.");
                }

                ValidateArenaBuildSettings();

                GameObject systems = FindRoot(scene, "Systems");
                if (systems == null)
                {
                    systems = new GameObject("Systems");
                    SceneManager.MoveGameObjectToScene(systems, scene);
                }
                else if (!systems.activeSelf)
                {
                    throw new InvalidOperationException("Existing Systems root is inactive.");
                }

                GameManager game = GetOrAdd<GameManager>(systems);
                WaveManager waves = GetOrAdd<WaveManager>(systems);
                EnemySpawner spawner = GetOrAdd<EnemySpawner>(systems);
                ScoreManager score = GetOrAdd<ScoreManager>(systems);
                SetReference(game, "playerHealth", playerHealth);
                SetReference(game, "playerController", movement);
                SetReference(game, "playerCombat", combat);
                SetReference(game, "playerInput", input);
                SetReference(game, "waves", waves);
                SetReference(game, "score", score);
                SetReference(waves, "spawner", spawner);
                SetReference(waves, "playerHealth", playerHealth);
                SetReference(spawner, "gruntPrefab", prefab);
                SetReference(spawner, "player", input.transform);
                SetReference(score, "waves", waves);
                SetReference(display, "game", game);
                SetReference(display, "waves", waves);
                SetReference(display, "score", score);

                Transform spawnRoot = FindUniqueChild(systems.transform, "Spawn Points");
                if (spawnRoot == null)
                {
                    GameObject container = new GameObject("Spawn Points");
                    SceneManager.MoveGameObjectToScene(container, scene);
                    container.transform.SetParent(systems.transform, false);
                    spawnRoot = container.transform;
                }

                Transform[] points = new Transform[Positions.Length];
                for (int i = 0; i < points.Length; i++)
                {
                    string name = "Spawn Point " + (i + 1);
                    points[i] = FindUniqueChild(spawnRoot, name);
                    if (points[i] == null)
                    {
                        GameObject point = new GameObject(name);
                        SceneManager.MoveGameObjectToScene(point, scene);
                        point.transform.SetParent(spawnRoot, false);
                        point.transform.position = Positions[i];
                        points[i] = point.transform;
                    }
                }

                SetSpawnPoints(spawner, points);
                surface.RemoveData();
                surface.AddData();
                NavMeshQueryFilter filter = new NavMeshQueryFilter
                {
                    agentTypeID = surface.agentTypeID,
                    areaMask = NavMesh.AllAreas
                };
                if (!NavMesh.SamplePosition(input.transform.position, out NavMeshHit playerNav, 3f, filter))
                {
                    throw new InvalidOperationException("The baked NavMesh is unavailable near the player.");
                }

                NavMeshPath path = new NavMeshPath();
                foreach (Transform point in points)
                {
                    if (!NavMesh.SamplePosition(point.position, out NavMeshHit hit, 1.5f, filter) ||
                        (hit.position - point.position).sqrMagnitude > 0.25f ||
                        HorizontalDistanceSquared(hit.position, input.transform.position) < 64f ||
                        !NavMesh.CalculatePath(hit.position, playerNav.position, filter, path) ||
                        path.status != NavMeshPathStatus.PathComplete)
                    {
                        throw new InvalidOperationException(point.name +
                            " is off the baked NavMesh, too close to the player, or disconnected.");
                    }
                }

                for (int i = 1; i <= 3; i++)
                {
                    GameObject temporary = FindRoot(scene, "Test Grunt " + i);
                    if (temporary == null)
                    {
                        continue;
                    }

                    EnemyController controller = temporary.GetComponent<EnemyController>();
                    EnemyCombat enemyCombat = temporary.GetComponent<EnemyCombat>();
                    if (PrefabUtility.GetCorrespondingObjectFromSource(temporary) != prefab ||
                        controller == null || enemyCombat == null ||
                        Reference(controller, "target") != input.transform ||
                        Reference(enemyCombat, "target") != playerHealth)
                    {
                        throw new InvalidOperationException(temporary.name +
                            " is not the known temporary Grunt; it was not removed.");
                    }
                }

                ValidateReferences(game, waves, spawner, score, display, playerHealth,
                    movement, combat, input, prefab, points);
                for (int i = 1; i <= 3; i++)
                {
                    GameObject temporary = FindRoot(scene, "Test Grunt " + i);
                    if (temporary != null)
                    {
                        UnityEngine.Object.DestroyImmediate(temporary);
                    }
                }

                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new IOException("Could not save Arena wave setup.");
                }

                ValidateReferences(game, waves, spawner, score, display, playerHealth,
                    movement, combat, input, prefab, points);
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                {
                    throw new IOException("Saved Arena scene asset could not be loaded.");
                }

                EnsureArenaInBuildSettings();

                Debug.Log("Wave and score systems are configured. Enter Play Mode to test the survival loop.");
            }
            finally
            {
                if (opened && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void ValidateReferences(GameManager game, WaveManager waves,
            EnemySpawner spawner, ScoreManager score, CombatDebugDisplay display,
            Health player, PlayerController movement, PlayerCombat combat,
            PlayerInputHandler input, GameObject prefab, Transform[] points)
        {
            if (Reference(game, "playerHealth") != player ||
                Reference(game, "playerController") != movement ||
                Reference(game, "playerCombat") != combat ||
                Reference(game, "playerInput") != input ||
                Reference(game, "waves") != waves || Reference(game, "score") != score ||
                Reference(waves, "spawner") != spawner ||
                Reference(waves, "playerHealth") != player ||
                Reference(spawner, "gruntPrefab") != prefab ||
                Reference(spawner, "player") != player.transform ||
                Reference(score, "waves") != waves ||
                Reference(display, "game") != game ||
                Reference(display, "waves") != waves ||
                Reference(display, "score") != score)
            {
                throw new InvalidOperationException("A wave, score, or display reference is missing.");
            }

            SerializedProperty array = new SerializedObject(spawner).FindProperty("spawnPoints");
            if (array.arraySize != points.Length)
            {
                throw new InvalidOperationException("Spawner does not have eight spawn points.");
            }

            for (int i = 0; i < points.Length; i++)
            {
                if (array.GetArrayElementAtIndex(i).objectReferenceValue != points[i])
                {
                    throw new InvalidOperationException("Spawner has a missing spawn point reference.");
                }
            }
        }

        private static void EnsureArenaInBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene entry in scenes)
            {
                if (entry.path != ScenePath)
                {
                    continue;
                }

                if (!entry.enabled)
                {
                    throw new InvalidOperationException("Arena is disabled in Build Settings. Enable it before testing RestartGame.");
                }

                return;
            }

            Array.Resize(ref scenes, scenes.Length + 1);
            scenes[scenes.Length - 1] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = scenes;
        }

        private static void ValidateArenaBuildSettings()
        {
            foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            {
                if (entry.path == ScenePath && !entry.enabled)
                {
                    throw new InvalidOperationException("Arena is disabled in Build Settings. Enable it before setup.");
                }
            }
        }

        private static void SetSpawnPoints(EnemySpawner spawner, Transform[] points)
        {
            SerializedObject serialized = new SerializedObject(spawner);
            SerializedProperty array = serialized.FindProperty("spawnPoints");
            if (array.arraySize == 0)
            {
                array.arraySize = points.Length;
                for (int i = 0; i < points.Length; i++)
                {
                    array.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(spawner);
            }
            else if (array.arraySize != points.Length)
            {
                throw new InvalidOperationException("Existing spawner has a different spawn point count.");
            }
            else
            {
                for (int i = 0; i < points.Length; i++)
                {
                    if (array.GetArrayElementAtIndex(i).objectReferenceValue != points[i])
                    {
                        throw new InvalidOperationException("Existing spawner has different spawn point references.");
                    }
                }
            }
        }

        private static void SetReference(UnityEngine.Object component, string fieldName,
            UnityEngine.Object expected)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty field = serialized.FindProperty(fieldName);
            if (field.objectReferenceValue == null)
            {
                field.objectReferenceValue = expected;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(component);
            }
            else if (field.objectReferenceValue != expected)
            {
                throw new InvalidOperationException(component.name + "." + fieldName +
                    " references another object.");
            }
        }

        private static UnityEngine.Object Reference(UnityEngine.Object component, string fieldName)
        {
            return new SerializedObject(component).FindProperty(fieldName).objectReferenceValue;
        }

        private static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x;
            float z = a.z - b.z;
            return x * x + z * z;
        }

        private static T GetOrAdd<T>(GameObject parent) where T : Component
        {
            T[] existing = parent.GetComponents<T>();
            if (existing.Length > 1)
            {
                throw new InvalidOperationException(parent.name + " has multiple " + typeof(T).Name);
            }

            return existing.Length == 1 ? existing[0] : parent.AddComponent<T>();
        }

        private static Transform FindUniqueChild(Transform parent, string name)
        {
            Transform found = null;
            foreach (Transform child in parent)
            {
                if (child.name != name)
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException("Duplicate spawn point: " + name);
                }

                found = child;
            }

            return found;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != name)
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException("Duplicate scene root: " + name);
                }

                found = root;
            }

            return found;
        }

        private static T FindUnique<T>(Scene scene) where T : Component
        {
            T found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (T component in root.GetComponentsInChildren<T>(true))
                {
                    if (found != null)
                    {
                        throw new InvalidOperationException("Arena has multiple " + typeof(T).Name);
                    }

                    found = component;
                }
            }

            if (found == null)
            {
                throw new InvalidOperationException("Arena is missing " + typeof(T).Name);
            }

            return found;
        }
    }
}
