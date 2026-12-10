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
        [SerializeField] private Transform cameraOrientation;
        [SerializeField] private Rigidbody rb;
        [SerializeField] private GameObject skateVisual;
        [SerializeField] private GameObject deck;

        private const float FORCE_MULTIPLIER = 10f;

        [Header("Movement")]
        [SerializeField] private float minSpeed = 10f;
        [SerializeField] private float maxSpeed = 200f;
        [SerializeField] private float groundDrag;
        [SerializeField] private float maxDeckTiltAngle = 15f;
        private Vector2 currentStickDirection;
        private float currentMoveSpeed;
        private Vector3 currentMoveDirection;
        private Vector3 targetMoveDirection;

        [Header("Jump")]
        [SerializeField] private float jumpForce;
        [SerializeField] private float jumpCooldown;
        [SerializeField] private float airMultiplier;
        [SerializeField] private float rotationSpeed = 10f;
        [SerializeField] private float cameraRotationPlayerSmoothFactor = 80f;

        [Header("Ground Check")]
        [SerializeField] private float playerHeight;
        [SerializeField] private LayerMask whatIsGround;
        private const float GROUND_RAY_OFFSET = 0.3f;
        private const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        private bool isGrounded;



        protected virtual void Start()
        {
            rb ??= GetComponent<Rigidbody>();
            CameraRotateAround.OnTargetChange?.Invoke(gameObject);

            rb.freezeRotation = true;

            currentMoveSpeed = minSpeed;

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

            // Tilt Deck
            float lTiltAngle = currentStickDirection.x * currentMoveSpeed;
            lTiltAngle = Mathf.Clamp(lTiltAngle, -maxDeckTiltAngle, maxDeckTiltAngle);
            deck.transform.localEulerAngles = new Vector3(0, 0, lTiltAngle);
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
            currentStickDirection.y = 1;
            targetMoveDirection = lCamForward * currentStickDirection.y + lCamRight * currentStickDirection.x;
            currentMoveDirection = Vector3.Lerp(currentMoveDirection, targetMoveDirection, UsefulValues.GetSmoothFactor(cameraRotationPlayerSmoothFactor));

            // Rotate the player smoothly towards the movement direction
            if (targetMoveDirection != Vector3.zero)
            {
                Quaternion lTargetRotation = Quaternion.LookRotation(lCamForward.normalized * 0.2f, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, lTargetRotation, Time.fixedDeltaTime * rotationSpeed);
            }

            // Rotate Visual
            if (targetMoveDirection != Vector3.zero)
            {
                Quaternion lTargetRotation = Quaternion.LookRotation(currentMoveDirection.normalized * 0.2f, Vector3.up);
                skateVisual.transform.rotation = Quaternion.Slerp(transform.rotation, lTargetRotation, Time.fixedDeltaTime * rotationSpeed);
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