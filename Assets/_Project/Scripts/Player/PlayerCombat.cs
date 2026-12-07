using System.Collections.Generic;
using SurvivalArena.Combat;
using UnityEngine;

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
        private LineRenderer indicator;
        private float nextAttackAt;
        private float hideIndicatorAt;

        private void Awake()
        {
            input = GetComponent<PlayerInputHandler>();
            health = GetComponent<Health>();
            if (indicatorMaterial != null)
            {
                GameObject visual = new GameObject("Melee Indicator");
                visual.transform.SetParent(transform, false);
                indicator = visual.AddComponent<LineRenderer>();
                indicator.sharedMaterial = indicatorMaterial;
                indicator.useWorldSpace = false;
                indicator.loop = false;
                indicator.widthMultiplier = 0.08f;
                indicator.positionCount = 9;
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

            for (int i = 0; i < indicator.positionCount; i++)
            {
                float angle = (-attackAngle * 0.5f + attackAngle * i / (indicator.positionCount - 1))
                    * Mathf.Deg2Rad;
                indicator.SetPosition(i, new Vector3(Mathf.Sin(angle) * range, -0.8f,
                    Mathf.Cos(angle) * range));
            }

            hideIndicatorAt = Time.time + indicatorDuration;
            indicator.enabled = true;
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
    }
}
