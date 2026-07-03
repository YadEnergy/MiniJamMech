using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class GameUI : MonoBehaviour
    {
        [Header("Gameplay HUD")]
        [SerializeField]
        private TMP_Text scoreText;

        [SerializeField]
        private TMP_Text strikeText;

        [SerializeField]
        private TMP_Text carriedPartText;

        [SerializeField]
        private TMP_Text interactionPromptText;

        [SerializeField]
        private TMP_Text warningMessageText;

        [Header("Game Over")]
        [SerializeField]
        private GameObject gameOverPanel;

        [SerializeField]
        private TMP_Text lossMessageText;

        [SerializeField]
        private TMP_Text finalScoreText;

        [SerializeField]
        private Button restartButton;

        [SerializeField]
        private GameObject qtePanel;

        [Header("UI Input")]
        [SerializeField]
        private InputSystemUIInputModule uiInputModule;

        [SerializeField]
        private InputActionAsset uiActions;

        private readonly List<InputActionReference> runtimeActionReferences =
            new List<InputActionReference>(10);

        private void Awake()
        {
            ConfigureUIInput();
        }

        public void Initialize(GameManager gameManager, int score, int strikes, int maxStrikes)
        {
            UpdateScore(score);
            UpdateStrikes(strikes, maxStrikes);
            SetCarriedPart(null);
            SetInteractionPrompt(string.Empty);
            SetWarningMessage(string.Empty);

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (qtePanel != null)
            {
                qtePanel.SetActive(false);
            }

            if (lossMessageText != null)
            {
                lossMessageText.text = "You were fired!";
            }

            if (restartButton != null && gameManager != null)
            {
                restartButton.onClick.RemoveListener(gameManager.RestartGame);
                restartButton.onClick.AddListener(gameManager.RestartGame);
            }
        }

        public void UpdateScore(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"Score: {score}";
            }
        }

        public void UpdateStrikes(int strikes, int maxStrikes)
        {
            if (strikeText != null)
            {
                strikeText.text = $"Strikes: {strikes} / {maxStrikes}";
            }
        }

        public void SetCarriedPart(PartType? partType)
        {
            if (carriedPartText != null)
            {
                carriedPartText.text = partType.HasValue
                    ? $"Carrying: {partType.Value}"
                    : "Carrying: None";
            }
        }

        public void SetInteractionPrompt(string message)
        {
            if (interactionPromptText != null && interactionPromptText.text != message)
            {
                interactionPromptText.text = message;
            }
        }

        public void SetWarningMessage(string message)
        {
            if (warningMessageText != null && warningMessageText.text != message)
            {
                warningMessageText.text = message;
            }
        }

        public void ShowGameOver(int finalScore)
        {
            SetInteractionPrompt(string.Empty);
            SetWarningMessage(string.Empty);

            if (qtePanel != null)
            {
                qtePanel.SetActive(false);
            }

            if (finalScoreText != null)
            {
                finalScoreText.text = $"Final Score: {finalScore}";
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }

            if (restartButton != null)
            {
                restartButton.interactable = true;
                restartButton.Select();
            }
        }

        private void ConfigureUIInput()
        {
            if (uiInputModule == null || uiActions == null)
            {
                return;
            }

            uiInputModule.actionsAsset = uiActions;
            uiInputModule.move = CreateActionReference("UI/Navigate");
            uiInputModule.submit = CreateActionReference("UI/Submit");
            uiInputModule.cancel = CreateActionReference("UI/Cancel");
            uiInputModule.point = CreateActionReference("UI/Point");
            uiInputModule.leftClick = CreateActionReference("UI/Click");
            uiInputModule.rightClick = CreateActionReference("UI/RightClick");
            uiInputModule.middleClick = CreateActionReference("UI/MiddleClick");
            uiInputModule.scrollWheel = CreateActionReference("UI/ScrollWheel");
            uiInputModule.trackedDevicePosition = CreateActionReference("UI/TrackedDevicePosition");
            uiInputModule.trackedDeviceOrientation = CreateActionReference("UI/TrackedDeviceOrientation");
        }

        private InputActionReference CreateActionReference(string actionPath)
        {
            InputAction action = uiActions.FindAction(actionPath, false);
            if (action == null)
            {
                return null;
            }

            InputActionReference actionReference = InputActionReference.Create(action);
            runtimeActionReferences.Add(actionReference);
            return actionReference;
        }

        private void OnDestroy()
        {
            foreach (InputActionReference actionReference in runtimeActionReferences)
            {
                if (actionReference != null)
                {
                    Destroy(actionReference);
                }
            }

            runtimeActionReferences.Clear();
        }
    }
}
