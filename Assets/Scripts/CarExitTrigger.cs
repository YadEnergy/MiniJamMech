using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CarExitTrigger : MonoBehaviour
    {
        [SerializeField]
        private CarSpawner carSpawner;

        [SerializeField]
        private GameManager gameManager;

        [SerializeField]
        private QTEController qteController;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D attachedBody = other.attachedRigidbody;
            if (attachedBody != null && attachedBody.TryGetComponent(out CarController car))
            {
                if (carSpawner == null || carSpawner.ActiveCar != car)
                {
                    return;
                }

                qteController?.CancelForCar(car);
                gameManager?.RegisterCarExited(car);
                carSpawner?.NotifyCarExited(car);
            }
        }
    }
}
