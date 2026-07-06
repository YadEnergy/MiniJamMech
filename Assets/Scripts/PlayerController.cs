using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MySummerFactory
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)]
        private float moveSpeed = 5f;

        private readonly HashSet<ConveyorBelt> activeConveyors = new HashSet<ConveyorBelt>();
        private Rigidbody2D body;
        private Vector2 moveInput;
        private bool inputEnabled = true;
        private bool inputLocked;

        public Vector2 MoveInput => moveInput;
        public bool CanMove => inputEnabled && !inputLocked && !PauseMenuController.IsPaused;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        private void Update()
        {
            if (!inputEnabled || inputLocked || PauseMenuController.IsPaused)
            {
                moveInput = Vector2.zero;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                moveInput = Vector2.zero;
                return;
            }

            float horizontal = (keyboard.dKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed ? 1f : 0f);
            float vertical = (keyboard.wKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed ? 1f : 0f);

            moveInput = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
        }

        private void FixedUpdate()
        {
            if (!inputEnabled || inputLocked || PauseMenuController.IsPaused)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 conveyorVelocity = Vector2.zero;

            foreach (ConveyorBelt conveyor in activeConveyors)
            {
                if (conveyor != null && conveyor.isActiveAndEnabled)
                {
                    conveyorVelocity += conveyor.Velocity;
                }
            }

            body.linearVelocity = (moveInput * moveSpeed) + conveyorVelocity;
        }

        public void RegisterConveyor(ConveyorBelt conveyor)
        {
            if (conveyor != null)
            {
                activeConveyors.Add(conveyor);
            }
        }

        public void UnregisterConveyor(ConveyorBelt conveyor)
        {
            if (conveyor != null)
            {
                activeConveyors.Remove(conveyor);
            }
        }

        public void SetInputEnabled(bool isEnabled)
        {
            inputEnabled = isEnabled;

            if (!inputEnabled)
            {
                moveInput = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                GameAudioManager.Instance?.StopFootsteps();
            }
        }

        public void SetInputLocked(bool isLocked)
        {
            inputLocked = isLocked;

            if (inputLocked)
            {
                moveInput = Vector2.zero;
                body.linearVelocity = Vector2.zero;
                GameAudioManager.Instance?.StopFootsteps();
            }
        }

        private void OnDisable()
        {
            moveInput = Vector2.zero;
            activeConveyors.Clear();

            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
            }
        }
    }
}
