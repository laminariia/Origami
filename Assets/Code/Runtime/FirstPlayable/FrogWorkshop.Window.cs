using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Origami.Runtime.FirstPlayable
{
    public sealed partial class FrogWorkshop
    {
        [SerializeField] bool showSunbeams=true;
        MeshRenderer shafts,contact;
        Mesh lightPlane;
        Light windowLight;
        Texture originalWindow;
        RenderTexture windowMask;

        // Feather the outside of the existing projection once. The sun and
        // the airborne light read this same cookie, even as the camera moves.
        void PrepareMask(Light sun,Material air)
        {
            windowLight=sun;
            originalWindow=sun.cookie;
            windowMask=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {
                name="Оконный свет",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            var previous=RenderTexture.active;
            try
            {
                Graphics.Blit(originalWindow,windowMask,air,1);
                sun.cookie=windowMask;
            }
            finally{RenderTexture.active=previous;}
        }

        ReflectionProbe roomReflection;
        AmbientMode previousMode;
        SphericalHarmonicsL2 previousAmbient;

        // Diffuse irradiance only. Sky and warm wood illuminate opposite
        // sides of a fold, even inside the sun's shadow.
        void PrepareRoom(Light sun)
        {
            previousMode=RenderSettings.ambientMode;
            previousAmbient=RenderSettings.ambientProbe;
            var irradiance=new SphericalHarmonicsL2();
            irradiance.AddAmbientLight(new Color(.089f,.072f,.078f));
            irradiance.AddDirectionalLight(new Vector3(-.72f,.66f,.2f).normalized,
                new Color(.64f,.81f,1f),.258f);
            irradiance.AddDirectionalLight(Vector3.up,new Color(.89f,.91f,1f),.084f);
            irradiance.AddDirectionalLight(Vector3.down,new Color(1f,.49f,.23f),.246f);
            RenderSettings.ambientMode=AmbientMode.Custom;
            RenderSettings.ambientProbe=irradiance;

            // Static, prefiltered window and room. URP chooses the specular
            // mip per surface. No live cubemap or extra camera per frame.
            var room=Resources.Load<Cubemap>("AtelierRoom");
            if(!room)return;
            var probe=new GameObject("Отражение мастерской");
            probe.transform.SetParent(sun.transform,false);
            probe.transform.SetPositionAndRotation(new Vector3(0,.24f,0),Quaternion.identity);
            roomReflection=probe.AddComponent<ReflectionProbe>();
            roomReflection.mode=ReflectionProbeMode.Custom;
            roomReflection.customBakedTexture=room;
            roomReflection.boxProjection=true;
            roomReflection.center=new Vector3(.33f,.08f,-.125f);
            roomReflection.size=new Vector3(3.62f,2.1f,2.45f);
            roomReflection.blendDistance=.08f;
            roomReflection.intensity=.87f;
        }

        void PrepareWindow()
        {
            // The workshop's window is a directional cookie. Reuse its panes and foliage.
            foreach(var sun in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if(sun.type!=LightType.Directional||!sun.cookie||
                   !sun.TryGetComponent(out UniversalAdditionalLightData data))continue;
                data.lightCookieSize=new Vector2(.51f,.46f);
                data.lightCookieOffset=new Vector2(.012f,-.008f);
                sun.transform.rotation=Quaternion.Euler(42,116,0);
                sun.color=new Color(1f,.913f,.786f);
                sun.intensity=1.94f;
                sun.shadowStrength=.98f;
                sun.shadowNormalBias=.035f;
                data.softShadowQuality=SoftShadowQuality.Medium;
                var shader=Resources.Load<Shader>("WindowAir");
                if(!shader||!shader.isSupported)return;
                PrepareRoom(sun);
                lightPlane=new Mesh {name="Плоскость света"};
                lightPlane.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),
                    new Vector3(1,0,1),new Vector3(1,0,-1)};
                lightPlane.triangles=new[]{0,1,2,0,2,3};
                MeshRenderer Plane(string title,Vector3 position,Vector3 scale,float density)
                {
                    var obj=new GameObject(title);
                    obj.transform.SetParent(sun.transform,false);
                    obj.transform.SetPositionAndRotation(position,Quaternion.identity);
                    obj.transform.localScale=scale;
                    obj.AddComponent<MeshFilter>().sharedMesh=lightPlane;
                    var renderer=obj.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    renderer.sharedMaterial=new Material(shader);
                    renderer.sharedMaterial.SetFloat("_Density",density);
                    return renderer;
                }
                shafts=Plane("Свет в воздухе",Vector3.up*.076f,new Vector3(.6f,1,.48f),.083f);
                PrepareMask(sun,shafts.sharedMaterial);
                shafts.enabled=showSunbeams;
                contact=Plane("Тень под фигуркой",homePosition+Vector3.up*.000055f,
                    new Vector3(.059f,1,.049f),.38f);
                contact.sharedMaterial.EnableKeyword("CONTACT");
                contact.enabled=Preview&&Cue!=Lesson.Welcome;
                return;
            }
        }

        void ReleaseWindow()
        {
            foreach(var plane in new[]{shafts,contact})
            {
                if(!plane)continue;
                Destroy(plane.sharedMaterial);
                Destroy(plane.gameObject);
            }
            if(roomReflection)Destroy(roomReflection.gameObject);
            if(windowLight)
            {
                windowLight.cookie=originalWindow;
                RenderSettings.ambientMode=previousMode;
                if(previousMode==AmbientMode.Custom)RenderSettings.ambientProbe=previousAmbient;
            }
            if(windowMask)Destroy(windowMask);
            if(lightPlane)Destroy(lightPlane);
        }
    }
}
