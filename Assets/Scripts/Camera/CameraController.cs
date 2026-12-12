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
            OnCameraChangeTarget += ChangeCameraTarget;
            OnCameraZoomChangeFactor += ChangeZoom;
            PlayerEvent.OnPlayerTuck += ChangeCamera;

            targetFOV = minFov;
            currentFOV = targetFOV;
        }

        protected virtual void Update()
        {
            targetZoom = Math.Clamp(targetZoom, minZoom, maxZoom);
            currentZoom = Mathf.Lerp(currentZoom, targetZoom, UsefulValues.GetSmoothFactor(zoomSmoothFactor));
            cinemachineOrbitalFollow.Radius = currentZoom;

            targetFOV = Math.Clamp(targetFOV, minFov, maxFov);
            currentFOV = Mathf.Lerp(currentFOV, targetFOV, UsefulValues.GetSmoothFactor(fovSmoothFactor));
            cinemachineOrbitalFollow.GetComponent<CinemachineCamera>().Lens.FieldOfView = currentFOV;
        }

        private void ChangeZoom(float pValue)
        {
            targetZoom = Mathf.Lerp(minZoom, maxZoom, pValue);
        }

        private void ChangeCameraTarget(Transform pTarget)
        {
            Debug.Log($"Change Camera Target");
            cinemachineOrbitalFollow.GetComponent<CinemachineCamera>().Target.TrackingTarget = pTarget;
            cinemachineTuckCamera.GetComponent<CinemachineCamera>().Target.TrackingTarget = pTarget;
        }

        private void ChangeCamera(bool pIsTuck)
        {
            CinemachineOrbitalFollow lSourceCamera = pIsTuck ? cinemachineOrbitalFollow : cinemachineTuckCamera;
            CinemachineOrbitalFollow lTargetCamera = pIsTuck ? cinemachineTuckCamera : cinemachineOrbitalFollow;

            lTargetCamera.HorizontalAxis.Value = lSourceCamera.HorizontalAxis.Value;
            lTargetCamera.VerticalAxis.Value = lSourceCamera.VerticalAxis.Value;

            // cinemachineOrbitalFollow.gameObject.SetActive(!pIsTuck);
            // cinemachineTuckCamera.gameObject.SetActive(pIsTuck);
        }
    }
}