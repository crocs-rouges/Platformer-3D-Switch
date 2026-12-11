using UnityEngine;
using Com.IsartDigital.Input;
using Com.IsartDigital.Utils;
using Com.IsartDigital.StateMachine;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraOrientation;
        public Rigidbody rb;
        public GameObject skateVisual;
        public GameObject deck;
        public Vector3 groundNormal = Vector3.up;
        public bool isGrounded;

        [Header("Gravity")]
        public float gravityForce = 9.8f;
        public float gravityMultiply = 1f;
        public float gravityPullMultiply = 3f;

        [Header("Acceleration")]
        public float downhillAcceleration = 20f;
        public float uphillDecceleration = 10f;
        public float wallRecoveryAcceleration = 25f;
        public const float GROUND_ANGLE_THRESHOLD = 0.05f;
        public const float WALL_DOT_THRESHOLD = -0.15f;
        public const float MIN_SPEED_EPSILON_SQR = 0.0001f;

        [Header("Movement")]
        public float minSpeed = 10f;
        public float maxSpeed = 200f;
        public float groundDrag;
        public float minSkateRotationAmplitude = 0.2f;
        public float maxSkateRotationAmplitude = 0.9f;
        /// <summary>
        /// 1 is skate looking in move Direction
        /// </summary>
        public float skateVisualRotationAmplitude = 0.4f;
        public const float FORCE_MULTIPLIER = 10f;
        public Vector2 currentStickDirection;
        public float currentMoveSpeed;
        public Vector3 currentMoveDirection;
        public Vector3 targetMoveDirection;
        public bool canMove = true;

        [Header("Tuck")]
        public bool isTuck = false;

        [Header("Jump")]
        public float jumpForce = 25f;
        public float jumpCooldown = 0.3f;
        public float airMultiplier = 0.2f;
        public float rotationSpeed = 10f;
        public float cameraRotationPlayerSmoothFactor = 80f;
        public float jumpCoyoteTime = 0.3f;
        public float coyoteTimeTimer;
        public float jumpCoolDownTimer;
        public bool hasJump;

        [Header("Dash")]
        public int dashNumber = 2;
        public float dashForce = 50f;
        public float forwardDashMultiplier = 1.5f;
        public float dashJumpForce = 8f;
        public float timeBeforeNewDash = 0.3f;
        public int numberOfDash;
        public float dashCoolDown;

        [Header("Ground Check")]
        public float playerHeight;
        public LayerMask whatIsGround;
        public float groundRaySampleOffset = 1.35f;
        public float slopeAlignSpeed = 12f;
        public float airAlignSpeed = 4f;
        public float minWalkableNormalY = 0.2f;
        public const float GROUND_RAY_OFFSET = 0.3f;
        public const float GROUND_RAY_START_HEIGHT = 0.25f;
        public const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        public static readonly float[] groundRaySigns = { -1f, 0f, 1f };

        public bool isBlockedByWall;
        public Vector3 collisionNormalSum;
        public int collisionNormalCount;

        [Header("State Machine")]
        public PlayerGroundState groundState;
        public PlayerAirState airState;
        public StateMachineManager stateMachineManager;

        [Header("Input Buffer")]
        [SerializeField] private float inputBufferDuration = 0.15f;
        private float jumpBufferTimer;
        private float dashBufferTimer;
        private float bufferedDashDirection;
        private bool tuckRequested;

        public bool HasJumpBuffer => jumpBufferTimer > 0f;
        public bool HasDashBuffer => dashBufferTimer > 0f;
        public bool HasTuckRequest => tuckRequested;
        public float BufferedDashDirection => bufferedDashDirection;


        public float ActualMoveSpeed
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
            InputManager.OnPlayerJump += BufferJump;
            InputManager.OnPlayerDash += BufferDash;
            InputManager.OnPlayerTuck += BufferTuck;

            groundState = new PlayerGroundState(this, rb);
            airState = new PlayerAirState(this, rb);

            stateMachineManager = new StateMachineManager();
            stateMachineManager.ChangeState(airState);
        }

        private void SetMovementDirection(Vector2 pDirection)
        {
            if (!canMove) return;
            currentStickDirection = pDirection;
        }

        protected virtual void FixedUpdate()
        {
            UpdateInputBuffer();
            UpdateMoveDirection();
            UpdateGroundCheck();

            stateMachineManager.UpdateState();

            UpdateCurrentMoveSpeed();
            ApplyGravity();

            TryTuck();
        }
        #endregion
        #region Ground Check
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
        #region Movement
        private void TryMove()
        {
            if (cameraOrientation == null) return;
            UpdateMoveDirection();
        }

        protected virtual void UpdateMoveDirection()
        {
            if (cameraOrientation == null) return;

            // Get camera forward and right vectors
            Vector3 lCamForward = cameraOrientation.forward;
            Vector3 lCamRight = cameraOrientation.right;

            lCamForward.y = 0f;
            lCamRight.y = 0f;

            lCamForward.Normalize();
            lCamRight.Normalize();

            // Calculate movement direction relative to camera
            targetMoveDirection = lCamForward + lCamRight * currentStickDirection.x;
            currentMoveDirection = Vector3.Lerp(currentMoveDirection, targetMoveDirection, UsefulValues.GetSmoothFactor(cameraRotationPlayerSmoothFactor));
        }
        private void UpdateCurrentMoveSpeed()
        {
            if (isBlockedByWall)
            {
                currentMoveSpeed = Mathf.Min(currentMoveSpeed, ActualMoveSpeed);
                isBlockedByWall = false;
                return;
            }
        }

        public void RotatePlayer(Vector3 pForward, Vector3 pUp)
        {
            if (pForward.sqrMagnitude < 0.001f) return;

            float lRotationFactor = 1f - Mathf.Exp(-Mathf.Max(0f, rotationSpeed) * Time.fixedDeltaTime);
            Quaternion lTargetRotation = Quaternion.LookRotation(pForward.normalized, pUp);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, lTargetRotation, lRotationFactor));
        }

        public void RotateSkateVisuals(Vector3 pForward, Vector3 pMoveDirection, Vector3 pUp)
        {
            if (skateVisual == null || pForward.sqrMagnitude < 0.001f
                || pMoveDirection.sqrMagnitude < 0.001f) return;

            float lRotationFactor = 1f - Mathf.Exp(-Mathf.Max(0f, rotationSpeed) * Time.fixedDeltaTime);
            float lLocalYaw = Vector3.SignedAngle(pForward.normalized, pMoveDirection.normalized, pUp);

            skateVisualRotationAmplitude = Mathf.InverseLerp(minSpeed, 60f, currentMoveSpeed);
            skateVisualRotationAmplitude = Mathf.Clamp(skateVisualRotationAmplitude,
                minSkateRotationAmplitude, maxSkateRotationAmplitude);

            lLocalYaw *= skateVisualRotationAmplitude;

            Quaternion lTargetVisualLocalRotation = Quaternion.Euler(0f, lLocalYaw, 0f);
            skateVisual.transform.localRotation = Quaternion.Slerp(
                skateVisual.transform.localRotation, lTargetVisualLocalRotation, lRotationFactor);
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
        #region Input Buffer
        private void UpdateInputBuffer()
        {
            if (jumpBufferTimer > 0f) jumpBufferTimer -= Time.fixedDeltaTime;
            if (dashBufferTimer > 0f) dashBufferTimer -= Time.fixedDeltaTime;
        }

        private void BufferJump()
        {
            jumpBufferTimer = inputBufferDuration;
        }

        private void BufferDash(float pDashDirection)
        {
            dashBufferTimer = inputBufferDuration;
            bufferedDashDirection = pDashDirection;
        }

        private void TryWallJump()
        {
            WallJump();
        }

        protected virtual void WallJump()
        {

        }

        private void BufferTuck()
        {
            tuckRequested = true;

            // isTuck = !isTuck;
            // if (isTuck)
            // {
            //     gravityMultiply = gravityPullMultiply;
            //     Tuck();
            // }
            // else
            // {
            //     gravityMultiply = 1f;
            //     skateVisual.transform.localScale = Vector3.one;
            // }
        }

        private void TryTuck()
        {
            if (!tuckRequested) return;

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

            PlayerEvent.OnPlayerTuck?.Invoke(isTuck);
            ConsumeTuckRequest();
        }

        protected virtual void Tuck()
        {
            if (!isTuck) return;

            // Squash for Tuck
            Vector3 lSquash = new Vector3(1f, 0.5f, 1f);
            skateVisual.transform.localScale = lSquash;
        }


        public void ConsumeJumpBuffer()
        {
            jumpBufferTimer = 0f;
        }

        public void ConsumeDashBuffer()
        {
            dashBufferTimer = 0f;
        }

        public void ConsumeTuckRequest()
        {
            tuckRequested = false;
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