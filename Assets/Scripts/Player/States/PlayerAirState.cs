using Com.IsartDigital.StateMachine;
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

            if (player.cameraOrientation != null)
                lastCamYaw = player.cameraOrientation.eulerAngles.y;

            Vector3 lFlatForward = player.transform.forward;
            lFlatForward.y = 0f;

            if (lFlatForward.sqrMagnitude < 0.001f)
            {
                lFlatForward = -player.groundNormal;
                lFlatForward.y = 0f;
            }
            if (lFlatForward.sqrMagnitude < 0.001f && player.cameraOrientation != null)
            {
                lFlatForward = player.cameraOrientation.forward;
                lFlatForward.y = 0f;
            }

            airForward = lFlatForward.sqrMagnitude > 0.001f ? lFlatForward.normalized : Vector3.forward;
            targetAirForward = player.transform.forward;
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
            player.RotatePlayer(targetAirForward, player.groundNormal);
            player.RotateSkateVisuals(targetAirForward, airMoveDirection, player.groundNormal);
            ApplyGravity();
            SpeedControl();
        }

        private void Move()
        {
            float lDeltaYaw = 0f;
            Vector3 lCamRight = player.transform.right;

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

            targetAirForward = Vector3.ProjectOnPlane(airForward, player.groundNormal);
            if (targetAirForward.sqrMagnitude < 0.001f)
                targetAirForward = Vector3.ProjectOnPlane(player.transform.forward, player.groundNormal);
            if (targetAirForward.sqrMagnitude < 0.001f)
                targetAirForward = player.transform.forward;

            Vector3 lForwardNormalized = targetAirForward.normalized;
            Vector3 lAirRight = Vector3.Cross(player.groundNormal, lForwardNormalized);
            if (lAirRight.sqrMagnitude > 0.001f) lAirRight.Normalize();

            float lLateralInput = player.currentStickDirection.x * player.directionMultiplyer;
            airMoveDirection = lForwardNormalized + lAirRight * lLateralInput;

            if (Mathf.Abs(lLateralInput) > 0.001f)
            {
                Vector3 lAirStrafe = Vector3.ProjectOnPlane(lCamRight * lLateralInput, player.groundNormal);
                if (lAirStrafe.sqrMagnitude > 0.00001f)
                {
                    float lEffectiveAirSpeed = Mathf.Min(player.currentMoveSpeed, player.maxAirStrafeSpeed);
                    rb.AddForce(lAirStrafe * lEffectiveAirSpeed
                        * PlayerController.FORCE_MULTIPLIER * player.airMultiplier, ForceMode.Force);
                }
            }
        }

        private void SpeedControl()
        {
            Vector3 lFlatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (lFlatVel.magnitude < player.currentMoveSpeed) return;

            Vector3 lLimitedVel = lFlatVel.normalized * player.currentMoveSpeed;
            rb.linearVelocity = new Vector3(lLimitedVel.x, rb.linearVelocity.y, lLimitedVel.z);
        }

        private void ApplyGravity()
        {
            rb.AddForce(Vector3.down * player.gravityForce * player.gravityMultiply, ForceMode.Force);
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
            Vector3 lDashDirection = new Vector3(pDirection, 0f, 1f).normalized;
            lDashDirection = rb.transform.rotation * lDashDirection;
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