using UnityEngine;
using VContainer;

namespace Player.States
{
    public abstract class PlayerState
    {
        [Inject] protected PlayerController player;
        [Inject] protected PlayerSettings settings;
        [Inject] protected PlayerStateMachine stateMachine;
        [Inject] protected Rigidbody2D body;

        public virtual void OnEnter() { }
        public abstract void FixedUpdate();
        public virtual void OnExit() { }
    }
}
