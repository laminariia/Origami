using Origami.Core.Dice;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        sealed class Rig
        {
            public Renderer[] paper;
            public Transform left, right, response, guardL, guardR, mendL, mendR, burst, petal, dart;
            public Quaternion restL, restR;
        }

        readonly Rig[] rigs = new Rig[6];
        MaterialPropertyBlock spotlight;
        static readonly int LiftId = Shader.PropertyToID("_Lift");
        int strikeAt;
        bool striking;

        void BindMotion(int i, GameObject model)
        {
            var rig = new Rig { paper=model.GetComponentsInChildren<MeshRenderer>() };
            rigs[i]=rig;
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name=="hind_L" || t.name=="wing_L" || t.name=="upper") rig.left=t;
                if (t.name=="hind_R" || t.name=="wing_R" || t.name=="lower") rig.right=t;
            }
            if (rig.left && rig.right)
            {
                rig.restL=rig.left.localRotation;
                rig.restR=rig.right.localRotation;
            }

            var response=Instantiate(Resources.Load<GameObject>("City/Stage/Response"),piazza.transform);
            ApplyCityPaper(response);
            foreach (var r in response.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode=ShadowCastingMode.Off;
            rig.response=response.transform;
            rig.guardL=rig.response.Find("GuardL");
            rig.guardR=rig.response.Find("GuardR");
            rig.mendL=rig.response.Find("MendL");
            rig.mendR=rig.response.Find("MendR");
            rig.burst=rig.response.Find("Burst");
            rig.petal=rig.response.Find("Petal");
            rig.dart=rig.response.Find("Dart");
            response.SetActive(false);
        }

        void StageChanges(Battle before)
        {
            strikeAt=-1;
            striking=false;
            if (actorFx<0 || !Battle.Offensive(Book.Get(playedItem).Aim)) return;
            // Do not roll a second random target or play an attack when the card only charges.
            for (int j=0;j<before.Opponents.Length;j++)
            {
                var old=before.Opponents[j];
                var next=Field.Opponents[j];
                if (old.hp==next.hp && old.shield==next.shield && old.blot==next.blot &&
                    old.weak==next.weak && old.crease==next.crease) continue;
                strikeAt=j+(before.enemy?0:3);
                striking=true;
                break;
            }
        }

        void Pose(int i, Figure figure, float scale)
        {
            bool foe=i>=3;
            var rig=rigs[i];
            bool actor=impact>0 && actorFx==i;
            bool changed=impact>0 && (affected & (1<<i))!=0;
            var old=changed ? (foe?hitBefore.foes:hitBefore.heroes)[i%3] : figure;
            bool hit=old.hp>figure.hp;
            bool healed=old.hp<figure.hp;
            bool blocked=actorFx>=0 && old.shield>figure.shield;
            bool guarded=figure.shield>old.shield;
            bool attacking=actor && striking;
            bool leap=attacking && (playedItem==Item.Hop || playedItem==Item.Leap);
            float wind=Mathf.Clamp01((1-impact)/.34f);
            float after=Mathf.Clamp01(1-impact/.66f);
            float ease=Mathf.SmoothStep(0,1,after);
            float punch=Mathf.Sin(Mathf.PI*after);
            float load=actor ? Mathf.Sin(Mathf.PI*wind) : 0;
            float thrust=attacking ? Mathf.SmoothStep(0,1,(wind-.34f)/.66f)*(1-ease) : 0;
            float kick=(hit?1:blocked?.38f:0)*Mathf.Sin(after*7.4f)*(1-after);
            float unfold=healed ? punch : 0;
            float lift=emphasis[i];
            float select=!foe&&i==focus&&!Field.enemy&&!actor&&inspecting<0?
                Mathf.Sin(Mathf.PI*Mathf.Clamp01((ViewTime-focusAt)/.32f)):0;
            float idle=Mathf.Sin(ViewTime*2.7f+i*1.31f);
            float standing=figure.Alive ? 1 : old.Alive ? 1-ease : 0;
            var direction=new Vector3(0,0,foe?-1:1);
            var position=bases[i];
            float yaw=(foe?180:0)-position.x*(foe?-9:9);
            if (attacking)
            {
                var delta=bases[strikeAt]-position;
                direction=delta.normalized;
                yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,
                    Mathf.Max(load,thrust));
                float reach=leap ? Mathf.Max(.4f,delta.magnitude-1.11f) : .59f;
                position+=direction*(thrust*reach-load*.10f);
                position.y=leap ? .94f*4*thrust*(1-thrust)+.13f*thrust : .16f*thrust;
            }
            else if (actor)
            {
                // A tool or a buff gets a compact nod, leaving the actor at its station.
                position.y=.075f*load;
            }
            position.y+=.135f*select;
            yaw+=select*9;
            position-=direction*kick*.29f;
            float compression=leap ? load : 0;
            float height=(.15f+.85f*standing)*(1+.014f*idle-.32f*compression+.16f*unfold);
            float lean=thrust*18-kick*25+lift*3+idle*1.4f+load*(leap?-11:9);
            if(figure.kind==Kind.Helper)position.y+=.08f*scale*Mathf.Abs(Mathf.Sin(lean*Mathf.Deg2Rad));
            var root=actors[i];
            root.SetLocalPositionAndRotation(position,Quaternion.Euler(0,yaw,0)*Quaternion.Euler(lean,0,kick*7));
            root.localScale=new Vector3(1+.12f*compression,height,1)*scale*(1+.07f*lift+.06f*select);
            if (figure.kind==Kind.Frog) pressFrog?.Invoke(compression);
            if (rig.left && rig.right)
            {
                if (figure.kind==Kind.Frog)
                {
                    var fold=Quaternion.Euler(28*compression-18*thrust+idle,0,0);
                    rig.left.localRotation=rig.restL*fold;
                    rig.right.localRotation=rig.restR*fold;
                }
                else
                {
                    float angle=figure.kind==Kind.Crane ? 4*idle+28*load-18*thrust+15*unfold :
                        1.3f*idle+16*load-6*thrust+8*kick;
                    rig.left.localRotation=rig.restL*Quaternion.Euler(0,0,angle);
                    rig.right.localRotation=rig.restR*Quaternion.Euler(0,0,-angle);
                }
            }

            footprints[i]=new Vector4(position.x,position.z,1/(1+position.y*4),lift);
            float light=lift*.67f+select*.26f+load*.52f+(blocked || hit || healed ? punch*.82f : 0);
            spotlight.SetFloat(LiftId,light);
            foreach (var r in rig.paper) if (r.enabled) r.SetPropertyBlock(spotlight);
            bool incoming=changed && striking && actorFx>=0 && (actorFx<3)!=foe;
            bool show=changed && (incoming || hit || healed || guarded || blocked ||
                old.blot!=figure.blot || old.crease!=figure.crease || old.weak!=figure.weak || old.power!=figure.power);
            rig.response.gameObject.SetActive(show);
            if (show) Respond(rig,position,wind,after,incoming,hit,healed,guarded,blocked);
        }

        static void FoldPair(Transform left, Transform right, bool visible, float open, float size)
        {
            left.gameObject.SetActive(visible);
            right.gameObject.SetActive(visible);
            if (!visible) return;
            left.localRotation=Quaternion.Euler(0,open,0);
            right.localRotation=Quaternion.Euler(0,-open,0);
            left.localScale=right.localScale=Vector3.one*size;
        }

        void Respond(Rig rig, Vector3 position, float wind, float after, bool incoming, bool hit,
            bool healed, bool guarded, bool blocked)
        {
            var point=position+Vector3.up*.64f;
            var stage=piazza.transform;
            var at=point-stage.InverseTransformDirection(lens.transform.forward)*.91f;
            rig.response.SetPositionAndRotation(stage.TransformPoint(at),lens.transform.rotation);
            float arrive=Mathf.SmoothStep(0,1,wind);
            float fade=1-Mathf.SmoothStep(0,1,(after-.57f)/.43f);
            float bloom=Mathf.Sin(Mathf.PI*after);
            FoldPair(rig.guardL,rig.guardR,blocked || guarded,84*(1-arrive)+after*(blocked?76:24),
                (blocked?1:.92f)*arrive*fade);
            FoldPair(rig.mendL,rig.mendR,healed,86*(1-bloom),bloom);
            rig.burst.gameObject.SetActive(hit && after>0);
            if (hit && after>0)
            {
                rig.burst.localScale=Vector3.one*((.52f+after)*fade);
                rig.burst.localRotation=Quaternion.Euler(0,0,after*47);
            }
            bool status=!hit && !healed && !blocked && !guarded;
            rig.petal.gameObject.SetActive(status && after>0);
            if (status && after>0)
            {
                rig.petal.localPosition=new Vector3(.40f,.48f*after,0);
                rig.petal.localRotation=Quaternion.Euler(0,0,after*137);
                rig.petal.localScale=Vector3.one*bloom;
            }
            bool flight=incoming && playedItem!=Item.Hop && playedItem!=Item.Leap && wind>.12f && after<=0;
            rig.dart.gameObject.SetActive(flight);
            if (flight)
            {
                var start=bases[actorFx]+Vector3.up*.76f;
                var dir=point-start;
                float t=Mathf.Clamp01((wind-.12f)/.88f);
                rig.dart.SetPositionAndRotation(stage.TransformPoint(start+dir*t+Vector3.up*(t*(1-t)*1.6f)),
                    stage.rotation*Quaternion.LookRotation(dir,Vector3.up));
            }
        }
    }
}
