using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarController))]
    public sealed class CarPlayerSortingController : MonoBehaviour
    {
        [SerializeField, Min(1)]
        private int sortingOffset = 1;

        private SpriteRenderer playerRenderer;
        private SpriteRenderer carReferenceRenderer;
        private SpriteRenderer[] carRenderers;
        private int[] relativeSortingOrders;
        private int minimumRelativeOrder;
        private int maximumRelativeOrder;

        private void Awake()
        {
            CacheCarRenderers();
        }

        private void LateUpdate()
        {
            if (playerRenderer == null || carReferenceRenderer == null)
            {
                return;
            }

            bool carIsInFront = playerRenderer.bounds.center.y > carReferenceRenderer.bounds.center.y;
            ApplySortingOrders(carIsInFront);
        }

        public void Initialize(SpriteRenderer playerSpriteRenderer)
        {
            playerRenderer = playerSpriteRenderer;

            if (carRenderers == null || carRenderers.Length == 0)
            {
                CacheCarRenderers();
            }

            if (playerRenderer != null && carReferenceRenderer != null)
            {
                bool carIsInFront = playerRenderer.bounds.center.y > carReferenceRenderer.bounds.center.y;
                ApplySortingOrders(carIsInFront);
            }
        }

        private void CacheCarRenderers()
        {
            carRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (carRenderers.Length == 0)
            {
                return;
            }

            carReferenceRenderer = FindBodyRenderer();
            int referenceOrder = carReferenceRenderer.sortingOrder;
            relativeSortingOrders = new int[carRenderers.Length];
            minimumRelativeOrder = int.MaxValue;
            maximumRelativeOrder = int.MinValue;

            for (int i = 0; i < carRenderers.Length; i++)
            {
                int relativeOrder = carRenderers[i].sortingOrder - referenceOrder;
                relativeSortingOrders[i] = relativeOrder;
                minimumRelativeOrder = Mathf.Min(minimumRelativeOrder, relativeOrder);
                maximumRelativeOrder = Mathf.Max(maximumRelativeOrder, relativeOrder);
            }
        }

        private SpriteRenderer FindBodyRenderer()
        {
            for (int i = 0; i < carRenderers.Length; i++)
            {
                if (carRenderers[i].gameObject.name == "Body")
                {
                    return carRenderers[i];
                }
            }

            return carRenderers[0];
        }

        private void ApplySortingOrders(bool carIsInFront)
        {
            int referenceOrder = carIsInFront
                ? playerRenderer.sortingOrder + sortingOffset - minimumRelativeOrder
                : playerRenderer.sortingOrder - sortingOffset - maximumRelativeOrder;

            for (int i = 0; i < carRenderers.Length; i++)
            {
                if (carRenderers[i] != null)
                {
                    carRenderers[i].sortingOrder = referenceOrder + relativeSortingOrders[i];
                }
            }
        }

        private void OnValidate()
        {
            sortingOffset = Mathf.Max(1, sortingOffset);
        }
    }
}
