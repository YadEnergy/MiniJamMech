using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class QTEController : MonoBehaviour
    {
        [Header("QTE UI")]
        [SerializeField]
        private GameObject qtePanel;

        [SerializeField]
        private RectTransform marker;

        [SerializeField]
        private RectTransform successZone;

        [Header("Timing")]
        [SerializeField, Min(0.01f)]
        private float markerSpeed = 1.5f;

        [SerializeField, Range(0.05f, 1f)]
        private float successZoneSize = 0.25f;

        [SerializeField, Min(1f)]
        private float markerRange = 560f;

        [SerializeField]
        private bool randomizeSuccessZone = true;

        [Header("Gameplay References")]
        [SerializeField]
        private PlayerController playerController;

        [SerializeField]
        private GameManager gameManager;

        private Action successCallback;
        private Action failureCallback;
        private Action cancelCallback;
        private CarSlot targetSlot;
        private CarController targetCar;
        private float markerPosition;
        private float markerDirection = 1f;

        public bool IsActive { get; private set; }
        public CarController TargetCar => targetCar;

        private void Awake()
        {
            SetPanelVisible(false);
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }

            if (gameManager != null && gameManager.IsGameOver)
            {
                CancelActiveQTE(false);
                return;
            }

            if (!IsTargetValid())
            {
                CancelActiveQTE(true);
                return;
            }

            MoveMarker();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                ResolveAttempt();
            }
        }

        public bool StartQTE(
            CarSlot slot,
            Action onSuccess,
            Action onFailure,
            Action onCancelled)
        {
            if (IsActive
                || slot == null
                || slot.IsInstalled
                || (gameManager != null && gameManager.IsGameOver))
            {
                return false;
            }

            CarController car = slot.GetComponentInParent<CarController>();
            if (car == null || !car.IsActiveCar || car.HasBeenEvaluated)
            {
                return false;
            }

            targetSlot = slot;
            targetCar = car;
            successCallback = onSuccess;
            failureCallback = onFailure;
            cancelCallback = onCancelled;
            markerPosition = 0f;
            markerDirection = 1f;
            IsActive = true;

            PositionSuccessZone();
            UpdateMarkerVisual();
            SetPanelVisible(true);
            playerController?.SetInputLocked(true);
            return true;
        }

        public void CancelForCar(CarController car)
        {
            if (IsActive && car != null && targetCar == car)
            {
                CancelActiveQTE(true);
            }
        }

        public void CancelActiveQTE(bool unlockPlayer = true)
        {
            if (!IsActive)
            {
                SetPanelVisible(false);
                return;
            }

            Action callback = cancelCallback;
            ResetState(unlockPlayer);
            callback?.Invoke();
        }

        private void MoveMarker()
        {
            markerPosition += markerDirection * markerSpeed * Time.deltaTime;

            if (markerPosition >= 1f)
            {
                markerPosition = 1f;
                markerDirection = -1f;
            }
            else if (markerPosition <= 0f)
            {
                markerPosition = 0f;
                markerDirection = 1f;
            }

            UpdateMarkerVisual();
        }

        private void UpdateMarkerVisual()
        {
            if (marker == null)
            {
                return;
            }

            Vector2 position = marker.anchoredPosition;
            position.x = Mathf.Lerp(-markerRange * 0.5f, markerRange * 0.5f, markerPosition);
            marker.anchoredPosition = position;
        }

        private void PositionSuccessZone()
        {
            if (successZone == null)
            {
                return;
            }

            float zoneWidth = markerRange * successZoneSize;
            Vector2 size = successZone.sizeDelta;
            size.x = zoneWidth;
            successZone.sizeDelta = size;

            float maximumCenterOffset = Mathf.Max(0f, (markerRange - zoneWidth) * 0.5f);
            float center = randomizeSuccessZone
                ? UnityEngine.Random.Range(-maximumCenterOffset, maximumCenterOffset)
                : 0f;

            Vector2 position = successZone.anchoredPosition;
            position.x = center;
            successZone.anchoredPosition = position;
        }

        private void ResolveAttempt()
        {
            bool succeeded = marker != null
                && successZone != null
                && Mathf.Abs(marker.anchoredPosition.x - successZone.anchoredPosition.x)
                    <= successZone.rect.width * 0.5f;

            Action callback = succeeded ? successCallback : failureCallback;
            ResetState(true);
            callback?.Invoke();
        }

        private bool IsTargetValid()
        {
            return targetSlot != null
                && !targetSlot.IsInstalled
                && targetCar != null
                && targetCar.IsActiveCar
                && !targetCar.HasBeenEvaluated;
        }

        private void ResetState(bool unlockPlayer)
        {
            IsActive = false;
            SetPanelVisible(false);

            if (unlockPlayer)
            {
                playerController?.SetInputLocked(false);
            }

            targetSlot = null;
            targetCar = null;
            successCallback = null;
            failureCallback = null;
            cancelCallback = null;
        }

        private void SetPanelVisible(bool isVisible)
        {
            if (qtePanel != null)
            {
                qtePanel.SetActive(isVisible);
            }
        }

        private void OnValidate()
        {
            markerSpeed = Mathf.Max(0.01f, markerSpeed);
            successZoneSize = Mathf.Clamp(successZoneSize, 0.05f, 1f);
            markerRange = Mathf.Max(1f, markerRange);
        }
    }
}
