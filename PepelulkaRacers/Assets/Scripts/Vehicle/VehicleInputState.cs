namespace PepelulkaRacers.Vehicle
{
    public readonly struct VehicleInputState
    {
        public VehicleInputState(float throttle, float steering, float brake, bool nitroPressed, bool handbrakePressed)
        {
            Throttle = throttle;
            Steering = steering;
            Brake = brake;
            NitroPressed = nitroPressed;
            HandbrakePressed = handbrakePressed;
        }

        public float Throttle { get; }
        public float Steering { get; }
        public float Brake { get; }
        public bool NitroPressed { get; }
        public bool HandbrakePressed { get; }
    }
}
