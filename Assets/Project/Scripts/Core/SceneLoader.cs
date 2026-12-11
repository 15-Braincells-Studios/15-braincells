using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project.Scripts.Core
{
    // Shows the loading screen while the next scene loads in the background.
    // Lives in the LoadingScreen prefab, which survives scene changes.
    // Call SceneLoader.Load("SceneName") instead of SceneManager.LoadScene.
    public class SceneLoader : MonoBehaviour
    {
        private const string PrefabPath = "LoadingScreen";

        private static SceneLoader _instance;

        [SerializeField] private CanvasGroup screen;
        [SerializeField] private UnityEngine.UI.Slider progressBar; // optional
        [SerializeField] private RectTransform spinner;             // optional
        [SerializeField] private float spinSpeed = 180f;
        [SerializeField] private float fadeTime = 0.3f;
        [SerializeField] private float minShowTime = 0.5f;          // avoids a one-frame flash

        public static bool IsLoading { get; private set; }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            SetVisible(0f);
        }

        private void Update()
        {
            if (spinner != null && screen.alpha > 0f)
                spinner.Rotate(0f, 0f, -spinSpeed * Time.unscaledDeltaTime);
        }

        public static void Load(string sceneName)
        {
            if (IsLoading) return; // ignore double clicks while a load is running

            var loader = GetInstance();
            if (loader == null)
            {
                Debug.LogWarning("SceneLoader: no LoadingScreen prefab found, loading without a loading screen.");
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
                return;
            }

            loader.StartCoroutine(loader.Run(sceneName));
        }

        public static void Reload() => Load(SceneManager.GetActiveScene().name);

        // Falls back to Resources so it also works when you press Play in a test scene
        // that doesn't have the prefab in it.
        private static SceneLoader GetInstance()
        {
            if (_instance != null) return _instance;

            var prefab = Resources.Load<SceneLoader>(PrefabPath);
            return prefab != null ? Instantiate(prefab) : null;
        }

        private IEnumerator Run(string sceneName)
        {
            IsLoading = true;
            Time.timeScale = 1f; // pause and result screens set this to 0
            if (progressBar != null) progressBar.value = 0f;

            screen.blocksRaycasts = true;
            yield return Fade(1f);

            float shownAt = Time.unscaledTime;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;

            // Async loads stop at 0.9 until activation is allowed.
            while (op.progress < 0.9f)
            {
                if (progressBar != null) progressBar.value = op.progress / 0.9f;
                yield return null;
            }

            if (progressBar != null) progressBar.value = 1f;
            while (Time.unscaledTime - shownAt < minShowTime)
                yield return null;

            // The new scene's Awake/Start (including case generation) run now,
            // behind the loading screen.
            op.allowSceneActivation = true;
            while (!op.isDone)
                yield return null;
            yield return null;

            yield return Fade(0f);
            screen.blocksRaycasts = false;
            IsLoading = false;
        }

        private IEnumerator Fade(float target)
        {
            float from = screen.alpha;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                screen.alpha = Mathf.Lerp(from, target, t / fadeTime);
                yield return null;
            }
            SetVisible(target);
        }

        private void SetVisible(float alpha)
        {
            screen.alpha = alpha;
            screen.blocksRaycasts = alpha > 0f;
        }
    }
}
