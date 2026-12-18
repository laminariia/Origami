using System;
using System.IO;
using System.Linq;
using Origami.Runtime.FirstPlayable;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Tool=Origami.Runtime.FirstPlayable.PaperInk.Tool;

namespace Origami.Tests.FirstPlayable
{
    public static class FirstPlayableScene
    {
        public const string ScenePath="Assets/Scenes/FirstPlayable/FrogWorkshop.unity";
        const string Art="Assets/Design/FirstPlayable/Atelier/";
        const string Mats=Art+"Materials/";
        const string Type="Assets/Design/FirstPlayable/Lettering/";
        static readonly string[] Hues={"DD5342","118884","86AF30"};
        static Color Tint(string hex) => ColorUtility.TryParseHtmlString("#"+hex,out var c)?c:throw new ArgumentException(hex);
        static Texture2D Map(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Surface/"+name+".png");

        static Material Surface(string name,int hue=-1)
        {
            string key=name+(hue<0?"":hue.ToString());
            string path=Mats+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find(name=="Drawing"?"Origami/Pressed paper":"Universal Render Pipeline/Lit");
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader "+name);
            if(!m){m=new Material(shader); AssetDatabase.CreateAsset(m,path);}
            m.shader=shader;
            string hex=name switch {
                "Oak"=>"E3AB75","Walnut"=>"874C2C","Linen"=>"699998","Binding"=>"2E6462",
                "Thread"=>"FFE6B7","Maple"=>"FFD297","Felt"=>"935F44","Brass"=>"EBAF58",
                "Lacquer"=>"FDB930","Cedar"=>"E9B681","Graphite"=>"373336","Rubber"=>"F89383",
                "Ivory"=>"FFF5DE","Ink" or "Grip" or "FeltTip"=>Hues[Math.Max(0,hue)],
                "Sleeve"=>"25636F","Print"=>"FFEDCF","Washi"=>hue==1?"369B9E":"DA604C",
                "Core"=>"B68053","Steel"=>hue==0?"E25841":"BCC9C8","Paper"=>"FFF4DB",
                "Terracotta"=>"D85B4A","Sage"=>"6EAAA2","Ochre"=>"F2AD33","Wool"=>"D6473F",
                "Coral"=>"F57353","Jade"=>"339687","Ceramic"=>"FFF0D5","Glaze"=>"186867",
                "Clay"=>"CA6341","Soil"=>"553021","Leaf"=>"37804E","LeafLight"=>"8AB754",
                "Stem"=>"70AD53","Enamel"=>"1D6157","Porcelain"=>"FFF2DC","Bulb"=>"FFE7A8",
                "Cord"=>"482E26","Drawing"=>"FFFFFF",_=>throw new Exception("Unknown finish "+name)
            };
            var c=Tint(hex);
            if(name=="FeltTip")c*=.75f;
            m.SetColor("_BaseColor",c);
            if(name=="Drawing")m.SetTexture("_Grain",Map("Fibres"));
            else
            {
                m.SetFloat("_Metallic",name=="Brass"||name=="Steel"&&hue<0?.84f:.0f);
                m.SetFloat("_Smoothness",name switch{
                    "Wool" or "Linen" or "Felt" or "Paper" or "Rubber" or "FeltTip"=>.14f,
                    "Glaze" or "Lacquer" or "Brass" or "Enamel" or "Steel" or "Ink"=>.69f,
                    "Grip" or "Ivory" or "Leaf" or "LeafLight"=>.48f, _=>.30f});
                string tex=name switch{"Oak" or "Maple"=>"Oak","Linen" or "Felt" or "Wool"=>"Linen",_=>null};
                if(tex!=null){
                    m.SetTexture("_BaseMap",Map(tex));m.SetTexture("_BumpMap",Map(tex+"Normal"));
                    m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",tex=="Oak"?.52f:.66f);
                    m.SetTextureScale("_BaseMap",name=="Linen"?new Vector2(3.2f,2.6f):Vector2.one);
                }
                if(name=="Bulb"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Tint("FFE9BC")*3);}
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Group(string label,Transform parent,Vector3 position,float angle=0)
        {
            var tr=new GameObject(label).transform;
            tr.SetParent(parent,false);tr.localPosition=position*.001f;tr.localRotation=Quaternion.Euler(0,angle,0);
            return tr;
        }

        static Transform Place(string name,Transform parent,float x,float y,float z,float yaw=0,int hue=-1)
        {
            var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".fbx");
            if(!fbx)throw new FileNotFoundException(name);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(fbx,parent);
            var t=go.transform;
            t.localPosition=new Vector3(x,y,z)*.001f;t.localRotation=Quaternion.Euler(0,yaw,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            foreach(var r in go.GetComponentsInChildren<MeshRenderer>()){
                r.sharedMaterials=r.sharedMaterials.Select(m=>{
                    var slot=m.name.Replace("MAT_","");
                    return Surface(slot,slot is "Ink" or "FeltTip" or "Grip" or "Steel" or "Washi"?hue:-1);
                }).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            return t;
        }

        static void ToolAt(Transform tray,Tool type,string model,string label,float x,float z,int hue=-1)
        {
            var t=Group(label,tray,new Vector3(x,2.55f,z)); t.gameObject.layer=WorkshopToolProp.PickLayer;
            var view=Place(model,t,0,0,0,0,hue);
            var b=view.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            var col=t.gameObject.AddComponent<BoxCollider>();col.center=b.center;
            col.size=b.size+new Vector3(.003f,.001f,.002f);
            var prop=t.gameObject.AddComponent<WorkshopToolProp>();
            prop.Configure(type,hue>=0?(Color32)Tint(Hues[hue]):default,label,view);
            if(hue>=0){
                var cap=Place("Cap",t,0,0,-84,0,hue);
                var capBounds=cap.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                var extra=t.gameObject.AddComponent<BoxCollider>();extra.center=cap.localPosition+capBounds.center;extra.size=capBounds.size;
            }
        }

        static void Room(Transform root){
            Place("Desk",root,0,0,0);
            Place("Mat",root,-4,0,0,-1);
            var tray=Group("Инструменты",root,new Vector3(237,0,-7),-5);
            Place("Tray",tray,0,0,0);
            ToolAt(tray,Tool.Pencil,"Pencil","Карандаш",-32,0);
            ToolAt(tray,Tool.Eraser,"Eraser","Ластик",8,85);
            ToolAt(tray,Tool.Marker,"Marker","Коралловый",-12,10,0);
            ToolAt(tray,Tool.Marker,"Marker","Бирюзовый",8,10,1);
            ToolAt(tray,Tool.Marker,"Marker","Яблочный",28,10,2);
            Place("Pincushion",root,219,0,147,11);
            Place("Tape",root,-231,0,23,23);
            Place("Tape",root,-246,14.18f,24,-15,1);
            Place("Swatches",root,-244,0,-78,-13);
            Place("Clip",root,-152,4.1f,-34,61,0);
            Place("Clip",root,-166,4.1f,-7,34);
            Place("Crane",root,-147,4.08f,92,42);
            Place("Plant",root,-265,0,137,28);
            Place("Cup",root,116,0,222,22);
            if(File.Exists(Art+"Lamp.fbx"))Place("Lamp",root,-107,0,264,-24);
        }

        static void Lighting(Camera camera)
        {
            var sun=new GameObject("Свет из окна").AddComponent<Light>();
            sun.type=LightType.Directional;sun.intensity=1.48f;sun.color=Tint("FFE4BF");
            sun.transform.rotation=Quaternion.Euler(49,122,0);
            sun.shadows=LightShadows.Soft;sun.shadowStrength=.83f;
            sun.shadowBias=.035f;sun.shadowNormalBias=.13f;sun.shadowNearPlane=.02f;
            var ld=sun.GetUniversalAdditionalLightData();ld.usePipelineSettings=false;
            sun.cookie=Map("Window");ld.lightCookieSize=new Vector2(.88f,.78f);
            RenderSettings.sun=sun;
            RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Tint("B8CFE2");RenderSettings.ambientEquatorColor=Tint("AC9D8F");
            RenderSettings.ambientGroundColor=Tint("87584A");
            var fill=new GameObject("Отражение от стены").AddComponent<Light>();
            fill.type=LightType.Directional;fill.intensity=.30f;fill.color=Tint("B6DAFF");
            fill.transform.rotation=Quaternion.Euler(42,-48,0);
            var light=new GameObject("Лампа • тёплый свет").AddComponent<Light>();
            light.type=LightType.Point;light.range=.36f;light.intensity=.007f;
            light.color=Tint("FFD18B");light.transform.position=new Vector3(-.097f,.147f,.16f);
            var data=camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
            var volume=new GameObject("Цвет и оптика").AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=5;
            string path=Art+"Daylight.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
            T Effect<T>() where T:VolumeComponent{
                if(!profile.TryGet<T>(out var e)){e=profile.Add<T>();e.name=typeof(T).Name;AssetDatabase.AddObjectToAsset(e,profile);}
                EditorUtility.SetDirty(e);return e;
            }
            Effect<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var color=Effect<ColorAdjustments>();color.contrast.Override(7); color.saturation.Override(5);color.postExposure.Override(.04f);
            var vignette=Effect<Vignette>();vignette.intensity.Override(.235f);vignette.smoothness.Override(.54f);
            var bloom=Effect<Bloom>();bloom.threshold.Override(1.13f);bloom.intensity.Override(.18f);
            EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);volume.sharedProfile=profile;
        }

        public static void OpenForUser(){EditorSceneManager.OpenScene(ScenePath);EditorApplication.isPlaying=true;}
        public static void Build()
        {
            if(!AssetDatabase.IsValidFolder(Mats.TrimEnd('/')))AssetDatabase.CreateFolder(Art.TrimEnd('/'),"Materials");
            foreach(string tex in new[]{"OakNormal","LinenNormal","Fibres","Window"}){
                var ti=(TextureImporter)AssetImporter.GetAtPath(Art+"Surface/"+tex+".png");
                if(tex.EndsWith("Normal"))ti.textureType=TextureImporterType.NormalMap;
                ti.sRGBTexture=false;
                if(tex=="Window")ti.wrapMode=TextureWrapMode.Clamp;
                if(EditorUtility.IsDirty(ti))ti.SaveAndReimport();
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Камера • рабочий стол").AddComponent<Camera>();
            camera.tag="MainCamera";camera.gameObject.AddComponent<AudioListener>();
            camera.transform.position=new Vector3(.003f,.439f,-.265f);
            camera.transform.LookAt(new Vector3(0,.004f,-.006f),Vector3.up);
            camera.fieldOfView=43;camera.nearClipPlane=.012f;camera.farClipPlane=1.15f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Tint("704638");camera.allowHDR=true;
            Room(Group("Мастерская",null,Vector3.zero));Lighting(camera);
            var app=Group("Оригами",null,new Vector3(0,4.04f,0)).gameObject.AddComponent<FrogWorkshop>();
            app.Configure(camera,Surface("Drawing"));
            var so=new SerializedObject(app);
            foreach(string name in new[]{"Display","Text","Strong"}){
                var f=so.FindProperty("font"+name);
                if(f!=null)f.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Font>(Type+"Workshop"+name+".ttf");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{Mats.TrimEnd('/')}))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id)));
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
        }
    }
}
