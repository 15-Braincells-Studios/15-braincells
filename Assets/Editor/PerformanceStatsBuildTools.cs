using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor helpers for the performance stats overlay:
/// - Tools/Performance Stats/Add Settings Toggle: adds the "Show performance stats" toggle to the
///   Graphics settings panel (RightPage prefab) and wires it to SettingsMenuManager (SettingsPanel prefab).
/// - Tools/Performance Stats/Build macOS (Development): makes a Development Build for macOS so the
///   rendering stats (draw calls, batches, ...) are available in the overlay.
/// Both can also run from the command line with -executeMethod.
/// </summary>
public static class PerformanceStatsBuildTools
{
    private const string RightPagePath = "Assets/Project/Prefabs/MenuScreen/RightPage.prefab";
    private const string SettingsPanelPath = "Assets/Project/Prefabs/MenuScreen/SettingsPanel.prefab";
    private const string MenuCanvasPath = "Assets/Project/Prefabs/Canvasses/MenuCanvas.prefab";
    private const string ToggleName = "PerformanceStatsToggle";
    private const string LabelName = "PerformanceStatsLabel";
    private const string MacBuildPath = "Builds/MacDev/WhispersOfTreason.app";

    [MenuItem("Tools/Performance Stats/Add Settings Toggle")]
    public static void AddSettingsToggle()
    {
        // 1. Create the toggle + label inside GraphicsPanel in the RightPage prefab.
        GameObject rightPage = PrefabUtility.LoadPrefabContents(RightPagePath);
        try
        {
            Transform graphicsPanel = rightPage.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "GraphicsPanel");
            if (graphicsPanel == null)
                throw new System.Exception("GraphicsPanel not found in " + RightPagePath);

            if (graphicsPanel.Find(ToggleName) == null)
            {
                // Label: copy of the Field of View label so it matches the existing style.
                Transform fovSlider = graphicsPanel.Find("FovSlider");
                TMP_Text fovLabel = graphicsPanel.GetComponentsInChildren<TMP_Text>(true)
                    .Where(t => t.transform.parent == graphicsPanel)
                    .OrderBy(t => ((RectTransform)t.transform).anchoredPosition.y)
                    .First(); // lowest label = Field of View

                GameObject label = Object.Instantiate(fovLabel.gameObject, graphicsPanel);
                label.name = LabelName;
                var labelRect = (RectTransform)label.transform;
                Vector2 fovLabelPos = ((RectTransform)fovLabel.transform).anchoredPosition;
                labelRect.anchoredPosition = fovLabelPos + new Vector2(0f, -90f);
                label.GetComponent<TMP_Text>().text = "Show performance stats";

                // Toggle: standard UGUI toggle without its legacy text label.
                var resources = new DefaultControls.Resources
                {
                    standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                    background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                    checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                };
                GameObject toggle = DefaultControls.CreateToggle(resources);
                toggle.name = ToggleName;
                toggle.layer = graphicsPanel.gameObject.layer;
                foreach (Transform child in toggle.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = graphicsPanel.gameObject.layer;

                Text legacyLabel = toggle.GetComponentInChildren<Text>(true);
                if (legacyLabel != null)
                    Object.DestroyImmediate(legacyLabel.gameObject);

                toggle.transform.SetParent(graphicsPanel, false);
                var toggleRect = (RectTransform)toggle.transform;
                toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0.5f, 0.5f);
                toggleRect.sizeDelta = new Vector2(30f, 30f);
                float x = fovSlider != null ? ((RectTransform)fovSlider).anchoredPosition.x - 65f : fovLabelPos.x - 85f;
                toggleRect.anchoredPosition = new Vector2(x, labelRect.anchoredPosition.y - 28f);

                // Make the default 20x20 background fill the 30x30 toggle.
                var bg = (RectTransform)toggle.transform.Find("Background");
                if (bg != null)
                {
                    bg.anchorMin = Vector2.zero;
                    bg.anchorMax = Vector2.one;
                    bg.offsetMin = bg.offsetMax = Vector2.zero;
                }

                toggle.GetComponent<Toggle>().isOn = false;

                PrefabUtility.SaveAsPrefabAsset(rightPage, RightPagePath);
                Debug.Log("[PerformanceStats] Toggle added to GraphicsPanel in " + RightPagePath);
            }
            else
            {
                Debug.Log("[PerformanceStats] Toggle already exists in " + RightPagePath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(rightPage);
        }

        // 2. Wire the toggle + label to every SettingsMenuManager (main menu settings + pause menu settings).
        WireToggle(SettingsPanelPath);
        WireToggle(MenuCanvasPath);

        AssetDatabase.SaveAssets();
    }

    private static void WireToggle(string prefabPath)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            foreach (var manager in root.GetComponentsInChildren<SettingsMenuManager>(true))
            {
                var so = new SerializedObject(manager);
                var panel = so.FindProperty("graphicsSettingsPanel").objectReferenceValue as GameObject;
                if (panel == null)
                    throw new System.Exception("SettingsMenuManager in " + prefabPath + " has no graphicsSettingsPanel");

                Transform toggle = panel.transform.Find(ToggleName);
                Transform label = panel.transform.Find(LabelName);
                if (toggle == null || label == null)
                    throw new System.Exception("Toggle not found under " + panel.name + " in " + prefabPath);

                so.FindProperty("performanceStatsToggle").objectReferenceValue = toggle.GetComponent<Toggle>();
                so.FindProperty("performanceStatsText").objectReferenceValue = label.GetComponent<TMP_Text>();
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[PerformanceStats] Toggle wired to SettingsMenuManager in " + prefabPath);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Performance Stats/Build macOS (Development)")]
    public static void BuildMacDevelopment()
    {
        // CPU/GPU frame timings in builds need this.
        PlayerSettings.enableFrameTimingStats = true;
        AssetDatabase.SaveAssets();

        // Universal build: runs on Intel and Apple silicon Macs.
        EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64ARM64");

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(MacBuildPath));

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = MacBuildPath,
            target = BuildTarget.StandaloneOSX,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.Development,
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[PerformanceStats] Build {report.summary.result}: {report.summary.outputPath} " +
                  $"({report.summary.totalErrors} errors, {report.summary.totalTime})");

        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>Command line entry: adds the toggle, then builds.</summary>
    public static void SetupAndBuildMac()
    {
        AddSettingsToggle();
        BuildMacDevelopment();
    }
}
