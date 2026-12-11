using UnityEngine;
using Com.IsartDigital.Input;
using Com.IsartDigital.Utils;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerControllerNoState : MonoBehaviour
    {
        [SerializeField] protected Transform cameraOrientation;
        [SerializeField] protected Rigidbody rb;
        [SerializeField] protected GameObject skateVisual;
        [SerializeField] protected GameObject deck;
        protected Vector3 groundNormal = Vector3.up;

        [Header("Gravity")]
        [SerializeField] private float gravityForce = 9.8f;
        [SerializeField] protected float gravityMultiply = 1f;
        [SerializeField] private float gravityPullMultiply = 3f;

        [Header("Acceleration")]
        [SerializeField] private float downhillAcceleration = 20f;
        [SerializeField] private float uphillDecceleration = 10f;
        [SerializeField] private float wallRecoveryAcceleration = 25f;
        private const float GROUND_ANGLE_THRESHOLD = 0.05f;
        private const float WALL_DOT_THRESHOLD = -0.15f;
        private const float MIN_SPEED_EPSILON_SQR = 0.0001f;

        [Header("Movement")]
        [SerializeField] protected float minSpeed = 10f;
        [SerializeField] protected float maxSpeed = 200f;
        [SerializeField] protected float groundDrag;
        [SerializeField] protected float minSkateRotationAmplitude = 0.2f;
        [SerializeField] protected float maxSkateRotationAmplitude = 0.9f;
        /// <summary>
        /// 1 is skate looking in move Direction
        /// </summary>
        protected float skateVisualRotationAmplitude = 0.4f;
        private const float FORCE_MULTIPLIER = 10f;
        protected Vector2 currentStickDirection;
        protected float currentMoveSpeed;
        protected Vector3 currentMoveDirection;
        protected Vector3 targetMoveDirection;
        public bool canMove = true;

        [Header("Tuck")]
        protected bool isTuck = false;

        [Header("Jump")]
        [SerializeField] protected float jumpForce = 25f;
        [SerializeField] protected float jumpCooldown = 0.3f;
        [SerializeField] protected float airMultiplier = 0.2f;
        [SerializeField] protected float rotationSpeed = 10f;
        [SerializeField] protected float cameraRotationPlayerSmoothFactor = 80f;
        [SerializeField] private float jumpCoyoteTime = 0.3f;
        private float coyoteTimeTimer;
        private float jumpCoolDownTimer;
        private bool hasJump;

        [Header("Dash")]
        [SerializeField] private int dashNumber = 2;
        [SerializeField] private float dashForce = 50f;
        [SerializeField] private float dashJumpForce = 8f;
        [SerializeField] private float timeBeforeNewDash = 0.3f;
        private int numberOfDash;
        private float dashCoolDown;

        [Header("Ground Check")]
        [SerializeField] protected float playerHeight;
        [SerializeField] protected LayerMask whatIsGround;
        [SerializeField] protected float groundRaySampleOffset = 1.35f;
        [SerializeField] protected float slopeAlignSpeed = 12f;
        [SerializeField] protected float airAlignSpeed = 4f;
        [SerializeField] protected float minWalkableNormalY = 0.2f;
        private const float GROUND_RAY_OFFSET = 0.3f;
        private const float GROUND_RAY_START_HEIGHT = 0.25f;
        private const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        private static readonly float[] groundRaySigns = { -1f, 0f, 1f };
        protected bool isGrounded;
        protected bool isBlockedByWall;
        private Vector3 collisionNormalSum;
        private int collisionNormalCount;

        protected float ActualMoveSpeed
        {
            get
            {
                if (rb == null) return 0f;

                Vector3 lActualSpeed = isGrounded
                    ? Vector3.ProjectOnPlane(rb.linearVelocity, groundNormal)
                    : new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

                return lActualSpeed.sqrMagnitude < MIN_SPEED_EPSILON_SQR ? 0f : lActualSpeed.magnitude;
            }
        }
        #region MonoBehaviour
        protected virtual void Start()
        {
            rb ??= GetComponent<Rigidbody>();
            rb.freezeRotation = true;

            CameraController.OnCameraChangeTarget?.Invoke(transform);
            numberOfDash = dashNumber;

            currentMoveSpeed = 30f;

            if (cameraOrientation == null && Camera.main != null)
                cameraOrientation = Camera.main.transform;

            // Receive Inputs
            InputManager.OnPlayerMovement += SetMovementDirection;
            InputManager.OnPlayerJump += TryJump;
            InputManager.OnPlayerTuck += TryTuck;
            InputManager.OnPlayerDash += TryDash;
        }

        private void SetMovementDirection(Vector2 pDirection)
        {
            if (!canMove) return;
            currentStickDirection = pDirection;
        }

        protected virtual void Update()
        {
            if (!canMove)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            // Handle drag
            if (isGrounded) rb.linearDamping = groundDrag;
            else rb.linearDamping = 0f;


            if (isGrounded) jumpCoolDownTimer -= Time.deltaTime;
            else coyoteTimeTimer -= Time.deltaTime;
        }

        protected virtual void FixedUpdate()
        {
            UpdateGroundCheck();
            UpdateCurrentMoveSpeed();
            TryMove();
            ApplyGravity();
            SpeedControl();
        }
        #endregion
        #region Ground Check
        private void UpdateGroundCheck()
        {
            bool lPreviousGround = isGrounded;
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


            // Enter Ground
            if (lPreviousGround == isGrounded) return;
            if (isGrounded) EnterGround();
            else ExitGround();
        }
        private void EnterGround()
        {
            coyoteTimeTimer = jumpCoyoteTime;
            numberOfDash = dashNumber;
            jumpCoolDownTimer = jumpCooldown;
            hasJump = false;
        }

        private void ExitGround()
        {
        }
        #endregion
        #region Collision
        private void OnCollisionEnter(Collision pCollision) => ProcessCollision(pCollision);

        private void OnCollisionStay(Collision pCollision) => ProcessCollision(pCollision);

        private void ProcessCollision(Collision pCollision)
        {
            bool lIsGroundLayer = ((1 << pCollision.gameObject.layer) & whatIsGround.value) != 0;
            Vector3 lMoveDir = currentMoveDirection.sqrMagnitude > 0.001f
                ? currentMoveDirection.normalized
                : transform.forward;

            int lContactCount = pCollision.contactCount;
            for (int lIndex = 0; lIndex < lContactCount; lIndex++)
            {
                Vector3 lContactNormal = pCollision.GetContact(lIndex).normal;

                if (lContactNormal.y >= minWalkableNormalY)
                {
                    if (lIsGroundLayer)
                    {
                        collisionNormalSum += lContactNormal;
                        collisionNormalCount++;
                    }
                    continue;
                }

                if (Vector3.Dot(lMoveDir, lContactNormal) < WALL_DOT_THRESHOLD)
                    isBlockedByWall = true;
            }
        }
        #endregion

        private void SpeedControl()
        {
            if (isGrounded)
            {
                Vector3 lSlopeVel = Vector3.ProjectOnPlane(rb.linearVelocity, groundNormal);
                if (lSlopeVel.magnitude > currentMoveSpeed)
                {
                    Vector3 lNormalVel = Vector3.Project(rb.linearVelocity, groundNormal);
                    rb.linearVelocity = lSlopeVel.normalized * currentMoveSpeed + lNormalVel;
                }
                return;
            }

            Vector3 lFlatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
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

            // Forward direction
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

                skateVisualRotationAmplitude = Mathf.InverseLerp(minSpeed, 60f, currentMoveSpeed);
                skateVisualRotationAmplitude = Mathf.Clamp(skateVisualRotationAmplitude, minSkateRotationAmplitude, maxSkateRotationAmplitude);
                lLocalYaw *= skateVisualRotationAmplitude;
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
            if (isBlockedByWall)
            {
                currentMoveSpeed = Mathf.Min(currentMoveSpeed, ActualMoveSpeed);
                isBlockedByWall = false;
                return;
            }

            if (!isGrounded) return;

            if (currentMoveSpeed < minSpeed)
            {
                currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, minSpeed, wallRecoveryAcceleration * Time.fixedDeltaTime);
                return;
            }

            Vector3 lSlopeMoveDirection = Vector3.ProjectOnPlane(currentMoveDirection, groundNormal);
            float lAngleDot = Vector3.Dot(lSlopeMoveDirection.normalized, Vector3.down);

            // Go Down
            if (lAngleDot > GROUND_ANGLE_THRESHOLD)
                currentMoveSpeed += lAngleDot * downhillAcceleration * Time.fixedDeltaTime;

            // Go Up
            else if (lAngleDot < -GROUND_ANGLE_THRESHOLD)
                currentMoveSpeed -= Mathf.Abs(lAngleDot) * uphillDecceleration * Time.fixedDeltaTime;

            currentMoveSpeed = Mathf.Clamp(currentMoveSpeed, minSpeed, maxSpeed);
        }
        #endregion
        #region Gravity
        private void ApplyGravity()
        {
            Vector3 lSlopeMoveDirection = Vector3.ProjectOnPlane(currentMoveDirection, groundNormal);
            float lAngleDot = Vector3.Dot(lSlopeMoveDirection.normalized, Vector3.down);

            if (lAngleDot > -GROUND_ANGLE_THRESHOLD || (lAngleDot < GROUND_ANGLE_THRESHOLD))
                rb.AddForce(Vector3.down * gravityForce, ForceMode.Force);
            else rb.AddForce(Vector3.down * gravityForce * gravityMultiply, ForceMode.Force);
        }
        #endregion
        #region Jump
        private void TryJump()
        {
            if ((!isGrounded && coyoteTimeTimer <= 0) || hasJump)
            {
                TryDash(currentStickDirection.x);
                return;
            }
            if (jumpCoolDownTimer > 0) return;
            Jump();
        }
        protected virtual void Jump()
        {
            hasJump = true;
            // Reset Y velocity before jumping
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
        }
        #endregion
        #region Dash
        private void TryDash(float pDashDirection)
        {
            // if (numberOfDash != dashNumber && dashCoolDown > 0) return;
            // Input Buffer



            if (isGrounded) return;
            if (coyoteTimeTimer > 0) return; //Do Jump instead
            if (numberOfDash <= 0) return;
            Dash(pDashDirection);
        }

        protected virtual void Dash(float pDashDirection)
        {

            Vector3 lDashDirection = new Vector3(pDashDirection, 0, 1);
            lDashDirection = transform.rotation * lDashDirection;

            rb.AddForce(lDashDirection * dashForce, ForceMode.Impulse);
            // Jump
            rb.AddForce(transform.up * dashJumpForce, ForceMode.Impulse);
            numberOfDash--;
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
            }
            else
            {
                gravityMultiply = 1f;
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
        #region Kill
        public void Kill()
        {
            canMove = false;
        }
        #endregion
    }
}