using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FadeTransition : MonoBehaviour
{
    // Single instance that survives scene loads
    private static FadeTransition instance;

    // Full-screen black image used for the fade
    private Image overlay;

    // Prevents starting two transitions at once
    private bool busy;

    // Fade duration in seconds, for each direction
    private const float Duration = 0.4f;

    // Fades to black, loads the scene, then fades back in
    public static void LoadScene(string sceneName)
    {
        if (instance == null)
        {
            var go = new GameObject("FadeTransition");
            instance = go.AddComponent<FadeTransition>();
            DontDestroyOnLoad(go);
            instance.Build();
        }
        instance.StartCoroutine(instance.Run(sceneName));
    }

    // Creates the overlay canvas by code, so nothing has to be placed in a scene
    private void Build()
    {
        var canvasGo = new GameObject("FadeCanvas");
        canvasGo.transform.SetParent(transform);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        var imgGo = new GameObject("Overlay");
        imgGo.transform.SetParent(canvasGo.transform, false);
        overlay = imgGo.AddComponent<Image>();
        overlay.color = new Color(0, 0, 0, 0);
        overlay.raycastTarget = false;

        var rt = overlay.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Fade out, async load, fade in
    private IEnumerator Run(string sceneName)
    {
        if (busy) yield break;
        busy = true;
        overlay.raycastTarget = true;   // blocks clicks during the transition

        yield return Fade(0f, 1f);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone) yield return null;
        yield return null;   // lets the new scene finish its Start()

        yield return Fade(1f, 0f);

        overlay.raycastTarget = false;
        busy = false;
    }

    // Animates the overlay alpha between two values
    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0; t < Duration; t += Time.unscaledDeltaTime)
        {
            overlay.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / Duration));
            yield return null;
        }
        overlay.color = new Color(0, 0, 0, to);
    }
}