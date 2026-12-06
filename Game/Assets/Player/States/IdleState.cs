using UnityEngine;

namespace Player.States
{
    public class IdleState : GroundedState
    {
        public override void FixedUpdate()
        {
            if (player.DashPressed && player.IsDashReady)
            {
                stateMachine.ChangeState(new DashState());
                return;
            }

            float coyoteTime = player.WasGrounded ? settings.coyoteTime : 0f;
            if (player.HasJumpRequest && (player.IsGrounded || coyoteTime > 0f))
            {
                stateMachine.ChangeState(new JumpState());
                return;
            }

            if (player.IsGrounded == false)
            {
                stateMachine.ChangeState(new FallState(coyoteTime));
                return;
            }

            if (player.MoveInput != 0f)
            {
                stateMachine.ChangeState(new MoveState());
                return;
            }

            ApplyGroundMovement();
        }

        protected override void ApplyGroundMovement()
        {
            float deceleration = player.IsOnSlope ? settings.idleSlopeDeceleration : settings.idleDeceleration;
            float speed = Mathf.MoveTowards(player.GroundSpeed, 0f, deceleration * Time.fixedDeltaTime);
            if (Mathf.Abs(speed) < settings.idleStopSpeed)
            {
                speed = 0f;
            }

            player.SetGroundSpeed(speed, settings.idleGroundStickSpeed);
        }
    }
}
