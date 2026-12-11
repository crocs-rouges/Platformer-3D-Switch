using Com.IsartDigital.StateMachine;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public class PlayerAirState : IState
    {

        private Rigidbody rb;
        private PlayerController player;
        private Vector3 airCamForward;
        private Vector3 airMoveDirection;

        public PlayerAirState(PlayerController pPlayer, Rigidbody pRB)
        {
            player = pPlayer;
            rb = pRB;
        }
        public void EnterState()
        {
        }
        public void UpdateState()
        {
            if (player.isGrounded)
            {
                player.stateMachineManager.ChangeState(player.groundState);
                return;
            }
            TryDash();

            rb.linearDamping = 0f;
            player.coyoteTimeTimer -= Time.fixedDeltaTime;
            Move();
            player.RotatePlayer(airCamForward, player.groundNormal);
            player.RotateSkateVisuals(airCamForward, airMoveDirection, player.groundNormal);
            SpeedControl();
        }

        private void Move()
        {
            Vector3 lCamForward = player.cameraOrientation.forward;
            lCamForward.y = 0f;
            lCamForward.Normalize();

            airCamForward = Vector3.ProjectOnPlane(lCamForward, player.groundNormal);
            if (airCamForward.sqrMagnitude < 0.001f)
                airCamForward = Vector3.ProjectOnPlane(player.transform.forward, player.groundNormal);

            airMoveDirection = Vector3.ProjectOnPlane(player.currentMoveDirection, player.groundNormal);
            if (airMoveDirection.sqrMagnitude < 0.001f) airMoveDirection = airCamForward;

            rb.AddForce(player.currentMoveDirection.normalized * player.currentMoveSpeed
                * PlayerController.FORCE_MULTIPLIER * player.airMultiplier, ForceMode.Force);
        }

        private void SpeedControl()
        {
            Vector3 lFlatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (lFlatVel.magnitude < player.currentMoveSpeed) return;

            Vector3 lLimitedVel = lFlatVel.normalized * player.currentMoveSpeed;
            rb.linearVelocity = new Vector3(lLimitedVel.x, rb.linearVelocity.y, lLimitedVel.z);
        }

        #region Dash
        public void TryDash()
        {
            if (!player.HasDashBuffer && !player.HasJumpBuffer) return;
            if (player.HasJumpBuffer && player.coyoteTimeTimer > 0 && !player.hasJump)
            {
                player.groundState.TryJump();
                return;
            }
            if (player.numberOfDash <= 0) return;

            float lDashDirection = player.HasDashBuffer ? player.BufferedDashDirection : player.currentStickDirection.x;
            Dash(lDashDirection);

            PlayerEvent.OnPlayerDash?.Invoke(lDashDirection);
            player.ConsumeDashBuffer();
            player.ConsumeJumpBuffer();
            player.numberOfDash--;
        }

        private void Dash(float pDirection)
        {
            Vector3 lDashDirection = new Vector3(pDirection, 0f, 1f).normalized;
            lDashDirection = rb.transform.rotation * lDashDirection;

            float lForwardFactor = 1f - Mathf.Clamp01(Mathf.Abs(pDirection));
            float lDashForce = player.dashForce * Mathf.Lerp(1f, player.forwardDashMultiplier, lForwardFactor);

            rb.AddForce(lDashDirection * lDashForce, ForceMode.Impulse);
            // Jump
            rb.AddForce(rb.transform.up * player.dashJumpForce, ForceMode.Impulse);

            player.currentMoveSpeed = Mathf.Clamp(
                Mathf.Max(player.currentMoveSpeed, player.ActualMoveSpeed),
                player.minSpeed,
                player.maxSpeed
            );
        }
        #endregion

        public void ExitState()
        {

        }
    }
}