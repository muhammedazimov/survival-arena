using SurvivalArena.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace SurvivalArena.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health), typeof(EnemyCombat), typeof(NavMeshAgent))]
    public sealed class EnemyAnimationController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Min(0.01f)] private float attackClipDuration = 1f;
        private Health health;
        private EnemyCombat combat;
        private NavMeshAgent agent;
        private bool dead;
        private float actionUntil;
        private int current;
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
        private static readonly int Attack = Animator.StringToHash("Base Layer.Attack");
        private static readonly int Hit = Animator.StringToHash("Base Layer.Hit");
        private static readonly int Death = Animator.StringToHash("Base Layer.Death");
        private static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");

        private void Awake()
        {
            health = GetComponent<Health>();
            combat = GetComponent<EnemyCombat>();
            agent = GetComponent<NavMeshAgent>();
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError("Skeleton animator is missing.", this);
                enabled = false;
                return;
            }
            animator.applyRootMotion = false;
        }

        private void OnEnable()
        {
            combat.AttackPerformed += OnAttack;
            health.OnHealthChanged += OnHealthChanged;
            health.OnDeath += OnDeath;
        }

        private void OnDisable()
        {
            if (combat != null) combat.AttackPerformed -= OnAttack;
            if (health != null)
            {
                health.OnHealthChanged -= OnHealthChanged;
                health.OnDeath -= OnDeath;
            }
        }

        private void LateUpdate()
        {
            if (dead || Time.timeScale == 0f || Time.time < actionUntil) return;
            bool moving = agent.enabled && agent.isOnNavMesh &&
                agent.velocity.sqrMagnitude > 0.04f;
            Play(moving ? Walk : Idle);
        }

        private void OnAttack(float cooldown)
        {
            if (dead) return;
            float duration = Mathf.Min(attackClipDuration, cooldown);
            actionUntil = Time.time + duration;
            animator.SetFloat(AttackSpeed, attackClipDuration / Mathf.Max(0.01f, duration));
            Play(Attack, true);
        }

        private void OnHealthChanged(float previous, float value)
        {
            if (dead || value <= 0f || value >= previous || Time.time < actionUntil) return;
            actionUntil = Time.time + 0.22f;
            Play(Hit, true);
        }

        private void OnDeath(Health source)
        {
            dead = true;
            Play(Death, true);
        }

        private void Play(int state, bool restart = false)
        {
            if (!restart && current == state) return;
            current = state;
            animator.CrossFadeInFixedTime(state, 0.06f, 0, 0f);
        }
    }
}
