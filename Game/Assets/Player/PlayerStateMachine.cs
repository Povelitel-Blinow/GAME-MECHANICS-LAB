using Player.States;
using UnityEngine;
using VContainer;

namespace Player
{
    public class PlayerStateMachine : MonoBehaviour
    {
        [Inject] private IObjectResolver resolver;

        private PlayerState currentState;

        internal bool IsDashing => currentState is DashState;

        internal void Tick()
        {
            currentState.FixedUpdate();
        }

        public void ChangeState(PlayerState newState)
        {
            if (currentState == newState)
            {
                return;
            }

            resolver.Inject(newState);
            currentState?.OnExit();
            currentState = newState;
            currentState.OnEnter();
        }
    }
}
