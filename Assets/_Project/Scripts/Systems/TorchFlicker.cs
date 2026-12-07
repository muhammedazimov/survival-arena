using UnityEngine;

namespace SurvivalArena.Systems
{
    [RequireComponent(typeof(Light))]
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float variation = 0.18f;
        [SerializeField, Min(0f)] private float frequency = 5f;
        private Light flame;
        private float baseline;
        private float phase;

        private void Awake()
        {
            flame = GetComponent<Light>();
            baseline = flame.intensity;
            phase = transform.position.x * 0.73f + transform.position.z * 1.37f;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(phase, Time.time * frequency) * 2f - 1f;
            flame.intensity = baseline * Mathf.Max(0f, 1f + noise * variation);
        }

        private void OnDisable()
        {
            if (flame != null) flame.intensity = baseline;
        }
    }
}
