using System;
using Com.IsartDigital.Input;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.CameraBehaviour
{
    public class CameraRotateAround : MonoBehaviour
    {
        [Header("Target")]
        public static Action<GameObject> OnTargetChange { get; set; }
        [SerializeField] private float targetPosSmoothSpeed = 8f;
        private GameObject currentTarget;
        private Vector3 currentTargetPosition;

        [Header("Zoom")]
        public static Action<float> OnChangeZoom { get; set; }
        [SerializeField] private float minZoom = 5f;
        [SerializeField] private float maxZoom = 30f;
        [SerializeField] private float zoomSensitivity = 0.2f;
        [SerializeField] private float zoomSpeed = 10f;
        [SerializeField] private float zoomSmoothSpeed = 10f;
        private float targetZoom;
        private float currentZoom;

        [Header("Rotation")]
        public float rotationSpeed = 70.0f;
        [SerializeField] private float rotationSmoothSpeed = 12f;
        [SerializeField] private float minPitch = -70f;
        [SerializeField] private float maxPitch = 85f;
        /// <summary>
        /// Horizontal Angle
        /// </summary>
        private float targetYaw;
        /// <summary>
        /// Vertical Angle
        /// </summary>
        private float targetPitch;
        /// <summary>
        /// Move Mouse Left Right
        /// </summary>
        private float mouseInputRotateAxisX;
        /// <summary>
        /// Move Mouse Up Down
        /// </summary>
        private float mouseInputRotateAxisY;

        [Header("Roll")]
        [SerializeField] private float maxRollAngle = 3f;
        [SerializeField] private float rollSpeed = 6f;
        private float currentRoll;

        protected virtual void Start()
        {
            // Initialize Variables
            targetZoom = Mathf.Max(minZoom, maxZoom / 2f);
            currentZoom = targetZoom;

            float lInitialPitch = transform.eulerAngles.x;
            if (lInitialPitch > 180f) lInitialPitch -= 360f;
            targetPitch = Mathf.Clamp(lInitialPitch, minPitch, maxPitch);
            targetYaw = transform.eulerAngles.y;

            InputManager.OnZoom += CameraZoom;
            InputManager.OnRotateCamera += CameraRotation;
            OnChangeZoom += ChangeZoom;
        }

        protected virtual void LateUpdate() => RotateCamera();

        private void CameraRotation(float pValueX, float pValueY)
        {
            mouseInputRotateAxisX = pValueX * rotationSpeed * Time.deltaTime;
            mouseInputRotateAxisY = pValueY * rotationSpeed * Time.deltaTime;
        }

        /// <summary>
        /// Smoothly rotate, zoom, and track the target around its pivot
        /// </summary>
        private void RotateCamera()
        {
            UpdateRotation();
            UpdateZoom();
            UpdateTargetPosition();
            transform.position = currentTargetPosition - (transform.forward * currentZoom);
        }

        private void UpdateRotation()
        {
            float lTargetRoll = 0f;

            if (mouseInputRotateAxisX != 0.0f || mouseInputRotateAxisY != 0.0f)
            {
                targetYaw += mouseInputRotateAxisX;
                targetPitch = Mathf.Clamp(targetPitch - mouseInputRotateAxisY, minPitch, maxPitch);
                lTargetRoll = Mathf.Clamp(mouseInputRotateAxisX * rollSpeed, -maxRollAngle, maxRollAngle);

                mouseInputRotateAxisX = 0f;
                mouseInputRotateAxisY = 0f;
            }

            currentRoll = Mathf.Lerp(currentRoll, lTargetRoll, GetSmoothFactor(rollSpeed));

            Quaternion lTargetRotation = Quaternion.Euler(targetPitch, targetYaw, currentRoll);
            transform.rotation = Quaternion.Slerp(transform.rotation, lTargetRotation, GetSmoothFactor(rotationSmoothSpeed));
        }

        private void UpdateZoom() => currentZoom = Mathf.Lerp(currentZoom, targetZoom, GetSmoothFactor(zoomSmoothSpeed));

        private void UpdateTargetPosition() => currentTargetPosition = Vector3.Lerp(currentTargetPosition, currentTarget.transform.position, GetSmoothFactor(targetPosSmoothSpeed));

        private static float GetSmoothFactor(float pSpeed) => 1f - Mathf.Exp(-Mathf.Max(0f, pSpeed) * Time.deltaTime);

        private void CameraZoom(float pZoom)
        {
            if (pZoom == 0f) return;
            float lNewZoomValue = targetZoom - pZoom * zoomSensitivity * Time.deltaTime * zoomSpeed;
            targetZoom = Mathf.Clamp(lNewZoomValue, minZoom, maxZoom);
        }
        private void ChangeTarget(GameObject pTarget) => currentTarget = pTarget;

        private void ChangeZoom(float pZoomLevel) => targetZoom = Mathf.Clamp(pZoomLevel, minZoom, maxZoom);

        private void OnDestroy()
        {
            InputManager.OnZoom -= CameraZoom;
            InputManager.OnRotateCamera -= CameraRotation;
            OnChangeZoom -= ChangeZoom;
        }
    }
}