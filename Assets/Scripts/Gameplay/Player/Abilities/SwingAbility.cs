using Data.Audio;
using Gameplay.Rotation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Gameplay.Player
{
    [DefaultExecutionOrder(-10)]
    public class SwingAbility : MonoBehaviour
    {
        private const float MaximumDeltaTime = 0.033f;
        private const float BlockedDistance = 0.05f;

        [SerializeField] private float maxRopeLength = 7f;
        [SerializeField] private float minRopeLength = 1.5f;
        [SerializeField] private float throwSpeed = 40f;

        [SerializeField] private float swingGravity = 30f;
        [SerializeField] private float pumpAcceleration = 12f;
        [SerializeField] private float swingDamping = 0.15f;
        [SerializeField] private float maxSwingAngle = 110f;
        [SerializeField] private float attachPull = 0.4f;

        [SerializeField] private float releaseJumpSpeed = 6f;
        [SerializeField] private float fallGravity = 29.81f;
        [SerializeField] private float maxFallSpeed = 25f;
        [SerializeField] private float airControl = 6f;
        [SerializeField] private float maxFlightTime = 2f;

        [SerializeField] private Material tailMaterial;
        [SerializeField] private Color tailColor = new Color(0.45f, 0.28f, 0.15f, 1f);
        [SerializeField] private float tailWidth = 0.1f;
        [SerializeField] private SoundEffect throwSound;
        [SerializeField] private SoundEffect attachSound;

        private PlayerMovement playerMovement;
        private PlayerInput playerInput;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction swingAction;
        private RadialSelection radialSelection;
        private LineRenderer tail;

        private bool isThrowing;
        private bool isAttached;
        private bool isFlying;
        private int swingView;
        private Vector2 anchor;
        private float tailLength;
        private float ropeLength;
        private float angle;
        private float angularVelocity;
        private Vector2 flightVelocity;
        private float flightTimer;
        private Vector2 expectedPosition;
        private bool hasExpectedPosition;

        public bool IsSwinging => isAttached;

        void Awake()
        {
            playerMovement = GetComponent<PlayerMovement>();
            playerInput = GetComponent<PlayerInput>();
            CreateTail();
        }

        void OnEnable()
        {
            if (playerMovement != null)
                playerMovement.Respawned += StopEverything;
        }

        void OnDisable()
        {
            if (playerMovement != null)
                playerMovement.Respawned -= StopEverything;

            StopEverything();
        }

        void Update()
        {
            if (playerMovement == null)
                return;

            FindSceneObjects();

            float deltaTime = Mathf.Min(Time.deltaTime, MaximumDeltaTime);

            if (deltaTime <= 0f || swingAction == null)
                return;

            if ((isThrowing || isAttached || isFlying) && ShouldCancel())
            {
                StopEverything();
                return;
            }

            if (isAttached)
            {
                if (!swingAction.IsPressed())
                    Release(false);
                else if (jumpAction != null && jumpAction.WasPressedThisFrame())
                    Release(true);
                else
                    UpdateSwing(deltaTime);

                return;
            }

            if (isFlying)
                UpdateFlight(deltaTime);

            if (isThrowing)
            {
                UpdateThrow(deltaTime);
                return;
            }

            if (swingAction.WasPressedThisFrame() && CanStart())
                TryThrow();
        }

        private void FindSceneObjects()
        {
            if (radialSelection == null)
                radialSelection = FindAnyObjectByType<RadialSelection>();

            if (playerInput != null && swingAction == null)
            {
                moveAction = playerInput.actions.FindAction("Move");
                jumpAction = playerInput.actions.FindAction("Jump");
                swingAction = playerInput.actions.FindAction("Dash");
            }
        }

        private bool CanStart()
        {
            if (GameplayPause.IsPaused || LevelFlyover.IsPlaying)
                return false;

            if (radialSelection != null && radialSelection.IsMenuOpen)
                return false;

            if (playerMovement.IsDashing && !isFlying)
                return false;

            return !playerMovement.IsCarrying && !playerMovement.IsOnClimbable
                && !playerMovement.IsHanging && !playerMovement.IsClimbingLedge;
        }

        private bool ShouldCancel()
        {
            return playerMovement.CurrentView != swingView || playerMovement.IsCarrying
                || playerMovement.IsOnClimbable || playerMovement.IsHanging || playerMovement.IsClimbingLedge;
        }

        private void TryThrow()
        {
            int view = playerMovement.CurrentView;
            Vector2 player = ScreenPosition(view);

            if (!FindNearestAnchor(view, player, out Vector2 target))
                return;

            swingView = view;
            anchor = target;
            tailLength = 0f;
            isThrowing = true;
            tail.enabled = true;
            DrawTail(player);
            playerMovement.PlayPlayerSound(throwSound);
        }

        private bool FindNearestAnchor(int view, Vector2 player, out Vector2 nearestTarget)
        {
            nearestTarget = Vector2.zero;
            float nearestDistance = float.MaxValue;
            Vector3 right = ViewAxes.Right(view);

            foreach (SwingPoint point in SwingPoint.ActivePoints)
            {
                if (point == null)
                    continue;

                Vector3 position = point.transform.position;
                float column = Mathf.Round(Vector3.Dot(position, right));
                float row = Mathf.Round(position.y);

                Vector2 target = new Vector2(
                    Mathf.Clamp(player.x, column - 0.5f, column + 0.5f),
                    Mathf.Clamp(player.y, row - 0.5f, row + 0.5f));

                if (target.y <= player.y)
                    continue;

                float distance = (target - player).magnitude;

                if (distance > maxRopeLength || distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearestTarget = target;
            }

            return nearestDistance < float.MaxValue;
        }

        private void UpdateThrow(float deltaTime)
        {
            if (!swingAction.IsPressed())
            {
                isThrowing = false;
                tail.enabled = false;
                return;
            }

            Vector2 player = ScreenPosition(swingView);
            Vector2 towardAnchor = anchor - player;
            float distance = towardAnchor.magnitude;

            if (distance > maxRopeLength + 1f)
            {
                isThrowing = false;
                tail.enabled = false;
                return;
            }

            tailLength += throwSpeed * deltaTime;

            if (tailLength >= distance)
            {
                Attach();
                return;
            }

            DrawTail(player + towardAnchor / distance * tailLength);
        }

        private void Attach()
        {
            Vector2 player = ScreenPosition(swingView);
            Vector2 fromAnchor = player - anchor;
            float distance = fromAnchor.magnitude;

            isThrowing = false;
            isFlying = false;
            isAttached = true;
            hasExpectedPosition = false;

            ropeLength = Mathf.Clamp(distance - attachPull, Mathf.Min(minRopeLength, distance), maxRopeLength);
            angle = Mathf.Atan2(fromAnchor.x, -fromAnchor.y);

            Vector2 tangent = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 velocity = new Vector2(playerMovement.HorizontalVelocity, playerMovement.VerticalVelocity);
            angularVelocity = Vector2.Dot(velocity, tangent) / ropeLength;

            playerMovement.IsDashing = true;
            playerMovement.PlayPlayerSound(attachSound);
            DrawTail(anchor);
        }

        private void UpdateSwing(float deltaTime)
        {
            Vector2 player = ScreenPosition(swingView);

            if (hasExpectedPosition && (player - expectedPosition).magnitude > BlockedDistance)
            {
                Vector2 fromAnchor = player - anchor;
                angle = Mathf.Atan2(fromAnchor.x, -fromAnchor.y);
                angularVelocity = 0f;
            }

            float input = moveAction != null ? moveAction.ReadValue<Vector2>().x : 0f;
            float angularAcceleration = (-swingGravity * Mathf.Sin(angle) + input * pumpAcceleration * Mathf.Cos(angle)) / ropeLength;

            angularVelocity += angularAcceleration * deltaTime;
            angularVelocity /= 1f + swingDamping * deltaTime;
            angle += angularVelocity * deltaTime;

            float maximumAngle = maxSwingAngle * Mathf.Deg2Rad;

            if (angle > maximumAngle)
            {
                angle = maximumAngle;
                angularVelocity = Mathf.Min(angularVelocity, 0f);
            }
            else if (angle < -maximumAngle)
            {
                angle = -maximumAngle;
                angularVelocity = Mathf.Max(angularVelocity, 0f);
            }

            Vector2 target = anchor + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * ropeLength;
            Vector2 velocity = (target - player) / deltaTime;

            playerMovement.HorizontalVelocity = velocity.x;
            playerMovement.VerticalVelocity = velocity.y;

            expectedPosition = target;
            hasExpectedPosition = true;
            DrawTail(anchor);
        }

        private void Release(bool jumped)
        {
            isAttached = false;
            tail.enabled = false;

            flightVelocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * angularVelocity * ropeLength;

            if (jumped)
                flightVelocity.y = Mathf.Max(flightVelocity.y, 0f) + releaseJumpSpeed;

            isFlying = true;
            flightTimer = 0f;
            hasExpectedPosition = false;
            ApplyFlightVelocity(ScreenPosition(swingView), Mathf.Min(Time.deltaTime, MaximumDeltaTime));
        }

        private void UpdateFlight(float deltaTime)
        {
            Vector2 player = ScreenPosition(swingView);
            flightTimer += deltaTime;

            if ((playerMovement.IsGrounded && flightTimer > 0.05f) || flightTimer > maxFlightTime)
            {
                FinishFlight();
                return;
            }

            if (hasExpectedPosition)
            {
                if (Mathf.Abs(player.x - expectedPosition.x) > BlockedDistance)
                    flightVelocity.x = 0f;

                if (flightVelocity.y > 0f && player.y < expectedPosition.y - BlockedDistance)
                    flightVelocity.y = 0f;
            }

            float input = moveAction != null ? moveAction.ReadValue<Vector2>().x : 0f;
            flightVelocity.x = Mathf.MoveTowards(flightVelocity.x, input * playerMovement.MoveSpeed, airControl * deltaTime);
            flightVelocity.y = Mathf.Max(flightVelocity.y - fallGravity * deltaTime, -maxFallSpeed);

            ApplyFlightVelocity(player, deltaTime);
        }

        private void ApplyFlightVelocity(Vector2 player, float deltaTime)
        {
            playerMovement.HorizontalVelocity = flightVelocity.x;
            playerMovement.VerticalVelocity = flightVelocity.y;
            expectedPosition = player + flightVelocity * deltaTime;
            hasExpectedPosition = true;
        }

        private void FinishFlight()
        {
            isFlying = false;
            hasExpectedPosition = false;

            if (!isAttached && playerMovement.IsDashing)
                playerMovement.IsDashing = false;
        }

        private void StopEverything()
        {
            bool ownedMovement = isAttached || isFlying;

            isThrowing = false;
            isAttached = false;
            isFlying = false;
            hasExpectedPosition = false;

            if (tail != null)
                tail.enabled = false;

            if (ownedMovement && playerMovement != null && playerMovement.IsDashing)
                playerMovement.IsDashing = false;
        }

        private Vector2 ScreenPosition(int view)
        {
            Vector3 position = transform.position;
            return new Vector2(Vector3.Dot(position, ViewAxes.Right(view)), position.y);
        }

        private Vector3 WorldPosition(Vector2 screenPosition)
        {
            Vector3 forward = ViewAxes.Forward(swingView);
            float depth = Vector3.Dot(transform.position, forward);
            return (Vector3)ViewAxes.Right(swingView) * screenPosition.x + Vector3.up * screenPosition.y + forward * depth;
        }

        private void DrawTail(Vector2 end)
        {
            tail.SetPosition(0, transform.position);
            tail.SetPosition(1, WorldPosition(end));
        }

        private void CreateTail()
        {
            GameObject tailObject = new GameObject("MonkeyTail");
            tailObject.transform.SetParent(transform, false);

            tail = tailObject.AddComponent<LineRenderer>();
            tail.positionCount = 2;
            tail.useWorldSpace = true;
            tail.startWidth = tailWidth;
            tail.endWidth = tailWidth;
            tail.startColor = tailColor;
            tail.endColor = tailColor;
            tail.numCapVertices = 0;
            tail.shadowCastingMode = ShadowCastingMode.Off;
            tail.receiveShadows = false;
            tail.material = tailMaterial != null ? tailMaterial : new Material(Shader.Find("Sprites/Default"));
            tail.enabled = false;
        }
    }
}
