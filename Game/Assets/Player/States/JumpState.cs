namespace Player.States
{
    public class JumpState : PlayerState
    {
        private bool jumpCutApplied;

        public override void OnEnter()
        {
            jumpCutApplied = player.JumpHeld == false;
            float speed = jumpCutApplied ? settings.jumpSpeed * settings.jumpReleaseSpeedMultiplier : settings.jumpSpeed;
            player.LaunchJump(speed, settings.jumpRiseGravity);
        }

        public override void FixedUpdate()
        {
            if (player.DashPressed && player.IsDashReady)
            {
                stateMachine.ChangeState(new DashState());
                return;
            }

            if (player.HasGroundContact && body.linearVelocityY <= 0f)
            {
                if (player.HasJumpRequest)
                {
                    stateMachine.ChangeState(new JumpState());
                    return;
                }

                stateMachine.ChangeState(player.MoveInput == 0f ? new IdleState() : new MoveState());
                return;
            }

            player.ApplyAirMovement();

            if (body.linearVelocityY > 0f && jumpCutApplied == false && player.JumpHeld == false)
            {
                body.linearVelocityY *= settings.jumpReleaseSpeedMultiplier;
                jumpCutApplied = true;
            }

            if (body.linearVelocityY <= 0f)
            {
                stateMachine.ChangeState(new FallState());
            }
        }
    }
}
