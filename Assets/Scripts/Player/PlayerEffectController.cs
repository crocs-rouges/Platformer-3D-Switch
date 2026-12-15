using Com.IsartDigital.Input;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public class PlayerEffectController : PlayerController
    {
        [SerializeField] private Animator visualAnimator;
        [SerializeField] private GameObject classicSkate;
        [SerializeField] private Animator skateRigAnimator;
        private bool isTwerking;
        private bool hasEnteredTwerkState;

        [Header("Rotation")]
        [SerializeField] private float maxDeckTiltAngle = 15f;
        [SerializeField] private float deckTiltSmoothSpeed = 12f;
        private Quaternion deckBaseLocalRotation = Quaternion.identity;
        private float currentDeckTilt;

        [Header("Dash")]
        private static readonly int dashSpeedHash = Animator.StringToHash("DashSpeed");
        [SerializeField] private ParticleSystem dashParticle;

        [Header("Speed")]
        [SerializeField] private ParticleSystem speedParticle;
        private bool hasInvokeTresHold;

        [Header("Tuck")]
        [SerializeField] private Material outlineMat;
        [SerializeField] private float outlineThickness = 4f;
        [SerializeField] private Color outlineColorGreen = Color.green;
        [SerializeField] private Color outlineColorRed = Color.red;
        [SerializeField] private float flatGroundMaxAngle = 5f;
        [SerializeField] private float colorTransitionSpeed = 10f;
        private static readonly int outlineThicknessID = Shader.PropertyToID("_OutlineWidth");
        private static readonly int outlineColorID = Shader.PropertyToID("_OutlineColor");
        private Color targetOutlineColor;
        private Color currentOutlineColor;

        [Header("Grapple")]
        [SerializeField] private LineRenderer grappleLine;
        [SerializeField] private Color grappleBaseColor = Color.white;
        [SerializeField] private Color grappleChargedColor = Color.yellow;

        protected override void Start()
        {
            base.Start();
            if (deck != null) deckBaseLocalRotation = deck.transform.localRotation;

            if (skateRigAnimator == null && skateVisual != null)
            {
                foreach (Animator lAnimator in skateVisual.GetComponentsInChildren<Animator>(true))
                {
                    if (lAnimator != visualAnimator && lAnimator.avatar != null && lAnimator.avatar.isHuman)
                    {
                        skateRigAnimator = lAnimator;
                        break;
                    }
                }
            }

            if (classicSkate == null && deck != null)
                classicSkate = deck.transform.parent != null ? deck.transform.parent.gameObject : deck;

            if (classicSkate != null)
                classicSkate.SetActive(true);
            if (skateRigAnimator != null)
                skateRigAnimator.gameObject.SetActive(false);

            PlayerEvent.OnPlayerJump += JumpEffect;
            // PlayerEvent.OnPlayerLand += JumpEffect;
            PlayerEvent.OnPlayerDash += DashEffect;
            PlayerEvent.OnPlayerTuck += TuckEffect;
            PlayerEvent.OnPlayerSpeedTreshOld += SpeedThresHold;
            InputManager.OnPlayerTwerk += TwerkEffect;

            currentOutlineColor = outlineColorGreen;
            targetOutlineColor = outlineColorGreen;
            if (outlineMat != null)
            {
                outlineMat.SetFloat(outlineThicknessID, 0f);
                outlineMat.SetColor(outlineColorID, currentOutlineColor);
            }

            if (grappleLine != null)
            {
                grappleLine.positionCount = 2;
                grappleLine.enabled = false;
            }
        }

        private void Update()
        {
            float lActualSpeed = ActualMoveSpeed;

            // Send Speed to Camera
            float lSpeedValue = Mathf.InverseLerp(minSpeed, maxSpeed, lActualSpeed);
            CameraController.OnCameraZoomChangeFactor?.Invoke(lSpeedValue);

            // Tilt Deck smoothly while preserving its base local rotation
            if (deck != null)
            {
                float lSpeedFactor = Mathf.Clamp01(lActualSpeed / Mathf.Max(1f, minSpeed * 3f));
                float lTargetTiltAngle = Mathf.Clamp(
                    -currentStickDirection.x * maxDeckTiltAngle * lSpeedFactor,
                    -maxDeckTiltAngle,
                    maxDeckTiltAngle
                );
                currentDeckTilt = Mathf.Lerp(currentDeckTilt, lTargetTiltAngle, Time.deltaTime * deckTiltSmoothSpeed);
                deck.transform.localRotation = deckBaseLocalRotation * Quaternion.Euler(0f, 0f, currentDeckTilt);
            }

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

            // Update Outline based on Tuck & Ground Normal
            UpdateTuckOutline();
            UpdateDashAnimationExit();
            UpdateTwerkAnimationExit();
        }

        protected override void LateUpdate()
        {
            Quaternion lAnimRotation = Quaternion.identity;
            if (skateVisual != null && visualAnimator != null && visualAnimator.isActiveAndEnabled)
            {
                AnimatorStateInfo lStateInfo = visualAnimator.GetCurrentAnimatorStateInfo(0);
                if (!lStateInfo.IsName("Idle") || visualAnimator.IsInTransition(0))
                    lAnimRotation = skateVisual.transform.localRotation;
            }

            ApplySkateVisualRotation(lAnimRotation);
            UpdateGrappleLine();
        }

        private void UpdateGrappleLine()
        {
            if (grappleLine == null) return;

            grappleLine.enabled = isGrappling;
            if (!isGrappling) return;

            grappleLine.positionCount = 2;
            grappleLine.SetPosition(0, transform.position);
            grappleLine.SetPosition(1, grapplePosition);

            Color lLineColor = Color.Lerp(grappleBaseColor, grappleChargedColor, grappleChargeRatio);
            grappleLine.startColor = lLineColor;
            grappleLine.endColor = lLineColor;
        }

        private void UpdateDashAnimationExit()
        {
            if (visualAnimator == null || !visualAnimator.isActiveAndEnabled) return;
            if (visualAnimator.IsInTransition(0)) return;

            AnimatorStateInfo lStateInfo = visualAnimator.GetCurrentAnimatorStateInfo(0);
            if (!lStateInfo.IsName("Dash")) return;

            bool lIsReverse = visualAnimator.GetFloat(dashSpeedHash) < 0f;
            if ((!lIsReverse && lStateInfo.normalizedTime >= 1f)
                || (lIsReverse && lStateInfo.normalizedTime <= 0f))
            {
                visualAnimator.CrossFade("Idle", 0.05f);
            }
        }

        private void UpdateTuckOutline()
        {
            if (outlineMat == null) return;

            bool lIsFlatGround = Vector3.Angle(groundNormal, Vector3.up) <= flatGroundMaxAngle;
            if (!isTuck || lIsFlatGround)
            {
                outlineMat.SetFloat(outlineThicknessID, 0f);
                return;
            }

            Vector3 lMoveDir = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f
                ? rb.linearVelocity
                : currentMoveDirection;
            Vector3 lSlopeDir = Vector3.ProjectOnPlane(lMoveDir, groundNormal);

            if (lSlopeDir.sqrMagnitude <= 0.0001f)
            {
                outlineMat.SetFloat(outlineThicknessID, 0f);
                return;
            }

            float lSlopeDot = Vector3.Dot(lSlopeDir.normalized, Vector3.down);
            if (Mathf.Abs(lSlopeDot) <= GROUND_ANGLE_THRESHOLD)
            {
                outlineMat.SetFloat(outlineThicknessID, 0f);
                return;
            }

            targetOutlineColor = lSlopeDot > 0f ? outlineColorGreen : outlineColorRed;
            currentOutlineColor = Color.Lerp(currentOutlineColor, targetOutlineColor, Time.deltaTime * colorTransitionSpeed);

            outlineMat.SetFloat(outlineThicknessID, outlineThickness);
            outlineMat.SetColor(outlineColorID, currentOutlineColor);
        }

        private void JumpEffect()
        {
            StopTwerkEffect();
            if (visualAnimator != null)
                visualAnimator.Play("KickFlip", 0, 0f);
        }

        private void DashEffect(float pDashDirection)
        {
            StopTwerkEffect();
            PlayDashAnimation(pDashDirection);
            if (dashParticle != null)
                dashParticle.Play();
        }

        private void PlayDashAnimation(float pDashDirection)
        {
            if (visualAnimator == null) return;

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
                if (skateVisual != null)
                    skateVisual.transform.localScale = Vector3.one;
                if (outlineMat != null)
                    outlineMat.SetFloat(outlineThicknessID, 0f);
                return;
            }

            // Squash for Tuck
            StopTwerkEffect();
            if (skateVisual != null)
            {
                Vector3 lSquash = new Vector3(1f, 0.5f, 1f);
                skateVisual.transform.localScale = lSquash;
            }
        }

        private void TwerkEffect()
        {
            if (skateRigAnimator == null) return;

            isTwerking = true;
            hasEnteredTwerkState = false;

            if (classicSkate != null)
                classicSkate.SetActive(false);

            if (!skateRigAnimator.gameObject.activeSelf)
                skateRigAnimator.gameObject.SetActive(true);

            skateRigAnimator.Rebind();
            skateRigAnimator.Update(0f);
            skateRigAnimator.Play("TwerkEffect", 0, 0f);
            Debug.Log("Twerking");
        }

        private void UpdateTwerkAnimationExit()
        {
            if (!isTwerking || skateRigAnimator == null || !skateRigAnimator.isActiveAndEnabled) return;

            AnimatorStateInfo lStateInfo = skateRigAnimator.GetCurrentAnimatorStateInfo(0);
            if (!hasEnteredTwerkState)
            {
                if (lStateInfo.IsName("TwerkEffect"))
                    hasEnteredTwerkState = true;
                return;
            }

            if (!skateRigAnimator.IsInTransition(0) && !lStateInfo.IsName("TwerkEffect"))
                StopTwerkEffect();
        }

        private void StopTwerkEffect()
        {
            if (!isTwerking) return;

            isTwerking = false;
            hasEnteredTwerkState = false;

            if (skateRigAnimator != null)
                skateRigAnimator.gameObject.SetActive(false);

            if (classicSkate != null)
                classicSkate.SetActive(true);
        }

        private void SpeedThresHold(bool pActivate)
        {
            if (speedParticle == null) return;
            if (pActivate) speedParticle.Play();
            else speedParticle.Stop();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            PlayerEvent.OnPlayerJump -= JumpEffect;
            PlayerEvent.OnPlayerDash -= DashEffect;
            PlayerEvent.OnPlayerTuck -= TuckEffect;
            PlayerEvent.OnPlayerSpeedTreshOld -= SpeedThresHold;
            InputManager.OnPlayerTwerk -= TwerkEffect;

            if (outlineMat != null) outlineMat.SetFloat(outlineThicknessID, 0f);
        }
    }
}