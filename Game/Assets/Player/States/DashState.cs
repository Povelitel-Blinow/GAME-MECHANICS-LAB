using UnityEngine;

namespace Player.States
{
    public class DashState : PlayerState
    {
        private double endTime;
        private float direction;

        public override void OnEnter()
        {
            direction = player.FacingDirection;
            endTime = Time.fixedTimeAsDouble + settings.dashDuration;
            player.ScheduleDashCooldown(endTime);

            body.gravityScale = 0f;
            body.linearVelocity = new Vector2(direction * settings.dashSpeed, 0f);
            player.NotifyDashStarted();
        }

        public override void FixedUpdate()
        {
            if (Time.fixedTimeAsDouble < endTime)
            {
                body.linearVelocity = new Vector2(direction * settings.dashSpeed, 0f);
                return;
            }

            if (player.HasGroundContact == false)
            {
                stateMachine.ChangeState(new FallState());
                return;
            }

            if (player.HasJumpRequest)
            {
                stateMachine.ChangeState(new JumpState());
                return;
            }

            stateMachine.ChangeState(player.MoveInput == 0f ? new IdleState() : new MoveState());
        }

        public override void OnExit()
        {
            float exitSpeed = Mathf.Clamp(body.linearVelocityX, -settings.dashExitSpeed, settings.dashExitSpeed);
            body.linearVelocity = new Vector2(exitSpeed, 0f);
            player.NotifyDashFinished();
        }
    }
}
