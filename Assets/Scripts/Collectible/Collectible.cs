using UnityEngine;
using System;
using Com.IsartDigital.player;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class Collectible : MonoBehaviour
    {
        public static Action OnLetterCollect { get; set; }
        public static Action OnWheelCollect { get; set; }

        [Header("Animation")]
        [SerializeField] private float rotationSpeed;
        [SerializeField] private float heightOscilation;

        private void OnTriggerEnter(Collider pOther)
        {
            if (pOther.TryGetComponent(out PlayerController lPlayer)) Collect();
            Destroy(gameObject);

        }

        protected virtual void Collect()
        {

        }
    }
}