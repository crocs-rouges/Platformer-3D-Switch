using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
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

        protected override void Start()
        {
            base.Start();
            PlayerEvent.OnPlayerJump += JumpEffect;
            // PlayerEvent.OnPlayerLand += JumpEffect;
            PlayerEvent.OnPlayerDash += DashEffect;
            PlayerEvent.OnPlayerTuck += TuckEffect;
        }

        private void Update()
        {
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

        private void JumpEffect()
        {
            visualAnimator.Play("KickFlip");
        }

        private void DashEffect(float pDashDirection)
        {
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

        private void TuckEffect(bool pIsTuck)
        {

        }
    }
}