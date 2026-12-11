using Com.IsartDigital.StateMachine;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class PlayerAirState : IState
    {

        private Rigidbody rb;
        private PlayerController player;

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

            rb.linearDamping = 0f;
            player.coyoteTimeTimer -= Time.fixedDeltaTime;
            Move();
            SpeedControl();
        }

        private void Move()
        {
            rb.AddForce(player.currentMoveDirection.normalized * player.currentMoveSpeed
                * PlayerController.FORCE_MULTIPLIER * player.airMultiplier, ForceMode.Force);
        }

        private void SpeedControl()
        {
            Vector3 lFlatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (lFlatVel.magnitude > player.currentMoveSpeed)
            {
                Vector3 lLimitedVel = lFlatVel.normalized * player.currentMoveSpeed;
                rb.linearVelocity = new Vector3(lLimitedVel.x, rb.linearVelocity.y, lLimitedVel.z);
            }
        }

        public void ExitState()
        {

        }
    }
}