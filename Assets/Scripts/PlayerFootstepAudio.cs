using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        [SerializeField]
        private PlayerController playerController;

        [SerializeField]
        private GameManager gameManager;

        private float nextFootstepTime;

        private void Update()
        {
            GameAudioManager audioManager = GameAudioManager.Instance;
            if (audioManager == null
                || playerController == null
                || !playerController.CanMove
                || playerController.MoveInput.sqrMagnitude <= 0.01f
                || PauseMenuController.IsPaused
                || (gameManager != null && gameManager.IsGameOver))
            {
                nextFootstepTime = Time.time;
                return;
            }

            if (Time.time < nextFootstepTime)
            {
                return;
            }

            audioManager.PlayFootstep();
            nextFootstepTime = Time.time + audioManager.FootstepInterval;
        }
    }
}
