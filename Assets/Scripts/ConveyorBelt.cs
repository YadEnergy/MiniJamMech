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

        [Header("Part Lane End")]
        [SerializeField]
        private bool parksPartsAtEnd;

        [SerializeField]
        private Transform partWaitPoint;

        [SerializeField]
        private float partEndOffset;

        private readonly HashSet<PlayerController> playerRiders = new HashSet<PlayerController>();
        private readonly HashSet<CarPart> partRiders = new HashSet<CarPart>();
        private CarPart waitingPart;
        private bool movementEnabled = true;
        private float currentSpeed;

        public Vector2 Velocity => movementEnabled && direction.sqrMagnitude > 0f
            ? direction.normalized * currentSpeed
            : Vector2.zero;

        public float CurrentSpeed => movementEnabled ? currentSpeed : 0f;
        public CarPart WaitingPart => waitingPart;

        private void Awake()
        {
            EnsureTriggerCollider();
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

        private void FixedUpdate()
        {
            if (!parksPartsAtEnd || partWaitPoint == null || partRiders.Count == 0)
            {
                return;
            }

            CarPart[] movingParts = new CarPart[partRiders.Count];
            partRiders.CopyTo(movingParts);

            foreach (CarPart part in movingParts)
            {
                TryParkPartAtEnd(part);
            }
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
            EnsureTriggerCollider();
            startSpeed = Mathf.Max(0f, startSpeed);
            accelerationPerSecond = Mathf.Max(0f, accelerationPerSecond);
            maxSpeed = Mathf.Max(startSpeed, maxSpeed);
        }

        private void EnsureTriggerCollider()
        {
            BoxCollider2D conveyorCollider = GetComponent<BoxCollider2D>();
            if (conveyorCollider != null)
            {
                conveyorCollider.isTrigger = true;
            }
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

            if (attachedBody.TryGetComponent(out CarPart part))
            {
                if (TryParkPartAtEnd(part))
                {
                    return;
                }

                if (partRiders.Remove(part))
                {
                    part.UnregisterConveyor(this);
                }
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

            playerRiders.Clear();
            partRiders.Clear();
        }

        public void ReleasePart(CarPart part)
        {
            if (part != null)
            {
                partRiders.Remove(part);
            }
        }

        public void ReleaseWaitingPart(CarPart part)
        {
            if (waitingPart == part)
            {
                waitingPart = null;
            }
        }

        private bool TryParkPartAtEnd(CarPart arrivingPart)
        {
            if (!parksPartsAtEnd
                || partWaitPoint == null
                || arrivingPart == null
                || arrivingPart.IsCarried
                || arrivingPart.IsParkedAtConveyorEnd
                || arrivingPart.transform.position.x < partWaitPoint.position.x + partEndOffset)
            {
                return false;
            }

            if (waitingPart != null)
            {
                CarPart previousWaitingPart = waitingPart;
                waitingPart = null;

                if (previousWaitingPart.IsWaitingAtConveyorEnd(this))
                {
                    Destroy(previousWaitingPart.gameObject);
                }
            }

            if (!arrivingPart.TryParkAtConveyorEnd(this, partWaitPoint.position))
            {
                return false;
            }

            waitingPart = arrivingPart;
            return true;
        }
    }
}
