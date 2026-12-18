using UnityEngine;
namespace Origami.Runtime.FirstPlayable
{
    // Match backface culling, then interpolate UVs on the same triangles that are rendered.
    // PhysX normals can be world-facing and have no information about which paper side was printed.
    public static class PaperRayPick
    {
        public readonly struct Surface
        {
            public readonly Vector3 Point,Normal;
            public readonly Vector2 UV;
            public readonly float Distance;
            public readonly bool Front,Edge;
            public Surface(Vector3 point,Vector3 normal,Vector2 uv,float distance,bool front,bool edge)
            {Point=point;Normal=normal;UV=uv;Distance=distance;Front=front;Edge=edge;}
        }

        public static bool IntersectFacing(Ray ray,Vector3 a,Vector3 b,Vector3 c,out float distance,out Vector3 weight)
        {
            distance=0;weight=default;
            var ab=b-a;var ac=c-a;
            var p=Vector3.Cross(ray.direction,ac);
            float det=Vector3.Dot(ab,p);
            if(det<=1e-10f)return false;
            var t=ray.origin-a;
            float u=Vector3.Dot(t,p)/det;
            if(u<-.00001f||u>1.00001f)return false;
            var q=Vector3.Cross(t,ab);
            float v=Vector3.Dot(ray.direction,q)/det;
            if(v<-.00001f||u+v>1.00001f)return false;
            distance=Vector3.Dot(ac,q)/det;
            if(distance<=.000001f)return false;
            weight=new Vector3(1-u-v,u,v);
            return true;
        }
    }
}
