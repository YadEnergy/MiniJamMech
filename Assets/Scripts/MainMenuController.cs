using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [Header("Menu UI")]
        [SerializeField]
        private CanvasGroup menuCanvasGroup;

        [SerializeField]
        private RectTransform titleTransform;

        [SerializeField]
        private Button startGameButton;

        [SerializeField]
        private Button settingsButton;

        [SerializeField]
        private Button quitGameButton;

        [SerializeField]
        private CanvasGroup[] buttonCanvasGroups;

        [Header("UI Input")]
        [SerializeField]
        private InputSystemUIInputModule uiInputModule;

        [SerializeField]
        private InputActionAsset uiActions;

        [Header("Animation")]
        [SerializeField, Min(0f)]
        private float fadeDuration = 0.35f;

        [SerializeField, Min(0f)]
        private float elementDuration = 0.25f;

        [SerializeField, Min(0f)]
        private float buttonStagger = 0.08f;

        private readonly List<InputActionReference> runtimeActionReferences =
            new List<InputActionReference>(10);

        private Sequence introSequence;
        private Tween feedbackTween;

        private void Awake()
        {
            Time.timeScale = 1f;
            ConfigureUIInput();
            BindButtons();
            PrepareAnimationState();
        }

        private void Start()
        {
            try
            {
                PlayIntro();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Main menu animation skipped: {exception.Message}");
                ShowImmediately();
            }
        }

        public void StartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("FactoryPrototype");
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

        public void QuitGame()
        {
#if UNITY_EDITOR
            Debug.Log("Quit Game pressed");
#else
            Application.Quit();
#endif
        }

        private void BindButtons()
        {
            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveListener(StartGame);
                startGameButton.onClick.AddListener(StartGame);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(ShowSettingsPlaceholder);
                settingsButton.onClick.AddListener(ShowSettingsPlaceholder);
            }

            if (quitGameButton != null)
            {
                quitGameButton.onClick.RemoveListener(QuitGame);
                quitGameButton.onClick.AddListener(QuitGame);
            }
        }

        private void PrepareAnimationState()
        {
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.alpha = 0f;
                menuCanvasGroup.interactable = false;
                menuCanvasGroup.blocksRaycasts = false;
            }

            if (titleTransform != null)
            {
                titleTransform.localScale = Vector3.one * 0.8f;
            }

            if (buttonCanvasGroups == null)
            {
                return;
            }

            foreach (CanvasGroup buttonGroup in buttonCanvasGroups)
            {
                if (buttonGroup == null)
                {
                    continue;
                }

                buttonGroup.alpha = 0f;
                buttonGroup.transform.localScale = Vector3.one * 0.9f;
            }
        }

        private void PlayIntro()
        {
            introSequence?.Kill();
            introSequence = DOTween.Sequence().SetUpdate(true);

            if (menuCanvasGroup != null)
            {
                introSequence.Append(menuCanvasGroup.DOFade(1f, fadeDuration));
            }

            if (titleTransform != null)
            {
                introSequence.Join(
                    titleTransform.DOScale(1f, elementDuration).SetEase(Ease.OutBack));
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

                    float startTime = fadeDuration * 0.5f + (i * buttonStagger);
                    introSequence.Insert(startTime, buttonGroup.DOFade(1f, elementDuration));
                    introSequence.Insert(
                        startTime,
                        buttonGroup.transform.DOScale(1f, elementDuration).SetEase(Ease.OutBack));
                }
            }

            introSequence.OnComplete(() =>
            {
                if (menuCanvasGroup != null)
                {
                    menuCanvasGroup.interactable = true;
                    menuCanvasGroup.blocksRaycasts = true;
                }
            });
        }

        private void ShowImmediately()
        {
            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.alpha = 1f;
                menuCanvasGroup.interactable = true;
                menuCanvasGroup.blocksRaycasts = true;
            }

            if (titleTransform != null)
            {
                titleTransform.localScale = Vector3.one;
            }

            if (buttonCanvasGroups == null)
            {
                return;
            }

            foreach (CanvasGroup buttonGroup in buttonCanvasGroups)
            {
                if (buttonGroup != null)
                {
                    buttonGroup.alpha = 1f;
                    buttonGroup.transform.localScale = Vector3.one;
                }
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
            uiInputModule.trackedDeviceOrientation =
                CreateActionReference("UI/TrackedDeviceOrientation");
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
            introSequence?.Kill();
            feedbackTween?.Kill();

            foreach (InputActionReference actionReference in runtimeActionReferences)
            {
                if (actionReference != null)
                {
                    Destroy(actionReference);
                }
            }

            runtimeActionReferences.Clear();
        }

        private void OnValidate()
        {
            fadeDuration = Mathf.Max(0f, fadeDuration);
            elementDuration = Mathf.Max(0f, elementDuration);
            buttonStagger = Mathf.Max(0f, buttonStagger);
        }
    }
}
