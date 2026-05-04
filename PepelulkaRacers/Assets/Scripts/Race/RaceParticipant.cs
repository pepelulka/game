using UnityEngine;

namespace PepelulkaRacers.Race
{
    [DisallowMultipleComponent]
    public sealed class RaceParticipant : MonoBehaviour
    {
        [SerializeField] private string racerId = string.Empty;
        [SerializeField] private int totalLaps = 1;
        [SerializeField] private int checkpointCount = 1;
        [SerializeField] private int currentLap;
        [SerializeField] private int nextCheckpointIndex;
        [SerializeField] private bool isFinished;
        [SerializeField] private float segmentProgress;

        public string RacerId => racerId;

        public int CurrentLap => currentLap;

        public int NextCheckpointIndex => nextCheckpointIndex;

        public bool IsFinished => isFinished;

        public int CompletedCheckpointCount => (currentLap * checkpointCount) + nextCheckpointIndex;

        public int LastCheckpointIndex
        {
            get
            {
                if (checkpointCount <= 0)
                {
                    return -1;
                }

                if (currentLap == 0 && nextCheckpointIndex == 0)
                {
                    return -1;
                }

                return nextCheckpointIndex == 0 ? checkpointCount - 1 : nextCheckpointIndex - 1;
            }
        }

        private void Awake()
        {
            if (string.IsNullOrWhiteSpace(racerId))
            {
                racerId = gameObject.name;
            }
        }

        public void Initialize(string id, int totalLaps, int checkpointCount)
        {
            racerId = string.IsNullOrWhiteSpace(id) ? gameObject.name : id;
            this.totalLaps = Mathf.Max(1, totalLaps);
            this.checkpointCount = Mathf.Max(1, checkpointCount);
            currentLap = 0;
            nextCheckpointIndex = 0;
            isFinished = false;
            segmentProgress = 0f;
        }

        public bool TryAdvanceCheckpoint(int checkpointIndex)
        {
            if (isFinished || checkpointIndex != nextCheckpointIndex)
            {
                return false;
            }

            nextCheckpointIndex += 1;
            segmentProgress = 0f;

            if (nextCheckpointIndex < checkpointCount)
            {
                return true;
            }

            nextCheckpointIndex = 0;
            currentLap += 1;
            if (currentLap >= totalLaps)
            {
                isFinished = true;
            }

            return true;
        }

        public void SetSegmentProgress(float progress)
        {
            segmentProgress = Mathf.Clamp01(progress);
        }

        public RacerProgressSnapshot CreateSnapshot()
        {
            return new RacerProgressSnapshot(
                racerId,
                currentLap,
                LastCheckpointIndex,
                segmentProgress,
                CompletedCheckpointCount + segmentProgress);
        }
    }
}
