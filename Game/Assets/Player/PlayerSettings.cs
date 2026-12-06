using UnityEngine;

namespace Player
{
    [CreateAssetMenu(menuName = "Player/PlayerSettings")]
    public class PlayerSettings : ScriptableObject
    {
        [Header("Ground")]
        public LayerMask groundLayers;
        public float groundProbeDistance;
        [Range(0f, 89f)] public float maxGroundSlope;

        [Header("Idle")]
        public float idleDeceleration;
        public float idleSlopeDeceleration;
        public float idleStopSpeed;
        public float idleGroundStickSpeed;

        [Header("Move")]
        public float moveSpeed;
        public float moveAcceleration;
        public float moveGroundStickSpeed;
        [Tooltip("Time in seconds for the glasses to turn from one side to the other.")]
        public float moveTurnDuration;

        [Header("Jump")]
        public float jumpSpeed;
        public float jumpAirAcceleration;
        public float jumpRiseGravity;
        public float jumpFallGravity;

        [Header("Jump Polish")]
        [Tooltip("Seconds to remember a jump press before landing. Zero keeps the press for the next physics step only.")]
        public float jumpBufferTime;
        [Tooltip("Seconds after leaving the ground during which a jump is still possible.")]
        public float coyoteTime;
        [Tooltip("Fraction of upward speed retained when the jump button is released. One gives a fixed jump height.")]
        [Range(0f, 1f)] public float jumpReleaseSpeedMultiplier;

        [Header("Dash")]
        public float dashSpeed;
        public float dashDuration;
        public float dashCooldown;
        public float dashExitSpeed;

        [Header("Visual")]
        public float maxLeanAngle;
        public float leanSmoothTime;
        [Range(0f, 0.65f)] public float squashAmount;
        public float squashDuration;
    }
}
