using System.Collections.Generic;

namespace PepelulkaRacers.Vehicle
{
    public sealed class VehicleDamageState
    {
        private readonly Dictionary<VehiclePartType, float> _healthByPart;
        private readonly HashSet<VehiclePartType> _detachedParts;

        private VehicleDamageState(Dictionary<VehiclePartType, float> defaultHealthByPart)
        {
            _healthByPart = new Dictionary<VehiclePartType, float>(defaultHealthByPart);
            _detachedParts = new HashSet<VehiclePartType>();

            SteeringPull = 0f;
            AccelerationMultiplier = 1f;
            ImpactMultiplier = 1f;
            OverheatPulseMultiplier = 1f;
        }

        public float SteeringPull { get; private set; }

        public float AccelerationMultiplier { get; private set; }

        public float ImpactMultiplier { get; private set; }

        public float OverheatPulseMultiplier { get; private set; }

        public static VehicleDamageState CreateDefault()
        {
            var defaultHealthByPart = new Dictionary<VehiclePartType, float>
            {
                { VehiclePartType.Hood, 120f },
                { VehiclePartType.FrontBumper, 140f },
                { VehiclePartType.RearBumper, 140f },
                { VehiclePartType.FrontLeftWheel, 100f },
                { VehiclePartType.FrontRightWheel, 100f },
                { VehiclePartType.RearLeftWheel, 100f },
                { VehiclePartType.RearRightWheel, 100f }
            };

            return new VehicleDamageState(defaultHealthByPart);
        }

        public void ApplyPartDamage(VehiclePartType part, float damageAmount)
        {
            if (damageAmount <= 0f)
            {
                return;
            }

            if (!_healthByPart.ContainsKey(part))
            {
                return;
            }

            float updatedHealth = _healthByPart[part] - damageAmount;
            if (updatedHealth <= 0f)
            {
                if (IsWheel(part) && HasOtherDetachedWheel(part))
                {
                    updatedHealth = 1f;
                }
                else
                {
                    updatedHealth = 0f;
                    _detachedParts.Add(part);
                }
            }

            _healthByPart[part] = updatedHealth;
            RecalculateModifiers();
        }

        public bool IsDetached(VehiclePartType part)
        {
            return _detachedParts.Contains(part);
        }

        private bool HasOtherDetachedWheel(VehiclePartType excludedPart)
        {
            foreach (VehiclePartType detachedPart in _detachedParts)
            {
                if (detachedPart != excludedPart && IsWheel(detachedPart))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsWheel(VehiclePartType part)
        {
            return part == VehiclePartType.FrontLeftWheel
                || part == VehiclePartType.FrontRightWheel
                || part == VehiclePartType.RearLeftWheel
                || part == VehiclePartType.RearRightWheel;
        }

        private void RecalculateModifiers()
        {
            int detachedWheels = 0;
            int detachedLeftWheels = 0;
            int detachedRightWheels = 0;

            if (IsDetached(VehiclePartType.FrontLeftWheel))
            {
                detachedWheels++;
                detachedLeftWheels++;
            }

            if (IsDetached(VehiclePartType.RearLeftWheel))
            {
                detachedWheels++;
                detachedLeftWheels++;
            }

            if (IsDetached(VehiclePartType.FrontRightWheel))
            {
                detachedWheels++;
                detachedRightWheels++;
            }

            if (IsDetached(VehiclePartType.RearRightWheel))
            {
                detachedWheels++;
                detachedRightWheels++;
            }

            int detachedBumpers = 0;
            if (IsDetached(VehiclePartType.FrontBumper))
            {
                detachedBumpers++;
            }

            if (IsDetached(VehiclePartType.RearBumper))
            {
                detachedBumpers++;
            }

            AccelerationMultiplier = Clamp(1f - (0.25f * detachedWheels), 0.1f, 1f);
            SteeringPull = Clamp((detachedRightWheels - detachedLeftWheels) * 0.35f, -1f, 1f);
            ImpactMultiplier = 1f + (detachedBumpers * 0.35f);
            OverheatPulseMultiplier = IsDetached(VehiclePartType.Hood) ? 0.75f : 1f;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }
    }
}
