using System;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public static class PlayerEvent
    {
        public static Action OnPlayerJump { get; set; }
        public static Action<float> OnPlayerDash { get; set; }
        public static Action OnPlayerLand { get; set; }
        /// <summary>
        /// if player goes beyond a certain speed add speed effect
        /// </summary>
        public static Action<bool> OnPlayerSpeedTreshOld { get; set; }
        public static Action<bool> OnPlayerTuck { get; set; }
        public static Action<bool, Vector3> OnPlayerGrapple { get; set; }
        // public static Action OnPlayerSpeedEffect { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
        //     public static Action OnPlayerDash { get; set; }
    }
}