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

        KeepVisibleAtAnyFov(currentCandle);
    }

    // The held candle is drawn by the "HeldItem" render features with their own FOV (70), but Unity
    // still culls it with the player camera's FOV. With a lower FOV setting the bottom of the candle
    // (the holder) falls outside that view and gets culled. Growing the bounds to about 2 m around
    // the candle makes them always reach the camera, so the parts are never culled.
    private static void KeepVisibleAtAnyFov(GameObject candle)
    {
        const float worldSize = 2f;

        foreach (MeshRenderer meshRenderer in candle.GetComponentsInChildren<MeshRenderer>(true))
        {
            Vector3 scale = meshRenderer.transform.lossyScale;
            Vector3 localSize = new Vector3(
                worldSize / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
                worldSize / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
                worldSize / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));

            meshRenderer.localBounds = new Bounds(meshRenderer.localBounds.center, localSize);
        }
    }

    public void SetCandleVisible(bool visible)
    {
        if (currentCandle == null) return;

        currentCandle.SetActive(visible);
    }
    
    public void UnequipCandle()
    {
        if (currentCandle == null) return;
        Destroy(currentCandle);
        currentCandle = null;
    }
}