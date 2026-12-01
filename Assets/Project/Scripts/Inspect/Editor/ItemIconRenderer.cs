using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
    // The camera looks at the model's flattest side. roll turns its longest side away from upright
    // (0 = straight up, 45 = diagonal); null picks diagonal for long things and upright for the rest.
    // Uses ItemSnapshot, the same renderer the game uses for items without a picture.
    public static Sprite CreateIcon(GameObject model, float? roll = null)
    {
        string path = $"{IconFolder}/{model.name}_Icon.png";

        Scene scene = EditorSceneManager.NewPreviewScene();
        Texture2D tex;
        try
        {
            // the preview scene's own lighting, so the open scene's settings stay untouched
            Unsupported.SetOverrideLightingSettings(scene);
            tex = ItemSnapshot.Render(model, Size, roll, scene);
        }
        finally
        {
            Unsupported.RestoreOverrideLightingSettings();
            EditorSceneManager.ClosePreviewScene(scene);
        }

        if (tex == null)
        {
            Debug.LogWarning($"ItemIconRenderer: {model.name} has nothing to draw.");
            return null;
        }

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
}
