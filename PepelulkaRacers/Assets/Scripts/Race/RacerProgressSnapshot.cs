namespace PepelulkaRacers.Race
{
    public struct RacerProgressSnapshot
    {
        public RacerProgressSnapshot(string racerId, int lap, int checkpoint, float progress, float overallProgress)
        {
            RacerId = racerId;
            Lap = lap;
            Checkpoint = checkpoint;
            Progress = progress;
            OverallProgress = overallProgress;
        }

        public string RacerId { get; }

        public int Lap { get; }

        public int Checkpoint { get; }

        public float Progress { get; }

        public float OverallProgress { get; }
    }
}
