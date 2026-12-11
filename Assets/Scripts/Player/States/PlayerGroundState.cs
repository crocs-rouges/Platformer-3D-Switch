using UnityEngine;
using Com.IsartDigital.StateMachine;
using Com.IsartDigital.Utils;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class PlayerGroundState : IState
    {
        private Rigidbody rb;
        private PlayerController player;
        private Vector3 slopeCamForward;
        private Vector3 slopeMoveDirection;
        private float rotationFactor;

        public PlayerGroundState(PlayerController pPlayer, Rigidbody pRB)
        {
            player = pPlayer;
            rb = pRB;
        }

        public void EnterState()
        {
            rb.linearDamping = player.groundDrag;
            player.numberOfDash = player.dashNumber;
            player.coyoteTimeTimer = player.jumpCoyoteTime;

            player.jumpCoolDownTimer = player.jumpCooldown;
            player.hasJump = false;
        }
        public void UpdateState()
        {
            if (!player.isGrounded)
            {
                player.stateMachineManager.ChangeState(player.airState);
                return;
            }
            TryJump();

            rotationFactor = 1f - Mathf.Exp(-Mathf.Max(0f, player.rotationSpeed) * Time.fixedDeltaTime);


            player.jumpCoolDownTimer -= Time.deltaTime;
            Move();
            RotatePlayer();
            RotateSkateVisuals();
            UpdateCurrentMoveSpeed();
            SpeedControl();
        }

        public void ExitState()
        {

        }

        private void Move()
        {
            // Get camera forward and right vectors
            Vector3 lCamForward = player.cameraOrientation.forward;
            Vector3 lCamRight = player.cameraOrientation.right;

            lCamForward.y = 0f;
            lCamRight.y = 0f;

            lCamForward.Normalize();
            lCamRight.Normalize();

            // Forward direction
            slopeCamForward = Vector3.ProjectOnPlane(lCamForward, player.groundNormal);
            if (slopeCamForward.sqrMagnitude < 0.001f)
                slopeCamForward = Vector3.ProjectOnPlane(player.transform.forward, player.groundNormal);

            slopeMoveDirection = Vector3.ProjectOnPlane(player.currentMoveDirection, player.groundNormal);
            if (slopeMoveDirection.sqrMagnitude < 0.001f) slopeMoveDirection = slopeCamForward;

            // Apply movement
            rb.AddForce(slopeMoveDirection.normalized * player.currentMoveSpeed
                * PlayerController.FORCE_MULTIPLIER, ForceMode.Force);
        }

        private void RotatePlayer()
        {
            if (slopeCamForward.sqrMagnitude < 0.001f) return;

            Quaternion lTargetRotation = Quaternion.LookRotation(slopeCamForward.normalized, player.groundNormal);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, lTargetRotation, rotationFactor));
        }

        private void RotateSkateVisuals()
        {
            if (player.skateVisual == null || slopeCamForward.sqrMagnitude < 0.001f
                || slopeMoveDirection.sqrMagnitude < 0.001f) return;

            float lLocalYaw = Vector3.SignedAngle(slopeCamForward.normalized, slopeMoveDirection.normalized, player.groundNormal);

            player.skateVisualRotationAmplitude = Mathf.InverseLerp(player.minSpeed, 60f, player.currentMoveSpeed);

            player.skateVisualRotationAmplitude = Mathf.Clamp(player.skateVisualRotationAmplitude,
                 player.minSkateRotationAmplitude, player.maxSkateRotationAmplitude);

            lLocalYaw *= player.skateVisualRotationAmplitude;

            Quaternion lTargetVisualLocalRotation = Quaternion.Euler(0f, lLocalYaw, 0f);

            player.skateVisual.transform.localRotation = Quaternion.Slerp(
                player.skateVisual.transform.localRotation, lTargetVisualLocalRotation, rotationFactor);
        }

        private void SpeedControl()
        {
            Vector3 lSlopeVelocity = Vector3.ProjectOnPlane(rb.linearVelocity, player.groundNormal);
            if (lSlopeVelocity.magnitude < player.currentMoveSpeed) return;

            Vector3 lNormalVelocity = Vector3.Project(rb.linearVelocity, player.groundNormal);
            rb.linearVelocity = lSlopeVelocity.normalized * player.currentMoveSpeed + lNormalVelocity;
        }

        private void UpdateCurrentMoveSpeed()
        {
            if (player.currentMoveSpeed < player.minSpeed)
            {
                player.currentMoveSpeed = Mathf.MoveTowards(player.currentMoveSpeed, player.minSpeed, player.wallRecoveryAcceleration * Time.fixedDeltaTime);
                return;
            }

            Vector3 lSlopeMoveDirection = Vector3.ProjectOnPlane(player.currentMoveDirection, player.groundNormal);
            float lAngleDot = Vector3.Dot(lSlopeMoveDirection.normalized, Vector3.down);

            // Go Down
            if (lAngleDot > PlayerController.GROUND_ANGLE_THRESHOLD)
                player.currentMoveSpeed += lAngleDot * player.downhillAcceleration * Time.fixedDeltaTime;

            // Go Up
            else if (lAngleDot < -PlayerController.GROUND_ANGLE_THRESHOLD)
                player.currentMoveSpeed -= Mathf.Abs(lAngleDot) * player.uphillDecceleration * Time.fixedDeltaTime;

            player.currentMoveSpeed = Mathf.Clamp(player.currentMoveSpeed, player.minSpeed, player.maxSpeed);

        }
        #region Jump
        public void TryJump()
        {
            if (!player.HasJumpBuffer || player.coyoteTimeTimer <= 0
                || player.jumpCoolDownTimer > 0) return;
            if (player.hasJump)
            {
                player.airState.TryDash();
                return;
            }

            Jump();

            player.hasJump = true;
            player.ConsumeJumpBuffer();

            player.stateMachineManager.ChangeState(player.airState);
        }

        private void Jump()
        {
            // Reset Y velocity before jumping
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(player.transform.up * player.jumpForce, ForceMode.Impulse);
        }
        #endregion
    }
}