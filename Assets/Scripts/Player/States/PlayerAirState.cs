using Com.IsartDigital.StateMachine;
using Com.IsartDigital.Utils;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public class PlayerAirState : IState
    {
        private Rigidbody rb;
        private PlayerController player;
        private Vector3 airForward;
        private Vector3 targetAirForward;
        private Vector3 airMoveDirection;
        private float lastCamYaw;

        public PlayerAirState(PlayerController pPlayer, Rigidbody pRB)
        {
            player = pPlayer;
            rb = pRB;
        }

        public void EnterState()
        {
            rb.linearDamping = 0f;
            player.lastAirVelocity = rb.linearVelocity;

            if (player.cameraOrientation != null)
                lastCamYaw = player.cameraOrientation.eulerAngles.y;

            airForward = ComputeInitialAirForward();

            Vector3 lVisualUp = player.groundNormal.sqrMagnitude > 0.001f ? player.groundNormal : Vector3.up;
            targetAirForward = Vector3.ProjectOnPlane(airForward, lVisualUp);
            if (targetAirForward.sqrMagnitude > 0.001f) targetAirForward.Normalize();
            else targetAirForward = airForward;
        }

        private Vector3 ComputeInitialAirForward()
        {
            // Follow horizontal flight trajectory when exiting ramp
            Vector3 lFlatVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (lFlatVelocity.sqrMagnitude > 4f)
                return lFlatVelocity.normalized;

            // Fallback
            Vector3 lFlatForward = player.transform.forward;
            lFlatForward.y = 0f;
            if (lFlatForward.sqrMagnitude > 0.05f)
                return lFlatForward.normalized;

            // Pure vertical quarter-pipe launch
            Vector3 lFromRamp = -player.lastGroundNormal;
            lFromRamp.y = 0f;
            if (lFromRamp.sqrMagnitude > 0.001f)
                return lFromRamp.normalized;

            // Camera fallback
            if (player.cameraOrientation != null)
            {
                Vector3 lCamForward = player.cameraOrientation.forward;
                lCamForward.y = 0f;
                if (lCamForward.sqrMagnitude > 0.001f)
                    return lCamForward.normalized;
            }

            return Vector3.forward;
        }

        public void UpdateState()
        {
            if (player.isGrounded)
            {
                player.stateMachineManager.ChangeState(player.groundState);
                return;
            }

            if (TryCoyoteJump())
            {
                EnterState();
                return;
            }

            TryDash();

            rb.linearDamping = 0f;
            player.coyoteTimeTimer -= Time.fixedDeltaTime;
            Move();
            player.RotatePlayer(targetAirForward, player.groundNormal);
            player.RotateSkateVisuals(targetAirForward, airMoveDirection, player.groundNormal);
            ApplyGravity();
            ApplyAirSoftCap();

            player.lastAirVelocity = rb.linearVelocity;
        }

        private bool TryCoyoteJump()
        {
            if (!player.HasJumpBuffer || player.coyoteTimeTimer <= 0f
                || player.hasJump || player.jumpCoolDownTimer > 0f)
                return false;

            player.groundState.TryJump();
            return true;
        }

        private void Move()
        {
            float lDeltaYaw = 0f;
            Vector3 lCamRight = Vector3.Cross(Vector3.up, airForward);
            if (lCamRight.sqrMagnitude > 0.001f) lCamRight.Normalize();
            else lCamRight = player.transform.right;

            if (player.cameraOrientation != null)
            {
                float lCurrentCamYaw = player.cameraOrientation.eulerAngles.y;
                lDeltaYaw = Mathf.DeltaAngle(lastCamYaw, lCurrentCamYaw);
                lastCamYaw = lCurrentCamYaw;

                lCamRight = player.cameraOrientation.right;
                lCamRight.y = 0f;
                if (lCamRight.sqrMagnitude > 0.001f) lCamRight.Normalize();
            }

            airForward = Quaternion.AngleAxis(lDeltaYaw, Vector3.up) * airForward;
            airForward.y = 0f;
            if (airForward.sqrMagnitude > 0.001f) airForward.Normalize();

            Vector3 lVisualUp = player.groundNormal.sqrMagnitude > 0.001f ? player.groundNormal : Vector3.up;
            targetAirForward = Vector3.ProjectOnPlane(airForward, lVisualUp);
            if (targetAirForward.sqrMagnitude < 0.001f)
                targetAirForward = Vector3.ProjectOnPlane(player.transform.forward, lVisualUp);
            if (targetAirForward.sqrMagnitude < 0.001f)
                targetAirForward = airForward;
            targetAirForward.Normalize();

            Vector3 lAirRight = Vector3.Cross(lVisualUp, targetAirForward);
            if (lAirRight.sqrMagnitude > 0.001f) lAirRight.Normalize();

            float lLateralInput = player.currentStickDirection.x * player.directionMultiplyer;
            airMoveDirection = targetAirForward + lAirRight * lLateralInput;

            if (Mathf.Abs(lLateralInput) > 0.001f)
            {
                bool lIsAtApex = Mathf.Abs(rb.linearVelocity.y) <= player.apexVerticalSpeedThreshold;
                float lControlMultiplier = lIsAtApex ? player.apexAirControlMultiplier : 1f;

                // horizontal air-strafe
                rb.AddForce(lCamRight * (lLateralInput * player.airStrafeAcceleration * lControlMultiplier), ForceMode.Acceleration);
            }
        }

        private void ApplyAirSoftCap()
        {
            Vector3 lFlatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            float lFlatSpeed = lFlatVel.magnitude;
            if (lFlatSpeed <= player.maxSpeed) return;

            float lTargetSpeed = Mathf.Lerp(lFlatSpeed, player.maxSpeed, UsefulValues.GetFixedSmoothFactor(player.overspeedDrag));
            Vector3 lLimitedVel = lFlatVel / lFlatSpeed * lTargetSpeed;
            rb.linearVelocity = new Vector3(lLimitedVel.x, rb.linearVelocity.y, lLimitedVel.z);
        }

        private void ApplyGravity()
        {
            float lVerticalSpeed = rb.linearVelocity.y;
            float lGravityScale;

            if (lVerticalSpeed > player.apexVerticalSpeedThreshold)
                // Rising
                lGravityScale = 1f;
            else if (lVerticalSpeed > 0f)
                // Rising near apex
                lGravityScale = player.isTuck ? 1f : player.apexGravityMultiplier;
            else if (player.isTuck)
                // Falling in Tuck
                lGravityScale = Mathf.Max(player.fallGravityMultiplier, player.gravityPullMultiply);
            else if (lVerticalSpeed >= -player.apexVerticalSpeedThreshold)
                // Falling near apex
                lGravityScale = player.apexGravityMultiplier;
            else
                // Normal descent
                lGravityScale = player.fallGravityMultiplier;

            rb.AddForce(Vector3.down * (player.gravityForce * lGravityScale), ForceMode.Acceleration);
        }

        #region Dash
        public void TryDash()
        {
            if (!player.HasDashBuffer && !player.HasJumpBuffer) return;
            if (player.HasJumpBuffer && player.coyoteTimeTimer > 0f && !player.hasJump)
            {
                player.groundState.TryJump();
                return;
            }
            if (player.numberOfDash <= 0 || player.dashCoolDown > 0f) return;

            float lDashDirection = player.HasDashBuffer ? player.BufferedDashDirection : player.currentStickDirection.x;
            Dash(lDashDirection);

            PlayerEvent.OnPlayerDash?.Invoke(lDashDirection);
            player.ConsumeDashBuffer();
            player.ConsumeJumpBuffer();
            player.dashCoolDown = player.timeBeforeNewDash;
            player.numberOfDash--;
        }

        private void Dash(float pDirection)
        {
            Vector3 lFlatRight = Vector3.Cross(Vector3.up, airForward);
            if (lFlatRight.sqrMagnitude > 0.001f) lFlatRight.Normalize();
            else lFlatRight = Vector3.right;

            Vector3 lDashDirection = airForward + lFlatRight * pDirection;
            lDashDirection.y = 0f;
            if (lDashDirection.sqrMagnitude > 0.001f) lDashDirection.Normalize();
            else lDashDirection = airForward;

            float lForwardFactor = 1f - Mathf.Clamp01(Mathf.Abs(pDirection));
            float lDashForce = player.dashForce * Mathf.Lerp(1f, player.forwardDashMultiplier, lForwardFactor);
            float lInvMass = 1f / Mathf.Max(0.01f, rb.mass);

            Vector3 lNewVelocity = rb.linearVelocity;
            if (lNewVelocity.y < 0f) lNewVelocity.y = 0f;
            lNewVelocity += lDashDirection * (lDashForce * lInvMass);
            lNewVelocity.y += player.dashJumpForce * lInvMass;
            rb.linearVelocity = lNewVelocity;
        }
        #endregion

        public void ExitState()
        {

        }
    }
}