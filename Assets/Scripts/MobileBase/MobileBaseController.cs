using Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace MobileBase
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MobileBaseController : MonoBehaviour
    {
        [SerializeField]
        private GameInput gameInput;

        [SerializeField]
        private MiningController miningController;

        [SerializeField]
        private Rigidbody2D rb;

        [FormerlySerializedAs("speed")]
        [SerializeField, Min(0f)]
        private float maxForwardSpeed = 5f;

        [SerializeField, Min(0f)]
        private float maxReverseSpeed = 3f;

        [SerializeField, Min(0f)]
        private float acceleration = 3.5f;

        [SerializeField, Min(0f)]
        private float braking = 6f;

        [SerializeField, Min(0f)]
        private float turnSpeed = 100f;

        [Header("Automatic mining")]
        [SerializeField, Min(0f)]
        private float miningStartSpeedThreshold = 0.05f;

        public float ForwardSpeed { get; private set; }
        public float TurnRateDegrees { get; private set; }

        private void Awake()
        {
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();

            if (gameInput == null || miningController == null)
            {
                Debug.LogError(
                    $"{nameof(MobileBaseController)} needs input and mining references.",
                    this);
                enabled = false;
                return;
            }

            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Update()
        {
            bool movementRequested =
                gameInput.MovingDirection.sqrMagnitude > 0.0001f;
            bool isStationary =
                rb.linearVelocity.sqrMagnitude <=
                miningStartSpeedThreshold * miningStartSpeedThreshold &&
                Mathf.Abs(rb.angularVelocity) <= miningStartSpeedThreshold;

            miningController.SetMining(!movementRequested && isStationary);
        }

        private void FixedUpdate()
        {
            if (miningController.IsMining &&
                gameInput.MovingDirection.sqrMagnitude <= 0.0001f)
            {
                StopMovement();
                return;
            }

            float throttle = gameInput.MovingDirection.y;
            float steering = gameInput.MovingDirection.x;

            UpdateForwardSpeed(throttle, Time.fixedDeltaTime);
            UpdateRotationAndVelocity(steering, Time.fixedDeltaTime);
        }

        private void OnDisable()
        {
            miningController?.SetMining(false);
            StopMovement();
        }

        private void UpdateForwardSpeed(float throttle, float deltaTime)
        {
            Vector2 currentForward = GetForward(rb.rotation);
            float currentForwardSpeed = Vector2.Dot(rb.linearVelocity, currentForward);
            bool hasThrottle = Mathf.Abs(throttle) > 0.01f;

            float targetSpeed = 0f;

            if (hasThrottle)
            {
                float speedLimit = throttle > 0f
                    ? maxForwardSpeed
                    : maxReverseSpeed;

                targetSpeed = throttle * speedLimit;
            }

            bool changingDirection =
                hasThrottle &&
                Mathf.Abs(currentForwardSpeed) > 0.001f &&
                Mathf.Sign(throttle) != Mathf.Sign(currentForwardSpeed);

            float changeRate = !hasThrottle || changingDirection
                ? braking
                : acceleration;

            ForwardSpeed = Mathf.MoveTowards(
                currentForwardSpeed,
                targetSpeed,
                changeRate * deltaTime);

            if (Mathf.Abs(ForwardSpeed) < 0.001f)
                ForwardSpeed = 0f;
        }

        private void UpdateRotationAndVelocity(float steering, float deltaTime)
        {
            TurnRateDegrees = -steering * turnSpeed;
            float nextRotation = rb.rotation + TurnRateDegrees * deltaTime;

            rb.MoveRotation(nextRotation);
            rb.linearVelocity = GetForward(nextRotation) * ForwardSpeed;
            rb.angularVelocity = 0f;
        }

        private void StopMovement()
        {
            ForwardSpeed = 0f;
            TurnRateDegrees = 0f;

            if (rb == null)
                return;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        private static Vector2 GetForward(float angle)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            return rotation * Vector2.up;
        }
    }
}
