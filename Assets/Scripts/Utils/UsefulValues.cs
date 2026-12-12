using DG.Tweening;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.Utils
{
    public static class UsefulValues
    {
        public const float ANGLE = 90f;

        public static void PlayParticle(ParticleSystem pParticle)
        {
            pParticle.Stop();
            pParticle.Play();
        }

        public static void SyncParticleSimulationSpeed(ParticleSystem pParticle, float pSpeed)
        {
            if (pParticle == null) return;

            ParticleSystem.MainModule lMain = pParticle.main;
            lMain.simulationSpeed = pSpeed;
        }

        public static Tween CreateRotateAroundTween(
            Transform pTarget,
            Vector3 pPivot,
            Vector3 pAxis,
            float pFromAngle,
            float pToAngle,
            float pDuration,
            Ease pEase)
        {
            float lCurrentAngle = pFromAngle;
            return DOVirtual.Float(pFromAngle, pToAngle, pDuration, pAngle =>
            {
                float lDelta = pAngle - lCurrentAngle;
                lCurrentAngle = pAngle;
                pTarget.RotateAround(pPivot, pAxis, lDelta);
            }).SetEase(pEase);
        }

        public static void ResetLocalTransform(Transform pTarget)
        {
            if (pTarget == null) return;
            pTarget.localPosition = Vector3.zero;
            pTarget.localRotation = Quaternion.identity;
            pTarget.localScale = Vector3.one;
        }

        public static Vector3Int GetCardinal(Vector3 pNormal)
        {
            float lAbsX = Mathf.Abs(pNormal.x);
            float lAbsY = Mathf.Abs(pNormal.y);
            float lAbsZ = Mathf.Abs(pNormal.z);

            if (lAbsX >= lAbsY && lAbsX >= lAbsZ)
                return pNormal.x >= 0f ? Vector3Int.right : Vector3Int.left;
            if (lAbsY >= lAbsX && lAbsY >= lAbsZ)
                return pNormal.y >= 0f ? Vector3Int.up : Vector3Int.down;

            return pNormal.z >= 0f ? Vector3Int.forward : Vector3Int.back;
        }

        public static float GetSmoothFactor(float pSpeed) => 1f - Mathf.Exp(-Mathf.Max(0f, pSpeed) * Time.deltaTime);

        public static float GetFixedSmoothFactor(float pSpeed) => 1f - Mathf.Exp(-Mathf.Max(0f, pSpeed) * Time.fixedDeltaTime);
    }
}