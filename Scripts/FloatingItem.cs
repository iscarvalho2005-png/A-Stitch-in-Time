using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class FloatingItem : MonoBehaviour
{
    public static bool IsHovering => hoverCount > 0 || Time.frameCount <= collectedFrame;
    private static int hoverCount;
    private static int collectedFrame = -1;

    [Header("Aparecer")]
    [Tooltip("Nome do NPC cujo diálogo faz o item aparecer (igual ao 'Only After Speaker' da lista de tarefas). Vazio = qualquer diálogo.")]
    [SerializeField] private string revealAfterSpeaker = "";
    [Tooltip("Para testes: o item aparece logo, sem esperar pelo diálogo.")]
    [SerializeField] private bool visibleFromStart = false;
    [SerializeField] private float popInTime = 0.35f;

    [Header("Flutuar (relativo ao tamanho do item)")]
    [SerializeField] private float floatAmount = 0.05f;
    [SerializeField] private float floatSpeed = 2f;

    [Header("Borda")]
    [SerializeField] private float outlineThickness = 0.02f;
    [SerializeField] private Color outlineColor = Color.white;

    [Header("Clique")]
    [Tooltip("Nome único do item (por exemplo, item1 e item2), para não voltar a aparecer depois de recolhido.")]
    [SerializeField] private string itemId = "";
    [Tooltip("Texto exato da tarefa que fica riscada ao clicar (igual ao da lista de tarefas).")]
    [SerializeField] private string taskToComplete = "";
    [SerializeField] private UnityEvent onClicked;

    private const int OutlineCopies = 16;
    private static readonly Dictionary<Sprite, Sprite> silhouettes = new Dictionary<Sprite, Sprite>();

    private SpriteRenderer sr;
    private Collider2D col;
    private Camera cam;
    private GameObject outline;
    private Vector3 startPos;
    private Vector3 baseScale;
    private float bobDistance;
    private float revealTime;
    private bool initialized;
    private bool revealed;
    private bool hovering;

    private string FlagKey => string.IsNullOrEmpty(revealAfterSpeaker)
        ? "dialogue:any"
        : "dialogue:" + revealAfterSpeaker;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        cam = Camera.main;

        // Começa escondido (só em Play, no editor continuas a vê-lo para o posicionares)
        sr.enabled = false;
        col.enabled = false;
    }

    private void OnEnable()
    {
        StoryFlags.FlagSet += OnFlagSet;
    }

    private void OnDisable()
    {
        StoryFlags.FlagSet -= OnFlagSet;
        SetHover(false);
    }

    private void Start()
    {
        // Se já foi recolhido antes, não volta a aparecer
        if (!string.IsNullOrEmpty(itemId) && StoryFlags.Has("collected:" + itemId))
        {
            gameObject.SetActive(false);
            return;
        }

        startPos = transform.position;
        baseScale = transform.localScale;

        Vector3 size = sr.sprite != null ? sr.sprite.bounds.size : Vector3.one;
        bobDistance = size.y * Mathf.Abs(transform.lossyScale.y) * floatAmount;

        CreateOutline();
        initialized = true;

        // Se o diálogo já fechou antes de esta cena carregar, aparece logo
        if (visibleFromStart || StoryFlags.Has(FlagKey))
            Reveal();
    }

    private void OnFlagSet(string flag)
    {
        if (initialized && flag == FlagKey) Reveal();
    }

    private void Reveal()
    {
        if (revealed) return;

        revealed = true;
        revealTime = Time.time;
        sr.enabled = true;
        col.enabled = true;
    }

    private void Update()
    {
        if (!revealed) return;

        // Aparece com um pequeno "pop" e depois flutua
        float k = popInTime <= 0f ? 1f : Mathf.Clamp01((Time.time - revealTime) / popInTime);
        float eased = 1f - Mathf.Pow(1f - k, 3f);
        transform.localScale = baseScale * eased;

        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * floatSpeed) * bobDistance);

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        bool over = false;
        if (!DialogueBox.BlocksWorldClicks && !PaperPopup.BlocksWorldClicks)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPoint = cam.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            over = col.OverlapPoint(worldPoint);
        }

        SetHover(over);

        if (over && mouse.leftButton.wasPressedThisFrame)
            Collect();
    }

    private void Collect()
    {
        collectedFrame = Time.frameCount;

        onClicked?.Invoke();

        if (!string.IsNullOrEmpty(taskToComplete) && TaskListUI.Instance != null)
            TaskListUI.Instance.Complete(taskToComplete);

        if (!string.IsNullOrEmpty(itemId))
            StoryFlags.Set("collected:" + itemId);

        gameObject.SetActive(false);
    }

    private void SetHover(bool value)
    {
        if (hovering == value) return;

        hovering = value;
        hoverCount += value ? 1 : -1;

        if (outline != null)
            outline.SetActive(value);
    }

    private void CreateOutline()
    {
        if (sr.sprite == null) return;

        Sprite silhouette = GetSilhouette(sr.sprite);
        if (silhouette == null) return;

        outline = new GameObject("Outline");
        outline.transform.SetParent(transform, false);

        Bounds b = sr.sprite.bounds;
        float t = Mathf.Min(b.size.x, b.size.y) * outlineThickness;

        for (int i = 0; i < OutlineCopies; i++)
        {
            float angle = i * Mathf.PI * 2f / OutlineCopies;

            GameObject copy = new GameObject("OutlinePart");
            copy.transform.SetParent(outline.transform, false);
            copy.transform.localPosition = new Vector3(Mathf.Cos(angle) * t, Mathf.Sin(angle) * t, 0f);

            SpriteRenderer osr = copy.AddComponent<SpriteRenderer>();
            osr.sprite = silhouette;
            osr.color = outlineColor;
            osr.sortingLayerID = sr.sortingLayerID;
            osr.sortingOrder = sr.sortingOrder - 1;
        }

        outline.SetActive(false);
    }

    // Cópia do sprite toda branca (mantém a transparência)
    private static Sprite GetSilhouette(Sprite src)
    {
        if (src == null) return null;
        if (silhouettes.TryGetValue(src, out Sprite cached) && cached != null) return cached;

        Texture2D srcTex = src.texture;
        Rect r = src.textureRect;
        int w = Mathf.RoundToInt(r.width);
        int h = Mathf.RoundToInt(r.height);

        RenderTexture rt = RenderTexture.GetTemporary(
            srcTex.width, srcTex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(srcTex, rt);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Color32[] pixels = tex.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i].r = 255;
            pixels[i].g = 255;
            pixels[i].b = 255;
        }
        tex.SetPixels32(pixels);
        tex.filterMode = srcTex.filterMode;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        Vector2 pivot = new Vector2(src.pivot.x / r.width, src.pivot.y / r.height);
        Sprite result = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, src.pixelsPerUnit);
        silhouettes[src] = result;
        return result;
    }
}