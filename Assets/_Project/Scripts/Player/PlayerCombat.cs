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
        private MeshRenderer indicator;
        private Mesh indicatorMesh;
        private Material indicatorInstance;
        private float nextAttackAt;
        private float hideIndicatorAt;

        public event System.Action<float> AttackPerformed;

        private void Awake()
        {
            input = GetComponent<PlayerInputHandler>();
            health = GetComponent<Health>();
            if (indicatorMaterial != null)
            {
                GameObject visual = new GameObject("Melee Indicator",
                    typeof(MeshFilter), typeof(MeshRenderer));
                visual.transform.SetParent(transform, false);
                indicatorMesh = CreateWedge();
                visual.GetComponent<MeshFilter>().sharedMesh = indicatorMesh;
                indicatorInstance = new Material(indicatorMaterial);
                indicatorInstance.SetColor("_BaseColor", new Color(1f, 0.75f, 0.08f, 1f));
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

            if (!input.ConsumeAttack() || !health.IsAlive || Time.time < nextAttackAt)
            {
                return;
            }

            nextAttackAt = Time.time + cooldown;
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

            hideIndicatorAt = Time.time + indicatorDuration;
            indicator.enabled = true;
        }

        private Mesh CreateWedge()
        {
            const int segments = 28;
            Vector3[] vertices = new Vector3[segments + 2];
            int[] triangles = new int[segments * 3];
            vertices[0] = new Vector3(0f, -0.8f, 0f);
            for (int i = 0; i <= segments; i++)
            {
                float angle = (-attackAngle * 0.5f + attackAngle * i / segments) *
                    Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle) * range, -0.8f,
                    Mathf.Cos(angle) * range);
                if (i == segments)
                {
                    continue;
                }

                int index = i * 3;
                triangles[index] = 0;
                triangles[index + 1] = i + 1;
                triangles[index + 2] = i + 2;
            }

            Mesh mesh = new Mesh { name = "Melee Arc" };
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
