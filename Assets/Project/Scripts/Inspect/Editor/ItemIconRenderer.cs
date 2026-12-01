using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Renders a model or prefab to a transparent PNG sprite, for item pictures in the journal.
// Right-click a model/prefab in the Project window > Create Item Icon.
public static class ItemIconRenderer
{
    public const string IconFolder = "Assets/Project/Art/Icons";
    const int Size = 512;

    [MenuItem("Assets/Create Item Icon", true)]
    static bool CanCreate() => Selection.activeObject is GameObject;

    [MenuItem("Assets/Create Item Icon")]
    static void CreateFromSelection()
    {
        foreach (Object obj in Selection.objects)
        {
            if (obj is GameObject go && EditorUtility.IsPersistent(go))
            {
                Sprite sprite = CreateIcon(go);
                if (sprite != null) EditorGUIUtility.PingObject(sprite);
            }
        }
    }

    // Renders the model and saves it as <IconFolder>/<name>_Icon.png. Returns the imported sprite.
    // The camera looks at the model's flattest side; roll turns its longest side away from upright
    // (45 = diagonal, 0 = straight up).
    public static Sprite CreateIcon(GameObject model, float roll = 45f)
    {
        string path = $"{IconFolder}/{model.name}_Icon.png";
        Texture2D tex = Render(model, roll);
        if (tex == null) return null;

        Directory.CreateDirectory(IconFolder);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D Render(GameObject model, float roll)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        RenderTexture rt = null;
        RenderTexture small = null;

        try
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, scene)
                                  ?? Object.Instantiate(model);
            SceneManager.MoveGameObjectToScene(instance, scene);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Only the visible meshes matter for framing
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogWarning($"ItemIconRenderer: {model.name} has no renderers.");
                return null;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

            var camGo = new GameObject("IconCamera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            Camera cam = camGo.AddComponent<Camera>();
            cam.scene = scene;
            cam.cameraType = CameraType.Preview;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.orthographic = true;
            cam.allowHDR = false;
            cam.allowMSAA = false;

            // Look at the flattest side, with the longest side running at 'roll' degrees from upright
            Vector3 ext = bounds.extents;
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            float[] sizes = { ext.x, ext.y, ext.z };
            int thin = 0, longest = 0;
            for (int i = 1; i < 3; i++)
            {
                if (sizes[i] < sizes[thin]) thin = i;
                if (sizes[i] > sizes[longest]) longest = i;
            }

            Vector3 viewDir = -axes[thin];
            Vector3 up = Quaternion.AngleAxis(roll, viewDir) * axes[longest];
            Quaternion camRot = Quaternion.LookRotation(viewDir, up);

            // Fit the bounds' corners in the camera's view, with a little margin
            Quaternion toCam = Quaternion.Inverse(camRot);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = bounds.center + Vector3.Scale(ext, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = toCam * (corner - bounds.center);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            Vector2 mid = (min + max) * 0.5f;
            Vector2 half = (max - min) * 0.5f;

            float radius = ext.magnitude;
            cam.orthographicSize = Mathf.Max(half.x, half.y) * 1.1f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = radius * 4f + 1f;
            camGo.transform.rotation = camRot;
            camGo.transform.position = bounds.center + camRot * new Vector3(mid.x, mid.y, 0f)
                                       - viewDir * (radius * 2f + 0.5f);

            // Key light from the top left of the view, and a soft fill from the other side
            AddLight(scene, camRot * Quaternion.Euler(35f, 30f, 0f), 1.3f);
            AddLight(scene, camRot * Quaternion.Euler(-20f, -40f, 0f), 0.5f);

            // Rendered at twice the size and scaled down for smooth edges
            // (MSAA on a preview camera's target trips up URP's render passes)
            rt = RenderTexture.GetTemporary(Size * 2, Size * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;

            var ambient = new SphericalHarmonicsL2();
            ambient.AddAmbientLight(new Color(0.45f, 0.45f, 0.5f));
            Unsupported.SetOverrideLightingSettings(scene);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            RenderSettings.ambientProbe = ambient;

            cam.Render();

            Unsupported.RestoreOverrideLightingSettings();

            cam.targetTexture = null;

            small = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Bilinear;
            Graphics.Blit(rt, small);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = small;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;

            return tex;
        }
        finally
        {
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (small != null) RenderTexture.ReleaseTemporary(small);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void AddLight(Scene scene, Quaternion rotation, float intensity)
    {
        var go = new GameObject("IconLight");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.rotation = rotation;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = new Color(1f, 0.96f, 0.9f);
    }
}
