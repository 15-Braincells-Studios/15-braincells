using System.Collections.Generic;
using UnityEngine;

// Runs every torch in the scene from one place:
// - Distance: torches far from the camera switch off their light, smoke and embers and stop flickering.
//   Between fadeStartDistance and cullDistance the light fades out, so you never see one pop off.
// - Floors: torches on another floor than the camera fade out too. Their light still reaches through
//   the floor into the rooms below, so the GPU would otherwise keep working on lights you can't see.
// - Shadows: point light shadows are expensive (6 shadow maps per torch) and URP only has room for a few.
//   Only the torches closest to the camera get them, faded in and out. The rest still light the room.
// - Candles: lights with a DistanceCulledLight switch off when far away, checked a few times per second.
// One Update here instead of one per torch also saves the cost of ~190 separate Update calls.
// You don't have to place this anywhere: the first torch that turns on creates it.
public class TorchShadowManager : MonoBehaviour
{
    [Header("Distance")]
    [Tooltip("Torches start fading out from this distance")]
    public float fadeStartDistance = 22f;
    [Tooltip("Torches further away than this are fully off (light, smoke and embers)")]
    public float cullDistance = 30f;
    [Tooltip("How fast torches fade in and out when they switch, per second (2 = half a second)")]
    public float switchFadeSpeed = 2f;

    [Header("Floors")]
    [Tooltip("Height of one castle floor. Ground floor is 0 up to this height, first floor above it, ...")]
    public float floorHeight = 4f;

    [Header("Shadows")]
    [Tooltip("How many torches may cast shadows at the same time")]
    public int maxShadowedTorches = 4;
    [Tooltip("Torches further away than this never get shadows")]
    public float maxShadowDistance = 20f;
    [Tooltip("Seconds between checking which torches are closest")]
    public float refreshInterval = 0.25f;
    [Tooltip("How fast shadows fade in and out")]
    public float fadeSpeed = 3f;

    // A torch switches back on a little closer than where it switched off,
    // so standing right on the edge doesn't toggle it every frame
    private const float RangeMargin = 1f;

    private static TorchShadowManager instance;
    private static readonly List<TorchFlicker> torches = new List<TorchFlicker>();
    private static readonly List<DistanceCulledLight> simpleLights = new List<DistanceCulledLight>();

    private readonly HashSet<TorchFlicker> shadowed = new HashSet<TorchFlicker>();
    private Vector3 cameraPosition;
    private float refreshTimer;

    public static void Register(TorchFlicker torch)
    {
        if (!torches.Contains(torch))
            torches.Add(torch);

        EnsureInstance();
    }

    public static void Unregister(TorchFlicker torch)
    {
        torches.Remove(torch);
    }

    // Small lights that only switch off with distance (candles). Checked every refreshInterval, not every frame.
    public static void RegisterLight(DistanceCulledLight light)
    {
        if (!simpleLights.Contains(light))
            simpleLights.Add(light);

        EnsureInstance();
    }

    public static void UnregisterLight(DistanceCulledLight light)
    {
        simpleLights.Remove(light);
    }

    private static void EnsureInstance()
    {
        if (instance == null && Application.isPlaying)
        {
            GameObject managerObject = new GameObject("TorchShadowManager");
            instance = managerObject.AddComponent<TorchShadowManager>();
        }
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        cameraPosition = cam.transform.position;

        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = refreshInterval;
            PickClosestTorches();

            for (int i = 0; i < simpleLights.Count; i++)
                simpleLights[i].Refresh(cameraPosition);
        }

        int cameraFloor = FloorOf(cameraPosition.y);
        float step = fadeSpeed * Time.deltaTime;
        float switchStep = switchFadeSpeed * Time.deltaTime;
        for (int i = 0; i < torches.Count; i++)
        {
            TorchFlicker torch = torches[i];
            float distance = Vector3.Distance(torch.Position, cameraPosition);

            // how bright this torch should be: 0 when too far or on another floor
            float cullEdge = torch.InRange ? cullDistance : cullDistance - RangeMargin;
            float fadeTarget = 0f;
            if (distance < cullEdge && IsOnVisibleFloor(torch, cameraFloor))
                fadeTarget = 1f - Mathf.InverseLerp(fadeStartDistance, cullDistance, distance);

            // ease towards it, so walking up the stairs fades the floors over instead of switching
            torch.Fade = Mathf.MoveTowards(torch.Fade, fadeTarget, switchStep);
            torch.SetInRange(torch.Fade > 0f || fadeTarget > 0f);
            if (!torch.InRange)
                continue;

            // fade shadows towards their target
            float shadowTarget = shadowed.Contains(torch) ? 1f : 0f;
            if (!Mathf.Approximately(torch.ShadowWeight, shadowTarget))
                torch.SetShadowWeight(Mathf.MoveTowards(torch.ShadowWeight, shadowTarget, step));

            torch.Tick();
        }
    }

    private void PickClosestTorches()
    {
        torches.Sort(CompareDistance);

        shadowed.Clear();
        int cameraFloor = FloorOf(cameraPosition.y);
        float maxSqr = maxShadowDistance * maxShadowDistance;
        for (int i = 0; i < torches.Count && shadowed.Count < maxShadowedTorches; i++)
        {
            if ((torches[i].Position - cameraPosition).sqrMagnitude > maxSqr)
                break;
            if (IsOnVisibleFloor(torches[i], cameraFloor))
                shadowed.Add(torches[i]);
        }
    }

    private int FloorOf(float height)
    {
        return Mathf.FloorToInt(height / floorHeight);
    }

    private bool IsOnVisibleFloor(TorchFlicker torch, int cameraFloor)
    {
        return torch.lightsOtherFloors || FloorOf(torch.Position.y) == cameraFloor;
    }

    private int CompareDistance(TorchFlicker a, TorchFlicker b)
    {
        float da = (a.Position - cameraPosition).sqrMagnitude;
        float db = (b.Position - cameraPosition).sqrMagnitude;
        return da.CompareTo(db);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
