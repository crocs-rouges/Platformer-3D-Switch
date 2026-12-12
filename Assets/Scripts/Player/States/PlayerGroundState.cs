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

            ConvertLandingVelocity();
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
            if (lImpactVelocity.sqrMagnitude <= PlayerController.MIN_SPEED_EPSILON_SQR) return;

            Vector3 lLandingNormal = player.rawGroundNormal;
            Vector3 lProjectedVelocity = Vector3.ProjectOnPlane(lImpactVelocity, lLandingNormal);

            float lSlopeDownDot = lProjectedVelocity.sqrMagnitude > PlayerController.MIN_SPEED_EPSILON_SQR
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

            Vector3 lNormal = player.groundNormal;

            // Get camera forward
            Vector3 lCamForward = player.cameraOrientation.forward;
            lCamForward.y = 0f;
            if (lCamForward.sqrMagnitude > 0.001f) lCamForward.Normalize();
            else lCamForward = player.transform.forward;

            // Project forward
            slopeCamForward = Vector3.ProjectOnPlane(lCamForward, lNormal);
            if (slopeCamForward.sqrMagnitude < 0.001f)
                slopeCamForward = Vector3.ProjectOnPlane(player.transform.forward, lNormal);
            if (slopeCamForward.sqrMagnitude > 0.001f) slopeCamForward.Normalize();

            slopeMoveDirection = Vector3.ProjectOnPlane(player.currentMoveDirection, lNormal);
            if (slopeMoveDirection.sqrMagnitude < 0.001f) slopeMoveDirection = slopeCamForward;
            if (slopeMoveDirection.sqrMagnitude > 0.001f) slopeMoveDirection.Normalize();

            Vector3 lSlopeVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, lNormal);
            Vector3 lNormalVelocity = Vector3.Project(rb.linearVelocity, lNormal);
            float lSpeed = lSlopeVelocity.magnitude;

            Vector3 lCurrentDir = lSpeed > 0.01f ? lSlopeVelocity / lSpeed : slopeMoveDirection;
            float lGripFactor = UsefulValues.GetFixedSmoothFactor(player.lateralGrip);

            Vector3 lNewDir = Vector3.Dot(lCurrentDir, slopeMoveDirection) < -0.95f
                ? Vector3.MoveTowards(lCurrentDir, slopeMoveDirection, lGripFactor)
                : Vector3.Slerp(lCurrentDir, slopeMoveDirection, lGripFactor);

            lNewDir = Vector3.ProjectOnPlane(lNewDir, lNormal);
            lNewDir = lNewDir.sqrMagnitude > 0.001f ? lNewDir.normalized : slopeMoveDirection;

            // Apply slope acceleration on speed
            float lSlopeDot = Vector3.Dot(lNewDir, Vector3.down);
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

            // Speed cap
            if (lSpeed > player.maxSpeed)
                lSpeed = Mathf.Lerp(lSpeed, player.maxSpeed, UsefulValues.GetFixedSmoothFactor(player.overspeedDrag));

            rb.linearVelocity = lNewDir * lSpeed + lNormalVelocity;

            // Keep wheels on Ground
            rb.AddForce(-lNormal * player.groundStickForce, ForceMode.Acceleration);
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