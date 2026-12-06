using UnityEngine;
using VContainer;

namespace Player
{
    public class PlayerVisualAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform glasses;
        [SerializeField] private PlayerController player;

        [Inject] private PlayerSettings settings;
        [Inject] private Rigidbody2D body;

        private Vector3 restScale;
        private Quaternion restRotation;
        private Vector3 glassesRestPosition;
        private float lean;
        private float leanVelocity;
        private float facing = 1f;
        private float squashRemaining;
        private float dashStretchProgress;

        private void Awake()
        {
            restScale = transform.localScale;
            restRotation = transform.localRotation;
            glassesRestPosition = glasses.localPosition;
        }

        private void OnEnable()
        {
            player.Jumped += PlaySquash;
            player.Landed += PlaySquash;
            player.Respawned += ResetPose;
        }

        private void OnDisable()
        {
            player.Jumped -= PlaySquash;
            player.Landed -= PlaySquash;
            player.Respawned -= ResetPose;
            ResetPose();
        }

        private void LateUpdate()
        {
            float horizontalSpeed = body.linearVelocityX;
            float speedRatio = settings.moveSpeed > 0f
                ? Mathf.Clamp(horizontalSpeed / settings.moveSpeed, -1f, 1f)
                : 0f;
            float targetLean = -speedRatio * settings.maxLeanAngle;
            float leanSmoothTime = settings.leanSmoothTime;
            lean = leanSmoothTime > 0f
                ? Mathf.SmoothDamp(lean, targetLean, ref leanVelocity, leanSmoothTime)
                : targetLean;
            transform.localRotation = restRotation * Quaternion.Euler(0f, 0f, lean);

            float direction = Mathf.Approximately(horizontalSpeed, 0f) ? player.FacingDirection : Mathf.Sign(horizontalSpeed);
            float turnDuration = settings.moveTurnDuration;
            facing = turnDuration > 0f
                ? Mathf.MoveTowards(facing, direction, 2f * Time.deltaTime / turnDuration)
                : direction;
            Vector3 glassesPosition = glassesRestPosition;
            glassesPosition.x *= Mathf.SmoothStep(-1f, 1f, (facing + 1f) * 0.5f);
            glasses.localPosition = glassesPosition;

            UpdateScale();
        }

        private void UpdateScale()
        {
            float squashDuration = settings.squashDuration;
            float squash = squashDuration > 0f
                ? Mathf.SmoothStep(0f, settings.squashAmount, squashRemaining / squashDuration)
                : 0f;
            squashRemaining = Mathf.Max(0f, squashRemaining - Time.deltaTime);

            if (player.DashEffectEnabled)
            {
                bool isDashing = player.IsDashing;
                float target = isDashing ? 1f : 0f;
                float duration = isDashing ? squashDuration / 3f : squashDuration;
                dashStretchProgress = duration > 0f
                    ? Mathf.MoveTowards(dashStretchProgress, target, Time.deltaTime / duration)
                    : target;
            }
            else
            {
                dashStretchProgress = 0f;
            }

            float dashStretch = Mathf.SmoothStep(0f, settings.squashAmount, dashStretchProgress);
            float width = 1f + Mathf.Max(squash * 0.5f, dashStretch * 1.5f);
            float height = 1f - Mathf.Max(squash, dashStretch * 0.5f);
            transform.localScale = Vector3.Scale(restScale, new Vector3(width, height, 1f));
        }

        private void PlaySquash()
        {
            squashRemaining = settings.squashDuration;
        }

        private void ResetPose()
        {
            lean = 0f;
            leanVelocity = 0f;
            facing = 1f;
            squashRemaining = 0f;
            dashStretchProgress = 0f;

            transform.localScale = restScale;
            transform.localRotation = restRotation;
            glasses.localPosition = glassesRestPosition;
        }
    }
}
