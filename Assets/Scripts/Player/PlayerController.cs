using UnityEngine;
using Com.IsartDigital.Input;
using Com.IsartDigital.Utils;
using Com.IsartDigital.StateMachine;
using System;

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
        public Vector3 rawGroundNormal = Vector3.up;
        public bool isGrounded;
        public Vector3 lastGroundNormal = Vector3.up;

        [Header("Gravity")]
        public float gravityForce = 9.8f;
        public float gravityMultiply = 1f;
        public float gravityPullMultiply = 3f;
        public float groundStickForce = 20f;

        [Header("Acceleration")]
        public float downhillAcceleration = 20f;
        public float uphillDecceleration = 10f;
        public float minSpeedAcceleration = 30f;
        public float flatRollingFriction = 0.5f;
        public float overspeedDrag = 2f;
        public float landingBoostMultiplier = 1.05f;
        public float tuckLandingBoostMultiplier = 1.2f;
        public const float GROUND_ANGLE_THRESHOLD = 0.05f;
        public const float MIN_SPEED_EPSILON_SQR = 0.0001f;

        [Header("Movement")]
        public float directionMultiplyer = 0.4f;
        public float startSpeed = 30f;
        public float minSpeed = 10f;
        public float maxSpeed = 200f;
        public float lateralGrip = 12f;
        public float minSkateRotationAmplitude = 0.2f;
        public float maxSkateRotationAmplitude = 0.9f;
        /// <summary>
        /// 1 is skate looking in move Direction
        /// </summary>
        public float skateVisualRotationAmplitude = 0.4f;
        public Vector2 currentStickDirection;
        public Vector3 currentMoveDirection;
        public Vector3 targetMoveDirection;
        public Vector3 lastAirVelocity;
        public bool canMove = true;

        [Header("Tuck")]
        public bool isTuck = false;

        [Header("Jump")]
        public float jumpForce = 25f;
        public float jumpCooldown = 0.3f;
        public float airStrafeAcceleration = 60f;
        public float rotationSpeed = 10f;
        public float cameraRotationPlayerSmoothFactor = 80f;
        public float jumpCoyoteTime = 0.3f;
        public float jumpGroundCheckDelay = 0.1f;
        public float coyoteTimeTimer;
        public float jumpCoolDownTimer;
        public bool hasJump;
        private float jumpGroundCheckTimer;

        [Header("Perfect Jump")]
        public float perfectJumpThreshold = 0.6f;
        public float perfectJumpSpeedMultiply = 0.1f;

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
        public const float GROUND_RAY_OFFSET = 0.15f;
        public const float GROUND_RAY_START_HEIGHT = 0.25f;
        public const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        public static readonly float[] groundRaySigns = { -1f, 0f, 1f };

        public Vector3 collisionNormalSum;
        public int collisionNormalCount;

        [Header("State Machine")]
        public static Action OnKillPlayer { get; set; }
        public static Action OnRespawnPlayer { get; set; }
        public PlayerGroundState groundState;
        public PlayerAirState airState;
        public PlayerDeadState deadState;
        public StateMachineManager stateMachineManager;

        [Header("Input Buffer")]
        [SerializeField] private float inputBufferDuration = 0.15f;
        private float jumpBufferTimer;
        private float dashBufferTimer;
        private float bufferedDashDirection;
        private bool requestedTuckState;
        protected float currentVisualYaw;

        public bool HasJumpBuffer => jumpBufferTimer > 0f;
        public bool HasDashBuffer => dashBufferTimer > 0f;
        public bool HasTuckRequest => requestedTuckState;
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
            rb.useGravity = false;
            rb.linearDamping = 0f;
            rb.freezeRotation = true;

            CameraController.OnCameraChangeTarget?.Invoke(transform);
            numberOfDash = dashNumber;

            if (cameraOrientation == null && Camera.main != null)
                cameraOrientation = Camera.main.transform;

            Vector3 lInitialForward = cameraOrientation != null ? cameraOrientation.forward : transform.forward;
            lInitialForward.y = 0f;
            lInitialForward = lInitialForward.sqrMagnitude > 0.001f ? lInitialForward.normalized : transform.forward;
            currentMoveDirection = lInitialForward;
            targetMoveDirection = lInitialForward;
            rb.linearVelocity = lInitialForward * startSpeed;
            lastAirVelocity = rb.linearVelocity;

            // Receive Inputs
            InputManager.OnPlayerMovement += SetMovementDirection;
            InputManager.OnPlayerJump += BufferJump;
            InputManager.OnPlayerDash += BufferDash;
            InputManager.OnPlayerTuck += SetTuckState;
            OnKillPlayer += Kill;
            OnRespawnPlayer += Respawn;

            InputManager.OnResetToCheckPoint += Respawn;
            CheckPoint.OnCheckPointChange?.Invoke(transform.position);

            groundState = new PlayerGroundState(this, rb);
            airState = new PlayerAirState(this, rb);
            deadState = new PlayerDeadState(this, rb);

            stateMachineManager = new StateMachineManager();
            stateMachineManager.ChangeState(airState);
        }

        protected virtual void LateUpdate()
        {
            ApplySkateVisualRotation(Quaternion.identity);
        }

        private void SetMovementDirection(Vector2 pDirection)
        {
            if (!canMove) return;
            currentStickDirection = pDirection;
        }

        protected virtual void FixedUpdate()
        {
            if (!canMove)
            {
                requestedTuckState = false;
                TryTuck();
                rb.linearVelocity = Vector3.zero;
                return;
            }

            UpdateTimers();
            UpdateInputBuffer();
            UpdateMoveDirection();
            UpdateGroundCheck();

            stateMachineManager.UpdateState();

            TryTuck();
        }

        private void UpdateTimers()
        {
            if (jumpCoolDownTimer > 0f) jumpCoolDownTimer -= Time.fixedDeltaTime;
            if (dashCoolDown > 0f) dashCoolDown -= Time.fixedDeltaTime;
            if (jumpGroundCheckTimer > 0f) jumpGroundCheckTimer -= Time.fixedDeltaTime;
        }

        public void StartJumpGroundGrace()
        {
            jumpGroundCheckTimer = jumpGroundCheckDelay;
            isGrounded = false;
            collisionNormalSum = Vector3.zero;
            collisionNormalCount = 0;
        }
        #endregion
        #region Ground Check
        private void UpdateGroundCheck()
        {
            if (jumpGroundCheckTimer > 0f)
            {
                isGrounded = false;
                collisionNormalSum = Vector3.zero;
                collisionNormalCount = 0;

                float lGraceAlignFactor = 1f - Mathf.Exp(-Mathf.Max(0f, airAlignSpeed) * Time.fixedDeltaTime);
                rawGroundNormal = Vector3.up;
                groundNormal = Vector3.Slerp(groundNormal, Vector3.up, lGraceAlignFactor).normalized;
                return;
            }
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
            rawGroundNormal = isGrounded ? (lNormalSum / lHitCount).normalized : Vector3.up;
            float lAlignSpeed = isGrounded ? slopeAlignSpeed : airAlignSpeed;
            float lAlignFactor = 1f - Mathf.Exp(-Mathf.Max(0f, lAlignSpeed) * Time.fixedDeltaTime);
            groundNormal = Vector3.Slerp(groundNormal, rawGroundNormal, lAlignFactor).normalized;
            Debug.DrawRay(transform.position, groundNormal * 2f, Color.cyan);
            if (isGrounded) lastGroundNormal = groundNormal;
        }
        #endregion
        #region Collision
        private void OnCollisionEnter(Collision pCollision) => ProcessCollision(pCollision);

        private void OnCollisionStay(Collision pCollision) => ProcessCollision(pCollision);

        private void ProcessCollision(Collision pCollision)
        {
            bool lIsGroundLayer = ((1 << pCollision.gameObject.layer) & whatIsGround.value) != 0;
            if (!lIsGroundLayer) return;

            int lContactCount = pCollision.contactCount;
            for (int lIndex = 0; lIndex < lContactCount; lIndex++)
            {
                Vector3 lContactNormal = pCollision.GetContact(lIndex).normal;
                bool lIsContiniousSlope = Vector3.Dot(groundNormal, lContactNormal) > 0.5f;

                if (lContactNormal.y >= minWalkableNormalY || lIsContiniousSlope)
                {
                    collisionNormalSum += lContactNormal;
                    collisionNormalCount++;
                }
            }
        }
        #endregion
        #region Movement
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
            targetMoveDirection = lCamForward + lCamRight * (currentStickDirection.x * directionMultiplyer);
            currentMoveDirection = Vector3.Lerp(currentMoveDirection, targetMoveDirection, UsefulValues.GetFixedSmoothFactor(cameraRotationPlayerSmoothFactor));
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

            skateVisualRotationAmplitude = Mathf.InverseLerp(minSpeed, 60f, ActualMoveSpeed);
            skateVisualRotationAmplitude = Mathf.Clamp(skateVisualRotationAmplitude,
                minSkateRotationAmplitude, maxSkateRotationAmplitude);

            lLocalYaw *= skateVisualRotationAmplitude;
            currentVisualYaw = Mathf.LerpAngle(currentVisualYaw, lLocalYaw, lRotationFactor);
        }

        protected void ApplySkateVisualRotation(Quaternion pOverlayRotation)
        {
            if (skateVisual == null) return;
            skateVisual.transform.localRotation = Quaternion.Euler(0f, currentVisualYaw, 0f) * pOverlayRotation;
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
            if (!canMove) return;
            jumpBufferTimer = inputBufferDuration;
        }

        private void SetTuckState(bool pIsTuck) => requestedTuckState = canMove && pIsTuck;

        private void BufferDash(float pDashDirection)
        {
            if (!canMove) return;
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

        private void TryTuck()
        {
            if (isTuck == requestedTuckState) return;

            isTuck = requestedTuckState;
            gravityMultiply = isTuck ? gravityPullMultiply : 1f;

            PlayerEvent.OnPlayerTuck?.Invoke(isTuck);
        }

        public void ConsumeJumpBuffer() => jumpBufferTimer = 0f;
        public void ConsumeDashBuffer() => dashBufferTimer = 0f;
        public void ConsumeTuckRequest() => requestedTuckState = false;
        #endregion
        #region Kill
        public void Kill()
        {
            canMove = false;
            stateMachineManager.ChangeState(deadState);
        }

        public void Respawn()
        {
            Vector3 lTargetPos = GameManager.GetInstance().lastCheckPointPosition;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            lastAirVelocity = Vector3.zero;
            currentMoveDirection = Vector3.zero;
            rb.position = lTargetPos;
            transform.position = lTargetPos;
            Physics.SyncTransforms();

            jumpBufferTimer = 0f;
            dashBufferTimer = 0f;
            requestedTuckState = false;
            isTuck = false;
            gravityMultiply = 1f;
            hasJump = false;
            numberOfDash = dashNumber;
            dashCoolDown = 0f;

            Debug.Log($"Change Player Position {transform.position}");
            canMove = true;
            if (stateMachineManager.CurrentState == airState)
                airState.EnterState();
            else
                stateMachineManager.ChangeState(airState);
        }

        protected virtual void OnDestroy()
        {
            InputManager.OnPlayerMovement -= SetMovementDirection;
            InputManager.OnPlayerJump -= BufferJump;
            InputManager.OnPlayerDash -= BufferDash;
            InputManager.OnPlayerTuck -= SetTuckState;
            OnKillPlayer -= Kill;
            OnRespawnPlayer -= Respawn;
            InputManager.OnResetToCheckPoint -= Respawn;
        }
        #endregion
    }
}