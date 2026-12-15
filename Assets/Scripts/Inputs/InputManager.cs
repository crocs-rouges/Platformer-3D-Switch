using UnityEngine;
using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

// Author : Romain Chevalier

namespace Com.IsartDigital.Input
{
    public class InputManager : MonoBehaviour
    {
        [SerializeField] private InputActionAsset baseInputActionMap;
        private const string PLAYER = "Player";

        [Header("Zoom")]
        public static Action<float> OnZoom { get; set; }
        private InputAction zoomInput;

        [Header("Rotation")]
        public static Action<float, float> OnRotateCamera { get; set; }
        public static Action<bool> OnMouseLookStateChange { get; set; }
        private const float MOUSE_SENSITIVITY_MULTIPLIER = 0.1f;
        private InputAction mouseLookCameraInput;
        private bool isMouseLooking;

        [Header("Pause")]
        public static Action OnPauseGame { get; set; }
        private InputAction pauseGame;

        #region Player
        [Header("Player Movement")]
        public static Action<Vector2> OnPlayerMovement { get; set; }
        private InputAction playerMoveInput;

        [Header("Player Jump")]
        public static Action OnPlayerJump { get; set; }
        private InputAction playerJumpInput;

        [Header("Player Tuck")]
        public static Action<bool> OnPlayerTuck { get; set; }
        private InputAction playerTuckInput;
        private bool isTuckPressed;

        [Header("Player Grapple")]
        public static Action<bool> OnPlayerGrapple { get; set; }
        private InputAction playerGrappleInput;
        private bool isGrapplePressed;

        [Header("Player Dash")]
        public static Action<float> OnPlayerDash { get; set; }
        private InputAction playerDashInput;

        [Header("Reset CheckPoint")]
        public static Action OnResetToCheckPoint { get; set; }
        private InputAction resetToCheckPointInput;

        public static Action OnPlayerTwerk { get; set; }
        private InputAction playerTwerkInput;

        #endregion

        #region GetInputs
        private void OnEnable() => EnhancedTouchSupport.Enable();

        protected virtual void Start()
        {
            StartCameraInputs();
            StartPlayerInput();
            StartInput(ref pauseGame, "UI", "Pause");
        }

        private void StartInput(ref InputAction pInputAction, string pMap, string pAction)
        {
            pInputAction = baseInputActionMap.FindActionMap(pMap).FindAction(pAction);
            pInputAction.Enable();
        }

        private void StartPlayerInput()
        {
            StartInput(ref playerMoveInput, PLAYER, "Move");
            StartInput(ref playerJumpInput, PLAYER, "Jump");
            StartInput(ref playerTuckInput, PLAYER, "Tuck");
            StartInput(ref playerGrappleInput, PLAYER, "Grapple");
            StartInput(ref playerDashInput, PLAYER, "Dash");
            StartInput(ref playerTwerkInput, PLAYER, "Twerk");
            StartInput(ref resetToCheckPointInput, PLAYER, "Reset");
        }

        private void StartCameraInputs()
        {
            StartInput(ref mouseLookCameraInput, PLAYER, "Look");
        }
        #endregion
        protected virtual void Update()
        {
            UpdatePauseGame();

            if (Time.timeScale == 0f)
            {
                SetMouseLookingState(false);
                if (isTuckPressed)
                {
                    isTuckPressed = false;
                    OnPlayerTuck?.Invoke(false);
                }
                if (isGrapplePressed)
                {
                    isGrapplePressed = false;
                    OnPlayerGrapple?.Invoke(false);
                }
                return;
            }
            else SetMouseLookingState(true);

            // Camera
            UpdateCameraRotation();

            // Player
            UpdatePlayerMovement();
            UpdatePlayerJump();
            UpdatePlayerTuck();
            UpdatePlayerDash();
            UpdatePlayerGrapple();
            UpdatePlayerTwerk();

            UpdateResetToCheckPoint();
        }
        #region Camera
        /// <summary>
        /// Camera Rotation works with Keyboard and Mouse Look
        /// </summary>
        private void UpdateCameraRotation()
        {
            // Look w Mouse
            Vector2 lLookMouse = mouseLookCameraInput.ReadValue<Vector2>();
            if (lLookMouse == Vector2.zero) return;

            float lMouseInputRotateAxisX = lLookMouse.x * MOUSE_SENSITIVITY_MULTIPLIER;
            float lMouseInputRotateAxisY = lLookMouse.y * MOUSE_SENSITIVITY_MULTIPLIER;

            OnRotateCamera?.Invoke(lMouseInputRotateAxisX, lMouseInputRotateAxisY);
        }

        private void SetMouseLookingState(bool pIsMouseLooking)
        {
            if (isMouseLooking == pIsMouseLooking) return;

            isMouseLooking = pIsMouseLooking;
            Cursor.lockState = isMouseLooking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isMouseLooking;
            OnMouseLookStateChange?.Invoke(isMouseLooking);
        }

        private void UpdateCameraZoom()
        {
            float lZoomValue = zoomInput.ReadValue<float>();
            if (lZoomValue != 0f) OnZoom?.Invoke(lZoomValue);
        }
        #endregion
        #region Pause
        private void UpdatePauseGame()
        {
            if (pauseGame.WasPressedThisFrame())
                OnPauseGame?.Invoke();
        }
        #endregion
        #region Player
        private void UpdatePlayerMovement()
        {
            Vector2 lStickDirection = playerMoveInput.ReadValue<Vector2>();
            OnPlayerMovement?.Invoke(lStickDirection);
        }

        private void UpdatePlayerJump()
        {
            if (playerJumpInput.WasPressedThisFrame())
                OnPlayerJump?.Invoke();
        }

        private void UpdatePlayerTuck()
        {
            bool lIsPressed = playerTuckInput.IsPressed();
            if (lIsPressed == isTuckPressed) return;

            isTuckPressed = lIsPressed;
            OnPlayerTuck?.Invoke(isTuckPressed);
        }

        private void UpdatePlayerGrapple()
        {
            bool lIsPressed = playerGrappleInput.IsPressed();
            if (lIsPressed == isGrapplePressed) return;

            isGrapplePressed = lIsPressed;
            OnPlayerGrapple?.Invoke(isGrapplePressed);
        }

        private void UpdatePlayerDash()
        {
            float lRotateValue = playerDashInput.ReadValue<float>();
            if (playerDashInput.WasPressedThisFrame())
                OnPlayerDash?.Invoke(lRotateValue);
        }

        private void UpdatePlayerTwerk()
        {
            if (playerTwerkInput.WasPressedThisFrame())
                OnPlayerTwerk?.Invoke();
        }

        private void UpdateResetToCheckPoint()
        {
            if (resetToCheckPointInput.WasPressedThisFrame())
                OnResetToCheckPoint?.Invoke();
        }
        #endregion
        private void OnDisable() => EnhancedTouchSupport.Disable();
    }
}