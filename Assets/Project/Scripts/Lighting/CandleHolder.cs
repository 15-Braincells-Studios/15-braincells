using UnityEngine;

public class CandleHolder : MonoBehaviour
{
    [SerializeField] private GameObject candlePrefab;
    [SerializeField] private Transform handSocket;

    private GameObject currentCandle;

    void Start()
    {
        EquipCandle();
    }

    public void EquipCandle()
    {
        if (currentCandle != null) return;

        currentCandle = Instantiate(candlePrefab, handSocket);
        currentCandle.transform.localPosition = Vector3.zero;
        currentCandle.transform.localRotation = Quaternion.identity;
    }

    public void UnequipCandle()
    {
        if (currentCandle == null) return;
        Destroy(currentCandle);
        currentCandle = null;
    }
}