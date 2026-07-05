using System.Collections.Generic;
using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CarPart : MonoBehaviour
    {
        [SerializeField]
        private PartType partType;

        private readonly HashSet<ConveyorBelt> activeConveyors = new HashSet<ConveyorBelt>();
        private Rigidbody2D body;
        private Collider2D partCollider;
        private SpriteRenderer partRenderer;
        private int looseSortingOrder;
        private PartEndBuffer currentEndBuffer;

        public PartType PartType => partType;
        public bool IsCarried { get; private set; }
        public bool IsParkedAtConveyorEnd { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            partCollider = GetComponent<Collider2D>();
            partRenderer = GetComponent<SpriteRenderer>();
            body.gravityScale = 0f;
            body.constraints |= RigidbodyConstraints2D.FreezeRotation;

            if (partRenderer != null)
            {
                looseSortingOrder = partRenderer.sortingOrder;
            }
        }

        private void FixedUpdate()
        {
            if (IsCarried || IsParkedAtConveyorEnd)
            {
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

        public bool PickUp(Transform carryPoint)
        {
            if (IsCarried || carryPoint == null)
            {
                return false;
            }

            ReleaseEndBuffer();
            ReleaseAllConveyors();
            IsCarried = true;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;

            if (partCollider != null)
            {
                partCollider.enabled = false;
            }

            if (partRenderer != null)
            {
                partRenderer.sortingOrder = Mathf.Max(looseSortingOrder, 15);
            }

            transform.SetParent(carryPoint, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            return true;
        }

        public void DropOrDestroy()
        {
            if (IsCarried)
            {
                Destroy(gameObject);
            }
        }

        public bool TryParkAtConveyorEnd(PartEndBuffer endBuffer, Vector3 waitingPosition)
        {
            if (endBuffer == null || IsCarried || IsParkedAtConveyorEnd)
            {
                return false;
            }

            ReleaseAllConveyors();
            currentEndBuffer = endBuffer;
            IsParkedAtConveyorEnd = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = waitingPosition;
            return true;
        }

        public bool IsWaitingInBuffer(PartEndBuffer endBuffer)
        {
            return !IsCarried
                && IsParkedAtConveyorEnd
                && currentEndBuffer == endBuffer;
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

        private void OnDisable()
        {
            ReleaseEndBuffer();
            activeConveyors.Clear();

            if (body != null && body.simulated)
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        private void ReleaseAllConveyors()
        {
            ConveyorBelt[] conveyors = new ConveyorBelt[activeConveyors.Count];
            activeConveyors.CopyTo(conveyors);

            foreach (ConveyorBelt conveyor in conveyors)
            {
                if (conveyor != null)
                {
                    conveyor.ReleasePart(this);
                }
            }

            activeConveyors.Clear();
        }

        private void ReleaseEndBuffer()
        {
            PartEndBuffer endBuffer = currentEndBuffer;
            currentEndBuffer = null;
            IsParkedAtConveyorEnd = false;

            if (endBuffer != null)
            {
                endBuffer.ReleaseWaitingPart(this);
            }
        }
    }
}
