using UnityEngine;

public class Drawer : Openable
{
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 0f, 0.28f);
    [SerializeField] private float openSpeed = 1f;
    private Vector3 startPosition;

    private void Start()
    {
        // Position of the closed drawer
        startPosition = transform.localPosition;
    }

    void Update()
    {
        // Set a target location, then move towards that location if true
        Vector3 target = IsOpen ? startPosition + openOffset : startPosition;
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, openSpeed * Time.deltaTime);

        if (transform.localPosition != target) return; // still moving

        if (!IsOpen) ReachedClosed();

        // in place: stop running Update until the next Toggle
        enabled = false;
    }
}
