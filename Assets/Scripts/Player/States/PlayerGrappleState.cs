using Com.IsartDigital.StateMachine;
using UnityEngine;

// Author : Romain Chevalier

namespace Com.IsartDigital.player
{
    public class PlayerGrappleState : IState
    {
        private Rigidbody rb;
        private PlayerController player;
        private Vector3 currentVelocity;
        private Vector3 lastFlatRadialDir;
        private Vector3 lastTangentDir;
        private float ropeLength;
        private float activeMinOrbitRadius;
        private float orbitSpeed;
        private float grappleTimer;
        private float accumulatedAngle;
        private bool hasReleasedBoost;

        public PlayerGrappleState(PlayerController pPlayer, Rigidbody pRigidbody)
        {
            rb = pRigidbody;
            player = pPlayer;
        }

        public void EnterState()
        {
            rb.linearDamping = 0f;
            player.numberOfDash = player.dashNumber;
            player.hasJump = false;
            player.coyoteTimeTimer = player.jumpCoyoteTime;

            grappleTimer = 0f;
            accumulatedAngle = 0f;
            player.grappleChargeRatio = 0f;
            hasReleasedBoost = false;

            player.grapplePosition = player.GetPillarAnchorPoint(player.currentGrappleCollider, player.transform.position);

            // Ensure orbit radius clears the pillar's actual horizontal footprint
            float lPillarRadius = 0f;
            if (player.currentGrappleCollider != null)
            {
                Vector3 lExtents = player.currentGrappleCollider.bounds.extents;
                lPillarRadius = Mathf.Max(lExtents.x, lExtents.z);
            }
            activeMinOrbitRadius = Mathf.Max(player.minOrbitRadius, lPillarRadius + 2f);

            Vector3 lToAnchor = player.grapplePosition - player.transform.position;
            lToAnchor.y = 0f;
            float lDistance = lToAnchor.magnitude;
            ropeLength = Mathf.Clamp(lDistance, activeMinOrbitRadius, player.grappleDistance);
            lastFlatRadialDir = lDistance > 0.001f ? (lToAnchor / lDistance) : player.transform.forward;

            Vector3 lVelocity = rb.linearVelocity;
            if (!player.isGrounded && lVelocity.y < 0f)
                lVelocity.y = 0f;

            Vector3 lFlatVel = new Vector3(lVelocity.x, 0f, lVelocity.z);
            orbitSpeed = Mathf.Max(player.minOrbitSpeed, lFlatVel.magnitude);

            Vector3 lTangent = Vector3.ProjectOnPlane(lFlatVel, lastFlatRadialDir);
            if (lTangent.sqrMagnitude > PlayerController.MIN_SPEED_SQR)
            {
                lastTangentDir = lTangent.normalized;
            }
            else
            {
                // Fallback tangent if approaching nearly head-on toward the pillar
                Vector3 lSide = Vector3.Cross(Vector3.up, lastFlatRadialDir);
                lSide = lSide.sqrMagnitude > 0.001f ? lSide.normalized : player.transform.right;
                if (player.currentStickDirection.x < -0.1f) lSide = -lSide;
                lastTangentDir = lSide;
            }

            rb.linearVelocity = lVelocity;
            Debug.Log($"[Grapple] Accroché à {player.currentGrappleCollider.name} (rope={ropeLength:F1}m, speed={orbitSpeed:F1})");
            PlayerEvent.OnPlayerGrapple?.Invoke(true, player.grapplePosition);
        }

        public void UpdateState()
        {
            if (player.currentGrappleCollider == null)
            {
                player.EndGrapple(false);
                return;
            }

            grappleTimer += Time.fixedDeltaTime;

            // Jump exit
            if (player.HasJumpBuffer && player.jumpCoolDownTimer <= 0f)
            {
                player.EndGrapple(true);
                return;
            }

            // auto-release on max duration or max orbit angle
            if (grappleTimer >= player.maxGrappleDuration || accumulatedAngle >= player.maxOrbitAngle)
            {
                player.EndGrapple(false);
                return;
            }

            // Update sliding anchor height along the pillar
            player.grapplePosition = player.GetPillarAnchorPoint(player.currentGrappleCollider, player.transform.position);

            Vector3 lToAnchor = player.grapplePosition - player.transform.position;
            lToAnchor.y = 0f;
            float lDistance = lToAnchor.magnitude;
            if (lDistance < 0.001f)
            {
                player.EndGrapple(false);
                return;
            }

            Vector3 lRadialDir = lToAnchor / lDistance;

            // Track orbit angle & charge ratio for slingshot boost
            accumulatedAngle += Vector3.Angle(lastFlatRadialDir, lRadialDir);
            lastFlatRadialDir = lRadialDir;
            player.grappleChargeRatio = Mathf.InverseLerp(
                player.slingshotMinChargeAngle,
                player.slingshotFullChargeAngle,
                accumulatedAngle);

            // Separate horizontal & vertical velocity
            Vector3 lVelocity = rb.linearVelocity;
            Vector3 lFlatVel = new Vector3(lVelocity.x, 0f, lVelocity.z);
            float lVelY = lVelocity.y;

            // Rope constraint
            float lRadialSpeed = Vector3.Dot(lFlatVel, lRadialDir);
            if (lDistance >= ropeLength && lRadialSpeed < 0f)
                lFlatVel -= lRadialDir * lRadialSpeed;
            else if (lDistance < activeMinOrbitRadius && lRadialSpeed > 0f)
                lFlatVel -= lRadialDir * lRadialSpeed;

            // orbit speed
            float lGrowthRate = Mathf.Max(0f, player.speedMultiplyInSeconds - 1f);
            orbitSpeed = Mathf.Max(orbitSpeed, lFlatVel.magnitude);
            orbitSpeed *= 1f + (lGrowthRate * Time.fixedDeltaTime);
            orbitSpeed = Mathf.Min(orbitSpeed, player.maxSpeed);

            // clean tangent direction
            Vector3 lTangentDir = Vector3.ProjectOnPlane(lFlatVel, lRadialDir);
            if (lTangentDir.sqrMagnitude > PlayerController.MIN_SPEED_SQR)
                lTangentDir.Normalize();
            else
                lTangentDir = lastTangentDir;

            lastTangentDir = lTangentDir;

            // Follow terrain slope if grounded or apply reduced gravity if in air
            if (player.isGrounded && player.rawGroundNormal.y > 0.2f)
            {
                Vector3 lSlopeTangent = Vector3.ProjectOnPlane(lTangentDir, player.rawGroundNormal);
                if (lSlopeTangent.sqrMagnitude > 0.001f) lSlopeTangent.Normalize();
                else lSlopeTangent = lTangentDir;

                currentVelocity = lSlopeTangent * orbitSpeed;
                rb.AddForce(-player.rawGroundNormal * player.groundStickForce, ForceMode.Acceleration);
            }
            else
            {
                lVelY -= player.gravityForce * player.grappleGravityMultiplier * Time.fixedDeltaTime;
                currentVelocity = lTangentDir * orbitSpeed + Vector3.up * lVelY;
            }

            // Gentle radius correction
            if (lDistance > ropeLength)
            {
                float lOvershoot = lDistance - ropeLength;
                currentVelocity += lRadialDir * (lOvershoot / Time.fixedDeltaTime) * 0.5f;
            }
            else if (lDistance < activeMinOrbitRadius)
            {
                float lPushOut = activeMinOrbitRadius - lDistance;
                currentVelocity -= lRadialDir * (lPushOut / Time.fixedDeltaTime) * 0.5f;
            }

            rb.linearVelocity = currentVelocity;
            player.lastAirVelocity = currentVelocity;

            // Lean skate toward pillar
            Vector3 lVisualUp = player.isGrounded
                ? Vector3.Slerp(player.groundNormal, lRadialDir, 0.35f).normalized
                : Vector3.Slerp(Vector3.up, lRadialDir, 0.55f).normalized;

            Vector3 lVisualForward = Vector3.ProjectOnPlane(lTangentDir, lVisualUp);
            if (lVisualForward.sqrMagnitude < 0.001f) lVisualForward = lTangentDir;
            else lVisualForward.Normalize();

            player.RotatePlayer(lVisualForward, lVisualUp);
            player.RotateSkateVisuals(lVisualForward, lVisualForward, lVisualUp);

            Debug.DrawLine(
                player.transform.position,
                player.grapplePosition,
                Color.Lerp(Color.red, Color.yellow, player.grappleChargeRatio));
        }

        public void ApplySlingshotReleaseBoost(bool pWithJump)
        {
            if (hasReleasedBoost) return;
            hasReleasedBoost = true;

            float lBoostMultiplier = Mathf.Lerp(1f, player.maxSlingshotBoostMultiplier, player.grappleChargeRatio);
            Vector3 lExitVel = rb.linearVelocity;
            Vector3 lFlatExit = new Vector3(lExitVel.x, 0f, lExitVel.z);

            // Launch along tangent
            Vector3 lLaunchDir = lastTangentDir.sqrMagnitude > 0.001f
                ? lastTangentDir
                : (lFlatExit.sqrMagnitude > PlayerController.MIN_SPEED_SQR ? lFlatExit.normalized : player.transform.forward);

            float lLaunchSpeed = Mathf.Min(
                Mathf.Max(orbitSpeed, lFlatExit.magnitude) * lBoostMultiplier,
                player.maxSpeed * 1.15f);

            lExitVel = lLaunchDir * lLaunchSpeed + Vector3.up * lExitVel.y;

            if (pWithJump)
            {
                if (lExitVel.y < 0f) lExitVel.y = 0f;
                lExitVel.y += player.grappleJumpUpForce / Mathf.Max(0.01f, rb.mass);
            }

            rb.linearVelocity = lExitVel;
            player.lastAirVelocity = lExitVel;
        }

        public void ExitState()
        {
            PlayerEvent.OnPlayerGrapple?.Invoke(false, Vector3.zero);
        }
    }
}
