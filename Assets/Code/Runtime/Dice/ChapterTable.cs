using System.Collections;
using Origami.Core.Dice;
using Origami.Runtime.Sunroom;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        TrayRoll tray;
        Camera seat;
        GameObject[] roomRoots;
        Transform landmarks;
        Texture2D boardMarks;
        bool roomVisible, moving, closeView, mapRules;
        float lean, unfolded;
        int destination;

        bool AtLake => !title && run?.tabletop==true;
        bool Awarded => AtLake && run.page==Page.Victory;
        bool Unfolding => AtLake && (InFight ? unfolded<1 : !Awarded && unfolded>0);
        bool TableMoving => moving || Unfolding;
        bool ChoosingStop => AtLake && roomVisible && tray.isActiveAndEnabled && run.page==Page.Map && !ShowingLevel && !ShowingShop &&
            !wardrobe && !pause && !manual && !settings && !mapRules && !planOpen && !TableMoving;
        Transform Route => tray.spaces[0].parent;

        void SitDown()
        {
            unfolded=0;
            mapRules=false;
            closeView=run.travel>0;
            lean=closeView?1:0;
            if (!tray) StartCoroutine(LoadRoom());
            else if (roomVisible) RestorePiece();
            else ShowRoom(true);
        }

        IEnumerator LoadRoom()
        {
            loading=true;
            SetStage(false);
            lens.gameObject.SetActive(false);
            yield return SceneManager.LoadSceneAsync("AstraFirstPerson",LoadSceneMode.Additive);
            var view=FindFirstObjectByType<SeatedView>();
            tray=FindFirstObjectByType<TrayRoll>();
            seat=view.GetComponent<Camera>();
            seat.enabled=false;
            if (seat.TryGetComponent<AudioListener>(out var listener)) listener.enabled=false;
            roomRoots=seat.gameObject.scene.GetRootGameObjects();
            tray.Guided=true;
            landmarks=Route.parent.Find("Бумажные ориентиры");
            boardMarks=Resources.Load<Texture2D>("City/BoardMarks");
            lens.gameObject.SetActive(true);
            ShowRoom(true);
            loading=false;
            UpdateStage();
        }

        void RestorePiece()
        {
            if (!AtLake) { tray.PlaceAt(0); return; }
            tray.PlaceAt(run.space);
            if (run.travel>0) tray.ShowFace(run.travel);
            destination=run.Reach;
        }

        void ShowRoom(bool show)
        {
            if (!tray || roomVisible==show) return;
            roomVisible=show;
            foreach (var root in roomRoots) root.SetActive(show);
            // Re-create the physics pose after the room's rigid bodies have rejoined the scene.
            if (show) RestorePiece();
            SceneManager.SetActiveScene(show?seat.gameObject.scene:gameObject.scene);
            lens.nearClipPlane=show?seat.nearClipPlane:.3f;
            lens.farClipPlane=show?seat.farClipPlane:1000;
        }

        void ThrowAtTable()
        {
            if (!ChoosingStop || run.travel!=0 || run.space==run.Gate) return;
            int toss=Battle.Roll(run.seed,run.crowns,false,run.space,int.MaxValue);
            if (!tray.ThrowDie(toss, tutorial:run.space==0)) return;
            closeView=false;
            Sound(Cue.Roll);
            StartCoroutine(FinishTravel(true));
        }

        void MoveOnBoard(int to)
        {
            if (!ChoosingStop || !run.CanLand(to) || !tray.WalkTo(to)) return;
            destination=to;
            Sound(Cue.Jump);
            StartCoroutine(FinishTravel(false));
        }

        IEnumerator FinishTravel(bool rolling)
        {
            moving=true;
            int last=tray.Space;
            while (tray.Busy)
            {
                if (last!=tray.Space)
                {
                    last=tray.Space;
                    Sound(Cue.Land);
                }
                yield return null;
            }
            if (rolling)
            {
                if (run.RollTravel(tray.LastRoll))
                {
                    destination=run.Reach;
                    Sound(Cue.Drop);
                    Save();
                    closeView=true;
                }
                else Say("Кубик встал на ребро. Брось ещё раз.");
            }
            else
            {
                RememberLevels();
                if (tray.Space==destination && run.Land(destination))
                {
                    Sound(Journey.StopAt(destination)==StopKind.Coin ? Cue.Coins : Cue.Land);
                    chosen=null;
                    if (run.page==Page.Upgrade) OpenPress();
                    ShowLevels();
                    Save();
                }
                else RestorePiece();
                closeView=false;
            }
            moving=false;
            spots.Clear();
        }

        bool TableKeys(Keyboard k,Gamepad pad)
        {
            int side=k?.rightArrowKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true?1:
                k?.leftArrowKey.wasPressedThisFrame==true || pad?.leftShoulder.wasPressedThisFrame==true?-1:0;
            if (side!=0 && run.travel>0)
            {
                int next=destination+side;
                if (run.CanLand(next)) destination=next;
                padSpot=-1;
                return true;
            }
            if (k?.spaceKey.wasPressedThisFrame!=true &&
                (padSpot>=0 || k?.enterKey.wasPressedThisFrame!=true && pad?.buttonSouth.wasPressedThisFrame!=true))
                return false;
            var cmd=run.space==run.Gate?Cmd.Enter:run.travel==0?Cmd.Throw:Cmd.Land;
            Dispatch(new Spot(default,cmd,destination));
            return true;
        }

        const float CityScale=.024f;
        Vector3 fightEye;
        Quaternion fightRotation;
        Matrix4x4 fightProjection;

        void PreparePiazza()
        {
            // The freestanding city has an infinite canal. At the table its shoreline is the printed map.
            foreach (var mesh in skyline)
            {
                switch (mesh.name)
                {
                    case "Canal": case "Island": case "Ripples": case "Hills":
                    case "Ferries": case "Folded leaves": case "Petals": case "Orchard":
                        mesh.enabled=!AtLake;
                        break;
                    case "Page": case "Gilt": case "Folio":
                        mesh.transform.localScale=AtLake ? new Vector3(.73f,1,.8f) : Vector3.one;
                        break;
                    case "Quay":
                        mesh.transform.localScale=AtLake ? new Vector3(.55f,1,.41f) : Vector3.one;
                        mesh.transform.localPosition=AtLake ? Vector3.forward*2.25f : Vector3.zero;
                        break;
                    default:
                        mesh.transform.localScale=AtLake ? Vector3.one*.81f : Vector3.one;
                        break;
                }
            }
            piazza.GetComponentInChildren<Light>(true).enabled=!AtLake;
            if (!AtLake)
            {
                piazza.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                piazza.transform.localScale=Vector3.one;
            }
        }

        void OpenCity()
        {
            var centre=Route.TransformPoint(new Vector3(0,.0135f,0));
            if (InFight)
            {
                fightEye=centre+Route.rotation*lens.transform.position*CityScale;
                fightRotation=Route.rotation*lens.transform.rotation;
                fightProjection=lens.projectionMatrix;
            }
            float t=Mathf.SmoothStep(0,1,unfolded);
            float lift=Mathf.SmoothStep(0,1,(unfolded-.18f)/.72f);
            var anchor=tray.spaces[run.space].position;
            var stage=piazza.transform;
            stage.SetPositionAndRotation(Vector3.Lerp(anchor,centre,t),Route.rotation);
            stage.localScale=new Vector3(.01f+.99f*t,.002f+.998f*lift,.01f+.99f*t)*CityScale;
            if (landmarks) landmarks.gameObject.SetActive(unfolded<.28f);
            FrameBoard();
            lens.transform.SetPositionAndRotation(Vector3.Lerp(lens.transform.position,fightEye,t),
                Quaternion.Slerp(lens.transform.rotation,fightRotation,t));
            lens.projectionMatrix=MixView(lens.projectionMatrix,fightProjection,t);
        }

        void FrameBoard()
        {
            float t=Mathf.SmoothStep(0,1,lean);
            var rot=Quaternion.Euler(58,0,0);
            var pos=Route.position-rot*Vector3.forward*.59f;
            lens.orthographic=false;
            lens.transform.SetPositionAndRotation(Vector3.Lerp(seat.transform.position,pos,t),
                Quaternion.Slerp(seat.transform.rotation,rot,t));
            float fov=2*Mathf.Atan(Screen.height/(Scale*1880))*Mathf.Rad2Deg;
            var close=Matrix4x4.Perspective(fov,lens.aspect,lens.nearClipPlane,lens.farClipPlane);
            close.m12=-128*Scale/Screen.height;
            var seated=seat.projectionMatrix;
            // Keep the near edge of the printed route above the hand of cards.
            if (!title) seated.m12-=(148*Scale+2*Margin.y)/Screen.height;
            lens.projectionMatrix=MixView(seated,close,t);
        }

        static Matrix4x4 MixView(Matrix4x4 a,Matrix4x4 b,float t)
        {
            a.m00=Mathf.Lerp(a.m00,b.m00,t);
            a.m11=Mathf.Lerp(a.m11,b.m11,t);
            a.m02=Mathf.Lerp(a.m02,b.m02,t);
            a.m12=Mathf.Lerp(a.m12,b.m12,t);
            return a;
        }
    }
}
