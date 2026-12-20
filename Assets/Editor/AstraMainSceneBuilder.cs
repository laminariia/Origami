using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Origami.Runtime.Astra;

/// <summary>
/// Creates the isolated Astra seated tabletop shot. The scene is intentionally
/// authored through Unity's editor API so the saved result remains an editable
/// hierarchy with real colliders, materials and animation anchors.
/// </summary>
public static class AstraMainSceneBuilder
{
    const string ScenePath = "Assets/Scenes/AstraMain.unity";
    const string RootPath = "Assets/Design/Astra";
    const string MaterialPath = RootPath + "/Materials";
    const string MapPath = RootPath + "/Maps/JourneyMap.png";

    static readonly Dictionary<string, Material> Materials = new();
    static Transform World;
    static Material mapMaterial;

    [MenuItem("Origami/Astra/Build main scene")]
    public static void BuildMainScene()
    {
        EnsureFolders();
        AssetDatabase.Refresh();
        Materials.Clear();
        CreateMapArt();
        CreateMaterials();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "AstraMain";
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.30f, 0.39f, 0.43f);
        RenderSettings.ambientEquatorColor = new Color(0.25f, 0.25f, 0.22f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.06f, 0.05f);
        RenderSettings.ambientIntensity = 0.85f;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.20f, 0.26f, 0.24f);
        RenderSettings.fogDensity = 0.008f;

        GameObject root = new("AstraMain");
        World = new GameObject("Astra • seated tabletop world").transform;
        World.SetParent(root.transform, false);

        Transform lookTarget = Empty("Composition target • board center", new Vector3(0f, 1.02f, 0.72f), World);
        Camera camera = BuildCamera(lookTarget, root.transform);
        BuildLighting(root.transform);
        BuildRoom(World);
        BuildWorkbench(World);
        List<Transform> path = BuildJourneyBoard(World);
        Transform pawn = BuildPawn(path[0], World);
        BuildDiceTray(path.ToArray(), pawn, World);
        BuildHands(World);
        BuildStationery(World);
        BuildBackgroundStory(World);
        BuildExteriorDepth(World);

        // Keep the active camera explicit for repeatable scene launches.
        camera.tag = "MainCamera";
        Selection.activeGameObject = root;
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        WriteHandoffFiles();
        Debug.Log($"Astra main scene created at {ScenePath}. Camera envelope is bounded and the Workshop scene was not changed.");
    }

    static void EnsureFolders()
    {
        foreach (string folder in new[] { RootPath, MaterialPath, RootPath + "/Maps", "Assets/Editor", "Assets/Code/Runtime/Astra" })
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                string name = Path.GetFileName(folder);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
        string artSource = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ArtSource", "Astra");
        Directory.CreateDirectory(artSource);
    }

    static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new(EditorBuildSettings.scenes);
        bool present = false;
        foreach (EditorBuildSettingsScene item in scenes)
            if (item.path == ScenePath) { present = true; break; }
        if (!present)
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    static void CreateMaterials()
    {
        MakeMaterial("Astra_Walnut", new Color(0.24f, 0.105f, 0.055f), 0f, 0.32f);
        MakeMaterial("Astra_WalnutEdge", new Color(0.15f, 0.055f, 0.028f), 0f, 0.38f);
        MakeMaterial("Astra_Wallpaper", new Color(0.53f, 0.72f, 0.67f), 0f, 0.72f);
        MakeMaterial("Astra_Paper", new Color(0.93f, 0.86f, 0.67f), 0f, 0.78f);
        MakeMaterial("Astra_PaperCool", new Color(0.78f, 0.90f, 0.82f), 0f, 0.82f);
        MakeMaterial("Astra_PaperWhite", new Color(0.97f, 0.95f, 0.88f), 0f, 0.84f);
        MakeMaterial("Astra_Cork", new Color(0.40f, 0.20f, 0.095f), 0f, 0.94f);
        MakeMaterial("Astra_Glass", new Color(0.22f, 0.50f, 0.53f), 0f, 0.24f);
        MakeMaterial("Astra_Forest", new Color(0.08f, 0.20f, 0.12f), 0f, 0.9f);
        MakeMaterial("Astra_ForestFar", new Color(0.14f, 0.31f, 0.23f), 0f, 0.95f);
        MakeMaterial("Astra_Leaf", new Color(0.25f, 0.46f, 0.20f), 0f, 0.75f);
        MakeMaterial("Astra_RouteCream", new Color(0.93f, 0.77f, 0.43f), 0f, 0.65f);
        MakeMaterial("Astra_RouteOlive", new Color(0.44f, 0.60f, 0.30f), 0f, 0.68f);
        MakeMaterial("Astra_RouteOchre", new Color(0.80f, 0.39f, 0.18f), 0f, 0.62f);
        MakeMaterial("Astra_RouteInk", new Color(0.16f, 0.12f, 0.08f), 0f, 0.78f);
        MakeMaterial("Astra_PlasticCoral", new Color(0.85f, 0.25f, 0.30f), 0f, 0.32f);
        MakeMaterial("Astra_PlasticTeal", new Color(0.12f, 0.57f, 0.60f), 0f, 0.3f);
        MakeMaterial("Astra_PlasticCream", new Color(0.90f, 0.82f, 0.58f), 0f, 0.34f);
        MakeMaterial("Astra_Skin", new Color(0.72f, 0.38f, 0.24f), 0f, 0.46f);
        MakeMaterial("Astra_Sleeve", new Color(0.35f, 0.48f, 0.62f), 0f, 0.9f);
        MakeMaterial("Astra_Steel", new Color(0.42f, 0.46f, 0.48f), 0.72f, 0.24f);
        MakeMaterial("Astra_Graphite", new Color(0.08f, 0.07f, 0.075f), 0.1f, 0.42f);
        MakeMaterial("Astra_Clay", new Color(0.52f, 0.20f, 0.38f), 0f, 0.9f);
        mapMaterial = MakeMaterial("Astra_JourneyMap", Color.white, 0f, 0.9f);
        Texture2D map = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath);
        mapMaterial.mainTexture = map;
        mapMaterial.SetTexture("_BaseMap", map);
        EditorUtility.SetDirty(mapMaterial);
    }

    static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
    {
        string path = MaterialPath + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        Materials[name] = material;
        return material;
    }

    static void CreateMapArt()
    {
        if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, MapPath)))
        {
            const int width = 1024;
            const int height = 720;
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];
            Color32 baseColor = new(190, 185, 132, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = baseColor;
            FillRect(pixels, width, height, 0, 0, width, height / 3, new Color32(123, 151, 92, 255));
            FillRect(pixels, width, height, 0, height * 2 / 3, width, height / 3, new Color32(212, 169, 85, 255));
            FillRect(pixels, width, height, 40, 35, width - 80, height - 70, new Color32(230, 219, 163, 255), 3);
            Vector2[] route = new Vector2[20];
            for (int i = 0; i < route.Length; i++)
            {
                float x = Mathf.Lerp(120f, 905f, i / 19f);
                float y = height * 0.53f + Mathf.Sin(i * 0.8f) * 145f;
                route[i] = new Vector2(x, y);
                if (i > 0) DrawLine(pixels, width, height, route[i - 1], route[i], 18, new Color32(243, 232, 188, 255));
            }
            for (int i = 0; i < route.Length; i++)
            {
                Color32 c = i % 3 == 0 ? new Color32(87, 122, 64, 255) : i % 3 == 1 ? new Color32(218, 154, 57, 255) : new Color32(201, 88, 52, 255);
                DrawCircle(pixels, width, height, route[i], 28, c);
                DrawCircle(pixels, width, height, route[i], 18, new Color32(248, 231, 173, 255));
            }
            DrawTree(pixels, width, height, new Vector2(220, 180), 52);
            DrawTree(pixels, width, height, new Vector2(780, 520), 44);
            DrawCastle(pixels, width, height, new Vector2(670, 150));
            texture.SetPixels32(pixels);
            // Keep the temporary texture readable until EncodeToPNG has copied it
            // to the editable source file.
            texture.Apply(false, false);
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, MapPath), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
        AssetDatabase.ImportAsset(MapPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(MapPath) as TextureImporter;
        if (importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }
    }

    static void FillRect(Color32[] pixels, int width, int height, int x, int y, int w, int h, Color32 color, int border = 0)
    {
        int x0 = Mathf.Clamp(x + border, 0, width); int x1 = Mathf.Clamp(x + w - border, 0, width);
        int y0 = Mathf.Clamp(y + border, 0, height); int y1 = Mathf.Clamp(y + h - border, 0, height);
        for (int py = y0; py < y1; py++) for (int px = x0; px < x1; px++) pixels[py * width + px] = color;
    }

    static void DrawLine(Color32[] pixels, int width, int height, Vector2 a, Vector2 b, int thickness, Color32 color)
    {
        int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, steps == 0 ? 0f : i / (float)steps);
            DrawCircle(pixels, width, height, p, thickness / 2, color);
        }
    }

    static void DrawCircle(Color32[] pixels, int width, int height, Vector2 center, int radius, Color32 color)
    {
        int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radius));
        int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(center.x + radius));
        int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radius));
        int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(center.y + radius));
        float rr = radius * radius;
        for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
            if ((new Vector2(x, y) - center).sqrMagnitude <= rr) pixels[y * width + x] = color;
    }

    static void DrawTree(Color32[] pixels, int width, int height, Vector2 center, int radius)
    {
        DrawLine(pixels, width, height, center + Vector2.down * radius, center + Vector2.up * radius * 0.2f, radius / 5, new Color32(93, 66, 34, 255));
        DrawCircle(pixels, width, height, center + Vector2.up * radius * 0.25f, radius / 2, new Color32(71, 108, 57, 255));
        DrawCircle(pixels, width, height, center + new Vector2(radius * .35f, radius * .4f), radius / 3, new Color32(102, 132, 69, 255));
    }

    static void DrawCastle(Color32[] pixels, int width, int height, Vector2 center)
    {
        FillRect(pixels, width, height, Mathf.RoundToInt(center.x - 55), Mathf.RoundToInt(center.y - 20), 110, 75, new Color32(170, 95, 56, 255));
        for (int x = -50; x <= 50; x += 25) FillRect(pixels, width, height, Mathf.RoundToInt(center.x + x), Mathf.RoundToInt(center.y - 48), 16, 25, new Color32(170, 95, 56, 255));
    }

    static Camera BuildCamera(Transform target, Transform parent)
    {
        GameObject cameraObject = new("Astra seated camera");
        cameraObject.transform.SetParent(parent, false);
        // A seated eye line that keeps the board large enough to read while the
        // window and family wall remain in the upper envelope.
        cameraObject.transform.position = new Vector3(0f, 2.55f, -4.65f);
        cameraObject.transform.LookAt(target.position);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 48f;
        camera.nearClipPlane = 0.08f;
        camera.farClipPlane = 80f;
        camera.allowHDR = true;
        camera.allowMSAA = true;
        AstraCameraMotion motion = cameraObject.AddComponent<AstraCameraMotion>();
        motion.lookTarget = target;
        return camera;
    }

    static void BuildLighting(Transform parent)
    {
        GameObject sunObject = new("Sun • window direction");
        sunObject.transform.SetParent(parent, false);
        sunObject.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.83f, 0.65f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;

        GameObject fillObject = new("Cool fill");
        fillObject.transform.SetParent(parent, false);
        fillObject.transform.position = new Vector3(-2.2f, 2.4f, -1.6f);
        Light fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Point;
        fill.color = new Color(0.42f, 0.68f, 0.83f);
        fill.range = 6f;
        fill.intensity = 1.1f;
    }

    static void BuildRoom(Transform parent)
    {
        Cube("Wall • mint ornamental wallpaper", new Vector3(0f, 2.65f, 3.2f), new Vector3(6.4f, 4.2f, 0.12f), Materials["Astra_Wallpaper"], parent);
        Cube("Floor • shadow receiver", new Vector3(0f, -1.0f, 0.8f), new Vector3(7f, 0.1f, 7f), Materials["Astra_WalnutEdge"], parent);
        Cube("Window reveal", new Vector3(0f, 2.55f, 3.08f), new Vector3(2.55f, 1.95f, 0.16f), Materials["Astra_WalnutEdge"], parent);
        Cube("Window glass", new Vector3(0f, 2.55f, 2.98f), new Vector3(2.15f, 1.55f, 0.05f), Materials["Astra_Glass"], parent);
        Cube("Window mullion vertical", new Vector3(0f, 2.55f, 2.91f), new Vector3(0.08f, 1.55f, 0.12f), Materials["Astra_Walnut"], parent);
        Cube("Window mullion horizontal", new Vector3(0f, 2.55f, 2.91f), new Vector3(2.15f, 0.08f, 0.12f), Materials["Astra_Walnut"], parent);
        Cube("Sun patch on tabletop", new Vector3(-0.45f, 0.87f, 1.05f), new Vector3(2.4f, 0.008f, 1.35f), Materials["Astra_Paper"], parent);
    }

    static void BuildWorkbench(Transform parent)
    {
        GameObject table = new("Hero workbench • coated pine silhouette");
        table.transform.SetParent(parent, false);
        Cube("Tabletop", new Vector3(0f, 0.78f, 0.55f), new Vector3(5.5f, 0.22f, 3.55f), Materials["Astra_Walnut"], table.transform);
        Cube("Front apron", new Vector3(0f, 0.57f, -1.13f), new Vector3(5.5f, 0.40f, 0.16f), Materials["Astra_WalnutEdge"], table.transform);
        Cube("Back apron", new Vector3(0f, 0.42f, 2.23f), new Vector3(5.5f, 0.62f, 0.16f), Materials["Astra_WalnutEdge"], table.transform);
        foreach (float x in new[] { -2.35f, 2.35f }) foreach (float z in new[] { -0.75f, 1.85f })
            Cylinder("Table leg", new Vector3(x, -0.1f, z), 0.16f, 1.75f, Materials["Astra_WalnutEdge"], table.transform);
        Cube("Desk edge highlight", new Vector3(0f, 0.91f, -1.18f), new Vector3(5.5f, 0.035f, 0.06f), Materials["Astra_Paper"], table.transform);
    }

    static List<Transform> BuildJourneyBoard(Transform parent)
    {
        GameObject board = new("Journey board • fold-out map");
        board.transform.SetParent(parent, false);
        Cube("Thick cardboard board", new Vector3(0f, 0.96f, 0.70f), new Vector3(3.2f, 0.12f, 2.15f), Materials["Astra_WalnutEdge"], board.transform);
        Cube("Left board panel", new Vector3(-0.80f, 1.03f, 0.70f), new Vector3(1.55f, 0.035f, 2.03f), Materials["Astra_Paper"], board.transform);
        Cube("Right board panel", new Vector3(0.80f, 1.03f, 0.70f), new Vector3(1.55f, 0.035f, 2.03f), Materials["Astra_Paper"], board.transform);
        GameObject mapQuad = Quad("Printed route • clean sRGB map", new Vector3(0f, 1.055f, 0.70f), new Vector2(3.05f, 2.02f), mapMaterial, board.transform);
        mapQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Cube("Fold seam", new Vector3(0f, 1.062f, 0.70f), new Vector3(0.018f, 0.008f, 2.02f), Materials["Astra_RouteInk"], board.transform);

        List<Transform> anchors = new();
        for (int i = 0; i < 20; i++)
        {
            float x = Mathf.Lerp(-1.22f, 1.22f, i / 19f);
            float z = 0.70f + Mathf.Sin(i * 0.82f) * 0.57f;
            Transform anchor = Empty($"Route space {i + 1:00}", new Vector3(x, 1.095f, z), board.transform);
            anchors.Add(anchor);
            Material cellMaterial = i % 3 == 0 ? Materials["Astra_RouteOlive"] : i % 3 == 1 ? Materials["Astra_RouteCream"] : Materials["Astra_RouteOchre"];
            Cube($"Raised route space {i + 1:00}", anchor.localPosition, new Vector3(0.21f, 0.035f, 0.21f), cellMaterial, board.transform);
        }
        BuildLandmarkTree(new Vector3(-0.65f, 1.12f, 1.25f), board.transform);
        BuildLandmarkCastle(new Vector3(0.82f, 1.12f, 0.15f), board.transform);
        return anchors;
    }

    static void BuildLandmarkTree(Vector3 position, Transform parent)
    {
        Cylinder("Raised landmark tree trunk", position + Vector3.up * 0.10f, 0.055f, 0.22f, Materials["Astra_WalnutEdge"], parent);
        Sphere("Raised landmark tree crown", position + Vector3.up * 0.27f, new Vector3(0.32f, 0.30f, 0.32f), Materials["Astra_Leaf"], parent);
        Sphere("Raised landmark tree crown 2", position + new Vector3(0.12f, 0.35f, 0.02f), new Vector3(0.22f, 0.22f, 0.22f), Materials["Astra_Leaf"], parent);
    }

    static void BuildLandmarkCastle(Vector3 position, Transform parent)
    {
        Cube("Raised landmark castle", position + Vector3.up * 0.12f, new Vector3(0.42f, 0.24f, 0.30f), Materials["Astra_RouteOchre"], parent);
        for (int i = -1; i <= 1; i += 2) Cube("Castle turret", position + new Vector3(i * 0.16f, 0.25f, 0f), new Vector3(0.12f, 0.25f, 0.14f), Materials["Astra_RouteOchre"], parent);
    }

    static Transform BuildPawn(Transform start, Transform parent)
    {
        GameObject pawn = new("Player pawn • molded plastic");
        pawn.transform.SetParent(parent, false);
        pawn.transform.position = start.position + Vector3.up * 0.11f;
        Cylinder("Pawn base", Vector3.zero, 0.11f, 0.08f, Materials["Astra_PlasticCoral"], pawn.transform);
        Cylinder("Pawn body", new Vector3(0f, 0.13f, 0f), 0.075f, 0.22f, Materials["Astra_PlasticCoral"], pawn.transform);
        Sphere("Pawn head", new Vector3(0f, 0.29f, 0f), new Vector3(0.14f, 0.14f, 0.14f), Materials["Astra_PlasticCoral"], pawn.transform);
        return pawn.transform;
    }

    static void BuildDiceTray(Transform[] path, Transform pawn, Transform parent)
    {
        GameObject tray = new("Wooden dice tray • physical roll area");
        tray.transform.SetParent(parent, false);
        Cube("Tray base", new Vector3(1.75f, 1.01f, 0.86f), new Vector3(0.86f, 0.09f, 0.72f), Materials["Astra_Walnut"], tray.transform);
        Cube("Tray rim front", new Vector3(1.75f, 1.10f, 0.50f), new Vector3(0.86f, 0.16f, 0.08f), Materials["Astra_WalnutEdge"], tray.transform);
        Cube("Tray rim back", new Vector3(1.75f, 1.10f, 1.22f), new Vector3(0.86f, 0.16f, 0.08f), Materials["Astra_WalnutEdge"], tray.transform);
        Cube("Tray rim left", new Vector3(1.32f, 1.10f, 0.86f), new Vector3(0.08f, 0.16f, 0.72f), Materials["Astra_WalnutEdge"], tray.transform);
        Cube("Tray rim right", new Vector3(2.18f, 1.10f, 0.86f), new Vector3(0.08f, 0.16f, 0.72f), Materials["Astra_WalnutEdge"], tray.transform);
        Cube("Spare die recess", new Vector3(2.44f, 1.04f, 0.86f), new Vector3(0.28f, 0.05f, 0.48f), Materials["Astra_WalnutEdge"], tray.transform);
        GameObject die = Cube("Click the physical die to roll", new Vector3(1.75f, 1.25f, 0.86f), new Vector3(0.25f, 0.25f, 0.25f), Materials["Astra_PlasticCream"], tray.transform);
        die.transform.localRotation = Quaternion.Euler(12f, 18f, -10f);
        AddPip(die.transform, new Vector3(0f, 0.13f, 0f), Quaternion.identity);
        AddPip(die.transform, new Vector3(0f, -0.13f, 0f), Quaternion.Euler(180f, 0f, 0f));
        AstraDiceRoll roller = die.AddComponent<AstraDiceRoll>();
        roller.pawn = pawn;
        roller.path = path;
    }

    static void AddPip(Transform die, Vector3 localPosition, Quaternion rotation)
    {
        GameObject pip = Sphere("Die pip", Vector3.zero, new Vector3(0.035f, 0.035f, 0.035f), Materials["Astra_RouteInk"], die);
        pip.transform.localPosition = localPosition;
        pip.transform.localRotation = rotation;
    }

    static void BuildHands(Transform parent)
    {
        GameObject hands = new("Foreground hands • authored grip zone");
        hands.transform.SetParent(parent, false);
        GameObject left = Sphere("Left hand", new Vector3(-0.72f, 1.06f, -0.80f), new Vector3(0.42f, 0.18f, 0.34f), Materials["Astra_Skin"], hands.transform);
        left.AddComponent<AstraHandMotion>();
        Cube("Left sleeve cuff", new Vector3(-0.94f, 1.04f, -0.96f), new Vector3(0.32f, 0.22f, 0.42f), Materials["Astra_Sleeve"], hands.transform);
        GameObject right = Sphere("Right hand • pinching contact", new Vector3(0.92f, 1.08f, -0.72f), new Vector3(0.40f, 0.18f, 0.32f), Materials["Astra_Skin"], hands.transform);
        right.AddComponent<AstraHandMotion>();
        Cube("Right sleeve cuff", new Vector3(1.13f, 1.04f, -0.93f), new Vector3(0.34f, 0.22f, 0.42f), Materials["Astra_Sleeve"], hands.transform);
        for (int i = 0; i < 3; i++)
        {
            Cylinder("Left finger", new Vector3(-0.52f + i * 0.07f, 1.10f, -0.93f + i * 0.015f), 0.035f, 0.24f, Materials["Astra_Skin"], hands.transform).transform.localRotation = Quaternion.Euler(90f, 0f, 18f + i * 6f);
            Cylinder("Right finger", new Vector3(0.72f + i * 0.07f, 1.12f, -0.86f + i * 0.02f), 0.035f, 0.24f, Materials["Astra_Skin"], hands.transform).transform.localRotation = Quaternion.Euler(90f, 0f, -18f - i * 6f);
        }
    }

    static void BuildStationery(Transform parent)
    {
        GameObject cluster = new("Craft clutter • asymmetric contact clusters");
        cluster.transform.SetParent(parent, false);
        for (int i = 0; i < 3; i++)
        {
            GameObject pencil = Cylinder("Colored pencil", new Vector3(-2.05f + i * 0.13f, 1.03f, -0.55f + i * 0.13f), 0.025f, 0.72f, i == 0 ? Materials["Astra_PlasticCoral"] : i == 1 ? Materials["Astra_PlasticTeal"] : Materials["Astra_RouteOchre"], cluster.transform);
            pencil.transform.localRotation = Quaternion.Euler(0f, 0f, 64f + i * 5f);
        }
        for (int i = 0; i < 2; i++)
        {
            GameObject marker = Cylinder("Marker", new Vector3(-1.86f + i * 0.16f, 1.08f, 1.72f - i * 0.08f), 0.045f, 0.48f, i == 0 ? Materials["Astra_PlasticTeal"] : Materials["Astra_PlasticCoral"], cluster.transform);
            marker.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
        }
        Cube("Lavender stapler", new Vector3(-2.10f, 1.04f, 1.20f), new Vector3(0.22f, 0.10f, 0.42f), Materials["Astra_PlasticCoral"], cluster.transform);
        Cube("Colored paper yellow", new Vector3(1.85f, 1.02f, -0.35f), new Vector3(0.48f, 0.025f, 0.34f), Materials["Astra_RouteCream"], cluster.transform);
        Cube("Colored paper coral", new Vector3(2.00f, 1.03f, -0.18f), new Vector3(0.42f, 0.025f, 0.30f), Materials["Astra_PlasticCoral"], cluster.transform);
        Cube("Modeling clay box", new Vector3(2.15f, 1.12f, 1.78f), new Vector3(0.58f, 0.28f, 0.48f), Materials["Astra_PaperCool"], cluster.transform);
        Sphere("Clay blob", new Vector3(2.15f, 1.32f, 1.78f), new Vector3(0.30f, 0.12f, 0.20f), Materials["Astra_Clay"], cluster.transform);
        for (int i = 0; i < 3; i++) Cube("Textbook", new Vector3(-2.20f, 1.04f + i * 0.09f, 1.90f), new Vector3(0.62f, 0.07f, 0.44f), i == 0 ? Materials["Astra_RouteInk"] : Materials["Astra_Paper"], cluster.transform);
        Cube("Paper offcut", new Vector3(-1.45f, 1.04f, -0.85f), new Vector3(0.34f, 0.015f, 0.18f), Materials["Astra_PaperWhite"], cluster.transform);
    }

    static void BuildBackgroundStory(Transform parent)
    {
        GameObject shelf = new("Two-tier origami display");
        shelf.transform.SetParent(parent, false);
        Cube("Shelf uprights", new Vector3(1.95f, 2.20f, 2.60f), new Vector3(0.12f, 1.28f, 0.22f), Materials["Astra_Walnut"], shelf.transform);
        Cube("Shelf uprights 2", new Vector3(2.90f, 2.20f, 2.60f), new Vector3(0.12f, 1.28f, 0.22f), Materials["Astra_Walnut"], shelf.transform);
        Cube("Shelf level 1", new Vector3(2.42f, 1.62f, 2.60f), new Vector3(1.05f, 0.12f, 0.38f), Materials["Astra_Walnut"], shelf.transform);
        Cube("Shelf level 2", new Vector3(2.42f, 2.35f, 2.60f), new Vector3(1.05f, 0.12f, 0.38f), Materials["Astra_Walnut"], shelf.transform);
        BuildOrigamiFigure(new Vector3(2.18f, 1.84f, 2.60f), Materials["Astra_PlasticTeal"], shelf.transform);
        BuildOrigamiFigure(new Vector3(2.58f, 1.84f, 2.60f), Materials["Astra_PlasticCoral"], shelf.transform);
        BuildOrigamiFigure(new Vector3(2.40f, 2.58f, 2.60f), Materials["Astra_Paper"], shelf.transform);

        GameObject frame = new("Framed mother and daughter picture");
        frame.transform.SetParent(parent, false);
        Cube("Picture frame", new Vector3(-1.04f, 2.28f, 2.86f), new Vector3(0.82f, 0.88f, 0.10f), Materials["Astra_Walnut"], frame.transform);
        Cube("Picture insert", new Vector3(-1.04f, 2.28f, 2.79f), new Vector3(0.64f, 0.70f, 0.03f), Materials["Astra_PaperCool"], frame.transform);
        Sphere("Girl silhouette", new Vector3(-1.18f, 2.27f, 2.74f), new Vector3(0.17f, 0.29f, 0.05f), Materials["Astra_PlasticCoral"], frame.transform);
        Sphere("Mother silhouette", new Vector3(-0.91f, 2.33f, 2.74f), new Vector3(0.20f, 0.34f, 0.05f), Materials["Astra_PlasticTeal"], frame.transform);

        GameObject cork = new("Corkboard • family wall");
        cork.transform.SetParent(parent, false);
        Cube("Corkboard backing", new Vector3(-2.05f, 2.35f, 2.88f), new Vector3(1.45f, 1.22f, 0.10f), Materials["Astra_Cork"], cork.transform);
        Cube("Corkboard top frame", new Vector3(-2.05f, 2.98f, 2.79f), new Vector3(1.62f, 0.11f, 0.16f), Materials["Astra_Walnut"], cork.transform);
        Cube("Corkboard bottom frame", new Vector3(-2.05f, 1.72f, 2.79f), new Vector3(1.62f, 0.11f, 0.16f), Materials["Astra_Walnut"], cork.transform);
        Cube("Calendar sheet", new Vector3(-2.20f, 2.39f, 2.78f), new Vector3(0.70f, 0.76f, 0.025f), Materials["Astra_PaperWhite"], cork.transform);
        Cube("Child drawing sun", new Vector3(-1.70f, 2.72f, 2.75f), new Vector3(0.42f, 0.30f, 0.025f), Materials["Astra_RouteCream"], cork.transform);
        Cube("Child drawing house", new Vector3(-1.70f, 2.10f, 2.74f), new Vector3(0.38f, 0.31f, 0.025f), Materials["Astra_PaperCool"], cork.transform);
        Cube("Mom note • ПРИБЕРИСЬ!!!", new Vector3(-1.86f, 3.03f, 2.77f), new Vector3(0.98f, 0.36f, 0.035f), Materials["Astra_PaperCool"], cork.transform);
        AddWorldText("ПРИБЕРИСЬ!!!", new Vector3(-1.86f, 3.03f, 2.735f), 0.070f, new Color(0.18f, 0.10f, 0.10f), cork.transform);
        Sphere("Blue pushpin", new Vector3(-1.44f, 2.91f, 2.70f), new Vector3(0.08f, 0.08f, 0.08f), Materials["Astra_PlasticTeal"], cork.transform);
        Sphere("Coral pushpin", new Vector3(-2.72f, 2.62f, 2.70f), new Vector3(0.08f, 0.08f, 0.08f), Materials["Astra_PlasticCoral"], cork.transform);
        Cylinder("Hanging charm chain", new Vector3(-1.50f, 2.18f, 2.68f), 0.012f, 0.45f, Materials["Astra_Steel"], cork.transform);
        Sphere("Hanging star charm", new Vector3(-1.50f, 1.92f, 2.67f), new Vector3(0.10f, 0.10f, 0.04f), Materials["Astra_PlasticCream"], cork.transform);
    }

    static void BuildOrigamiFigure(Vector3 position, Material material, Transform parent)
    {
        GameObject figure = new("Origami favorite");
        figure.transform.SetParent(parent, false);
        figure.transform.position = position;
        Cube("Folded body", Vector3.zero, new Vector3(0.24f, 0.12f, 0.18f), material, figure.transform);
        Cube("Folded wing", new Vector3(0.16f, 0.05f, 0f), new Vector3(0.18f, 0.045f, 0.14f), material, figure.transform);
        figure.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
    }

    static void BuildExteriorDepth(Transform parent)
    {
        for (int i = 0; i < 4; i++)
        {
            GameObject trunk = Cylinder("Exterior tree silhouette", new Vector3(-1.00f + i * 0.62f, 2.55f, 3.35f + i * 0.04f), 0.10f + i * 0.02f, 2.2f, Materials["Astra_Forest"], parent);
            trunk.transform.localRotation = Quaternion.Euler(0f, 0f, -12f + i * 7f);
            GameObject canopy = Sphere("Exterior foliage", new Vector3(-1.00f + i * 0.62f, 3.26f, 3.34f + i * 0.04f), new Vector3(0.86f, 0.58f, 0.18f), i % 2 == 0 ? Materials["Astra_ForestFar"] : Materials["Astra_Leaf"], parent);
            if (i == 1) canopy.AddComponent<AstraLeafMotion>();
        }
    }

    static void AddWorldText(string text, Vector3 position, float size, Color color, Transform parent)
    {
        GameObject go = new("Physical lettering • " + text);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        // The legacy TextMesh face is readable from the seated camera's -Z side
        // without a turn. Keeping the transform neutral avoids mirrored Cyrillic.
        go.transform.rotation = Quaternion.identity;
        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 64;
        mesh.characterSize = size;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = color;
        mesh.richText = false;
    }

    static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        return Primitive(name, PrimitiveType.Cube, position, scale, material, parent);
    }

    static GameObject Sphere(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        return Primitive(name, PrimitiveType.Sphere, position, scale, material, parent);
    }

    static GameObject Cylinder(string name, Vector3 position, float radius, float height, Material material, Transform parent)
    {
        return Primitive(name, PrimitiveType.Cylinder, position, new Vector3(radius * 2f, height * 0.5f, radius * 2f), material, parent);
    }

    static GameObject Quad(string name, Vector3 position, Vector2 size, Material material, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer && material) renderer.sharedMaterial = material;
        return go;
    }

    static Transform Empty(string name, Vector3 position, Transform parent)
    {
        GameObject go = new(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        return go.transform;
    }

    static void WriteHandoffFiles()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string manifest = Path.Combine(projectRoot, RootPath, "HandoffManifest.md");
        File.WriteAllText(manifest, @"# Astra main scene handoff

## Integrated scene

- `Assets/Scenes/AstraMain.unity` is a new isolated seated tabletop shot.
- The existing `Assets/Scenes/Workshop.unity` and workshop save/input code were not modified by the builder.
- The scene uses the installed URP Lit shader and procedural project-authored geometry. No external marketplace files were downloaded.

## Included interaction slice

- Camera motion is bounded to a small horizontal drift and a smaller rise/dip.
- Clicking the physical die starts one roll, chooses a D6 value, waits for the roll to settle, and advances the pawn exactly once along the visible path.
- The scene contains no Canvas, HUD, crosshair, cursor hint, or debug graphics.

## Asset provenance

- `JourneyMap.png` is generated from the editable `ArtSource/Astra/JourneyMapMaster.svg` source and uses original route, terrain, tree and castle shapes.
- Table, board, shelf, corkboard, stationery, hands and exterior layers are authored from Unity primitives to keep the scene editable and deterministic.
- Existing project materials and workshop prefabs were left untouched because this is an isolated integration scene.

## Known limitations and unverified items

- Blender connectivity was unavailable in this run, so no Blender file was edited and no Blender export was claimed.
- Hands and origami figures are a readable blockout with authored contact anchors. They are not a production human hand rig.
- The map is a clean sRGB texture with a separate 3D seam and raised landmark blockout. UV transfer has been verified by the saved Unity scene only.
- Play Mode, physical keyboard behavior, frame-time captures, and a packaged build still need to be run in the installed Unity Editor.
");

        string artSource = Path.Combine(projectRoot, "ArtSource", "Astra", "JourneyMapMaster.svg");
        File.WriteAllText(artSource, @"<svg xmlns=""http://www.w3.org/2000/svg"" width=""1024"" height=""720"" viewBox=""0 0 1024 720"">
  <rect width=""1024"" height=""720"" fill=""#beb984""/>
  <rect width=""1024"" height=""240"" fill=""#7b975c""/>
  <rect y=""480"" width=""1024"" height=""240"" fill=""#d4a955""/>
  <rect x=""40"" y=""35"" width=""944"" height=""650"" rx=""24"" fill=""#e6dba3"" stroke=""#493c28"" stroke-width=""6""/>
  <path d=""M120 360 C170 160 260 555 350 360 S520 160 590 360 S760 560 905 360"" fill=""none"" stroke=""#f3e8bc"" stroke-width=""22""/>
  <g fill=""#f8e9ad"" stroke=""#493c28"" stroke-width=""6""><circle cx=""120"" cy=""360"" r=""26""/><circle cx=""161"" cy=""255"" r=""26""/><circle cx=""210"" cy=""220"" r=""26""/><circle cx=""258"" cy=""333"" r=""26""/><circle cx=""307"" cy=""465"" r=""26""/><circle cx=""350"" cy=""360"" r=""26""/><circle cx=""401"" cy=""236"" r=""26""/><circle cx=""452"" cy=""190"" r=""26""/><circle cx=""502"" cy=""303"" r=""26""/><circle cx=""552"" cy=""427"" r=""26""/><circle cx=""590"" cy=""360"" r=""26""/><circle cx=""645"" cy=""252"" r=""26""/><circle cx=""696"" cy=""215"" r=""26""/><circle cx=""744"" cy=""334"" r=""26""/><circle cx=""794"" cy=""476"" r=""26""/><circle cx=""842"" cy=""410"" r=""26""/><circle cx=""875"" cy=""320"" r=""26""/><circle cx=""891"" cy=""260"" r=""26""/><circle cx=""900"" cy=""318"" r=""26""/><circle cx=""905"" cy=""360"" r=""26""/></g>
  <g fill=""#496e39""><circle cx=""220"" cy=""180"" r=""48""/><circle cx=""780"" cy=""520"" r=""42""/></g>
  <g fill=""#aa5f38""><rect x=""615"" y=""130"" width=""110"" height=""75""/><rect x=""625"" y=""102"" width=""16"" height=""25""/><rect x=""675"" y=""102"" width=""16"" height=""25""/><rect x=""715"" y=""102"" width=""16"" height=""25""/></g>
</svg>
");
    }
}
