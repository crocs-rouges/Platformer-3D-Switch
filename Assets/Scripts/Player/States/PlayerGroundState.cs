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


            // Speed Conservation
            Vector3 lSlopeVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, lNormal);
            float lSlopeVelocityMag = lSlopeVelocity.magnitude;
            bool lIsContinious = Vector3.Dot(prevGroundNormal, lNormal) >= player.minContinuousNormalDot;
            bool lHitObstacle = lSlopeVelocityMag < lastGroundSpeed * 0.5f && lastGroundSpeed > player.minSpeed;

            float lSpeed = (lIsContinious && !lHitObstacle) ? Mathf.Max(lSlopeVelocityMag, lastGroundSpeed) : lSlopeVelocityMag;

            Vector3 lCurrentDirection = lSlopeVelocityMag >= 0.01f ? (lSlopeVelocity / lSlopeVelocityMag) : lTransportDirection;

            // Steering
            float lLoopTurnAngle = player.currentStickDirection.x * Time.fixedDeltaTime * player.loopSteerSpeed;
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

            // preserves momentum 
            Vector3 lVelocity = rb.linearVelocity;
            if (!player.isGrounded && player.lastGroundedVelocity.sqrMagnitude > lVelocity.sqrMagnitude)
                lVelocity = player.lastGroundedVelocity;

            // Lip Memory
            Vector3 lSurfaceNormal = player.GetBestJumpNormal();
            float lJumpImpulse = player.jumpForce / Mathf.Max(0.01f, rb.mass);

            // Upside-down
            if (lSurfaceNormal.y < 0f)
            {
                lVelocity += lSurfaceNormal * lJumpImpulse;
                rb.linearVelocity = lVelocity;
                return;
            }

            // Slope angle
            float lSlopeAngle = Vector3.Angle(Vector3.up, lSurfaceNormal);
            Vector3 lSlopeUp = Vector3.ProjectOnPlane(Vector3.up, lSurfaceNormal);
            float lUphillAlignment = 0f;
            if (lSlopeUp.sqrMagnitude > 0.001f && lVelocity.sqrMagnitude > PlayerController.MIN_SPEED_SQR)
                lUphillAlignment = Vector3.Dot(lVelocity.normalized, lSlopeUp.normalized);

            float lClimbFactor = Mathf.Clamp01(lUphillAlignment);

            // Cut negative y on downhill
            if (lVelocity.y < 0f) lVelocity.y = 0f;

            // Quarter-pipe redirection
            float lAngleFactor = Mathf.InverseLerp(player.verticalMinAngle, player.verticalMaxAngle, lSlopeAngle);
            float lVerticalFactor = lAngleFactor * lClimbFactor;

            if (lVerticalFactor > 0.001f && lVelocity.sqrMagnitude > PlayerController.MIN_SPEED_SQR)
            {
                float lSpeed = lVelocity.magnitude;
                float lMaxRedirect = player.currentStickDirection.y > 0.2f
                    ? player.verticalTransferRedirection
                    : player.verticalHorizontalRedirection;

                float lRedirect = lVerticalFactor * lMaxRedirect;
                Vector3 lRedirectedDirection = Vector3.Slerp(lVelocity.normalized, Vector3.up, lRedirect).normalized;
                lVelocity = lRedirectedDirection * lSpeed;
            }

            // Add small pop
            Vector3 lJumpDirection = Vector3.Slerp(Vector3.up, lSurfaceNormal, player.slopeJumpNormalInfluence).normalized;
            float lRampFactor = Mathf.InverseLerp(15f, 75f, lSlopeAngle) * lClimbFactor;
            float lRampBonus = lRampFactor * lVelocity.magnitude * player.rampJumpSpeedBonus;

            lVelocity += lJumpDirection * (lJumpImpulse + lRampBonus);
            lVelocity.y = Mathf.Clamp(lVelocity.y, lJumpImpulse, player.maxJumpVerticalSpeed);

            rb.linearVelocity = lVelocity;
        }
        #endregion
    }
}