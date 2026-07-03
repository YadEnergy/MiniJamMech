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

        public PartType Type => partType;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        private void FixedUpdate()
        {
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
            activeConveyors.Clear();

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }
    }
}
