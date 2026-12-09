using UnityEngine;
using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using UnityEngine.InputSystem.Utilities;

// Author : Romain Chevalier

namespace Com.IsartDigital.Input
{
    public class InputManager : MonoBehaviour
    {
        [SerializeField] private InputActionAsset baseInputActionMap;
        private const string CAMERA = "Camera";

        [Header("Zoom")]
        public static Action<float> OnZoom { get; set; }
        private InputAction zoomInput;

        [Header("Rotation")]
        public static Action<float, float> OnRotateCamera { get; set; }
        public static Action<bool> OnMouseLookStateChange { get; set; }
        private const float MOUSE_SENSITIVITY_MULTIPLIER = 0.1f;
        private InputAction rotateCameraInput;
        private InputAction mouseLookCameraInput;
        private bool isMouseLooking;

        [Header("Pause")]
        public static Action OnPauseGame { get; set; }
        private InputAction pauseGame;

        #region GetInputs
        private void OnEnable() => EnhancedTouchSupport.Enable();

        protected virtual void Start()
        {
            StartInput(ref pauseGame, "UI", "Pause");
            StartCameraInputs();
        }

        private void StartInput(ref InputAction pInputAction, string pMap, string pAction)
        {
            pInputAction = baseInputActionMap.FindActionMap(pMap).FindAction(pAction);
            pInputAction.Enable();
        }

        private void StartCameraInputs()
        {
            StartInput(ref rotateCameraInput, CAMERA, "Rotate");
            StartInput(ref mouseLookCameraInput, CAMERA, "Mouse Look");
        }
        #endregion
        protected virtual void LateUpdate()
        {
            UpdatePauseGame();

            if (Time.timeScale == 0f)
            {
                SetMouseLookingState(false);
                return;
            }
            UpdateCameraRotation();
        }
        #region Camera
        /// <summary>
        /// Camera Rotation works with Keyboard and Mouse Look
        /// </summary>
        private void UpdateCameraRotation()
        {
            bool lIsPinching = Touch.activeTouches.Count >= 2;
            if (lIsPinching) return;

            // Rotate w Keyboard
            Vector2 lLookKeyboard = -rotateCameraInput.ReadValue<Vector2>();

            float lMouseInputRotateAxisX = lLookKeyboard.x;
            float lMouseInputRotateAxisY = lLookKeyboard.y;

            // Look w Mouse
            Vector2 lLookMouse = mouseLookCameraInput.ReadValue<Vector2>();
            bool lIsMouseLooking = lLookMouse != Vector2.zero;
            if (lIsMouseLooking)
            {
                lMouseInputRotateAxisX = lLookMouse.x * MOUSE_SENSITIVITY_MULTIPLIER;
                lMouseInputRotateAxisY = lLookMouse.y * MOUSE_SENSITIVITY_MULTIPLIER;
            }

            SetMouseLookingState(lIsMouseLooking);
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
        private void OnDisable() => EnhancedTouchSupport.Disable();
    }
}