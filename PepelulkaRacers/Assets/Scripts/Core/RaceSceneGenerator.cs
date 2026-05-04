using PepelulkaRacers.AI;
using PepelulkaRacers.Environment;
using PepelulkaRacers.Race;
using PepelulkaRacers.UI;
using PepelulkaRacers.Vehicle;
using UnityEngine;

namespace PepelulkaRacers.Core
{
    public sealed class RaceSceneGenerator
    {
        public const string GeneratedRootName = "GeneratedRaceRoot";
        public const string LegacyBootstrapName = "Bootstrap";

        private int checkpointCount = 12;
        private float majorRadius = 48f;
        private float minorRadius = 28f;
        private Vector3 trackCenter = Vector3.zero;
        private int botCount = 5;
        private int destructiblePropCount = 10;
        private int solidObstacleCount = 8;

        private static readonly Color[] BotColors =
        {
            new Color(0.2f, 0.45f, 0.82f),
            new Color(0.82f, 0.68f, 0.2f),
            new Color(0.2f, 0.74f, 0.38f),
            new Color(0.72f, 0.2f, 0.62f),
            new Color(0.86f, 0.4f, 0.2f),
            new Color(0.18f, 0.72f, 0.78f)
        };

        public static GameObject GenerateDefaultScene(bool rebuild = false)
        {
            var generator = new RaceSceneGenerator();
            return generator.GenerateScene(rebuild);
        }

        public static void ClearGeneratedScene()
        {
            DestroySceneObjectByName(GeneratedRootName);
            DestroySceneObjectByName(LegacyBootstrapName);
        }

        public GameObject GenerateScene(bool rebuild = false)
        {
            if (rebuild)
            {
                ClearGeneratedScene();
            }

            return GenerateIfNeeded();
        }

        public GameObject GenerateIfNeeded()
        {
            GameObject generatedRoot = GameObject.Find(GeneratedRootName);
            if (generatedRoot == null)
            {
                generatedRoot = new GameObject(GeneratedRootName);
            }

            if (generatedRoot.GetComponentsInChildren<CheckpointGate>(true).Length == 0)
            {
                BuildTrackBase(generatedRoot.transform);
                BuildCheckpoints(generatedRoot.transform);
            }

            EnsurePlayerVehicleAndCamera(generatedRoot.transform);
            EnsureBotVehicles(generatedRoot.transform);
            EnsureDestructibleProps(generatedRoot.transform);
            EnsureSolidObstacles(generatedRoot.transform);
            EnsureCenterBlocker(generatedRoot.transform);
            EnsureRaceFlow(generatedRoot.transform);
            EnsureHud(generatedRoot.transform);
            return generatedRoot;
        }

        private void BuildTrackBase(Transform parent)
        {
            float safeMajorRadius = Mathf.Max(1f, Mathf.Abs(majorRadius));
            float safeMinorRadius = Mathf.Max(1f, Mathf.Abs(minorRadius));

            float outerMajorRadius = safeMajorRadius + 6f;
            float outerMinorRadius = safeMinorRadius + 6f;
            float infieldMajorRadius = Mathf.Max(1f, safeMajorRadius * 0.6f);
            float infieldMinorRadius = Mathf.Max(1f, safeMinorRadius * 0.6f);

            Material trackMaterial = GeneratedMaterialLibrary.GetOrCreate("TrackAsphalt", new Color(0.18f, 0.18f, 0.18f));
            PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cylinder,
                objectName: "TrackFloor",
                parent: parent,
                localPosition: new Vector3(trackCenter.x, trackCenter.y - 1f, trackCenter.z),
                localScale: new Vector3(outerMajorRadius * 2f, 1f, outerMinorRadius * 2f),
                sharedMaterial: trackMaterial,
                keepDefaultCollider: false);
            CreateTrackSupportCollider(
                parent: parent,
                objectName: "TrackFloorSupport",
                localPosition: new Vector3(trackCenter.x, trackCenter.y - 0.2f, trackCenter.z),
                size: new Vector3(outerMajorRadius * 2f, 0.4f, outerMinorRadius * 2f));

            Material infieldMaterial = GeneratedMaterialLibrary.GetOrCreate("TrackInfield", new Color(0.2f, 0.5f, 0.2f));
            PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cylinder,
                objectName: "TrackInfield",
                parent: parent,
                localPosition: new Vector3(trackCenter.x, trackCenter.y - 0.9f, trackCenter.z),
                localScale: new Vector3(infieldMajorRadius * 2f, 0.9f, infieldMinorRadius * 2f),
                sharedMaterial: infieldMaterial,
                keepDefaultCollider: false);
            CreateTrackSupportCollider(
                parent: parent,
                objectName: "TrackInfieldSupport",
                localPosition: new Vector3(trackCenter.x, trackCenter.y - 0.2f, trackCenter.z),
                size: new Vector3(infieldMajorRadius * 2f, 0.4f, infieldMinorRadius * 2f));
        }

        private void BuildCheckpoints(Transform parent)
        {
            Vector3[] checkpoints = OvalTrackLayout.BuildCheckpointRing(
                count: checkpointCount,
                majorRadius: majorRadius,
                minorRadius: minorRadius,
                center: trackCenter);

            for (int i = 0; i < checkpoints.Length; i++)
            {
                var checkpointObject = new GameObject($"Checkpoint_{i:D2}");
                checkpointObject.transform.SetParent(parent, false);
                checkpointObject.transform.position = checkpoints[i];

                Vector3 toNext = checkpoints[(i + 1) % checkpoints.Length] - checkpoints[i];
                if (toNext.sqrMagnitude > 0.001f)
                {
                    checkpointObject.transform.rotation = Quaternion.LookRotation(toNext.normalized, Vector3.up);
                }

                var gateCollider = checkpointObject.AddComponent<BoxCollider>();
                gateCollider.isTrigger = true;
                float outerMajorRadius = Mathf.Max(1f, Mathf.Abs(majorRadius)) + 6f;
                float outerMinorRadius = Mathf.Max(1f, Mathf.Abs(minorRadius)) + 6f;
                float infieldMajorRadius = Mathf.Max(1f, Mathf.Abs(majorRadius) * 0.6f);
                float infieldMinorRadius = Mathf.Max(1f, Mathf.Abs(minorRadius) * 0.6f);
                float trackBandWidth = Mathf.Max(outerMajorRadius - infieldMajorRadius, outerMinorRadius - infieldMinorRadius) + 4f;
                gateCollider.size = new Vector3(trackBandWidth, 5.5f, 5.5f);

                CheckpointGate checkpointGate = checkpointObject.AddComponent<CheckpointGate>();
                checkpointGate.Initialize(i);
            }
        }

        private void EnsurePlayerVehicleAndCamera(Transform parent)
        {
            Transform existingPlayerVehicle = parent.Find("PlayerVehicle");
            Transform followTarget = null;

            if (existingPlayerVehicle == null)
            {
                VehicleBuildResult playerVehicle = VehicleBuilder.BuildPlayerVehicle(
                    parent: parent,
                    worldPosition: BuildPlayerSpawnPosition());
                followTarget = playerVehicle.CameraTarget;
            }
            else
            {
                Transform existingCameraTarget = existingPlayerVehicle.Find("CameraTarget");
                followTarget = existingCameraTarget != null ? existingCameraTarget : existingPlayerVehicle;
            }

            EnsureFollowCamera(parent, followTarget);
        }

        private void EnsureBotVehicles(Transform parent)
        {
            int safeBotCount = Mathf.Max(0, botCount);
            if (safeBotCount == 0)
            {
                return;
            }

            int existingBotCount = parent.GetComponentsInChildren<AIDriverController>(true).Length;
            for (int i = existingBotCount; i < safeBotCount; i++)
            {
                Vector3 spawnPosition = BuildBotSpawnPosition(i);
                Quaternion spawnRotation = BuildSpawnRotation(spawnPosition);
                Color botColor = BotColors[i % BotColors.Length];

                VehicleBuilder.BuildBotVehicle(
                    parent: parent,
                    vehicleName: $"BotVehicle_{i + 1:D2}",
                    bodyColor: botColor,
                    worldPosition: spawnPosition,
                    worldRotation: spawnRotation);
            }
        }

        private void EnsureDestructibleProps(Transform parent)
        {
            int safePropCount = Mathf.Max(0, destructiblePropCount);
            if (safePropCount == 0)
            {
                return;
            }

            Transform propsRoot = parent.Find("DestructibleProps");
            if (propsRoot == null)
            {
                var propsRootObject = new GameObject("DestructibleProps");
                propsRootObject.transform.SetParent(parent, false);
                propsRoot = propsRootObject.transform;
            }

            int existingPropCount = propsRoot.GetComponentsInChildren<DestructibleProp>(true).Length;
            for (int i = existingPropCount; i < safePropCount; i++)
            {
                float angle = ((i + 1f) / (safePropCount + 1f)) * Mathf.PI * 2f;
                float innerOffset = i % 2 == 0 ? 0.83f : 0.95f;
                float safeMajorRadius = Mathf.Max(1f, Mathf.Abs(majorRadius)) * innerOffset;
                float safeMinorRadius = Mathf.Max(1f, Mathf.Abs(minorRadius)) * innerOffset;
                Vector3 localPosition = trackCenter + new Vector3(Mathf.Cos(angle) * safeMajorRadius, 0.75f, Mathf.Sin(angle) * safeMinorRadius);

                float width = 1.2f + ((i % 3) * 0.2f);
                float height = 1.1f + ((i % 2) * 0.35f);
                float depth = 1.2f + (((i + 1) % 3) * 0.15f);
                Material propMaterial = GeneratedMaterialLibrary.GetOrCreate("DestructibleProp", new Color(0.58f, 0.34f, 0.18f));

                GameObject prop = PrimitiveMeshFactory.CreatePrimitive(
                    primitiveType: PrimitiveType.Cube,
                    objectName: $"DestructibleProp_{i:D2}",
                    parent: propsRoot,
                    localPosition: localPosition,
                    localScale: new Vector3(width, height, depth),
                    sharedMaterial: propMaterial,
                    keepDefaultCollider: true);
                prop.transform.localRotation = Quaternion.Euler(0f, (i * 41f) % 360f, 0f);
                prop.AddComponent<DestructibleProp>();
            }
        }

        private void EnsureSolidObstacles(Transform parent)
        {
            int safeObstacleCount = Mathf.Max(0, solidObstacleCount);
            if (safeObstacleCount == 0)
            {
                return;
            }

            Transform obstaclesRoot = parent.Find("SolidObstacles");
            if (obstaclesRoot == null)
            {
                var obstaclesRootObject = new GameObject("SolidObstacles");
                obstaclesRootObject.transform.SetParent(parent, false);
                obstaclesRoot = obstaclesRootObject.transform;
            }

            int existingObstacleCount = obstaclesRoot.childCount;
            float obstacleMajorRadius = Mathf.Max(6f, Mathf.Abs(majorRadius) * 0.32f);
            float obstacleMinorRadius = Mathf.Max(6f, Mathf.Abs(minorRadius) * 0.32f);
            Material obstacleMaterial = GeneratedMaterialLibrary.GetOrCreate("SolidObstacle", new Color(0.38f, 0.38f, 0.42f));

            for (int i = existingObstacleCount; i < safeObstacleCount; i++)
            {
                float angle = ((i + 0.5f) / safeObstacleCount) * Mathf.PI * 2f;
                Vector3 localPosition = trackCenter + new Vector3(
                    Mathf.Cos(angle) * obstacleMajorRadius,
                    1.15f,
                    Mathf.Sin(angle) * obstacleMinorRadius);

                float width = 2f + ((i % 3) * 0.35f);
                float depth = 1.8f + (((i + 1) % 3) * 0.3f);
                GameObject obstacle = PrimitiveMeshFactory.CreatePrimitive(
                    primitiveType: PrimitiveType.Cube,
                    objectName: $"SolidObstacle_{i:D2}",
                    parent: obstaclesRoot,
                    localPosition: localPosition,
                    localScale: new Vector3(width, 2.3f, depth),
                    sharedMaterial: obstacleMaterial,
                    keepDefaultCollider: true);
                obstacle.transform.localRotation = Quaternion.Euler(0f, (i * 37f) % 360f, 0f);
            }
        }

        private void EnsureCenterBlocker(Transform parent)
        {
            if (parent.Find("CenterBlocker") != null)
            {
                return;
            }

            Material blockerMaterial = GeneratedMaterialLibrary.GetOrCreate("CenterBlocker", new Color(0.42f, 0.26f, 0.16f));
            PrimitiveMeshFactory.CreatePrimitive(
                primitiveType: PrimitiveType.Cylinder,
                objectName: "CenterBlocker",
                parent: parent,
                localPosition: new Vector3(trackCenter.x, trackCenter.y + 1.65f, trackCenter.z),
                localScale: new Vector3(16f, 1.65f, 16f),
                sharedMaterial: blockerMaterial,
                keepDefaultCollider: true);
        }

        private static void EnsureRaceFlow(Transform parent)
        {
            RaceManager raceManager = parent.GetComponentInChildren<RaceManager>(true);
            if (raceManager == null)
            {
                var managerObject = new GameObject("RaceManager");
                managerObject.transform.SetParent(parent, false);
                raceManager = managerObject.AddComponent<RaceManager>();
            }

            CheckpointGate[] checkpointGates = parent.GetComponentsInChildren<CheckpointGate>(true);
            raceManager.SetCheckpointGates(checkpointGates);

            Transform playerVehicle = parent.Find("PlayerVehicle");
            RaceParticipant[] participants = parent.GetComponentsInChildren<RaceParticipant>(true);
            for (int i = 0; i < participants.Length; i++)
            {
                RaceParticipant participant = participants[i];
                bool isPlayer = playerVehicle != null && participant != null && participant.transform == playerVehicle;
                raceManager.RegisterParticipant(participant, isPlayer);
            }
        }

        private static void EnsureHud(Transform parent)
        {
            Transform existingHud = parent.Find("RaceHud");
            GameObject hudObject = existingHud != null ? existingHud.gameObject : new GameObject("RaceHud");
            if (existingHud == null)
            {
                hudObject.transform.SetParent(parent, false);
            }

            if (hudObject.GetComponent<HudMessageFeed>() == null)
            {
                hudObject.AddComponent<HudMessageFeed>();
            }

            if (hudObject.GetComponent<RaceHudController>() == null)
            {
                hudObject.AddComponent<RaceHudController>();
            }
        }

        private Vector3 BuildPlayerSpawnPosition()
        {
            BuildStartingGrid(out Vector3 playerSpawnPosition, out _, out _);
            return playerSpawnPosition;
        }

        private Vector3 BuildBotSpawnPosition(int botIndex)
        {
            int row = botIndex / 2;
            float laneOffset = botIndex % 2 == 0 ? -2.8f : 2.8f;
            float rearOffset = (row + 1) * 5.6f;

            BuildStartingGrid(out Vector3 playerSpawnPosition, out Vector3 approachDirection, out Vector3 lateralDirection);
            return playerSpawnPosition - (approachDirection * rearOffset) + (lateralDirection * laneOffset);
        }

        private Quaternion BuildSpawnRotation(Vector3 spawnPosition)
        {
            BuildStartingGrid(out _, out Vector3 approachDirection, out _);
            Vector3 forward = approachDirection;
            if (forward.sqrMagnitude < 0.001f)
            {
                return Quaternion.identity;
            }

            return Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        private void BuildStartingGrid(out Vector3 playerSpawnPosition, out Vector3 approachDirection, out Vector3 lateralDirection)
        {
            int safeCheckpointCount = Mathf.Max(3, checkpointCount);
            Vector3[] checkpoints = OvalTrackLayout.BuildCheckpointRing(
                count: safeCheckpointCount,
                majorRadius: majorRadius,
                minorRadius: minorRadius,
                center: trackCenter);

            Vector3 startCheckpoint = checkpoints[0];
            Vector3 previousCheckpoint = checkpoints[checkpoints.Length - 1];
            approachDirection = startCheckpoint - previousCheckpoint;
            approachDirection.y = 0f;
            if (approachDirection.sqrMagnitude < 0.001f)
            {
                approachDirection = Vector3.forward;
            }
            else
            {
                approachDirection.Normalize();
            }

            lateralDirection = Vector3.Cross(Vector3.up, approachDirection).normalized;
            if (lateralDirection.sqrMagnitude < 0.001f)
            {
                lateralDirection = Vector3.right;
            }

            playerSpawnPosition = startCheckpoint - (approachDirection * 8.5f) + (Vector3.up * 0.5f);
        }

        private static void EnsureFollowCamera(Transform parent, Transform target)
        {
            Transform existingRig = parent.Find("PlayerFollowCamera");
            GameObject rigObject = existingRig != null ? existingRig.gameObject : new GameObject("PlayerFollowCamera");
            if (existingRig == null)
            {
                rigObject.transform.SetParent(parent, false);
            }

            Camera camera = rigObject.GetComponent<Camera>();
            if (camera == null)
            {
                camera = rigObject.AddComponent<Camera>();
            }

            camera.tag = "MainCamera";

            if (rigObject.GetComponent<AudioListener>() == null)
            {
                rigObject.AddComponent<AudioListener>();
            }

            FollowCameraController followController = rigObject.GetComponent<FollowCameraController>();
            if (followController == null)
            {
                followController = rigObject.AddComponent<FollowCameraController>();
            }

            followController.SetTarget(target);

            if (target == null)
            {
                return;
            }

            rigObject.transform.position = target.TransformPoint(new Vector3(0f, 3.4f, -7f));
            rigObject.transform.LookAt(target.position + (Vector3.up * 1.2f));
        }

        private static void CreateTrackSupportCollider(Transform parent, string objectName, Vector3 localPosition, Vector3 size)
        {
            var supportObject = new GameObject(objectName);
            supportObject.transform.SetParent(parent, false);
            supportObject.transform.localPosition = localPosition;

            BoxCollider supportCollider = supportObject.AddComponent<BoxCollider>();
            supportCollider.size = size;
        }

        private static void DestroySceneObjectByName(string objectName)
        {
            GameObject sceneObject = GameObject.Find(objectName);
            if (sceneObject != null)
            {
                Object.DestroyImmediate(sceneObject);
            }
        }
    }
}
