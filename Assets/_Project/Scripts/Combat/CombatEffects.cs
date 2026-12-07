using System.Globalization;
using SurvivalArena.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SurvivalArena.Combat
{
    // One scene-owned pool; no per-hit GameObjects or materials are created.
    public sealed class CombatEffects : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private ThirdPersonCamera followCamera;
        [SerializeField] private Material particleMaterial;
        [SerializeField, Range(8, 64)] private int capacity = 32;

        private sealed class Slot
        {
            public ParticleSystem particles;
            public Text label;
            public RectTransform rect;
            public Vector3 origin;
            public float started;
            public float duration;
            public bool active;
            public Color color;
            // Keep the same field layout in Editor and player assemblies.
            [System.NonSerialized] public Image[] sparks;
            [System.NonSerialized] public Vector3 impact;
            [System.NonSerialized] public Color sparkColor;
        }

        private Slot[] slots;
        private int cursor;
        private RectTransform canvasRect;

        private void Awake()
        {
            if (player == null || viewCamera == null || particleMaterial == null)
            {
                Debug.LogError("Combat Effects references missing.", this);
                enabled = false;
                return;
            }

            var canvasObject = new GameObject("Combat Numbers", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            canvasRect = canvasObject.GetComponent<RectTransform>();
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            slots = new Slot[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var obj = new GameObject("Impact " + i);
                obj.transform.SetParent(transform, false);
                var particles = obj.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = 0.4f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.13f);
                main.gravityModifier = 0.8f;
                main.maxParticles = 28;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = particles.emission;
                emission.enabled = false;
                var shape = particles.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.15f;
                var renderer = obj.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = particleMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                var labelObject = new GameObject("Damage " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Outline));
                labelObject.transform.SetParent(canvasRect, false);
                var label = labelObject.GetComponent<Text>();
                label.font = font;
                label.fontSize = 28;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false;
                var outline = labelObject.GetComponent<Outline>();
                outline.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.9f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                var rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(150f, 50f);
                labelObject.SetActive(false);
                slots[i] = new Slot { particles = particles, label = label, rect = rect };
#if UNITY_WEBGL && !UNITY_EDITOR
                // Screen-space sparks bypass HDR/post-processing on the Web player.
                slots[i].sparks = new Image[8];
                for (int j = 0; j < slots[i].sparks.Length; j++)
                {
                    var sparkObject = new GameObject("Impact Spark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    sparkObject.transform.SetParent(canvasRect, false);
                    var spark = sparkObject.GetComponent<Image>();
                    spark.raycastTarget = false;
                    spark.rectTransform.anchorMin = spark.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    spark.rectTransform.sizeDelta = new Vector2(5f, 9f);
                    sparkObject.SetActive(false);
                    slots[i].sparks[j] = spark;
                }
#endif
            }
        }

        private void OnEnable()
        {
            if (player != null) player.DamageTaken += OnDamage;
        }

        private void OnDisable()
        {
            if (player != null) player.DamageTaken -= OnDamage;
            if (slots == null) return;
            foreach (var slot in slots)
            {
                slot.active = false;
                slot.label.gameObject.SetActive(false);
#if UNITY_WEBGL && !UNITY_EDITOR
                foreach (var spark in slot.sparks) spark.gameObject.SetActive(false);
#endif
                slot.particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // Called by the spawner only after successful NavMesh binding.
        public void Observe(Health enemy)
        {
            if (enemy == null || !isActiveAndEnabled) return;
            enemy.DamageTaken -= OnDamage;
            enemy.DamageTaken += OnDamage;
        }

        private void OnDamage(Health victim, float amount)
        {
            if (slots == null || !isActiveAndEnabled || amount <= 0f) return;
            bool isPlayer = victim == player;
            bool killed = !victim.IsAlive;
            Slot slot = slots[cursor];
            cursor = (cursor + 1) % slots.Length;
            Vector3 center = victim.transform.position;
            var collider = victim.GetComponent<Collider>();
            if (collider != null && collider.enabled) center = collider.bounds.center;
            slot.origin = center + Vector3.up * 0.85f;
            slot.started = Time.time;
            slot.duration = 0.85f;
            slot.color = isPlayer ? new Color(1f, 0.28f, 0.22f) :
                killed ? new Color(1f, 0.84f, 0.3f) : new Color(1f, 0.96f, 0.75f);
            slot.label.text = Mathf.CeilToInt(amount).ToString(CultureInfo.InvariantCulture);
            slot.label.color = slot.color;
            slot.active = true;
            slot.particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            slot.particles.transform.position = center;
            var main = slot.particles.main;
            main.startColor = isPlayer ? new Color(1f, 0.2f, 0.12f) :
                killed ? new Color(0.75f, 0.82f, 1f) : new Color(1f, 0.68f, 0.18f);
#if UNITY_WEBGL && !UNITY_EDITOR
            slot.impact = center;
            slot.sparkColor = isPlayer ? new Color(1f, 0.24f, 0.16f) :
                killed ? new Color(0.65f, 0.8f, 1f) : new Color(1f, 0.67f, 0.2f);
            foreach (var spark in slot.sparks) spark.gameObject.SetActive(false);
#else
            slot.particles.Play();
            slot.particles.Emit(killed ? 24 : 12);
#endif
            if (followCamera != null) followCamera.PlayHitShake(isPlayer ? 1.1f : 0.45f, 0.12f);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void UpdateWebSparks(Slot slot)
        {
            float t = (Time.time - slot.started) / 0.28f;
            Vector3 screen = viewCamera.WorldToScreenPoint(slot.impact);
            bool visible = t < 1f && screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width &&
                screen.y >= 0f && screen.y <= Screen.height;
            Vector2 center = Vector2.zero;
            visible = visible && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out center);
            for (int i = 0; i < slot.sparks.Length; i++)
            {
                var spark = slot.sparks[i];
                spark.gameObject.SetActive(visible);
                if (!visible) continue;
                float angle = i * Mathf.PI * 2f / slot.sparks.Length;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                spark.rectTransform.anchoredPosition = center + direction * Mathf.Lerp(5f, 42f, t);
                spark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);
                Color color = slot.sparkColor;
                color.a = 1f - t;
                spark.color = color;
            }
        }
#endif

        private void LateUpdate()
        {
            if (slots == null) return;
            foreach (var slot in slots)
            {
                if (!slot.active) continue;
                float t = (Time.time - slot.started) / slot.duration;
 #if UNITY_WEBGL && !UNITY_EDITOR
                UpdateWebSparks(slot);
#endif
                if (t >= 1f)
                {
                    slot.active = false;
                    slot.label.gameObject.SetActive(false);
                    continue;
                }
                Vector3 screen = viewCamera.WorldToScreenPoint(slot.origin + Vector3.up * (t * 0.8f));
                bool visible = screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width &&
                    screen.y >= 0f && screen.y <= Screen.height;
                slot.label.gameObject.SetActive(visible);
                if (!visible) continue;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 point))
                    slot.rect.anchoredPosition = point;
                Color color = slot.color;
                color.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.45f) / 0.55f));
                slot.label.color = color;
                slot.rect.localScale = Vector3.one * Mathf.Lerp(1.2f, 1f, Mathf.Clamp01(t * 5f));
            }
        }
    }
}
