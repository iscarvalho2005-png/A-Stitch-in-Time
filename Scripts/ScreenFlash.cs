using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Faz o ecrã "piscar" suavemente: fade até à cor, e volta ao normal.
// Não precisas de pôr em nenhum objeto: cria-se sozinho quando é chamado.
//
// Uso:  ScreenFlash.Play(() => { /* acontece no pico, com o ecrã todo coberto */ });
public class ScreenFlash : MonoBehaviour
{
    private static ScreenFlash instance;

    private Image image;

    public static void Play(Action atPeak = null, Color? color = null, float fadeIn = 0.4f, float fadeOut = 0.7f)
    {
        if (instance == null) Create();
        instance.StartCoroutine(instance.Run(atPeak, color ?? Color.white, fadeIn, fadeOut));
    }

    private static void Create()
    {
        GameObject go = new GameObject("ScreenFlash");
        DontDestroyOnLoad(go);

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // por cima de tudo

        GameObject overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(go.transform, false);

        RectTransform rt = overlay.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = overlay.GetComponent<Image>();
        img.raycastTarget = false; // não bloqueia os cliques do jogo
        img.color = new Color(1f, 1f, 1f, 0f);

        instance = go.AddComponent<ScreenFlash>();
        instance.image = img;
    }

    private IEnumerator Run(Action atPeak, Color color, float fadeIn, float fadeOut)
    {
        fadeIn = Mathf.Max(0.01f, fadeIn);
        fadeOut = Mathf.Max(0.01f, fadeOut);

        // Fade in
        for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
        {
            SetAlpha(color, Mathf.SmoothStep(0f, 1f, t / fadeIn));
            yield return null;
        }

        // Pico: o ecrã está todo coberto, é aqui que se faz a troca
        SetAlpha(color, 1f);
        atPeak?.Invoke();
        yield return new WaitForSecondsRealtime(0.1f);

        // Fade out
        for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
        {
            SetAlpha(color, Mathf.SmoothStep(1f, 0f, t / fadeOut));
            yield return null;
        }

        SetAlpha(color, 0f);
    }

    private void SetAlpha(Color c, float a)
    {
        c.a = a;
        image.color = c;
    }
}