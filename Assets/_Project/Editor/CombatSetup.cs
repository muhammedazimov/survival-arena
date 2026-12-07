using System;
using System.IO;
using SurvivalArena.Combat;
using SurvivalArena.Enemies;
using SurvivalArena.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class CombatSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Arena.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Grunt.prefab";
        private const string InputPath = "Assets/_Project/Input/Gameplay.inputactions";
        private const string IndicatorMaterialPath = "Assets/_Project/Materials/Player.mat";

        [MenuItem("Tools/Survival Arena/Setup Combat System")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before setting up combat.");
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
                if (scene.isDirty && !EditorUtility.DisplayDialog("Setup Combat System",
                        "Arena has unsaved changes. Setup will save them with combat additions. Continue?",
                        "Setup and Save", "Cancel"))
                {
                    return;
                }

                PlayerInputHandler input = FindUnique<PlayerInputHandler>(scene);
                PlayerController movement = input.GetComponent<PlayerController>();
                CharacterController character = input.GetComponent<CharacterController>();
                ThirdPersonCamera camera = FindUnique<ThirdPersonCamera>(scene);
                NavMeshSurface surface = FindUnique<NavMeshSurface>(scene);
                AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceUpdate);
                InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
                InputAction attack = actions != null ? actions.FindAction("Gameplay/Attack") : null;
                Material indicatorMaterial = AssetDatabase.LoadAssetAtPath<Material>(IndicatorMaterialPath);
                GameObject gruntPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (movement == null || character == null || camera == null ||
                    surface.navMeshData == null || actions == null || indicatorMaterial == null ||
                    gruntPrefab == null || attack == null || !HasLeftMouseBinding(attack) ||
                    actions.FindAction("Gameplay/CaptureCursor") == null ||
                    Reference(input, "actions") != actions ||
                    Reference(camera, "target") != input.transform ||
                    Reference(camera, "input") != input ||
                    Reference(movement, "cameraTransform") != camera.transform)
                {
                    throw new InvalidOperationException("Arena navigation, input, player, or camera references are incomplete.");
                }

                int enemyLayer = GetOrCreateEnemyLayer();
                int enemyMask = 1 << enemyLayer;
                int geometryMask = 1 << LayerMask.NameToLayer("Default");
                if (input.gameObject.layer != 2 || surface.layerMask.value != geometryMask ||
                    new SerializedObject(camera).FindProperty("collisionMask").intValue != geometryMask)
                {
                    throw new InvalidOperationException("Existing player, camera, or NavMesh layer configuration changed.");
                }

                Health playerHealth = GetOrAdd<Health>(input.gameObject);
                PlayerCombat playerCombat = GetOrAdd<PlayerCombat>(input.gameObject);
                GetOrAdd<PlayerDeathHandler>(input.gameObject);
                GetOrAdd<CombatDebugDisplay>(input.gameObject);
                DamageFlash playerFlash = GetOrAdd<DamageFlash>(input.gameObject);
                SetReferenceIfEmpty(playerFlash, "targetRenderer", input.GetComponentInChildren<Renderer>());
                SetMaskIfEmpty(playerCombat, "damageTargets", enemyMask);
                SetMaskIfEmpty(playerCombat, "blockingGeometry", geometryMask);
                SetReferenceIfEmpty(playerCombat, "indicatorMaterial", indicatorMaterial);

                GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    SetLayerRecursively(contents.transform, enemyLayer);
                    Health gruntHealth = GetOrAdd<Health>(contents);
                    EnemyCombat gruntCombat = GetOrAdd<EnemyCombat>(contents);
                    GetOrAdd<EnemyDeathHandler>(contents);
                    DamageFlash gruntFlash = GetOrAdd<DamageFlash>(contents);
                    SetReferenceIfEmpty(gruntFlash, "targetRenderer",
                        contents.GetComponentInChildren<Renderer>());
                    SetMaskIfEmpty(gruntCombat, "blockingGeometry", geometryMask);
                    if (gruntHealth == null || contents.GetComponent<EnemyController>() == null ||
                        contents.GetComponent<NavMeshAgent>() == null)
                    {
                        throw new InvalidOperationException("Grunt prefab lacks navigation components.");
                    }

                    if (PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath) == null)
                    {
                        throw new IOException("Could not save the Grunt combat prefab.");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }

                AssetDatabase.SaveAssets();
                gruntPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (gruntPrefab.GetComponent<Health>() == null ||
                    gruntPrefab.GetComponent<EnemyCombat>() == null ||
                    gruntPrefab.GetComponent<EnemyDeathHandler>() == null ||
                    gruntPrefab.GetComponent<DamageFlash>() == null ||
                    Reference(gruntPrefab.GetComponent<DamageFlash>(), "targetRenderer") == null)
                {
                    throw new InvalidOperationException("Saved Grunt prefab is missing combat components.");
                }

                NavMeshQueryFilter filter = new NavMeshQueryFilter
                {
                    agentTypeID = surface.agentTypeID,
                    areaMask = NavMesh.AllAreas
                };
                surface.RemoveData();
                surface.AddData();
                for (int i = 1; i <= 3; i++)
                {
                    GameObject grunt = FindRoot(scene, "Test Grunt " + i);
                    if (grunt == null ||
                        PrefabUtility.GetCorrespondingObjectFromSource(grunt) != gruntPrefab ||
                        !NavMesh.SamplePosition(grunt.transform.position, out NavMeshHit hit, 0.5f, filter) ||
                        (hit.position - grunt.transform.position).sqrMagnitude > 0.25f)
                    {
                        throw new InvalidOperationException("Test Grunt " + i +
                            " is missing, disconnected from its prefab, or off the baked NavMesh.");
                    }

                    EnemyController controller = grunt.GetComponent<EnemyController>();
                    EnemyCombat combat = grunt.GetComponent<EnemyCombat>();
                    if (controller == null || combat == null || grunt.GetComponent<Health>() == null ||
                        Reference(controller, "target") != input.transform)
                    {
                        throw new InvalidOperationException(grunt.name + " has invalid navigation or target references.");
                    }

                    SetReferenceIfEmpty(combat, "target", playerHealth);
                    if (Reference(combat, "target") != playerHealth || grunt.layer != enemyLayer)
                    {
                        throw new InvalidOperationException(grunt.name + " has invalid combat references or layer.");
                    }
                }

                EditorUtility.SetDirty(playerHealth);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new IOException("Could not save Arena combat setup.");
                }

                if (Reference(input, "actions") != actions ||
                    input.GetComponent<PlayerCombat>() == null ||
                    input.GetComponent<Health>() == null ||
                    Reference(playerCombat, "indicatorMaterial") != indicatorMaterial ||
                    Reference(playerFlash, "targetRenderer") == null)
                {
                    throw new InvalidOperationException("Saved Arena lost its player combat references.");
                }

                for (int i = 1; i <= 3; i++)
                {
                    GameObject grunt = FindRoot(scene, "Test Grunt " + i);
                    if (grunt == null || grunt.GetComponent<EnemyCombat>() == null ||
                        Reference(grunt.GetComponent<EnemyCombat>(), "target") != playerHealth)
                    {
                        throw new InvalidOperationException("Saved Arena lost a Grunt combat target.");
                    }
                }

                Debug.Log("Combat setup complete. Enter Play Mode to test attacks, health, and death.");
            }
            finally
            {
                if (opened && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static int GetOrCreateEnemyLayer()
        {
            int existing = LayerMask.NameToLayer("Enemy");
            if (existing >= 0)
            {
                return existing;
            }

            UnityEngine.Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            SerializedObject serialized = new SerializedObject(settings);
            SerializedProperty layers = serialized.FindProperty("layers");
            for (int i = 8; i < 32; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue))
                {
                    continue;
                }

                slot.stringValue = "Enemy";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                return i;
            }

            throw new InvalidOperationException("No free user layer is available for Enemy.");
        }

        private static bool HasLeftMouseBinding(InputAction attack)
        {
            foreach (InputBinding binding in attack.bindings)
            {
                if (binding.path == "<Mouse>/leftButton")
                {
                    return true;
                }
            }

            return false;
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
            {
                SetLayerRecursively(child, layer);
            }
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            T existing = gameObject.GetComponent<T>();
            return existing != null ? existing : gameObject.AddComponent<T>();
        }

        private static void SetReferenceIfEmpty(UnityEngine.Object component, string property,
            UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty field = serialized.FindProperty(property);
            if (field.objectReferenceValue == null)
            {
                field.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(component);
            }
            else if (field.objectReferenceValue != value)
            {
                throw new InvalidOperationException(component.name + "." + property +
                    " already references another object.");
            }
        }

        private static void SetMaskIfEmpty(UnityEngine.Object component, string property, int value)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty field = serialized.FindProperty(property);
            if (field.intValue == 0)
            {
                field.intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(component);
            }
            else if (field.intValue != value)
            {
                throw new InvalidOperationException(component.name + "." + property +
                    " has a different collision mask.");
            }
        }

        private static UnityEngine.Object Reference(UnityEngine.Object component, string property)
        {
            return new SerializedObject(component).FindProperty(property).objectReferenceValue;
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
                    throw new InvalidOperationException("Duplicate scene object: " + name);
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
