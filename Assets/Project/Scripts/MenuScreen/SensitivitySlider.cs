using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Slider))]
public class SensitivitySlider : MonoBehaviour
{
    [SerializeField] private TMP_Text valueText;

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

        UpdateLabel(slider.value);
    }

    void OnChanged(float value)
    {
        if (player != null)
            player.SetSensitivityMultiplier(value);

        UpdateLabel(value);
    }

    void UpdateLabel(float value)
    {
        if (valueText != null)
            valueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}