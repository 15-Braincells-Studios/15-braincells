using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class SensitivitySlider : MonoBehaviour
{
    private Slider slider;
    private PlayerMovement player;

    void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0.2f;
        slider.maxValue = 3f;
        slider.onValueChanged.AddListener(OnChanged);
    }

    void OnEnable()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>();
        
        if (player != null)
            slider.SetValueWithoutNotify(player.SensitivityMultiplier);
    }

    void OnChanged(float value)
    {
        if (player != null)
            player.SetSensitivityMultiplier(value);
    }
}