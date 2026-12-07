using UnityEngine;

namespace SurvivalArena.Player
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputHandler))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField, Min(0f)] private float walkSpeed = 5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 8f;
        [SerializeField, Min(0f)] private float jumpHeight = 1.5f;
        [SerializeField] private float gravity = -20f;

        private CharacterController characterController;
        private PlayerInputHandler input;
        private float verticalVelocity;
        private ThirdPersonCamera aimCamera;

        public Vector3 AimForward
        {
            get
            {
                if (aimCamera != null) return aimCamera.AimForward;
                Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
                forward.y = 0f;
                return forward.sqrMagnitude > 0.0001f ? forward.normalized : transform.forward;
            }
        }

        public void FaceAim()
        {
            transform.rotation = Quaternion.LookRotation(AimForward, Vector3.up);
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputHandler>();

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
            if (cameraTransform != null) aimCamera = cameraTransform.GetComponent<ThirdPersonCamera>();
        }

        private void Update()
        {
            if (cameraTransform == null || !input.isActiveAndEnabled)
            {
                return;
            }

            bool grounded = characterController.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (input.ConsumeJump() && grounded)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            Vector2 moveInput = Vector2.ClampMagnitude(input.Move, 1f);
            Vector3 forward = AimForward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = right * moveInput.x + forward * moveInput.y;

            // Face the camera heading, never the movement vector. Backpedal and strafe
            // without changing the direction of melee attacks.
            if (input.IsCursorCaptured) FaceAim();

            float speed = input.IsSprinting ? sprintSpeed : walkSpeed;
            verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = direction * speed + Vector3.up * verticalVelocity;
            CollisionFlags collisions = characterController.Move(velocity * Time.deltaTime);

            if ((collisions & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            else if ((collisions & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }
        }
    }
}
