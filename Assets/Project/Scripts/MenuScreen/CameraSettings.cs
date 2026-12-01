using UnityEngine;
using Unity.Cinemachine;

[RequireComponent(typeof(CinemachineCamera))]
public class CameraSettings : MonoBehaviour
{
    [SerializeField] private float defaultFOV = 70f;
    [SerializeField] public float minFOV = 40;
    [SerializeField] public float maxFOV = 90;

    private CinemachineCamera vcam;

    private void Awake()
    {
        vcam = GetComponent<CinemachineCamera>();
        Apply(PlayerPrefs.GetFloat("FOV", defaultFOV));
    }

    public void Apply(float fov)
    {
        vcam.Lens.FieldOfView = Mathf.Clamp(fov, minFOV, maxFOV);
    }
}   