using Fx = Origami.Runtime.Cue;
using System.Collections.Generic;
using UnityEngine;
using Tool = Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        readonly List<Vector3[]> spatialGhosts = new List<Vector3[]>();
        Matrix4x4 referencePose, cachedPose, cachedCamera;
        Vector2 pressNormalized;
        Vector2Int cachedSize;
        Rect cachedArea;
        FrogPaper.Partition cachedFold;
        FoldGuideFrame cachedGuide;
        float snapDuration;

        bool CanFold() => CanAdjustView && !Finished && !reversed && tool == Tool.Fold;

        void AccessibleFold()
        {
            if (!CanFold()) return;
            StopMotion();
            wrongWay = gesturePinned = false;
            referencePose = sheet.localToWorldMatrix;
            BeginSnap(true);
        }

        public static float ProjectDrag(Vector2 origin, Vector2 point, Vector2 direction, float distance)
            => Mathf.Clamp01(Vector2.Dot(point - origin, direction.normalized) / Mathf.Max(1f, distance));

        static Vector2 RawPointer(Vector2 screen, int height) => new Vector2(screen.x, height - screen.y);

        // IMGUI is scaled and top-down. A capture can be a different size from the game window.
        Rect GuideBounds(int width, int height)
        {
            var r = GuideSafeArea;
            if(width==Screen.width&&height==Screen.height)
                return new Rect(Origin+r.position*Scale,r.size*Scale);
            float x = width / W, y = height / H;
            return Rect.MinMaxRect(Mathf.Max(21f, r.xMin * x), Mathf.Max(21f, r.yMin * y),
                Mathf.Min(width - 21f, r.xMax * x), Mathf.Min(height - 21f, r.yMax * y));
        }

        static float DistanceToEdge(Rect r, Vector2 p, Vector2 dir)
        {
            float x = Mathf.Abs(dir.x) < .0001f ? float.PositiveInfinity :
                ((dir.x > 0f ? r.xMax : r.xMin) - p.x) / dir.x;
            float y = Mathf.Abs(dir.y) < .0001f ? float.PositiveInfinity :
                ((dir.y > 0f ? r.yMax : r.yMin) - p.y) / dir.y;
            return Mathf.Max(0f, Mathf.Min(x, y));
        }

        // Preserve the projected direction when looking edge-on or zooming through the HUD.
        // Leave enough room to select a handle without already touching the target.
        static void FitPath(Rect area, ref Vector2 start, ref Vector2 target)
        {
            var d = target - start;
            float length = d.magnitude;
            var dir = length > 1f ? d / length : Vector2.up;
            float minimum = Mathf.Min(56f, Mathf.Min(area.width, area.height) * .45f);
            start = new Vector2(Mathf.Clamp(start.x, area.xMin, area.xMax), Mathf.Clamp(start.y, area.yMin, area.yMax));
            float room = DistanceToEdge(area, start, dir);
            if (room < minimum)
            {
                if (room + DistanceToEdge(area, start, -dir) >= minimum)
                    start -= dir * (minimum - room);
                else
                    start = area.center - dir * (minimum * .5f);
                room = DistanceToEdge(area, start, dir);
            }
            target = start + dir * Mathf.Min(room, Mathf.Max(minimum, length));
        }

        Vector2 ProjectPosition(Vector3 local, Matrix4x4 pose, int width, int height)
        {
            var v = deskCamera.WorldToViewportPoint(pose.MultiplyPoint3x4(local));
            return new Vector2(v.x * width, (1f - v.y) * height);
        }

        public bool TryGetFoldGuide(int width, int height, out FoldGuideFrame frame)
        {
            frame = default;
            if (journal || stickerDrag || menu!=Menu.None || !started || Finished || tool != Tool.Fold || paletteOpen || confirmRestart || helpOpen || PresentationBusy ||
                IsViewMoving || !deskCamera || !sheet || width < 64 || height < 64) return false;

            var size = new Vector2Int(width, height);
            var area = GuideBounds(width, height);
            if (area.width < 40f || area.height < 40f) return false;
            // Underfolds lift the model. The printed arrow and the hand must remain in the
            // original coordinate system from press through the very last snap frame.
            var pose = dragging || snapping ? referencePose : sheet.localToWorldMatrix;
            var cameraMatrix = deskCamera.projectionMatrix * deskCamera.worldToCameraMatrix;
            if (partition != cachedFold || size != cachedSize || area != cachedArea || pose != cachedPose ||
                cameraMatrix != cachedCamera || reversed != cachedGuide.IsReverse)
            {
                spatialGhosts.Clear();
                GuideGeometry(out var start, out var end, out var a, out var b, reversed ? null : spatialGhosts);
                Vector2 Project(Vector3 local) => ProjectPosition(local, pose, width, height);
                var from = Project(start);
                var to = Project(end);
                FitPath(area, ref from, ref to);
                var ghosts = reversed ? null : new List<Vector2[]>(spatialGhosts.Count);
                foreach (var polygon in spatialGhosts)
                {
                    var screen = new Vector2[polygon.Length];
                    for (int i = 0; i < polygon.Length; i++) screen[i] = Project(polygon[i]);
                    ghosts.Add(screen);
                }
                List<Vector2[]> grip=null;
                if(!reversed&&partition.Step.Kind==FrogPaper.Move.Pinch)
                {
                    grip=new List<Vector2[]>();
                    foreach(var part in partition.Parts)
                    {
                        if(!part.Moves)continue;
                        var poly=part.Start.Vertices;
                        var outline=new Vector2[poly.Count];
                        for(int i=0;i<poly.Count;i++)outline[i]=Project(part.PositionAt(poly[i].Point,0));
                        grip.Add(outline);
                    }
                }
                cachedFold=partition;
                cachedSize = size;
                cachedArea = area;
                cachedPose = pose;
                cachedCamera = cameraMatrix;
                cachedGuide = new FoldGuideFrame(from, to, Project(a), Project(b), ghosts, reversed, grip);
            }
            frame = cachedGuide;
            if (gesturePinned && (dragging || snapping))
                frame = frame.WithGesture(Vector2.Scale(grabAnchorNormalized, size), Vector2.Scale(dropAnchorNormalized, size));
            return true;
        }

        public void CompositeFoldGuide(Color32[] backdrop, int width, int height)
        {
            if (TryGetFoldGuide(width, height, out var frame))
                guideRaster.Composite(frame, backdrop, width, height, progress);
        }

        bool GrabFold(Vector2 screen)
        {
            int w = Screen.width, h = Screen.height;
            if (!CanFold() || !TryGetFoldGuide(w, h, out var hint)) return false;
            var raw = RawPointer(screen, h);
            var from = hint.Start;
            var to = hint.Target;
            bool pinch=hint.GripPanels!=null;
            // A hidden flap cannot be picked by the ray through the outer layer.
            // Use the printed halo, reserving the destination ring for release.
            if(pinch&&Vector2.Distance(to,raw)<=18f)return false;
            float radius=pinch?hint.GripRadius(Scale):Mathf.Min(Mathf.Clamp(29f*Scale,25f,42f),hint.Travel*.48f);
            if (Vector2.Distance(from, raw) > radius)
            {
                if (!Hit(screen, out var hit, out var panel) || !panel.Moves) return false;
                var local = sheet.InverseTransformPoint(hit.Point);
                from = raw;
                to = ProjectPosition(FoldDestination(panel, local), sheet.localToWorldMatrix, w, h);
                var area = GuideBounds(w, h);
                if (!area.Contains(from) || (to - from).sqrMagnitude < 16f * 16f)
                {
                    wrongWay = true;
                    return false;
                }
                FitPath(area, ref from, ref to);
            }
            referencePose = sheet.localToWorldMatrix;
            var scale = new Vector2(1f / w, 1f / h);
            grabAnchorNormalized = Vector2.Scale(from, scale);
            dropAnchorNormalized = Vector2.Scale(to, scale);
            pressNormalized = Vector2.Scale(raw, scale);
            dragging = gesturePinned = true;
            BeginHint(to-from);
            wrongWay = false;
            return true;
        }

        void DragFold(Vector2 screen, bool release)
        {
            var size = new Vector2(Screen.width, Screen.height);
            // Subtract in the same space so a stationary press cannot start a tiny fold.
            var point = Vector2.Scale(RawPointer(screen, Screen.height), new Vector2(1f / size.x, 1f / size.y));
            var delta = Vector2.Scale(point - pressNormalized, size);
            var target = Vector2.Scale(dropAnchorNormalized - pressNormalized, size);
            var travel = Vector2.Scale(dropAnchorNormalized - grabAnchorNormalized, size);
            var dir = travel.normalized;
            float distance = Vector2.Dot(target, dir);
            wrongWay = Vector2.Dot(delta, dir) < -10f;
            float next = ProjectDrag(Vector2.zero, delta, dir, distance);
            if (!Mathf.Approximately(progress, next))
            {
                progress = next;
                ShowProgress();
            }
            if (!release) return;
            wrongWay = progress < FoldGuideFrame.CommitThreshold(travel.magnitude);
            if (progress <= 0f)
            {
                dragging = gesturePinned = false;
                return;
            }
            BeginSnap(!wrongWay);
        }

        void BeginSnap(bool advance)
        {
            dragging = false;
            snapping = true;
            completing = advance;
            if (!advance && progress > 0) Sound(Fx.Unfold);
            snapFrom = progress;
            snapTime = 0f;
            snapDuration = Mathf.Lerp(.16f, .26f, advance ? 1f - progress : progress);
        }

        void AdvanceFold(float dt)
        {
            if (!snapping) return;
            snapTime += dt;
            progress = Mathf.SmoothStep(snapFrom, completing ? 1f : 0f, snapTime / snapDuration);
            ShowProgress();
            if (snapTime < snapDuration) return;
            snapping = gesturePinned = false;
            if (completing) CommitCurrentStepImmediately();
        }
    }
}
