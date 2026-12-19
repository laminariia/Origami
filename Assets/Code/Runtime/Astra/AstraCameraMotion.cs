using UnityEngine;

namespace Origami.Runtime.Astra
{
    /// <summary>
    /// Bounded seated-camera motion for the Astra tabletop shot. The camera never
    /// accepts free-flight input, which keeps the composition repeatable for captures.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AstraCameraMotion : MonoBehaviour
    {
        [SerializeField] public Transform lookTarget;
        [SerializeField] float horizontalAmplitude = 0.055f;
        [SerializeField] float verticalAmplitude = 0.018f;
        [SerializeField] float motionPeriod = 14f;
        [SerializeField] float lookAhead = 0.08f;
        Vector3 anchorPosition;
        Quaternion anchorRotation;
        float phase;

        public void Configure(Transform target)
        {
            lookTarget = target;
            anchorPosition = transform.position;
            anchorRotation = transform.rotation;
        }

        void Awake()
        {
            anchorPosition = transform.position;
            anchorRotation = transform.rotation;
            phase = transform.GetInstanceID() * 0.013f;
        }

        void LateUpdate()
        {
            if (!lookTarget) return;
            float t = (Time.unscaledTime + phase) / Mathf.Max(0.1f, motionPeriod) * Mathf.PI * 2f;
            Vector3 offset = new Vector3(Mathf.Sin(t) * horizontalAmplitude, Mathf.Sin(t * 0.63f) * verticalAmplitude, 0f);
            transform.position = anchorPosition + offset;
            Vector3 target = lookTarget.position + new Vector3(Mathf.Sin(t) * lookAhead, 0f, 0f);
            Quaternion wanted = Quaternion.LookRotation(target - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(anchorRotation, wanted, 0.92f);
        }
    }
}
