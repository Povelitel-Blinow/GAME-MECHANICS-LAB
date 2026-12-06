using System;
using System.Collections.Generic;
using Player.States;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace Player
{
    public class PlayerController : MonoBehaviour
    {
        [Header("Features")]
        [SerializeField] private bool jumpEnabled = true;
        [SerializeField] private bool dashEnabled = true;
        [SerializeField] private bool animatorEnabled = true;
        [SerializeField] private bool dashEffectEnabled = true;

        [Inject] private PlayerStateMachine stateMachine;
        [Inject] private PlayerSettings settings;
        [Inject] private Rigidbody2D body;
        [Inject] private CapsuleCollider2D bodyCollider;
        [Inject] private PlayerVisualAnimator visualAnimator;

        private readonly List<ContactPoint2D> groundContacts = new(4);
        private readonly List<RaycastHit2D> groundHits = new(4);
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction dashAction;
        private float? jumpBufferRemaining;
        private bool dashPressed;
        private Vector2 groundNormal;
        private bool hasGroundContact;
        private double dashReadyTime;
        private bool usesWebInput;
        private float webMovement;
        private bool webJumpHeld;

        public event Action Jumped;
        public event Action Landed;
        public event Action Respawned;
        internal event Action DashStarted;
        internal event Action DashFinished;

        public float MoveInput { get; private set; }
        public float FacingDirection { get; private set; } = 1f;
        public bool DashPressed => dashEnabled && dashPressed && (AirDashEnabled || IsGrounded);
        public bool IsGrounded => groundNormal != Vector2.zero;
        public bool IsOnSlope => groundNormal.x != 0f;
        public float GroundSpeed => Vector2.Dot(body.linearVelocity, GroundTangent);
        internal Vector2 PhysicsPosition => body.position;
        internal bool HasGroundContact => hasGroundContact;
        internal bool HasJumpRequest => jumpEnabled && jumpBufferRemaining.HasValue;
        internal bool JumpHeld => usesWebInput ? webJumpHeld : jumpAction.IsPressed();
        internal bool WasGrounded { get; private set; }
        internal bool IsDashReady => Time.fixedTimeAsDouble >= dashReadyTime;
        internal bool IsDashing => stateMachine.IsDashing;
        internal bool DashEffectEnabled { get => dashEffectEnabled; set => dashEffectEnabled = value; }
        internal bool AnimatorEnabled { get => animatorEnabled; set => animatorEnabled = value; }
        internal bool AirDashEnabled { get; set; } = true;
        internal float HorizontalSpeed => body.linearVelocityX;

        private Vector2 GroundTangent => new(groundNormal.y, -groundNormal.x);

        private void Start()
        {
            if (!usesWebInput)
            {
                InputActionAsset actions = InputSystem.actions;
                moveAction = actions.FindAction("Player/Move", throwIfNotFound: true);
                jumpAction = actions.FindAction("Player/Jump", throwIfNotFound: true);
                dashAction = actions.FindAction("Player/Dash", throwIfNotFound: true);
            }

            UpdateAnimatorEnabled();
            stateMachine.ChangeState(new IdleState());
        }

        private void Update()
        {
            if (jumpEnabled == false)
            {
                jumpBufferRemaining = null;
            }
            else if (!usesWebInput && jumpAction.WasPressedThisFrame())
            {
                jumpBufferRemaining = settings.jumpBufferTime;
            }

            if (!usesWebInput)
            {
                dashPressed = dashEnabled && (dashPressed || dashAction.WasPressedThisFrame());
            }

            UpdateAnimatorEnabled();
        }

        private void FixedUpdate()
        {
            MoveInput = usesWebInput ? webMovement : moveAction.ReadValue<float>();
            if (MoveInput != 0f)
            {
                FacingDirection = Mathf.Sign(MoveInput);
            }

            bool hadGroundContact = hasGroundContact;
            WasGrounded = IsGrounded;
            groundNormal = FindGroundNormal(out hasGroundContact);
            if (hasGroundContact && hadGroundContact == false)
            {
                Landed?.Invoke();
            }

            stateMachine.Tick();
            dashPressed = false;

            if (jumpBufferRemaining is float remaining)
            {
                remaining -= Time.fixedDeltaTime;
                jumpBufferRemaining = remaining > 0f ? remaining : null;
            }
        }

        public void SetGroundSpeed(float speed, float stickSpeed)
        {
            body.gravityScale = 0f;
            body.linearVelocity = GroundTangent * speed - groundNormal * stickSpeed;
        }

        public void LaunchJump(float speed, float gravityScale)
        {
            jumpBufferRemaining = null;
            body.linearVelocityY = speed;
            body.gravityScale = gravityScale;
            Jumped?.Invoke();
        }

        internal void ApplyAirMovement()
        {
            float targetSpeed = MoveInput * settings.moveSpeed;
            float accelerationStep = settings.jumpAirAcceleration * Time.fixedDeltaTime;
            body.linearVelocityX = Mathf.MoveTowards(body.linearVelocityX, targetSpeed, accelerationStep);
        }

        internal void ScheduleDashCooldown(double dashEndTime)
        {
            dashReadyTime = dashEndTime + settings.dashCooldown;
        }

        internal void NotifyDashStarted() => DashStarted?.Invoke();

        internal void NotifyDashFinished() => DashFinished?.Invoke();

        internal void ConfigureWebInput(bool allowJump, bool allowDash)
        {
            usesWebInput = true;
            jumpEnabled = allowJump;
            dashEnabled = allowDash;
            ResetWebInput();
        }

        internal void SetWebMovement(float value) => webMovement = Mathf.Clamp(value, -1f, 1f);

        internal void SetWebJumpHeld(bool held)
        {
            if (jumpEnabled && held && !webJumpHeld)
            {
                jumpBufferRemaining = settings.jumpBufferTime;
            }

            webJumpHeld = held;
        }

        internal void QueueWebDash() => dashPressed = dashEnabled;

        internal void ResetWebInput()
        {
            webMovement = 0f;
            webJumpHeld = false;
            jumpBufferRemaining = null;
            dashPressed = false;
        }

        public void RespawnAt(Vector2 position)
        {
            MoveInput = 0f;
            FacingDirection = 1f;
            groundNormal = Vector2.zero;
            hasGroundContact = false;
            dashReadyTime = 0d;
            jumpBufferRemaining = null;
            dashPressed = false;
            stateMachine.ChangeState(new IdleState());

            body.position = position;
            body.linearVelocity = Vector2.zero;
            body.gravityScale = settings.jumpFallGravity;
            Respawned?.Invoke();
        }

        private void UpdateAnimatorEnabled()
        {
            if (visualAnimator.enabled != animatorEnabled)
            {
                visualAnimator.enabled = animatorEnabled;
            }
        }

        private Vector2 FindGroundNormal(out bool hasContact)
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(settings.groundLayers);
            filter.SetNormalAngle(90f - settings.maxGroundSlope, 90f + settings.maxGroundSlope);

            int contactCount = bodyCollider.GetContacts(filter, groundContacts);
            Vector2 normal = Vector2.zero;
            for (int i = 0; i < contactCount; i++)
            {
                if (groundContacts[i].normal.y > normal.y)
                {
                    normal = groundContacts[i].normal;
                }
            }

            hasContact = normal != Vector2.zero;
            if (hasContact)
            {
                return normal;
            }

            int hitCount = bodyCollider.Cast(Vector2.down, filter, groundHits, settings.groundProbeDistance);
            float closestDistance = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = groundHits[i];
                // A cast starting inside another collider can report an artificial up normal.
                if (hit.distance > 0f && hit.distance < closestDistance)
                {
                    normal = hit.normal;
                    closestDistance = hit.distance;
                }
            }

            return normal;
        }
    }
}
