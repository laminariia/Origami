using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        readonly List<Panel> panels=new List<Panel>();
        List<FrogPaper.Face> faces;
        FrogPaper.Partition partition;
        public bool Preview { get; private set; }

        sealed class Panel : MonoBehaviour
        {
            public bool Moves,FrontUp;
            public Mesh Mesh;
            public FrogPaper.Part Part;
            public MeshCollider Collider;
            public Vector3[] Points,Normals;
            public Vector2[] UV;
            public int[] Triangles;
            public int TopIndexCount, BottomIndexCount, UpperEdgeIndexCount;
            public bool CCW;
            public void OnDestroy() { if(Mesh) Destroy(Mesh); }
        }

        public void CommitCurrentStepImmediately()
        {
            if(!started||Finished||Preview)return;
            faces=sequence.Finish(partition);
            step++; dragging=snapping=gesturePinned=false; progress=0f;
            wrongWay=false;
            if(Finished){ink.SetFace(false,false); finishCameraTime=0f;}
            Display();
            OnStepCommitted();
        }

        public void PreviewFrog()
        {
            Preview=true;
            step=0;
            ink.SetFace(!(sequence is TurtleSequence),false);
            Rebuild(sequence.Count);
        }

        // Recreate only the net. Both writable ink surfaces remain the very
        // same objects, so the backs of newly exposed folds retain the drawing.
        public void RestoreStep(int nextStep)
        {
            Preview=false;
            step=Mathf.Clamp(nextStep,0,sequence.Count);
            dragging=drawing=snapping=gesturePinned=wrongWay=false;
            lastPanel=null; progress=0;
            if(!Finished)ink.SetFace(false,false);
            Rebuild(step);
        }

        void Rebuild(int stage)
        {
            faces=sequence.Begin();
            for(int i=0;i<Mathf.Min(stage,sequence.Count-1);i++)
                faces=sequence.Finish(sequence.Prepare(faces,i));
            Display();
        }

        void ClearPanels()
        {
            foreach(var p in panels) if(p){p.gameObject.SetActive(false);Destroy(p.gameObject);}
            panels.Clear();
        }

        void Display()
        {
            ClearPanels();
            bool posed=Finished||Preview;
            if(contact)contact.enabled=posed;
            partition=sequence.Prepare(faces,posed ? sequence.Count-1 : step);
            foreach(var part in partition.Parts)Add(part);
            ApplyPose(posed?1:0,0);
            PlaceSheet();
        }

        void ShowProgress()
        {
            ApplyPose(progress,0);
            PlaceSheet();
        }

        public void CompressFrog(float amount)
        {
            if(Finished||Preview)ApplyPose(1,Mathf.Clamp01(amount));
        }

        // Geometry, picking, shadows and controls use the same rigid panel
        // transforms. Neither mesh data nor colliders need recooking on drag.
        void ApplyPose(float t,float compression) => SetPose(panels,t,compression);

        static void SetPose(List<Panel> panels,float t,float compression)
        {
            foreach(var panel in panels)
            {
                var part=panel.Part;
                var frame=part.FrameAt(t,compression);
                var rotation=Quaternion.LookRotation(frame.Z,frame.Up);
                panel.transform.SetLocalPositionAndRotation(
                    frame.Origin*FrogPaper.Radius+part.Offset(frame,t),rotation);
            }
        }

        void GuideGeometry(out Vector3 start,out Vector3 target,out Vector3 a,out Vector3 b,
            List<Vector3[]> ghosts)
        {
            var handle=partition.Handle;
            var stage=partition.Step;
            start=handle.PositionAt(stage.Corner,0);
            target=handle.PositionAt(stage.Corner,1);
            a=handle.PositionAt(stage.A,0);
            b=handle.PositionAt(stage.B,0);
            if(ghosts==null||stage.IsFlip||stage.IsTurn||stage.Kind==FrogPaper.Move.Spring)return;
            foreach(var part in partition.Parts)
            {
                if(!part.Moves)continue;
                var poly=part.Start.Vertices;
                // Stacked copies have the same silhouette. Duplicate overlays
                // would otherwise darken every successive layer.
                var center=Vector3.zero;
                foreach(var vertex in poly)center+=part.PositionAt(vertex.Point,1);
                center/=poly.Count;
                bool duplicate=false;
                foreach(var existing in ghosts)
                {
                    if(existing.Length!=poly.Count)continue;
                    var other=Vector3.zero;
                    foreach(var vertex in existing)other+=vertex;
                    var delta=center-other/existing.Length;
                    if(delta.x*delta.x+delta.z*delta.z<1e-10f){duplicate=true;break;}
                }
                if(duplicate)continue;
                var outline=new Vector3[poly.Count];
                for(int i=0;i<poly.Count;i++)outline[i]=part.PositionAt(poly[i].Point,1);
                ghosts.Add(outline);
            }
        }

        Vector3 FoldDestination(Panel panel,Vector3 local)
        {
            var part=panel.Part;
            var point=(local-part.PositionAt(Vector2.zero,0))/FrogPaper.Radius;
            var start=part.FrameAt(0);
            return part.PositionAt(new Vector2(Vector3.Dot(point,start.X),Vector3.Dot(point,start.Z)),1);
        }

        // Distances are linear across each convex polygon. The shader receives
        // true crease and border distances in metres, never fan diagonals.
        static void SetEdgeDistances(Mesh mesh,FrogPaper.Part part)
        {
            var poly=part.Start.Vertices;
            int n=poly.Count;
            var first=new Vector4[n*8];var second=new Vector4[n*8];
            for(int i=0;i<first.Length;i++)first[i]=second[i]=Vector4.one;
            for(int edge=0;edge<n&&edge<8;edge++)
            {
                if((part.EdgeMask&(1<<edge))==0)continue;
                var start=poly[edge].Point;
                var unit=(poly[(edge+1)%n].Point-start).normalized;
                var distances=edge<4?first:second;
                for(int i=0;i<n;i++)
                {
                    var r=poly[i].Point-start;
                    float distance=FrogPaper.Radius*Mathf.Abs(unit.x*r.y-unit.y*r.x);
                    distances[i][edge%4]=distances[i+n][edge%4]=distance;
                }
            }
            mesh.SetUVs(1,first);
            mesh.SetUVs(2,second);
        }

        internal static System.Action<float> FoldForBattle(Transform parent,Material front,Material back,Material edge,
            IFoldSequence sequence=null)
        {
            sequence??=WorkshopTemplates.Frog.Folds;
            var faces=sequence.Begin();
            for(int i=0;i<sequence.Count-1;i++)
                faces=sequence.Finish(sequence.Prepare(faces,i));
            var parts=sequence.Prepare(faces,sequence.Count-1).Parts;
            var folds=new List<Panel>(parts.Count);
            var paper=new GameObject("Лист из мастерской").transform;
            paper.SetParent(parent,false);
            foreach(var part in parts) folds.Add(BuildPanel(part,paper,front,back,false,edge));
            SetPose(folds,1,0);
            var bounds=new Bounds();
            foreach(var fold in folds)
                foreach(var point in fold.Points)
                    bounds.Encapsulate(fold.transform.localPosition+fold.transform.localRotation*point);
            float scale=1.65f/Mathf.Max(bounds.size.x,bounds.size.z);
            paper.localScale=Vector3.one*scale;
            if(sequence is TurtleSequence)paper.localRotation=Quaternion.AngleAxis(180f,Vector3.up);
            paper.localPosition=paper.localRotation*(-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale);
            float last=0;
            return compression=>
            {
                if(Mathf.Approximately(compression,last)) return;
                last=compression;
                SetPose(folds,1,compression);
            };
        }

        void Add(FrogPaper.Part part) => panels.Add(BuildPanel(part,faceRoot,faceFront,faceBack,true));

        static Panel BuildPanel(FrogPaper.Part part,Transform faceRoot,Material faceFront,Material faceBack,bool picking,Material edge=null)
        {
            var face=part.Start;
            bool moves=part.Moves;
            var vertices=face.Vertices;
            int n=vertices.Count;
            var rotate=new GameObject(moves ? "Сгибаемая панель" : "Опорная панель");
            if (picking) rotate.layer=PickLayer;
            rotate.transform.SetParent(faceRoot,false);
            var view=rotate.AddComponent<Panel>();
            view.FrontUp=face.FrontUp; view.Moves=moves; view.Part=part;
            var mesh=new Mesh {name="Paper skin"};
            var p=new Vector3[n*8]; var uv=new Vector2[n*8];
            // Leave room for picking at the desk. In battle an open seam flickers as the stack turns.
            float halfThickness=FrogPaper.LayerGap*(picking ? .475f : .5f);
            for(int i=0;i<n;i++)
            {
                p[i]=FrogPaper.Position(vertices[i].Point,halfThickness);
                p[n+i]=FrogPaper.Position(vertices[i].Point,-halfThickness);
                uv[i]=uv[n+i]=vertices[i].UV;
            }
            bool ccw=FrogPaper.Area(vertices)>0;
            var t0=new List<int>();var t1=new List<int>();var edgeAbove=new List<int>();var edgeBelow=new List<int>();
            for(int i=1;i<n-1;i++)
            {
                int a=ccw? i+1:i, b=ccw?i:i+1;
                t0.AddRange(new[]{0,a,b}); t1.AddRange(new[]{n,n+b,n+a});
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n,k=n*2+i*6;
                uv[k]=uv[k+2]=uv[k+4]=vertices[i].UV;
                uv[k+1]=uv[k+3]=uv[k+5]=vertices[j].UV;
                if(ccw)
                {
                    edgeAbove.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});
                    edgeBelow.AddRange(new[]{k+2,k+3,k+4,k+3,k+5,k+4});
                }
                else
                {
                    edgeAbove.AddRange(new[]{k+1,k,k+2,k+3,k+1,k+2});
                    edgeBelow.AddRange(new[]{k+3,k+2,k+4,k+5,k+3,k+4});
                }
            }
            var normals=new Vector3[n*8];for(int i=0;i<n;i++){normals[i]=Vector3.up;normals[n+i]=Vector3.down;}
            RefreshRim(p,normals,n,ccw);
            mesh.vertices=p;mesh.uv=uv;mesh.subMeshCount=4;
            SetEdgeDistances(mesh,part);
            mesh.SetTriangles(t0,0);mesh.SetTriangles(t1,1);mesh.SetTriangles(edgeAbove,2);mesh.SetTriangles(edgeBelow,3);
            mesh.normals=normals;mesh.RecalculateBounds();
            rotate.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=rotate.AddComponent<MeshRenderer>();
            var top=face.FrontUp?faceFront:faceBack;var bottom=face.FrontUp?faceBack:faceFront;
            // At battle scale each ply is subpixel. Alternating paint on the cut edges creates moiré.
            renderer.sharedMaterials=edge ? new[]{top,bottom,edge,edge} : new[]{top,bottom,top,bottom};
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            if (picking)
            {
                view.Collider=rotate.AddComponent<MeshCollider>();
                view.Collider.sharedMesh=mesh;
            }
            view.Mesh=mesh;view.Points=p;view.Normals=normals;view.UV=uv;
            view.TopIndexCount=t0.Count;view.BottomIndexCount=t1.Count;view.UpperEdgeIndexCount=edgeAbove.Count;view.CCW=ccw;view.Triangles=mesh.triangles;
            return view;
        }

        static void RefreshRim(Vector3[] p,Vector3[] normals,int n,bool ccw)
        {
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n,k=n*2+i*6;
                p[k]=p[i];p[k+1]=p[j];p[k+4]=p[n+i];p[k+5]=p[n+j];
                p[k+2]=(p[k]+p[k+4])*.5f;p[k+3]=(p[k+1]+p[k+5])*.5f;
                var edge=p[k+1]-p[k];
                var normal=new Vector3(edge.z,0,-edge.x).normalized*(ccw?1:-1);
                for(int l=0;l<6;l++)normals[k+l]=normal;
            }
        }

    }
}
