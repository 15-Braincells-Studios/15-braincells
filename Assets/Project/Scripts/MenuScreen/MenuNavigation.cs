using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class MenuNavigation : MonoBehaviour
{
    public void SelectButton(GameObject button)
    {
        if (button == null || !button.activeInHierarchy)
            return;

        if (EventSystem.current.currentSelectedGameObject == button)
            return;

        StartCoroutine(SelectButtonNextFrame(button));
    }

    private IEnumerator SelectButtonNextFrame(GameObject button)
    {
        yield return null;

        if (button == null || !button.activeInHierarchy)
            yield break;

        EventSystem.current.SetSelectedGameObject(button);
    }
}