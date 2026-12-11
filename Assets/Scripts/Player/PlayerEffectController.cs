using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class PlayerEffectController : PlayerController
    {
        [Header("Text")]
        [SerializeField] private TextMeshProUGUI speedText;

        [Header("Slider")]
        [SerializeField] private Image valueSlider;

        [Header("Visual")]
        [SerializeField] private float maxDeckTiltAngle = 15f;

        [Header("Animation")]
        [SerializeField] private Animator visualAnimator;
        private static readonly int dashSpeedHash = Animator.StringToHash("DashSpeed");

        protected override void Update()
        {
            base.Update();
            float lActualSpeed = ActualMoveSpeed;

            speedText.text = lActualSpeed.ToString("F1");
            float lValue = Mathf.InverseLerp(0, maxSpeed, lActualSpeed);
            valueSlider.transform.localScale = new Vector3(lValue, 1f, 1f);

            // Send Speed to Camera
            float lSpeedValue = Mathf.InverseLerp(minSpeed, maxSpeed, lActualSpeed);
            CameraController.OnCameraZoomChangeFactor?.Invoke(lSpeedValue);

            // Tilt Deck
            float lTiltAngle = -currentStickDirection.x * lActualSpeed;
            lTiltAngle = Mathf.Clamp(lTiltAngle, -maxDeckTiltAngle, maxDeckTiltAngle);
            deck.transform.localEulerAngles = new Vector3(0, 0, lTiltAngle);
        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();
        }

        protected override void Jump()
        {
            base.Jump();
            visualAnimator.Play("KickFlip");
        }

        protected override void Dash(float pDashDirection)
        {
            base.Dash(pDashDirection);
            PlayDashAnimation(pDashDirection);
        }

        private void PlayDashAnimation(float pDashDirection)
        {
            bool lIsReverse = pDashDirection < 0f;
            float lSpeed = lIsReverse ? -1f : 1f;
            float lStartTime = lIsReverse ? 1f : 0f;

            visualAnimator.SetFloat(dashSpeedHash, lSpeed);
            visualAnimator.Play("Dash", 0, lStartTime);
        }
    }
}