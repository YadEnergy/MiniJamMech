using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    public sealed class PlayerCarryController : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        private float pickupRadius = 1.4f;

        [SerializeField, Min(0f)]
        private float installRadius = 1.6f;

        [SerializeField]
        private Transform carryPoint;

        [SerializeField, Min(0f)]
        private float carriedPartScaleMultiplier = 0.5f;

        [SerializeField]
        private TMP_Text carriedPartText;

        [SerializeField]
        private TMP_Text interactionPromptText;

        [SerializeField]
        private TMP_Text warningMessageText;

        [SerializeField]
        private GameUI gameUI;

        [SerializeField]
        private QTEController qteController;

        [SerializeField, Min(0f)]
        private float warningDuration = 2f;

        private readonly List<Collider2D> nearbyColliders = new List<Collider2D>(16);
        private ContactFilter2D pickupFilter;
        private CarPart carriedPart;
        private float clearWarningTime;
        private bool inputEnabled = true;
        private bool qteInProgress;
        private CarSlot qteTargetSlot;

        public bool IsCarrying => carriedPart != null;
        public CarPart CarriedPart => carriedPart;
        public PartType? CarriedPartType => carriedPart != null ? carriedPart.PartType : null;

        private void Awake()
        {
            pickupFilter = new ContactFilter2D
            {
                useTriggers = true,
                useLayerMask = false
            };

            UpdateCarriedPartText();
            SetInteractionPrompt(string.Empty);
            SetWarningMessage(string.Empty);
        }

        private void Update()
        {
            if (!inputEnabled || qteInProgress || PauseMenuController.IsPaused)
            {
                return;
            }

            UpdateInteractionPrompt();

            if (warningMessageText != null
                && warningMessageText.text.Length > 0
                && Time.time >= clearWarningTime)
            {
                SetWarningMessage(string.Empty);
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame)
            {
                HandleInteractPressed();
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                DestroyCarriedPart();
            }
        }

        private void HandleInteractPressed()
        {
            if (carriedPart != null)
            {
                TryStartInstallationQTE();
                return;
            }

            if (!TryPickUpNearestPart())
            {
                FindNearbySlots(null, out _, out CarSlot missingSlot, out CarSlot installedSlot);
                if (missingSlot != null || installedSlot != null)
                {
                    ShowWarning("No part carried");
                }
            }
        }

        private bool TryPickUpNearestPart()
        {
            if (carriedPart != null || carryPoint == null)
            {
                return false;
            }

            nearbyColliders.Clear();
            Physics2D.OverlapCircle(transform.position, pickupRadius, pickupFilter, nearbyColliders);

            CarPart nearestPart = null;
            float nearestDistanceSquared = float.PositiveInfinity;

            foreach (Collider2D nearbyCollider in nearbyColliders)
            {
                Rigidbody2D attachedBody = nearbyCollider.attachedRigidbody;
                if (attachedBody == null
                    || !attachedBody.TryGetComponent(out CarPart candidate)
                    || candidate.IsCarried)
                {
                    continue;
                }

                float distanceSquared = (candidate.transform.position - transform.position).sqrMagnitude;
                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestPart = candidate;
                }
            }

            if (nearestPart != null
                && nearestPart.PickUp(carryPoint, carriedPartScaleMultiplier))
            {
                carriedPart = nearestPart;
                UpdateCarriedPartText();
                SetWarningMessage(string.Empty);
                GameAudioManager.Instance?.PlayPickupPart();
                return true;
            }

            return false;
        }

        private void TryStartInstallationQTE()
        {
            FindNearbySlots(
                carriedPart.PartType,
                out CarSlot validSlot,
                out CarSlot missingSlot,
                out CarSlot installedSlot);

            if (validSlot != null)
            {
                if (qteController == null)
                {
                    ShowWarning("QTE unavailable");
                    return;
                }

                qteInProgress = true;
                qteTargetSlot = validSlot;

                if (!qteController.StartQTE(
                        validSlot,
                        HandleQTESuccess,
                        HandleQTEFailure,
                        HandleQTECancelled))
                {
                    qteInProgress = false;
                    qteTargetSlot = null;
                    return;
                }

                SetInteractionPrompt(string.Empty);
                SetWarningMessage(string.Empty);
                return;
            }

            if (installedSlot != null)
            {
                ShowWarning("Slot already installed");
            }
            else if (missingSlot != null)
            {
                ShowWarning("Wrong part");
            }
        }

        private void HandleQTESuccess()
        {
            CarSlot slot = qteTargetSlot;
            qteInProgress = false;
            qteTargetSlot = null;

            if (slot == null
                || carriedPart == null
                || !slot.CanInstall(carriedPart.PartType)
                || !slot.Install())
            {
                ShowWarning("Try again");
                return;
            }

            if (RemoveCarriedPartAfterInstallation())
            {
                GameAudioManager.Instance?.PlayInstallPart();
            }

            SetWarningMessage(string.Empty);
        }

        private void HandleQTEFailure()
        {
            qteInProgress = false;
            qteTargetSlot = null;
            ShowWarning("Try again");
        }

        private void HandleQTECancelled()
        {
            qteInProgress = false;
            qteTargetSlot = null;
            SetInteractionPrompt(string.Empty);
        }

        public bool RemoveCarriedPartAfterInstallation()
        {
            if (carriedPart == null)
            {
                return false;
            }

            CarPart installedPart = carriedPart;
            carriedPart = null;
            installedPart.DropOrDestroy();
            UpdateCarriedPartText();
            SetInteractionPrompt(string.Empty);
            return true;
        }

        public void SetInputEnabled(bool isEnabled)
        {
            inputEnabled = isEnabled;

            if (!inputEnabled)
            {
                SetInteractionPrompt(string.Empty);
                SetWarningMessage(string.Empty);
            }
        }

        private void DestroyCarriedPart()
        {
            if (carriedPart == null)
            {
                return;
            }

            CarPart partToDestroy = carriedPart;
            carriedPart = null;
            partToDestroy.DropOrDestroy();
            GameAudioManager.Instance?.PlayThrowPart();
            UpdateCarriedPartText();
            SetInteractionPrompt(string.Empty);
        }

        private void UpdateInteractionPrompt()
        {
            if (carriedPart == null)
            {
                SetInteractionPrompt(string.Empty);
                return;
            }

            FindNearbySlots(carriedPart.PartType, out CarSlot validSlot, out _, out _);
            SetInteractionPrompt(validSlot == null
                ? string.Empty
                : $"Press E to install {validSlot.RequiredPartType}");
        }

        private void FindNearbySlots(
            PartType? carriedType,
            out CarSlot validSlot,
            out CarSlot nearestMissingSlot,
            out CarSlot nearestInstalledSlot)
        {
            validSlot = null;
            nearestMissingSlot = null;
            nearestInstalledSlot = null;

            float validDistanceSquared = float.PositiveInfinity;
            float missingDistanceSquared = float.PositiveInfinity;
            float installedDistanceSquared = float.PositiveInfinity;

            nearbyColliders.Clear();
            Physics2D.OverlapCircle(transform.position, installRadius, pickupFilter, nearbyColliders);

            foreach (Collider2D nearbyCollider in nearbyColliders)
            {
                if (!nearbyCollider.TryGetComponent(out CarSlot slot))
                {
                    continue;
                }

                float distanceSquared = (slot.transform.position - transform.position).sqrMagnitude;

                if (slot.IsInstalled)
                {
                    bool isRelevantInstalledSlot = !carriedType.HasValue
                        || slot.RequiredPartType == carriedType.Value;

                    if (isRelevantInstalledSlot && distanceSquared < installedDistanceSquared)
                    {
                        installedDistanceSquared = distanceSquared;
                        nearestInstalledSlot = slot;
                    }

                    continue;
                }

                if (distanceSquared < missingDistanceSquared)
                {
                    missingDistanceSquared = distanceSquared;
                    nearestMissingSlot = slot;
                }

                if (carriedType.HasValue
                    && slot.CanInstall(carriedType.Value)
                    && distanceSquared < validDistanceSquared)
                {
                    validDistanceSquared = distanceSquared;
                    validSlot = slot;
                }
            }
        }

        private void ShowWarning(string message)
        {
            SetWarningMessage(message);
            clearWarningTime = Time.time + warningDuration;
        }

        private void SetInteractionPrompt(string message)
        {
            if (gameUI != null)
            {
                gameUI.SetInteractionPrompt(message);
                return;
            }

            if (interactionPromptText != null && interactionPromptText.text != message)
            {
                interactionPromptText.text = message;
            }
        }

        private void SetWarningMessage(string message)
        {
            if (gameUI != null)
            {
                gameUI.SetWarningMessage(message);
                return;
            }

            if (warningMessageText != null && warningMessageText.text != message)
            {
                warningMessageText.text = message;
            }
        }

        private void UpdateCarriedPartText()
        {
            if (gameUI != null)
            {
                gameUI.SetCarriedPart(carriedPart != null ? carriedPart.PartType : null);
                return;
            }

            if (carriedPartText != null)
            {
                carriedPartText.text = carriedPart == null
                    ? "Carrying: None"
                    : $"Carrying: {carriedPart.PartType}";
            }
        }

        private void OnValidate()
        {
            pickupRadius = Mathf.Max(0f, pickupRadius);
            installRadius = Mathf.Max(0f, installRadius);
            carriedPartScaleMultiplier = Mathf.Max(0f, carriedPartScaleMultiplier);
            warningDuration = Mathf.Max(0f, warningDuration);
        }
    }
}
