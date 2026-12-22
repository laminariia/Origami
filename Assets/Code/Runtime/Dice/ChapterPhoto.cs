using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        static readonly Vector3 PhotoHalf=new Vector3(.0625f,.07242f,.0303f);
        Camera photoCamera;
        Transform photoSource, photoPivot;
        Vector2 photoTurn, photoLast;
        bool photoDragging;
        float photoSince;

        Rect PhotoBounds()
        {
            if(!photoSource && roomRoots!=null)
                foreach(var root in roomRoots)
                    if(root && root.name=="В августе")
                    {
                        photoSource=root.transform.Find("Мама и я");
                        break;
                    }
            if(!photoSource || !photoSource.gameObject.activeInHierarchy) return default;
            var min=Vector2.positiveInfinity;
            var max=Vector2.negativeInfinity;
            for(int i=0;i<8;i++)
            {
                var corner=new Vector3((i&1)==0?-PhotoHalf.x:PhotoHalf.x,
                    (i&2)==0?0:2*PhotoHalf.y,(i&4)==0?-PhotoHalf.z:PhotoHalf.z);
                var p=lens.WorldToScreenPoint(photoSource.TransformPoint(corner));
                if(p.z<=lens.nearClipPlane) return default;
                var point=MousePoint(p);
                min=Vector2.Min(min,point);
                max=Vector2.Max(max,point);
            }
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }

        bool PhotoTarget()
        {
            var r=PhotoBounds();
            var screen=Viewport;
            if(r.width<=0 || !screen.Overlaps(r)) return false;
            Add(r,Cmd.Photo);
            bool hot=r.Contains(pointer);
            float size=(hot?39:25)+4*Mathf.Sin(4*ViewTime);
            var spark=new Rect(r.xMax-size*.7f,r.y-size*.25f,size,size);
            Comic.Paint(Grow(spark,4),Comic.Mark.Spark,Ink);
            Comic.Paint(spark,Comic.Mark.Spark,Gold);
            if(!hot) return false;
            Box(r,Fade(Gold,.14f));
            var frame=Grow(r,5);
            for(int x=-1;x<=1;x+=2)
            for(int y=-1;y<=1;y+=2)
            {
                var point=frame.center+new Vector2(x*frame.width,y*frame.height)*.5f;
                Line(point,point-Vector2.right*x*24,9,Ink);
                Line(point,point-Vector2.up*y*24,9,Ink);
                Line(point,point-Vector2.right*x*24,5,Gold);
                Line(point,point-Vector2.up*y*24,5,Gold);
            }
            var hint=new Rect(Mathf.Clamp(r.center.x-81,screen.x+8,screen.xMax-170),
                r.y>screen.y+62 && boardHint==0 && rollLife<=0?r.y-56:r.yMax+8,162,46);
            Comic.Plate(hint,Gold,3,Comic.Mark.Banner);
            Label(hint,"Осмотреть",22,Ink,strong);
            return true;
        }

        void BeginPhoto()
        {
            if(photoCamera || !photoSource) return;
            photoSince=ViewTime;
            photoTurn=Vector2.zero;
            photoCamera=new GameObject("В августе · осмотр").AddComponent<Camera>();
            photoCamera.transform.position=Vector3.up*100;
            photoCamera.clearFlags=CameraClearFlags.SolidColor;
            photoCamera.backgroundColor=Color.clear;
            photoCamera.allowHDR=false;
            var data=photoCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=false;
            data.renderShadows=false;
            photoCamera.targetTexture=new RenderTexture(1024,1024,24,RenderTextureFormat.ARGB32);
            photoCamera.aspect=1;
            photoCamera.nearClipPlane=.3f;
            photoCamera.farClipPlane=.8f;
            photoCamera.fieldOfView=22;
            var fill=new GameObject("Свет для снимка").AddComponent<Light>();
            fill.transform.SetParent(photoCamera.transform,false);
            fill.transform.localPosition=new Vector3(-.18f,.18f,.05f);
            fill.type=LightType.Point;
            fill.range=1.2f;
            fill.intensity=.2f;
            fill.color=new Color(1f,.96f,.9f);
            fill.shadows=LightShadows.None;
            photoPivot=new GameObject("Поворот").transform;
            photoPivot.SetParent(photoCamera.transform,false);
            photoPivot.localPosition=Vector3.forward*.55f;
            var copy=Instantiate(photoSource,photoPivot,false);
            copy.localPosition=Vector3.down*PhotoHalf.y;
            copy.localRotation=Quaternion.identity;
            copy.localScale=Vector3.one;
            foreach(var part in copy.GetComponentsInChildren<Renderer>())
                part.shadowCastingMode=ShadowCastingMode.Off;
        }

        void EndPhoto()
        {
            photoDragging=false;
            if(!photoCamera) return;
            var texture=photoCamera.targetTexture;
            photoCamera.enabled=false;
            photoCamera.targetTexture=null;
            texture.Release();
            Destroy(texture);
            Destroy(photoCamera.gameObject);
            photoCamera=null;
            photoPivot=null;
        }

        void PhotoPointer(Vector2 at,bool down,bool up)
        {
            if(down)
            {
                photoDragging=Hit(at).cmd!=Cmd.Close;
                photoLast=at;
            }
            if(!photoDragging) return;
            photoTurn+=(at-photoLast)*.5f;
            photoLast=at;
            if(up) photoDragging=false;
        }

        void PhotoKeys(Keyboard k,Gamepad pad)
        {
            var move=pad!=null?pad.leftStick.ReadValue()+pad.dpad.ReadValue():Vector2.zero;
            if(k!=null)
            {
                if(k.leftArrowKey.isPressed || k.aKey.isPressed) move.x--;
                if(k.rightArrowKey.isPressed || k.dKey.isPressed) move.x++;
                if(k.upArrowKey.isPressed || k.wKey.isPressed) move.y++;
                if(k.downArrowKey.isPressed || k.sKey.isPressed) move.y--;
            }
            photoTurn+=new Vector2(move.x,-move.y)*(135*Time.unscaledDeltaTime);
        }

        void TickPhoto()
        {
            photoTurn.y=Mathf.Clamp(photoTurn.y,-55,55);
            photoPivot.localRotation=Quaternion.AngleAxis(-photoTurn.y,Vector3.right)*
                Quaternion.AngleAxis(-photoTurn.x,Vector3.up);
        }

        void DrawPhoto()
        {
            var screen=Viewport;
            float age=ViewTime-photoSince;
            Box(screen,Fade(PrintBlack,.86f*Mathf.SmoothStep(0,1,age/.14f)));
            SettingButton(new Rect(screen.x+76,screen.y+76,68,58),"Esc",Cmd.Close,23);
            var old=GUI.matrix;
            Comic.Turn(new Vector2(720,350),0,Comic.Pop(age+.02f));
            GUI.DrawTexture(new Rect(360,0,720,720),photoCamera.targetTexture);
            GUI.matrix=old;
            Label(new Rect(220,690,1000,42),"Потяни, чтобы повернуть",21,Turquoise,strong);
            Label(new Rect(120,748,1200,48),"Это мы с мамой в августе. Тогда мы всё делали вместе.",28,Cream,strong);
            Label(new Rect(120,798,1200,48),"А сегодня она велела всё убрать. Куда же я дену целый город?",28,Cream,strong);
        }
    }
}
