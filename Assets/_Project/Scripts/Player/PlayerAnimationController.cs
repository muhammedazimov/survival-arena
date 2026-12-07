using SurvivalArena.Combat;
using UnityEngine;

namespace SurvivalArena.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(PlayerCombat))]
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        private CharacterController motor;
        private Health health;
        private PlayerCombat combat;
        private int current;
        private bool dead;
        private bool wasGrounded;
        private float actionUntil;
        private float airborneAt;
        private float landUntil;

        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
        private static readonly int Run = Animator.StringToHash("Base Layer.Run");
        private static readonly int JumpStart = Animator.StringToHash("Base Layer.JumpStart");
        private static readonly int JumpAir = Animator.StringToHash("Base Layer.JumpAir");
        private static readonly int JumpLand = Animator.StringToHash("Base Layer.JumpLand");
        private static readonly int Attack = Animator.StringToHash("Base Layer.Attack");
        private static readonly int Hit = Animator.StringToHash("Base Layer.Hit");
        private static readonly int Death = Animator.StringToHash("Base Layer.Death");

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            combat = GetComponent<PlayerCombat>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                Debug.LogError("Knight animator is missing.", this);
                enabled = false;
                return;
            }
            animator.applyRootMotion = false;
            wasGrounded = motor.isGrounded;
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
            if (dead || Time.timeScale == 0f) return;
            bool grounded = motor.isGrounded;
            if (!grounded && wasGrounded) airborneAt = Time.time;
            if (grounded && !wasGrounded) landUntil = Time.time + 0.14f;
            wasGrounded = grounded;
            if (Time.time < actionUntil) return;

            animator.speed = 1f;
            if (!grounded)
            {
                Play(Time.time - airborneAt < 0.16f ? JumpStart : JumpAir);
                return;
            }

            Vector3 velocity = motor.velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            if (Time.time < landUntil && speed < 0.3f) Play(JumpLand);
            else Play(speed < 0.15f ? Idle : speed < 6.5f ? Walk : Run);
        }

        private void OnAttack(float cooldown)
        {
            if (dead) return;
            actionUntil = Time.time + cooldown;
            animator.speed = 1f;
            animator.SetFloat("AttackSpeed", AttackDuration() / Mathf.Max(0.01f, cooldown));
            Play(Attack, true);
        }

        private float AttackDuration()
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == "Knight_Attack") return clip.length;
            return 0.5f;
        }

        private void OnHealthChanged(float previous, float currentHealth)
        {
            if (dead || currentHealth <= 0f || currentHealth >= previous || Time.time < actionUntil) return;
            actionUntil = Time.time + 0.22f;
            animator.speed = 1f;
            Play(Hit, true);
        }

        private void OnDeath(Health source)
        {
            dead = true;
            animator.speed = 1f;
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
