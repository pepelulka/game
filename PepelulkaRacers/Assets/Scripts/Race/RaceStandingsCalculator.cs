using System;
using System.Collections.Generic;
using System.Linq;

namespace PepelulkaRacers.Race
{
    public static class RaceStandingsCalculator
    {
        public static RacerProgressSnapshot[] Sort(IReadOnlyList<RacerProgressSnapshot> racers)
        {
            if (racers == null)
            {
                throw new ArgumentNullException(nameof(racers));
            }

            return racers
                .OrderByDescending(r => r.OverallProgress)
                .ThenByDescending(r => r.Lap)
                .ThenByDescending(r => r.Checkpoint)
                .ThenByDescending(r => r.Progress)
                .ThenBy(r => r.RacerId, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
