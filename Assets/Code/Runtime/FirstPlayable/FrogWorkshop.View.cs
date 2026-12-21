using Fx = Origami.Runtime.Cue;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        const float Clearance = .00012f;
        const float TurnSeconds = .26f;
        const float MinZoom = .8f, MaxZoom = 2.4f;
        [SerializeField, Range(.1f, .8f)] float orbitDegreesPerPixel = .34f;
        [SerializeField, Range(0f, .14f)] float coastSeconds = .063f;

        Quaternion viewRotation = Quaternion.identity;
        Quaternion turnFrom, turnTo;
        float turnElapsed = TurnSeconds;
        Vector3 spin;
        Vector2 orbitPoint;
        double orbitTime;
        float baseLens, restingBottom, requestedZoom = 1f;
        bool keyboardTurn;

        public float Zoom { get; private set; } = 1f;
        public float OrbitYaw
        {
            get
            {
                var heading = viewRotation * Vector3.forward;
                return Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
            }
        }

        bool Turning => turnElapsed < TurnSeconds;
        public bool IsViewMoving => orbiting || keyboardTurn || Turning || spin != Vector3.zero || Zoom != requestedZoom ||
            started&&!Finished&&!Preview&&sequence is PaperSequence&&deskCamera.transform.position!=WorkingCamera();
        public bool CanAdjustView => CanOrbit() && !orbiting;

        bool CanOrbit() => !ClaimOpen && !journal && !naming && !leaving && started && !stickerDrag && !PresentationBusy && !dragging && !drawing && !snapping
            && !paletteOpen && !confirmRestart && !helpOpen && !Turning;

        Vector3 homePosition;
        Vector2 clickStart,lastEmpty;
        float clickTime,lastEmptyTime=-1;
        bool emptyCandidate;
        MeshRenderer[] scenery;

        bool EmptyDesk(Vector2 screen)
        {
            if(!Finished||!CanAdjustView||menu!=Menu.None||tool!=PaperInk.Tool.Fold||
                InHud(ToGui(screen))||Hit(screen,out _,out _))return false;
            var ray=deskCamera.ScreenPointToRay(screen);
            if(Physics.Raycast(ray,1.5f,1<<WorkshopToolProp.PickLayer))return false;
            // Decorative props have no colliders. Exclude their bounds as well as pickable tools.
            foreach(var renderer in scenery)
            {
                if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                var root=renderer.transform;
                while(root.parent&&root.parent.parent)root=root.parent;
                if(root.name=="Desk"||root.name=="Mat")continue;
                if(renderer.bounds.IntersectRay(ray))return false;
            }
            return true;
        }

        // Only a completed pair of short mouse clicks can reset the pose.
        void TrackEmptyClick(Vector2 screen,bool pressed,bool down)
        {
            float now=Time.unscaledTime;
            if(pressed)
            {
                clickStart=screen;clickTime=now;
                emptyCandidate=EmptyDesk(screen);
                if(!emptyCandidate)lastEmptyTime=-1;
            }
            if(!emptyCandidate)return;
            if(now-clickTime>.32f||Vector2.Distance(screen,clickStart)>6*Scale)
            {emptyCandidate=false;lastEmptyTime=-1;return;}
            if(down)return;
            emptyCandidate=false;
            if(!EmptyDesk(screen)){lastEmptyTime=-1;return;}
            if(now-lastEmptyTime<=.36f&&Vector2.Distance(screen,lastEmpty)<=9*Scale)
            {
                lastEmptyTime=-1;
                spin=Vector3.zero;
                transform.localPosition=homePosition;
                reversed=false;
                viewRotation=Quaternion.identity;
                PlaceSheet();
                return;
            }
            lastEmptyTime=now;lastEmpty=screen;
        }

        void InitializeView()
        {
            homePosition=transform.localPosition;
            scenery=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            if (!deskCamera) return;
            baseLens = deskCamera.orthographic ? deskCamera.orthographicSize : deskCamera.fieldOfView;
            ApplyLens();
        }

        void ClearControls()
        {
            ReleaseDevices();
            dragging = snapping = gesturePinned = drawing = paintingSample = reversed = false;
            lastPanel = null;
            progress = 0f;
            turnElapsed = TurnSeconds;
            viewRotation = Quaternion.identity;
            Zoom = requestedZoom = 1f;
            ApplyLens();
        }

        // At every pose, including an underfold, the lowest *paper vertex* rests on the mat.
        // A rotated bounding box would include air between the legs and make the frog hover.
        void PlaceSheet()
        {
            if (panels.Count == 0) return;
            var worldToSheet = sheet.worldToLocalMatrix;
            var tableUp = Quaternion.Inverse(viewRotation) * Vector3.up;
            float lowest = float.PositiveInfinity, flatBottom = float.PositiveInfinity;
            foreach (var panel in panels)
            {
                var m = worldToSheet * panel.transform.localToWorldMatrix;
                foreach (var p in panel.Points)
                {
                    var local = m.MultiplyPoint3x4(p);
                    lowest = Mathf.Min(lowest, Vector3.Dot(tableUp, local));
                    flatBottom = Mathf.Min(flatBottom, local.y);
                }
            }
            if (!dragging && !snapping) restingBottom = flatBottom;
            var position = Vector3.up * (Clearance - lowest);
            float lift = restingBottom - lowest;
            if (lift > .00001f && deskCamera)
            {
                // Lift along the viewing ray so tilting a large sheet doesn't push the
                // pivot off the top of the screen. A flat sheet stays in its original spot.
                var ray = deskCamera.orthographic
                    ? transform.InverseTransformDirection(-deskCamera.transform.forward)
                    : transform.InverseTransformPoint(deskCamera.transform.position);
                position += new Vector3(ray.x, 0f, ray.z) * (lift / Mathf.Max(.1f, ray.y));
            }
            sheet.SetLocalPositionAndRotation(position, viewRotation);
        }

        public void ZoomBy(float multiplier)
        {
            if (!CanOrbit() || !(multiplier > 0f)) return;
            requestedZoom = Mathf.Clamp(requestedZoom * multiplier, Finished ? DetailRatio * MinZoom : MinZoom, MaxZoom);
        }

        // Preserve the same widest framing as the first sheet. Pull the camera
        // back along the desk before widening the lens to avoid fisheye distortion.
        float DetailRatio => Vector3.Distance(DetailPosition,new Vector3(0,.011f,0)) /
                             Vector3.Distance(seatedCamera,new Vector3(0,.004f,-.006f));

        void ApplyLens()
        {
            if (!deskCamera || baseLens <= 0f) return;
            // Leave enough horizontal space for the physical case on narrow displays.
            float lensZoom = Zoom;
            if (Finished && finishCameraTime >= 1f && !deskCamera.orthographic)
            {
                float distanceFactor = 1f / Mathf.Clamp(Zoom, DetailRatio, 1f);
                float t = Mathf.InverseLerp(1f, 1f / DetailRatio, distanceFactor);
                deskCamera.transform.SetPositionAndRotation(
                    Vector3.Lerp(DetailPosition, seatedCamera, t),
                    Quaternion.Slerp(DetailRotation, seatedRotation, t));
                lensZoom *= distanceFactor;
            }
            float scale = lensZoom * Mathf.Min(1f,deskCamera.aspect/1.58f);
            if (deskCamera.orthographic)
                deskCamera.orthographicSize = baseLens / scale;
            else
                deskCamera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(baseLens * .5f * Mathf.Deg2Rad) / scale) * Mathf.Rad2Deg;
        }

        void StopMotion()
        {
            spin = Vector3.zero;
            keyboardTurn = false;
            requestedZoom = Zoom;
        }

        public void Flip()
        {
            if (!CanAdjustView) return;
            reversed = !reversed;
            Sound(Fx.Page);
            if(Cue==Lesson.Flip&&reversed)Cue=Lesson.Front;
            else if(Cue==Lesson.Front&&!reversed)Cue=Lesson.Eyes;
            var axis = Vector3.forward;
            TurnTo(viewRotation * Quaternion.AngleAxis(180f, axis));
        }

        public void ResetView()
        {
            if (!CanAdjustView) return;
            reversed = false;
            TurnTo(Quaternion.identity);
            requestedZoom = 1f;
        }

        void TurnTo(Quaternion rotation)
        {
            StopMotion();
            wrongWay = false;
            Hover(null);
            turnFrom = viewRotation;
            turnTo = rotation;
            turnElapsed = 0f;
        }

        // Angular increments are always relative to the viewer and the desk. Never decompose
        // the accumulated pose into Euler angles, even after passing through a pole.
        void Rotate(Vector3 degrees)
        {
            if (degrees == Vector3.zero) return;
            viewRotation = (Quaternion.AngleAxis(degrees.magnitude, degrees) * viewRotation).normalized;
            PlaceSheet();
        }

        Vector3 RotationDelta(Vector2 orbit, float roll)
        {
            var cameraAxes = Quaternion.Inverse(transform.rotation) * deskCamera.transform.rotation;
            return Vector3.up * orbit.x + cameraAxes * new Vector3(orbit.y, 0f, roll);
        }

        public void HandleOrbitFrame(Vector2 screen, bool pressed, bool down, bool leftDown)
            => OrbitFrame(screen, pressed, down, leftDown, false, 0f);

        void OrbitFrame(Vector2 screen, bool pressed, bool down, bool leftDown, bool rollOnly, float twist)
        {
            if (!down)
            {
                if (!orbiting) return;
                orbiting = false;
                // Slow, deliberate positioning and holding still before release both stop exactly.
                float speed = spin.magnitude;
                if (coastSeconds <= 0f || speed < 90f || Time.unscaledTimeAsDouble - orbitTime > .065)
                    spin = Vector3.zero;
                else
                    spin = spin.normalized * Mathf.Min(250f, (speed - 90f) * .68f);
                return;
            }
            if (pressed && menu==Menu.None && CanAdjustView && !leftDown && !InHud(ToGui(screen)))
            {
                lastEmptyTime=-1;emptyCandidate=false;
                StopMotion();
                orbiting = true;
                orbitPoint = screen;
                orbitTime = Time.unscaledTimeAsDouble;
                Hover(null);
                return;
            }
            if (!orbiting || !CanOrbit()) return;
            var drag = (screen - orbitPoint) * orbitDegreesPerPixel;
            var delta = rollOnly ? RotationDelta(Vector2.zero, -drag.x) : RotationDelta(drag, twist);
            float dt = (float)(Time.unscaledTimeAsDouble - orbitTime);
            if (dt > 0f)
                spin = Vector3.Lerp(spin, delta / dt, 1f - Mathf.Exp(-dt / .028f));
            Rotate(delta);
            orbitPoint = screen;
            orbitTime = Time.unscaledTimeAsDouble;
        }

        void AdvanceView(float dt)
        {
            if (PresentationBusy || dragging || drawing || snapping || paletteOpen || confirmRestart || helpOpen) return;
            if (Turning)
            {
                turnElapsed = Mathf.Min(TurnSeconds, turnElapsed + dt);
                float t = Mathf.SmoothStep(0f, 1f, turnElapsed / TurnSeconds);
                viewRotation = Turning ? Quaternion.Slerp(turnFrom, turnTo, t) : turnTo;
                PlaceSheet();
            }
            else if (!orbiting && spin != Vector3.zero)
            {
                // Integrate the exponential decay over the whole frame for equal travel at any FPS.
                float decay = Mathf.Exp(-dt / Mathf.Max(.001f, coastSeconds));
                Rotate(spin * (coastSeconds * (1f - decay)));
                spin *= decay;
                if (spin.sqrMagnitude < .16f) spin = Vector3.zero;
            }

            if (Zoom != requestedZoom)
            {
                Zoom = Mathf.Lerp(Zoom, requestedZoom, 1f - Mathf.Exp(-dt / .046f));
                if (Mathf.Abs(Zoom - requestedZoom) < .001f) Zoom = requestedZoom;
                ApplyLens();
            }
        }
    }
}
