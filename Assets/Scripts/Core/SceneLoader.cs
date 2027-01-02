using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Changes scene with a quick fade to black instead of a hard cut.
// It builds its own black overlay, so it doesn't need placing in any scene.
public class SceneLoader : MonoBehaviour
{
    private const float FadeTime = 0.3f;

    private static SceneLoader instance;
    private Image overlay;
    private bool loading;

    public static void Load(string sceneName)
    {
        if (instance == null)
        {
            GameObject holder = new GameObject("SceneLoader");
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<SceneLoader>();
        }

        // Ignore extra presses while a change is already happening.
        if (!instance.loading) instance.StartCoroutine(instance.LoadWithFade(sceneName));
    }

    private void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // in front of every other UI
        overlay = gameObject.AddComponent<Image>();
        overlay.raycastTarget = false;
        overlay.color = Color.clear;
    }

    // A coroutine can pause part way through and carry on next frame.
    private IEnumerator LoadWithFade(string sceneName)
    {
        loading = true;
        yield return Fade(0f, 1f);
        yield return SceneManager.LoadSceneAsync(sceneName);
        loading = false;
        yield return Fade(1f, 0f);
    }

    private IEnumerator Fade(float from, float to)
    {
        // Unscaled time keeps running while the game is paused or over.
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            overlay.color = new Color(0.04f, 0.03f, 0.035f, Mathf.Lerp(from, to, t / FadeTime));
            yield return null;
        }
        overlay.color = new Color(0.04f, 0.03f, 0.035f, to);
    }
}
