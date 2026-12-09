using UnityEngine;
using Com.IsartDigital.CameraBehaviour;
using Com.IsartDigital.Input;
using Com.IsartDigital.Utils;

// Author : Romain Chevalier

namespace Com.IsartDigital
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {

        #region Constants
        private const float FORCE_MULTIPLIER = 10f;
        private const float GROUND_RAY_OFFSET = 0.3f;
        private const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        #endregion Constants

        #region Serialized Fields
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 10f;
        [SerializeField] private float minSpeed = 10f;
        [SerializeField] private float maxSpeed = 200f;
        [SerializeField] private float groundDrag;
        [SerializeField] private float jumpForce;
        [SerializeField] private float jumpCooldown;
        [SerializeField] private float airMultiplier;
        [SerializeField] private float rotationSpeed = 10f;
        [SerializeField] private float cameraRotationPlayerSmoothFactor = 80f;
        private Vector2 currentStickDirection;

        [Header("Ground Check")]
        [SerializeField] private float playerHeight;
        [SerializeField] private Transform cameraOrientation;
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private Rigidbody rb;
        #endregion Serialized Fields

        #region Private Variables
        private float currentMoveSpeed;
        private bool isGrounded;
        private Vector3 currentMoveDirection;
        private Vector3 targetMoveDirection;
        #endregion


        protected virtual void Start()
        {
            rb ??= GetComponent<Rigidbody>();
            CameraRotateAround.OnTargetChange?.Invoke(gameObject);

            rb.freezeRotation = true;

            currentMoveSpeed = walkSpeed;

            if (cameraOrientation == null && Camera.main != null)
                cameraOrientation = Camera.main.transform;

            // Receive Inputs
            InputManager.OnPlayerMovement += SetMovementDirection;
            InputManager.OnPlayerJump += TryJump;
        }

        private void SetMovementDirection(Vector2 pDirection) => currentStickDirection = pDirection;

        protected virtual void Update()
        {
            // Ground check
            float lRayLength = playerHeight * HALF_HEIGHT_MULTIPLIER + GROUND_RAY_OFFSET;
            isGrounded = Physics.Raycast(transform.position, Vector3.down, lRayLength, whatIsGround);
            Debug.DrawLine(transform.position, transform.position + Vector3.down * lRayLength);

            SpeedControl();

            // Handle drag
            if (isGrounded) rb.linearDamping = groundDrag;
            else rb.linearDamping = 0f;

            // Send Speed to Camera
            float lSpeedValue = Mathf.InverseLerp(minSpeed, maxSpeed, currentMoveSpeed);
            CameraController.OnCameraZoomChangeFactor?.Invoke(lSpeedValue);
        }


        private void FixedUpdate()
        {
            TryMove();
        }

        private void SpeedControl()
        {
            Vector3 lFlatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            // Limit velocity if needed
            if (lFlatVel.magnitude > currentMoveSpeed)
            {
                Vector3 lLimitedVel = lFlatVel.normalized * currentMoveSpeed;
                rb.linearVelocity = new Vector3(lLimitedVel.x, rb.linearVelocity.y, lLimitedVel.z);
            }
        }
        #region Movement
        private void TryMove()
        {
            if (cameraOrientation == null) return;
            Move();
        }

        protected virtual void Move()
        {
            // Get camera forward and right vectors
            Vector3 lCamForward = cameraOrientation.forward;
            Vector3 lCamRight = cameraOrientation.right;

            lCamForward.y = 0f;
            lCamRight.y = 0f;

            lCamForward.Normalize();
            lCamRight.Normalize();

            // Calculate movement direction relative to camera
            targetMoveDirection = lCamForward * currentStickDirection.y + lCamRight * currentStickDirection.x;
            currentMoveDirection = Vector3.Lerp(currentMoveDirection, targetMoveDirection, UsefulValues.GetSmoothFactor(cameraRotationPlayerSmoothFactor));

            // Rotate the player smoothly towards the movement direction
            if (targetMoveDirection != Vector3.zero)
            {
                Quaternion lTargetRotation = Quaternion.LookRotation(targetMoveDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, lTargetRotation, Time.fixedDeltaTime * rotationSpeed);
            }

            // Apply movement force on ground
            if (isGrounded)
                rb.AddForce(currentMoveDirection.normalized * currentMoveSpeed * FORCE_MULTIPLIER, ForceMode.Force);

            // Apply movement force in air
            else if (!isGrounded)
                rb.AddForce(currentMoveDirection.normalized * currentMoveSpeed * FORCE_MULTIPLIER * airMultiplier, ForceMode.Force);
        }
        #endregion
        #region Jump
        private void TryJump()
        {
            if (!isGrounded) return;
            Jump();
        }
        protected virtual void Jump()
        {
            // Reset Y velocity before jumping
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
        }
        #endregion
        #region Wall Jump
        private void TryWallJump()
        {
            WallJump();
        }
        protected virtual void WallJump()
        {

        }
        #endregion
    }
}