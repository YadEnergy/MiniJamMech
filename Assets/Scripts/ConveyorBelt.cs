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

        private readonly HashSet<PlayerController> riders = new HashSet<PlayerController>();

        public Vector2 Velocity => direction.sqrMagnitude > 0f
            ? direction.normalized * speed
            : Vector2.zero;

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
            if (TryGetPlayer(other, out PlayerController player) && riders.Add(player))
            {
                player.RegisterConveyor(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (TryGetPlayer(other, out PlayerController player) && riders.Remove(player))
            {
                player.UnregisterConveyor(this);
            }
        }

        private void OnDisable()
        {
            foreach (PlayerController player in riders)
            {
                if (player != null)
                {
                    player.UnregisterConveyor(this);
                }
            }

            riders.Clear();
        }

        private static bool TryGetPlayer(Collider2D other, out PlayerController player)
        {
            Rigidbody2D attachedBody = other.attachedRigidbody;
            player = attachedBody != null
                ? attachedBody.GetComponent<PlayerController>()
                : null;

            return player != null;
        }
    }
}
