using System.Collections.Generic;
using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleDamageController : MonoBehaviour
    {
        [SerializeField] private float minimumImpactSpeed = 1.25f;
        [SerializeField] private float damageScale = 10.5f;
        [SerializeField] private float nitroGainScale = 1.2f;
        [SerializeField] private float detachmentImpulseScale = 0.3f;
        [SerializeField] private float damageReceivedMultiplier = 1f;
        [SerializeField] private bool requiresPlayerDamageSource;

        private readonly Dictionary<VehiclePartType, VehiclePart> partsByType = new Dictionary<VehiclePartType, VehiclePart>();

        private Rigidbody cachedRigidbody;
        private ArcadeVehicleController arcadeController;

        public VehicleDamageState DamageState { get; private set; }

        public float DamageReceivedMultiplier => damageReceivedMultiplier;

        public bool RequiresPlayerDamageSource => requiresPlayerDamageSource;

        public void ConfigureDamageProfile(float receivedDamageMultiplier, bool playerDamageOnly = false)
        {
            damageReceivedMultiplier = Mathf.Max(0.1f, receivedDamageMultiplier);
            requiresPlayerDamageSource = playerDamageOnly;
        }

        public bool CanReceiveDamageFrom(Collider sourceCollider)
        {
            if (!requiresPlayerDamageSource)
            {
                return true;
            }

            return HasPlayerDamageSource(sourceCollider);
        }

        private void Awake()
        {
            cachedRigidbody = GetComponent<Rigidbody>();
            arcadeController = GetComponent<ArcadeVehicleController>();

            DamageState = VehicleDamageState.CreateDefault();
            CacheParts();
            if (arcadeController != null)
            {
                arcadeController.BindDamageState(DamageState);
            }
        }

        private void Start()
        {
            if (arcadeController == null)
            {
                arcadeController = GetComponent<ArcadeVehicleController>();
            }

            if (arcadeController != null)
            {
                arcadeController.BindDamageState(DamageState);
            }
        }

        private void OnTransformChildrenChanged()
        {
            CacheParts();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.contactCount <= 0)
            {
                return;
            }

            ContactPoint contact = collision.GetContact(0);
            if (requiresPlayerDamageSource)
            {
                Collider sourceCollider = contact.otherCollider != null ? contact.otherCollider : collision.collider;
                if (!CanReceiveDamageFrom(sourceCollider))
                {
                    return;
                }
            }

            bool ignoreGroundLikeContact = collision.rigidbody == null;
            float impactSpeed = CollisionDamageEvaluator.MeasureImpactSpeed(collision.relativeVelocity, contact.normal, ignoreGroundLikeContact);
            if (impactSpeed < minimumImpactSpeed)
            {
                return;
            }

            float impactMultiplier = DamageState != null ? DamageState.ImpactMultiplier : 1f;
            CollisionImpactResult impact = CollisionDamageEvaluator.EvaluateImpact(
                relativeVelocity: collision.relativeVelocity,
                contactNormal: contact.normal,
                damageScale: damageScale * damageReceivedMultiplier,
                nitroScale: nitroGainScale,
                impactMultiplier: impactMultiplier,
                ignoreGroundLikeContact: ignoreGroundLikeContact);

            if (arcadeController != null)
            {
                arcadeController.AddNitroCharge(impact.NitroGain);
            }

            ApplyDamageFromContact(contact, impact.Damage, collision.relativeVelocity);
        }

        private void CacheParts()
        {
            partsByType.Clear();
            VehiclePart[] parts = GetComponentsInChildren<VehiclePart>(true);
            foreach (VehiclePart part in parts)
            {
                if (part == null || partsByType.ContainsKey(part.PartType))
                {
                    continue;
                }

                partsByType.Add(part.PartType, part);
            }
        }

        private void ApplyDamageFromContact(ContactPoint contact, float baseDamage, Vector3 relativeVelocity)
        {
            if (DamageState == null || baseDamage <= 0f)
            {
                return;
            }

            Vector3 localImpactPoint = transform.InverseTransformPoint(contact.point);
            if (localImpactPoint.z > 0.8f)
            {
                ApplyPartDamage(VehiclePartType.FrontBumper, baseDamage, contact, relativeVelocity);
                ApplyPartDamage(VehiclePartType.Hood, baseDamage * 0.6f, contact, relativeVelocity);
                ApplyWheelDamage(localImpactPoint, frontZone: true, baseDamage * 0.45f, contact, relativeVelocity);
                return;
            }

            if (localImpactPoint.z < -0.8f)
            {
                ApplyPartDamage(VehiclePartType.RearBumper, baseDamage, contact, relativeVelocity);
                ApplyWheelDamage(localImpactPoint, frontZone: false, baseDamage * 0.45f, contact, relativeVelocity);
                return;
            }

            if (Mathf.Abs(localImpactPoint.x) > 0.7f)
            {
                bool frontWheel = localImpactPoint.z >= 0f;
                ApplyWheelDamage(localImpactPoint, frontWheel, baseDamage * 0.85f, contact, relativeVelocity);
                VehiclePartType sideBumper = frontWheel ? VehiclePartType.FrontBumper : VehiclePartType.RearBumper;
                ApplyPartDamage(sideBumper, baseDamage * 0.4f, contact, relativeVelocity);
                return;
            }

            if (localImpactPoint.y > 0.75f)
            {
                ApplyPartDamage(VehiclePartType.Hood, baseDamage * 0.75f, contact, relativeVelocity);
            }
        }

        private void ApplyWheelDamage(Vector3 localImpactPoint, bool frontZone, float damageAmount, ContactPoint contact, Vector3 relativeVelocity)
        {
            bool isLeftSide = localImpactPoint.x < 0f;
            VehiclePartType wheel = frontZone
                ? (isLeftSide ? VehiclePartType.FrontLeftWheel : VehiclePartType.FrontRightWheel)
                : (isLeftSide ? VehiclePartType.RearLeftWheel : VehiclePartType.RearRightWheel);

            ApplyPartDamage(wheel, damageAmount, contact, relativeVelocity);
        }

        private void ApplyPartDamage(VehiclePartType partType, float damageAmount, ContactPoint contact, Vector3 relativeVelocity)
        {
            if (damageAmount <= 0f || DamageState == null)
            {
                return;
            }

            bool wasDetached = DamageState.IsDetached(partType);
            DamageState.ApplyPartDamage(partType, damageAmount);

            if (wasDetached || !DamageState.IsDetached(partType))
            {
                return;
            }

            if (!partsByType.TryGetValue(partType, out VehiclePart part) || part == null)
            {
                return;
            }

            Vector3 partDirection = (part.transform.position - transform.position).normalized;
            if (partDirection.sqrMagnitude < 0.0001f)
            {
                partDirection = -contact.normal;
            }

            Vector3 impactDirection = relativeVelocity.sqrMagnitude > 0.0001f ? relativeVelocity.normalized : partDirection;
            Vector3 detachmentDirection = (partDirection + (impactDirection * 0.35f)).normalized;
            if (detachmentDirection.sqrMagnitude < 0.0001f)
            {
                detachmentDirection = partDirection;
            }

            float impulseMagnitude = Mathf.Max(0.5f, damageAmount * detachmentImpulseScale);
            Vector3 inheritedVelocity = cachedRigidbody != null ? cachedRigidbody.linearVelocity : Vector3.zero;
            part.Detach(detachmentDirection * impulseMagnitude, contact.point, inheritedVelocity);
        }

        private static bool HasPlayerDamageSource(Collider sourceCollider)
        {
            if (sourceCollider == null)
            {
                return false;
            }

            if (sourceCollider.GetComponentInParent<PlayerVehicleInput>() != null)
            {
                return true;
            }

            Rigidbody attachedBody = sourceCollider.attachedRigidbody;
            return attachedBody != null && attachedBody.GetComponent<PlayerVehicleInput>() != null;
        }
    }
}
