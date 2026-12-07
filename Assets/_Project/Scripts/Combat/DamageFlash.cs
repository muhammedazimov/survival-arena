using UnityEngine;

namespace SurvivalArena.Combat
{
    [RequireComponent(typeof(Health))]
    public sealed class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField, Min(0f)] private float duration = 0.12f;

        private Health health;
        private MaterialPropertyBlock originalBlock;
        private MaterialPropertyBlock flashBlock;
        private float restoreAt;
        private bool flashing;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }

            if (targetRenderer != null)
            {
                originalBlock = new MaterialPropertyBlock();
                flashBlock = new MaterialPropertyBlock();
                targetRenderer.GetPropertyBlock(originalBlock);
                targetRenderer.GetPropertyBlock(flashBlock);
                flashBlock.SetColor("_BaseColor", flashColor);
            }
        }

        private void OnEnable()
        {
            health.OnHealthChanged += HandleHealthChanged;
        }

        private void OnDisable()
        {
            health.OnHealthChanged -= HandleHealthChanged;
            Restore();
        }

        private void HandleHealthChanged(float previous, float current)
        {
            if (current >= previous || targetRenderer == null)
            {
                return;
            }

            targetRenderer.SetPropertyBlock(flashBlock);
            restoreAt = Time.time + duration;
            flashing = true;
        }

        private void Update()
        {
            if (flashing && Time.time >= restoreAt)
            {
                Restore();
            }
        }

        private void Restore()
        {
            if (!flashing || targetRenderer == null)
            {
                return;
            }

            targetRenderer.SetPropertyBlock(originalBlock);
            flashing = false;
        }
    }
}
