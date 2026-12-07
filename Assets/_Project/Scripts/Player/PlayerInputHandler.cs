using UnityEngine;
using UnityEngine.InputSystem;

namespace SurvivalArena.Player
{
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionMap gameplayMap;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;
        private InputAction jumpAction;
        private InputAction releaseCursorAction;
        private InputAction captureCursorAction;
        private bool jumpRequested;

        public Vector2 Move => IsCursorCaptured ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => IsCursorCaptured ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        public bool IsSprinting => IsCursorCaptured && sprintAction.IsPressed();
        public bool IsCursorCaptured => Cursor.lockState == CursorLockMode.Locked;

        private void OnEnable()
        {
            if (actions == null)
            {
                Debug.LogError("Gameplay input actions are not assigned.", this);
                enabled = false;
                return;
            }

            gameplayMap = actions.FindActionMap("Gameplay", true);
            moveAction = gameplayMap.FindAction("Move", true);
            lookAction = gameplayMap.FindAction("Look", true);
            sprintAction = gameplayMap.FindAction("Sprint", true);
            jumpAction = gameplayMap.FindAction("Jump", true);
            releaseCursorAction = gameplayMap.FindAction("ReleaseCursor", true);
            captureCursorAction = gameplayMap.FindAction("CaptureCursor", true);

            jumpAction.performed += OnJump;
            releaseCursorAction.performed += OnReleaseCursor;
            captureCursorAction.performed += OnCaptureCursor;
            gameplayMap.Enable();
            CaptureCursor();
        }

        private void OnDisable()
        {
            if (gameplayMap != null)
            {
                gameplayMap.Disable();
                jumpAction.performed -= OnJump;
                releaseCursorAction.performed -= OnReleaseCursor;
                captureCursorAction.performed -= OnCaptureCursor;
            }

            jumpRequested = false;
            ReleaseCursor();
        }

        public bool ConsumeJump()
        {
            bool requested = jumpRequested;
            jumpRequested = false;
            return requested;
        }

        private void OnJump(InputAction.CallbackContext context)
        {
            if (IsCursorCaptured)
            {
                jumpRequested = true;
            }
        }

        private void OnReleaseCursor(InputAction.CallbackContext context) => ReleaseCursor();

        private void OnCaptureCursor(InputAction.CallbackContext context)
        {
            if (!IsCursorCaptured)
            {
                CaptureCursor();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseCursor();
            }
        }

        private static void CaptureCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
