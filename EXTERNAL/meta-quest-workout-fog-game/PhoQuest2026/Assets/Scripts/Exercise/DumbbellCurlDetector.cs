using UnityEngine;

namespace Lumos.Exercise
{
    /// <summary>
    /// Detects dumbbell curl exercise using Meta Quest body tracking.
    /// Uses OVRBody to track hand/elbow positions and detect the curling motion.
    /// 
    /// Detection approach:
    /// 1. Track hand position relative to shoulder (approximated from head)
    /// 2. Detect upward arc (curl up phase) when hand rises toward shoulder
    /// 3. Detect return (curl down phase) when hand returns to rest
    /// 4. Count a rep when full curl-up + curl-down cycle completes
    /// 
    /// Also supports fallback controller-based detection when body tracking
    /// is unavailable.
    /// </summary>
    public class DumbbellCurlDetector : ExerciseDetector
    {
        [Header("Curl Detection Settings")]
        [Tooltip("How high the hand must reach relative to shoulder for a full curl (0-1)")]
        [SerializeField] private float curlCompletionThreshold = 0.7f;

        [Tooltip("How low the hand must return for the rep to count (0-1)")]
        [SerializeField] private float curlResetThreshold = 0.3f;

        [Tooltip("Minimum time for a curl rep to be valid (filters out shakes)")]
        [SerializeField] private float minRepDuration = 0.5f;

        [Tooltip("Track both arms independently")]
        [SerializeField] private bool trackBothArms = true;

        [Header("Body Tracking")]
        [SerializeField] private OVRBody ovrBody;

        [Header("Fallback (Controller-Based)")]
        [Tooltip("Use controller positions if body tracking unavailable")]
        [SerializeField] private bool allowControllerFallback = true;

        // Per-arm state
        private ArmCurlState leftArm = new ArmCurlState();
        private ArmCurlState rightArm = new ArmCurlState();

        private bool useBodyTracking;
        private float standingShoulderHeight;
        private bool calibrated;

        private class ArmCurlState
        {
            public enum Phase { Rest, CurlingUp, HoldingTop, CurlingDown }
            public Phase CurrentPhase = Phase.Rest;
            public float CurlProgress; // 0 = at rest, 1 = fully curled
            public float PhaseStartTime;
            public float PeakCurlProgress;
        }

        protected override void Start()
        {
            base.Start();

            // Try to find body tracking component
            if (ovrBody == null)
                ovrBody = FindObjectOfType<OVRBody>();

            useBodyTracking = ovrBody != null;

            if (!useBodyTracking && !allowControllerFallback)
            {
                Debug.LogWarning("[DumbbellCurlDetector] No body tracking and controller fallback disabled!");
            }
        }

        protected override void DetectExercise()
        {
            // Calibrate shoulder height on first valid frame
            if (!calibrated)
            {
                CalibrateStandingHeight();
                return;
            }

            if (useBodyTracking && ovrBody != null)
            {
                DetectWithBodyTracking();
            }
            else if (allowControllerFallback)
            {
                DetectWithControllers();
            }
        }

        private void CalibrateStandingHeight()
        {
            if (cameraRig == null) return;

            float headHeight = cameraRig.centerEyeAnchor.position.y;
            if (headHeight > 0.5f) // Reasonable standing height
            {
                // Shoulder is approximately 80% of head height from ground
                standingShoulderHeight = headHeight * 0.85f;
                calibrated = true;
                Debug.Log($"[DumbbellCurlDetector] Calibrated shoulder height: {standingShoulderHeight:F2}m");
            }
        }

        #region Body Tracking Detection

        private void DetectWithBodyTracking()
        {
            // Get skeleton data from OVRBody
            var skeleton = ovrBody.GetComponent<OVRSkeleton>();
            if (skeleton == null || skeleton.Bones == null || skeleton.Bones.Count == 0)
            {
                // Fall back to controllers if skeleton not ready
                if (allowControllerFallback)
                    DetectWithControllers();
                return;
            }

            // Track right arm curl
            TrackArmCurl(
                rightArm,
                GetBonePosition(skeleton, OVRSkeleton.BoneId.Body_RightHandWrist),
                GetBonePosition(skeleton, OVRSkeleton.BoneId.Body_RightArmLower),
                GetBonePosition(skeleton, OVRSkeleton.BoneId.Body_RightArmUpper),
                "Right"
            );

            // Track left arm curl
            if (trackBothArms)
            {
                TrackArmCurl(
                    leftArm,
                    GetBonePosition(skeleton, OVRSkeleton.BoneId.Body_LeftHandWrist),
                    GetBonePosition(skeleton, OVRSkeleton.BoneId.Body_LeftArmLower),
                    GetBonePosition(skeleton, OVRSkeleton.BoneId.Body_LeftArmUpper),
                    "Left"
                );
            }
        }

        private Vector3 GetBonePosition(OVRSkeleton skeleton, OVRSkeleton.BoneId boneId)
        {
            foreach (var bone in skeleton.Bones)
            {
                if (bone.Id == boneId)
                    return bone.Transform.position;
            }
            return Vector3.zero;
        }

        private void TrackArmCurl(ArmCurlState arm, Vector3 handPos, Vector3 elbowPos,
                                   Vector3 shoulderPos, string armName)
        {
            if (handPos == Vector3.zero || shoulderPos == Vector3.zero) return;

            // Calculate curl progress based on angle between upper arm and forearm
            Vector3 upperArm = elbowPos - shoulderPos;
            Vector3 forearm = handPos - elbowPos;
            float angle = Vector3.Angle(upperArm, forearm);

            // Full extension ≈ 180°, full curl ≈ 30-40°
            // Map 180° → 0 progress, 40° → 1 progress
            float curlProgress = Mathf.InverseLerp(170f, 40f, angle);
            arm.CurlProgress = curlProgress;

            // Report combined progress for UI
            float combinedProgress = trackBothArms ?
                Mathf.Max(leftArm.CurlProgress, rightArm.CurlProgress) :
                rightArm.CurlProgress;
            ReportProgress(combinedProgress);

            // State machine
            ProcessCurlPhase(arm, curlProgress, armName);
        }

        #endregion

        #region Controller-Based Detection (Fallback)

        private void DetectWithControllers()
        {
            if (cameraRig == null) return;

            // Track right hand
            Vector3 rightHandPos = cameraRig.rightHandAnchor.position;
            float rightCurlProgress = CalculateControllerCurlProgress(rightHandPos);
            rightArm.CurlProgress = rightCurlProgress;
            ProcessCurlPhase(rightArm, rightCurlProgress, "Right");

            // Track left hand
            if (trackBothArms)
            {
                Vector3 leftHandPos = cameraRig.leftHandAnchor.position;
                float leftCurlProgress = CalculateControllerCurlProgress(leftHandPos);
                leftArm.CurlProgress = leftCurlProgress;
                ProcessCurlPhase(leftArm, leftCurlProgress, "Left");
            }

            // Report combined progress
            float combinedProgress = trackBothArms ?
                Mathf.Max(leftArm.CurlProgress, rightArm.CurlProgress) :
                rightArm.CurlProgress;
            ReportProgress(combinedProgress);
        }

        private float CalculateControllerCurlProgress(Vector3 handPos)
        {
            // Estimate curl based on hand height relative to shoulder
            float restHeight = standingShoulderHeight - 0.5f; // hand at side ≈ shoulder - 0.5m
            float curlHeight = standingShoulderHeight;         // hand at shoulder

            float progress = Mathf.InverseLerp(restHeight, curlHeight, handPos.y);
            return Mathf.Clamp01(progress);
        }

        #endregion

        #region Curl Phase State Machine

        private void ProcessCurlPhase(ArmCurlState arm, float curlProgress, string armName)
        {
            switch (arm.CurrentPhase)
            {
                case ArmCurlState.Phase.Rest:
                    // Wait for curl to begin
                    if (curlProgress > curlResetThreshold + 0.1f)
                    {
                        arm.CurrentPhase = ArmCurlState.Phase.CurlingUp;
                        arm.PhaseStartTime = Time.time;
                        arm.PeakCurlProgress = curlProgress;
                    }
                    break;

                case ArmCurlState.Phase.CurlingUp:
                    arm.PeakCurlProgress = Mathf.Max(arm.PeakCurlProgress, curlProgress);

                    // Check if curl reached top
                    if (curlProgress >= curlCompletionThreshold)
                    {
                        arm.CurrentPhase = ArmCurlState.Phase.HoldingTop;
                    }
                    // Check if they gave up (arm going back down without completing)
                    else if (curlProgress < arm.PeakCurlProgress - 0.2f && curlProgress < curlCompletionThreshold * 0.5f)
                    {
                        arm.CurrentPhase = ArmCurlState.Phase.Rest;
                    }
                    break;

                case ArmCurlState.Phase.HoldingTop:
                    // Wait for the curl-down phase to begin
                    if (curlProgress < curlCompletionThreshold - 0.1f)
                    {
                        arm.CurrentPhase = ArmCurlState.Phase.CurlingDown;
                    }
                    break;

                case ArmCurlState.Phase.CurlingDown:
                    // Wait for arm to return to rest position
                    if (curlProgress <= curlResetThreshold)
                    {
                        float repDuration = Time.time - arm.PhaseStartTime;

                        // Validate rep duration
                        if (repDuration >= minRepDuration)
                        {
                            // Calculate quality based on peak curl and duration
                            float quality = Mathf.Clamp01(arm.PeakCurlProgress);
                            CompleteRep(quality);
                        }

                        arm.CurrentPhase = ArmCurlState.Phase.Rest;
                        arm.PeakCurlProgress = 0f;
                    }
                    break;
            }
        }

        #endregion
    }
}
