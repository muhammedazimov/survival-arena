using System;
using System.IO;
using SurvivalArena.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class ArenaSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Arena.unity";
        private const string InputPath = "Assets/_Project/Input/Gameplay.inputactions";
        private const int ArenaLayer = 0;
        private const int PlayerLayer = 2; // Unity's built-in Ignore Raycast layer.

        [MenuItem("Tools/Survival Arena/Build Prototype Arena")]
        public static void BuildPrototypeArena()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null || File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Survival Arena",
                    "Arena.unity already exists. No scene or assets were changed.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            InputActionAsset inputActions = GetOrCreateInputActions();
            Material groundMaterial = GetOrCreateMaterial("Ground", new Color(0.34f, 0.38f, 0.42f));
            Material wallMaterial = GetOrCreateMaterial("Wall", new Color(0.20f, 0.24f, 0.29f));
            Material obstacleMaterial = GetOrCreateMaterial("Obstacle", new Color(0.49f, 0.46f, 0.39f));
            Material playerMaterial = GetOrCreateMaterial("Player", new Color(0.24f, 0.66f, 0.83f));

            // Finalize imported assets before placing references to them in a scene.
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceSynchronousImport);
            inputActions = LoadInputActions();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildGeometry(groundMaterial, wallMaterial, obstacleMaterial);
            CreateLight();
            CreatePlayerAndCamera(inputActions, playerMaterial);

            ValidateSceneReferences(scene, inputActions);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new IOException("Could not save the prototype arena scene.");
            }

            AssetDatabase.Refresh();
            ValidateSceneReferences(EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single),
                LoadInputActions());
            Debug.Log("Prototype arena saved to " + ScenePath);
        }

        [MenuItem("Tools/Survival Arena/Repair Arena References")]
        public static void RepairArenaReferences()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before repairing the arena scene.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError("Arena scene was not found at " + ScenePath);
                return;
            }

            InputActionAsset inputActions = LoadInputActions();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedForRepair = !scene.isLoaded;
            if (openedForRepair)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            try
            {
                if (scene.isDirty && !EditorUtility.DisplayDialog("Repair Arena References",
                        "Arena has unsaved changes. The repair will save those changes too. Continue?",
                        "Repair and Save", "Cancel"))
                {
                    return;
                }

                PlayerInputHandler input = FindUniqueComponent<PlayerInputHandler>(scene);
                PlayerController controller = FindUniqueComponent<PlayerController>(scene);
                ThirdPersonCamera camera = FindUniqueComponent<ThirdPersonCamera>(scene);

                CheckReferenceConflict(input, "actions", inputActions);
                CheckReferenceConflict(controller, "cameraTransform", camera.transform);
                CheckReferenceConflict(camera, "target", input.transform);
                CheckReferenceConflict(camera, "input", input);

                int repaired = 0;
                repaired += SetMissingReference(input, "actions", inputActions);
                repaired += SetMissingReference(controller, "cameraTransform", camera.transform);
                repaired += SetMissingReference(camera, "target", input.transform);
                repaired += SetMissingReference(camera, "input", input);
                ValidateSceneReferences(scene, inputActions);

                if (repaired == 0)
                {
                    Debug.Log("Arena references are already valid; no changes were made.");
                    return;
                }

                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new IOException("Could not save the repaired arena scene.");
                }

                Debug.Log("Repaired " + repaired + " missing Arena reference(s) and saved the scene.");
            }
            finally
            {
                if (openedForRepair && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static InputActionAsset LoadInputActions()
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (asset == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(
                    asset, out string guid, out long localId) ||
                guid != AssetDatabase.AssetPathToGUID(InputPath) || localId == 0)
            {
                throw new InvalidOperationException("Gameplay input actions are not a persistent Unity asset.");
            }

            ValidateInputActions(asset);
            return asset;
        }

        private static InputActionAsset GetOrCreateInputActions()
        {
            InputActionAsset existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (existing != null)
            {
                ValidateInputActions(existing);
                return existing;
            }

            if (File.Exists(InputPath))
            {
                throw new IOException("An unreadable input action asset already exists at " + InputPath);
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Input"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Input");
            }

            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "Gameplay";
            InputActionMap map = asset.AddActionMap("Gameplay");

            InputAction move = map.AddAction("Move", InputActionType.Value,
                expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            map.AddAction("Look", InputActionType.Value, "<Mouse>/delta",
                expectedControlLayout: "Vector2");
            map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            map.AddAction("ReleaseCursor", InputActionType.Button, "<Keyboard>/escape");
            map.AddAction("CaptureCursor", InputActionType.Button, "<Mouse>/leftButton");

            File.WriteAllText(InputPath, asset.ToJson());
            UnityEngine.Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceSynchronousImport);
            InputActionAsset imported = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (imported == null)
            {
                throw new IOException("Could not import input actions at " + InputPath);
            }

            ValidateInputActions(imported);
            return imported;
        }

        private static void ValidateInputActions(InputActionAsset asset)
        {
            InputActionMap map = asset.FindActionMap("Gameplay", true);
            foreach (string actionName in new[]
                     { "Move", "Look", "Sprint", "Jump", "ReleaseCursor", "CaptureCursor" })
            {
                map.FindAction(actionName, true);
            }
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = "Assets/_Project/Materials/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            if (File.Exists(path))
            {
                throw new IOException("An unreadable material already exists at " + path);
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader was not found.");
            }

            Material material = new Material(shader);
            material.name = name;
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildGeometry(Material ground, Material wall, Material obstacle)
        {
            Transform arena = new GameObject("Arena").transform;

            CreateBox("Ground", new Vector3(0f, -0.5f, 0f),
                new Vector3(40f, 1f, 40f), ground, arena);
            CreateBox("Wall North", new Vector3(0f, 2f, 20.5f),
                new Vector3(42f, 4f, 1f), wall, arena);
            CreateBox("Wall South", new Vector3(0f, 2f, -20.5f),
                new Vector3(42f, 4f, 1f), wall, arena);
            CreateBox("Wall East", new Vector3(20.5f, 2f, 0f),
                new Vector3(1f, 4f, 42f), wall, arena);
            CreateBox("Wall West", new Vector3(-20.5f, 2f, 0f),
                new Vector3(1f, 4f, 42f), wall, arena);

            CreateBox("Obstacle 1", new Vector3(-8f, 0.75f, -8f),
                new Vector3(3f, 1.5f, 3f), obstacle, arena);
            CreateBox("Obstacle 2", new Vector3(8f, 1.25f, -7f),
                new Vector3(2f, 2.5f, 4f), obstacle, arena);
            CreateBox("Obstacle 3", new Vector3(-7f, 1f, 8f),
                new Vector3(4f, 2f, 2f), obstacle, arena);
            CreateBox("Obstacle 4", new Vector3(8f, 1.5f, 8f),
                new Vector3(3f, 3f, 3f), obstacle, arena);
        }

        private static void CreateBox(string name, Vector3 position, Vector3 scale,
            Material material, Transform parent)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = ArenaLayer;
            box.transform.SetParent(parent);
            box.transform.position = position;
            box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
        }

        private static void CreatePlayerAndCamera(InputActionAsset actions, Material material)
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.layer = PlayerLayer;
            player.transform.position = new Vector3(0f, 1f, 0f);
            player.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());

            CharacterController characterController = player.AddComponent<CharacterController>();
            characterController.height = 2f;
            characterController.radius = 0.45f;
            characterController.stepOffset = 0.3f;

            PlayerInputHandler input = player.AddComponent<PlayerInputHandler>();
            PlayerController controller = player.AddComponent<PlayerController>();
            SetObjectReference(input, "actions", actions);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 3.8f, -4.8f);
            cameraObject.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            cameraObject.AddComponent<AudioListener>();
            ThirdPersonCamera orbit = cameraObject.AddComponent<ThirdPersonCamera>();

            SetObjectReference(controller, "cameraTransform", cameraObject.transform);
            SetObjectReference(orbit, "target", player.transform);
            SetObjectReference(orbit, "input", input);
            SerializedObject cameraSettings = new SerializedObject(orbit);
            cameraSettings.FindProperty("collisionMask").intValue = 1 << ArenaLayer;
            cameraSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectReference(UnityEngine.Object target, string propertyName,
            UnityEngine.Object reference)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException("Missing serialized property: " + propertyName);
            }

            property.objectReferenceValue = reference;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            if (target is Component component)
            {
                EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
            }

            if (new SerializedObject(target).FindProperty(propertyName).objectReferenceValue != reference)
            {
                throw new InvalidOperationException("Could not assign serialized property: " + propertyName);
            }
        }

        private static int SetMissingReference(Component target, string propertyName,
            UnityEngine.Object reference)
        {
            if (new SerializedObject(target).FindProperty(propertyName).objectReferenceValue != null)
            {
                return 0;
            }

            SetObjectReference(target, propertyName, reference);
            return 1;
        }

        private static void CheckReferenceConflict(Component target, string propertyName,
            UnityEngine.Object expected)
        {
            UnityEngine.Object actual = new SerializedObject(target).FindProperty(propertyName).objectReferenceValue;
            if (actual != null && actual != expected)
            {
                throw new InvalidOperationException(target.name + "." + propertyName +
                    " points to a different object. No reference was overwritten.");
            }
        }

        private static void ValidateSceneReferences(Scene scene, InputActionAsset inputActions)
        {
            PlayerInputHandler input = FindUniqueComponent<PlayerInputHandler>(scene);
            PlayerController controller = FindUniqueComponent<PlayerController>(scene);
            ThirdPersonCamera camera = FindUniqueComponent<ThirdPersonCamera>(scene);

            if (input.GetComponent<CharacterController>() == null ||
                GetReference(input, "actions") != inputActions ||
                GetReference(controller, "cameraTransform") != camera.transform ||
                GetReference(camera, "target") != input.transform ||
                GetReference(camera, "input") != input ||
                (new SerializedObject(camera).FindProperty("collisionMask").intValue &
                    (1 << ArenaLayer)) == 0)
            {
                throw new InvalidOperationException("Arena has a missing or incorrect player/camera reference.");
            }
        }

        private static UnityEngine.Object GetReference(Component target, string propertyName)
        {
            return new SerializedObject(target).FindProperty(propertyName).objectReferenceValue;
        }

        private static T FindUniqueComponent<T>(Scene scene) where T : Component
        {
            T found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (T component in root.GetComponentsInChildren<T>(true))
                {
                    if (found != null)
                    {
                        throw new InvalidOperationException("Arena contains multiple " + typeof(T).Name + " components.");
                    }

                    found = component;
                }
            }

            if (found == null)
            {
                throw new InvalidOperationException("Arena is missing a " + typeof(T).Name + " component.");
            }

            return found;
        }
    }
}
