using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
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

            if (missingHighlight != null)
            {
                missingHighlight.SetActive(!IsInstalled);
            }
        }
    }
}
