using UnityEngine;

// Turns a small, static light off when the camera is far away, so the GPU skips it.
// For lights that don't flicker, like candles. Torches use TorchFlicker instead.
// This script has no Update of its own: TorchShadowManager checks all of them a few times per second.
// The flame mesh stays visible, only the light goes off.
[RequireComponent(typeof(Light))]
public class DistanceCulledLight : MonoBehaviour
{
    [Tooltip("The light turns off when the camera is further away than this")]
    public float cullDistance = 15f;

    // the light switches back on a little closer than where it switched off,
    // so standing right on the edge doesn't toggle it every check
    private const float RangeMargin = 1f;

    private Light lightSource;
    private bool inRange = true;

    void Awake()
    {
        lightSource = GetComponent<Light>();
    }

    void OnEnable()
    {
        TorchShadowManager.RegisterLight(this);
    }

    void OnDisable()
    {
        TorchShadowManager.UnregisterLight(this);

        // turn the light back on, so a disabled script never leaves a light stuck off
        if (lightSource != null)
            lightSource.enabled = true;
        inRange = true;
    }

    // Called by TorchShadowManager a few times per second
    public void Refresh(Vector3 cameraPosition)
    {
        // candles can be carried or knocked over, so read the position every time
        float edge = inRange ? cullDistance : cullDistance - RangeMargin;
        bool shouldBeOn = (transform.position - cameraPosition).sqrMagnitude < edge * edge;

        if (shouldBeOn == inRange)
            return;

        inRange = shouldBeOn;
        lightSource.enabled = shouldBeOn;
    }
}
