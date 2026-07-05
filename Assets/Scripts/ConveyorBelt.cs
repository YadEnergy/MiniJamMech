using System.Collections.Generic;
using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ConveyorBelt : MonoBehaviour
    {
        [SerializeField]
        private Vector2 direction = Vector2.right;

        [SerializeField, Min(0f)]
        private float speed = 2f;

        private readonly HashSet<PlayerController> playerRiders = new HashSet<PlayerController>();
        private readonly HashSet<CarPart> partRiders = new HashSet<CarPart>();
        private readonly HashSet<CarController> carRiders = new HashSet<CarController>();
        private bool movementEnabled = true;

        public Vector2 Velocity => movementEnabled && direction.sqrMagnitude > 0f
            ? direction.normalized * speed
            : Vector2.zero;

        public void SetMovementEnabled(bool isEnabled)
        {
            movementEnabled = isEnabled;
        }

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnValidate()
        {
            speed = Mathf.Max(0f, speed);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D attachedBody = other.attachedRigidbody;
            if (attachedBody == null)
            {
                return;
            }

            if (attachedBody.TryGetComponent(out PlayerController player) && playerRiders.Add(player))
            {
                player.RegisterConveyor(this);
            }

            if (attachedBody.TryGetComponent(out CarPart part)
                && !part.IsCarried
                && !part.IsParkedAtConveyorEnd
                && partRiders.Add(part))
            {
                part.RegisterConveyor(this);
            }

            if (attachedBody.TryGetComponent(out CarController car) && carRiders.Add(car))
            {
                car.RegisterConveyor(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            Rigidbody2D attachedBody = other.attachedRigidbody;
            if (attachedBody == null)
            {
                return;
            }

            if (attachedBody.TryGetComponent(out PlayerController player) && playerRiders.Remove(player))
            {
                player.UnregisterConveyor(this);
            }

            if (attachedBody.TryGetComponent(out CarPart part) && partRiders.Remove(part))
            {
                part.UnregisterConveyor(this);
            }

            if (attachedBody.TryGetComponent(out CarController car) && carRiders.Remove(car))
            {
                car.UnregisterConveyor(this);
            }
        }

        private void OnDisable()
        {
            foreach (PlayerController player in playerRiders)
            {
                if (player != null)
                {
                    player.UnregisterConveyor(this);
                }
            }

            foreach (CarPart part in partRiders)
            {
                if (part != null)
                {
                    part.UnregisterConveyor(this);
                }
            }

            foreach (CarController car in carRiders)
            {
                if (car != null)
                {
                    car.UnregisterConveyor(this);
                }
            }

            playerRiders.Clear();
            partRiders.Clear();
            carRiders.Clear();
        }

        public void ReleasePart(CarPart part)
        {
            if (part != null)
            {
                partRiders.Remove(part);
            }
        }

        public void ReleaseCar(CarController car)
        {
            if (car != null)
            {
                carRiders.Remove(car);
            }
        }
    }
}
