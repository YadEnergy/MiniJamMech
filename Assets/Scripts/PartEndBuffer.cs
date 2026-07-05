using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PartEndBuffer : MonoBehaviour
    {
        [SerializeField]
        private Transform waitPoint;

        private CarPart currentWaitingPart;

        public CarPart CurrentWaitingPart => currentWaitingPart;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D attachedBody = other.attachedRigidbody;
            if (attachedBody == null
                || !attachedBody.TryGetComponent(out CarPart arrivingPart)
                || arrivingPart.IsCarried
                || arrivingPart.IsParkedAtConveyorEnd)
            {
                return;
            }

            ReplaceWaitingPart(arrivingPart);
        }

        public void ReleaseWaitingPart(CarPart part)
        {
            if (currentWaitingPart == part)
            {
                currentWaitingPart = null;
            }
        }

        private void ReplaceWaitingPart(CarPart arrivingPart)
        {
            if (currentWaitingPart != null)
            {
                CarPart previousWaitingPart = currentWaitingPart;
                currentWaitingPart = null;

                if (previousWaitingPart.IsWaitingInBuffer(this))
                {
                    Destroy(previousWaitingPart.gameObject);
                }
            }

            Vector3 waitingPosition = waitPoint != null ? waitPoint.position : transform.position;
            if (arrivingPart.TryParkAtConveyorEnd(this, waitingPosition))
            {
                currentWaitingPart = arrivingPart;
            }
        }
    }
}
