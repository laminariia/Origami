using UnityEngine;

namespace Origami.Runtime.FirstPlayable
{
    public static partial class FrogPaper
    {
        // A rigid map from a convex 2D panel to its 3D plane. Distances are
        // expressed in half-sides until the final conversion to metres.
        public readonly struct Frame
        {
            public readonly Vector3 Origin, X, Z;
            public Vector3 Up => Vector3.Cross(Z,X);
            public Frame(Vector3 origin,Vector3 x,Vector3 z){Origin=origin;X=x;Z=z;}
            public static Frame Flat => new Frame(Vector3.zero,Vector3.right,Vector3.forward);
            public Vector3 Point(Vector2 p) => Origin+X*p.x+Z*p.y;
            public Frame Shift(Vector3 delta) => new Frame(Origin+delta,X,Z);

            public static Frame Rotate(Vector2 a,Vector2 normal,float angle)
            {
                var n=new Vector3(normal.x,0,normal.y);
                var push=(Mathf.Cos(angle)-1f)*n+Mathf.Sin(angle)*Vector3.up;
                return new Frame(-Vector2.Dot(a,normal)*push,
                    Vector3.right+normal.x*push,Vector3.forward+normal.y*push);
            }

            // The side midpoint lies on three spheres centered on the crease
            // intersection, lower corner and moving upper corner. Their
            // intersection keeps both gussets attached during the collapse.
            internal static Frame Triangle(float angle,int side,bool upper)
            {
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                var x=new Vector3(side*(1+c),2*s,2*(c-1))/(3-c);
                var z=upper ? new Vector3(side,s,c)-x : x-new Vector3(side,0,-1);
                return new Frame((Vector3.forward-z)*.5f,x*side,z);
            }

            // One rigid four-panel fan at each pocket corner. B and D rotate
            // around their creases. C is the exposed tip satisfying |C|²=2,
            // C·B=C·D=1. The positive branch opens the pocket outwards.
            internal static Frame Pocket(float angle,int side,Role role)
            {
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                var b=new Vector3(0,s,-c);
                if(role==Role.PocketBase)
                    return new Frame(-.25f*(Vector3.forward+b),Vector3.right,-b);
                var d=new Vector3(-.5f*(1+c),s*.70710678f,.5f*(1-c));
                var e=new Vector3(-1,0,1);
                float q=Mathf.Clamp01(Vector3.Dot(b,d));
                var tip=angle>=Mathf.PI-1e-5f ? new Vector3(1,0,1):
                    (b+d)/(1+q)+Mathf.Sqrt(2*q/(1+q))*Vector3.Cross(b,d).normalized;
                Vector3 x,z;
                if(role==Role.PocketLip){x=-d;z=e-d;}
                else if(role==Role.PocketInner){x=b-tip;z=-b;}
                else {x=-d;z=d-tip;}
                x.x*=side; z.x*=side;
                x*=side;
                var pivot=new Vector3(.25f*side,0,-.25f);
                return new Frame(pivot-.25f*side*x+.25f*z,x,z);
            }
        }
    }

    public static class FrogStanding
    {
        // A short strip of the original sheet rounds the outer bend, making
        // room for the inner plies. Two oppositely folded segments form a
        // spring. Every hinge carries all downstream segments when pressed.
        internal const float Bend=.05f;

        internal static FrogPaper.Frame Pose(FrogPaper.Role role,int side,float t,float compression)
        {
            float alpha=Mathf.Lerp(49f,16f,compression)*Mathf.Deg2Rad;
            float beta=Mathf.Lerp(10f,2f,compression)*Mathf.Deg2Rad;
            const float hinge=.125f;
            const float rear=.4330127f-hinge;

            // Solve pitch against the outer surfaces of the feet, allowing
            // for the different stack thicknesses at the nose and the toes.
            const float gap=FrogPaper.LayerGap/FrogPaper.Radius;
            float height=(hinge-Bend)*Mathf.Sin(alpha)+rear*Mathf.Sin(beta)+24*gap*Mathf.Cos(beta);
            float slope=.35f;
            for(int i=0;i<4;i++)
            {
                float drop=Bend*Mathf.Cos((alpha+slope)*.5f);
                slope=Mathf.Asin(2*(height+drop-11*gap*Mathf.Cos(slope)));
            }

            Vector3 Direction(float angle)=>new Vector3(0,Mathf.Sin(angle),Mathf.Cos(angle));
            var back=Direction(-slope*t);
            if(role==FrogPaper.Role.Back)
                return new FrogPaper.Frame(Vector3.zero,Vector3.right,back);
            if(role==FrogPaper.Role.Arm)
            {
                // Spread the two free halves of the upper triangle around
                // their common center line until the front tips touch down.
                var fold=FrogPaper.Recipe[(int)FrogPaper.Move.FrontRight];
                var tip=fold.Reflect(fold.Corner);
                float rise=(.5f-tip.y)*Mathf.Tan(slope)+11*gap;
                float angle=Mathf.Asin(rise/Mathf.Sqrt(tip.x*tip.x+225*gap*gap))-Mathf.Atan2(15*gap,tip.x);
                var normal=Vector3.Cross(back,Vector3.right);
                var axis=Vector3.right*Mathf.Cos(angle*t)-side*normal*Mathf.Sin(angle*t);
                return new FrogPaper.Frame(Vector3.zero,axis,back);
            }
            var spine=Direction((Mathf.PI-alpha-slope)*.5f*t);
            var mid=Direction((Mathf.PI-alpha)*t);
            var leg=Direction((Mathf.PI+beta)*t);
            if(role==FrogPaper.Role.Spine)
                return new FrogPaper.Frame(Vector3.zero,Vector3.right,spine);
            var knee=Bend*(mid-spine);
            if(role==FrogPaper.Role.Knee)
                return new FrogPaper.Frame(knee,Vector3.right,mid);
            return new FrogPaper.Frame(knee+hinge*(leg-mid),Vector3.right,leg);
        }
    }
}
