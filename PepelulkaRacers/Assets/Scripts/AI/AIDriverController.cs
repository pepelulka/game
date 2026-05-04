using System;
using PepelulkaRacers.Race;
using PepelulkaRacers.Vehicle;
using UnityEngine;

namespace PepelulkaRacers.AI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ArcadeVehicleController))]
    [RequireComponent(typeof(RaceParticipant))]
    public sealed class AIDriverController : MonoBehaviour
    {
        [SerializeField] private float steeringGain = 1.8f;
        [SerializeField] private float brakeAlignmentThreshold = 0.15f;
        [SerializeField] private float speedForBraking = 13f;
        [SerializeField] private float maxThrottleWhenTurning = 0.55f;
        [SerializeField] private float checkpointRefreshInterval = 1f;

        private ArcadeVehicleController vehicleController;
        private RaceParticipant raceParticipant;
        private Rigidbody vehicleRigidbody;
        private RaceManager raceManager;
        private CheckpointGate[] checkpoints = Array.Empty<CheckpointGate>();
        private float checkpointRefreshTimer;

        private void Awake()
        {
            vehicleController = GetComponent<ArcadeVehicleController>();
            raceParticipant = GetComponent<RaceParticipant>();
            vehicleRigidbody = GetComponent<Rigidbody>();
            RefreshCheckpointCache();
        }

        private void FixedUpdate()
        {
            if (vehicleController == null || raceParticipant == null)
            {
                return;
            }

            if (raceParticipant.IsFinished)
            {
                vehicleController.ApplyAiInput(default);
                return;
            }

            if (raceManager == null)
            {
                raceManager = FindAnyObjectByType<RaceManager>();
            }

            if (raceManager != null && raceManager.IsControlLocked)
            {
                vehicleController.ApplyAiInput(default);
                return;
            }

            checkpointRefreshTimer -= Time.fixedDeltaTime;
            if (checkpoints.Length == 0 || checkpointRefreshTimer <= 0f)
            {
                RefreshCheckpointCache();
            }

            if (checkpoints.Length == 0)
            {
                vehicleController.ApplyAiInput(default);
                return;
            }

            int checkpointIndex = Mathf.Clamp(raceParticipant.NextCheckpointIndex, 0, checkpoints.Length - 1);
            CheckpointGate targetGate = checkpoints[checkpointIndex];
            if (targetGate == null)
            {
                vehicleController.ApplyAiInput(default);
                return;
            }

            Vector3 toTarget = targetGate.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.01f)
            {
                vehicleController.ApplyAiInput(new VehicleInputState(1f, 0f, 0f, false, false));
                return;
            }

            Vector3 targetDirection = toTarget.normalized;
            Vector3 localTargetDirection = transform.InverseTransformDirection(targetDirection);
            float steering = Mathf.Clamp(localTargetDirection.x * steeringGain, -1f, 1f);

            float forwardAlignment = Vector3.Dot(transform.forward, targetDirection);
            float speed = vehicleRigidbody != null ? vehicleRigidbody.linearVelocity.magnitude : 0f;
            bool shouldBrake = forwardAlignment < brakeAlignmentThreshold && speed > speedForBraking;

            float throttle = shouldBrake
                ? 0f
                : Mathf.Lerp(1f, maxThrottleWhenTurning, Mathf.Abs(steering));
            float brake = shouldBrake ? 0.65f : 0f;

            vehicleController.ApplyAiInput(new VehicleInputState(throttle, steering, brake, false, false));
        }

        private void OnDisable()
        {
            if (vehicleController != null)
            {
                vehicleController.ClearOverrideInput();
            }
        }

        private void RefreshCheckpointCache()
        {
            checkpoints = FindObjectsByType<CheckpointGate>(FindObjectsInactive.Exclude);
            Array.Sort(checkpoints, static (a, b) => a.CheckpointIndex.CompareTo(b.CheckpointIndex));
            checkpointRefreshTimer = Mathf.Max(0.1f, checkpointRefreshInterval);
        }
    }
}
