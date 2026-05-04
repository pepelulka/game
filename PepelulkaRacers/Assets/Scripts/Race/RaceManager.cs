using System;
using System.Collections.Generic;
using PepelulkaRacers.Vehicle;
using UnityEngine;

namespace PepelulkaRacers.Race
{
    [DisallowMultipleComponent]
    public sealed class RaceManager : MonoBehaviour
    {
        [SerializeField] private int totalLaps = 3;
        [SerializeField] private float countdownStartSeconds = 3f;
        [SerializeField] private float goDurationSeconds = 1f;
        [SerializeField] private bool isRaceFinished;

        private readonly List<RaceParticipant> participants = new List<RaceParticipant>();
        private RacerProgressSnapshot[] currentStandings = Array.Empty<RacerProgressSnapshot>();
        private CheckpointGate[] checkpointGates = Array.Empty<CheckpointGate>();

        private RaceCountdownState countdown;
        private RaceParticipant playerParticipant;
        private ArcadeVehicleController playerController;

        public int TotalLaps
        {
            get
            {
                EnsureInitialized();
                return totalLaps;
            }
        }

        public string CountdownText
        {
            get
            {
                EnsureInitialized();
                return countdown.DisplayText;
            }
        }

        public bool IsCountdownActive
        {
            get
            {
                EnsureInitialized();
                return !countdown.IsFinished;
            }
        }

        public bool IsRaceActive => !IsControlLocked;

        public bool IsControlLocked => IsCountdownActive || isRaceFinished;

        public bool IsRaceFinished => isRaceFinished;

        public RaceParticipant PlayerParticipant => playerParticipant;

        public int PlayerCompletedLapCount
        {
            get
            {
                EnsureInitialized();
                return playerParticipant != null ? playerParticipant.CurrentLap : 0;
            }
        }

        public int PlayerDisplayLap
        {
            get
            {
                EnsureInitialized();
                return Mathf.Clamp(PlayerCompletedLapCount + 1, 1, totalLaps);
            }
        }

        public int PlayerPlace
        {
            get
            {
                EnsureInitialized();
                return ResolvePlayerPlace();
            }
        }

        public int ParticipantCount
        {
            get
            {
                EnsureInitialized();
                return currentStandings.Length;
            }
        }

        public string ResultText
        {
            get
            {
                EnsureInitialized();
                if (!isRaceFinished)
                {
                    return string.Empty;
                }

                int playerPlace = ResolvePlayerPlace();
                int safeParticipantCount = Mathf.Max(1, currentStandings.Length);
                if (playerPlace <= 0)
                {
                    return "Finished";
                }

                return $"Finished P{playerPlace}/{safeParticipantCount}";
            }
        }

        public IReadOnlyList<RacerProgressSnapshot> CurrentStandings
        {
            get
            {
                EnsureInitialized();
                return currentStandings;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            RestoreSceneBindingsIfNeeded();
            PrimeParticipantsAtStartingGate();
            ApplyControlGate();
        }

        private void EnsureInitialized()
        {
            if (countdown != null)
            {
                return;
            }

            totalLaps = Mathf.Max(1, totalLaps);
            countdownStartSeconds = Mathf.Max(0f, countdownStartSeconds);
            goDurationSeconds = Mathf.Max(0f, goDurationSeconds);
            countdown = new RaceCountdownState(countdownStartSeconds, goDurationSeconds);
            RefreshStandings();
        }

        private void Update()
        {
            EnsureInitialized();
            RestoreSceneBindingsIfNeeded();
            PrimeParticipantsAtStartingGate();
            countdown.Tick(Time.deltaTime);

            UpdateParticipantProgress();
            RefreshStandings();
            ApplyControlGate();
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.ClearOverrideInput();
            }
        }

        public void SetCheckpointGates(CheckpointGate[] gates)
        {
            EnsureInitialized();

            if (gates == null || gates.Length == 0)
            {
                checkpointGates = Array.Empty<CheckpointGate>();
            }
            else
            {
                checkpointGates = (CheckpointGate[])gates.Clone();
                Array.Sort(checkpointGates, static (a, b) => a.CheckpointIndex.CompareTo(b.CheckpointIndex));
            }

            for (int i = 0; i < checkpointGates.Length; i++)
            {
                if (checkpointGates[i] != null)
                {
                    checkpointGates[i].BindRaceManager(this);
                }
            }

            ReinitializeParticipants();
        }

        public void RegisterParticipant(RaceParticipant participant, bool isPlayer)
        {
            EnsureInitialized();

            if (participant == null)
            {
                return;
            }

            if (!participants.Contains(participant))
            {
                participants.Add(participant);
            }

            InitializeParticipant(participant);

            if (isPlayer)
            {
                playerParticipant = participant;
                playerController = participant.GetComponent<ArcadeVehicleController>();
            }

            RefreshStandings();
            ApplyControlGate();
        }

        public void HandleCheckpointTrigger(CheckpointGate gate, Collider other)
        {
            EnsureInitialized();

            if (gate == null || other == null || IsControlLocked)
            {
                return;
            }

            RaceParticipant participant = other.GetComponentInParent<RaceParticipant>();
            if (participant == null || !participants.Contains(participant))
            {
                return;
            }

            if (!participant.TryAdvanceCheckpoint(gate.CheckpointIndex))
            {
                return;
            }

            participant.SetSegmentProgress(0f);
            if (participant == playerParticipant && participant.IsFinished)
            {
                isRaceFinished = true;
            }

            RefreshStandings();
            ApplyControlGate();
        }

        private void ReinitializeParticipants()
        {
            for (int i = 0; i < participants.Count; i++)
            {
                if (participants[i] == null)
                {
                    continue;
                }

                InitializeParticipant(participants[i]);
            }

            RefreshStandings();
        }

        private void InitializeParticipant(RaceParticipant participant)
        {
            string participantId = participant.RacerId;
            if (string.IsNullOrWhiteSpace(participantId))
            {
                participantId = participant.gameObject.name;
            }

            int checkpointCount = Mathf.Max(1, checkpointGates.Length);
            participant.Initialize(participantId, totalLaps, checkpointCount);
        }

        private void RestoreSceneBindingsIfNeeded()
        {
            Transform searchRoot = transform.parent != null ? transform.parent : transform;

            if (checkpointGates.Length == 0)
            {
                CheckpointGate[] discoveredGates = searchRoot.GetComponentsInChildren<CheckpointGate>(true);
                if (discoveredGates.Length > 0)
                {
                    SetCheckpointGates(discoveredGates);
                }
            }

            if (participants.Count == 0 || playerParticipant == null)
            {
                RebuildParticipantsFromHierarchy(searchRoot);
            }
        }

        private void RebuildParticipantsFromHierarchy(Transform searchRoot)
        {
            RaceParticipant[] discoveredParticipants = searchRoot.GetComponentsInChildren<RaceParticipant>(true);
            if (discoveredParticipants.Length == 0)
            {
                return;
            }

            participants.Clear();
            playerParticipant = null;
            playerController = null;

            Transform explicitPlayer = searchRoot.Find("PlayerVehicle");
            for (int i = 0; i < discoveredParticipants.Length; i++)
            {
                RaceParticipant participant = discoveredParticipants[i];
                bool isPlayer = explicitPlayer != null
                    ? participant.transform == explicitPlayer
                    : participant.GetComponent<PlayerVehicleInput>() != null;

                RegisterParticipant(participant, isPlayer);
            }
        }

        private void UpdateParticipantProgress()
        {
            if (checkpointGates.Length < 2)
            {
                return;
            }

            for (int i = 0; i < participants.Count; i++)
            {
                RaceParticipant participant = participants[i];
                if (participant == null || participant.IsFinished)
                {
                    continue;
                }

                int previousCheckpointIndex = participant.LastCheckpointIndex;
                int nextCheckpointIndex = participant.NextCheckpointIndex;
                if (previousCheckpointIndex < 0 && nextCheckpointIndex == 0)
                {
                    previousCheckpointIndex = checkpointGates.Length - 1;
                }

                if (previousCheckpointIndex < 0
                    || previousCheckpointIndex >= checkpointGates.Length
                    || nextCheckpointIndex < 0
                    || nextCheckpointIndex >= checkpointGates.Length)
                {
                    participant.SetSegmentProgress(0f);
                    continue;
                }

                CheckpointGate previousGate = checkpointGates[previousCheckpointIndex];
                CheckpointGate nextGate = checkpointGates[nextCheckpointIndex];
                if (previousGate == null || nextGate == null)
                {
                    participant.SetSegmentProgress(0f);
                    continue;
                }

                Vector3 previousPosition = previousGate.transform.position;
                Vector3 nextPosition = nextGate.transform.position;
                Vector3 segment = nextPosition - previousPosition;
                float segmentLengthSquared = segment.sqrMagnitude;
                if (segmentLengthSquared < 0.0001f)
                {
                    participant.SetSegmentProgress(0f);
                    continue;
                }

                float projected = Vector3.Dot(participant.transform.position - previousPosition, segment) / segmentLengthSquared;
                participant.SetSegmentProgress(projected);
            }
        }

        private void PrimeParticipantsAtStartingGate()
        {
            if (countdown == null || countdown.IsFinished || checkpointGates.Length == 0)
            {
                return;
            }

            CheckpointGate startingGate = checkpointGates[0];
            if (startingGate == null)
            {
                return;
            }

            bool changed = false;
            for (int i = 0; i < participants.Count; i++)
            {
                RaceParticipant participant = participants[i];
                if (participant == null || participant.IsFinished)
                {
                    continue;
                }

                if (participant.CurrentLap != 0 || participant.NextCheckpointIndex != 0)
                {
                    continue;
                }

                if (!startingGate.ContainsWorldPoint(participant.transform.position))
                {
                    continue;
                }

                if (!participant.TryAdvanceCheckpoint(0))
                {
                    continue;
                }

                participant.SetSegmentProgress(0f);
                changed = true;
            }

            if (changed)
            {
                RefreshStandings();
            }
        }

        private void RefreshStandings()
        {
            participants.RemoveAll(static participant => participant == null);

            if (participants.Count == 0)
            {
                currentStandings = Array.Empty<RacerProgressSnapshot>();
                return;
            }

            var snapshots = new RacerProgressSnapshot[participants.Count];
            for (int i = 0; i < participants.Count; i++)
            {
                snapshots[i] = participants[i].CreateSnapshot();
            }

            currentStandings = RaceStandingsCalculator.Sort(snapshots);
        }

        private void ApplyControlGate()
        {
            if (playerController == null)
            {
                return;
            }

            if (IsControlLocked)
            {
                playerController.ApplyAiInput(default);
                return;
            }

            playerController.ClearOverrideInput();
        }

        private int ResolvePlayerPlace()
        {
            if (playerParticipant == null || currentStandings == null || currentStandings.Length == 0)
            {
                return 0;
            }

            string playerId = playerParticipant.RacerId;
            if (string.IsNullOrWhiteSpace(playerId))
            {
                playerId = playerParticipant.gameObject.name;
            }

            for (int i = 0; i < currentStandings.Length; i++)
            {
                if (string.Equals(currentStandings[i].RacerId, playerId, StringComparison.Ordinal))
                {
                    return i + 1;
                }
            }

            return 0;
        }
    }
}
