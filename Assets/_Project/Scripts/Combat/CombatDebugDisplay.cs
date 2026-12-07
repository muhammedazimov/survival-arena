using SurvivalArena.Enemies;
using UnityEngine;

namespace SurvivalArena.Combat
{
    [RequireComponent(typeof(Health))]
    public sealed class CombatDebugDisplay : MonoBehaviour
    {
        private Health playerHealth;
        private Health[] enemyHealth;

        private void Start()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                return;
            }

            playerHealth = GetComponent<Health>();
            EnemyDeathHandler[] enemies = FindObjectsByType<EnemyDeathHandler>();
            enemyHealth = new Health[enemies.Length];
            for (int i = 0; i < enemies.Length; i++)
            {
                enemyHealth[i] = enemies[i].GetComponent<Health>();
            }
        }

        private void OnGUI()
        {
            if (playerHealth == null || enemyHealth == null)
            {
                return;
            }

            GUI.Label(new Rect(16f, 16f, 280f, 24f),
                $"Player: {playerHealth.CurrentHealth:0}/{playerHealth.MaximumHealth:0}");
            for (int i = 0; i < enemyHealth.Length; i++)
            {
                Health enemy = enemyHealth[i];
                GUI.Label(new Rect(16f, 42f + i * 24f, 280f, 24f),
                    enemy != null ? $"{enemy.name}: {enemy.CurrentHealth:0}/{enemy.MaximumHealth:0}"
                        : $"Grunt {i + 1}: defeated");
            }

            if (!playerHealth.IsAlive)
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 90f, Screen.height * 0.5f - 12f,
                    240f, 40f), "PLAYER DEFEATED");
            }
        }
    }
}
