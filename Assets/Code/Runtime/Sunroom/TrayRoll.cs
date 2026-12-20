using System.Collections;
using UnityEngine;

namespace Origami.Runtime.Sunroom
{
    public sealed class TrayRoll : MonoBehaviour
    {
        public Rigidbody die;
        public BoxCollider felt;
        public Transform pawn;
        public Transform[] spaces;
        [SerializeField] int seed = 1931;
        [SerializeField, Min(.05f)] float secondsPerStep = .195f;

        public bool Guided { get; set; }
        public bool Busy { get; private set; }
        public int LastRoll { get; private set; }
        public int Space { get; private set; }

        System.Random random;
        Vector3 start;
        Quaternion orientation;
        float halfDie;

        void Awake()
        {
            random = new System.Random(seed);
            start = die.position;
            orientation = die.rotation;
            halfDie = die.GetComponent<BoxCollider>().size.y / 2;
            die.maxAngularVelocity = 85;
            die.solverIterations = 12;
            die.solverVelocityIterations = 6;
        }

        // Opposite faces add to seven. The mesh has one pip on +Y, two on +Z, three on +X.
        public static int UpwardFace(Quaternion rotation)
        {
            Vector3 up = Quaternion.Inverse(rotation) * Vector3.up;
            const float level = .985f;
            if (Mathf.Abs(up.y) > level) return up.y > 0 ? 1 : 6;
            if (Mathf.Abs(up.z) > level) return up.z > 0 ? 2 : 5;
            if (Mathf.Abs(up.x) > level) return up.x > 0 ? 3 : 4;
            return 0;
        }

        public void Roll()
        {
            if (!Guided && !Busy) StartCoroutine(Throw(autoWalk: true));
        }

        public bool ThrowDie(int? tossSeed=null, bool tutorial=false)
        {
            if (!Guided || Busy || !isActiveAndEnabled) return false;
            if (tossSeed.HasValue) random=new System.Random(tossSeed.Value);
            StartCoroutine(tutorial ? FirstThrow() : Throw(autoWalk: false));
            return true;
        }

        public bool WalkTo(int target)
        {
            if (!Guided || Busy || !isActiveAndEnabled || target <= Space || target >= spaces.Length || target - Space > 8)
                return false;
            StartCoroutine(Walk(target - Space));
            return true;
        }

        public bool PlaceAt(int target)
        {
            if (!Guided || Busy || target < 0 || target >= spaces.Length) return false;
            pawn.position = spaces[target].position;
            Space = target;
            return true;
        }

        static readonly Vector3[] FaceNormals = { Vector3.up, Vector3.forward, Vector3.right,
                                                  Vector3.left, Vector3.back, Vector3.down };

        public bool ShowFace(int face)
        {
            if (!Guided || Busy || face < 1 || face > 6) return false;
            die.position = start;
            die.rotation = Quaternion.FromToRotation(FaceNormals[face - 1], Vector3.up);
            LastRoll = face;
            return true;
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        // The tutorial promises exactly one step. All later rolls use free rigid-body motion.
        IEnumerator FirstThrow()
        {
            Busy = true;
            LastRoll = 0;
            die.isKinematic = true;
            var from = die.position;
            var turn = die.rotation;
            var face = Quaternion.Euler(0, 20, 0);
            var fixedStep = new WaitForFixedUpdate();
            for (float duration = .32f; duration > .04f; duration *= .42f)
            {
                for (float t = 0; t < duration; t += Time.fixedDeltaTime)
                {
                    float u = t / duration;
                    die.position = Vector3.Lerp(from, start, u) + Vector3.up * (4.905f * t * (duration-t));
                    die.rotation = Quaternion.Slerp(turn,face,u);
                    if (duration > .2f) die.rotation *= Quaternion.Euler(360*u,0,0);
                    yield return fixedStep;
                }
                die.position = from = start;
                die.rotation = turn = face;
                yield return fixedStep;
            }
            LastRoll = UpwardFace(die.rotation);
            Busy = false;
        }

        IEnumerator Throw(bool autoWalk)
        {
            Busy = true;
            LastRoll = 0;
            var fixedStep = new WaitForFixedUpdate();
            var floor = felt.transform.TransformPoint(felt.center + Vector3.up * felt.size.y / 2);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                die.isKinematic = false;
                var aim = floor - die.position;
                aim.y = 0;
                var across = new Vector3(Range(-1, 1), 0, Range(-1, 1)).normalized;
                die.linearVelocity = aim * 4 + across * .22f + Vector3.up * Range(.85f, 1.15f);
                die.angularVelocity = new Vector3(Range(-1, 1), Range(-.6f, .6f), Range(-1, 1)).normalized * Range(45, 70);
                float timeout = Time.fixedTime + 3;
                float still = 0;
                do
                {
                    yield return fixedStep;
                    var p = felt.transform.InverseTransformPoint(die.position) - felt.center;
                    if (Mathf.Abs(p.x) > felt.size.x / 2 || Mathf.Abs(p.z) > felt.size.z / 2 ||
                        p.y < 0) break;

                    if (die.linearVelocity.sqrMagnitude < .0001f && die.angularVelocity.sqrMagnitude < .04f)
                        still += Time.fixedDeltaTime;
                    else still = 0;
                    if (still >= .12f || die.IsSleeping())
                    {
                        if (Mathf.Abs(die.position.y - floor.y - halfDie) < .002f)
                            LastRoll = UpwardFace(die.rotation);
                        break;
                    }
                } while (Time.fixedTime < timeout);

                die.isKinematic = true;
                if (LastRoll != 0) break;
                die.position = start;
                die.rotation = orientation;
                yield return fixedStep;
            }

            if (autoWalk) yield return Walk(LastRoll);
            else Busy = false;
        }

        IEnumerator Walk(int steps)
        {
            Busy = true;
            for (int i = 0; i < steps; i++)
            {
                Vector3 from = pawn.position;
                int next = (Space + 1) % spaces.Length;
                Vector3 to = spaces[next].position;
                for (float time = 0; time < secondsPerStep; time += Time.deltaTime)
                {
                    float t = time / secondsPerStep;
                    pawn.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t))
                        + Vector3.up * (.013f * Mathf.Sin(Mathf.PI * t));
                    yield return null;
                }
                pawn.position = to;
                Space = next;
            }
            Busy = false;
        }
    }
}
