using System.Collections.Generic;
using SurvivalArena.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace SurvivalArena.Player
{
    [RequireComponent(typeof(Health), typeof(PlayerInputHandler))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damage = 25f;
        [SerializeField, Min(0.01f)] private float cooldown = 0.5f;
        [SerializeField, Min(0.1f)] private float range = 2.5f;
        [SerializeField, Range(1f, 360f)] private float attackAngle = 90f;
        [SerializeField] private LayerMask damageTargets;
        [SerializeField] private LayerMask blockingGeometry = 1;
        [SerializeField] private Material indicatorMaterial;
        [SerializeField, Min(0f)] private float indicatorDuration = 0.15f;

        private readonly HashSet<Health> damaged = new HashSet<Health>();
        private Collider[] overlaps = new Collider[32];
        private PlayerInputHandler input;
        private Health health;
        private PlayerController movement;
        private Quaternion slashRotation;
        private MeshRenderer indicator;
        private Mesh indicatorMesh;
        private MaterialPropertyBlock indicatorBlock;
        private float indicatorShownAt;
        private Material indicatorInstance;
        private float nextAttackAt;
        private float hideIndicatorAt;

        public event System.Action<float> AttackPerformed;

        private void Awake()
        {
            input = GetComponent<PlayerInputHandler>();
            health = GetComponent<Health>();
            movement = GetComponent<PlayerController>();
            if (indicatorMaterial != null)
            {
                GameObject visual = new GameObject("Melee Indicator",
                    typeof(MeshFilter), typeof(MeshRenderer));
                visual.transform.SetParent(transform, false);
                indicatorMesh = CreateWedge();
                visual.GetComponent<MeshFilter>().sharedMesh = indicatorMesh;
                indicatorInstance = new Material(indicatorMaterial);
                indicatorInstance.SetColor("_BaseColor", new Color(1f, 0.66f, 0.12f, 1f));
                indicatorBlock = new MaterialPropertyBlock();
                indicator = visual.GetComponent<MeshRenderer>();
                indicator.sharedMaterial = indicatorInstance;
                indicator.shadowCastingMode = ShadowCastingMode.Off;
                indicator.receiveShadows = false;
                indicator.enabled = false;
            }
        }

        private void Update()
        {
            if (indicator != null && indicator.enabled && Time.time >= hideIndicatorAt)
            {
                indicator.enabled = false;
            }
            if (indicator != null && indicator.enabled)
            {
                indicator.transform.rotation = slashRotation;
                float t = Mathf.Clamp01((Time.time - indicatorShownAt) / Mathf.Max(0.01f, indicatorDuration));
                indicatorBlock.SetColor("_BaseColor", Color.Lerp(new Color(1f, 0.9f, 0.45f),
                    new Color(0.9f, 0.24f, 0.035f), t));
                indicator.SetPropertyBlock(indicatorBlock);
            }

            if (!input.ConsumeAttack() || !health.IsAlive || Time.time < nextAttackAt)
            {
                return;
            }

            nextAttackAt = Time.time + cooldown;
            if (movement != null) movement.FaceAim();
            slashRotation = transform.rotation;
            ShowIndicator();
            AttackPerformed?.Invoke(cooldown);
            Vector3 origin = transform.position;
            int count;
            do
            {
                count = Physics.OverlapSphereNonAlloc(origin, range, overlaps, damageTargets,
                    QueryTriggerInteraction.Ignore);
                if (count < overlaps.Length)
                {
                    break;
                }

                overlaps = new Collider[overlaps.Length * 2];
            } while (true);

            damaged.Clear();
            Vector3 forward = transform.forward;
            forward.y = 0f;
            float minimumDot = Mathf.Cos(attackAngle * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < count; i++)
            {
                Collider candidate = overlaps[i];
                Health target = candidate.GetComponentInParent<Health>();
                if (target == null || target == health || !target.IsAlive || damaged.Contains(target))
                {
                    continue;
                }

                Vector3 toTarget = candidate.bounds.center - origin;
                Vector3 planar = toTarget;
                planar.y = 0f;
                if (planar.sqrMagnitude > range * range ||
                    planar.sqrMagnitude > 0.001f && Vector3.Dot(forward, planar.normalized) < minimumDot)
                {
                    continue;
                }

                float distance = toTarget.magnitude;
                if (distance > 0.001f && Physics.Raycast(origin, toTarget / distance,
                        distance, blockingGeometry, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                damaged.Add(target);
                target.TakeDamage(damage);
            }
        }

        private void ShowIndicator()
        {
            if (indicator == null)
            {
                return;
            }

            indicator.transform.rotation = slashRotation;
            indicatorShownAt = Time.time;
            hideIndicatorAt = Time.time + indicatorDuration;
            indicator.enabled = true;
        }

        private Mesh CreateWedge()
        {
            const int segments = 36;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 12];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = (-attackAngle * 0.5f + attackAngle * t) * Mathf.Deg2Rad;
                float thickness = Mathf.Sin(Mathf.PI * t) * 0.36f + 0.015f;
                Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                float height = -0.35f + Mathf.Sin(t * Mathf.PI) * 0.17f;
                vertices[i * 2] = direction * range + Vector3.up * height;
                vertices[i * 2 + 1] = direction * Mathf.Max(0f, range - thickness) + Vector3.up * (height - 0.08f);
                if (i == segments) continue;
                int v = i * 2;
                int k = i * 12;
                triangles[k] = v; triangles[k + 1] = v + 1; triangles[k + 2] = v + 2;
                triangles[k + 3] = v + 2; triangles[k + 4] = v + 1; triangles[k + 5] = v + 3;
                triangles[k + 6] = v; triangles[k + 7] = v + 2; triangles[k + 8] = v + 1;
                triangles[k + 9] = v + 2; triangles[k + 10] = v + 3; triangles[k + 11] = v + 1;
            }
            Mesh mesh = new Mesh { name = "Melee Slash" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            return mesh;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 origin = transform.position;
            Gizmos.DrawWireSphere(origin, range);
            Gizmos.DrawRay(origin, transform.forward * range);
            Quaternion left = Quaternion.AngleAxis(-attackAngle * 0.5f, Vector3.up);
            Quaternion right = Quaternion.AngleAxis(attackAngle * 0.5f, Vector3.up);
            Gizmos.DrawRay(origin, left * transform.forward * range);
            Gizmos.DrawRay(origin, right * transform.forward * range);
        }

        private void OnDisable()
        {
            if (indicator != null)
            {
                indicator.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (indicatorMesh != null)
            {
                Destroy(indicatorMesh);
            }

            if (indicatorInstance != null)
            {
                Destroy(indicatorInstance);
            }
        }
    }
}
