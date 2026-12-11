using Data.Scene;
using UnityEngine;
using UnityEngine.InputSystem;
using Gameplay.Rotation;
using Gameplay.Dialogue;

namespace Gameplay.Player
{
    /// <summary>
    /// Handles player actions through input actions assigned to the player upon initialization.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(DashAbility))]
    [RequireComponent(typeof(DoubleJumpAbility))]
    [RequireComponent(typeof(GlideAbility))]
    public class PlayerController : MonoBehaviour
    {
        #region variables
        private Vector2 move;
        private PlayerMovement playerMovement;
        private RadialSelection radialSelection;
        private DashAbility dashAbility;
        private DoubleJumpAbility doubleJumpAbility;
        private GlideAbility glideAbility;
        private ShrinkAbility shrinkAbility;
        private ViewRotator viewRotator;
        private CameraLookAround cameraLookAround;
        private ContextDialogueManager dialogueManager;
        private Animator animator;
        #endregion

        void Start()
        {
            playerMovement = GetComponent<PlayerMovement>();
            dashAbility = GetComponent<DashAbility>();
            doubleJumpAbility = GetComponent<DoubleJumpAbility>();
            glideAbility = GetComponent<GlideAbility>();
            shrinkAbility = GetComponent<ShrinkAbility>();
            animator = GetComponentInChildren<Animator>();

            radialSelection = FindAnyObjectByType<RadialSelection>();
            viewRotator = FindAnyObjectByType<ViewRotator>();
            cameraLookAround = FindAnyObjectByType<CameraLookAround>();
            //optional: scenes without contextual dialogue simply have no manager.
            dialogueManager = FindAnyObjectByType<ContextDialogueManager>();

            #region ThrowExceptions
            if (radialSelection == null)
            {
                Debug.LogError("PlayerController: RadialSelection is missing in the scene!");
            }

            if (viewRotator == null)
            {
                // viewRotator is null here, so calling a method on it would crash. nameof gives the class name safely.
                Debug.LogError($"PlayerController: {nameof(ViewRotator)} is missing in the scene!");
            }

            if (animator == null)
            {
                Debug.LogError($"PlayerController: {nameof(Animator)} is missing in the scene!");
            }
            #endregion
        }

        /// <summary>
        /// Called when the input assigned to the action "Move" is performed by the user during run-time.
        /// Used to pass movement values to the PlayerMovement class.
        /// </summary>
        /// <param name="value">Vector2 that is assigned values through four-directional input by the user.</param>
        public void OnMove(InputValue value)
        {
            move = value.Get<Vector2>();

            if (IsLookingAround)
            {
                cameraLookAround.SetLookInput(move);
                return;
            }

            playerMovement.SetMoveInput(move.x);
            playerMovement.SetVerticalMoveInput(move.y);
            //Debug.Log($"PlayerController | X:{move.x} Y:{move.y}");
        }

        /// <summary>
        /// Called when the input assigned to the action "Jump" is performed by the user during run-time.
        /// It's called when the input is performed (button pressed) or canceled (button released).
        /// Used to pass bool checks to the PlayerMovement class.
        /// </summary>
        /// <param name="button">bool that is assigned true/false when user is pressing/releasing the input.</param>
        public void OnJump(InputValue button)
        {
            if (button.isPressed && IsLookingAround)
            {
                return;
            }

            if (button.isPressed && GameplayPause.IsPaused)
            {
                return;
            }

            //carrying a heavy block logic
            if (playerMovement.IsCarrying)
            {
                playerMovement.IsJumpPressed = button.isPressed;

                if (button.isPressed)
                    playerMovement.RequestJump();
                else
                    playerMovement.OnJumpReleased();


                return;
            }

            bool wasGliding = glideAbility != null && glideAbility.IsGliding;

            if (glideAbility != null)
            {
                glideAbility.SetHeld(button.isPressed);
            }

            if (button.isPressed && doubleJumpAbility != null && doubleJumpAbility.TryAirJump())
            {
                return;
            }

            if (button.isPressed && glideAbility != null && glideAbility.CanGlide)
            {
                return;
            }

            playerMovement.IsJumpPressed = button.isPressed;

            if (button.isPressed)
            {
                playerMovement.RequestJump();
            }

            if (!button.isPressed && !wasGliding)
            {
                playerMovement.OnJumpReleased();
            }
        }

        public void OnDash(InputValue button)
        {
            if (IsLookingAround)
            {
                return;
            }

            if (GameplayPause.IsPaused)
            {
                return;
            }

            if (playerMovement.IsCarrying)
            {
                return;
            }

            if (button.isPressed && dashAbility != null)
            {
                dashAbility.TryDash(move.x);
            }

            if (button.isPressed && shrinkAbility != null)
            {
                shrinkAbility.TryToggle();
            }
        }

        /// <summary>
        /// Handles menu transformation based on the specified input value.
        /// </summary>
        /// <param name="value">The input value that triggers the menu transformation.</param>
        public void OnLookAround(InputValue button)
        {
            if (cameraLookAround == null)
            {
                return;
            }

            if (button.isPressed)
            {
                if (GameplayPause.IsPaused)
                {
                    return;
                }

                if (cameraLookAround.TryStartLooking())
                {
                    playerMovement.SetMoveInput(0f);
                    playerMovement.SetVerticalMoveInput(0f);
                    cameraLookAround.SetLookInput(move);
                }

                return;
            }

            if (cameraLookAround.IsLooking)
            {
                cameraLookAround.StopLooking();
                playerMovement.SetMoveInput(move.x);
                playerMovement.SetVerticalMoveInput(move.y);
            }
        }

        private bool IsLookingAround => cameraLookAround != null && cameraLookAround.IsLooking;

        public void OnTransformMenu(InputValue value)
        {
            if (value.isPressed && IsLookingAround)
            {
                return;
            }

            if (value.isPressed && GameplayPause.IsPaused)
            {
                return;
            }

            //Debug.Log($"OnTransformMenu called! isPressed: {value.isPressed}");

            if (radialSelection != null)
            {
                radialSelection.SetMenuState(value.isPressed);
            }
        }
        /// <summary>
        /// Called when the input assigned to the action "RotateCamera" changes (Q = -1, E = 1, released = 0).
        /// </summary>
        public void OnRotateCamera(InputValue value)
        {
            if (viewRotator == null || IsLookingAround)
            {
                return;
            }

            if (GameplayPause.IsPaused)
            {
                return;
            }

            int rotateDirection = Mathf.RoundToInt(value.Get<float>());

            if(!viewRotator.IsRotating)
                viewRotator.RotateDir = rotateDirection;
        }

        /// <summary>
        /// Called when the input assigned to the action "Interact" is pressed (F / gamepad left face button).
        /// Shows the next dialogue page or lets the object next to the player react.
        /// </summary>
        public void OnInteract(InputValue button)
        {
            if (IsLookingAround)
            {
                return;
            }

            if (!button.isPressed)
            {
                return;
            }

            if (CutsceneDialogueManager.IsPlaying || GameFlow.IsTitleShowing)
            {
                return;
            }

            if (playerMovement.IsCarrying)
            {
                playerMovement.TryPlaceBlock();
                return;
            }

            bool isReadingDialogue = dialogueManager != null
                && (dialogueManager.IsInConversation || dialogueManager.IsShowingTutorial);

            if (isReadingDialogue)
            {
                dialogueManager.Interact();
                return;
            }

            if (playerMovement.TryPickUpBlock())
            {
                return;
            }

            if (dialogueManager != null && dialogueManager.HasSomethingToShow)
            {
                dialogueManager.Interact();
                return;
            }

            if (dialogueManager != null)
            {
                dialogueManager.Interact();
            }
        }
    }
}
