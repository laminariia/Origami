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
        // In the closer chapter shot the start of the clip is behind the camera.
        // Rest just before contact and ease back to that pose after both releases.
        const float Ready = .94f, Released = 3.24f;
        public bool RestAtTable { get; set; }
        public float Arrival { get; set; } = 1;
        Transform[] joints;
        Vector3[] restPositions;
        Quaternion[] restRotations;
        Vector3 origin;

        void OnEnable()
        {
            if (!gesture || !gripPawn || !gripKnight || !pawn || !knight)
            {
                Debug.LogError("Missing gesture, grip or chess piece.", this);
                enabled = false;
                return;
            }

            Sample(0);
            if (RestAtTable)
            {
                origin=transform.localPosition;
                gesture.SampleAnimation(gameObject,Ready);
                joints ??= GetComponentsInChildren<Transform>();
                restPositions ??= new Vector3[joints.Length];
                restRotations ??= new Quaternion[joints.Length];
                for(int i=1;i<joints.Length;i++)
                {
                    restPositions[i]=joints[i].localPosition;
                    restRotations[i]=joints[i].localRotation;
                }
            }
            clock = -firstDelay;
        }

        void LateUpdate()
        {
            if (RestAtTable) transform.localPosition=origin-Vector3.forward*((1-Arrival)*.17f);
        }

        void OnDisable()
        {
            if (joints!=null) transform.localPosition=origin;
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

            if (RestAtTable)
            {
                gesture.SampleAnimation(gameObject,Mathf.Clamp(clock,Ready,Released));
                if(clock>Released)
                {
                    float t=Mathf.SmoothStep(0,1,(clock-Released)/.52f);
                    for(int i=1;i<joints.Length;i++)
                    {
                        var joint=joints[i];
                        joint.localPosition=Vector3.Lerp(joint.localPosition,restPositions[i],t);
                        joint.localRotation=Quaternion.Slerp(joint.localRotation,restRotations[i],t);
                    }
                }
            }
            else gesture.SampleAnimation(gameObject, Mathf.Min(clock, gesture.length));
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
            // Seeking during the entrance must not bake the temporary reach into the pieces.
            if (joints != null) transform.localPosition = origin;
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
