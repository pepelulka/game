using System;

namespace PepelulkaRacers.Vehicle
{
    public sealed class VehicleNitroState
    {
        public VehicleNitroState(float maxCharge, float activationThreshold)
        {
            if (maxCharge <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxCharge), "Max charge must be greater than zero.");
            }

            if (activationThreshold <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(activationThreshold), "Activation threshold must be greater than zero.");
            }

            MaxCharge = maxCharge;
            ActivationThreshold = activationThreshold > maxCharge ? maxCharge : activationThreshold;
            CurrentCharge = 0f;
        }

        public float MaxCharge { get; }

        public float ActivationThreshold { get; }

        public float CurrentCharge { get; private set; }

        public bool IsReady
        {
            get { return CurrentCharge >= ActivationThreshold; }
        }

        public void AddCharge(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            CurrentCharge = Clamp(CurrentCharge + amount, 0f, MaxCharge);
        }

        public bool TrySpend(float amount)
        {
            if (amount <= 0f)
            {
                return false;
            }

            if (CurrentCharge < amount)
            {
                return false;
            }

            CurrentCharge -= amount;
            if (CurrentCharge < 0f)
            {
                CurrentCharge = 0f;
            }

            return true;
        }

        public bool TrySpend()
        {
            return TrySpend(ActivationThreshold);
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
