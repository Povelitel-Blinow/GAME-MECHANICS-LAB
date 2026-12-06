using System;
using Player;
using UnityEngine;

namespace WebLab
{
    internal sealed class DemoMetrics
    {
        private readonly PlayerController player;
        private readonly PlayerSettings settings;
        private Values values;
        private float previousSpeed;
        private float accelerationDirection;
        private float accelerationTime;
        private double? jumpStart;
        private float jumpStartY;
        private float jumpHeight;
        private float? dashStartX;

        public Values Current => values;
        public bool HasNewResult { get; set; }

        public DemoMetrics(PlayerController player, PlayerSettings settings)
        {
            this.player = player;
            this.settings = settings;
            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.DashStarted += OnDashStarted;
            player.DashFinished += OnDashFinished;
            player.Respawned += ClearTracking;
            Reset();
        }

        public void Sample()
        {
            values.speed = Mathf.Abs(player.HorizontalSpeed);
            if (jumpStart.HasValue)
            {
                SampleJumpHeight();
            }

            float direction = Mathf.Sign(player.MoveInput);
            if (player.IsDashing || player.MoveInput == 0f)
            {
                accelerationDirection = 0f;
            }
            else if (previousSpeed < .05f && accelerationDirection != direction)
            {
                accelerationDirection = direction;
                accelerationTime = 0f;
            }

            if (accelerationDirection != 0f && direction == accelerationDirection)
            {
                accelerationTime += Time.fixedDeltaTime;
                if (values.speed >= settings.moveSpeed * Mathf.Abs(player.MoveInput) - .01f)
                {
                    values.accelerationTime = accelerationTime;
                    HasNewResult = true;
                    accelerationDirection = 0f;
                }
            }
            else
            {
                accelerationDirection = 0f;
            }

            previousSpeed = values.speed;
        }

        public void Reset()
        {
            values = new Values { accelerationTime = -1, jumpHeight = -1, airTime = -1, dashDistance = -1 };
            HasNewResult = true;
            ClearTracking();
        }

        public void Unsubscribe()
        {
            player.Jumped -= OnJumped;
            player.Landed -= OnLanded;
            player.DashStarted -= OnDashStarted;
            player.DashFinished -= OnDashFinished;
            player.Respawned -= ClearTracking;
        }

        private void OnJumped()
        {
            jumpStart = Time.fixedTimeAsDouble;
            jumpStartY = player.PhysicsPosition.y;
            jumpHeight = 0f;
        }

        private void SampleJumpHeight()
        {
            jumpHeight = Mathf.Max(jumpHeight, player.PhysicsPosition.y - jumpStartY);
        }

        private void OnLanded()
        {
            if (jumpStart is double started && Time.fixedTimeAsDouble > started)
            {
                SampleJumpHeight();
                values.jumpHeight = jumpHeight;
                values.airTime = (float)(Time.fixedTimeAsDouble - started);
                jumpStart = null;
                HasNewResult = true;
            }
        }

        private void OnDashStarted() => dashStartX = player.PhysicsPosition.x;

        private void OnDashFinished()
        {
            if (dashStartX is float startX)
            {
                values.dashDistance = Mathf.Abs(player.PhysicsPosition.x - startX);
                dashStartX = null;
                HasNewResult = true;
            }
        }

        private void ClearTracking()
        {
            jumpStart = null;
            dashStartX = null;
            accelerationDirection = 0;
            previousSpeed = 0;
        }

        [Serializable]
        internal struct Values
        {
            public float speed;
            public float accelerationTime;
            public float jumpHeight;
            public float airTime;
            public float dashDistance;
        }
    }
}
