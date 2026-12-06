using UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace Player
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class RespawnTrigger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform spawnPoint;

#if !UNITY_WEBGL || UNITY_EDITOR
        private InputAction restartAction;

        private void Start()
        {
            if (player != null)
            {
                restartAction = InputSystem.actions.FindAction("Player/Restart", throwIfNotFound: true);
            }
        }

        private void LateUpdate()
        {
            if (restartAction?.WasPressedThisFrame() == true)
            {
                player.RespawnAt(spawnPoint.position);
            }
        }
#endif

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D collider)
        {
            if (enabled && collider?.attachedRigidbody.GetComponent<PlayerScope>() is PlayerScope playerScope)
            {
                playerScope.Controller.RespawnAt(spawnPoint.position);
            }
        }
    }
}
