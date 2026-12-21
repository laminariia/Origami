using UnityEngine;

namespace Origami.Runtime.Sunroom
{
    [DisallowMultipleComponent]
    public sealed class HandsAtTable : MonoBehaviour
    {
        public AnimationClip gesture;
        public Transform gripPawn, gripKnight;
        public Transform pawn, knight;
        [Min(0)] public float firstDelay = 3f;
        [Min(0)] public float pause = 15f;

        float clock;
        Quaternion pawnOffset, knightOffset;
        bool bound, slower;

        void OnEnable()
        {
            if (!gesture || !gripPawn || !gripKnight || !pawn || !knight)
            {
                Debug.LogError("Missing gesture, grip or chess piece.", this);
                enabled = false;
                return;
            }

            Sample(0);
            clock = -firstDelay;
        }

        public void Play()
        {
            if (clock < 0)
                clock = 0;
        }

        void Update()
        {
            float previous = clock;
            clock += Time.deltaTime * (slower ? .96f : 1f);
            if (clock < 0)
                return;

            gesture.SampleAnimation(gameObject, Mathf.Min(clock, gesture.length));
            // Include the first sample after release, even if a slow frame skipped the landing.
            if (clock >= 44f / 30 && previous < 96f / 30)
                pawn.SetPositionAndRotation(gripPawn.position, gripPawn.rotation * pawnOffset);
            if (clock >= 38f / 30 && previous < 83f / 30)
                knight.SetPositionAndRotation(gripKnight.position, gripKnight.rotation * knightOffset);

            if (clock >= gesture.length)
            {
                slower = !slower;
                clock = -pause * (slower ? 1.06f : .94f);
            }
        }

        // Deterministic seek for scene setup, contact review and captures.
        public void Sample(float seconds)
        {
            if (!bound)
            {
                gesture.SampleAnimation(gameObject, 0);
                pawnOffset = Quaternion.Inverse(gripPawn.rotation) * pawn.rotation;
                knightOffset = Quaternion.Inverse(gripKnight.rotation) * knight.rotation;
                bound = true;
            }

            clock = Mathf.Clamp(seconds, 0, gesture.length);
            gesture.SampleAnimation(gameObject, clock);
            pawn.SetPositionAndRotation(gripPawn.position, gripPawn.rotation * pawnOffset);
            knight.SetPositionAndRotation(gripKnight.position, gripKnight.rotation * knightOffset);
        }
    }
}
