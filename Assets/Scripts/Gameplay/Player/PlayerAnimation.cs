using System.Collections.Generic;
using UnityEngine;

namespace Gameplay.Player
{
    /// <summary>
    /// Sends the player's movement to the Animator every frame, so the Animator Controller can switch
    /// between idle and walking (and later jumping, falling, and so on). Also flips the sprite to face
    /// the way the player last moved.
    ///
    /// Put this on the Player, next to PlayerMovement. The Animator and SpriteRenderer can be on the
    /// Player itself or on a child object.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerAnimation : MonoBehaviour
    {
        [System.Serializable]
        public class FormAnimatorSet
        {
            public PlayerForm form;
            public AnimatorOverrideController overrideController;
        }

        [Header("References (found automatically if left empty)")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Animator parameter names")]
        [Tooltip("Bool parameter that is true while the player is walking on the ground.")]
        [SerializeField] private string walkingParameterName = "isWalking";
        [Tooltip("Bool parameter that is true while the player is standing on the ground.")]
        [SerializeField] private string groundedParameterName = "Grounded";
        [Tooltip("Optional bool parameter that is true while hanging from a ledge. Leave it out of the Animator if there's no hanging animation yet.")]
        [SerializeField] private string hangingParameterName = "isHanging";
        [Tooltip("Optional bool parameter that is true while climbing up onto a ledge.")]
        [SerializeField] private string climbingParameterName = "isClimbing";
        [Tooltip("Optional bool parameter that is true while on a ladder or vines.")]
        [SerializeField] private string onClimbableParameterName = "isOnClimbable";
        [Tooltip("Optional bool parameter that is true while carrying a block.")]
        [SerializeField] private string carryingParameterName = "isCarrying";
        [SerializeField] private string jumpedTriggerName = "Jumped";

        [Header("Walking")]
        [Tooltip("The player counts as walking when they move faster than this, in units per second. " +
            "This uses how far the player actually moved, so walking into a wall plays the idle animation.")]
        [SerializeField] private float minimumWalkSpeed = 0.1f;

        [Header("Facing")]
        [Tooltip("Tick this if the sprite art faces right. Untick it if the art faces left (the Reaper sprites face left).")]
        [SerializeField] private bool spriteFacesRight = false;

        [Header("Form Animations")]
        [SerializeField] private List<FormAnimatorSet> formAnimatorSets = new List<FormAnimatorSet>();

        private PlayerMovement playerMovement;
        private Vector3 positionLastFrame;

        //Animator parameters are looked up by number, which is faster than by name every frame.
        private int walkingParameterId;
        private int groundedParameterId;
        private int hangingParameterId;
        private int climbingParameterId;
        private int onClimbableParameterId;
        private int carryingParameterId;
        private bool hasCarryingParameter;
        private bool hasOnClimbableParameter;
        private bool hasWalkingParameter;
        private bool hasGroundedParameter;
        private bool hasHangingParameter;
        private bool hasClimbingParameter;
        private int jumpedTriggerId;
        private bool hasJumpedTrigger;

        private PlayerFormManager formManager;
        private RuntimeAnimatorController startingController;
        private PlayerForm formShown;
        private bool hasShownForm;
        private bool formAnimationsSwapped;

        void Awake()
        {
            playerMovement = GetComponent<PlayerMovement>();
            formManager = GetComponent<PlayerFormManager>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (animator == null)
            {
                Debug.LogWarning("PlayerAnimation: No Animator was found on the player or its children, so no animations will play.", this);
                enabled = false;
                return;
            }

            startingController = animator.runtimeAnimatorController;

            walkingParameterId = Animator.StringToHash(walkingParameterName);
            groundedParameterId = Animator.StringToHash(groundedParameterName);

            //checking first stops the Animator from filling the Console with warnings if a parameter is missing.
            hasWalkingParameter = HasParameter(walkingParameterName, AnimatorControllerParameterType.Bool, true);
            hasGroundedParameter = HasParameter(groundedParameterName, AnimatorControllerParameterType.Bool, true);

            //the ledge parameters are optional, so no warning when they are missing.
            hangingParameterId = Animator.StringToHash(hangingParameterName);
            climbingParameterId = Animator.StringToHash(climbingParameterName);
            hasHangingParameter = HasParameter(hangingParameterName, AnimatorControllerParameterType.Bool, false);
            hasClimbingParameter = HasParameter(climbingParameterName, AnimatorControllerParameterType.Bool, false);
            onClimbableParameterId = Animator.StringToHash(onClimbableParameterName);
            hasOnClimbableParameter = HasParameter(onClimbableParameterName, AnimatorControllerParameterType.Bool, false);
            carryingParameterId = Animator.StringToHash(carryingParameterName);
            hasCarryingParameter = HasParameter(carryingParameterName, AnimatorControllerParameterType.Bool, false);
            jumpedTriggerId = Animator.StringToHash(jumpedTriggerName);
            hasJumpedTrigger = HasParameter(jumpedTriggerName, AnimatorControllerParameterType.Trigger, false);
        }

        void OnEnable()
        {
            if (playerMovement != null)
                playerMovement.Jumped += OnJumped;
        }

        void OnDisable()
        {
            if (playerMovement != null)
                playerMovement.Jumped -= OnJumped;
        }

        private void OnJumped()
        {
            if (hasJumpedTrigger)
                animator.SetTrigger(jumpedTriggerId);
        }

        void Start()
        {
            positionLastFrame = transform.position;
        }

        //LateUpdate runs after PlayerMovement has moved the player this frame.
        void LateUpdate()
        {
            UpdateFormAnimations();

            bool isGrounded = playerMovement.IsGrounded;
            bool isWalking = isGrounded && GetScreenSpeed() > minimumWalkSpeed;

            if (hasWalkingParameter)
                animator.SetBool(walkingParameterId, isWalking);

            if (hasGroundedParameter)
                animator.SetBool(groundedParameterId, isGrounded);

            if (hasHangingParameter)
                animator.SetBool(hangingParameterId, playerMovement.IsHanging);

            if (hasClimbingParameter)
                animator.SetBool(climbingParameterId, playerMovement.IsClimbingLedge);

            if (hasOnClimbableParameter)
                animator.SetBool(onClimbableParameterId, playerMovement.IsOnClimbable);

            if (hasCarryingParameter)
                animator.SetBool(carryingParameterId, playerMovement.IsCarrying);

            UpdateFacing();

            if (formAnimationsSwapped)
            {
                formAnimationsSwapped = false;
                animator.Update(0f);
            }

            positionLastFrame = transform.position;
        }

        /// <summary>
        /// How fast the player moved left or right on the screen since last frame.
        /// </summary>
        private float GetScreenSpeed()
        {
            if (Time.deltaTime <= 0f)
                return 0f;

            Vector3 movedThisFrame = transform.position - positionLastFrame;

            //only the left/right part of the movement on screen counts, not falling or depth changes.
            float sidewaysDistance = Vector3.Dot(movedThisFrame, playerMovement.GetMoveAxis());

            return Mathf.Abs(sidewaysDistance) / Time.deltaTime;
        }

        /// <summary>
        /// Flips the sprite so it faces the direction the player last pressed. Left and right are on the
        /// screen, so this stays correct in every view.
        /// </summary>
        private void UpdateFacing()
        {
            if (spriteRenderer == null)
                return;

            bool isFacingRight = playerMovement.LastMoveSign > 0f;

            if (spriteFacesRight)
                spriteRenderer.flipX = !isFacingRight;
            else
                spriteRenderer.flipX = isFacingRight;
        }

        private void UpdateFormAnimations()
        {
            if (formManager == null)
                return;

            PlayerForm currentForm = formManager.CurrentForm;

            if (hasShownForm && currentForm == formShown)
                return;

            bool keepAnimationState = hasShownForm;
            hasShownForm = true;
            formShown = currentForm;

            RuntimeAnimatorController controllerToUse = FindControllerForForm(currentForm);

            if (controllerToUse == null || animator.runtimeAnimatorController == controllerToUse)
                return;

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

            animator.runtimeAnimatorController = controllerToUse;

            if (keepAnimationState)
                animator.Play(stateInfo.fullPathHash, 0, stateInfo.normalizedTime);

            formAnimationsSwapped = true;
        }

        private RuntimeAnimatorController FindControllerForForm(PlayerForm form)
        {
            AnimatorOverrideController formController = FindOverrideController(form);

            if (formController != null)
                return formController;

            AnimatorOverrideController reaperController = FindOverrideController(PlayerForm.Reaper);

            if (reaperController != null)
                return reaperController;

            return startingController;
        }

        private AnimatorOverrideController FindOverrideController(PlayerForm form)
        {
            foreach (FormAnimatorSet formAnimatorSet in formAnimatorSets)
            {
                if (formAnimatorSet.form == form)
                    return formAnimatorSet.overrideController;
            }

            return null;
        }

        private bool HasParameter(string parameterName, AnimatorControllerParameterType parameterType, bool warnIfMissing)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == parameterName && parameter.type == parameterType)
                    return true;
            }

            if (!warnIfMissing)
                return false;

            Debug.LogWarning($"PlayerAnimation: The Animator Controller has no {parameterType} parameter called '{parameterName}'. " +
                "Add it in the Animator window, or change the name on this component.", this);
            return false;
        }
    }
}
