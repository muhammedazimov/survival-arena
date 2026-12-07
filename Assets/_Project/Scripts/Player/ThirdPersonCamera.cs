using UnityEngine;

namespace SurvivalArena.Player
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField, Min(0f)] private float sensitivity = 0.12f;
        [SerializeField, Min(0.5f)] private float distance = 5f;
        [SerializeField] private float targetHeight = 1.5f;
        [SerializeField, Range(-89f, 89f)] private float minPitch = -30f;
        [SerializeField, Range(-89f, 89f)] private float maxPitch = 70f;
        [SerializeField, Min(0f)] private float followSmoothTime = 0.06f;
        [SerializeField] private LayerMask collisionMask = 1;
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.25f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.1f;

        private Vector3 smoothedPivot;
        private Vector3 pivotVelocity;
        private float yaw;
        private float pitch;
        private bool initialized;
        private float shakeUntil;
        private float shakeDuration;
        private float shakeMagnitude;

        public void PlayHitShake(float magnitude, float duration)
        {
            if (duration <= 0f) return;
            shakeMagnitude = Mathf.Clamp(magnitude, 0f, 1.5f);
            shakeDuration = duration;
            shakeUntil = Time.time + duration;
        }

        // Unshaken horizontal aim is shared by movement and melee.
        public Vector3 AimForward => Quaternion.Euler(0f, initialized ? yaw : transform.eulerAngles.y, 0f) * Vector3.forward;

        private void Update()
        {
            if (target == null) return;
            if (!initialized)
            {
                smoothedPivot = target.position + Vector3.up * targetHeight;
                yaw = transform.eulerAngles.y;
                pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, transform.eulerAngles.x), minPitch, maxPitch);
                initialized = true;
            }

            Vector2 look = input != null && input.isActiveAndEnabled ? input.Look : Vector2.zero;
            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (target == null || !initialized) return;
            Vector3 targetPivot = target.position + Vector3.up * targetHeight;
            smoothedPivot = Vector3.SmoothDamp(smoothedPivot, targetPivot,
                ref pivotVelocity, followSmoothTime);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backward = -(rotation * Vector3.forward);
            float cameraDistance = distance;

            if (Physics.SphereCast(smoothedPivot, collisionRadius, backward,
                    out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                cameraDistance = Mathf.Max(0f, hit.distance - collisionPadding);
            }

            // Rotation-only shake preserves the collision-tested camera position.
            Quaternion displayRotation = rotation;
            if (Time.time < shakeUntil)
            {
                float fade = Mathf.Clamp01((shakeUntil - Time.time) / shakeDuration);
                float phase = Time.time * 75f;
                displayRotation *= Quaternion.Euler(Mathf.Sin(phase) * shakeMagnitude * fade,
                    Mathf.Cos(phase * 1.3f) * shakeMagnitude * fade, 0f);
            }
            transform.SetPositionAndRotation(smoothedPivot + backward * cameraDistance, displayRotation);
        }
    }
}
