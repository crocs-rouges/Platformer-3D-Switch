using UnityEngine;
using Com.IsartDigital.StateMachine;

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
            rb.linearDamping = player.groundDrag;
            player.numberOfDash = player.dashNumber;
            player.coyoteTimeTimer = player.jumpCoyoteTime;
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
            if (player.stateMachineManager.CurrentState != this) return;

            Move();
            player.RotatePlayer(slopeCamForward, player.groundNormal);
            player.RotateSkateVisuals(slopeCamForward, slopeMoveDirection, player.groundNormal);
            ApplyGravity();
            UpdateCurrentMoveSpeed();
            SpeedControl();
        }

        public void ExitState()
        {

        }

        private void Move()
        {
            if (player.cameraOrientation == null) return;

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
                player.currentMoveSpeed += lAngleDot * player.downhillAcceleration * player.gravityMultiply * Time.fixedDeltaTime;

            // Go Up
            else if (lAngleDot < -PlayerController.GROUND_ANGLE_THRESHOLD)
                player.currentMoveSpeed -= Mathf.Abs(lAngleDot) * player.uphillDecceleration * player.gravityMultiply * Time.fixedDeltaTime;

            player.currentMoveSpeed = Mathf.Clamp(player.currentMoveSpeed, player.minSpeed, player.maxSpeed);
        }

        private void ApplyGravity()
        {
            Vector3 lSlopeMoveDirection = Vector3.ProjectOnPlane(player.currentMoveDirection, player.groundNormal);
            float lAngleDot = Vector3.Dot(lSlopeMoveDirection.normalized, Vector3.down);

            if (Mathf.Abs(lAngleDot) <= PlayerController.GROUND_ANGLE_THRESHOLD)
                rb.AddForce(Vector3.down * player.gravityForce, ForceMode.Force);
            else rb.AddForce(Vector3.down * player.gravityForce * player.gravityMultiply, ForceMode.Force);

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

            Vector3 lVelocity = rb.linearVelocity;
            float lUpwardCarry = lVelocity.y > 0f
                ? Mathf.Min(lVelocity.y * 0.35f, player.jumpForce * 0.5f)
                : 0f;
            float lJumpVelocity = player.jumpForce / Mathf.Max(0.01f, rb.mass);
            lVelocity.y = lUpwardCarry + lJumpVelocity;
            rb.linearVelocity = lVelocity;
        }
        #endregion
    }
}