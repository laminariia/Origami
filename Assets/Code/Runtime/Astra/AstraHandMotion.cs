using UnityEngine;

namespace Origami.Runtime.Astra
{
    /// <summary>Small contact-preserving idle motion for the two foreground hands.</summary>
    [DisallowMultipleComponent]
    public sealed class AstraHandMotion : MonoBehaviour
    {
        [SerializeField] float amplitude = 0.008f;
        [SerializeField] float period = 5.5f;
        Vector3 basePosition;
        float phase;

        void Awake()
        {
            basePosition = transform.localPosition;
            phase = transform.GetInstanceID() * 0.021f;
        }

        void Update()
        {
            float t = (Time.unscaledTime + phase) / Mathf.Max(0.1f, period) * Mathf.PI * 2f;
            transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t) * amplitude);
        }
    }
}
