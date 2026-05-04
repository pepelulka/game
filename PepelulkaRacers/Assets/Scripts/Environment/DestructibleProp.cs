using UnityEngine;

namespace PepelulkaRacers.Environment
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class DestructibleProp : MonoBehaviour
    {
        [SerializeField] private float maxHitPoints = 32f;
        [SerializeField] private float collisionDamageScale = 3.8f;
        [SerializeField] private float minimumImpactSpeed = 6f;
        [SerializeField] private int fragmentCount = 6;
        [SerializeField] private float fragmentImpulse = 2.5f;
        [SerializeField] private float fragmentLifetime = 6f;

        private float currentHitPoints;
        private bool isBroken;
        private Collider cachedCollider;
        private Renderer cachedRenderer;

        private void Awake()
        {
            currentHitPoints = Mathf.Max(1f, maxHitPoints);
            cachedCollider = GetComponent<Collider>();
            cachedRenderer = GetComponent<Renderer>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (isBroken || collision == null)
            {
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < minimumImpactSpeed)
            {
                return;
            }

            float massScale = collision.rigidbody != null
                ? Mathf.Clamp(collision.rigidbody.mass / 1200f, 0.5f, 2.5f)
                : 1f;
            float damageAmount = (impactSpeed - minimumImpactSpeed + 1f) * collisionDamageScale * massScale;

            Vector3 hitPoint = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
            Vector3 hitNormal = collision.contacts.Length > 0 ? collision.contacts[0].normal : Vector3.up;
            ApplyDamage(damageAmount, hitPoint, hitNormal);
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (isBroken || amount <= 0f)
            {
                return;
            }

            currentHitPoints -= amount;
            if (currentHitPoints > 0f)
            {
                return;
            }

            Break(hitPoint, hitNormal);
        }

        private void Break(Vector3 hitPoint, Vector3 hitNormal)
        {
            isBroken = true;
            SpawnFragments(hitPoint, hitNormal);
            Destroy(gameObject);
        }

        private void SpawnFragments(Vector3 hitPoint, Vector3 hitNormal)
        {
            int safeFragmentCount = Mathf.Clamp(fragmentCount, 1, 16);
            Vector3 baseScale = transform.lossyScale;
            Material sharedMaterial = cachedRenderer != null ? cachedRenderer.sharedMaterial : null;

            for (int i = 0; i < safeFragmentCount; i++)
            {
                GameObject fragment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fragment.name = $"{name}_Debris_{i:D2}";

                float spread = 0.35f + (i * 0.03f);
                fragment.transform.position = hitPoint + (UnityEngine.Random.insideUnitSphere * spread) + (hitNormal * 0.15f);
                fragment.transform.rotation = UnityEngine.Random.rotationUniform;

                float sizeMultiplier = UnityEngine.Random.Range(0.22f, 0.38f);
                Vector3 fragmentScale = baseScale * sizeMultiplier;
                fragment.transform.localScale = new Vector3(
                    Mathf.Max(0.12f, fragmentScale.x),
                    Mathf.Max(0.12f, fragmentScale.y),
                    Mathf.Max(0.12f, fragmentScale.z));

                if (sharedMaterial != null)
                {
                    Renderer fragmentRenderer = fragment.GetComponent<Renderer>();
                    if (fragmentRenderer != null)
                    {
                        fragmentRenderer.sharedMaterial = sharedMaterial;
                    }
                }

                if (cachedCollider != null)
                {
                    Collider fragmentCollider = fragment.GetComponent<Collider>();
                    if (fragmentCollider != null)
                    {
                        Physics.IgnoreCollision(fragmentCollider, cachedCollider);
                    }
                }

                Rigidbody fragmentRigidbody = fragment.AddComponent<Rigidbody>();
                fragmentRigidbody.mass = 0.2f;
                Vector3 impulseDirection = (UnityEngine.Random.onUnitSphere + (Vector3.up * 0.65f) + (hitNormal * 0.2f)).normalized;
                fragmentRigidbody.AddForce(impulseDirection * fragmentImpulse, ForceMode.Impulse);

                DebrisLifetime lifetime = fragment.AddComponent<DebrisLifetime>();
                lifetime.Initialize(fragmentLifetime);
            }
        }
    }
}
