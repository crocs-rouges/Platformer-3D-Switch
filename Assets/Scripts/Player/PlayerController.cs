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

        [Header("Air Feel")]
        public float apexVerticalSpeedThreshold = 4f;
        [Range(0.2f, 1f)] public float apexGravityMultiplier = 0.7f;
        public float apexAirControlMultiplier = 1.35f;
        public float fallGravityMultiplier = 1.25f;

        [Header("Acceleration")]
        public float downhillAcceleration = 20f;
        public float uphillDecceleration = 10f;
        public float minSpeedAcceleration = 30f;
        public float flatRollingFriction = 0.5f;
        public float overspeedDrag = 2f;
        public float landingBoostMultiplier = 1.05f;
        public float tuckLandingBoostMultiplier = 1.2f;
        public const float GROUND_ANGLE_THRESHOLD = 0.05f;
        public const float MIN_SPEED_SQR = 0.0001f;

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

        [Header("Loop & Curve Movement")]
        public float loopSteerSpeed = 120f;
        public float loopStickSpeedFactor = 0.8f;

        [Header("Ramp & Curve Jump")]
        [Range(0f, 1f)] public float slopeJumpNormalInfluence = 0.3f;
        public float verticalMinAngle = 48f;
        public float verticalMaxAngle = 80f;
        [Range(0f, 1f)] public float verticalHorizontalRedirection = 0.9f;
        [Range(0f, 1f)] public float verticalTransferRedirection = 0.45f;
        public float rampJumpSpeedBonus = 0.12f;
        public float maxJumpVerticalSpeed = 80f;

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

        [Header("Grapple")]
        public LayerMask whatIsGrapple;
        public float grappleDistance = 58f;
        public float minGrappleDistance = 3f;
        public float minOrbitRadius = 4f;
        [Range(-1f, 1f)] public float grappleTargetMinDot = -0.35f;
        public float speedMultiplyInSeconds = 1.15f;
        public float minOrbitSpeed = 20f;
        public float grappleGravityMultiplier = 0.15f;
        public float maxGrappleDuration = 3f;
        public float maxOrbitAngle = 270f;
        public float slingshotMinChargeAngle = 25f;
        public float slingshotFullChargeAngle = 120f;
        public float maxSlingshotBoostMultiplier = 1.25f;
        public float grappleJumpUpForce = 18f;
        public float grappleReattachCooldown = 0.25f;
        public Vector3 grapplePosition;
        public bool isGrappling = false;
        [HideInInspector] public Collider currentGrappleCollider;
        [HideInInspector] public Collider highlightedGrappleCollider;
        [HideInInspector] public float grappleChargeRatio;

        private Collider lastGrappleCollider;
        private float grappleReattachTimer;
        private readonly Collider[] grappleOverlapBuffer = new Collider[16];

        [Header("Ground Check")]
        [SerializeField] private SphereCollider sphereCollider;
        public float playerHeight;
        public LayerMask whatIsGround;
        public float groundProbeExtraDistance = 0.3f;
        public float groundProbeCastStartOffset = 0.2f;
        public float slopeAlignSpeed = 50f;
        public float airAlignSpeed = 4f;
        [Range(0f, 1f)] public float minWalkableNormalY = 0.2f;
        [Range(0f, 1f)] public float minContinuousNormalDot = 0.5f;
        public float minLoopStickSpeed = 25f;
        public float loopDetachGraceDelay = 0.15f;
        public float lipMemoryDuration = 0.15f;
        public Vector3 bestLipNormal = Vector3.up;
        public Vector3 lastGroundedVelocity;
        public const float HALF_HEIGHT_MULTIPLIER = 0.5f;
        private const float PROBE_RADIUS_RATIO = 0.85f;

        private Vector3 collisionNormalSum;
        private int collisionNormalCount;
        private Vector3 concaveLeadNormal;
        private float concaveLeadWeight;
        private float lipMemoryTimer;

        [Header("State Machine")]
        public static Action OnKillPlayer { get; set; }
        public static Action OnRespawnPlayer { get; set; }
        public PlayerGroundState groundState;
        public PlayerAirState airState;
        public PlayerDeadState deadState;
        public PlayerGrappleState grappleState;
        public StateMachineManager stateMachineManager;

        [Header("Input Buffer")]
        [SerializeField] private float inputBufferDuration = 0.15f;
        private float jumpBufferTimer;
        private float dashBufferTimer;
        private float bufferedDashDirection;
        private bool requestedTuckState;
        private bool requestedGrappleState;
        protected float currentVisualYaw;

        public bool HasJumpBuffer => jumpBufferTimer > 0f;
        public bool HasDashBuffer => dashBufferTimer > 0f;
        public bool HasTuckRequest => requestedTuckState;
        public float BufferedDashDirection => bufferedDashDirection;
        public bool HasGrappleRequested => requestedGrappleState;


        public float ActualMoveSpeed
        {
            get
            {
                if (rb == null) return 0f;

                Vector3 lActualSpeed = isGrounded
                    ? Vector3.ProjectOnPlane(rb.linearVelocity, groundNormal)
                    : new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

                return lActualSpeed.sqrMagnitude < MIN_SPEED_SQR ? 0f : lActualSpeed.magnitude;
            }
        }
        #region MonoBehaviour
        protected virtual void Start()
        {
            rb ??= GetComponent<Rigidbody>();
            sphereCollider ??= GetComponent<SphereCollider>();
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
            lastGroundedVelocity = rb.linearVelocity;

            // Receive Inputs
            InputManager.OnPlayerMovement += SetMovementDirection;
            InputManager.OnPlayerJump += BufferJump;
            InputManager.OnPlayerDash += BufferDash;
            InputManager.OnPlayerTuck += SetTuckState;
            InputManager.OnPlayerGrapple += SetGrappleState;
            OnKillPlayer += Kill;
            OnRespawnPlayer += Respawn;

            InputManager.OnResetToCheckPoint += Respawn;
            CheckPoint.OnCheckPointChange?.Invoke(transform.position);

            groundState = new PlayerGroundState(this, rb);
            airState = new PlayerAirState(this, rb);
            deadState = new PlayerDeadState(this, rb);
            grappleState = new PlayerGrappleState(this, rb);

            stateMachineManager = new StateMachineManager();
            stateMachineManager.ChangeState(airState);

            canMove = false;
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
                requestedGrappleState = false;
                TryTuck();
                if (isGrappling) ForceCancelGrapple();
                ResetCollisionCache();
                rb.linearVelocity = Vector3.zero;
                return;
            }

            UpdateTimers();
            UpdateInputBuffer();
            UpdateMoveDirection();
            UpdateGroundCheck();
            TryGrapple();

            stateMachineManager.UpdateState();

            TryTuck();
        }

        private void UpdateTimers()
        {
            if (jumpCoolDownTimer > 0f) jumpCoolDownTimer -= Time.fixedDeltaTime;
            if (dashCoolDown > 0f) dashCoolDown -= Time.fixedDeltaTime;
            if (jumpGroundCheckTimer > 0f) jumpGroundCheckTimer -= Time.fixedDeltaTime;
            if (lipMemoryTimer > 0f) lipMemoryTimer -= Time.fixedDeltaTime;
            if (grappleReattachTimer > 0f) grappleReattachTimer -= Time.fixedDeltaTime;
        }

        public void StartJumpGroundGrace()
        {
            lipMemoryTimer = 0f;
            StartGroundGrace(jumpGroundCheckDelay);
        }

        private void StartGroundGrace(float pDuration)
        {
            jumpGroundCheckTimer = Mathf.Max(jumpGroundCheckTimer, pDuration);
            isGrounded = false;
            ResetCollisionCache();
        }
        #endregion
        #region Ground Check
        private void UpdateGroundCheck()
        {
            if (jumpGroundCheckTimer > 0f)
            {
                isGrounded = false;
                ResetCollisionCache();

                rawGroundNormal = Vector3.up;
                float lGraceAlignSpeed = groundNormal.y < 0f ? airAlignSpeed * 2f : airAlignSpeed;
                AlignGroundNormal(Vector3.up, lGraceAlignSpeed);
                return;
            }

            GetProbeSphere(out Vector3 lSphereCenter, out float lColliderRadius);
            float lProbeRadius = lColliderRadius * PROBE_RADIUS_RATIO;

            // Cast normal when grounded to follow curves
            Vector3 lCastUp = isGrounded ? rawGroundNormal : Vector3.up;
            Vector3 lCastDown = -lCastUp;

            Vector3 lCastOrigin = lSphereCenter + lCastUp * groundProbeCastStartOffset;
            float lCastDistance = groundProbeCastStartOffset + (lColliderRadius - lProbeRadius) + groundProbeExtraDistance;

            bool lDidHit = Physics.SphereCast(
                lCastOrigin,
                lProbeRadius,
                lCastDown,
                out RaycastHit lHit,
                lCastDistance,
                whatIsGround,
                QueryTriggerInteraction.Ignore);

            Debug.DrawRay(lCastOrigin, lCastDown * lCastDistance, lDidHit ? Color.green : Color.red);

            Vector3 lNormalSum = Vector3.zero;
            int lHitCount = 0;

            if (lDidHit && IsValidGroundNormal(lHit.normal))
            {
                lNormalSum += lHit.normal;
                lHitCount++;
            }

            if (collisionNormalCount > 0)
            {
                if (concaveLeadWeight > 0f && concaveLeadNormal.sqrMagnitude > MIN_SPEED_SQR)
                {
                    lNormalSum = concaveLeadNormal.normalized;
                    lHitCount = 1;
                }
                else if (collisionNormalSum.sqrMagnitude > MIN_SPEED_SQR)
                {
                    lNormalSum += collisionNormalSum.normalized;
                    lHitCount++;
                }
            }

            ResetCollisionCache();

            bool lFoundGround = lHitCount > 0 && lNormalSum.sqrMagnitude > MIN_SPEED_SQR;
            Vector3 lNormal = lFoundGround ? lNormalSum.normalized : Vector3.up;

            // Detach from walls if not enough speed
            if (lFoundGround && lNormal.y < minWalkableNormalY)
            {
                float lSurfaceSpeed = Vector3.ProjectOnPlane(rb.linearVelocity, lNormal).magnitude;
                if (lSurfaceSpeed < minLoopStickSpeed)
                {
                    lFoundGround = false;
                    StartGroundGrace(loopDetachGraceDelay);
                    lNormal = Vector3.up;
                }
            }

            isGrounded = lFoundGround;
            rawGroundNormal = lNormal;

            float lAlignSpeed = isGrounded
                ? slopeAlignSpeed
                : (groundNormal.y < 0f ? airAlignSpeed * 2f : airAlignSpeed);
            AlignGroundNormal(rawGroundNormal, lAlignSpeed);

            Debug.DrawRay(lSphereCenter, rawGroundNormal * 2f, Color.yellow);
            Debug.DrawRay(lSphereCenter, groundNormal * 2f, Color.cyan);

            if (isGrounded)
            {
                lastGroundNormal = rawGroundNormal;
                lastGroundedVelocity = rb.linearVelocity;
                UpdateLipMemory(rawGroundNormal);
            }
        }

        private void GetProbeSphere(out Vector3 pCenter, out float pRadius)
        {
            if (sphereCollider != null)
            {
                pCenter = transform.TransformPoint(sphereCollider.center);
                Vector3 lScale = transform.lossyScale;
                float lMaxScale = Mathf.Max(Mathf.Abs(lScale.x), Mathf.Max(Mathf.Abs(lScale.y), Mathf.Abs(lScale.z)));
                pRadius = Mathf.Max(0.05f, sphereCollider.radius * lMaxScale);
                return;
            }

            pCenter = transform.position;
            pRadius = Mathf.Max(0.05f, playerHeight * HALF_HEIGHT_MULTIPLIER);
        }

        private bool IsValidGroundNormal(Vector3 pNormal)
        {
            if (isGrounded)
                return Vector3.Dot(rawGroundNormal, pNormal) >= minContinuousNormalDot;

            if (pNormal.y >= minWalkableNormalY)
                return true;

            return rb.linearVelocity.y < -2f
                && pNormal.y >= 0.05f
                && rb.linearVelocity.sqrMagnitude > MIN_SPEED_SQR
                && Vector3.Dot(rb.linearVelocity.normalized, pNormal) < -0.1f;
        }

        private void UpdateLipMemory(Vector3 pNormal)
        {
            bool lMovingUp = rb.linearVelocity.y > 0.5f && pNormal.y >= 0f;
            if (lMovingUp)
            {
                if (lipMemoryTimer <= 0f || pNormal.y < bestLipNormal.y)
                    bestLipNormal = pNormal;

                lipMemoryTimer = lipMemoryDuration;
            }
            else if (lipMemoryTimer <= 0f)
            {
                bestLipNormal = pNormal;
            }
        }

        public Vector3 GetBestJumpNormal()
        {
            if (lipMemoryTimer > 0f && bestLipNormal.y < rawGroundNormal.y)
                return bestLipNormal;

            return isGrounded ? rawGroundNormal : lastGroundNormal;
        }

        private void AlignGroundNormal(Vector3 pTargetNormal, float pAlignSpeed)
        {
            float lAlignFactor = UsefulValues.GetFixedSmoothFactor(pAlignSpeed);
            if (Vector3.Dot(groundNormal, pTargetNormal) < -0.95f)
            {
                Vector3 lAxis = transform.right.sqrMagnitude > 0.001f ? transform.right : Vector3.right;
                Vector3 lNudged = Quaternion.AngleAxis(20f, lAxis) * groundNormal;
                groundNormal = Vector3.Slerp(lNudged, pTargetNormal, lAlignFactor).normalized;
                return;
            }

            groundNormal = Vector3.Slerp(groundNormal, pTargetNormal, lAlignFactor).normalized;
        }

        private void ResetCollisionCache()
        {
            collisionNormalSum = Vector3.zero;
            collisionNormalCount = 0;
            concaveLeadNormal = Vector3.zero;
            concaveLeadWeight = 0f;
        }
        #endregion
        #region Collision
        private void OnCollisionEnter(Collision pCollision) => ProcessCollision(pCollision);

        private void OnCollisionStay(Collision pCollision) => ProcessCollision(pCollision);

        private void ProcessCollision(Collision pCollision)
        {
            if (!canMove || jumpGroundCheckTimer > 0f) return;

            bool lIsGroundLayer = ((1 << pCollision.gameObject.layer) & whatIsGround.value) != 0;
            if (!lIsGroundLayer) return;

            Vector3 lVelDir = rb.linearVelocity.sqrMagnitude > MIN_SPEED_SQR
                ? rb.linearVelocity.normalized : Vector3.zero;

            int lContactCount = pCollision.contactCount;
            for (int lIndex = 0; lIndex < lContactCount; lIndex++)
            {
                Vector3 lContactNormal = pCollision.GetContact(lIndex).normal;
                if (!IsValidGroundNormal(lContactNormal)) continue;

                collisionNormalSum += lContactNormal;
                collisionNormalCount++;

                float lIntoCurve = -Vector3.Dot(lVelDir, lContactNormal);
                if (isGrounded && lIntoCurve > 0.05f)
                {
                    concaveLeadNormal += lContactNormal * lIntoCurve;
                    concaveLeadWeight += lIntoCurve;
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
        private void SetGrappleState(bool pIsGrappling)
        {
            requestedGrappleState = canMove && pIsGrappling;
            if (pIsGrappling)
            {
                if (!canMove)
                    Debug.Log("[Grapple] Input reçu mais canMove == false");
                else if (highlightedGrappleCollider == null)
                    Debug.Log($"[Grapple] Input reçu mais aucun pilier valide détecté (layerMask={whatIsGrapple.value}, range={grappleDistance}, minDot={grappleTargetMinDot})");
            }
        }

        private void BufferDash(float pDashDirection)
        {
            if (!canMove) return;
            dashBufferTimer = inputBufferDuration;
            bufferedDashDirection = pDashDirection;
        }

        private void TryTuck()
        {
            if (isTuck == requestedTuckState) return;

            isTuck = requestedTuckState;
            gravityMultiply = isTuck ? gravityPullMultiply : 1f;

            PlayerEvent.OnPlayerTuck?.Invoke(isTuck);
        }

        public void TryGrapple()
        {
            if (isGrappling)
            {
                if (!requestedGrappleState)
                    EndGrapple(false);
                return;
            }

            highlightedGrappleCollider = FindBestGrappleCollider();
            if (highlightedGrappleCollider != null)
            {
                Vector3 lPreviewAnchor = GetPillarAnchorPoint(highlightedGrappleCollider, transform.position);
                Debug.DrawLine(transform.position, lPreviewAnchor, Color.cyan);
            }
            if (!requestedGrappleState || highlightedGrappleCollider == null) return;

            // Prevent grappling while upside-down in a 360 loop or dead
            if (stateMachineManager.CurrentState == deadState) return;
            if (isGrounded && rawGroundNormal.y < 0f) return;

            currentGrappleCollider = highlightedGrappleCollider;
            grapplePosition = GetPillarAnchorPoint(currentGrappleCollider, transform.position);
            isGrappling = true;
            stateMachineManager.ChangeState(grappleState);
        }

        public void EndGrapple(bool pWithJump)
        {
            if (!isGrappling) return;

            grappleState.ApplySlingshotReleaseBoost(pWithJump);

            lastGrappleCollider = currentGrappleCollider;
            grappleReattachTimer = grappleReattachCooldown;
            currentGrappleCollider = null;
            isGrappling = false;
            grappleChargeRatio = 0f;

            // Require a fresh press if ended automatically (jump / timeout / max angle)
            if (pWithJump || requestedGrappleState)
                requestedGrappleState = false;

            if (pWithJump)
            {
                PlayerEvent.OnPlayerJump?.Invoke();
                hasJump = true;
                jumpCoolDownTimer = jumpCooldown;
                ConsumeJumpBuffer();
                StartJumpGroundGrace();
                stateMachineManager.ChangeState(airState);
            }
            else if (isGrounded)
            {
                stateMachineManager.ChangeState(groundState);
            }
            else
            {
                stateMachineManager.ChangeState(airState);
            }
        }

        private void ForceCancelGrapple()
        {
            currentGrappleCollider = null;
            highlightedGrappleCollider = null;
            isGrappling = false;
            grappleChargeRatio = 0f;
            requestedGrappleState = false;
        }

        public Vector3 GetPillarAnchorPoint(Collider pCollider, Vector3 pPlayerPosition)
        {
            if (pCollider == null) return grapplePosition;

            Bounds lBounds = pCollider.bounds;
            float lClampedY = Mathf.Clamp(pPlayerPosition.y + 0.5f, lBounds.min.y, lBounds.max.y);
            return new Vector3(lBounds.center.x, lClampedY, lBounds.center.z);
        }

        private Collider FindBestGrappleCollider()
        {
            if (whatIsGrapple.value == 0) return null;

            int lHitCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                grappleDistance,
                grappleOverlapBuffer,
                whatIsGrapple,
                QueryTriggerInteraction.Collide);

            if (lHitCount <= 0) return null;

            Vector3 lRefForward = cameraOrientation != null ? cameraOrientation.forward : transform.forward;
            lRefForward.y = 0f;
            lRefForward = lRefForward.sqrMagnitude > 0.001f ? lRefForward.normalized : transform.forward;

            Collider lBestCollider = null;
            float lBestScore = float.NegativeInfinity;

            for (int lIndex = 0; lIndex < lHitCount; lIndex++)
            {
                Collider lCandidate = grappleOverlapBuffer[lIndex];
                if (lCandidate == null) continue;
                if (lCandidate == lastGrappleCollider && grappleReattachTimer > 0f) continue;

                Vector3 lAnchor = GetPillarAnchorPoint(lCandidate, transform.position);
                Vector3 lToAnchor = lAnchor - transform.position;
                Vector3 lFlatToAnchor = new Vector3(lToAnchor.x, 0f, lToAnchor.z);
                float lFlatDist = lFlatToAnchor.magnitude;

                if (lFlatDist < minGrappleDistance) continue;

                float lForwardDot = Vector3.Dot(lRefForward, lFlatToAnchor / lFlatDist);
                if (lForwardDot < grappleTargetMinDot) continue;

                float lScore = (lForwardDot * 2f) - (lFlatDist / Mathf.Max(1f, grappleDistance));
                if (lScore > lBestScore)
                {
                    lBestScore = lScore;
                    lBestCollider = lCandidate;
                }
            }

            return lBestCollider;
        }

        public void ConsumeJumpBuffer() => jumpBufferTimer = 0f;
        public void ConsumeDashBuffer() => dashBufferTimer = 0f;
        public void ConsumeTuckRequest() => requestedTuckState = false;
        public void ConsummeGrappleRequest() => requestedGrappleState = false;
        #endregion
        #region Kill
        public void Kill()
        {
            ForceCancelGrapple();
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
            jumpGroundCheckTimer = 0f;
            lipMemoryTimer = 0f;
            grappleReattachTimer = 0f;
            lastGrappleCollider = null;
            ForceCancelGrapple();
            isGrounded = false;
            rawGroundNormal = Vector3.up;
            groundNormal = Vector3.up;
            lastGroundNormal = Vector3.up;
            bestLipNormal = Vector3.up;
            lastGroundedVelocity = Vector3.zero;
            ResetCollisionCache();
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
            InputManager.OnPlayerGrapple -= SetGrappleState;
            OnKillPlayer -= Kill;
            OnRespawnPlayer -= Respawn;
            InputManager.OnResetToCheckPoint -= Respawn;
        }
        #endregion
    }
}