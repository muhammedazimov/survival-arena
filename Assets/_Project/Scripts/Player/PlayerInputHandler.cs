using System;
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
        private InputAction attackAction;
        private bool gameplayBlocked;
        public event Action PauseRequested;
        private bool jumpRequested;
        private bool attackRequested;
        private int cursorCapturedFrame = -1;
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void ArenaPointerCapture(int enabled);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern int ArenaPointerIsLocked();
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void ArenaPointerRelease();
#endif

        public Vector2 Move => !gameplayBlocked && IsCursorCaptured ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => !gameplayBlocked && IsCursorCaptured ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        public bool IsSprinting => !gameplayBlocked && IsCursorCaptured && sprintAction.IsPressed();
        public bool IsCursorCaptured => PointerCaptured;

        public static bool PointerCaptured
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return ArenaPointerIsLocked() != 0;
#else
                return Cursor.lockState == CursorLockMode.Locked;
#endif
            }
        }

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
            attackAction = gameplayMap.FindAction("Attack", true);

            jumpAction.performed += OnJump;
            releaseCursorAction.performed += OnReleaseCursor;
            captureCursorAction.performed += OnCaptureCursor;
            attackAction.performed += OnAttack;
            gameplayMap.Enable();
#if UNITY_WEBGL && !UNITY_EDITOR
            ReleaseCursor();
            ArenaPointerCapture(1);
#else
            CaptureCursor();
#endif
        }

        private void OnDisable()
        {
            if (gameplayMap != null)
            {
                gameplayMap.Disable();
                jumpAction.performed -= OnJump;
                releaseCursorAction.performed -= OnReleaseCursor;
                captureCursorAction.performed -= OnCaptureCursor;
                attackAction.performed -= OnAttack;
            }

            jumpRequested = false;
            attackRequested = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            ArenaPointerCapture(0);
#endif
            ReleaseCursor();
        }

        public bool ConsumeJump()
        {
            bool requested = jumpRequested;
            jumpRequested = false;
            return requested;
        }

        public bool ConsumeAttack()
        {
            bool requested = !gameplayBlocked && attackRequested && IsCursorCaptured && cursorCapturedFrame != Time.frameCount;
            attackRequested = false;
            return requested;
        }

        public void ClearBufferedActions()
        {
            jumpRequested = false;
            attackRequested = false;
        }

        private void OnJump(InputAction.CallbackContext context)
        {
            if (!gameplayBlocked && IsCursorCaptured)
            {
                jumpRequested = true;
            }
        }

        private void OnReleaseCursor(InputAction.CallbackContext context)
        {
            if (PauseRequested != null) PauseRequested.Invoke();
            else ReleaseCursor();
        }

        public void SetGameplayBlocked(bool blocked)
        {
            gameplayBlocked = blocked;
            ClearBufferedActions();
#if UNITY_WEBGL && !UNITY_EDITOR
            ArenaPointerCapture(blocked ? 0 : 1);
#endif
            if (blocked) ReleaseCursor();
            else
            {
                cursorCapturedFrame = Time.frameCount;
#if !UNITY_WEBGL || UNITY_EDITOR
                CaptureCursor();
#endif
            }
        }

        private void OnCaptureCursor(InputAction.CallbackContext context)
        {
            if (!gameplayBlocked && !IsCursorCaptured)
            {
                cursorCapturedFrame = Time.frameCount;
                attackRequested = false;
#if !UNITY_WEBGL || UNITY_EDITOR
                CaptureCursor();
#endif
            }
        }

        private void OnAttack(InputAction.CallbackContext context)
        {
            if (!gameplayBlocked && IsCursorCaptured && cursorCapturedFrame != Time.frameCount)
            {
                attackRequested = true;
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
 #if UNITY_WEBGL && !UNITY_EDITOR
            ArenaPointerRelease();
#else
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#endif
        }
    }
}
