using UnityEngine;
using System;
using Com.IsartDigital.player;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class CheckPoint : MonoBehaviour
    {
        public static Action<Vector3> OnCheckPointChange { get; set; }

        private void OnTriggerEnter(Collider pOther)
        {
            if (pOther.GetComponentInParent<PlayerController>() != null)
                OnCheckPointChange?.Invoke(transform.position);
        }
    }
}