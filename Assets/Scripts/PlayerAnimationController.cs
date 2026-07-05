using UnityEngine;

namespace MySummerFactory
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int LastMoveXHash = Animator.StringToHash("LastMoveX");
        private static readonly int LastMoveYHash = Animator.StringToHash("LastMoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        private PlayerController playerController;
        private Animator animator;
        private Vector2 lastFacingDirection = Vector2.down;

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            animator = GetComponent<Animator>();
            ApplyAnimationParameters(Vector2.zero);
        }

        private void Update()
        {
            ApplyAnimationParameters(playerController.MoveInput);
        }

        private void ApplyAnimationParameters(Vector2 movementInput)
        {
            bool isMoving = movementInput.sqrMagnitude > 0.0001f;
            Vector2 animationDirection = Vector2.zero;

            if (isMoving)
            {
                animationDirection = GetDominantDirection(movementInput);
                lastFacingDirection = animationDirection;
            }

            animator.SetFloat(MoveXHash, animationDirection.x);
            animator.SetFloat(MoveYHash, animationDirection.y);
            animator.SetFloat(LastMoveXHash, lastFacingDirection.x);
            animator.SetFloat(LastMoveYHash, lastFacingDirection.y);
            animator.SetFloat(SpeedHash, movementInput.magnitude);
            animator.SetBool(IsMovingHash, isMoving);
        }

        private static Vector2 GetDominantDirection(Vector2 movementInput)
        {
            if (Mathf.Abs(movementInput.x) > Mathf.Abs(movementInput.y))
            {
                return new Vector2(Mathf.Sign(movementInput.x), 0f);
            }

            return new Vector2(0f, Mathf.Sign(movementInput.y));
        }

        private void OnDisable()
        {
            if (animator != null)
            {
                ApplyAnimationParameters(Vector2.zero);
            }
        }
    }
}
