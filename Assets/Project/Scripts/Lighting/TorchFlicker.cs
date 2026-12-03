using UnityEngine;

// Makes a torch light and its flame flicker together.
// Uses smooth Perlin noise (not Random) so it looks like real fire, and every torch
// gets its own random offset so they never flicker in sync.
// This script has no Update of its own: TorchShadowManager calls Tick() on the torches near the camera,
// switches far away torches off (light, smoke, embers) and hands out shadows to the closest few.
// The flame only gets its height changed here (a transform change). Its colour flicker and random seed
// live in the StylizedFlame shader, so we never touch the material: a MaterialPropertyBlock would
// break the SRP Batcher for every flame.
public class TorchFlicker : MonoBehaviour
{
    [Header("References")]
    public Light torchLight;
    public Renderer flameRenderer;

    [Header("Light")]
    public float baseIntensity = 3f;
    public float baseRange = 7f;
    public Color coolColor = new Color(1f, 0.45f, 0.15f);
    public Color hotColor = new Color(1f, 0.65f, 0.3f);

    [Header("Flicker")]
    [Tooltip("How fast the flicker moves")]
    public float flickerSpeed = 3f;
    [Range(0f, 1f)] public float intensityVariation = 0.25f;
    [Range(0f, 1f)] public float rangeVariation = 0.08f;
    [Tooltip("How far the light wobbles around, this makes the shadows sway")]
    public float positionJitter = 0.015f;

    [Header("Flame")]
    [Range(0f, 1f)] public float flameScaleVariation = 0.12f;

    [Header("Shadows")]
    [Tooltip("1 = walls block all light. Lower lets light through walls.")]
    [Range(0f, 1f)] public float shadowStrength = 1f;

    [Header("Culling")]
    [Tooltip("Normally a torch turns off when the player is on another floor. Tick this for torches in halls you can see from both floors, like a balcony.")]
    public bool lightsOtherFloors = false;

    // other systems (wind, the player walking past, ...) can push this up or down later
    public float IntensityMultiplier { get; set; } = 1f;

    // 1 = full brightness, 0 = faded out. Set by TorchShadowManager so torches that are far away
    // or on another floor fade instead of popping off
    public float Fade { get; set; } = 1f;

    // false when the camera is far away or on another floor: light, smoke and embers are off and Tick() isn't called
    public bool InRange { get; private set; } = true;

    // torches don't move, so the manager uses this instead of reading the transform every frame
    public Vector3 Position { get; private set; }

    public float ShadowWeight => shadowWeight;

    private float seed;
    private Vector3 lightBasePosition;
    private Vector3 flameBaseScale;
    private float shadowWeight;
    private ParticleSystem[] particles;

    void Awake()
    {
        seed = Random.Range(0f, 1000f);
        Position = transform.position;
        particles = GetComponentsInChildren<ParticleSystem>(true);

        if (torchLight != null)
            lightBasePosition = torchLight.transform.localPosition;

        if (flameRenderer != null)
            flameBaseScale = flameRenderer.transform.localScale;

        // no shadows until the manager says this torch is close enough
        SetShadowWeight(0f);
    }

    void OnEnable()
    {
        TorchShadowManager.Register(this);
    }

    void OnDisable()
    {
        TorchShadowManager.Unregister(this);
    }

    // Called every frame by TorchShadowManager, only while the torch is in range
    public void Tick()
    {
        float t = Time.time * flickerSpeed;

        // two layers of noise: a slow breathing and a faster crackle
        float slow = Mathf.PerlinNoise(seed, t * 0.35f);
        float fast = Mathf.PerlinNoise(seed + 37.1f, t * 1.7f);
        float flicker = slow * 0.65f + fast * 0.35f; // 0..1, mostly around 0.5

        float strength = (flicker - 0.5f) * 2f; // -1..1

        if (torchLight != null)
        {
            torchLight.intensity = baseIntensity * IntensityMultiplier * Fade * (1f + strength * intensityVariation);
            torchLight.range = baseRange * (1f + strength * rangeVariation);
            torchLight.color = Color.Lerp(coolColor, hotColor, flicker);

            Vector3 wobble = new Vector3(
                Mathf.PerlinNoise(seed + 11.3f, t) - 0.5f,
                Mathf.PerlinNoise(seed + 23.7f, t) - 0.5f,
                Mathf.PerlinNoise(seed + 41.9f, t) - 0.5f) * (positionJitter * 2f);
            torchLight.transform.localPosition = lightBasePosition + wobble;
        }

        if (flameRenderer != null)
        {
            float flameStrength = 1f + strength * flameScaleVariation;
            flameRenderer.transform.localScale = new Vector3(
                flameBaseScale.x,
                flameBaseScale.y * flameStrength * Mathf.Max(IntensityMultiplier, 0f),
                flameBaseScale.z);
        }
    }

    // Far away torches (or ones on another floor) turn their light off (so the GPU skips it) and stop making smoke and embers.
    // The flame mesh stays visible, so you still see the torch burning down a long corridor.
    public void SetInRange(bool inRange)
    {
        if (InRange == inRange)
            return;
        InRange = inRange;

        if (torchLight != null)
            torchLight.enabled = inRange;

        if (!inRange)
            SetShadowWeight(0f);

        // empty after scripts recompile during play mode, Awake doesn't run again then
        if (particles == null)
            return;

        foreach (ParticleSystem system in particles)
        {
            if (inRange)
                system.Play(false);
            else
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting); // let the last smoke drift away
        }
    }

    // 0 = no shadows, 1 = full shadows. Called by TorchShadowManager, fades in and out
    public void SetShadowWeight(float weight)
    {
        shadowWeight = weight;
        if (torchLight == null)
            return;

        torchLight.shadows = shadowWeight > 0.01f ? LightShadows.Soft : LightShadows.None;
        torchLight.shadowStrength = shadowStrength * shadowWeight;
    }
}
