using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class CarSlot : MonoBehaviour
    {
        [SerializeField]
        private PartType requiredPartType;

        [SerializeField]
        private GameObject installedVisual;

        [SerializeField]
        private GameObject missingHighlight;

        [SerializeField]
        private bool startsMissing;

        public PartType RequiredPartType => requiredPartType;
        public bool StartsMissing => startsMissing;
        public bool IsInstalled { get; private set; }

        public void Initialize()
        {
            IsInstalled = !startsMissing;

            if (installedVisual != null)
            {
                installedVisual.SetActive(IsInstalled);
            }

            SetMissingHighlightVisible(!IsInstalled);
        }

        public bool CanInstall(PartType partType)
        {
            return !IsInstalled && partType == requiredPartType;
        }

        public bool Install()
        {
            if (IsInstalled)
            {
                return false;
            }

            IsInstalled = true;

            if (installedVisual != null)
            {
                installedVisual.SetActive(true);
            }

            SetMissingHighlightVisible(false);
            return true;
        }

        private void SetMissingHighlightVisible(bool isVisible)
        {
            if (missingHighlight == null)
            {
                return;
            }

            if (missingHighlight == gameObject
                && missingHighlight.TryGetComponent(out SpriteRenderer highlightRenderer))
            {
                highlightRenderer.enabled = isVisible;
                return;
            }

            missingHighlight.SetActive(isVisible);
        }
    }
}
