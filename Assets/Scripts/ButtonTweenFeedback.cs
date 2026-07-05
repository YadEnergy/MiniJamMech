using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MySummerFactory
{
    [RequireComponent(typeof(Button))]
    public sealed class ButtonTweenFeedback : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler
    {
        [SerializeField, Min(1f)]
        private float hoverScale = 1.05f;

        [SerializeField, Range(0.5f, 1f)]
        private float pressedScale = 0.95f;

        [SerializeField, Min(0f)]
        private float transitionDuration = 0.12f;

        [SerializeField, Min(0f)]
        private float clickPunchStrength = 0.08f;

        [SerializeField, Min(0f)]
        private float clickPunchDuration = 0.2f;

        private Button button;
        private Tween scaleTween;
        private bool isPointerOver;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isPointerOver = true;
            AnimateToRestingScale();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPointerOver = false;
            AnimateToRestingScale();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (CanAnimate())
            {
                AnimateScale(pressedScale, Ease.OutQuad);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimateToRestingScale();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!CanAnimate())
            {
                return;
            }

            scaleTween?.Kill();
            scaleTween = transform
                .DOPunchScale(Vector3.one * clickPunchStrength, clickPunchDuration, 6, 0.5f)
                .SetUpdate(true)
                .OnComplete(AnimateToRestingScale);
        }

        private bool CanAnimate()
        {
            return isActiveAndEnabled && button != null && button.interactable;
        }

        private void AnimateToRestingScale()
        {
            float targetScale = CanAnimate() && isPointerOver ? hoverScale : 1f;
            AnimateScale(targetScale, Ease.OutBack);
        }

        private void AnimateScale(float targetScale, Ease ease)
        {
            scaleTween?.Kill();
            scaleTween = transform
                .DOScale(Vector3.one * targetScale, transitionDuration)
                .SetEase(ease)
                .SetUpdate(true);
        }

        private void OnDisable()
        {
            scaleTween?.Kill();
            scaleTween = null;
            isPointerOver = false;
            transform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            scaleTween?.Kill();
        }
    }
}
