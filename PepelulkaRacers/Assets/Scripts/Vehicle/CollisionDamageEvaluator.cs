using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    public readonly struct CollisionImpactResult
    {
        public CollisionImpactResult(float damage, float nitroGain)
        {
            Damage = damage;
            NitroGain = nitroGain;
        }

        public float Damage { get; }

        public float NitroGain { get; }
    }

    public static class CollisionDamageEvaluator
    {
        private const float GroundLikeNormalThreshold = 0.6f;

        public static CollisionImpactResult EvaluateImpact(float impactSpeed, float damageScale, float nitroScale)
        {
            return EvaluateImpact(impactSpeed, damageScale, nitroScale, 1f);
        }

        public static CollisionImpactResult EvaluateImpact(
            Vector3 relativeVelocity,
            Vector3 contactNormal,
            float damageScale,
            float nitroScale,
            float impactMultiplier)
        {
            return EvaluateImpact(relativeVelocity, contactNormal, damageScale, nitroScale, impactMultiplier, ignoreGroundLikeContact: true);
        }

        public static CollisionImpactResult EvaluateImpact(
            Vector3 relativeVelocity,
            Vector3 contactNormal,
            float damageScale,
            float nitroScale,
            float impactMultiplier,
            bool ignoreGroundLikeContact)
        {
            float impactSpeed = MeasureImpactSpeed(relativeVelocity, contactNormal, ignoreGroundLikeContact);
            return EvaluateImpact(impactSpeed, damageScale, nitroScale, impactMultiplier);
        }

        public static CollisionImpactResult EvaluateImpact(float impactSpeed, float damageScale, float nitroScale, float impactMultiplier)
        {
            float normalizedSpeed = impactSpeed < 0f ? 0f : impactSpeed;
            float normalizedDamageScale = damageScale < 0f ? 0f : damageScale;
            float normalizedNitroScale = nitroScale < 0f ? 0f : nitroScale;
            float normalizedImpactMultiplier = impactMultiplier < 0f ? 0f : impactMultiplier;

            float damage = normalizedSpeed * normalizedDamageScale * normalizedImpactMultiplier;
            float nitroGain = normalizedSpeed * normalizedNitroScale * normalizedImpactMultiplier;
            return new CollisionImpactResult(damage, nitroGain);
        }

        public static float MeasureImpactSpeed(Vector3 relativeVelocity, Vector3 contactNormal)
        {
            return MeasureImpactSpeed(relativeVelocity, contactNormal, ignoreGroundLikeContact: true);
        }

        public static float MeasureImpactSpeed(Vector3 relativeVelocity, Vector3 contactNormal, bool ignoreGroundLikeContact)
        {
            if (contactNormal.sqrMagnitude < 0.0001f)
            {
                return relativeVelocity.magnitude;
            }

            Vector3 normalizedNormal = contactNormal.normalized;
            if (ignoreGroundLikeContact && Mathf.Abs(normalizedNormal.y) >= GroundLikeNormalThreshold)
            {
                return 0f;
            }

            return Mathf.Abs(Vector3.Dot(relativeVelocity, normalizedNormal));
        }
    }
}
