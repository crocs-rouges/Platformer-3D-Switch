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
        private Vector3 groundNormal = Vector3.up;

        [Header("Gravity")]
        [SerializeField] private float gravityForce = 9.8f;
        [SerializeField] private float gravityMultiply = 1f;
        [SerializeField] private float gravityPullMultiply = 3f;

        [Header("Acceleration")]
        [SerializeField] private float downhillAcceleration = 20f;
        [SerializeField] private float uphillDecceleration = 10f;
        private const float GROUND_ANGLE_THRESHOLD = 0.05f;

        [Header("Movement")]
        [SerializeField] private float minSpeed = 10f;
        [SerializeField] private float maxSpeed = 200f;
        [SerializeField] private float groundDrag;
        [SerializeField] private float maxDeckTiltAngle = 15f;
        private const float FORCE_MULTIPLIER = 10f;
        private Vector2 currentStickDirection;
        private float currentMoveSpeed;
        private Vector3 currentMoveDirection;
        private Vector3 targetMoveDirection;

        [Header("Tuck")]
        private bool isTuck = false;
        // Add Camera Option

        [Header("Jump")]
        [SerializeField] private float jumpForce;
        [SerializeField] private float jumpCooldown;
        [SerializeField] private float airMultiplier;
        [SerializeField] private float rotationSpeed = 10f;
        [SerializeField] private float cameraRotationPlayerSmoothFactor = 80f;

        [Header("Ground Check")]
        [SerializeField] private float playerHeight;
        [SerializeField] private LayerMask whatIsGround;
        [SerializeField] private float groundRaySampleOffset = 1.35f;
        [SerializeField] private float slopeAlignSpeed = 12f;
        [SerializeField] private float airAlignSpeed = 4f;
        [SerializeField] private float minWalkableNormalY = 0.2f;
        private const float GROUND_RAY_OFFSET = 0.3f;
        private const float GROUND_RAY_START_HEIGHT = 0.25f;
        private const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        private static readonly float[] groundRaySigns = { -1f, 0f, 1f };
        private bool isGrounded;
        private Vector3 collisionNormalSum;
        private int collisionNormalCount;

        protected virtual void Start()
        {
            rb ??= GetComponent<Rigidbody>();
            CameraRotateAround.OnTargetChange?.Invoke(gameObject);

            rb.freezeRotation = true;

            currentMoveSpeed = 30f;

            if (cameraOrientation == null && Camera.main != null)
                cameraOrientation = Camera.main.transform;

            // Receive Inputs
            InputManager.OnPlayerMovement += SetMovementDirection;
            InputManager.OnPlayerJump += TryJump;
            InputManager.OnPlayerTuck += TryTuck;
        }

        private void SetMovementDirection(Vector2 pDirection) => currentStickDirection = pDirection;

        protected virtual void Update()
        {
            // Handle drag
            if (isGrounded) rb.linearDamping = groundDrag;
            else rb.linearDamping = 0f;

            // Send Speed to Camera
            float lSpeedValue = Mathf.InverseLerp(minSpeed, maxSpeed, currentMoveSpeed);
            CameraController.OnCameraZoomChangeFactor?.Invoke(lSpeedValue);

            // Tilt Deck
            float lTiltAngle = -currentStickDirection.x * currentMoveSpeed;
            lTiltAngle = Mathf.Clamp(lTiltAngle, -maxDeckTiltAngle, maxDeckTiltAngle);
            deck.transform.localEulerAngles = new Vector3(0, 0, lTiltAngle);
        }


        private void FixedUpdate()
        {
            UpdateGroundCheck();
            TryMove();
            ApplyGravity();
            SpeedControl();
            UpdateCurrentMoveSpeed();
        }

        private void UpdateGroundCheck()
        {
            float lRayLength = playerHeight * HALF_HEIGHT_MULTIPLIER + GROUND_RAY_OFFSET + GROUND_RAY_START_HEIGHT;
            Vector3 lRayUp = isGrounded ? transform.up : Vector3.up;
            Vector3 lRayDown = -lRayUp;

            Vector3 lNormalSum = Vector3.zero;
            int lHitCount = 0;

            for (int lIndex = 0; lIndex < groundRaySigns.Length; lIndex++)
            {
                Vector3 lOrigin = transform.position
                    + transform.forward * (groundRaySigns[lIndex] * groundRaySampleOffset)
                    + lRayUp * GROUND_RAY_START_HEIGHT;

                bool lDidHit = Physics.Raycast(lOrigin, lRayDown, out RaycastHit lHit, lRayLength, whatIsGround);
                Debug.DrawRay(lOrigin, lRayDown * lRayLength, lDidHit ? Color.green : Color.red);

                if (lDidHit)
                {
                    lNormalSum += lHit.normal;
                    lHitCount++;
                }
            }

            if (lHitCount == 0 && lRayUp != Vector3.up)
            {
                Vector3 lFallbackOrigin = transform.position + Vector3.up * GROUND_RAY_START_HEIGHT;
                if (Physics.Raycast(lFallbackOrigin, Vector3.down, out RaycastHit lFallbackHit, lRayLength, whatIsGround))
                {
                    lNormalSum = lFallbackHit.normal;
                    lHitCount = 1;
                }
            }

            if (collisionNormalCount > 0)
            {
                lNormalSum += (collisionNormalSum / collisionNormalCount).normalized;
                lHitCount++;
                collisionNormalSum = Vector3.zero;
                collisionNormalCount = 0;
            }

            isGrounded = lHitCount > 0;
            Vector3 lTargetNormal = isGrounded ? (lNormalSum / lHitCount).normalized : Vector3.up;
            float lAlignSpeed = isGrounded ? slopeAlignSpeed : airAlignSpeed;
            float lAlignFactor = 1f - Mathf.Exp(-Mathf.Max(0f, lAlignSpeed) * Time.fixedDeltaTime);
            groundNormal = Vector3.Slerp(groundNormal, lTargetNormal, lAlignFactor).normalized;
            Debug.DrawRay(transform.position, groundNormal * 2f, Color.cyan);
        }

        private void OnCollisionStay(Collision pCollision)
        {
            if (((1 << pCollision.gameObject.layer) & whatIsGround.value) == 0) return;

            int lContactCount = pCollision.contactCount;
            for (int lIndex = 0; lIndex < lContactCount; lIndex++)
            {
                Vector3 lContactNormal = pCollision.GetContact(lIndex).normal;
                if (lContactNormal.y < minWalkableNormalY) continue;

                collisionNormalSum += lContactNormal;
                collisionNormalCount++;
            }
        }

        private void SpeedControl()
        {
            Vector3 lFlatVel = rb.linearVelocity;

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

            // Project forward directions onto the current ramp plane
            Vector3 lSlopeCamForward = Vector3.ProjectOnPlane(lCamForward, groundNormal);
            if (lSlopeCamForward.sqrMagnitude < 0.001f)
                lSlopeCamForward = Vector3.ProjectOnPlane(transform.forward, groundNormal);

            Vector3 lSlopeMoveDirection = Vector3.ProjectOnPlane(currentMoveDirection, groundNormal);
            if (lSlopeMoveDirection.sqrMagnitude < 0.001f)
                lSlopeMoveDirection = lSlopeCamForward;

            float lRotationFactor = 1f - Mathf.Exp(-Mathf.Max(0f, rotationSpeed) * Time.fixedDeltaTime);

            // Rotate player smoothly
            if (lSlopeCamForward.sqrMagnitude > 0.001f)
            {
                Quaternion lTargetRotation = Quaternion.LookRotation(lSlopeCamForward.normalized, groundNormal);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, lTargetRotation, lRotationFactor));
            }

            // Rotate visual locally around ramp normal
            if (skateVisual != null && lSlopeCamForward.sqrMagnitude > 0.001f && lSlopeMoveDirection.sqrMagnitude > 0.001f)
            {
                float lLocalYaw = Vector3.SignedAngle(lSlopeCamForward.normalized, lSlopeMoveDirection.normalized, groundNormal);
                Quaternion lTargetVisualLocalRotation = Quaternion.Euler(0f, lLocalYaw, 0f);
                skateVisual.transform.localRotation = Quaternion.Slerp(
                    skateVisual.transform.localRotation,
                    lTargetVisualLocalRotation,
                    lRotationFactor
                );
            }

            // Apply movement force along the ramp on ground
            if (isGrounded)
                rb.AddForce(lSlopeMoveDirection.normalized * currentMoveSpeed * FORCE_MULTIPLIER, ForceMode.Force);

            // Apply movement force in air
            else if (!isGrounded)
                rb.AddForce(currentMoveDirection.normalized * currentMoveSpeed * FORCE_MULTIPLIER * airMultiplier, ForceMode.Force);
        }
        private void UpdateCurrentMoveSpeed()
        {
            if (!isGrounded) return;

            Vector3 lSlopeMoveDirection = Vector3.ProjectOnPlane(currentMoveDirection, groundNormal);
            float lAngleDot = Vector3.Dot(lSlopeMoveDirection.normalized, Vector3.down);

            // Go Down
            if (lAngleDot > GROUND_ANGLE_THRESHOLD)
                currentMoveSpeed += lAngleDot * downhillAcceleration * Time.fixedDeltaTime;

            // Go Up
            else if (lAngleDot < GROUND_ANGLE_THRESHOLD)
                currentMoveSpeed -= Mathf.Abs(lAngleDot) * uphillDecceleration * Time.fixedDeltaTime;

            currentMoveSpeed = Mathf.Clamp(currentMoveSpeed, minSpeed, maxSpeed);
        }
        #endregion
        #region Gravity
        private void ApplyGravity()
        {
            rb.AddForce(Vector3.down * gravityForce * gravityMultiply, ForceMode.Force);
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
        #region Tuck
        private void TryTuck()
        {
            isTuck = !isTuck;
            if (isTuck)
            {
                gravityMultiply = gravityPullMultiply;
                Tuck();
                // Update Camera
            }
            else
            {
                gravityMultiply = 1f;
                // Reset Visual & Camera
                skateVisual.transform.localScale = Vector3.one;
            }
        }

        protected virtual void Tuck()
        {
            if (!isTuck) return;

            // Squash for Tuck
            Vector3 lSquash = new Vector3(1f, 0.5f, 1f);
            skateVisual.transform.localScale = lSquash;
        }
        #endregion
    }
}