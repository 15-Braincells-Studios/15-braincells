using UnityEngine;

// Keeps the held light inside the player (so never inside a wall) and dims it close to walls.
[RequireComponent(typeof(Light))]
public class KeepLightOutOfWalls : MonoBehaviour
{
    [SerializeField] private float fullBrightnessDistance = 1.2f;
    [SerializeField, Range(0f, 1f)] private float minimumBrightness = 0.1f;
    [SerializeField] private float heightBelowCamera = 0.2f;
    [SerializeField] private float fadeSpeed = 10f;
    [SerializeField] private LayerMask wallMask = Physics.DefaultRaycastLayers;

    private Light candleLight;
    private Transform cam;
    private float baseIntensity;

    void Start()
    {
        candleLight = GetComponent<Light>();
        baseIntensity = candleLight.intensity;
        cam = Camera.main.transform;
    }

    void LateUpdate()
    {
        transform.position = cam.position + Vector3.down * heightBelowCamera;

        // find the closest wall in 8 directions around the player
        float closest = fullBrightnessDistance;
        for (int angle = 0; angle < 360; angle += 45)
        {
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

            if (Physics.Raycast(cam.position, direction, out RaycastHit hit, closest,
                    wallMask, QueryTriggerInteraction.Ignore))
            {
                closest = hit.distance;
            }
        }

        // light gets stronger with the square of the distance, so dim the same way
        float t = closest / fullBrightnessDistance;
        float target = baseIntensity * Mathf.Max(t * t, minimumBrightness);
        candleLight.intensity = Mathf.Lerp(candleLight.intensity, target, fadeSpeed * Time.deltaTime);
    }
}