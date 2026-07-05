using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class PauseMenuController : MonoBehaviour
    {
        [Header("Pause UI")]
        [SerializeField]
        private GameObject pauseRoot;

        [SerializeField]
        private CanvasGroup pauseCanvasGroup;

        [SerializeField]
        private RectTransform centerPanel;

        [SerializeField]
        private Button continueButton;

        [SerializeField]
        private Button settingsButton;

        [SerializeField]
        private Button mainMenuButton;

        [SerializeField]
        private CanvasGroup[] buttonCanvasGroups;

        [Header("Gameplay")]
        [SerializeField]
        private GameManager gameManager;

        [Header("Animation")]
        [SerializeField, Min(0f)]
        private float openDuration = 0.2f;

        [SerializeField, Min(0f)]
        private float closeDuration = 0.16f;

        [SerializeField, Min(0f)]
        private float buttonStagger = 0.06f;

        private Sequence pauseSequence;
        private Tween feedbackTween;
        private bool isTransitioning;

        public static bool IsPaused { get; private set; }

        private void Awake()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            BindButtons();
            HideImmediately();
        }

        private void Update()
        {
            if (gameManager != null && gameManager.IsGameOver)
            {
                if (IsPaused)
                {
                    HideImmediately();
                    Time.timeScale = 1f;
                }

                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || isTransitioning)
            {
                return;
            }

            if (IsPaused)
            {
                ClosePause();
            }
            else
            {
                OpenPause();
            }
        }

        public void OpenPause()
        {
            if (IsPaused
                || isTransitioning
                || (gameManager != null && gameManager.IsGameOver)
                || pauseRoot == null)
            {
                return;
            }

            KillTweens();
            IsPaused = true;
            isTransitioning = true;
            pauseRoot.SetActive(true);

            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 0f;
                pauseCanvasGroup.interactable = false;
                pauseCanvasGroup.blocksRaycasts = true;
            }

            if (centerPanel != null)
            {
                centerPanel.localScale = Vector3.one * 0.9f;
            }

            PrepareButtonGroups();
            Time.timeScale = 0f;

            try
            {
                pauseSequence = DOTween.Sequence().SetUpdate(true);

                if (pauseCanvasGroup != null)
                {
                    pauseSequence.Append(pauseCanvasGroup.DOFade(1f, openDuration));
                }

                if (centerPanel != null)
                {
                    pauseSequence.Join(
                        centerPanel.DOScale(1f, openDuration).SetEase(Ease.OutBack));
                }

                if (buttonCanvasGroups != null)
                {
                    for (int i = 0; i < buttonCanvasGroups.Length; i++)
                    {
                        CanvasGroup buttonGroup = buttonCanvasGroups[i];
                        if (buttonGroup == null)
                        {
                            continue;
                        }

                        pauseSequence.Insert(
                            i * buttonStagger,
                            buttonGroup.DOFade(1f, openDuration));
                    }
                }

                pauseSequence.OnComplete(CompleteOpenImmediately);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Pause opening animation skipped: {exception.Message}");
                CompleteOpenImmediately();
            }
        }

        public void ClosePause()
        {
            if (!IsPaused || isTransitioning)
            {
                return;
            }

            KillTweens();
            isTransitioning = true;

            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.interactable = false;
            }

            try
            {
                pauseSequence = DOTween.Sequence().SetUpdate(true);

                if (pauseCanvasGroup != null)
                {
                    pauseSequence.Append(pauseCanvasGroup.DOFade(0f, closeDuration));
                }

                if (centerPanel != null)
                {
                    pauseSequence.Join(
                        centerPanel.DOScale(0.9f, closeDuration).SetEase(Ease.InBack));
                }

                pauseSequence.OnComplete(CompleteCloseImmediately);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Pause closing animation skipped: {exception.Message}");
                CompleteCloseImmediately();
            }
        }

        public void ShowSettingsPlaceholder()
        {
            Debug.Log("Settings are not implemented yet");

            if (settingsButton == null)
            {
                return;
            }

            try
            {
                feedbackTween?.Kill();
                settingsButton.transform.localScale = Vector3.one;
                feedbackTween = settingsButton.transform
                    .DOPunchScale(Vector3.one * 0.08f, 0.25f, 6, 0.5f)
                    .SetUpdate(true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Settings feedback animation skipped: {exception.Message}");
                settingsButton.transform.localScale = Vector3.one;
            }
        }

        public void ReturnToMainMenu()
        {
            KillTweens();
            IsPaused = false;
            isTransitioning = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        private void BindButtons()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(ClosePause);
                continueButton.onClick.AddListener(ClosePause);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(ShowSettingsPlaceholder);
                settingsButton.onClick.AddListener(ShowSettingsPlaceholder);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
                mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            }
        }

        private void PrepareButtonGroups()
        {
            if (buttonCanvasGroups == null)
            {
                return;
            }

            foreach (CanvasGroup buttonGroup in buttonCanvasGroups)
            {
                if (buttonGroup != null)
                {
                    buttonGroup.alpha = 0f;
                }
            }
        }

        private void CompleteOpenImmediately()
        {
            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 1f;
                pauseCanvasGroup.interactable = true;
                pauseCanvasGroup.blocksRaycasts = true;
            }

            if (centerPanel != null)
            {
                centerPanel.localScale = Vector3.one;
            }

            if (buttonCanvasGroups != null)
            {
                foreach (CanvasGroup buttonGroup in buttonCanvasGroups)
                {
                    if (buttonGroup != null)
                    {
                        buttonGroup.alpha = 1f;
                    }
                }
            }

            isTransitioning = false;
        }

        private void CompleteCloseImmediately()
        {
            if (pauseRoot != null)
            {
                pauseRoot.SetActive(false);
            }

            Time.timeScale = 1f;
            IsPaused = false;
            isTransitioning = false;
        }

        private void HideImmediately()
        {
            KillTweens();
            IsPaused = false;
            isTransitioning = false;

            if (pauseCanvasGroup != null)
            {
                pauseCanvasGroup.alpha = 0f;
                pauseCanvasGroup.interactable = false;
                pauseCanvasGroup.blocksRaycasts = false;
            }

            if (centerPanel != null)
            {
                centerPanel.localScale = Vector3.one;
            }

            if (pauseRoot != null)
            {
                pauseRoot.SetActive(false);
            }
        }

        private void KillTweens()
        {
            pauseSequence?.Kill();
            feedbackTween?.Kill();
            pauseSequence = null;
            feedbackTween = null;
        }

        private void OnDestroy()
        {
            KillTweens();

            if (IsPaused)
            {
                Time.timeScale = 1f;
            }

            IsPaused = false;
        }

        private void OnValidate()
        {
            openDuration = Mathf.Max(0f, openDuration);
            closeDuration = Mathf.Max(0f, closeDuration);
            buttonStagger = Mathf.Max(0f, buttonStagger);
        }
    }
}
