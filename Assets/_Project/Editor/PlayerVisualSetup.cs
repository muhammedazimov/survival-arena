using System;
using System.Linq;
using SurvivalArena.Player;
using SurvivalArena.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SurvivalArena.Editor
{
    public static class PlayerVisualSetup
    {
        private const string Source = "Assets/ThirdParty/KayKit/Adventurers/";
        private const string Output = "Assets/_Project/Animations";
        private const string MaterialPath = "Assets/_Project/Materials/Knight.mat";
        private const string ControllerPath = Output + "/Knight.controller";

        [MenuItem("Tools/Survival Arena/Setup Knight Player Visual")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode first.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Arena.unity")
            {
                Debug.LogError("Open Arena.unity before running Knight setup.");
                return;
            }

            var players = scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<PlayerController>(true)).ToArray();
            if (players.Length != 1)
            {
                Debug.LogError("Expected exactly one PlayerController in Arena.");
                return;
            }

            var player = players[0].gameObject;
            var capsule = player.GetComponent<MeshRenderer>();
            var motor = player.GetComponent<CharacterController>();
            var flash = player.GetComponent<DamageFlash>();
            if (capsule == null || motor == null || player.GetComponent<Health>() == null ||
                player.GetComponent<PlayerCombat>() == null || flash == null)
            {
                Debug.LogError("Player prototype components are missing.");
                return;
            }

            if (player.transform.Find("Knight Visual") != null)
            {
                Debug.Log("Knight Visual already exists. Setup did not overwrite it.");
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Characters/Knight.fbx");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "Textures/knight_texture.png");
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Source + "Characters/Knight.fbx")
                .OfType<Avatar>().FirstOrDefault(a => a.isValid);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (model == null || texture == null || avatar == null || shader == null)
            {
                Debug.LogError("Knight model, texture, valid Avatar or URP Lit shader is missing.");
                return;
            }

            string[] states = { "Idle", "Walk", "Run", "JumpStart", "JumpAir", "JumpLand", "Attack", "Hit", "Death" };
            string[] names = { "Idle_A", "Walking_A", "Running_A", "Jump_Start", "Jump_Idle", "Jump_Land",
                "Melee_1H_Attack_Slice_Horizontal", "Hit_A", "Death_A" };
            string[] sources = { "General", "MovementBasic", "MovementBasic", "MovementBasic",
                "MovementBasic", "MovementBasic", "CombatMelee", "General", "General" };
            var clips = new AnimationClip[states.Length];
            for (int i = 0; i < states.Length; i++)
            {
                clips[i] = AssetDatabase.LoadAllAssetsAtPath(Source + "Animations/Rig_Medium_" + sources[i] + ".fbx")
                    .OfType<AnimationClip>().FirstOrDefault(c => c.name == names[i]);
                if (clips[i] == null)
                {
                    Debug.LogError("Missing animation clip: " + names[i]);
                    return;
                }
            }

            if (!AssetDatabase.IsValidFolder(Output) || !AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
            {
                Debug.LogError("Expected project Animations and Materials folders.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", 0.15f);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
                var machine = controller.layers[0].stateMachine;
                for (int i = 0; i < states.Length; i++)
                {
                    string clipPath = Output + "/Knight_" + states[i] + ".anim";
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                    if (clip == null)
                    {
                        clip = UnityEngine.Object.Instantiate(clips[i]);
                        clip.name = "Knight_" + states[i];
                        var settings = AnimationUtility.GetAnimationClipSettings(clip);
                        settings.loopTime = i <= 2 || i == 4;
                        AnimationUtility.SetAnimationClipSettings(clip, settings);
                        AssetDatabase.CreateAsset(clip, clipPath);
                    }
                    var state = machine.AddState(states[i]);
                    state.motion = clip;
                    if (i == 0) machine.defaultState = state;
                    if (states[i] == "Attack")
                    {
                        state.speedParameter = "AttackSpeed";
                        state.speedParameterActive = true;
                    }
                }
                EditorUtility.SetDirty(controller);
            }

            var visual = new GameObject("Knight Visual");
            Undo.RegisterCreatedObjectUndo(visual, "Add Knight visual");
            visual.transform.SetParent(player.transform, false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Add Knight model");
            instance.transform.SetParent(visual.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Undo.DestroyObjectImmediate(visual);
                Debug.LogError("Knight model has no renderers.");
                return;
            }
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }
            if (bounds.size.y < 0.001f)
            {
                Undo.DestroyObjectImmediate(visual);
                Debug.LogError("Knight model bounds are invalid.");
                return;
            }
            float scale = motor.height * player.transform.lossyScale.y / bounds.size.y;
            visual.transform.localScale = Vector3.one * scale;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            Vector3 feet = player.transform.TransformPoint(motor.center - Vector3.up * motor.height * 0.5f);
            visual.transform.position += feet - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = Undo.AddComponent<Animator>(instance);
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Undo.RecordObject(capsule, "Hide prototype capsule");
            capsule.enabled = false;
            var animation = player.GetComponent<PlayerAnimationController>();
            if (animation == null) animation = Undo.AddComponent<PlayerAnimationController>(player);
            var serialized = new SerializedObject(animation);
            serialized.FindProperty("animator").objectReferenceValue = animator;
            serialized.ApplyModifiedProperties();
            var flashSettings = new SerializedObject(flash);
            flashSettings.FindProperty("targetRenderer").objectReferenceValue = renderers[0];
            flashSettings.FindProperty("flashColor").colorValue = new Color(1f, 0.3f, 0.3f);
            flashSettings.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                Debug.LogError("Could not save Arena.");
            else
                Debug.Log("Knight visual installed. Verify model size, facing, movement and combat in Play Mode. Weapons are not yet attached.");
        }
    }
}
