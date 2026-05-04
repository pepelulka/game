using System;
using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class VehicleStatusView : MonoBehaviour
    {
        private ArcadeVehicleController arcadeController;
        private VehicleDamageController damageController;
        private bool wasHoodDetached;
        private bool wasFrontBumperDetached;
        private bool wasRearBumperDetached;
        private int detachedWheelCount;
        private bool wasNitroReady;

        public float NitroCharge => arcadeController != null ? arcadeController.CurrentNitroCharge : 0f;

        public float NitroMaxCharge => arcadeController != null ? arcadeController.MaxNitroCharge : 0f;

        public bool IsNitroReady => arcadeController != null && arcadeController.NitroState != null && arcadeController.NitroState.IsReady;

        public event Action<string> StatusMessageRaised;

        public float ImpactMultiplier
        {
            get
            {
                if (damageController == null || damageController.DamageState == null)
                {
                    return 1f;
                }

                return damageController.DamageState.ImpactMultiplier;
            }
        }

        private void Awake()
        {
            arcadeController = GetComponent<ArcadeVehicleController>();
            damageController = GetComponent<VehicleDamageController>();
            CaptureInitialState();
        }

        private void Update()
        {
            PublishDamageStatusMessages();
            PublishNitroStatusMessages();
        }

        private void CaptureInitialState()
        {
            VehicleDamageState damageState = damageController != null ? damageController.DamageState : null;
            wasHoodDetached = damageState != null && damageState.IsDetached(VehiclePartType.Hood);
            wasFrontBumperDetached = damageState != null && damageState.IsDetached(VehiclePartType.FrontBumper);
            wasRearBumperDetached = damageState != null && damageState.IsDetached(VehiclePartType.RearBumper);
            detachedWheelCount = CountDetachedWheels(damageState);
            wasNitroReady = IsNitroReady;
        }

        private void PublishDamageStatusMessages()
        {
            VehicleDamageState damageState = damageController != null ? damageController.DamageState : null;
            if (damageState == null)
            {
                return;
            }

            bool isHoodDetached = damageState.IsDetached(VehiclePartType.Hood);
            bool isFrontBumperDetached = damageState.IsDetached(VehiclePartType.FrontBumper);
            bool isRearBumperDetached = damageState.IsDetached(VehiclePartType.RearBumper);
            int currentDetachedWheelCount = CountDetachedWheels(damageState);

            if (!wasHoodDetached && isHoodDetached)
            {
                RaiseStatusMessage("Hood lost");
            }

            if (!wasFrontBumperDetached && isFrontBumperDetached)
            {
                RaiseStatusMessage("Front bumper lost");
            }

            if (!wasRearBumperDetached && isRearBumperDetached)
            {
                RaiseStatusMessage("Rear bumper lost");
            }

            if (currentDetachedWheelCount > detachedWheelCount)
            {
                int lostWheels = currentDetachedWheelCount - detachedWheelCount;
                RaiseStatusMessage(lostWheels > 1 ? "Wheels lost" : "Wheel lost");
            }

            wasHoodDetached = isHoodDetached;
            wasFrontBumperDetached = isFrontBumperDetached;
            wasRearBumperDetached = isRearBumperDetached;
            detachedWheelCount = currentDetachedWheelCount;
        }

        private void PublishNitroStatusMessages()
        {
            bool isNitroReady = IsNitroReady;
            if (!wasNitroReady && isNitroReady)
            {
                RaiseStatusMessage("Nitro ready");
            }

            wasNitroReady = isNitroReady;
        }

        private void RaiseStatusMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            StatusMessageRaised?.Invoke(message);
        }

        private static int CountDetachedWheels(VehicleDamageState damageState)
        {
            if (damageState == null)
            {
                return 0;
            }

            int wheelCount = 0;
            if (damageState.IsDetached(VehiclePartType.FrontLeftWheel))
            {
                wheelCount++;
            }

            if (damageState.IsDetached(VehiclePartType.FrontRightWheel))
            {
                wheelCount++;
            }

            if (damageState.IsDetached(VehiclePartType.RearLeftWheel))
            {
                wheelCount++;
            }

            if (damageState.IsDetached(VehiclePartType.RearRightWheel))
            {
                wheelCount++;
            }

            return wheelCount;
        }
    }
}
