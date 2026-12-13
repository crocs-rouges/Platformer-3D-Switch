using UnityEngine;
using System;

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
            if (pOther.gameObject.tag == "Skate") Collect();
            Destroy(gameObject);

        }

        protected virtual void Collect()
        {

        }
    }
}