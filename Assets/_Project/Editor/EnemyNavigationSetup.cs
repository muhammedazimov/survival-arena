using System;
using System.IO;
using SurvivalArena.Enemies;
using SurvivalArena.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class EnemyNavigationSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Arena.unity";
        private const string InputPath = "Assets/_Project/Input/Gameplay.inputactions";
        private const string MaterialPath = "Assets/_Project/Materials/Grunt.mat";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Grunt.prefab";
        private const string NavMeshPath = "Assets/_Project/Scenes/ArenaNavMesh.asset";
        private const int DefaultLayerMask = 1;

        private static readonly Vector3[] SpawnPositions =
        {
            new Vector3(-12f, 0f, -12f),
            new Vector3(12f, 0f, -12f),
            new Vector3(0f, 0f, 12f)
        };

        [MenuItem("Tools/Survival Arena/Setup Enemy Navigation")]
        public static void SetupEnemyNavigation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before setting up enemy navigation.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError("Arena scene was not found at " + ScenePath);
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedForSetup = !scene.isLoaded;
            if (openedForSetup)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            try
            {
                if (scene.isDirty && !EditorUtility.DisplayDialog("Setup Enemy Navigation",
                        "Arena has unsaved changes. Setup will save those changes with the navigation additions. Continue?",
                        "Setup and Save", "Cancel"))
                {
                    return;
                }

                PlayerInputHandler player = ValidatePrototype(scene);
                Transform arena = FindArenaRoot(scene);
                int agentTypeId = GetAgentTypeId();

                NavMeshSurface surface = GetOrCreateSurface(arena, agentTypeId);
                ConfigureNonWalkableGeometry(arena);
                NavMeshData navMeshData = GetOrBuildNavMesh(surface);
                Material material = GetOrCreateMaterial();
                GameObject prefab = GetOrCreatePrefab(scene, material, agentTypeId);
                PlaceTestEnemies(scene, prefab, player.transform, agentTypeId);

                ValidatePrototype(scene);
                ValidateNavigation(scene, surface, navMeshData, prefab, player.transform,
                    agentTypeId);

                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new IOException("Could not save Arena with enemy navigation.");
                }

                Debug.Log("Enemy navigation and three test Grunts are ready in Arena.unity.");
            }
            finally
            {
                if (openedForSetup && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static PlayerInputHandler ValidatePrototype(Scene scene)
        {
            PlayerInputHandler input = FindUniqueComponent<PlayerInputHandler>(scene);
            PlayerController controller = FindUniqueComponent<PlayerController>(scene);
            ThirdPersonCamera camera = FindUniqueComponent<ThirdPersonCamera>(scene);
            UnityEngine.Object actions = new SerializedObject(input).FindProperty("actions").objectReferenceValue;

            if (input.GetComponent<CharacterController>() == null ||
                actions == null || AssetDatabase.GetAssetPath(actions) != InputPath ||
                new SerializedObject(controller).FindProperty("cameraTransform").objectReferenceValue != camera.transform ||
                new SerializedObject(camera).FindProperty("target").objectReferenceValue != input.transform ||
                new SerializedObject(camera).FindProperty("input").objectReferenceValue != input)
            {
                throw new InvalidOperationException("Arena player, camera, or gameplay input references are invalid.");
            }

            return input;
        }

        private static Transform FindArenaRoot(Scene scene)
        {
            Transform found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != "Arena")
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException("Arena scene has multiple Arena roots.");
                }

                found = root.transform;
            }

            if (found == null || found.Find("Ground") == null)
            {
                throw new InvalidOperationException("Arena root or ground is missing.");
            }

            return found;
        }

        private static int GetAgentTypeId()
        {
            if (NavMesh.GetSettingsCount() == 0)
            {
                throw new InvalidOperationException("Unity has no NavMesh agent type settings.");
            }

            return NavMesh.GetSettingsByIndex(0).agentTypeID;
        }

        private static NavMeshSurface GetOrCreateSurface(Transform arena, int agentTypeId)
        {
            NavMeshSurface surface = arena.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = arena.gameObject.AddComponent<NavMeshSurface>();
                surface.agentTypeID = agentTypeId;
                surface.collectObjects = CollectObjects.Children;
                surface.layerMask = DefaultLayerMask;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.ignoreNavMeshAgent = true;
                surface.ignoreNavMeshObstacle = true;
                surface.defaultArea = 0;
                EditorUtility.SetDirty(surface);
            }
            else if (surface.agentTypeID != agentTypeId ||
                     surface.collectObjects != CollectObjects.Children ||
                     surface.layerMask.value != DefaultLayerMask ||
                     surface.useGeometry != NavMeshCollectGeometry.PhysicsColliders ||
                     !surface.ignoreNavMeshAgent || !surface.ignoreNavMeshObstacle ||
                     surface.defaultArea != 0)
            {
                throw new InvalidOperationException("Existing Arena NavMeshSurface has different settings; no settings were overwritten.");
            }

            return surface;
        }

        private static void ConfigureNonWalkableGeometry(Transform arena)
        {
            string[] names =
            {
                "Wall North", "Wall South", "Wall East", "Wall West",
                "Obstacle 1", "Obstacle 2", "Obstacle 3", "Obstacle 4"
            };

            foreach (string name in names)
            {
                Transform geometry = arena.Find(name);
                if (geometry == null || geometry.GetComponent<Collider>() == null)
                {
                    throw new InvalidOperationException("Missing arena collider: " + name);
                }

                NavMeshModifier modifier = geometry.GetComponent<NavMeshModifier>();
                if (modifier == null)
                {
                    modifier = geometry.gameObject.AddComponent<NavMeshModifier>();
                    modifier.overrideArea = true;
                    modifier.area = 1; // Not Walkable, including obstacle and wall tops.
                    EditorUtility.SetDirty(modifier);
                }
                else if (!modifier.overrideArea || modifier.area != 1)
                {
                    throw new InvalidOperationException(name + " has a different NavMesh area modifier.");
                }
            }
        }

        private static NavMeshData GetOrBuildNavMesh(NavMeshSurface surface)
        {
            NavMeshData savedData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            if (savedData == null && File.Exists(NavMeshPath))
            {
                throw new IOException("Unreadable NavMesh data exists at " + NavMeshPath);
            }

            if (savedData == null)
            {
                if (surface.navMeshData != null)
                {
                    throw new InvalidOperationException("Arena surface already references different NavMesh data.");
                }

                surface.BuildNavMesh();
                if (surface.navMeshData == null)
                {
                    throw new InvalidOperationException("NavMesh bake did not produce data.");
                }

                AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
                AssetDatabase.SaveAssets();
                savedData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
                if (savedData == null)
                {
                    throw new IOException("Could not persist the baked NavMesh data.");
                }
            }
            else if (surface.navMeshData != null && surface.navMeshData != savedData)
            {
                throw new InvalidOperationException("Arena surface references different NavMesh data.");
            }

            surface.RemoveData();
            surface.navMeshData = savedData;
            surface.AddData();
            EditorUtility.SetDirty(surface);
            return savedData;
        }

        private static Material GetOrCreateMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material != null)
            {
                Color color = material.GetColor("_BaseColor");
                if (material.shader == null || material.shader.name != "Universal Render Pipeline/Lit" ||
                    color.r <= color.g || color.r <= color.b)
                {
                    throw new InvalidOperationException("Existing Grunt material is not a red URP Lit material.");
                }

                return material;
            }

            if (File.Exists(MaterialPath))
            {
                throw new IOException("Unreadable Grunt material exists at " + MaterialPath);
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader was not found.");
            }

            material = new Material(shader) { name = "Grunt Red" };
            material.SetColor("_BaseColor", new Color(0.75f, 0.16f, 0.15f));
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        private static GameObject GetOrCreatePrefab(Scene scene, Material material, int agentTypeId)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null && File.Exists(PrefabPath))
            {
                throw new IOException("Unreadable Grunt prefab exists at " + PrefabPath);
            }

            if (prefab == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/Enemies"))
                {
                    AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Enemies");
                }

                GameObject root = new GameObject("Grunt");
                SceneManager.MoveGameObjectToScene(root, scene);
                try
                {
                    root.AddComponent<CapsuleCollider>().center = Vector3.up;
                    CapsuleCollider collider = root.GetComponent<CapsuleCollider>();
                    collider.height = 2f;
                    collider.radius = 0.45f;

                    NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
                    agent.agentTypeID = agentTypeId;
                    agent.speed = 3.5f;
                    agent.stoppingDistance = 1.5f;
                    agent.acceleration = 12f;
                    agent.angularSpeed = 360f;
                    agent.radius = 0.45f;
                    agent.height = 2f;
                    agent.baseOffset = 0f;
                    agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                    agent.avoidancePriority = 50;

                    root.AddComponent<EnemyController>();
                    GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    visual.name = "Visual";
                    SceneManager.MoveGameObjectToScene(visual, scene);
                    visual.transform.SetParent(root.transform, false);
                    visual.transform.localPosition = Vector3.up;
                    UnityEngine.Object.DestroyImmediate(visual.GetComponent<CapsuleCollider>());
                    visual.GetComponent<Renderer>().sharedMaterial = material;

                    prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                    if (prefab == null)
                    {
                        throw new IOException("Could not save the Grunt prefab.");
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            EnemyController controller = prefab.GetComponent<EnemyController>();
            NavMeshAgent prefabAgent = prefab.GetComponent<NavMeshAgent>();
            if (controller == null || prefabAgent == null ||
                prefab.GetComponent<CapsuleCollider>() == null ||
                prefab.GetComponentInChildren<MeshRenderer>() == null ||
                prefabAgent.agentTypeID != agentTypeId ||
                new SerializedObject(controller).FindProperty("target").objectReferenceValue != null)
            {
                throw new InvalidOperationException("Grunt prefab is missing required components or contains a scene target.");
            }

            return prefab;
        }

        private static void PlaceTestEnemies(Scene scene, GameObject prefab,
            Transform player, int agentTypeId)
        {
            NavMeshQueryFilter filter = new NavMeshQueryFilter
            {
                agentTypeID = agentTypeId,
                areaMask = NavMesh.AllAreas
            };

            if (!NavMesh.SamplePosition(player.position, out NavMeshHit playerPosition, 3f, filter))
            {
                throw new InvalidOperationException("Baked NavMesh is unavailable near the player. " +
                    "Check that ArenaNavMesh.asset is assigned to the Arena surface.");
            }

            Vector3[] validatedPositions = new Vector3[SpawnPositions.Length];
            NavMeshPath path = new NavMeshPath();
            for (int i = 0; i < SpawnPositions.Length; i++)
            {
                string name = "Test Grunt " + (i + 1);
                GameObject existing = FindRootByName(scene, name);
                Vector3 requested = existing != null ? existing.transform.position : SpawnPositions[i];
                float sampleRadius = existing != null ? 0.5f : 2f;
                if (!NavMesh.SamplePosition(requested, out NavMeshHit hit, sampleRadius, filter) ||
                    (existing != null && (hit.position - requested).sqrMagnitude > 0.25f))
                {
                    throw new InvalidOperationException(name + " has no valid position on the baked NavMesh " +
                        "for agent type " + agentTypeId + ".");
                }

                validatedPositions[i] = hit.position;
                for (int j = 0; j < i; j++)
                {
                    if ((validatedPositions[i] - validatedPositions[j]).sqrMagnitude < 16f)
                    {
                        throw new InvalidOperationException("Test Grunts must be at least 4 meters apart.");
                    }
                }

                if (!NavMesh.CalculatePath(hit.position, playerPosition.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                {
                    throw new InvalidOperationException(name + " cannot reach the player's NavMesh position. " +
                        "Check the baked surface and nonwalkable modifiers.");
                }
            }

            for (int i = 0; i < SpawnPositions.Length; i++)
            {
                string name = "Test Grunt " + (i + 1);
                GameObject enemy = FindRootByName(scene, name);
                if (enemy == null)
                {
                    enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    enemy.name = name;
                    enemy.transform.position = validatedPositions[i];
                }

                EnemyController controller = enemy.GetComponent<EnemyController>();
                NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
                if (controller == null || agent == null || !agent.enabled ||
                    agent.agentTypeID != agentTypeId ||
                    PrefabUtility.GetCorrespondingObjectFromSource(enemy) != prefab)
                {
                    throw new InvalidOperationException(name + " is not a configured Grunt prefab instance.");
                }

                SerializedObject serialized = new SerializedObject(controller);
                SerializedProperty target = serialized.FindProperty("target");
                if (target.objectReferenceValue != null && target.objectReferenceValue != player)
                {
                    throw new InvalidOperationException(name + " already targets another object.");
                }

                if (target.objectReferenceValue == null)
                {
                    target.objectReferenceValue = player;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(controller);
                }

                if (!NavMesh.SamplePosition(enemy.transform.position, out NavMeshHit position,
                        0.5f, filter) ||
                    (position.position - enemy.transform.position).sqrMagnitude > 0.25f)
                {
                    throw new InvalidOperationException(name + " is not on a valid NavMesh position.");
                }

                Debug.Log(name + " has a valid editor NavMesh position for agent type " +
                    agentTypeId + ": " + position.position + ". Runtime binding will be checked in Play Mode.");
            }
        }

        private static void ValidateNavigation(Scene scene, NavMeshSurface surface,
            NavMeshData data, GameObject prefab, Transform player, int agentTypeId)
        {
            if (surface.navMeshData != data || AssetDatabase.GetAssetPath(data) != NavMeshPath)
            {
                throw new InvalidOperationException("Arena NavMesh data is not persisted.");
            }

            for (int i = 0; i < SpawnPositions.Length; i++)
            {
                GameObject enemy = FindRootByName(scene, "Test Grunt " + (i + 1));
                EnemyController controller = enemy != null ? enemy.GetComponent<EnemyController>() : null;
                NavMeshAgent agent = enemy != null ? enemy.GetComponent<NavMeshAgent>() : null;
                if (controller == null || agent == null || agent.agentTypeID != agentTypeId ||
                    PrefabUtility.GetCorrespondingObjectFromSource(enemy) != prefab ||
                    new SerializedObject(controller).FindProperty("target").objectReferenceValue != player)
                {
                    throw new InvalidOperationException("A test Grunt is missing a required reference.");
                }

                for (int j = 0; j < i; j++)
                {
                    GameObject other = FindRootByName(scene, "Test Grunt " + (j + 1));
                    if (other != null &&
                        (enemy.transform.position - other.transform.position).sqrMagnitude < 16f)
                    {
                        throw new InvalidOperationException("Test Grunts are less than 4 meters apart.");
                    }
                }
            }
        }

        private static GameObject FindRootByName(Scene scene, string name)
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
                    throw new InvalidOperationException("Multiple scene roots are named " + name);
                }

                found = root;
            }

            return found;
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
                        throw new InvalidOperationException("Multiple " + typeof(T).Name + " components in Arena.");
                    }

                    found = component;
                }
            }

            if (found == null)
            {
                throw new InvalidOperationException("Arena is missing " + typeof(T).Name + ".");
            }

            return found;
        }
    }
}
