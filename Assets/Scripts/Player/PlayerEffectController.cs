using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public class PlayerEffectController : PlayerController
    {
        [SerializeField] private Animator visualAnimator;

        [Header("Rotation")]
        [SerializeField] private float maxDeckTiltAngle = 15f;

        [Header("Dash")]
        private static readonly int dashSpeedHash = Animator.StringToHash("DashSpeed");
        [SerializeField] private ParticleSystem dashParticle;

        [Header("Speed")]
        [SerializeField] private ParticleSystem speedParticle;
        [SerializeField] private TextMeshProUGUI speedText;
        [SerializeField] private Image valueSlider;
        private bool hasInvokeTresHold;

        protected override void Start()
        {
            base.Start();
            PlayerEvent.OnPlayerJump += JumpEffect;
            // PlayerEvent.OnPlayerLand += JumpEffect;
            PlayerEvent.OnPlayerDash += DashEffect;
            PlayerEvent.OnPlayerTuck += TuckEffect;
            PlayerEvent.OnPlayerSpeedTreshOld += SpeedThresHold;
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

            // Set Treshold 
            if (!hasInvokeTresHold && lActualSpeed >= maxSpeed / 2f)
            {
                PlayerEvent.OnPlayerSpeedTreshOld?.Invoke(true);
                hasInvokeTresHold = true;
            }
            if (hasInvokeTresHold && lActualSpeed < maxSpeed / 2f)
            {
                PlayerEvent.OnPlayerSpeedTreshOld?.Invoke(false);
                hasInvokeTresHold = false;
            }
        }

        private void JumpEffect()
        {
            visualAnimator.Play("KickFlip");
        }

        private void DashEffect(float pDashDirection)
        {
            PlayDashAnimation(pDashDirection);
            dashParticle.Play();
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
            if (!pIsTuck)
            {
                skateVisual.transform.localScale = Vector3.one;
                return;
            }

            // Squash for Tuck
            Vector3 lSquash = new Vector3(1f, 0.5f, 1f);
            skateVisual.transform.localScale = lSquash;
        }

        private void SpeedThresHold(bool pActivate)
        {
            if (pActivate) speedParticle.Play();
            else speedParticle.Stop();
        }
    }
}