
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LoadingScreenManager : MonoBehaviour
{
    public static string TargetScene;

    [Header("Loading UI")]
    [SerializeField] private Image loadingBar;
    [SerializeField] private TMP_Text loadingText;

    private void Start()
    {
        StartCoroutine(LoadTargetScene());
    }

    private IEnumerator LoadTargetScene()
    {
        // Start loading the requested level
        AsyncOperation operation =
            SceneManager.LoadSceneAsync(TargetScene);

        // Wait until the scene is ready
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            // Convert progress (0 - 0.9) to (0 - 1)
            float progress = Mathf.Clamp01(
                operation.progress / 0.9f
            );

            // Update loading bar
            loadingBar.fillAmount = progress;

            // Update percentage text
            loadingText.text =
                Mathf.RoundToInt(progress * 100) + "%";

            yield return null;
        }

        // Show 100%
        loadingBar.fillAmount = 1f;
        loadingText.text = "100%";

        // Activate the new scene
        operation.allowSceneActivation = true;
    }

    public static void Load(string sceneName)
    {
        TargetScene = sceneName;

        SceneManager.LoadScene("LoadingScene");
    }
}
