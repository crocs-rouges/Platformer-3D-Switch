using UnityEngine;
using System;
using Unity.Cinemachine;
using Com.IsartDigital.Utils;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private CinemachineOrbitalFollow cinemachineOrbitalFollow;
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

        #endregion
        private void Start()
        {
            OnCameraZoomChangeFactor += ChangeZoom;
        }

        protected virtual void Update()
        {
            targetZoom = Math.Clamp(targetZoom, minZoom, maxZoom);
            currentZoom = Mathf.Lerp(currentZoom, targetZoom, UsefulValues.GetSmoothFactor(zoomSmoothFactor));
            cinemachineOrbitalFollow.Radius = currentZoom;
        }

        private void ChangeZoom(float pValue)
        {
            targetZoom = Mathf.Lerp(minZoom, maxZoom, pValue);
        }
    }
}