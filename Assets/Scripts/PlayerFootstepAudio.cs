using UnityEngine;

namespace MySummerFactory
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        [SerializeField]
        private PlayerController playerController;

        [SerializeField]
        private GameManager gameManager;

        private float footstepTimer;
        private bool wasMovingLastFrame;

        private void Update()
        {
            GameAudioManager audioManager = GameAudioManager.Instance;
            bool isMoving = audioManager != null
                && playerController != null
                && playerController.CanMove
                && playerController.MoveInput.sqrMagnitude > 0.01f
                && !PauseMenuController.IsPaused
                && (gameManager == null || !gameManager.IsGameOver);

            if (!isMoving)
            {
                if (wasMovingLastFrame)
                {
                    audioManager?.StopFootsteps();
                }

                wasMovingLastFrame = false;
                footstepTimer = 0f;
                return;
            }

            if (!wasMovingLastFrame)
            {
                audioManager.PlayFootstep();
                wasMovingLastFrame = true;
                footstepTimer = audioManager.FootstepInterval;
                return;
            }

            footstepTimer -= Time.deltaTime;
            if (footstepTimer > 0f)
            {
                return;
            }

            audioManager.PlayFootstep();
            footstepTimer = audioManager.FootstepInterval;
        }

        private void OnDisable()
        {
            GameAudioManager.Instance?.StopFootsteps();
            wasMovingLastFrame = false;
            footstepTimer = 0f;
        }
    }
}
