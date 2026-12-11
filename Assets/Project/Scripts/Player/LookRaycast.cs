using UnityEngine;

// The ray from the middle of the screen, shared by every script that wants to know
// what the player is looking at. It is cast once per frame; scripts that ask later
// in the same frame get the same result instead of casting their own ray.
public static class LookRaycast
{
    // The ray is always cast this far; each script then checks its own range
    private const float MaxRange = 10f;

    private static int castFrame = -1;
    private static Camera castCamera;
    private static bool hasHit;
    private static RaycastHit lastHit;
    private static int raycastMask;

    // True if the camera looks at something within range (range at most MaxRange)
    public static bool TryGetHit(Camera camera, float range, out RaycastHit hit)
    {
        hit = default;

        if (camera == null)
            return false;

        // only cast the first time this frame
        if (castFrame != Time.frameCount || castCamera != camera)
        {
            if (raycastMask == 0)
                raycastMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");

            Transform cameraTransform = camera.transform;
            hasHit = Physics.Raycast(cameraTransform.position, cameraTransform.forward,
                                     out lastHit, MaxRange, raycastMask);

            castFrame = Time.frameCount;
            castCamera = camera;
        }

        if (!hasHit || lastHit.distance > range)
            return false;

        hit = lastHit;
        return true;
    }
}
