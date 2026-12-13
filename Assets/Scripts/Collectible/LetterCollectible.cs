using UnityEngine;
using System;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    public class LetterCollectible : Collectible
    {

        protected override void Collect()
        {
            base.Collect();
            OnLetterCollect?.Invoke();
        }
    }
}