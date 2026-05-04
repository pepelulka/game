using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    public readonly struct VehicleBuildResult
    {
        public VehicleBuildResult(
            GameObject root,
            Rigidbody rigidbody,
            ArcadeVehicleController arcadeController,
            PlayerVehicleInput playerInput,
            Transform cameraTarget)
        {
            Root = root;
            Rigidbody = rigidbody;
            ArcadeController = arcadeController;
            PlayerInput = playerInput;
            CameraTarget = cameraTarget;
        }

        public GameObject Root { get; }
        public Rigidbody Rigidbody { get; }
        public ArcadeVehicleController ArcadeController { get; }
        public PlayerVehicleInput PlayerInput { get; }
        public Transform CameraTarget { get; }
    }
}
