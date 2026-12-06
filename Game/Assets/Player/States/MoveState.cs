using UnityEngine;

namespace Player.States
{
    public class MoveState : GroundedState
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

            if (player.MoveInput == 0f)
            {
                stateMachine.ChangeState(new IdleState());
                return;
            }

            ApplyGroundMovement();
        }

        protected override void ApplyGroundMovement()
        {
            float targetSpeed = player.MoveInput * settings.moveSpeed;
            float accelerationStep = settings.moveAcceleration * Time.fixedDeltaTime;
            float speed = Mathf.MoveTowards(player.GroundSpeed, targetSpeed, accelerationStep);
            player.SetGroundSpeed(speed, settings.moveGroundStickSpeed);
        }
    }
}
