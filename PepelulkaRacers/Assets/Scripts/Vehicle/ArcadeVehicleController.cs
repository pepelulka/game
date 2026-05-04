using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ArcadeVehicleController : MonoBehaviour
    {
        [SerializeField] private float acceleration = 24f;
        [SerializeField] private float brakingAcceleration = 26f;
        [SerializeField] private float maxForwardSpeed = 22f;
        [SerializeField] private float steerDegreesPerSecond = 95f;
        [SerializeField] private float lateralDamping = 7f;
        [SerializeField] private float handbrakeLateralDamping = 1.5f;
        [SerializeField] private float nitroMaxCharge = 100f;
        [SerializeField] private float nitroActivationThreshold = 20f;
        [SerializeField] private float nitroVelocityBoost = 8.5f;
        [SerializeField] private float hoodOverheatFrequency = 1.8f;
        [SerializeField] private float steeringPullStrength = 1f;

        private Rigidbody cachedRigidbody;
        private PlayerVehicleInput playerInput;
        private VehicleInputState overrideInputState;
        private VehicleDamageState damageState;
        private VehicleNitroState nitroState;
        private bool hasOverrideInput;
        private bool nitroPressedLastFrame;

        public VehicleDamageState DamageState => damageState;

        public VehicleNitroState NitroState => nitroState;

        public float CurrentNitroCharge => nitroState != null ? nitroState.CurrentCharge : 0f;

        public float MaxNitroCharge => nitroState != null ? nitroState.MaxCharge : 0f;

        public void BindDamageState(VehicleDamageState state)
        {
            if (state != null)
            {
                damageState = state;
            }
        }

        public void AddNitroCharge(float amount)
        {
            if (nitroState != null)
            {
                nitroState.AddCharge(amount);
            }
        }

        public void ApplyAiInput(VehicleInputState inputState)
        {
            overrideInputState = inputState;
            hasOverrideInput = true;
        }

        public void ClearOverrideInput()
        {
            hasOverrideInput = false;
        }

        private void Awake()
        {
            cachedRigidbody = GetComponent<Rigidbody>();
            playerInput = GetComponent<PlayerVehicleInput>();

            float safeMaxCharge = Mathf.Max(1f, nitroMaxCharge);
            float safeThreshold = Mathf.Clamp(nitroActivationThreshold, 0.01f, safeMaxCharge);
            nitroState = new VehicleNitroState(safeMaxCharge, safeThreshold);

            VehicleDamageController damageController = GetComponent<VehicleDamageController>();
            damageState = damageController != null ? damageController.DamageState : VehicleDamageState.CreateDefault();
        }

        private void FixedUpdate()
        {
            VehicleInputState inputState = hasOverrideInput
                ? overrideInputState
                : (playerInput != null ? playerInput.ReadInputState() : default);

            TryApplyNitroBoost(inputState);
            ApplyDriveForces(inputState);
            ApplySteering(inputState);
            ApplyLateralDamping(inputState);
        }

        private void ApplyDriveForces(VehicleInputState inputState)
        {
            float forwardSpeed = Vector3.Dot(cachedRigidbody.linearVelocity, transform.forward);
            float accelerationMultiplier = damageState != null ? damageState.AccelerationMultiplier : 1f;
            float overheatPhase = Mathf.Repeat(Time.fixedTime * hoodOverheatFrequency, 1f);
            float engineOutputMultiplier = EvaluateEngineOutputMultiplier(damageState, overheatPhase);

            float effectiveAcceleration = acceleration * accelerationMultiplier * engineOutputMultiplier;
            if (inputState.Throttle > 0f && forwardSpeed < maxForwardSpeed && effectiveAcceleration > 0f)
            {
                cachedRigidbody.AddForce(transform.forward * (inputState.Throttle * effectiveAcceleration), ForceMode.Acceleration);
            }

            if (inputState.Brake > 0f)
            {
                cachedRigidbody.AddForce(-transform.forward * (inputState.Brake * brakingAcceleration), ForceMode.Acceleration);
            }
        }

        private void ApplySteering(VehicleInputState inputState)
        {
            float steeringInput = inputState.Steering;
            if (damageState != null)
            {
                steeringInput += damageState.SteeringPull * steeringPullStrength;
            }

            steeringInput = Mathf.Clamp(steeringInput, -1f, 1f);
            if (Mathf.Abs(steeringInput) < 0.001f)
            {
                return;
            }

            float forwardSpeed = Mathf.Abs(Vector3.Dot(cachedRigidbody.linearVelocity, transform.forward));
            float speedScale = Mathf.Clamp01(forwardSpeed / Mathf.Max(0.01f, maxForwardSpeed));
            float steerStepDegrees = steeringInput * steerDegreesPerSecond * speedScale * Time.fixedDeltaTime;
            Quaternion nextRotation = cachedRigidbody.rotation * Quaternion.Euler(0f, steerStepDegrees, 0f);
            cachedRigidbody.MoveRotation(nextRotation);
        }

        private void ApplyLateralDamping(VehicleInputState inputState)
        {
            Vector3 localVelocity = transform.InverseTransformDirection(cachedRigidbody.linearVelocity);
            float damping = inputState.HandbrakePressed ? handbrakeLateralDamping : lateralDamping;
            localVelocity.x = Mathf.Lerp(localVelocity.x, 0f, damping * Time.fixedDeltaTime);
            cachedRigidbody.linearVelocity = transform.TransformDirection(localVelocity);
        }

        private void TryApplyNitroBoost(VehicleInputState inputState)
        {
            bool nitroPressedNow = inputState.NitroPressed;
            if (!nitroPressedNow || nitroPressedLastFrame || nitroState == null)
            {
                nitroPressedLastFrame = nitroPressedNow;
                return;
            }

            nitroPressedLastFrame = true;
            if (nitroState.TrySpend())
            {
                cachedRigidbody.AddForce(transform.forward * nitroVelocityBoost, ForceMode.VelocityChange);
            }
        }

        public static float EvaluateEngineOutputMultiplier(VehicleDamageState state, float overheatPhase)
        {
            if (state == null)
            {
                return 1f;
            }

            float normalizedPhase = Mathf.Clamp01(overheatPhase);
            float dipPulse = Mathf.Sin(normalizedPhase * Mathf.PI);
            return Mathf.Lerp(1f, state.OverheatPulseMultiplier, dipPulse);
        }
    }
}
