using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AstraMainCapture
{
    [MenuItem("Origami/Astra/Capture main scene")]
    public static void CaptureMainScene()
    {
        const string scenePath = "Assets/Scenes/AstraMain.unity";
        const string output = "Logs/AstraMain-capture.png";
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Camera camera = Object.FindFirstObjectByType<Camera>();
        if (!camera) throw new System.InvalidOperationException("AstraMain has no camera.");
        const int width = 1280;
        const int height = 720;
        RenderTexture target = new(width, height, 24, RenderTextureFormat.ARGB32);
        target.Create();
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        Texture2D image = new(width, height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply(false, false);
        string absolute = Path.Combine(Directory.GetParent(Application.dataPath).FullName, output);
        File.WriteAllBytes(absolute, image.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = null;
        target.Release();
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(image);
        Debug.Log($"Astra render capture written to {output}");
    }
}
