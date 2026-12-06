using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Player
{
    public class PlayerScope : LifetimeScope
    {
        [Header("References")]
        [SerializeField] private PlayerSettings settings;
        [SerializeField] private CapsuleCollider2D bodyCollider;
        [SerializeField] private PlayerController controller;
        [SerializeField] private PlayerVisualAnimator visualAnimator;

        public PlayerController Controller => controller;
        public PlayerSettings Settings { get; private set; }

        private void OnValidate()
        {
            controller ??= GetComponent<PlayerController>();
        }

        protected override void Configure(IContainerBuilder builder)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Settings = Instantiate(settings);
#else
            Settings = settings;
#endif
            builder.UseComponents(transform, components =>
            {
                components.AddInHierarchy<Rigidbody2D>();
                components.AddInHierarchy<PlayerStateMachine>();
                components.AddInstance(controller);
                components.AddInstance(Settings);
                components.AddInstance(bodyCollider);
                components.AddInstance(visualAnimator);
            });
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Settings != settings)
            {
                Destroy(Settings);
            }
        }
    }
}
