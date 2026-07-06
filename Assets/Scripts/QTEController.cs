using System;
using System.Text;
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
        Align,
        Sequence
    }

    [DisallowMultipleComponent]
    public sealed class QTEController : MonoBehaviour
    {
        private static readonly Key[] AllowedSequenceKeys =
        {
            Key.W,
            Key.A,
            Key.S,
            Key.D
        };

        [Header("QTE UI")]
        [SerializeField]
        private GameObject qtePanel;

        [SerializeField]
        private GameObject wheelPumpGaugePopup;

        [SerializeField]
        private GameObject doorAlignPopup;

        [SerializeField]
        private GameObject trunkSequencePopup;

        [SerializeField]
        private GameObject hoodTimingBarPopup;

        [SerializeField]
        private GameObject timingBarRoot;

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
        private float alignZoneMoveSpeedMin = 0.25f;

        [SerializeField, Min(0f)]
        private float alignZoneMoveSpeedMax = 0.55f;

        [SerializeField, Min(0.01f)]
        private float alignZoneDirectionChangeMinTime = 0.25f;

        [SerializeField, Min(0.01f)]
        private float alignZoneDirectionChangeMaxTime = 0.9f;

        [SerializeField, Range(0.01f, 0.49f)]
        private float alignZoneHalfWidth = 0.15f;

        [SerializeField, Min(0f)]
        private float alignPlayerMarkerSpeed = 0.75f;

        [SerializeField, Min(0.01f)]
        private float doorAlignSoundCooldown = 0.12f;

        [SerializeField, Range(-1f, 1f)]
        private float alignPlayerMarkerStartPosition;

        [SerializeField, Min(0.1f)]
        private float alignRequiredTotalHoldTime = 4f;

        [SerializeField, Min(1f)]
        private float alignMarkerRange = 560f;

        [Header("Sequence UI")]
        [SerializeField]
        private GameObject sequenceRoot;

        [SerializeField]
        private TMP_Text sequenceStepsText;

        [SerializeField]
        private TMP_Text sequenceProgressText;

        [Header("Sequence")]
        [SerializeField, Min(1)]
        private int sequenceLength = 5;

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
        private float alignZonePosition;
        private float alignZoneDirection;
        private float alignZoneSpeed;
        private float alignNextZoneDirectionChangeTime;
        private float nextDoorAlignSoundTime;
        private float alignHoldTime;
        private readonly StringBuilder sequenceBuilder = new StringBuilder(96);
        private Key[] sequenceKeys;
        private int sequenceIndex;
        private QTEType activeQTEType;

        public bool IsActive { get; private set; }
        public CarController TargetCar => targetCar;

        private void Awake()
        {
            HideAllPopups();
            SetPanelVisible(false);
        }

        private void Update()
        {
            if (!IsActive || PauseMenuController.IsPaused)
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

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.xKey.wasPressedThisFrame)
            {
                ResolveActiveQTE(false);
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

            if (activeQTEType == QTEType.Sequence)
            {
                UpdateSequence();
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
                case PartType.Trunk:
                    return QTEType.Sequence;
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
            bool useSequence = activeQTEType == QTEType.Sequence;
            bool useTimingBar = activeQTEType == QTEType.TimingBar;

            ShowOnlyPopup(activeQTEType);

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

            if (sequenceRoot != null)
            {
                sequenceRoot.SetActive(useSequence);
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

            if (useSequence)
            {
                GenerateNewSequence();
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
                GameAudioManager.Instance?.PlayHoodTimingPress();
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
                GameAudioManager.Instance?.PlayWheelPumpAction();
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
            alignMarkerPosition = Mathf.Clamp(alignPlayerMarkerStartPosition, -1f, 1f);
            alignZonePosition = UnityEngine.Random.Range(
                -1f + alignZoneHalfWidth,
                1f - alignZoneHalfWidth);
            alignZoneDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            alignZoneSpeed = UnityEngine.Random.Range(
                alignZoneMoveSpeedMin,
                alignZoneMoveSpeedMax);
            alignHoldTime = 0f;
            nextDoorAlignSoundTime = Time.time;
            ScheduleAlignZoneDirectionChange();

            if (alignSuccessZone != null)
            {
                Vector2 size = alignSuccessZone.sizeDelta;
                size.x = alignMarkerRange * alignZoneHalfWidth;
                alignSuccessZone.sizeDelta = size;
            }

            UpdateAlignVisuals();
        }

        private void UpdateAlign()
        {
            Keyboard keyboard = Keyboard.current;
            UpdateAlignZoneMotion();

            float playerDirection = 0f;
            if (keyboard != null)
            {
                playerDirection = (keyboard.dKey.isPressed ? 1f : 0f)
                    - (keyboard.aKey.isPressed ? 1f : 0f);
            }

            if (!Mathf.Approximately(playerDirection, 0f)
                && Time.time >= nextDoorAlignSoundTime)
            {
                GameAudioManager.Instance?.PlayDoorAlignAction();
                nextDoorAlignSoundTime = Time.time + doorAlignSoundCooldown;
            }

            alignMarkerPosition += playerDirection * alignPlayerMarkerSpeed * Time.deltaTime;
            alignMarkerPosition = Mathf.Clamp(alignMarkerPosition, -1f, 1f);

            if (Mathf.Abs(alignMarkerPosition - alignZonePosition) <= alignZoneHalfWidth)
            {
                alignHoldTime += Time.deltaTime;
            }

            UpdateAlignVisuals();

            if (alignHoldTime >= alignRequiredTotalHoldTime)
            {
                ResolveActiveQTE(true);
            }
        }

        private void UpdateAlignZoneMotion()
        {
            if (Time.time >= alignNextZoneDirectionChangeTime)
            {
                if (UnityEngine.Random.value < 0.75f)
                {
                    alignZoneDirection *= -1f;
                }

                alignZoneSpeed = UnityEngine.Random.Range(
                    alignZoneMoveSpeedMin,
                    alignZoneMoveSpeedMax);
                ScheduleAlignZoneDirectionChange();
            }

            alignZonePosition += alignZoneDirection * alignZoneSpeed * Time.deltaTime;

            float minimumZonePosition = -1f + alignZoneHalfWidth;
            float maximumZonePosition = 1f - alignZoneHalfWidth;

            if (alignZonePosition <= minimumZonePosition)
            {
                alignZonePosition = minimumZonePosition;
                alignZoneDirection = 1f;
            }
            else if (alignZonePosition >= maximumZonePosition)
            {
                alignZonePosition = maximumZonePosition;
                alignZoneDirection = -1f;
            }
        }

        private void ScheduleAlignZoneDirectionChange()
        {
            alignNextZoneDirectionChangeTime = Time.time + UnityEngine.Random.Range(
                alignZoneDirectionChangeMinTime,
                alignZoneDirectionChangeMaxTime);
        }

        private void UpdateAlignVisuals()
        {
            if (alignMarker != null)
            {
                Vector2 position = alignMarker.anchoredPosition;
                position.x = alignMarkerPosition * alignMarkerRange * 0.5f;
                alignMarker.anchoredPosition = position;
            }

            if (alignSuccessZone != null)
            {
                Vector2 position = alignSuccessZone.anchoredPosition;
                position.x = alignZonePosition * alignMarkerRange * 0.5f;
                alignSuccessZone.anchoredPosition = position;
            }

            if (alignProgressText != null)
            {
                float displayedHoldTime = Mathf.Min(
                    alignHoldTime,
                    alignRequiredTotalHoldTime);
                alignProgressText.text =
                    $"Hold total: {displayedHoldTime:0.0} / {alignRequiredTotalHoldTime:0.0}";
            }
        }

        private void GenerateNewSequence()
        {
            Key[] previousSequence = sequenceKeys;
            Key[] newSequence = new Key[sequenceLength];
            int generationAttempts = 0;

            do
            {
                for (int i = 0; i < newSequence.Length; i++)
                {
                    newSequence[i] = AllowedSequenceKeys[
                        UnityEngine.Random.Range(0, AllowedSequenceKeys.Length)];
                }

                generationAttempts++;
            }
            while (SequencesMatch(previousSequence, newSequence) && generationAttempts < 8);

            if (SequencesMatch(previousSequence, newSequence) && newSequence.Length > 0)
            {
                newSequence[0] = newSequence[0] == Key.W ? Key.A : Key.W;
            }

            sequenceKeys = newSequence;
            sequenceIndex = 0;

            UpdateSequenceVisuals();
        }

        private static bool SequencesMatch(Key[] first, Key[] second)
        {
            if (first == null || second == null || first.Length != second.Length)
            {
                return false;
            }

            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] != second[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateSequence()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !TryGetSequenceInput(keyboard, out Key pressedKey))
            {
                return;
            }

            if (sequenceKeys == null
                || sequenceKeys.Length == 0
                || sequenceIndex >= sequenceKeys.Length)
            {
                GenerateNewSequence();
                return;
            }

            if (pressedKey != sequenceKeys[sequenceIndex])
            {
                GameAudioManager.Instance?.PlayTrunkSequenceWrong();
                GenerateNewSequence();
                return;
            }

            GameAudioManager.Instance?.PlayTrunkSequenceCorrect();
            sequenceIndex++;
            UpdateSequenceVisuals();

            if (sequenceIndex >= sequenceKeys.Length)
            {
                ResolveActiveQTE(true);
            }
        }

        private static bool TryGetSequenceInput(Keyboard keyboard, out Key pressedKey)
        {
            if (keyboard.wKey.wasPressedThisFrame)
            {
                pressedKey = Key.W;
                return true;
            }

            if (keyboard.aKey.wasPressedThisFrame)
            {
                pressedKey = Key.A;
                return true;
            }

            if (keyboard.sKey.wasPressedThisFrame)
            {
                pressedKey = Key.S;
                return true;
            }

            if (keyboard.dKey.wasPressedThisFrame)
            {
                pressedKey = Key.D;
                return true;
            }

            pressedKey = Key.None;
            return false;
        }

        private void UpdateSequenceVisuals()
        {
            if (sequenceStepsText != null)
            {
                sequenceBuilder.Clear();

                if (sequenceKeys != null)
                {
                    for (int i = 0; i < sequenceKeys.Length; i++)
                    {
                        if (i > 0)
                        {
                            sequenceBuilder.Append("   ");
                        }

                        string color = i < sequenceIndex
                            ? "#33E64C"
                            : i == sequenceIndex
                                ? "#FFCC33"
                                : "#FFFFFF";

                        sequenceBuilder
                            .Append("<color=")
                            .Append(color)
                            .Append(">[ ")
                            .Append(sequenceKeys[i])
                            .Append(" ]</color>");
                    }
                }

                sequenceStepsText.text = sequenceBuilder.ToString();
            }

            if (sequenceProgressText != null)
            {
                int totalSteps = sequenceKeys != null ? sequenceKeys.Length : sequenceLength;
                sequenceProgressText.text = $"Progress: {sequenceIndex} / {totalSteps}";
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

            if (!isVisible)
            {
                HideAllPopups();
            }
        }

        private void ShowOnlyPopup(QTEType qteType)
        {
            SetPopupVisible(wheelPumpGaugePopup, qteType == QTEType.PumpGauge);
            SetPopupVisible(doorAlignPopup, qteType == QTEType.Align);
            SetPopupVisible(trunkSequencePopup, qteType == QTEType.Sequence);
            SetPopupVisible(hoodTimingBarPopup, qteType == QTEType.TimingBar);
        }

        private void HideAllPopups()
        {
            SetPopupVisible(wheelPumpGaugePopup, false);
            SetPopupVisible(doorAlignPopup, false);
            SetPopupVisible(trunkSequencePopup, false);
            SetPopupVisible(hoodTimingBarPopup, false);
        }

        private static void SetPopupVisible(GameObject popup, bool isVisible)
        {
            if (popup != null)
            {
                popup.SetActive(isVisible);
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
            alignZoneMoveSpeedMin = Mathf.Max(0f, alignZoneMoveSpeedMin);
            alignZoneMoveSpeedMax = Mathf.Max(
                alignZoneMoveSpeedMin,
                alignZoneMoveSpeedMax);
            alignZoneDirectionChangeMinTime = Mathf.Max(
                0.01f,
                alignZoneDirectionChangeMinTime);
            alignZoneDirectionChangeMaxTime = Mathf.Max(
                alignZoneDirectionChangeMinTime,
                alignZoneDirectionChangeMaxTime);
            alignZoneHalfWidth = Mathf.Clamp(alignZoneHalfWidth, 0.01f, 0.49f);
            alignPlayerMarkerSpeed = Mathf.Max(0f, alignPlayerMarkerSpeed);
            doorAlignSoundCooldown = Mathf.Max(0.01f, doorAlignSoundCooldown);
            alignPlayerMarkerStartPosition = Mathf.Clamp(
                alignPlayerMarkerStartPosition,
                -1f,
                1f);
            alignRequiredTotalHoldTime = Mathf.Max(0.1f, alignRequiredTotalHoldTime);
            alignMarkerRange = Mathf.Max(1f, alignMarkerRange);
            sequenceLength = Mathf.Max(1, sequenceLength);
        }
    }
}
