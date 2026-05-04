using UnityEngine;

namespace PepelulkaRacers.Race
{
    public sealed class CheckpointGate : MonoBehaviour
    {
        [SerializeField] private int checkpointIndex = -1;
        private RaceManager raceManager;
        private Collider cachedCollider;

        public int CheckpointIndex => checkpointIndex;

        public void Initialize(int index)
        {
            checkpointIndex = index;
        }

        public void BindRaceManager(RaceManager manager)
        {
            raceManager = manager;
            if (cachedCollider == null)
            {
                cachedCollider = GetComponent<Collider>();
            }
        }

        public bool ContainsWorldPoint(Vector3 worldPoint)
        {
            if (cachedCollider == null)
            {
                cachedCollider = GetComponent<Collider>();
            }

            if (cachedCollider == null)
            {
                return false;
            }

            if (cachedCollider is BoxCollider boxCollider)
            {
                Vector3 localPoint = transform.InverseTransformPoint(worldPoint) - boxCollider.center;
                Vector3 extents = boxCollider.size * 0.5f;
                return Mathf.Abs(localPoint.x) <= extents.x
                    && Mathf.Abs(localPoint.y) <= extents.y
                    && Mathf.Abs(localPoint.z) <= extents.z;
            }

            return cachedCollider.bounds.Contains(worldPoint);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (raceManager == null || other == null)
            {
                return;
            }

            raceManager.HandleCheckpointTrigger(this, other);
        }
    }
}
