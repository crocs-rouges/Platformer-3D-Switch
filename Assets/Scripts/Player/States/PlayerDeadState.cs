using UnityEngine;
using Com.IsartDigital.StateMachine;
using Com.IsartDigital.player;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class PlayerDeadState : IState
    {
        private Rigidbody rb;
        private PlayerController player;


        public PlayerDeadState(PlayerController pPlayer, Rigidbody pRB)
        {
            player = pPlayer;
            rb = pRB;
        }

        public void EnterState()
        {
            player.canMove = false;
        }

        public void ExitState()
        {
            player.canMove = true;
        }

        public void UpdateState()
        {
            rb.linearVelocity = Vector3.zero;
        }
    }
}