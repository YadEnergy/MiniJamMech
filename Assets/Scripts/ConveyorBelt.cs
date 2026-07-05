using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ConveyorBelt : MonoBehaviour
    {
        [SerializeField]
        private Vector2 direction = Vector2.right;

        [Header("Speed")]
        [FormerlySerializedAs("speed")]
        [SerializeField, Min(0f)]
        private float startSpeed = 2f;

        [Header("Acceleration")]
        [SerializeField]
        private bool acceleratesOverTime;

        [SerializeField, Min(0f)]
        private float accelerationPerSecond = 0.02f;

        [SerializeField, Min(0f)]
        private float maxSpeed = 3f;

        private readonly HashSet<PlayerController> playerRiders = new HashSet<PlayerController>();
        private readonly HashSet<CarPart> partRiders = new HashSet<CarPart>();
        private readonly HashSet<CarController> carRiders = new HashSet<CarController>();
        private bool movementEnabled = true;
        private float currentSpeed;

        public Vector2 Velocity => movementEnabled && direction.sqrMagnitude > 0f
            ? direction.normalized * currentSpeed
            : Vector2.zero;

        public float CurrentSpeed => movementEnabled ? currentSpeed : 0f;

        private void Awake()
        {
            currentSpeed = startSpeed;
        }

        private void Update()
        {
            if (!movementEnabled || !acceleratesOverTime || currentSpeed >= maxSpeed)
            {
                return;
            }

            currentSpeed = Mathf.MoveTowards(
                currentSpeed,
                maxSpeed,
                accelerationPerSecond * Time.deltaTime);
        }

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
            startSpeed = Mathf.Max(0f, startSpeed);
            accelerationPerSecond = Mathf.Max(0f, accelerationPerSecond);
            maxSpeed = Mathf.Max(startSpeed, maxSpeed);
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
