using SekiroLike.Core;
using SekiroLike.Environment;
using UnityEngine;

namespace SekiroLike.Player
{
    // PlayerMovement handles third-person CharacterController motion, gravity, jump, swimming, and lock-on facing.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(Combatant))]
    public class PlayerMovement : MonoBehaviour
    {
        public Transform cameraTransform;
        public LockOnController lockOn;
        public float walkSpeed = 4.8f;
        public float sprintSpeed = 7.2f;
        public float rotationSpeed = 14f;
        public float jumpHeight = 1.3f;
        public float gravity = -24f;
        public float swimSpeed = 3.6f;
        public float swimVerticalSpeed = 2.8f;
        public float swimSurfaceTolerance = 0.25f;

        CharacterController controller;
        PlayerInputHandler input;
        Combatant combatant;
        CharacterAnimatorBridge animatorBridge;
        PlayerPierceCounter pierceCounter;
        float verticalVelocity;
        WaterVolume currentWater;
        bool externalControl;
        Vector3 dodgeDirection;
        float dodgeElapsed;
        float nextDodge;
        float bufferedUntil = -1;
        public bool Dodging { get; private set; }
        public float DodgeStarted { get; private set; } = float.NegativeInfinity;
        public Vector3 DodgeOrigin { get; private set; }
        public float DodgeReady => Mathf.Clamp01(1 - (nextDodge - Time.time) / 0.8f);

        public bool IsInputLocked => externalControl || combatant.IsDead || combatant.IsStaggered || combatant.ActionLocked;
        public bool IsSwimming => currentWater != null;
        public bool IsAirborne => !IsSwimming && !controller.isGrounded;

        void Awake()
        {
            // Awake resolves required components once; movement then uses cached references during every Update.
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputHandler>();
            combatant = GetComponent<Combatant>();
            animatorBridge = GetComponent<CharacterAnimatorBridge>();
            pierceCounter = GetComponent<PlayerPierceCounter>();
        }

        void Update()
        {
            // Update chooses one movement mode per frame so ground, swimming, and scripted grapple motion do not stack.
            // External control is used by grappling so player movement does not fight scripted motion.
            if (input.DodgePressed) bufferedUntil = Time.time + 0.14f;
            if (Dodging)
            {
                TickDodge();
                return;
            }
            if (externalControl) return;
            if (Time.time <= bufferedUntil && Time.time >= nextDodge && !IsInputLocked &&
                !IsSwimming && controller.isGrounded && !combatant.IsInvulnerable)
            {
                bufferedUntil = -1;
                DodgeStarted = Time.time;
                DodgeOrigin = transform.position;
                Dodging = true;
                dodgeElapsed = 0;
                nextDodge = Time.time + 0.8f;
                dodgeDirection = input.Move.sqrMagnitude > 0.04f ? GetCameraRelativeMove(input.Move).normalized : -transform.forward;
                var local = transform.InverseTransformDirection(dodgeDirection);
                string dash = Mathf.Abs(local.x) > Mathf.Abs(local.z)
                    ? (local.x > 0 ? "DuelRight" : "DuelLeft") : (local.z > 0 ? "DuelRush" : "DuelBack");
                animatorBridge?.PlayActionState(dash, 0, .28f);
                combatant.SetInvulnerable(true);
                TickDodge();
                return;
            }

            if (IsSwimming)
            {
                ApplySwimmingMovement();
                return;
            }

            ApplyGroundMovement();
        }

        void TickDodge()
        {
            if (combatant.IsDead || combatant.IsStaggered || externalControl)
            {
                EndDodge();
                return;
            }
            float t = Mathf.Min(0.28f, dodgeElapsed + Time.deltaTime);
            float step = (t - dodgeElapsed) * (18f - 24f * (t + dodgeElapsed) * 0.5f);
            controller.Move(dodgeDirection * step + Vector3.down * (2f * Time.deltaTime));
            animatorBridge?.ReportLocomotionSpeed(sprintSpeed);
            dodgeElapsed = t;
            if (t >= 0.17f) combatant.SetInvulnerable(false);
            if (t >= 0.28f) EndDodge();
        }

        void EndDodge()
        {
            if (Dodging) combatant.SetInvulnerable(false);
            Dodging = false;
        }

        void OnDisable()
        {
            EndDodge();
            bufferedUntil = -1;
        }

        public void SetExternalControl(bool enabled)
        {
            // enabled tells normal movement to pause while another system moves the CharacterController.
            // Grappling toggles external control while it pulls the player along its own path.
            externalControl = enabled;
            if (enabled)
            {
                verticalVelocity = 0f;
            }
        }

        public void MoveExternal(Vector3 worldDelta)
        {
            // worldDelta is the already-computed movement for this frame in world space.
            // External systems pass frame deltas here so CharacterController collision still works.
            controller.Move(worldDelta);
        }

        public void EnterWater(WaterVolume water)
        {
            // water is the trigger volume the player entered; it provides the surface height used by swimming.
            // The active water volume replaces gravity with buoyant swim movement.
            currentWater = water;
            verticalVelocity = 0f;
        }

        public void ExitWater(WaterVolume water)
        {
            // water must match the active volume so overlapping water triggers cannot accidentally cancel swimming.
            // Exiting the active water volume restores normal gravity on the next frame.
            if (currentWater != water)
            {
                return;
            }

            currentWater = null;
            verticalVelocity = -2f;
        }

        void ApplyGroundMovement()
        {
            // ApplyGroundMovement has no parameters because it reads the cached input and CharacterController state.
            // Ground movement applies camera-relative input, jump impulse, gravity, and final facing.
            bool grounded = controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            Vector3 move = IsInputLocked ? Vector3.zero : GetCameraRelativeMove(input.Move);
            float speed = input.SprintHeld ? sprintSpeed : walkSpeed;
            controller.Move(move * speed * Time.deltaTime);
            animatorBridge?.ReportLocomotionSpeed(move.magnitude * speed);

            if (!IsInputLocked && input.JumpPressed && grounded && (pierceCounter == null || !pierceCounter.ShouldReserveJumpForCounter))
            {
                // v = sqrt(h * -2g) gives the initial vertical speed needed to reach jumpHeight under gravity.
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
            Rotate(move);
        }

        void ApplySwimmingMovement()
        {
            // ApplySwimmingMovement replaces gravity with input-driven vertical motion and gentle surface correction.
            // Swimming uses horizontal camera-relative input plus vertical swim controls instead of gravity.
            Vector3 move = IsInputLocked ? Vector3.zero : GetCameraRelativeMove(input.Move);
            float verticalInput = 0f;
            if (!IsInputLocked)
            {
                verticalInput += input.JumpHeld ? 1f : 0f;
                verticalInput -= input.BlockHeld ? 1f : 0f;
            }

            float surfaceY = currentWater.SurfaceY;
            if (transform.position.y > surfaceY - swimSurfaceTolerance)
            {
                verticalInput = Mathf.Min(verticalInput, -0.2f);
            }
            else if (Mathf.Abs(verticalInput) < 0.01f)
            {
                // The clamp creates a small buoyancy force toward the surface without causing sharp vertical snapping.
                verticalInput = Mathf.Clamp((surfaceY - swimSurfaceTolerance - transform.position.y) * 0.8f, -0.35f, 0.35f);
            }

            Vector3 swimDelta = (move * swimSpeed + Vector3.up * verticalInput * swimVerticalSpeed) * Time.deltaTime;
            controller.Move(swimDelta);
            animatorBridge?.ReportLocomotionSpeed(move.magnitude * swimSpeed);
            Rotate(move);
        }

        Vector3 GetCameraRelativeMove(Vector2 moveInput)
        {
            // moveInput is a normalized 2D input vector where y means forward/back and x means right/left.
            // Camera-relative movement lets WASD keep the same meaning while the camera rotates.
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            // Clamping the combined vector prevents diagonal movement from exceeding speed 1.
            return Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
        }

        void Rotate(Vector3 move)
        {
            // move is the intended horizontal movement vector; lock-on overrides it with target-facing direction.
            // Lock-on turns the character toward the target; otherwise movement direction drives facing.
            Transform lockedTarget = lockOn != null ? lockOn.CurrentTarget : null;
            Vector3 facing = lockedTarget != null ? lockedTarget.position - transform.position : move;
            facing.y = 0f;

            if (facing.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
