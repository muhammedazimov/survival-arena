using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurvivalArena.Editor
{
    public static class ArenaVisualSetup
    {
        private const string Source = "Assets/ThirdParty/KayKit/Dungeon/";
        private const string MaterialPath = "Assets/_Project/Materials/Dungeon.mat";
        private const string GroupName = "Dungeon Visuals";
        private static readonly string[] ModelNames = {
            "floor_tile_large", "wall", "wall_cracked", "pillar_decorated",
            "torch_lit", "banner_red", "barrel_large", "crates_stacked", "rubble_large"
        };

        [MenuItem("Tools/Survival Arena/Setup Medieval Arena Visuals")]
        public static void Setup()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/_Project/Scenes/Arena.unity")
            {
                Debug.LogWarning("Open Arena.unity in Edit Mode before running this tool.");
                return;
            }
            var arena = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Arena");
            if (arena == null || scene.GetRootGameObjects().Any(g => g.name == GroupName))
            {
                Debug.LogWarning("Arena is missing or Dungeon Visuals already exists. No changes made.");
                return;
            }

            string[] names = { "Ground", "Wall North", "Wall South", "Wall East", "Wall West",
                "Obstacle 1", "Obstacle 2", "Obstacle 3", "Obstacle 4" };
            var geometry = names.Select(n => arena.transform.Find(n)).ToArray();
            if (geometry.Any(t => t == null || t.GetComponent<BoxCollider>() == null ||
                t.GetComponent<Renderer>() == null))
            {
                Debug.LogError("Expected Arena geometry is missing. No changes made.");
                return;
            }
            var models = ModelNames.ToDictionary(n => n,
                n => AssetDatabase.LoadAssetAtPath<GameObject>(Source + "Models/" + n + ".fbx"));
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Source + "Textures/dungeon_texture.png");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (models.Values.Any(m => m == null) || texture == null || shader == null)
            {
                Debug.LogError("Missing Dungeon model, texture, or URP Lit shader.");
                return;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", 0.1f);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            var group = new GameObject(GroupName);
            SceneManager.MoveGameObjectToScene(group, scene);
            try
            {
                var floor = geometry[0].GetComponent<BoxCollider>().bounds;
                var tileGroup = Child(group.transform, "Stone Floor");
                const int count = 10;
                float dx = floor.size.x / count;
                float dz = floor.size.z / count;
                for (int x = 0; x < count; x++)
                for (int z = 0; z < count; z++)
                {
                    var center = new Vector3(floor.min.x + (x + 0.5f) * dx,
                        floor.max.y - 0.12f, floor.min.z + (z + 0.5f) * dz);
                    Fit(models["floor_tile_large"], material, tileGroup,
                        "Tile " + x + "-" + z, center, new Vector3(dx, 0.24f, dz),
                        Quaternion.Euler(0f, ((x + z) % 2) * 90f, 0f), true);
                }

                var wallGroup = Child(group.transform, "Stone Walls");
                for (int i = 1; i <= 4; i++)
                {
                    Bounds b = geometry[i].GetComponent<BoxCollider>().bounds;
                    bool alongX = b.size.x > b.size.z;
                    float length = alongX ? b.size.x : b.size.z;
                    int segments = Mathf.CeilToInt(length / 4f);
                    float width = length / segments;
                    var side = Child(wallGroup, names[i]);
                    Quaternion rotation = Quaternion.Euler(0f, alongX ? (i == 1 ? 180f : 0f) : (i == 3 ? -90f : 90f), 0f);
                    for (int j = 0; j < segments; j++)
                    {
                        Vector3 p = b.center;
                        if (alongX) p.x = b.min.x + (j + 0.5f) * width;
                        else p.z = b.min.z + (j + 0.5f) * width;
                        Vector3 size = alongX ? new Vector3(width, b.size.y, b.size.z) :
                            new Vector3(b.size.x, b.size.y, width);
                        Fit(models[j % 5 == 2 ? "wall_cracked" : "wall"], material, side,
                            "Wall " + j, p, size, rotation, false);
                    }
                }

                var obstacles = Child(group.transform, "Stone Obstacles");
                for (int i = 5; i < geometry.Length; i++)
                {
                    Bounds b = geometry[i].GetComponent<BoxCollider>().bounds;
                    // Match the original obstacle's outer bounds; review the silhouette in Play Mode.
                    var pillar = Fit(models["pillar_decorated"], material, obstacles,
                        names[i], b.center, b.size, Quaternion.identity, false);
                    pillar.name = names[i] + " Stone";
                }

                var decor = Child(group.transform, "Decorations");
                var lighting = Child(group.transform, "Torch Lights");
                for (int i = 1; i <= 4; i++)
                {
                    Bounds b = geometry[i].GetComponent<BoxCollider>().bounds;
                    Vector3 inward = -new Vector3(b.center.x, 0f, b.center.z).normalized;
                    Vector3 along = Vector3.Cross(Vector3.up, inward);
                    Quaternion rotation = Quaternion.LookRotation(inward);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Vector3 p = b.center + along * (j * 11f) + inward * 0.75f;
                        p.y = 2.3f;
                        Fit(models["torch_lit"], material, decor, "Torch " + i + "-" + j,
                            p, new Vector3(0.6f, 1.1f, 0.6f), rotation, false);
                        // One shadowless realtime light per side keeps the initial cost bounded.
                        if (j == 1)
                        {
                            var holder = new GameObject("Torch Light " + i);
                            holder.transform.SetParent(lighting, false);
                            holder.transform.position = p + inward * 0.6f + Vector3.up * 0.4f;
                            var light = holder.AddComponent<Light>();
                            light.type = LightType.Point;
                            light.color = new Color(1f, 0.55f, 0.24f);
                            light.intensity = 3f;
                            light.range = 8f;
                            light.shadows = LightShadows.None;
                        }
                    }
                    Vector3 banner = b.center + inward * 0.56f;
                    banner.y = 2.6f;
                    Fit(models["banner_red"], material, decor, "Banner " + i,
                        banner, new Vector3(1.4f, 2.2f, 0.28f), rotation, false);
                }

                // Place small props on obstacle tops, not inside traversable corridors.
                string[] props = { "barrel_large", "crates_stacked", "rubble_large" };
                for (int i = 5; i < geometry.Length; i++)
                {
                    Bounds b = geometry[i].GetComponent<BoxCollider>().bounds;
                    Vector3 p = new Vector3(b.center.x, b.max.y + 0.25f, b.center.z);
                    Fit(models[props[(i - 5) % props.Length]], material, decor,
                        "Obstacle Detail " + i, p, new Vector3(0.8f, 0.5f, 0.8f),
                        Quaternion.Euler(0f, i * 37f, 0f), false);
                }

                // Disable renderers only: the existing colliders and baked NavMesh stay intact.
                Undo.RegisterCreatedObjectUndo(group, "Setup Medieval Arena");
                foreach (var t in geometry)
                {
                    var renderer = t.GetComponent<Renderer>();
                    Undo.RecordObject(renderer, "Hide Prototype Geometry");
                    renderer.enabled = false;
                }
                var sun = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Directional Light");
                if (sun != null && sun.TryGetComponent<Light>(out var directional))
                {
                    Undo.RecordObject(directional, "Dungeon Lighting");
                    directional.color = new Color(0.76f, 0.82f, 1f);
                    directional.intensity = 1.1f;
                    directional.shadows = LightShadows.Soft;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = group;
                Debug.Log("Medieval Arena visuals created. Review and save Arena.unity after testing.");
            }
            catch (Exception e)
            {
                UnityEngine.Object.DestroyImmediate(group);
                Debug.LogException(e);
            }
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static GameObject Fit(GameObject model, Material material, Transform parent,
            string name, Vector3 center, Vector3 targetSize, Quaternion rotation, bool floor)
        {
            var wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent.gameObject.scene);
            instance.transform.SetParent(wrapper.transform, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = rotation;
            instance.transform.localScale = Vector3.one;
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException("No renderer on " + model.name);
            foreach (var r in renderers)
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                r.sharedMaterials = materials;
                if (floor) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            Bounds b = GetBounds(renderers);
            if (b.size.x < 0.0001f || b.size.y < 0.0001f || b.size.z < 0.0001f)
                throw new InvalidOperationException("Degenerate bounds on " + model.name);
            wrapper.transform.localScale = new Vector3(targetSize.x / b.size.x,
                targetSize.y / b.size.y, targetSize.z / b.size.z);
            b = GetBounds(renderers);
            wrapper.transform.position += center - b.center;
            return wrapper;
        }

        private static Bounds GetBounds(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }
    }
}
