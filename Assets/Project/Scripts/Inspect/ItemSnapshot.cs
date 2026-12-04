using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Takes a picture of a 3D object for the journal, on a transparent background.
// Used in-game when a clue or item has no picture set by hand, so the journal shows the model the player found.
// The editor tool (Assets > Create Item Icon) uses it too, so both look the same.
//
// How: it copies only the object's meshes and materials (no scripts, no colliders) to a spot far away from the
// level, lights them with two lights of its own, renders them once with its own camera and throws it all away again.
// That happens inside one call, before the frame is drawn, so the player never sees any of it.
public static class ItemSnapshot
{
    // Far away from the level, so nothing else ends up in the picture
    static readonly Vector3 StudioPosition = new Vector3(0f, -10000f, 0f);

    // Layer the copy and the lights use. The Inspect layer: the player camera doesn't draw it.
    const string LayerName = "Inspect";

    // Ambient light in the picture, so the dark side isn't black
    static readonly Color Ambient = new Color(0.45f, 0.45f, 0.5f);

    // A sprite of the object, size x size pixels. Null when it has nothing to draw.
    public static Sprite TakeSprite(GameObject source, int size = 256, float? roll = null)
    {
        Texture2D tex = Render(source, size, roll);
        if (tex == null)
            return null;

        tex.name = source.name + " (picture)";
        tex.wrapMode = TextureWrapMode.Clamp;

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = tex.name;
        return sprite;
    }

    // The picture as a texture. Null when the object has nothing to draw.
    // The camera looks at the object's flattest side. roll turns its longest side away from upright
    // (0 = straight up, 45 = diagonal); null picks: diagonal for long things like a key or dagger, upright otherwise.
    // previewScene (editor only): draw in that scene instead of the open one.
    public static Texture2D Render(GameObject source, int size, float? roll = null, Scene previewScene = default)
    {
        bool usePreviewScene = previewScene.IsValid();
        int layer = LayerMask.NameToLayer(LayerName);
        if (layer < 0) layer = 31;

        var temp = new List<Object>();
        RenderTexture big = null;
        RenderTexture small = null;

        // What to change back afterwards
        AmbientMode oldAmbientMode = RenderSettings.ambientMode;
        Color oldAmbientLight = RenderSettings.ambientLight;
        SphericalHarmonicsL2 oldAmbientProbe = RenderSettings.ambientProbe;
        bool oldFog = RenderSettings.fog;

        try
        {
            GameObject copy = CopyMeshes(source, layer, temp);
            if (copy == null)
                return null;

            Place(copy, StudioPosition, usePreviewScene, previewScene);

            Bounds bounds = GetBounds(copy);
            Vector3 ext = bounds.extents;

            // Flattest side towards the camera, longest side up (or diagonal)
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            float[] sizes = { ext.x, ext.y, ext.z };
            int thin = 0, longest = 0;
            for (int i = 1; i < 3; i++)
            {
                if (sizes[i] < sizes[thin]) thin = i;
                if (sizes[i] > sizes[longest]) longest = i;
            }

            float middle = sizes[0] + sizes[1] + sizes[2] - sizes[thin] - sizes[longest];
            bool flat = sizes[thin] < middle * 0.5f;

            Quaternion camRot;
            if (flat)
            {
                // Flat things (key, note, dagger, coin): straight at the flat side, longest side up,
                // or diagonal when it's long and thin
                if (roll == null)
                    roll = sizes[longest] > middle * 1.8f ? 45f : 0f;

                Vector3 faceDir = -axes[thin];
                camRot = Quaternion.LookRotation(faceDir, Quaternion.AngleAxis(roll.Value, faceDir) * axes[longest]);
            }
            else
            {
                // Everything else (bottle, statue, box): from the front, a bit to the side and a bit from above
                camRot = Quaternion.Euler(20f, 210f, 0f) * Quaternion.Euler(0f, 0f, -(roll ?? 0f));
            }
            Vector3 viewDir = camRot * Vector3.forward;

            // Fit the corners of the bounds in view, with a little margin
            Quaternion toCam = Quaternion.Inverse(camRot);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = Vector3.Scale(ext, new Vector3(
                    (i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = toCam * corner;
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            Vector2 mid = (min + max) * 0.5f;
            Vector2 half = (max - min) * 0.5f;
            float radius = Mathf.Max(ext.magnitude, 0.001f);

            var camGo = new GameObject("ItemSnapshot Camera");
            temp.Add(camGo);
            Place(camGo, Vector3.zero, usePreviewScene, previewScene);
            camGo.transform.rotation = camRot;
            camGo.transform.position = bounds.center + camRot * new Vector3(mid.x, mid.y, 0f)
                                       - viewDir * (radius * 2f + 0.5f);

            Camera cam = camGo.AddComponent<Camera>();
            cam.enabled = false; // only draws when told to, below
            if (usePreviewScene)
            {
                cam.scene = previewScene;
                cam.cameraType = CameraType.Preview;
            }
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(half.x, half.y, 0.001f) * 1.1f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = radius * 4f + 1f;
            cam.allowHDR = false;
            cam.allowMSAA = false; // MSAA on this target trips up URP's render passes; drawn twice as big instead

            // Key light from the top left of the view, and a soft fill from the other side
            AddLight(camRot * Quaternion.Euler(35f, 30f, 0f), 1.3f, layer, temp, usePreviewScene, previewScene);
            AddLight(camRot * Quaternion.Euler(-20f, -40f, 0f), 0.5f, layer, temp, usePreviewScene, previewScene);

            var ambient = new SphericalHarmonicsL2();
            ambient.AddAmbientLight(Ambient);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            RenderSettings.ambientProbe = ambient;
            RenderSettings.fog = false;

            // Drawn twice as big and scaled down, for smooth edges
            big = RenderTexture.GetTemporary(size * 2, size * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            big.filterMode = FilterMode.Bilinear;
            cam.targetTexture = big;
            cam.Render();
            cam.targetTexture = null;

            small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(big, small);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = small;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = previous;

            return tex;
        }
        finally
        {
            RenderSettings.ambientMode = oldAmbientMode;
            RenderSettings.ambientLight = oldAmbientLight;
            RenderSettings.ambientProbe = oldAmbientProbe;
            RenderSettings.fog = oldFog;

            if (big != null) RenderTexture.ReleaseTemporary(big);
            if (small != null) RenderTexture.ReleaseTemporary(small);

            // Off right away, so nothing shows up in this frame; gone for good after it
            foreach (Object obj in temp)
            {
                if (obj is GameObject go) go.SetActive(false);
                DestroyNow(obj);
            }
        }
    }

    // A copy with only the visible meshes, in the object's own space (its rotation in the level doesn't matter)
    static GameObject CopyMeshes(GameObject source, int layer, List<Object> temp)
    {
        var root = new GameObject("ItemSnapshot Copy");
        temp.Add(root);
        Matrix4x4 toSourceSpace = source.transform.worldToLocalMatrix;
        bool any = false;

        foreach (Renderer r in source.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled)
                continue;

            // Text in the level is blank anyway (notes are only written on the inspect view)
            if (r.GetComponent<TMP_Text>() != null)
                continue;

            Mesh mesh;
            if (r is MeshRenderer)
            {
                MeshFilter filter = r.GetComponent<MeshFilter>();
                mesh = filter != null ? filter.sharedMesh : null;
            }
            else if (r is SkinnedMeshRenderer skinned)
            {
                mesh = new Mesh();
                skinned.BakeMesh(mesh);
                temp.Add(mesh);
            }
            else
            {
                continue; // particles, sprites, lines
            }

            if (mesh == null)
                continue;

            var part = new GameObject(r.name);
            part.layer = layer;
            part.transform.SetParent(root.transform, false);

            Matrix4x4 m = toSourceSpace * r.transform.localToWorldMatrix;
            part.transform.localPosition = m.GetPosition();
            part.transform.localRotation = m.rotation;
            part.transform.localScale = m.lossyScale;

            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer copyRenderer = part.AddComponent<MeshRenderer>();
            copyRenderer.sharedMaterials = r.sharedMaterials;
            copyRenderer.shadowCastingMode = ShadowCastingMode.Off;
            copyRenderer.receiveShadows = false;
            copyRenderer.lightProbeUsage = LightProbeUsage.Off;
            copyRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;

            any = true;
        }

        return any ? root : null;
    }

    static void Place(GameObject go, Vector3 position, bool usePreviewScene, Scene previewScene)
    {
        if (usePreviewScene)
            SceneManager.MoveGameObjectToScene(go, previewScene);
        else
            go.hideFlags = HideFlags.HideAndDontSave;

        go.transform.SetPositionAndRotation(position, Quaternion.identity);
    }

    static Bounds GetBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers)
            bounds.Encapsulate(r.bounds);
        return bounds;
    }

    static void AddLight(Quaternion rotation, float intensity, int layer, List<Object> temp,
                         bool usePreviewScene, Scene previewScene)
    {
        var go = new GameObject("ItemSnapshot Light");
        temp.Add(go);
        Place(go, Vector3.zero, usePreviewScene, previewScene);
        go.transform.rotation = rotation;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.color = new Color(1f, 0.96f, 0.9f);
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << layer;
    }

    static void DestroyNow(Object obj)
    {
        if (Application.isPlaying)
            Object.Destroy(obj);
        else
            Object.DestroyImmediate(obj);
    }
}
