using UnityEngine;

namespace Origami.Runtime.Astra
{
    /// <summary>Very restrained branch-tip movement to keep the exterior alive.</summary>
    [DisallowMultipleComponent]
    public sealed class AstraLeafMotion : MonoBehaviour
    {
        [SerializeField] float angle = 2.5f;
        [SerializeField] float period = 4f;
        Quaternion baseRotation;
        float phase;

        void Awake()
        {
            baseRotation = transform.localRotation;
            phase = transform.GetInstanceID() * 0.017f;
        }

        void Update()
        {
            float t = (Time.unscaledTime + phase) / Mathf.Max(0.1f, period) * Mathf.PI * 2f;
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t) * angle);
        }
    }
}
