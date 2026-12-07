using System.Linq;
using SurvivalArena.Combat;
using SurvivalArena.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalArena.Editor
{
    public static class EnemyVisualSetup
    {
        private const string Source = "Assets/ThirdParty/KayKit/Skeletons/";
        private const string Output = "Assets/_Project/Animations/";
        private const string MaterialPath = "Assets/_Project/Materials/Skeleton.mat";
        private const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Grunt.prefab";

        [MenuItem("Tools/Survival Arena/Setup Skeleton Enemy Visual")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode first.");
                return;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Characters/Skeleton_Warrior.fbx");
            var blade = AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Weapons/Skeleton_Blade.fbx");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "Textures/skeleton_texture.png");
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Source + "Characters/Skeleton_Warrior.fbx")
                .OfType<Avatar>().FirstOrDefault(a => a.isValid);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (model == null || blade == null || texture == null || avatar == null || shader == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                Debug.LogError("Missing Skeleton assets, Avatar, URP shader or Grunt prefab.");
                return;
            }

            string[] states = { "Idle", "Walk", "Attack", "Hit", "Death" };
            var clips = new AnimationClip[states.Length];
            for (int i = 0; i < states.Length; i++)
            {
                if (i == 2)
                {
                    clips[i] = AssetDatabase.LoadAllAssetsAtPath(
                        "Assets/ThirdParty/KayKit/Adventurers/Animations/Rig_Medium_CombatMelee.fbx")
                        .OfType<AnimationClip>().FirstOrDefault(c => c.name == "Melee_1H_Attack_Chop");
                }
                else clips[i] = AssetDatabase.LoadAssetAtPath<AnimationClip>(Output + "Knight_" + states[i] + ".anim");
                if (clips[i] == null)
                {
                    Debug.LogError("Missing animation for Skeleton: " + states[i]);
                    return;
                }
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                if (root.transform.Find("Skeleton Visual") != null)
                {
                    Debug.Log("Skeleton Visual already exists. No changes made.");
                    return;
                }
                var old = root.transform.Find("Visual");
                var collider = root.GetComponent<CapsuleCollider>();
                var flash = root.GetComponent<DamageFlash>();
                var death = root.GetComponent<EnemyDeathHandler>();
                if (old == null || collider == null || flash == null || death == null ||
                    root.GetComponent<NavMeshAgent>() == null ||
                    root.GetComponent<Health>() == null || root.GetComponent<EnemyCombat>() == null)
                {
                    Debug.LogError("Grunt prototype components are missing.");
                    return;
                }

                var visual = new GameObject("Skeleton Visual");
                visual.transform.SetParent(root.transform, false);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.scene);
                instance.transform.SetParent(visual.transform, false);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                var slot = instance.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "handslot.r");
                if (renderers.Length == 0 || slot == null)
                {
                    Debug.LogError("Skeleton renderers or right-hand slot missing; prefab not saved.");
                    return;
                }

                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                if (bounds.size.y < 0.001f)
                {
                    Debug.LogError("Invalid Skeleton bounds.");
                    return;
                }
                visual.transform.localScale = Vector3.one * (collider.height * root.transform.lossyScale.y / bounds.size.y);
                bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Vector3 feet = root.transform.TransformPoint(collider.center - Vector3.up * collider.height * 0.5f);
                visual.transform.position += feet - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

                var weapon = (GameObject)PrefabUtility.InstantiatePrefab(blade, root.scene);
                weapon.transform.SetParent(slot, false);
                weapon.transform.localPosition = Vector3.zero;
                weapon.transform.localRotation = Quaternion.identity;
                weapon.transform.localScale = Vector3.one;
                foreach (var t in visual.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = root.layer;
                foreach (var c in visual.GetComponentsInChildren<Collider>(true))
                    c.enabled = false;

                var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (material == null)
                {
                    material = new Material(shader);
                    material.SetTexture("_BaseMap", texture);
                    material.SetColor("_BaseColor", Color.white);
                    material.SetFloat("_Smoothness", 0.15f);
                    AssetDatabase.CreateAsset(material, MaterialPath);
                }
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = material;
                    renderer.sharedMaterials = materials;
                }

                string controllerPath = Output + "Skeleton.controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                {
                    controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                    controller.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
                    var machine = controller.layers[0].stateMachine;
                    for (int i = 0; i < states.Length; i++)
                    {
                        var motion = clips[i];
                        if (i == 2)
                        {
                            string attackPath = Output + "Skeleton_Attack.anim";
                            motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(attackPath);
                            if (motion == null)
                            {
                                motion = Object.Instantiate(clips[i]);
                                motion.name = "Skeleton_Attack";
                                var settings = AnimationUtility.GetAnimationClipSettings(motion);
                                settings.loopTime = false;
                                AnimationUtility.SetAnimationClipSettings(motion, settings);
                                AssetDatabase.CreateAsset(motion, attackPath);
                            }
                        }
                        var state = machine.AddState(states[i]);
                        state.motion = motion;
                        if (i == 0) machine.defaultState = state;
                        if (i == 2)
                        {
                            state.speedParameter = "AttackSpeed";
                            state.speedParameterActive = true;
                        }
                    }
                    EditorUtility.SetDirty(controller);
                }

                var animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                foreach (var renderer in old.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                var animation = root.GetComponent<EnemyAnimationController>();
                if (animation == null) animation = root.AddComponent<EnemyAnimationController>();
                var animationSettings = new SerializedObject(animation);
                animationSettings.FindProperty("animator").objectReferenceValue = animator;
                animationSettings.FindProperty("attackClipDuration").floatValue = clips[2].length;
                animationSettings.ApplyModifiedPropertiesWithoutUndo();

                var flashSettings = new SerializedObject(flash);
                flashSettings.FindProperty("targetRenderer").objectReferenceValue = renderers[0];
                flashSettings.FindProperty("flashColor").colorValue = new Color(1f, 0.3f, 0.3f);
                flashSettings.ApplyModifiedPropertiesWithoutUndo();
                var deathSettings = new SerializedObject(death);
                var delay = deathSettings.FindProperty("removalDelay");
                delay.floatValue = Mathf.Max(delay.floatValue, clips[4].length + 0.15f);
                deathSettings.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                AssetDatabase.SaveAssets();
                if (success) Debug.Log("Skeleton installed on Grunt. Test spawned enemies in Arena.");
                else Debug.LogError("Could not save Grunt prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
