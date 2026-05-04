using UnityEngine;

namespace PepelulkaRacers.Vehicle
{
    [DisallowMultipleComponent]
    public sealed class FollowCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 3.4f, -7f);
        [SerializeField] private float followSharpness = 10f;
        [SerializeField] private float lookSharpness = 12f;

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = target.TransformPoint(localOffset);
            float followLerp = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, followLerp);

            Vector3 lookPoint = target.position + (Vector3.up * 1.2f);
            Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            float lookLerp = 1f - Mathf.Exp(-lookSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, lookLerp);
        }
    }
}
