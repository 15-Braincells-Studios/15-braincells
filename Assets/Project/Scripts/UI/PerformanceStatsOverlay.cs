using System.Text;
using Unity.Profiling;
using UnityEngine;

/// <summary>
/// On-screen performance stats (FPS, CPU/GPU frame timing, rendering stats, memory).
/// Creates itself at startup and survives scene loads; no scene setup needed.
/// Turned on/off from the settings menu (PlayerPrefs key "ShowPerformanceStats").
/// Rendering counters (draw calls, batches, ...) only exist in the Editor and Development Builds.
/// </summary>
public class PerformanceStatsOverlay : MonoBehaviour
{
    public const string PrefKey = "ShowPerformanceStats";

    private const float RefreshInterval = 0.25f;

    private static PerformanceStatsOverlay instance;

    public static bool IsEnabled => PlayerPrefs.GetInt(PrefKey, 0) == 1;

    public static void SetEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(PrefKey, enabled ? 1 : 0);
        PlayerPrefs.Save();

        if (instance == null)
            Bootstrap();

        instance.SetVisible(enabled);
        Debug.Log("[PerformanceStats] Overlay " + (enabled ? "on" : "off"));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
            return;

        var go = new GameObject(nameof(PerformanceStatsOverlay));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PerformanceStatsOverlay>();
    }

    private bool visible;

    // FPS / frame time
    private int frameCount;
    private float elapsed;
    private float worstFrame;

    // CPU / GPU timing
    private readonly FrameTiming[] frameTimings = new FrameTiming[1];
    private double cpuMainSum, cpuRenderSum, gpuSum;
    private int timingSamples;

    // Rendering + memory counters
    private ProfilerRecorder drawCallsRecorder;
    private ProfilerRecorder batchesRecorder;
    private ProfilerRecorder setPassRecorder;
    private ProfilerRecorder trianglesRecorder;
    private ProfilerRecorder verticesRecorder;
    private ProfilerRecorder systemMemoryRecorder;
    private ProfilerRecorder reservedMemoryRecorder;
    private ProfilerRecorder gcMemoryRecorder;

    private readonly StringBuilder sb = new StringBuilder(512);
    private string text = string.Empty;

    private GUIStyle style;
    private Texture2D background;

    private void Awake()
    {
        SetVisible(IsEnabled);
    }

    private void OnDestroy()
    {
        StopRecorders();

        if (background != null)
            Destroy(background);

        if (instance == this)
            instance = null;
    }

    private void SetVisible(bool value)
    {
        if (visible == value)
            return;

        visible = value;

        if (visible)
        {
            StartRecorders();
            ResetSamples();
            text = "Measuring...";
        }
        else
        {
            StopRecorders();
        }
    }

    private void StartRecorders()
    {
        drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        batchesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        trianglesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        verticesRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
        systemMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        reservedMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Reserved Memory");
        gcMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Reserved Memory");
    }

    private void StopRecorders()
    {
        drawCallsRecorder.Dispose();
        batchesRecorder.Dispose();
        setPassRecorder.Dispose();
        trianglesRecorder.Dispose();
        verticesRecorder.Dispose();
        systemMemoryRecorder.Dispose();
        reservedMemoryRecorder.Dispose();
        gcMemoryRecorder.Dispose();
    }

    private void ResetSamples()
    {
        frameCount = 0;
        elapsed = 0f;
        worstFrame = 0f;
        cpuMainSum = cpuRenderSum = gpuSum = 0;
        timingSamples = 0;
    }

    private void Update()
    {
        if (!visible)
            return;

        float dt = Time.unscaledDeltaTime;
        frameCount++;
        elapsed += dt;
        if (dt > worstFrame)
            worstFrame = dt;

        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, frameTimings) > 0)
        {
            cpuMainSum += frameTimings[0].cpuMainThreadFrameTime;
            cpuRenderSum += frameTimings[0].cpuRenderThreadFrameTime;
            gpuSum += frameTimings[0].gpuFrameTime;
            timingSamples++;
        }

        if (elapsed >= RefreshInterval)
        {
            BuildText();
            ResetSamples();
        }
    }

    private void BuildText()
    {
        float fps = frameCount / elapsed;
        float avgMs = elapsed * 1000f / frameCount;

        sb.Clear();
        sb.Append("FPS  ").Append(fps.ToString("0"))
          .Append("   (avg ").Append(avgMs.ToString("0.0"))
          .Append(" ms, worst ").Append((worstFrame * 1000f).ToString("0.0")).Append(" ms)\n");

        sb.Append("CPU main    ").Append(FormatMs(cpuMainSum)).Append('\n');
        sb.Append("CPU render  ").Append(FormatMs(cpuRenderSum)).Append('\n');
        sb.Append("GPU         ").Append(FormatMs(gpuSum)).Append('\n');

        sb.Append('\n');
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        sb.Append("Draw calls  ").Append(FormatCount(drawCallsRecorder)).Append('\n');
        sb.Append("Batches     ").Append(FormatCount(batchesRecorder)).Append('\n');
        sb.Append("SetPass     ").Append(FormatCount(setPassRecorder)).Append('\n');
        sb.Append("Triangles   ").Append(FormatCount(trianglesRecorder)).Append('\n');
        sb.Append("Vertices    ").Append(FormatCount(verticesRecorder)).Append('\n');
#else
        sb.Append("Rendering stats: Development Build only\n");
#endif

        sb.Append('\n');
        sb.Append("Memory used     ").Append(FormatMb(systemMemoryRecorder)).Append('\n');
        sb.Append("Unity reserved  ").Append(FormatMb(reservedMemoryRecorder)).Append('\n');
        sb.Append("GC reserved     ").Append(FormatMb(gcMemoryRecorder));

        text = sb.ToString();
    }

    private string FormatMs(double sum)
    {
        if (timingSamples == 0 || sum <= 0)
            return "n/a";

        return (sum / timingSamples).ToString("0.00") + " ms";
    }

    private static string FormatCount(ProfilerRecorder recorder)
    {
        if (!recorder.Valid)
            return "n/a";

        long value = recorder.LastValue;
        if (value >= 1_000_000)
            return (value / 1_000_000f).ToString("0.00") + " M";
        if (value >= 10_000)
            return (value / 1_000f).ToString("0.0") + " K";
        return value.ToString();
    }

    private static string FormatMb(ProfilerRecorder recorder)
    {
        if (!recorder.Valid || recorder.LastValue <= 0)
            return "n/a";

        return (recorder.LastValue / (1024f * 1024f)).ToString("0") + " MB";
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        if (style == null)
        {
            background = new Texture2D(1, 1);
            background.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.7f));
            background.Apply();

            style = new GUIStyle(GUI.skin.label)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Menlo", "Consolas", "Courier New" }, 14),
                richText = false,
                wordWrap = false,
                padding = new RectOffset(10, 10, 8, 8),
            };
            style.normal.background = background;
            style.normal.textColor = Color.white;
        }

        // Scale with screen height so it stays readable on Retina / 4K screens.
        float scale = Mathf.Max(1f, Screen.height / 1080f);
        style.fontSize = Mathf.RoundToInt(14 * scale);

        var content = new GUIContent(text);
        Vector2 size = style.CalcSize(content);
        GUI.Label(new Rect(10 * scale, 10 * scale, size.x, size.y), content, style);
    }
}
