using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(ConveyorBelt))]
    public sealed class ConveyorAnimationController : MonoBehaviour
    {
        [SerializeField]
        private Animator conveyorAnimator;

        [SerializeField]
        private ConveyorBelt conveyorBelt;

        [SerializeField]
        private SpriteRenderer conveyorRenderer;

        [SerializeField, Min(0.0001f)]
        private float baseReferenceSpeed = 1f;

        [SerializeField, Min(0f)]
        private float animationSpeedMultiplier = 1f;

        [SerializeField, Min(0f)]
        private float minAnimationSpeed;

        [SerializeField, Min(0f)]
        private float maxAnimationSpeed = 5f;

        [Header("Placeholder Feedback")]
        [SerializeField]
        private bool showPlaceholderPulse = true;

        [SerializeField, Range(0f, 0.25f)]
        private float placeholderPulseStrength = 0.08f;

        private Color baseColor;

        private void Awake()
        {
            if (conveyorAnimator == null)
            {
                conveyorAnimator = GetComponent<Animator>();
            }

            if (conveyorBelt == null)
            {
                conveyorBelt = GetComponent<ConveyorBelt>();
            }

            if (conveyorRenderer == null)
            {
                conveyorRenderer = GetComponent<SpriteRenderer>();
            }

            if (conveyorRenderer != null)
            {
                baseColor = conveyorRenderer.color;
            }
        }

        private void Update()
        {
            float currentSpeed = conveyorBelt != null
                ? Mathf.Abs(conveyorBelt.CurrentSpeed)
                : 0f;
            float normalizedSpeed = currentSpeed / Mathf.Max(baseReferenceSpeed, 0.0001f);
            float playbackSpeed = Mathf.Clamp(
                normalizedSpeed * animationSpeedMultiplier,
                minAnimationSpeed,
                maxAnimationSpeed);

            if (conveyorAnimator != null)
            {
                conveyorAnimator.speed = playbackSpeed;
            }

            UpdatePlaceholderPulse(currentSpeed);
        }

        private void OnValidate()
        {
            baseReferenceSpeed = Mathf.Max(0.0001f, baseReferenceSpeed);
            animationSpeedMultiplier = Mathf.Max(0f, animationSpeedMultiplier);
            minAnimationSpeed = Mathf.Max(0f, minAnimationSpeed);
            maxAnimationSpeed = Mathf.Max(minAnimationSpeed, maxAnimationSpeed);
            placeholderPulseStrength = Mathf.Clamp(placeholderPulseStrength, 0f, 0.25f);
        }

        private void OnDisable()
        {
            if (conveyorAnimator != null)
            {
                conveyorAnimator.speed = 0f;
            }

            if (conveyorRenderer != null)
            {
                conveyorRenderer.color = baseColor;
            }
        }

        private void UpdatePlaceholderPulse(float currentSpeed)
        {
            if (conveyorRenderer == null || conveyorAnimator == null)
            {
                return;
            }

            if (!showPlaceholderPulse)
            {
                conveyorRenderer.color = baseColor;
                return;
            }

            if (currentSpeed <= 0f)
            {
                conveyorRenderer.color = baseColor;
                return;
            }

            float normalizedTime = conveyorAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            float wave = (Mathf.Sin(normalizedTime * Mathf.PI * 2f) + 1f) * 0.5f;
            float brightness = Mathf.Lerp(
                1f - placeholderPulseStrength,
                1f + placeholderPulseStrength,
                wave);
            conveyorRenderer.color = new Color(
                Mathf.Clamp01(baseColor.r * brightness),
                Mathf.Clamp01(baseColor.g * brightness),
                Mathf.Clamp01(baseColor.b * brightness),
                baseColor.a);
        }
    }
}
