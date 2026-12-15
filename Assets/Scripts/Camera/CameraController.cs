using UnityEngine;
using System;
using Unity.Cinemachine;
using Com.IsartDigital.Utils;
using Com.IsartDigital.Input;
using Com.IsartDigital.player;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineOrbitalFollow cinemachineOrbitalFollow;
        [SerializeField] private CinemachineOrbitalFollow cinemachineTuckCamera;
        [SerializeField] private CinemachineSplineDolly cinemachinedollyCamera;
        private CinemachineCamera orbitalCamera;
        private CinemachineCamera tuckCamera;

        public static Action<Transform> OnCameraChangeTarget { get; set; }
        #region Zoom
        /// <summary>
        /// Value between 0 & 1 
        /// </summary>
        public static Action<float> OnCameraZoomChangeFactor { get; set; }
        [SerializeField] private float zoomSmoothFactor = 6f;
        [SerializeField] private float minZoom = 2f;
        [SerializeField] private float maxZoom = 15f;
        private float currentZoom = 8f;
        private float targetZoom = 8f;

        [Header("FOV")]
        [SerializeField] private float fovSmoothFactor = 6f;
        [SerializeField] private float minFov = 60f;
        [SerializeField] private float maxFov = 120f;
        private float currentFOV;
        private float targetFOV;

        #endregion
        private void Start()
        {
            if (cinemachineOrbitalFollow != null)
                orbitalCamera = cinemachineOrbitalFollow.GetComponent<CinemachineCamera>();
            if (cinemachineTuckCamera != null)
                tuckCamera = cinemachineTuckCamera.GetComponent<CinemachineCamera>();

            OnCameraChangeTarget += ChangeCameraTarget;
            OnCameraZoomChangeFactor += ChangeZoom;
            PlayerEvent.OnPlayerTuck += ChangeCamera;
            GameManager.OnWin += WinCameraChange;

            targetFOV = minFov;
            currentFOV = targetFOV;
        }

        private void OnDestroy()
        {
            OnCameraChangeTarget -= ChangeCameraTarget;
            OnCameraZoomChangeFactor -= ChangeZoom;
            PlayerEvent.OnPlayerTuck -= ChangeCamera;
        }

        protected virtual void Update()
        {
            if (cinemachineOrbitalFollow != null)
            {
                targetZoom = Math.Clamp(targetZoom, minZoom, maxZoom);
                currentZoom = Mathf.Lerp(currentZoom, targetZoom, UsefulValues.GetSmoothFactor(zoomSmoothFactor));
                cinemachineOrbitalFollow.Radius = currentZoom;
            }

            if (orbitalCamera != null)
            {
                targetFOV = Math.Clamp(targetFOV, minFov, maxFov);
                currentFOV = Mathf.Lerp(currentFOV, targetFOV, UsefulValues.GetSmoothFactor(fovSmoothFactor));
                orbitalCamera.Lens.FieldOfView = currentFOV;
            }
        }

        private void ChangeZoom(float pValue)
        {
            float lClampedValue = Mathf.Clamp01(pValue);
            targetZoom = Mathf.Lerp(minZoom, maxZoom, lClampedValue);
            targetFOV = Mathf.Lerp(minFov, maxFov, lClampedValue);
        }

        private void ChangeCameraTarget(Transform pTarget)
        {
            if (orbitalCamera == null && cinemachineOrbitalFollow != null)
                orbitalCamera = cinemachineOrbitalFollow.GetComponent<CinemachineCamera>();
            if (tuckCamera == null && cinemachineTuckCamera != null)
                tuckCamera = cinemachineTuckCamera.GetComponent<CinemachineCamera>();

            if (orbitalCamera != null)
                orbitalCamera.Target.TrackingTarget = pTarget;
            if (tuckCamera != null)
                tuckCamera.Target.TrackingTarget = pTarget;
        }

        private void ChangeCamera(bool pIsTuck)
        {
            if (cinemachineOrbitalFollow == null || cinemachineTuckCamera == null) return;

            CinemachineOrbitalFollow lSourceCamera = pIsTuck ? cinemachineOrbitalFollow : cinemachineTuckCamera;
            CinemachineOrbitalFollow lTargetCamera = pIsTuck ? cinemachineTuckCamera : cinemachineOrbitalFollow;

            lTargetCamera.HorizontalAxis.Value = lSourceCamera.HorizontalAxis.Value;
            lTargetCamera.VerticalAxis.Value = lSourceCamera.VerticalAxis.Value;

            // cinemachineOrbitalFollow.gameObject.SetActive(!pIsTuck);
            // cinemachineTuckCamera.gameObject.SetActive(pIsTuck);
        }

        private void WinCameraChange()
        {
            cinemachineOrbitalFollow.gameObject.SetActive(false);
            cinemachinedollyCamera.gameObject.SetActive(true);
        }
    }
}