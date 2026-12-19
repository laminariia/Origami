using System.Collections;
using UnityEngine;

namespace Origami.Runtime.Astra
{
    /// <summary>
    /// One physical D6 and one pawn form the narrow roll-to-move interaction slice.
    /// The die is clicked in-world, settles, then the pawn advances exactly once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AstraDiceRoll : MonoBehaviour
    {
        [SerializeField] public Transform pawn;
        [SerializeField] public Transform[] path;
        [SerializeField] float rollDuration = 0.75f;
        [SerializeField] float moveDuration = 0.48f;
        [SerializeField] int deterministicSeed = 1969;
        bool rolling;
        int pathIndex;
        float lastRoll;
        Quaternion pawnRotation;

        public bool IsRolling => rolling;
        public int LastRoll => Mathf.RoundToInt(lastRoll);

        public void Configure(Transform pawnTransform, Transform[] anchors)
        {
            pawn = pawnTransform;
            path = anchors;
            if (pawn) pawnRotation = pawn.rotation;
        }

        void Awake()
        {
            if (pawn) pawnRotation = pawn.rotation;
            Random.InitState(deterministicSeed);
        }

        void OnMouseDown() => RollForTest();

        // The same physical-die path is public for a Play Mode regression check.
        public void RollForTest()
        {
            if (!rolling && pawn && path != null && path.Length > 0) StartCoroutine(RollAndMove());
        }

        IEnumerator RollAndMove()
        {
            rolling = true;
            float elapsed = 0f;
            Quaternion startRotation = transform.rotation;
            Vector3 startScale = transform.localScale;
            while (elapsed < rollDuration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / rollDuration);
                transform.rotation = startRotation * Quaternion.Euler(540f * p, 720f * p, 360f * p);
                transform.localScale = startScale * (1f + Mathf.Sin(p * Mathf.PI) * 0.08f);
                yield return null;
            }

            transform.localScale = startScale;
            lastRoll = Random.Range(1, 7);
            pathIndex = Mathf.Clamp(pathIndex + Mathf.RoundToInt(lastRoll), 0, path.Length - 1);
            Transform destination = path[pathIndex];
            Vector3 from = pawn.position;
            Vector3 to = destination.position + Vector3.up * 0.08f;
            elapsed = 0f;
            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / moveDuration);
                float eased = p * p * (3f - 2f * p);
                pawn.position = Vector3.Lerp(from, to, eased) + Vector3.up * (Mathf.Sin(p * Mathf.PI) * 0.12f);
                pawn.rotation = Quaternion.Slerp(pawnRotation, Quaternion.Euler(0f, 360f * p, 0f) * pawnRotation, eased);
                yield return null;
            }

            pawn.position = to;
            pawnRotation = pawn.rotation;
            rolling = false;
        }
    }
}
