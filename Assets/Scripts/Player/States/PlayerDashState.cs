using UnityEngine;
using System;
using Com.IsartDigital.StateMachine;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class PlayerDashState : IState
    {
        private Rigidbody rb;
        private PlayerController player;
        private float dashDirection;

        public PlayerDashState(PlayerController pPlayer, Rigidbody pRB)
        {
            player = pPlayer;
            rb = pRB;
        }

        public void SetUp(float pDashDirection)
        {
            dashDirection = pDashDirection;
        }

        public void EnterState()
        {
            if (player.coyoteTimeTimer > 0) return; //Do Jump instead
            if (player.numberOfDash <= 0) return;

            Vector3 lDashDirection = new Vector3(dashDirection, 0, 1);
            lDashDirection = rb.transform.rotation * lDashDirection;

            rb.AddForce(lDashDirection * player.dashForce, ForceMode.Impulse);
            // Jump
            rb.AddForce(rb.transform.up * player.dashJumpForce, ForceMode.Impulse);
            player.numberOfDash--;
        }
        public void UpdateState()
        {

        }
        public void ExitState()
        {

        }
    }
}