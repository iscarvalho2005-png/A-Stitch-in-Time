using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class EndingSequence : MonoBehaviour
{
    [Serializable]
    private class CreditSection
    {
        public string heading;
        [TextArea(1, 6)] public string names;
    }

    [Header("Quando começa")]
    [Tooltip("Flag que dispara o final. O Simon grava 'simon:done' quando é concluído.")]
    [SerializeField] private string triggerFlag = SimonPuzzlePopup.DoneFlag;
    [SerializeField] private float startDelay = 0.6f;

    [Header("Fade a preto")]
    [SerializeField] private Color backgroundColor = Color.black;
    [SerializeField] private float fadeToBlackTime = 1.5f;
    [Tooltip("A música de fundo que baixa até ao silêncio (opcional, arrasta o objeto BackgroundMusic).")]
    [SerializeField] private AudioSource musicToFade;

    [Header("End of Demo")]
    [SerializeField] private string endText = "End of Demo";
    [SerializeField] private int endTextSize = 120;
    [SerializeField] private float endTextFadeIn = 1.2f;
    [SerializeField] private float endTextHold = 3.5f;
    [SerializeField] private float endTextFadeOut = 1.2f;

    [Header("Créditos")]
    [SerializeField] private string creditsTitle = "Credits";
    [SerializeField] private List<CreditSection> credits = new List<CreditSection>
    {
        new CreditSection { heading = "Game Design", names = "Your name" },
        new CreditSection { heading = "Art", names = "Your name" },
        new CreditSection { heading = "Programming", names = "Your name" },
        new CreditSection { heading = "Music", names = "Your name" }
    };
    [SerializeField] private int creditsTextSize = 44;
    [Tooltip("Desligado: a lista aparece parada (encolhe sozinha se for comprida). Ligado: sobe pelo ecrã.")]
    [SerializeField] private bool scrollCredits = false;
    [SerializeField] private float scrollSpeed = 90f;
    [SerializeField] private float creditsFadeIn = 1.5f;
    [Tooltip("Segundos que a lista fica parada (só quando não sobe).")]
    [SerializeField] private float creditsHold = 12f;
    [SerializeField] private float creditsFadeOut = 1.5f;
    [Tooltip("Música dos créditos (opcional).")]
    [SerializeField] private AudioClip creditsMusic;

    [Header("Sprites dos lados")]
    [Tooltip("Aparecem em coluna, da cima para baixo.")]
    [SerializeField] private Sprite[] leftSprites;
    [SerializeField] private Sprite[] rightSprites;
    [SerializeField] private float spriteSize = 320f;
    [SerializeField] private float sideMargin = 140f;

    [Header("Estilo")]
    [Tooltip("Opcional. Vazio = fonte por defeito do TextMeshPro.")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color headingColor = new Color(0.85f, 0.7f, 0.42f);

    [Header("Fim")]
    [SerializeField] private string thanksText = "Thanks for playing!";
    [SerializeField] private int thanksTextSize = 70;
    [SerializeField] private float thanksFadeIn = 1.2f;
    [SerializeField] private UnityEvent onFinished;

    private const float TextWidth = 1100f;

    private Canvas canvas;
    private RectTransform canvasRect;
    private CanvasGroup bgGroup, endGroup, creditsGroup, sidesGroup, thanksGroup;
    private TextMeshProUGUI creditsTextUi;
    private RectTransform creditsRect;
    private bool started;

    private void OnEnable()
    {
        StoryFlags.FlagSet += OnFlagSet;
    }

    private void OnDisable()
    {
        StoryFlags.FlagSet -= OnFlagSet;
    }

    private void OnFlagSet(string flag)
    {
        if (flag != triggerFlag) return;
        StartEnding();
    }

    private void StartEnding()
    {
        if (started) return;
        started = true;
        StartCoroutine(Run());
    }

    [ContextMenu("Testar final (em Play)")]
    private void TestEnding()
    {
        StartEnding();
    }

    private IEnumerator Run()
    {
        DialogueBox.ExternalBlock = true;   // sem cliques no jogo durante o final
        yield return new WaitForSecondsRealtime(startDelay);

        BuildUI();
        yield return null;                  // deixa o Canvas calcular o tamanho do ecrã
        LayoutCredits();

        // 1) Fade a preto
        if (musicToFade != null) StartCoroutine(FadeMusicOut(fadeToBlackTime));
        yield return Fade(fadeToBlackTime, 1f, bgGroup);

        // 2) End of Demo
        yield return Fade(endTextFadeIn, 1f, endGroup);
        yield return new WaitForSecondsRealtime(endTextHold);
        yield return Fade(endTextFadeOut, 0f, endGroup);
        yield return new WaitForSecondsRealtime(0.6f);

        // 3) Créditos com os sprites dos lados
        PlayCreditsMusic();

        if (scrollCredits)
        {
            creditsGroup.alpha = 1f;        // o texto começa fora do ecrã
            StartCoroutine(Fade(creditsFadeIn, 1f, sidesGroup));
            yield return ScrollCredits();
            yield return Fade(creditsFadeOut, 0f, sidesGroup);
        }
        else
        {
            yield return Fade(creditsFadeIn, 1f, creditsGroup, sidesGroup);
            yield return new WaitForSecondsRealtime(creditsHold);
            yield return Fade(creditsFadeOut, 0f, creditsGroup, sidesGroup);
        }

        yield return new WaitForSecondsRealtime(0.6f);

        // 4) Mensagem final (fica no ecrã)
        if (!string.IsNullOrEmpty(thanksText))
            yield return Fade(thanksFadeIn, 1f, thanksGroup);

        onFinished?.Invoke();
    }

    private IEnumerator Fade(float time, float to, params CanvasGroup[] groups)
    {
        float[] from = new float[groups.Length];
        for (int i = 0; i < groups.Length; i++) from[i] = groups[i].alpha;

        time = Mathf.Max(0.01f, time);
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / time);
            for (int i = 0; i < groups.Length; i++)
                groups[i].alpha = Mathf.Lerp(from[i], to, k);
            yield return null;
        }

        for (int i = 0; i < groups.Length; i++) groups[i].alpha = to;
    }

    private IEnumerator FadeMusicOut(float time)
    {
        float start = musicToFade.volume;
        time = Mathf.Max(0.01f, time);

        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            musicToFade.volume = Mathf.Lerp(start, 0f, t / time);
            yield return null;
        }

        musicToFade.volume = 0f;
        musicToFade.Stop();
    }

    private void PlayCreditsMusic()
    {
        if (creditsMusic == null) return;

        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.clip = creditsMusic;
        src.loop = true;
        src.spatialBlend = 0f;
        src.Play();
    }

    private IEnumerator ScrollCredits()
    {
        float h = creditsRect.sizeDelta.y;
        float screenH = canvasRect.rect.height;
        float y = -(screenH * 0.5f + h * 0.5f);
        float endY = screenH * 0.5f + h * 0.5f;

        while (y < endY)
        {
            y += scrollSpeed * Time.unscaledDeltaTime;
            creditsRect.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
    }

    // ---------- Criação do ecrã (tudo por código) ----------

    private void BuildUI()
    {
        GameObject go = new GameObject("EndingCanvas", typeof(RectTransform));
        DontDestroyOnLoad(go);

        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;   // por cima de tudo (o ScreenFlash usa 1000)

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasRect = go.GetComponent<RectTransform>();

        // Fundo preto
        bgGroup = CreateGroup(go.transform, "Background");
        Image bg = bgGroup.gameObject.AddComponent<Image>();
        bg.color = backgroundColor;
        bg.raycastTarget = true;

        // End of Demo
        endGroup = CreateGroup(go.transform, "EndOfDemo");
        TextMeshProUGUI end = CreateText(endGroup.transform, "Text", endText, endTextSize, textColor);
        end.fontStyle = FontStyles.Bold;
        SetCentered(end.rectTransform, new Vector2(1600f, 400f));

        // Sprites dos lados
        sidesGroup = CreateGroup(go.transform, "Sides");
        PlaceColumn(sidesGroup.transform, leftSprites, true);
        PlaceColumn(sidesGroup.transform, rightSprites, false);

        // Créditos
        creditsGroup = CreateGroup(go.transform, "Credits");
        creditsTextUi = CreateText(creditsGroup.transform, "Text", BuildCreditsText(), creditsTextSize, textColor);
        creditsRect = creditsTextUi.rectTransform;
        SetCentered(creditsRect, new Vector2(TextWidth, 800f));

        // Mensagem final
        thanksGroup = CreateGroup(go.transform, "Thanks");
        TextMeshProUGUI thanks = CreateText(thanksGroup.transform, "Text", thanksText, thanksTextSize, textColor);
        SetCentered(thanks.rectTransform, new Vector2(1600f, 300f));
    }

    // Depois de o Canvas ter tamanho: ajusta a lista de créditos ao ecrã
    private void LayoutCredits()
    {
        float screenH = canvasRect.rect.height;

        if (scrollCredits)
        {
            creditsTextUi.enableAutoSizing = false;
            float h = creditsTextUi.GetPreferredValues(creditsTextUi.text, TextWidth, 0f).y;
            creditsRect.sizeDelta = new Vector2(TextWidth, h + 40f);
            creditsRect.anchoredPosition = new Vector2(0f, -(screenH * 0.5f + h * 0.5f + 20f));
        }
        else
        {
            creditsTextUi.enableAutoSizing = true;   // encolhe se a lista não couber
            creditsTextUi.fontSizeMax = creditsTextSize;
            creditsTextUi.fontSizeMin = 18f;
            creditsRect.sizeDelta = new Vector2(TextWidth, Mathf.Max(200f, screenH - 160f));
            creditsRect.anchoredPosition = Vector2.zero;
        }
    }

    private string BuildCreditsText()
    {
        StringBuilder sb = new StringBuilder();
        string hc = ColorUtility.ToHtmlStringRGB(headingColor);

        if (!string.IsNullOrEmpty(creditsTitle))
            sb.Append("<size=140%><b>").Append(creditsTitle).Append("</b></size>\n\n\n");

        foreach (CreditSection s in credits)
        {
            if (!string.IsNullOrEmpty(s.heading))
                sb.Append("<size=70%><color=#").Append(hc).Append(">")
                  .Append(s.heading.ToUpperInvariant()).Append("</color></size>\n");

            if (!string.IsNullOrEmpty(s.names))
                sb.Append(s.names).Append('\n');

            sb.Append('\n');
        }

        return sb.ToString();
    }

    private void PlaceColumn(Transform parent, Sprite[] sprites, bool left)
    {
        if (sprites == null || sprites.Length == 0) return;

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;

            float y = 1f - (i + 1f) / (sprites.Length + 1f);   // primeiro sprite em cima
            float x = left ? 0f : 1f;

            GameObject go = new GameObject("Side", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(x, y);
            rt.anchorMax = new Vector2(x, y);
            rt.pivot = new Vector2(x, 0.5f);
            rt.anchoredPosition = new Vector2(left ? sideMargin : -sideMargin, 0f);
            rt.sizeDelta = new Vector2(spriteSize, spriteSize);

            Image img = go.GetComponent<Image>();
            img.sprite = sprites[i];
            img.preserveAspect = true;
            img.raycastTarget = false;
        }
    }

    private CanvasGroup CreateGroup(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        CanvasGroup g = go.GetComponent<CanvasGroup>();
        g.alpha = 0f;
        g.blocksRaycasts = false;
        g.interactable = false;
        return g;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string text, int size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    private static void SetCentered(RectTransform rt, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }
}
   