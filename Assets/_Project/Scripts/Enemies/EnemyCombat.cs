using SurvivalArena.Combat;
using UnityEngine;

namespace SurvivalArena.Enemies
{
    [RequireComponent(typeof(Health), typeof(EnemyController))]
    public sealed class EnemyCombat : MonoBehaviour
    {
        [SerializeField] private Health target;
        [SerializeField, Min(0f)] private float damage = 10f;
        [SerializeField, Min(0.01f)] private float cooldown = 1.2f;
        [SerializeField, Min(0.1f)] private float range = 1.8f;
        [SerializeField, Min(0f)] private float turnSpeed = 540f;
        [SerializeField] private LayerMask blockingGeometry = 1;

        private Health health;
        private EnemyController controller;
        private float nextAttackAt;
        private bool attacking;

        public event System.Action<float> AttackPerformed;

        private void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<EnemyController>();
        }

        private void Update()
        {
            if (!health.IsAlive || target == null || !target.IsAlive)
            {
                SetAttacking(false);
                return;
            }

            Vector3 targetPoint = target.transform.position;
            Vector3 origin = transform.position + Vector3.up;
            Vector3 delta = targetPoint - origin;
            Vector3 flat = delta;
            flat.y = 0f;
            bool inRange = delta.sqrMagnitude <= range * range;
            bool visible = inRange && !Physics.Raycast(origin, delta.normalized,
                delta.magnitude, blockingGeometry, QueryTriggerInteraction.Ignore);
            SetAttacking(visible);
            if (!visible)
            {
                return;
            }

            if (flat.sqrMagnitude > 0.001f)
            {
                Quaternion facing = Quaternion.LookRotation(flat);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing,
                    turnSpeed * Time.deltaTime);
            }

            if (Time.time >= nextAttackAt)
            {
                nextAttackAt = Time.time + cooldown;
                AttackPerformed?.Invoke(cooldown);
                target.TakeDamage(damage);
            }
        }

        private void SetAttacking(bool value)
        {
            if (attacking == value)
            {
                return;
            }

            attacking = value;
            controller.SetAttacking(value);
        }

        private void OnDisable()
        {
            SetAttacking(false);
        }

        public void Initialize(Health playerTarget)
        {
            target = playerTarget;
            nextAttackAt = Time.time;
            SetAttacking(false);
        }

        public void ConfigureDamage(float amount)
        {
            damage = Mathf.Max(0f, amount);
        }
    }
}
