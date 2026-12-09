using UnityEngine;
using Com.IsartDigital.CameraBehaviour;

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
        [SerializeField] private float sprintSpeed = 30f;
        [SerializeField] private float maxSpeed = 200f;
        [SerializeField] private float groundDrag;
        [SerializeField] private float jumpForce;
        [SerializeField] private float jumpCooldown;
        [SerializeField] private float airMultiplier;
        [SerializeField] private float rotationSpeed = 10f;

        [Header("Keybinds")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Ground Check")]
        [SerializeField] private float playerHeight;
        [SerializeField] private Transform cameraOrientation;
        [SerializeField] private LayerMask whatIsGround;
        #endregion Serialized Fields

        [SerializeField] private Rigidbody rb;
        #region Private Variables
        private float currentMoveSpeed;
        private bool isGrounded;
        private Vector3 moveDirection;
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
        }

        protected virtual void Update()
        {
            // Ground check
            float lRayLength = playerHeight * HALF_HEIGHT_MULTIPLIER + GROUND_RAY_OFFSET;
            isGrounded = Physics.Raycast(transform.position, Vector3.down, lRayLength, whatIsGround);
            Debug.DrawLine(transform.position, transform.position + Vector3.down * lRayLength);

            MyInput();
            SpeedControl();

            // Handle drag
            if (isGrounded)
                rb.linearDamping = groundDrag;
            else
                rb.linearDamping = 0f;
        }


        private void FixedUpdate()
        {
            MovePlayer();
        }

        private void MyInput()
        {
            InputActionMap lPlayerMap = inputActions.FindActionMap("Player");
            if (lPlayerMap == null) return;

            // Movement
            Vector2 lStickDirection = lPlayerMap.FindAction("Move").ReadValue<Vector2>();
            horizontalInput = lStickDirection.x;
            verticalInput = lStickDirection.y;

            // Jump
            if (lPlayerMap.FindAction("Jump").IsPressed() && isGrounded)
                Jump();
        }

        private void MovePlayer()
        {
            if (cameraOrientation == null) return;

            // Get camera forward and right vectors, flattened on the horizontal plane (Y = 0)
            Vector3 lCamForward = cameraOrientation.forward;
            Vector3 lCamRight = cameraOrientation.right;

            lCamForward.y = 0f;
            lCamRight.y = 0f;

            lCamForward.Normalize();
            lCamRight.Normalize();

            // Calculate movement direction relative to camera
            moveDirection = lCamForward * verticalInput + lCamRight * horizontalInput;

            // Rotate the player smoothly towards the movement direction for a 3D TPS feel
            if (moveDirection != Vector3.zero)
            {
                Quaternion lTargetRotation = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, lTargetRotation, Time.fixedDeltaTime * rotationSpeed);
            }

            // Apply movement force on ground
            if (isGrounded)
                rb.AddForce(moveDirection.normalized * currentMoveSpeed * FORCE_MULTIPLIER, ForceMode.Force);

            // Apply movement force in air
            else if (!isGrounded)
                rb.AddForce(moveDirection.normalized * currentMoveSpeed * FORCE_MULTIPLIER * airMultiplier, ForceMode.Force);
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

        private void Jump()
        {
            // Reset Y velocity before jumping
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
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