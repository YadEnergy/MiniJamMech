using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MySummerFactory
{
    public enum QTEType
    {
        TimingBar,
        PumpGauge,
        Align
    }

    [DisallowMultipleComponent]
    public sealed class QTEController : MonoBehaviour
    {
        [Header("QTE UI")]
        [SerializeField]
        private GameObject qtePanel;

        [SerializeField]
        private GameObject timingBarRoot;

        [SerializeField]
        private TMP_Text instructionText;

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

        [Header("Pump Gauge UI")]
        [SerializeField]
        private GameObject pumpGaugeRoot;

        [SerializeField]
        private Image pumpGaugeFill;

        [Header("Pump Gauge")]
        [SerializeField, Range(0f, 1f)]
        private float pumpStartValue = 0.5f;

        [SerializeField, Range(0f, 1f)]
        private float pumpPressGain = 0.06f;

        [SerializeField, Min(0f)]
        private float pumpDrainPerSecond = 0.2f;

        [SerializeField, Range(0f, 1f)]
        private float pumpSuccessValue = 1f;

        [SerializeField, Range(0f, 1f)]
        private float pumpFailValue;

        [Header("Align UI")]
        [SerializeField]
        private GameObject alignRoot;

        [SerializeField]
        private RectTransform alignMarker;

        [SerializeField]
        private RectTransform alignSuccessZone;

        [SerializeField]
        private TMP_Text alignProgressText;

        [Header("Align")]
        [SerializeField, Min(0f)]
        private float alignDriftSpeed = 0.35f;

        [SerializeField, Min(0f)]
        private float alignPlayerControlSpeed = 0.65f;

        [SerializeField, Min(0.01f)]
        private float alignDirectionChangeMinTime = 0.25f;

        [SerializeField, Min(0.01f)]
        private float alignDirectionChangeMaxTime = 0.8f;

        [SerializeField, Min(0.1f)]
        private float alignRequiredHoldTime = 4f;

        [SerializeField, Range(0.01f, 0.49f)]
        private float alignSuccessZoneHalfWidth = 0.15f;

        [SerializeField, Min(1f)]
        private float alignMarkerRange = 560f;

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
        private float pumpValue;
        private float alignMarkerPosition;
        private float alignDriftDirection;
        private float alignNextDirectionChangeTime;
        private float alignHoldTime;
        private QTEType activeQTEType;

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

            if (activeQTEType == QTEType.PumpGauge)
            {
                UpdatePumpGauge();
                return;
            }

            if (activeQTEType == QTEType.Align)
            {
                UpdateAlign();
                return;
            }

            UpdateTimingBar();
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
            activeQTEType = GetQTETypeForPart(slot.RequiredPartType);
            IsActive = true;

            ConfigureActiveQTE();
            SetPanelVisible(true);
            playerController?.SetInputLocked(true);
            return true;
        }

        public QTEType GetQTETypeForPart(PartType partType)
        {
            switch (partType)
            {
                case PartType.Wheel:
                    return QTEType.PumpGauge;
                case PartType.Door:
                    return QTEType.Align;
                default:
                    return QTEType.TimingBar;
            }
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

        private void ConfigureActiveQTE()
        {
            bool usePumpGauge = activeQTEType == QTEType.PumpGauge;
            bool useAlign = activeQTEType == QTEType.Align;
            bool useTimingBar = activeQTEType == QTEType.TimingBar;

            if (timingBarRoot != null)
            {
                timingBarRoot.SetActive(useTimingBar);
            }

            if (pumpGaugeRoot != null)
            {
                pumpGaugeRoot.SetActive(usePumpGauge);
            }

            if (alignRoot != null)
            {
                alignRoot.SetActive(useAlign);
            }

            if (instructionText != null)
            {
                if (usePumpGauge)
                {
                    instructionText.text = "Mash SPACE to tighten the wheel";
                }
                else if (useAlign)
                {
                    instructionText.text = "Use A / D to keep the marker in the zone";
                }
                else
                {
                    instructionText.text = "Press SPACE in the zone";
                }
            }

            if (usePumpGauge)
            {
                pumpValue = Mathf.Clamp(pumpStartValue, pumpFailValue, pumpSuccessValue);
                UpdatePumpGaugeVisual();
                return;
            }

            if (useAlign)
            {
                ConfigureAlign();
                return;
            }

            PositionSuccessZone();
            UpdateMarkerVisual();
        }

        private void UpdateTimingBar()
        {
            MoveMarker();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                ResolveTimingBarAttempt();
            }
        }

        private void UpdatePumpGauge()
        {
            pumpValue -= pumpDrainPerSecond * Time.deltaTime;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                pumpValue += pumpPressGain;
            }

            pumpValue = Mathf.Clamp01(pumpValue);
            UpdatePumpGaugeVisual();

            if (pumpValue >= pumpSuccessValue)
            {
                ResolveActiveQTE(true);
            }
            else if (pumpValue <= pumpFailValue)
            {
                ResolveActiveQTE(false);
            }
        }

        private void UpdatePumpGaugeVisual()
        {
            if (pumpGaugeFill != null)
            {
                pumpGaugeFill.fillAmount = pumpValue;
            }
        }

        private void ConfigureAlign()
        {
            alignMarkerPosition = 0f;
            alignDriftDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            alignHoldTime = 0f;
            ScheduleAlignDirectionChange();

            if (alignSuccessZone != null)
            {
                Vector2 size = alignSuccessZone.sizeDelta;
                size.x = alignMarkerRange * alignSuccessZoneHalfWidth * 2f;
                alignSuccessZone.sizeDelta = size;

                Vector2 position = alignSuccessZone.anchoredPosition;
                position.x = 0f;
                alignSuccessZone.anchoredPosition = position;
            }

            UpdateAlignVisuals();
        }

        private void UpdateAlign()
        {
            if (Time.time >= alignNextDirectionChangeTime)
            {
                alignDriftDirection *= -1f;
                ScheduleAlignDirectionChange();
            }

            Keyboard keyboard = Keyboard.current;
            float playerDirection = 0f;

            if (keyboard != null)
            {
                playerDirection = (keyboard.dKey.isPressed ? 1f : 0f)
                    - (keyboard.aKey.isPressed ? 1f : 0f);
            }

            float velocity = (alignDriftDirection * alignDriftSpeed)
                + (playerDirection * alignPlayerControlSpeed);
            alignMarkerPosition += velocity * Time.deltaTime;

            if (alignMarkerPosition < -1f || alignMarkerPosition > 1f)
            {
                ResolveActiveQTE(false);
                return;
            }

            if (Mathf.Abs(alignMarkerPosition) <= alignSuccessZoneHalfWidth)
            {
                alignHoldTime += Time.deltaTime;
            }
            else
            {
                alignHoldTime = 0f;
            }

            UpdateAlignVisuals();

            if (alignHoldTime >= alignRequiredHoldTime)
            {
                ResolveActiveQTE(true);
            }
        }

        private void ScheduleAlignDirectionChange()
        {
            alignNextDirectionChangeTime = Time.time + UnityEngine.Random.Range(
                alignDirectionChangeMinTime,
                alignDirectionChangeMaxTime);
        }

        private void UpdateAlignVisuals()
        {
            if (alignMarker != null)
            {
                Vector2 position = alignMarker.anchoredPosition;
                position.x = alignMarkerPosition * alignMarkerRange * 0.5f;
                alignMarker.anchoredPosition = position;
            }

            if (alignProgressText != null)
            {
                float displayedHoldTime = Mathf.Min(alignHoldTime, alignRequiredHoldTime);
                alignProgressText.text =
                    $"Hold: {displayedHoldTime:0.0} / {alignRequiredHoldTime:0.0}";
            }
        }

        private void ResolveActiveQTE(bool succeeded)
        {
            Action callback = succeeded ? successCallback : failureCallback;
            ResetState(true);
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

        private void ResolveTimingBarAttempt()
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
            pumpFailValue = Mathf.Clamp(pumpFailValue, 0f, 0.99f);
            pumpSuccessValue = Mathf.Clamp(pumpSuccessValue, pumpFailValue + 0.01f, 1f);
            pumpStartValue = Mathf.Clamp(pumpStartValue, pumpFailValue, pumpSuccessValue);
            pumpPressGain = Mathf.Clamp01(pumpPressGain);
            pumpDrainPerSecond = Mathf.Max(0f, pumpDrainPerSecond);
            alignDriftSpeed = Mathf.Max(0f, alignDriftSpeed);
            alignPlayerControlSpeed = Mathf.Max(0f, alignPlayerControlSpeed);
            alignDirectionChangeMinTime = Mathf.Max(0.01f, alignDirectionChangeMinTime);
            alignDirectionChangeMaxTime = Mathf.Max(
                alignDirectionChangeMinTime,
                alignDirectionChangeMaxTime);
            alignRequiredHoldTime = Mathf.Max(0.1f, alignRequiredHoldTime);
            alignSuccessZoneHalfWidth = Mathf.Clamp(
                alignSuccessZoneHalfWidth,
                0.01f,
                0.49f);
            alignMarkerRange = Mathf.Max(1f, alignMarkerRange);
        }
    }
}
