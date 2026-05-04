using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class VehiclePart : MonoBehaviour
    {
        [SerializeField] private VehiclePartType partType;
        [SerializeField] private float detachedMass = 20f;

        public bool IsDetached { get; private set; }

        public VehiclePartType PartType => partType;

        public void Initialize(VehiclePartType value)
        {
            partType = value;
        }

        public bool Detach(Vector3 impulse, Vector3 impactPoint, Vector3 inheritedVelocity)
        {
            if (IsDetached)
            {
                return false;
            }

            Rigidbody sourceBody = GetComponentInParent<Rigidbody>();
            Collider[] sourceColliders = sourceBody != null ? sourceBody.GetComponentsInChildren<Collider>(true) : null;

            IsDetached = true;
            transform.SetParent(null, true);

            Collider partCollider = GetComponent<Collider>();
            if (partCollider == null)
            {
                partCollider = gameObject.AddComponent<BoxCollider>();
                var boxCollider = (BoxCollider)partCollider;
                Renderer partRenderer = GetComponent<Renderer>();
                if (partRenderer != null)
                {
                    Vector3 localCenter = transform.InverseTransformPoint(partRenderer.bounds.center);
                    Vector3 worldSize = partRenderer.bounds.size;
                    boxCollider.center = localCenter;
                    boxCollider.size = new Vector3(
                        Mathf.Max(0.05f, worldSize.x),
                        Mathf.Max(0.05f, worldSize.y),
                        Mathf.Max(0.05f, worldSize.z));
                }
            }

            if (sourceColliders != null)
            {
                foreach (Collider sourceCollider in sourceColliders)
                {
                    if (sourceCollider == null || sourceCollider == partCollider)
                    {
                        continue;
                    }

                    if (sourceCollider.transform == transform || sourceCollider.transform.IsChildOf(transform))
                    {
                        continue;
                    }

                    Physics.IgnoreCollision(partCollider, sourceCollider, true);
                }
            }

            Rigidbody partRigidbody = GetComponent<Rigidbody>();
            if (partRigidbody == null)
            {
                partRigidbody = gameObject.AddComponent<Rigidbody>();
            }

            partRigidbody.mass = Mathf.Max(0.1f, detachedMass);
            partRigidbody.linearDamping = 0.04f;
            partRigidbody.angularDamping = 0.05f;
            partRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            partRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            partRigidbody.linearVelocity = inheritedVelocity;

            if (impulse.sqrMagnitude > 0.0001f)
            {
                Vector3 forcePoint = impactPoint.sqrMagnitude > 0.0001f ? impactPoint : transform.position;
                partRigidbody.AddForceAtPosition(impulse, forcePoint, ForceMode.Impulse);
            }

            return true;
        }
    }
}
