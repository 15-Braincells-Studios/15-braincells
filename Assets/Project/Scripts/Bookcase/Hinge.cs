using UnityEngine;

// Swings around its own pivot, so the pivot has to sit on the hinge
public class Hinge : Openable
{
    [SerializeField] private Vector3 openAngles = new Vector3(0f, 100f, 0f);
    [SerializeField] private float openSpeed = 180f; // degrees per second
    private Quaternion closedRotation;
    private bool isOpen;

    private void Start()
    {
        closedRotation = transform.localRotation;
    }

    public override void Toggle()
    {
        isOpen = !isOpen;
    }

    private void Update()
    {
        Quaternion target = isOpen ? closedRotation * Quaternion.Euler(openAngles) : closedRotation;
        transform.localRotation = Quaternion.RotateTowards(transform.localRotation, target, openSpeed * Time.deltaTime);
    }
}
