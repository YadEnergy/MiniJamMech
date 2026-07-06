using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraWidthFitter : MonoBehaviour
    {
        [SerializeField]
        private Camera targetCamera;

        [SerializeField, Min(0.01f)]
        private float referenceAspectWidth = 16f;

        [SerializeField, Min(0.01f)]
        private float referenceAspectHeight = 9f;

        [SerializeField, Min(0.01f)]
        private float referenceOrthographicSize = 4.8f;

        [SerializeField]
        private bool fitOnStart = true;

        [SerializeField]
        private bool updateOnResolutionChange = true;

        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;

        private void Awake()
        {
            ResolveCamera();
        }

        private void Start()
        {
            if (fitOnStart)
            {
                FitCamera();
            }
            else
            {
                CacheScreenSize();
            }
        }

        private void Update()
        {
            if (!updateOnResolutionChange
                || (Screen.width == lastScreenWidth && Screen.height == lastScreenHeight))
            {
                return;
            }

            FitCamera();
        }

        public void FitCamera()
        {
            CacheScreenSize();
            ResolveCamera();

            if (targetCamera == null
                || !targetCamera.orthographic
                || Screen.width <= 0
                || Screen.height <= 0)
            {
                return;
            }

            float referenceAspect = referenceAspectWidth / referenceAspectHeight;
            float currentAspect = Screen.width / (float)Screen.height;
            float fittedSize = currentAspect < referenceAspect
                ? referenceOrthographicSize * referenceAspect / currentAspect
                : referenceOrthographicSize;

            targetCamera.orthographicSize = fittedSize;
        }

        private void ResolveCamera()
        {
            if (targetCamera == null)
            {
                targetCamera = GetComponent<Camera>();
            }
        }

        private void CacheScreenSize()
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
        }

        private void OnValidate()
        {
            referenceAspectWidth = Mathf.Max(0.01f, referenceAspectWidth);
            referenceAspectHeight = Mathf.Max(0.01f, referenceAspectHeight);
            referenceOrthographicSize = Mathf.Max(0.01f, referenceOrthographicSize);
            ResolveCamera();
        }
    }
}
