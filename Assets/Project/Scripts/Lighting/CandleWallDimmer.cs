using UnityEngine;

[RequireComponent(typeof(Light))]
public class CandleWallDimmer : MonoBehaviour
{
    [SerializeField] private float checkDistance = 2f;
    [SerializeField] private float minMultiplier = 0.1f;
    [SerializeField] private float smooth = 10f;
    [SerializeField] private LayerMask wallMask = ~0;

    private Light candleLight;
    private Transform rayOrigin;
    private float baseIntensity;

    void Awake()
    {
        candleLight = GetComponent<Light>();
        baseIntensity = candleLight.intensity;
    }

    void Update()
    {
        if (rayOrigin == null)
        {
            if (Camera.main == null) return;
            rayOrigin = Camera.main.transform;
        }

        float multiplier = 1f;

        if (Physics.Raycast(rayOrigin.position, rayOrigin.forward,
                out RaycastHit hit, checkDistance, wallMask, QueryTriggerInteraction.Ignore))
        {
            float t = hit.distance / checkDistance;
            multiplier = Mathf.Lerp(minMultiplier, 1f, t * t * t);
        }

        candleLight.intensity = Mathf.Lerp(
            candleLight.intensity, baseIntensity * multiplier, Time.deltaTime * smooth);
    }
}