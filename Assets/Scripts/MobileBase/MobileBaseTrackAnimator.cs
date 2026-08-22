using UnityEngine;

namespace MobileBase
{
    [DisallowMultipleComponent]
    public sealed class MobileBaseTrackAnimator : MonoBehaviour
    {
        private static readonly int MovingStateHash =
            Animator.StringToHash("Base Layer.TrackMovingForward");

        private static readonly int PlaybackSpeedHash =
            Animator.StringToHash("PlaybackSpeed");

        [Header("Dependencies")]
        [SerializeField]
        private MobileBaseController movement;

        [Header("Left tracks")]
        [SerializeField]
        private Animator leftFrontTrack;

        [SerializeField]
        private Animator leftBackTrack;

        [Header("Right tracks")]
        [SerializeField]
        private Animator rightFrontTrack;

        [SerializeField]
        private Animator rightBackTrack;

        [Header("Track geometry")]
        [SerializeField, Min(0.01f)]
        private float halfTrackWidth = 0.28f;

        [Header("Animation")]
        [SerializeField, Min(0f)]
        private float playbackSpeedPerWorldUnit = 1f;

        [SerializeField, Min(0f)]
        private float maxPlaybackSpeed = 3f;

        [SerializeField, Min(0f)]
        private float turnAnimationMultiplier = 2.5f;

        [SerializeField, Min(0f)]
        private float directionDeadZone = 0.02f;

        public float LeftTrackSpeed { get; private set; }
        public float RightTrackSpeed { get; private set; }

        private void Reset()
        {
            movement =
                GetComponent<MobileBaseController>();
        }

        private void Awake()
        {
            if (movement == null)
            {
                movement =
                    GetComponent<MobileBaseController>();
            }

            if (!HasAllDependencies())
            {
                Debug.LogError(
                    "MobileBaseTrackAnimator has missing dependencies.",
                    this);

                enabled = false;
                return;
            }

            InitializeAnimator(leftFrontTrack);
            InitializeAnimator(leftBackTrack);
            InitializeAnimator(rightFrontTrack);
            InitializeAnimator(rightBackTrack);
        }

        private void LateUpdate()
        {
            float angularSpeedRadians =
                movement.TurnRateDegrees *
                Mathf.Deg2Rad;

            float turnTrackSpeed =
                angularSpeedRadians *
                halfTrackWidth *
                turnAnimationMultiplier;

            LeftTrackSpeed = 
                (movement.ForwardSpeed -
                 turnTrackSpeed);

            RightTrackSpeed = 
                (movement.ForwardSpeed +
                 turnTrackSpeed);

            ApplySideSpeed(
                leftFrontTrack,
                leftBackTrack,
                LeftTrackSpeed);

            ApplySideSpeed(
                rightFrontTrack,
                rightBackTrack,
                RightTrackSpeed);
        }

        private void OnDisable()
        {
            StopAnimator(leftFrontTrack);
            StopAnimator(leftBackTrack);
            StopAnimator(rightFrontTrack);
            StopAnimator(rightBackTrack);
        }

        private bool HasAllDependencies()
        {
            return movement != null &&
                   leftFrontTrack != null &&
                   leftBackTrack != null &&
                   rightFrontTrack != null &&
                   rightBackTrack != null;
        }

        private static void InitializeAnimator(
            Animator animator)
        {
            animator.speed = 1f;

            animator.SetFloat(
                PlaybackSpeedHash,
                0f);

            animator.Play(
                MovingStateHash,
                0,
                0f);

            animator.Update(0f);
        }

        private void ApplySideSpeed(
            Animator frontTrack,
            Animator backTrack,
            float trackSpeed)
        {
            ApplyTrackSpeed(
                frontTrack,
                trackSpeed);

            ApplyTrackSpeed(
                backTrack,
                trackSpeed);
        }

        private void ApplyTrackSpeed(
            Animator animator,
            float trackSpeed)
        {
            float playbackSpeed =
                Mathf.Abs(trackSpeed) <= directionDeadZone
                    ? 0f
                    : Mathf.Clamp(
                        trackSpeed * playbackSpeedPerWorldUnit,
                        -maxPlaybackSpeed,
                        maxPlaybackSpeed);

            animator.SetFloat(
                PlaybackSpeedHash,
                playbackSpeed);
        }

        private static void StopAnimator(
            Animator animator)
        {
            if (animator != null)
            {
                animator.SetFloat(
                    PlaybackSpeedHash,
                    0f);
            }
        }
    }
}
