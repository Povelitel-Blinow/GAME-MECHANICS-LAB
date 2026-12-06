namespace Player.States
{
    public abstract class GroundedState : PlayerState
    {
        public override void OnEnter()
        {
            if (player.IsGrounded)
            {
                ApplyGroundMovement();
            }
        }

        protected abstract void ApplyGroundMovement();
    }
}
