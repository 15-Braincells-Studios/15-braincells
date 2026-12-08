using UnityEngine;

// Anything the player can open and close with Interact (drawers, doors, lids)
public abstract class Openable : MonoBehaviour
{
    public abstract void Toggle();
}
