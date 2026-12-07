using System.Linq;
using SurvivalArena.Systems;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class ArenaAtmosphereSetup
    {
        private const string ProfilePath = "Assets/_Project/Materials/ArenaAtmosphere.asset";
        private const string EmberPath = "Assets/_Project/Materials/TorchEmbers.mat";
        private const string GroupName = "Arena Atmosphere";

        [MenuItem("Tools/Survival Arena/Setup Arena Atmosphere")]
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
            var dungeon = roots.FirstOrDefault(g => g.name == "Dungeon Visuals");
            var sun = roots.FirstOrDefault(g => g.name == "Directional Light");
            var cameraRoot = roots.FirstOrDefault(g => g.name == "Main Camera");
            if (dungeon == null || sun == null || cameraRoot == null ||
                !sun.TryGetComponent<Light>(out var directional) ||
                !cameraRoot.TryGetComponent<Camera>(out var camera))
            {
                Debug.LogError("Missing Dungeon visuals, sun or camera.");
                return;
            }
            if (roots.Any(g => g.name == GroupName))
            {
                Debug.LogWarning("Arena Atmosphere already exists. No changes made.");
                return;
            }

            var decor = dungeon.transform.Find("Decorations");
            var previousLights = dungeon.transform.Find("Torch Lights");
            if (decor == null || previousLights == null)
            {
                Debug.LogError("Dungeon torch hierarchy is missing.");
                return;
            }

            var torches = decor.Cast<Transform>()
                .Where(t => t.name.StartsWith("Torch ")).ToArray();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (torches.Length != 8 || shader == null ||
                torches.Any(t => t.GetComponentsInChildren<Renderer>().Length == 0))
            {
                Debug.LogError("Expected eight torch models and URP particle shader.");
                return;
            }

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.1f);
                bloom.intensity.Override(0.22f);
                bloom.scatter.Override(0.55f);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.18f);
                vignette.smoothness.Override(0.45f);
                var adjustments = profile.Add<ColorAdjustments>(true);
                adjustments.postExposure.Override(0.1f);
                adjustments.contrast.Override(8f);
                adjustments.saturation.Override(3f);
                foreach (var component in profile.components)
                    AssetDatabase.AddObjectToAsset(component, profile);
                EditorUtility.SetDirty(profile);
            }

            var ember = AssetDatabase.LoadAssetAtPath<Material>(EmberPath);
            if (ember == null)
            {
                ember = new Material(shader);
                ember.SetColor("_BaseColor", Color.white);
                ember.SetFloat("_Surface", 1f);
                ember.SetFloat("_Blend", 0f);
                ember.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                ember.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                ember.SetFloat("_ZWrite", 0f);
                ember.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ember.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(ember, EmberPath);
            }

            var group = new GameObject(GroupName);
            SceneManager.MoveGameObjectToScene(group, scene);
            Undo.RegisterCreatedObjectUndo(group, "Setup Arena Atmosphere");

            var volume = group.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20f;
            volume.sharedProfile = profile;

            Undo.RecordObject(directional, "Moonlight");
            directional.color = new Color(0.62f, 0.73f, 1f);
            directional.intensity = 0.65f;
            directional.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.38f, 0.49f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.12f, 0.16f, 0.24f);
            RenderSettings.fogStartDistance = 16f;
            RenderSettings.fogEndDistance = 65f;

            Undo.RecordObject(camera, "Night Background");
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.allowHDR = true;
            var cameraData = camera.GetUniversalAdditionalCameraData();
            Undo.RecordObject(cameraData, "Enable Post Processing");
            cameraData.renderPostProcessing = true;
            cameraData.volumeLayerMask |= 1 << group.layer;

            Undo.RecordObject(previousLights.gameObject, "Replace Static Torch Lights");
            previousLights.gameObject.SetActive(false);

            foreach (var torch in torches)
            {
                var renderers = torch.GetComponentsInChildren<Renderer>();
                Bounds bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                Vector3 inward = -new Vector3(bounds.center.x, 0f, bounds.center.z).normalized;
                Vector3 flamePosition = new Vector3(bounds.center.x, bounds.max.y - 0.12f, bounds.center.z);
                var holder = new GameObject(torch.name + " Atmosphere");
                holder.transform.SetParent(group.transform, false);
                holder.transform.position = flamePosition;
                var lightObject = new GameObject("Warm Light");
                lightObject.transform.SetParent(holder.transform, false);
                lightObject.transform.position += inward * 0.45f;
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.49f, 0.19f);
                light.intensity = 3.2f;
                light.range = 9f;
                light.shadows = LightShadows.None;
                lightObject.AddComponent<TorchFlicker>();
                CreateEmbers(holder.transform, ember);
            }

            EditorUtility.SetDirty(cameraData);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = group;
            Debug.Log("Arena atmosphere installed. Review Game view and save after testing.");
        }

        private static void CreateEmbers(Transform parent, Material material)
        {
            var obj = new GameObject("Fire Embers");
            obj.transform.SetParent(parent, false);
            obj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var particles = obj.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.27f, 0.035f), new Color(1f, 0.8f, 0.28f));
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 14f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.07f;
            var colors = particles.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.45f, 0.15f), 1f)
            }, new[] {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.8f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });
            colors.color = gradient;
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
