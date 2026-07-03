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

        [SerializeField]
        private Transform carryPoint;

        [SerializeField]
        private TMP_Text carriedPartText;

        private readonly List<Collider2D> nearbyColliders = new List<Collider2D>(16);
        private ContactFilter2D pickupFilter;
        private CarPart carriedPart;

        private void Awake()
        {
            pickupFilter = new ContactFilter2D
            {
                useTriggers = true,
                useLayerMask = false
            };

            UpdateCarriedPartText();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.eKey.wasPressedThisFrame)
            {
                TryPickUpNearestPart();
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                DestroyCarriedPart();
            }
        }

        private void TryPickUpNearestPart()
        {
            if (carriedPart != null || carryPoint == null)
            {
                return;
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

            if (nearestPart != null && nearestPart.PickUp(carryPoint))
            {
                carriedPart = nearestPart;
                UpdateCarriedPartText();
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
            UpdateCarriedPartText();
        }

        private void UpdateCarriedPartText()
        {
            if (carriedPartText != null)
            {
                carriedPartText.text = carriedPart == null
                    ? "Carrying: None"
                    : $"Carrying: {carriedPart.PartType}";
            }
        }
    }
}
