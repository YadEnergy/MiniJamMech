using System.Collections.Generic;
using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class CarController : MonoBehaviour
    {
        [SerializeField]
        private CarSlot[] slots;

        private readonly HashSet<ConveyorBelt> activeConveyors = new HashSet<ConveyorBelt>();
        private Rigidbody2D body;

        public bool IsActiveCar { get; private set; }
        public bool HasBeenEvaluated { get; private set; }
        public IReadOnlyList<CarSlot> Slots => slots;

        public int InitialMissingPartsCount
        {
            get
            {
                int missingCount = 0;

                if (slots == null)
                {
                    return missingCount;
                }

                foreach (CarSlot slot in slots)
                {
                    if (slot != null && slot.StartsMissing)
                    {
                        missingCount++;
                    }
                }

                return missingCount;
            }
        }

        public bool IsComplete
        {
            get
            {
                if (slots == null || slots.Length == 0)
                {
                    return false;
                }

                foreach (CarSlot slot in slots)
                {
                    if (slot == null || !slot.IsInstalled)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public int MissingPartsInstalledCount
        {
            get
            {
                int installedCount = 0;

                if (slots == null)
                {
                    return installedCount;
                }

                foreach (CarSlot slot in slots)
                {
                    if (slot != null && slot.StartsMissing && slot.IsInstalled)
                    {
                        installedCount++;
                    }
                }

                return installedCount;
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.constraints |= RigidbodyConstraints2D.FreezeRotation;
            InitializeSlots();
        }

        private void FixedUpdate()
        {
            if (!IsActiveCar)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 conveyorVelocity = Vector2.zero;

            foreach (ConveyorBelt conveyor in activeConveyors)
            {
                if (conveyor != null && conveyor.isActiveAndEnabled)
                {
                    conveyorVelocity += conveyor.Velocity;
                }
            }

            body.linearVelocity = conveyorVelocity;
        }

        public void SetAsActiveCar()
        {
            IsActiveCar = true;
        }

        public bool TryMarkEvaluated()
        {
            if (HasBeenEvaluated)
            {
                return false;
            }

            HasBeenEvaluated = true;
            return true;
        }

        public CarSlot FindNearestInteractableSlot(
            Vector2 worldPosition,
            float maxDistance,
            PartType partType)
        {
            CarSlot nearestSlot = null;
            float nearestDistanceSquared = maxDistance * maxDistance;

            if (slots == null)
            {
                return nearestSlot;
            }

            foreach (CarSlot slot in slots)
            {
                if (slot == null || !slot.CanInstall(partType))
                {
                    continue;
                }

                float distanceSquared = ((Vector2)slot.transform.position - worldPosition).sqrMagnitude;
                if (distanceSquared <= nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestSlot = slot;
                }
            }

            return nearestSlot;
        }

        public void RegisterConveyor(ConveyorBelt conveyor)
        {
            if (conveyor != null)
            {
                activeConveyors.Add(conveyor);
            }
        }

        public void UnregisterConveyor(ConveyorBelt conveyor)
        {
            if (conveyor != null)
            {
                activeConveyors.Remove(conveyor);
            }
        }

        public void PrepareForExit()
        {
            IsActiveCar = false;
            body.linearVelocity = Vector2.zero;

            ConveyorBelt[] conveyors = new ConveyorBelt[activeConveyors.Count];
            activeConveyors.CopyTo(conveyors);

            foreach (ConveyorBelt conveyor in conveyors)
            {
                if (conveyor != null)
                {
                    conveyor.ReleaseCar(this);
                }
            }

            activeConveyors.Clear();
        }

        private void InitializeSlots()
        {
            if (slots == null)
            {
                return;
            }

            foreach (CarSlot slot in slots)
            {
                if (slot != null)
                {
                    slot.Initialize();
                }
            }
        }

        private void OnDisable()
        {
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }

            activeConveyors.Clear();
        }
    }
}
