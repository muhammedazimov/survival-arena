using SurvivalArena.Combat;
using UnityEngine;

namespace SurvivalArena.Player
{
    [RequireComponent(typeof(Health), typeof(PlayerController), typeof(PlayerCombat))]
    public sealed class PlayerDeathHandler : MonoBehaviour
    {
        private Health health;
        private PlayerController controller;
        private PlayerCombat combat;
        private PlayerInputHandler input;

        private void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            input = GetComponent<PlayerInputHandler>();
        }

        private void OnEnable()
        {
            health.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            health.OnDeath -= HandleDeath;
        }

        private void HandleDeath(Health deadHealth)
        {
            controller.enabled = false;
            combat.enabled = false;
            input.enabled = false;
        }
    }
}
