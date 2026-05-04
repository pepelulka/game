using UnityEngine;

namespace PepelulkaRacers.Environment
{
    [DisallowMultipleComponent]
    public sealed class DebrisLifetime : MonoBehaviour
    {
        [SerializeField] private float lifetimeSeconds = 6f;

        public void Initialize(float lifetime)
        {
            lifetimeSeconds = Mathf.Max(0.1f, lifetime);
            if (isActiveAndEnabled)
            {
                ScheduleDestroy();
            }
        }

        private void OnEnable()
        {
            ScheduleDestroy();
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(DestroySelf));
        }

        private void ScheduleDestroy()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            CancelInvoke(nameof(DestroySelf));
            Invoke(nameof(DestroySelf), Mathf.Max(0.1f, lifetimeSeconds));
        }

        private void DestroySelf()
        {
            if (gameObject != null)
            {
                Destroy(gameObject);
            }
        }
    }
}
