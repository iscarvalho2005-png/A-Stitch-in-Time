using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Menu principal feito por código: não precisas de construir nada na cena.
// Põe este script num GameObject vazio de uma cena nova chamada "Menu".
//
//  - Start    -> ecrã de loading com um resumo do jogo; clicar FORA da caixa de texto entra na primeira cena
//  - Options  -> ajustador de volume (guardado e aplicado em todas as cenas)
public class MainMenu : MonoBehaviour
{
    [Header("Cena")]
    [Tooltip("Nome exato da primeira cena do jogo. Tem de estar na Build List.")]
    [SerializeField] private string firstScene = "Rua";

    [Header("Textos")]
    [SerializeField] private string gameTitle = "Game Title";
    [TextArea(4, 10)]
    [Tooltip("Texto de exemplo: escreve aqui o resumo do teu jogo.")]
    [SerializeField] private string summary =
        "Memories are slipping away in a forgotten steampunk town. " +
        "Armed with a memory reader, you wander the streets and rooms, " +
        "collecting lost fragments and helping the people who forgot, one memory at a time.";
    [SerializeField] private string loadingHint = "Click outside the box to begin";
    [TextArea(3, 8)]
    [Tooltip("Texto que aparece nas Options, por baixo do volume. Texto de exemplo: escreve o teu.")]
    [SerializeField] private string howToPlay =
        "Click on the ground to move your character. " +
        "Click on people, objects and doors to interact with them. " +
        "Check the task list to find out what to do next.";

    [Header("Visual (opcional)")]
    [Tooltip("Imagem de fundo do menu. Vazio = cor lisa.")]
    [SerializeField] private Sprite backgroundSprite;
    [Tooltip("Vídeo de fundo do menu, em loop (usa isto no lugar de um GIF). Tem prioridade sobre a imagem de fundo.")]
    [SerializeField] private VideoClip backgroundVideo;
    [Tooltip("Imagem do título. Se preenchida, aparece no lugar do texto do título.")]
    [SerializeField] private Sprite titleSprite;
    [Tooltip("Tamanho máximo da imagem do título (a proporção mantém-se). Maior = título maior.")]
    [SerializeField] private Vector2 titleBoxSize = new Vector2(1500f, 600f);
    [Tooltip("Posição vertical do título (maior = mais acima).")]
    [SerializeField] private float titleOffsetY = 230f;
    [Tooltip("Posição vertical do botão Start (menor = mais abaixo). O Options fica logo por baixo.")]
    [SerializeField] private float buttonsOffsetY = -130f;
    [Tooltip("Imagem de fundo do ecrã de loading. Vazio = cor lisa.")]
    [SerializeField] private Sprite loadingBackgroundSprite;
    [Tooltip("Duração (em segundos) de cada metade do fade entre o menu e o loading.")]
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private Color fadeColor = Color.black;
    [Tooltip("Fonte TextMeshPro. Vazio = a fonte por defeito.")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color backgroundColor = new Color(0.10f, 0.08f, 0.06f, 1f);
    [SerializeField] private Color panelColor = new Color(0.93f, 0.86f, 0.70f, 1f);
    [SerializeField] private Color buttonColor = new Color(0.93f, 0.86f, 0.70f, 1f);
    [SerializeField] private Color darkText = new Color(0.22f, 0.14f, 0.08f, 1f);
    [SerializeField] private Color lightText = new Color(0.96f, 0.92f, 0.82f, 1f);

    [Header("Animação do título")]
    [SerializeField] private bool animateTitle = true;
    [Tooltip("Quanto o título sobe e desce, em pixels. 0 = não flutua.")]
    [SerializeField] private float titleFloatAmount = 14f;
    [Tooltip("Velocidade da animação. Maior = mais rápido.")]
    [SerializeField] private float titleSpeed = 1.2f;
    [Tooltip("Quanto o título 'respira' (0.03 = cresce e encolhe 3%). 0 = não respira.")]
    [SerializeField] private float titleBreathAmount = 0.025f;
    [Tooltip("Balanço suave de lado a lado, em graus. 0 = não balança.")]
    [SerializeField] private float titleSwayDegrees = 1.2f;

    [Header("Som de fundo")]
    [Tooltip("Música ou som de fundo do menu (em loop). Vazio = sem som.")]
    [SerializeField] private AudioClip backgroundMusic;
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.6f;

    private GameObject mainPanel;
    private GameObject optionsPanel;
    private GameObject loadingPanel;
    private RectTransform summaryCard;
    private TMP_Text hintText;
    private TMP_Text volumeValueText;
    private Slider volumeSlider;

    private Image fadeImage;
    private RectTransform titleRect;
    private RenderTexture videoTexture;
    private AsyncOperation loadingOp;
    private bool starting;       // já carregaste em Start
    private bool loadingVisible; // o ecrã de loading já está visível (fade terminou)
    private bool wantsToGo;
    private int loadingOpenedFrame = -1;

    private void Awake()
    {
        Time.timeScale = 1f;
        EnsureEventSystem();
        BuildUI();
        PlayMusic();
        ShowMain();
    }

    // ---------------------------------------------------------------- Ações

    private void ShowMain()
    {
        mainPanel.SetActive(true);
        optionsPanel.SetActive(false);
        loadingPanel.SetActive(false);
    }

    private void ShowOptions()
    {
        mainPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    private void CloseOptions()
    {
        PlayerPrefs.Save();
        ShowMain();
    }

    private void OnVolumeChanged(float value)
    {
        VolumeSettings.Set(value);
        UpdateVolumeText(value);
    }

    private void UpdateVolumeText(float value)
    {
        volumeValueText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    private void StartGame()
    {
        if (starting) return;
        StartCoroutine(StartGameRoutine());
    }

    private IEnumerator StartGameRoutine()
    {
        starting = true;
        wantsToGo = false;
        loadingVisible = false;

        // A cena começa a carregar já em segundo plano e só entra quando clicares fora da caixa
        loadingOp = SceneManager.LoadSceneAsync(firstScene);
        if (loadingOp != null) loadingOp.allowSceneActivation = false;

        // Fade até à cor, troca de ecrã, e fade de volta
        yield return Fade(0f, 1f);

        mainPanel.SetActive(false);
        loadingPanel.SetActive(true);
        if (loadingOp == null)
            hintText.text = "Scene \"" + firstScene + "\" is not in the Build List.";

        yield return Fade(1f, 0f);

        loadingOpenedFrame = Time.frameCount;
        loadingVisible = true;
    }

    private void Update()
    {
        AnimateTitle();

        if (loadingOp == null || !loadingVisible) return;

        bool ready = loadingOp.progress >= 0.9f;

        // Clique fora da caixa de texto (ignora o frame em que o ecrã abriu)
        Mouse mouse = Mouse.current;
        if (!wantsToGo && mouse != null && mouse.leftButton.wasPressedThisFrame &&
            Time.frameCount > loadingOpenedFrame)
        {
            Vector2 pos = mouse.position.ReadValue();
            if (!RectTransformUtility.RectangleContainsScreenPoint(summaryCard, pos, null))
                wantsToGo = true;
        }

        if (wantsToGo && ready)
        {
            loadingOp.allowSceneActivation = true;
            loadingOp = null;
            return;
        }

        if (wantsToGo)
            hintText.text = "Loading...";
        else if (ready)
            hintText.text = loadingHint;
        else
            hintText.text = "Loading... " + Mathf.RoundToInt(Mathf.Clamp01(loadingOp.progress / 0.9f) * 100f) + "%";
    }

    // ---------------------------------------------------------------- Construção da UI

    // Fade suave da camada por cima de tudo (alpha de "from" até "to")
    private IEnumerator Fade(float from, float to)
    {
        float duration = Mathf.Max(0.01f, fadeDuration);
        fadeImage.raycastTarget = true; // bloqueia cliques durante o fade

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            SetFadeAlpha(Mathf.SmoothStep(from, to, t / duration));
            yield return null;
        }

        SetFadeAlpha(to);
        fadeImage.raycastTarget = to > 0f;
    }

    private void SetFadeAlpha(float a)
    {
        Color c = fadeColor;
        c.a = a;
        fadeImage.color = c;
    }

    // Animação em loop do título: flutua, "respira" e balança devagarinho.
    // Usa velocidades ligeiramente diferentes, para não parecer um movimento mecânico.
    private void AnimateTitle()
    {
        if (!animateTitle || titleRect == null || !mainPanel.activeInHierarchy) return;

        float t = Time.unscaledTime * titleSpeed;

        float y = Mathf.Sin(t) * titleFloatAmount;
        float breath = 1f + Mathf.Sin(t * 0.8f + 1f) * titleBreathAmount;
        float sway = Mathf.Sin(t * 0.6f) * titleSwayDegrees;

        titleRect.anchoredPosition = new Vector2(0f, titleOffsetY + y);
        titleRect.localScale = new Vector3(breath, breath, 1f);
        titleRect.localRotation = Quaternion.Euler(0f, 0f, sway);
    }

    // Fundo em vídeo (em loop): o vídeo é desenhado numa textura, mostrada por uma RawImage
    private void BuildVideoBackground(Transform root)
    {
        int w = (int)backgroundVideo.width;
        int h = (int)backgroundVideo.height;
        if (w <= 0 || h <= 0)
        {
            w = 1920;
            h = 1080;
        }

        videoTexture = new RenderTexture(w, h, 0);
        videoTexture.name = "MenuVideo";

        GameObject go = new GameObject("BackgroundVideo", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(root, false);

        RawImage raw = go.GetComponent<RawImage>();
        raw.texture = videoTexture;
        raw.raycastTarget = false;
        Stretch(raw.rectTransform);

        VideoPlayer vp = gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.clip = backgroundVideo;
        vp.isLooping = true;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = videoTexture;
        vp.audioOutputMode = VideoAudioOutputMode.None; // sem som: o menu não tem de ouvir o vídeo
        vp.Play();
    }

    private void OnDestroy()
    {
        if (videoTexture != null) videoTexture.Release();
    }

    // Som de fundo do menu, em loop. O volume das Options (AudioListener) também o controla.
    private void PlayMusic()
    {
        if (backgroundMusic == null) return;

        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.clip = backgroundMusic;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f; // 2D: ouve-se igual em todo o lado
        src.volume = musicVolume;
        src.Play();
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem));
        InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    private void BuildUI()
    {
        GameObject canvasGo = new GameObject("MenuCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasGo.transform;

        // Fundo
        Image bg = NewImage(root, "Background", backgroundColor);
        Stretch(bg.rectTransform);
        if (backgroundVideo != null)
        {
            BuildVideoBackground(root);

            Image videoDim = NewImage(root, "Dim", new Color(0f, 0f, 0f, 0.45f));
            videoDim.raycastTarget = false;
            Stretch(videoDim.rectTransform);
        }
        else if (backgroundSprite != null)
        {
            bg.sprite = backgroundSprite;
            bg.color = Color.white;

            Image dim = NewImage(root, "Dim", new Color(0f, 0f, 0f, 0.45f));
            dim.raycastTarget = false;
            Stretch(dim.rectTransform);
        }

        BuildMainPanel(root);
        BuildOptionsPanel(root);
        BuildLoadingPanel(root);

        // Camada do fade: fica por cima de tudo e começa invisível
        fadeImage = NewImage(root, "Fade", new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f));
        fadeImage.raycastTarget = false;
        Stretch(fadeImage.rectTransform);
    }

    private void BuildMainPanel(Transform root)
    {
        RectTransform panel = NewRect(root, "MainPanel");
        Stretch(panel);
        mainPanel = panel.gameObject;

        if (titleSprite != null)
        {
            Image title = NewImage(panel, "TitleImage", Color.white);
            title.sprite = titleSprite;
            title.preserveAspect = true;
            title.raycastTarget = false;
            Place(title.rectTransform, new Vector2(0f, titleOffsetY), titleBoxSize);
            titleRect = title.rectTransform;
        }
        else
        {
            titleRect = NewText(panel, gameTitle, 120f, lightText,
                new Vector2(0f, titleOffsetY), new Vector2(1500f, 200f)).rectTransform;
        }
        NewButton(panel, "Start", new Vector2(0f, buttonsOffsetY), new Vector2(460f, 100f), StartGame);
        NewButton(panel, "Options", new Vector2(0f, buttonsOffsetY - 130f), new Vector2(460f, 100f), ShowOptions);
    }

    private void BuildOptionsPanel(Transform root)
    {
        RectTransform panel = NewRect(root, "OptionsPanel");
        Stretch(panel);
        optionsPanel = panel.gameObject;

        Image card = NewImage(panel, "Card", panelColor);
        Place(card.rectTransform, Vector2.zero, new Vector2(1100f, 820f));

        NewText(card.transform, "Options", 80f, darkText, new Vector2(0f, 330f), new Vector2(700f, 120f));
        NewText(card.transform, "Volume", 52f, darkText, new Vector2(0f, 225f), new Vector2(700f, 80f));

        volumeSlider = NewSlider(card.transform, new Vector2(0f, 150f), 640f);
        volumeValueText = NewText(card.transform, "100%", 46f, darkText, new Vector2(0f, 90f), new Vector2(300f, 70f));

        // Mini texto a explicar como o jogo funciona
        TextMeshProUGUI how = NewText(card.transform, howToPlay, 38f, darkText,
            new Vector2(0f, -110f), new Vector2(900f, 300f));
        how.enableAutoSizing = true;
        how.fontSizeMin = 24f;
        how.fontSizeMax = 40f;

        float saved = VolumeSettings.Load();
        volumeSlider.SetValueWithoutNotify(saved);
        UpdateVolumeText(saved);
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);

        NewButton(card.transform, "Back", new Vector2(0f, -340f), new Vector2(360f, 90f), CloseOptions);
    }

    private void BuildLoadingPanel(Transform root)
    {
        RectTransform panel = NewRect(root, "LoadingPanel");
        Stretch(panel);
        loadingPanel = panel.gameObject;

        // Fundo opaco, para esconder o menu
        Image bg = NewImage(panel, "Background", backgroundColor);
        Stretch(bg.rectTransform);
        if (loadingBackgroundSprite != null)
        {
            bg.sprite = loadingBackgroundSprite;
            bg.color = Color.white;

            // Escurece um pouco, para o texto de baixo ler-se bem
            Image dim = NewImage(panel, "Dim", new Color(0f, 0f, 0f, 0.35f));
            dim.raycastTarget = false;
            Stretch(dim.rectTransform);
        }

        Image card = NewImage(panel, "SummaryCard", panelColor);
        Place(card.rectTransform, new Vector2(0f, 50f), new Vector2(1200f, 560f));
        summaryCard = card.rectTransform;

        TextMeshProUGUI text = NewText(card.transform, summary, 44f, darkText, Vector2.zero, Vector2.zero);
        text.enableAutoSizing = true;
        text.fontSizeMin = 26f;
        text.fontSizeMax = 48f;
        RectTransform rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(70f, 50f);
        rt.offsetMax = new Vector2(-70f, -50f);

        hintText = NewText(panel, "", 40f, lightText, new Vector2(0f, -330f), new Vector2(1400f, 80f));
    }

    // ---------------------------------------------------------------- Peças de UI

    private static RectTransform NewRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static Image NewImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    private TextMeshProUGUI NewText(Transform parent, string text, float size, Color color,
        Vector2 pos, Vector2 boxSize)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;

        Place(t.rectTransform, pos, boxSize);
        return t;
    }

    private Button NewButton(Transform parent, string label, Vector2 pos, Vector2 size, UnityAction onClick)
    {
        Image img = NewImage(parent, label + "Button", buttonColor);
        Place(img.rectTransform, pos, size);

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.88f, 0.82f, 0.68f, 1f);
        cb.pressedColor = new Color(0.72f, 0.66f, 0.52f, 1f);
        cb.selectedColor = Color.white;
        b.colors = cb;
        b.onClick.AddListener(onClick);

        TextMeshProUGUI t = NewText(img.transform, label, 52f, darkText, Vector2.zero, size);
        Stretch(t.rectTransform);

        return b;
    }

    private Slider NewSlider(Transform parent, Vector2 pos, float width)
    {
        // A raiz tem uma imagem invisível, para o slider apanhar cliques na zona toda
        GameObject go = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Image), typeof(Slider));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        Place(go.GetComponent<RectTransform>(), pos, new Vector2(width, 60f));

        Color track = new Color(darkText.r, darkText.g, darkText.b, 0.35f);

        // Barra de fundo
        Image bar = NewImage(go.transform, "Background", track);
        bar.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        bar.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        bar.rectTransform.sizeDelta = new Vector2(0f, 14f);

        // Parte preenchida
        RectTransform fillArea = NewRect(go.transform, "Fill Area");
        fillArea.anchorMin = new Vector2(0f, 0.5f);
        fillArea.anchorMax = new Vector2(1f, 0.5f);
        fillArea.sizeDelta = new Vector2(-24f, 14f);

        Image fill = NewImage(fillArea, "Fill", darkText);
        fill.rectTransform.anchorMin = new Vector2(0f, 0f);
        fill.rectTransform.anchorMax = new Vector2(0f, 1f);
        fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

        // Bolinha
        RectTransform handleArea = NewRect(go.transform, "Handle Slide Area");
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(14f, 0f);
        handleArea.offsetMax = new Vector2(-14f, 0f);

        Image handle = NewImage(handleArea, "Handle", darkText);
        handle.rectTransform.anchorMin = new Vector2(0f, 0.15f);
        handle.rectTransform.anchorMax = new Vector2(0f, 0.85f);
        handle.rectTransform.sizeDelta = new Vector2(28f, 0f);

        Slider s = go.GetComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.wholeNumbers = false;

        return s;
    }
}