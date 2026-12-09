using UnityEngine;
using Com.IsartDigital.CameraBehaviour;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private Rigidbody rb;

        protected virtual void Start()
        {
            rb ??= GetComponent<Rigidbody>();
            CameraRotateAround.OnTargetChange?.Invoke(gameObject);

            // Receive Inputs
        }

        protected virtual void Update()
        {

        }
        #region Movement
        private void TryMove()
        {

        }

        protected virtual void Move()
        {

        }
        #endregion
        #region Jump
        private void TryJump()
        {

        }
        protected virtual void Jump()
        {

        }
        #endregion
        #region Wall Jump
        private void TryWallJump()
        {

        }
        protected virtual void WallJump()
        {

        }
        #endregion
    }
}