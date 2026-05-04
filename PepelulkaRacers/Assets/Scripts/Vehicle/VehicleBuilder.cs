using PepelulkaRacers.AI;
using PepelulkaRacers.Core;
using PepelulkaRacers.Race;
using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    public static class VehicleBuilder
    {
        private static readonly Vector3[] WheelOffsets =
        {
            new Vector3(-0.9f, 0.35f, 1.2f),
            new Vector3(0.9f, 0.35f, 1.2f),
            new Vector3(-0.9f, 0.35f, -1.2f),
            new Vector3(0.9f, 0.35f, -1.2f)
        };

        private static readonly VehiclePartType[] WheelPartTypes =
        {
            VehiclePartType.FrontLeftWheel,
            VehiclePartType.FrontRightWheel,
            VehiclePartType.RearLeftWheel,
            VehiclePartType.RearRightWheel
        };

        public static VehicleBuildResult BuildPlayerVehicle(Transform parent, Vector3 worldPosition)
        {
            return BuildVehicle(
                parent: parent,
                worldPosition: worldPosition,
                worldRotation: Quaternion.identity,
                isPlayer: true,
                vehicleName: "PlayerVehicle",
                bodyColor: new Color(0.82f, 0.2f, 0.18f));
        }

        public static VehicleBuildResult BuildBotVehicle(
            Transform parent,
            string vehicleName,
            Color bodyColor,
            Vector3 worldPosition,
            Quaternion worldRotation)
        {
            return BuildVehicle(
                parent: parent,
                worldPosition: worldPosition,
                worldRotation: worldRotation,
                isPlayer: false,
                vehicleName: string.IsNullOrWhiteSpace(vehicleName) ? "BotVehicle" : vehicleName,
                bodyColor: bodyColor);
        }

        private static VehicleBuildResult BuildVehicle(
            Transform parent,
            Vector3 worldPosition,
            Quaternion worldRotation,
            bool isPlayer,
            string vehicleName,
            Color bodyColor)
        {
            var root = new GameObject(vehicleName);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPosition;
            root.transform.rotation = worldRotation;

            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.mass = 1200f;
            rigidbody.linearDamping = 0.04f;
            rigidbody.angularDamping = 1.6f;
            rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rigidbody.centerOfMass = new Vector3(0f, -0.25f, 0f);

            var collisionBody = root.AddComponent<BoxCollider>();
            collisionBody.center = new Vector3(0f, 0.7f, 0f);
            collisionBody.size = new Vector3(1.8f, 0.9f, 3.2f);

            string materialPrefix = BuildMaterialPrefix(vehicleName);

            Material bodyMaterial = GeneratedMaterialLibrary.GetOrCreate($"{materialPrefix}Body", bodyColor);
            PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cube,
                objectName: "Body",
                parent: root.transform,
                localPosition: new Vector3(0f, 0.7f, 0f),
                localScale: new Vector3(1.8f, 0.85f, 3.2f),
                sharedMaterial: bodyMaterial,
                keepDefaultCollider: false);

            GameObject hood = PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cube,
                objectName: "Hood",
                parent: root.transform,
                localPosition: new Vector3(0f, 1.02f, 1.02f),
                localScale: new Vector3(1.55f, 0.18f, 1.1f),
                sharedMaterial: bodyMaterial,
                keepDefaultCollider: false);
            hood.AddComponent<VehiclePart>().Initialize(VehiclePartType.Hood);

            Material bumperMaterial = GeneratedMaterialLibrary.GetOrCreate($"{materialPrefix}Bumper", new Color(0.3f, 0.3f, 0.34f));

            GameObject frontBumper = PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cube,
                objectName: "FrontBumper",
                parent: root.transform,
                localPosition: new Vector3(0f, 0.45f, 1.72f),
                localScale: new Vector3(1.7f, 0.22f, 0.22f),
                sharedMaterial: bumperMaterial,
                keepDefaultCollider: false);
            frontBumper.AddComponent<VehiclePart>().Initialize(VehiclePartType.FrontBumper);

            GameObject rearBumper = PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cube,
                objectName: "RearBumper",
                parent: root.transform,
                localPosition: new Vector3(0f, 0.45f, -1.72f),
                localScale: new Vector3(1.7f, 0.22f, 0.22f),
                sharedMaterial: bumperMaterial,
                keepDefaultCollider: false);
            rearBumper.AddComponent<VehiclePart>().Initialize(VehiclePartType.RearBumper);

            Material wheelMaterial = GeneratedMaterialLibrary.GetOrCreate($"{materialPrefix}Wheel", new Color(0.1f, 0.1f, 0.1f));
            for (int i = 0; i < WheelOffsets.Length; i++)
            {
                GameObject wheel = PrimitiveMeshFactory.CreatePrimitive(
                    primitiveType: PrimitiveType.Cylinder,
                    objectName: $"Wheel_{i}",
                    parent: root.transform,
                    localPosition: WheelOffsets[i],
                    localScale: new Vector3(0.35f, 0.18f, 0.35f),
                    sharedMaterial: wheelMaterial,
                    keepDefaultCollider: false);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                VehiclePart wheelPart = wheel.AddComponent<VehiclePart>();
                wheelPart.Initialize(WheelPartTypes[i]);
            }

            var cameraTargetObject = new GameObject("CameraTarget");
            cameraTargetObject.transform.SetParent(root.transform, false);
            cameraTargetObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            root.AddComponent<RaceParticipant>();
            VehicleDamageController damageController = root.AddComponent<VehicleDamageController>();
            damageController.ConfigureDamageProfile(isPlayer ? 0.52f : 2.1f, playerDamageOnly: !isPlayer);

            PlayerVehicleInput playerInput = null;
            ArcadeVehicleController arcadeController;
            if (isPlayer)
            {
                playerInput = root.AddComponent<PlayerVehicleInput>();
                arcadeController = root.AddComponent<ArcadeVehicleController>();
            }
            else
            {
                arcadeController = root.AddComponent<ArcadeVehicleController>();
                root.AddComponent<AIDriverController>();
            }

            root.AddComponent<VehicleStatusView>();

            return new VehicleBuildResult(
                root: root,
                rigidbody: rigidbody,
                arcadeController: arcadeController,
                playerInput: playerInput,
                cameraTarget: cameraTargetObject.transform);
        }

        private static string BuildMaterialPrefix(string vehicleName)
        {
            string prefix = string.IsNullOrWhiteSpace(vehicleName) ? "Vehicle" : vehicleName.Trim();
            return prefix.Replace(" ", string.Empty);
        }
    }
}
