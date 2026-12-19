using System;
using System.IO;
using System.Linq;
using Origami.Runtime.Astra;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class SeatedTableBuilder
{
    const string Art = "Assets/Design/FirstPlayable/Atelier/";
    const string Main = "Assets/Scenes/Main.unity";
    const string Frog = "Assets/Scenes/FirstPlayable/FrogWorkshop.unity";
    const float Desk = .74f;
    static Transform root;

    static Material Finish(string id)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/" + id + ".mat");
        return m ? m : throw new InvalidDataException(id);
    }

    static Transform Part(string name, Vector3 pos, Vector3 size, string finish,
        PrimitiveType shape = PrimitiveType.Cube, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = Finish(finish);
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
    }

    static Transform Model(string name, float x, float y, float z, float angle, float scale = 1, int hue = 0)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        go.transform.localPosition = new Vector3(x,y,z);
        go.transform.localRotation = Quaternion.Euler(0, angle, 0);
        go.transform.localScale = Vector3.one * scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string key = m.name.Replace("MAT_", "");
                if (key is "Ink" or "FeltTip" or "Grip" or "Steel") key += hue;
                if (key == "Washi" && hue == 1) key += 1;
                return Finish(key);
            }).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        return go.transform;
    }

    public static void Assemble()
    {
        var scene = EditorSceneManager.OpenScene(Main);
        var camera = Camera.main;
        if (!camera || camera.gameObject.scene != scene) throw new InvalidDataException(Main);
        var old = GameObject.Find("Window seat");
        if (old) Object.DestroyImmediate(old);
        root = new GameObject("Window seat").transform;
        root.position = Vector3.up * Desk;
        camera.transform.SetPositionAndRotation(new Vector3(0,1.14f,-.535f),Quaternion.Euler(31,0,0));
        camera.nearClipPlane = .015f;
        camera.farClipPlane = 40;
        camera.fieldOfView = 64;
        camera.backgroundColor = new Color(.78f,.89f,.91f);
        camera.GetUniversalAdditionalCameraData().renderShadows = true;
        if (!camera.GetComponent<SeatedView>()) camera.gameObject.AddComponent<SeatedView>();
        if (!camera.GetComponent<AudioListener>()) camera.gameObject.AddComponent<AudioListener>();
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.83f,.88f,.96f);
        RenderSettings.ambientEquatorColor = new Color(.72f,.68f,.61f);
        RenderSettings.ambientGroundColor = new Color(.45f,.34f,.26f);
        RenderSettings.fog = false;
        var sun = new GameObject("Afternoon through sash").AddComponent<Light>();
        sun.transform.SetParent(root,false);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.LookRotation(new Vector3(.66f,-.67f,-1));
        sun.color = new Color(1,.9f,.75f);
        sun.intensity = 1.65f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .018f;
        sun.shadowNormalBias = .08f;
        sun.shadowStrength = .8f;
        RenderSettings.sun = sun;
        Model("Desk",0,0,-.078f,0);
        Model("Plant",-.56f,0,.277f,22,1.45f);
        Model("Swatches",-.493f,0,-.055f,-18);
        Model("Pencil",-.468f,.0042f,-.05f,-24);
        Model("Marker",-.435f,0,-.112f,-8,1,1);
        Model("Eraser",-.405f,0,-.184f,33);
        Model("Tape",-.496f,0,.118f,-8);
        Model("Cup",.59f,0,.173f,-23);

        Part("Board · linen binding",new(-.04f,.005f,0),new(.674f,.01f,.4765f),"Binding");
        var face = Part("Print",new(-.04f,.0101f,0),new(.664f,.466875f,1),"Paper",PrimitiveType.Quad);
        face.localRotation = Quaternion.Euler(90,0,0);
        face.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Design/Astra/Materials/Astra_JourneyMap.mat");
        Part("Hinge",new(-.04f,.0102f,0),new(.001f,.0001f,.467f),"Walnut");
        Part("Tray",new(.435f,.006f,-.04f),new(.218f,.012f,.254f),"Oak",solid:true);
        Part("Baize",new(.414f,.0125f,-.04f),new(.154f,.001f,.229f),"Linen",solid:true);
        foreach (float x in new[]{.332f,.496f,.538f})
            Part("Rail",new(x,.024f,-.04f),new(.01f,.024f,.234f),"Oak",solid:true);
        foreach (float z in new[]{-.162f,.082f})
            Part("End cap",new(.435f,.024f,z),new(.218f,.024f,.01f),"Oak",solid:true);
        Part("Die",new(.414f,.026f,-.04f),Vector3.one*.026f,"Ivory",solid:true);
        Backdrop();
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(Frog,true),new EditorBuildSettingsScene(Main,true)}
            .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=Main && s.path!=Frog)).ToArray();
        if (!EditorSceneManager.SaveScene(scene,Main)) throw new IOException(Main);
        Capture(camera, "Logs/seat.jpg");
    }

    static void Backdrop()
    {
        Part("Wall",new(1.06f,.38f,.576f),new(2.2f,2,.042f),"Sage");
        Part("Wall left",new(-1.37f,.38f,.576f),new(1.3f,2,.042f),"Sage");
        Part("Under sill",new(-.38f,-.41f,.576f),new(.68f,1,.042f),"Sage");
        foreach(float x in new[]{-.72f,-.38f,-.04f})
            Part("Window stile",new(x,.46f,.545f),new(.028f,.74f,.068f),"Ivory");
        foreach(float y in new[]{.1f,.42f,.81f})
            Part("Window rail",new(-.38f,y,.546f),new(.71f,.029f,.07f),"Ivory");
        Part("Sill",new(-.38f,.08f,.51f),new(.76f,.032f,.158f),"Maple");
        Part("Pinboard frame",new(.369f,.276f,.525f),new(.57f,.325f,.026f),"Oak");
        Part("Cork",new(.369f,.276f,.51f),new(.547f,.302f,.01f),"Cedar");
        foreach(float x in new[]{-.169f,.099f})
            Part("Shelf end",new(x,.077f,.355f),new(.011f,.154f,.145f),"Maple");
        foreach(float y in new[]{.018f,.108f})
        {
            Part("Display",new(-.035f,y,.355f),new(.257f,.012f,.135f),"Oak");
            Model("Crane",-.035f,y+.006f,.355f,y>.05f?40:-32,1.35f,y>.05f?0:1);
        }
    }

    public static void Capture(Camera camera, string path)
    {
        var target = RenderTexture.GetTemporary(1280,720,24);
        var previous = RenderTexture.active;
        var tex = new Texture2D(1280,720,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0,0,1280,720),0,0);
            tex.Apply();
            File.WriteAllBytes(path,tex.EncodeToJPG(94));
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(tex);
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
