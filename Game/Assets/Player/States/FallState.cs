using UnityEngine;

namespace Player.States
{
    public class FallState : PlayerState
    {
        private readonly double coyoteEndsAt;

        public FallState(float coyoteTime = 0f)
        {
            coyoteEndsAt = Time.fixedTimeAsDouble + coyoteTime;
        }

        public override void OnEnter()
        {
            ApplyGravity();
        }

        public override void FixedUpdate()
        {
            if (player.DashPressed && player.IsDashReady)
            {
                stateMachine.ChangeState(new DashState());
                return;
            }

            bool landed = player.HasGroundContact;
            if (player.HasJumpRequest && (landed || Time.fixedTimeAsDouble < coyoteEndsAt))
            {
                stateMachine.ChangeState(new JumpState());
                return;
            }

            if (landed)
            {
                stateMachine.ChangeState(player.MoveInput == 0f ? new IdleState() : new MoveState());
                return;
            }

            player.ApplyAirMovement();
            ApplyGravity();
        }

        private void ApplyGravity()
        {
            // Leaving a slope can carry upward velocity into the air.
            body.gravityScale = body.linearVelocityY > 0f ? settings.jumpRiseGravity : settings.jumpFallGravity;
        }
    }
}
