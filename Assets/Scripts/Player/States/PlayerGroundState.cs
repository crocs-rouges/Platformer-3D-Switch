using UnityEngine;
using Com.IsartDigital.StateMachine;
using Com.IsartDigital.Utils;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public class PlayerGroundState : IState
    {
        private Rigidbody rb;
        private PlayerController player;
        private Vector3 slopeCamForward;
        private Vector3 slopeMoveDirection;
        private Vector3 prevGroundNormal = Vector3.up;
        private Vector3 lastMoveDir = Vector3.forward;
        private float lastGroundSpeed;

        public PlayerGroundState(PlayerController pPlayer, Rigidbody pRB)
        {
            player = pPlayer;
            rb = pRB;
        }

        public void EnterState()
        {
            rb.linearDamping = 0f;
            player.numberOfDash = player.dashNumber;
            player.coyoteTimeTimer = player.jumpCoyoteTime;
            player.hasJump = false;

            prevGroundNormal = player.rawGroundNormal;

            ConvertLandingVelocity();

            Vector3 lSlopeVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, prevGroundNormal);
            lastGroundSpeed = lSlopeVelocity.magnitude;
            if (lSlopeVelocity.sqrMagnitude > PlayerController.MIN_SPEED_SQR)
                lastMoveDir = lSlopeVelocity.normalized;

            else
            {
                Vector3 lFallBack = Vector3.ProjectOnPlane(player.transform.forward, prevGroundNormal);
                lastMoveDir = Vector3.forward;
                if (lFallBack.sqrMagnitude > 0.001f) lastMoveDir = lFallBack.normalized;
            }

            PlayerEvent.OnPlayerLand?.Invoke();
        }

        public void UpdateState()
        {
            if (!player.isGrounded)
            {
                player.stateMachineManager.ChangeState(player.airState);
                return;
            }

            TryJump();
            if (player.stateMachineManager.CurrentState != this) return;

            Move();
            player.RotatePlayer(slopeCamForward, player.groundNormal);
            player.RotateSkateVisuals(slopeCamForward, slopeMoveDirection, player.groundNormal);
        }

        public void ExitState()
        {

        }

        private void ConvertLandingVelocity()
        {
            Vector3 lImpactVelocity = player.lastAirVelocity;
            if (lImpactVelocity.sqrMagnitude <= PlayerController.MIN_SPEED_SQR) return;

            Vector3 lLandingNormal = player.rawGroundNormal;
            Vector3 lProjectedVelocity = Vector3.ProjectOnPlane(lImpactVelocity, lLandingNormal);

            float lSlopeDownDot = lProjectedVelocity.sqrMagnitude > PlayerController.MIN_SPEED_SQR
                ? Vector3.Dot(lProjectedVelocity.normalized, Vector3.down) : 0f;

            // Perfect Land Speed Boost
            if (lSlopeDownDot > PlayerController.GROUND_ANGLE_THRESHOLD && lImpactVelocity.y < -1f)
            {
                float lBoostMultiplier = player.isTuck
                    ? player.tuckLandingBoostMultiplier : player.landingBoostMultiplier;
                lProjectedVelocity *= lBoostMultiplier;
            }

            Vector3 lCurrentSlopeVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, lLandingNormal);
            if (lProjectedVelocity.sqrMagnitude >= lCurrentSlopeVelocity.sqrMagnitude)
                rb.linearVelocity = lProjectedVelocity;
        }

        private void Move()
        {
            if (player.cameraOrientation == null) return;

            Vector3 lNormal = player.rawGroundNormal;

            // Change Direction w New Normal
            Quaternion lSurfaceDifference = Quaternion.FromToRotation(prevGroundNormal, lNormal);
            Vector3 lTransportDirection = Vector3.ProjectOnPlane(lSurfaceDifference * lastMoveDir, lNormal);
            if (lTransportDirection.sqrMagnitude > 0.001f) lTransportDirection.Normalize();
            else
            {
                lTransportDirection = Vector3.ProjectOnPlane(player.transform.forward, lNormal);
                lTransportDirection = lTransportDirection.sqrMagnitude > 0.001f ? lTransportDirection.normalized : Vector3.forward;
            }


            // Speed Conversation
            Vector3 lSlopeVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, lNormal);
            float lSlopeVelocityMag = lSlopeVelocity.magnitude;
            bool lIsContinious = Vector3.Dot(prevGroundNormal, lNormal) >= player.minContinuousNormalDot;
            bool lHitObstacle = false;
            if (lSlopeVelocityMag < lastGroundSpeed * 0.5f && lastGroundSpeed > player.minSpeed) lHitObstacle = true;

            float lSpeed = (lIsContinious && !lHitObstacle) ? Mathf.Max(lSlopeVelocityMag, lastGroundSpeed) : lSlopeVelocityMag;

            Vector3 lCurrentDirection = lSlopeVelocity / lSlopeVelocityMag;
            if (lSlopeVelocityMag < 0.01f) lCurrentDirection = lTransportDirection;

            // Steering
            float lLoopTurnAngle = player.currentStickDirection.x * Time.deltaTime * player.loopSteerSpeed;
            Vector3 lLoopDir = Quaternion.AngleAxis(lLoopTurnAngle, lNormal) * lTransportDirection;
            lLoopDir = Vector3.ProjectOnPlane(lLoopDir, lNormal);
            lLoopDir = lLoopDir.sqrMagnitude > 0.001f ? lLoopDir.normalized : lTransportDirection;

            // Blend Camera & Steering
            float lCameraControlWeight = Mathf.InverseLerp(0.25f, 0.4f, lNormal.y);

            if (lCameraControlWeight < 0.001f || player.cameraOrientation == null)
            {
                slopeCamForward = lLoopDir;
                slopeMoveDirection = lLoopDir;
            }
            else
            {
                Vector3 lCamForward = player.cameraOrientation.forward;
                lCamForward.y = 0;
                if (lCamForward.sqrMagnitude > 0.001f) lCamForward.Normalize();
                else lCamForward = lTransportDirection;

                Vector3 lCamSlopeForward = Vector3.ProjectOnPlane(lCamForward, lNormal);
                lCamSlopeForward = lCamSlopeForward.sqrMagnitude > 0.001f
                    ? lCamSlopeForward.normalized : lLoopDir;

                Vector3 lCamMoveDirection = Vector3.ProjectOnPlane(player.currentMoveDirection, lNormal);
                lCamMoveDirection = lCamMoveDirection.sqrMagnitude > 0.001f
                    ? lCamMoveDirection.normalized : lCamSlopeForward;

                slopeCamForward = BlendDirectionOnPlane(lLoopDir, lCamSlopeForward, lCameraControlWeight, lNormal);
                slopeMoveDirection = BlendDirectionOnPlane(lLoopDir, lCamMoveDirection, lCameraControlWeight, lNormal);
            }

            // Grip
            float lGripFactor = UsefulValues.GetFixedSmoothFactor(player.lateralGrip);
            Vector3 lNewDirection = BlendDirectionOnPlane(lCurrentDirection, slopeMoveDirection, lGripFactor, lNormal);

            // Slope Acceleration Decceleration
            float lSlopeDot = Vector3.Dot(lNewDirection, Vector3.down);
            if (lSpeed < player.minSpeed)
                lSpeed = Mathf.MoveTowards(lSpeed, player.minSpeed, player.minSpeedAcceleration * Time.fixedDeltaTime);
            else if (lSlopeDot > PlayerController.GROUND_ANGLE_THRESHOLD)
                lSpeed += lSlopeDot * player.downhillAcceleration * player.gravityMultiply * Time.fixedDeltaTime;
            else if (lSlopeDot < -PlayerController.GROUND_ANGLE_THRESHOLD)
            {
                lSpeed -= Mathf.Abs(lSlopeDot) * player.uphillDecceleration * player.gravityMultiply * Time.fixedDeltaTime;
                if (lSpeed < player.minSpeed) lSpeed = player.minSpeed;
            }
            else if (player.flatRollingFriction > 0f && lSpeed > player.minSpeed)
                lSpeed = Mathf.MoveTowards(lSpeed, player.minSpeed, player.flatRollingFriction * Time.fixedDeltaTime);

            // Speed Cap
            if (lSpeed > player.maxSpeed) lSpeed = Mathf.Lerp(lSpeed,
                player.maxSpeed, UsefulValues.GetFixedSmoothFactor(player.overspeedDrag));

            // Add Force to Skate
            rb.linearVelocity = lNewDirection * lSpeed;
            float lCurveFactor = Mathf.Clamp(1f - lNormal.y, 0f, 2f);
            float lStickForce = player.groundStickForce + (lCurveFactor * lSpeed * player.loopStickSpeedFactor);
            rb.AddForce(-lNormal * lStickForce, ForceMode.Acceleration);

            // Update Values
            prevGroundNormal = lNormal;
            lastMoveDir = lNewDirection;
            lastGroundSpeed = lSpeed;
        }
        private Vector3 BlendDirectionOnPlane(Vector3 pFrom, Vector3 pTo, float pFactor, Vector3 pNormal)
        {
            Vector3 lBlended = Vector3.Dot(pFrom, pTo) < -0.95f
                ? Vector3.MoveTowards(pFrom, pTo, pFactor)
                : Vector3.Slerp(pFrom, pTo, pFactor);

            lBlended = Vector3.ProjectOnPlane(lBlended, pNormal);
            return lBlended.sqrMagnitude > 0.001f ? lBlended.normalized : pTo;
        }

        #region Jump
        public void TryJump()
        {
            if (!player.HasJumpBuffer || player.coyoteTimeTimer <= 0f
                || player.jumpCoolDownTimer > 0f) return;
            if (player.hasJump)
            {
                player.airState.TryDash();
                return;
            }

            Jump();

            PlayerEvent.OnPlayerJump?.Invoke();
            player.hasJump = true;
            player.jumpCoolDownTimer = player.jumpCooldown;
            player.ConsumeJumpBuffer();
            player.StartJumpGroundGrace();

            player.stateMachineManager.ChangeState(player.airState);
        }

        private void Jump()
        {
            rb.linearDamping = 0f;

            float lPreJumpSpeed = player.ActualMoveSpeed;
            Vector3 lVelocity = rb.linearVelocity;
            float lUpwardCarry = lVelocity.y > 0f
                ? Mathf.Min(lVelocity.y * 0.35f, player.jumpForce * 0.5f) : 0f;
            float lJumpVelocity = player.jumpForce / Mathf.Max(0.01f, rb.mass);
            lVelocity.y = lUpwardCarry + lJumpVelocity;

            if (Vector3.Dot(Vector3.up, player.lastGroundNormal) < player.perfectJumpThreshold)
            {
                Debug.Log($"Jump U");
                lVelocity.x = 0f;
                lVelocity.z = 0f;
                lVelocity.y *= Mathf.Max(1f, lPreJumpSpeed * player.perfectJumpSpeedMultiply);
                lVelocity.y = Mathf.Clamp(lVelocity.y, 1f, player.maxSpeed);
            }

            rb.linearVelocity = lVelocity;
        }
        #endregion
    }
}