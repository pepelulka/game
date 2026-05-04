using System;
using UnityEngine;

namespace PepelulkaRacers.Core
{
    public static class OvalTrackLayout
    {
        public static Vector3[] BuildCheckpointRing(int count, float majorRadius, float minorRadius, Vector3 center)
        {
            if (count <= 0)
            {
                return Array.Empty<Vector3>();
            }

            float safeMajorRadius = majorRadius < 0f ? -majorRadius : majorRadius;
            float safeMinorRadius = minorRadius < 0f ? -minorRadius : minorRadius;
            var checkpoints = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i) / count;
                float x = center.x + (Mathf.Cos(angle) * safeMajorRadius);
                float z = center.z + (Mathf.Sin(angle) * safeMinorRadius);
                checkpoints[i] = new Vector3(x, center.y, z);
            }

            return checkpoints;
        }
    }
}
