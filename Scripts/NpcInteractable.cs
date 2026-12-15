using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class NpcInteractable : MonoBehaviour
{
    public static bool IsHovering => hoverCount > 0;
    private static int hoverCount;

    [Header("Diálogo")]
    [SerializeField] private DialogueBox dialogueBox;
    [SerializeField] private string npcName = "NPC";
    [TextArea(2, 5)]
    [SerializeField] private string[] lines;

    [Header("Depois do puzzle (opcional)")]
    [Tooltip("Quando esta flag existir, o clique mostra o diálogo final em vez do normal. Por defeito: puzzle concluído.")]
    [SerializeField] private string afterFlag = "puzzle:done";
    [TextArea(2, 5)]
    [Tooltip("Diálogo final. Vazio = este NPC não tem diálogo final.")]
    [SerializeField] private string[] linesAfterFlag;
    [Tooltip("Texto exato da tarefa que fica riscada quando o diálogo final fecha (vazio = nenhuma).")]
    [SerializeField] private string taskToComplete = "";
    [Tooltip("NPC que aparece no lugar deste. Tem de estar desativado na cena e NÃO pode ser filho deste NPC.")]
    [SerializeField] private GameObject replacementNpc;

    [Header("Piscar do ecrã")]
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float flashFadeIn = 0.4f;
    [SerializeField] private float flashFadeOut = 0.7f;

    [Header("Borda")]
    [SerializeField] private float outlineThickness = 0.008f;
    [SerializeField] private Color outlineColor = Color.white;

    private const int OutlineCopies = 16;
    private static readonly Dictionary<Sprite, Sprite> silhouettes = new Dictionary<Sprite, Sprite>();

    private SpriteRenderer sr;
    private Collider2D col;
    private Camera cam;
    private GameObject outline;
    private SpriteRenderer[] parts;
    private bool hovering;
    private bool awaitingFinalClose; // o diálogo que está aberto é o final
    private bool swapping;           // já está a piscar / a trocar

    // Guarda que a troca já aconteceu, para continuar trocado se voltares a esta cena
    private string SwapFlag => "npcswap:" + npcName;

    private bool UseFinalLines =>
        !string.IsNullOrEmpty(afterFlag) && StoryFlags.Has(afterFlag) &&
        linesAfterFlag != null && linesAfterFlag.Length > 0;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        cam = Camera.main;
    }

    private void OnEnable()
    {
        DialogueBox.Closed += OnDialogueClosed;
    }

    private void OnDisable()
    {
        DialogueBox.Closed -= OnDialogueClosed;
        SetHover(false);
    }

    private void Start()
    {
        CreateOutline();

        // Se a troca já aconteceu antes (voltaste a esta cena), troca logo, sem piscar
        if (replacementNpc != null && StoryFlags.Has(SwapFlag))
            SwapNow();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        bool over = false;
        if (!swapping && !DialogueBox.BlocksWorldClicks && !PaperPopup.BlocksWorldClicks)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPoint = cam.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            over = col.OverlapPoint(worldPoint);
        }

        SetHover(over);

        if (over && mouse.leftButton.wasPressedThisFrame && dialogueBox != null)
            OpenDialogue();
    }

    private void OpenDialogue()
    {
        bool final = UseFinalLines;
        awaitingFinalClose = final;
        dialogueBox.Show(npcName, final ? linesAfterFlag : lines);
    }

    private void OnDialogueClosed(string speaker)
    {
        if (!awaitingFinalClose || speaker != npcName) return;
        awaitingFinalClose = false;

        if (!string.IsNullOrEmpty(taskToComplete) && TaskListUI.Instance != null)
            TaskListUI.Instance.Complete(taskToComplete);

        if (replacementNpc == null) return;

        swapping = true;
        StoryFlags.Set(SwapFlag);
        ScreenFlash.Play(SwapNow, flashColor, flashFadeIn, flashFadeOut);
    }

    // Troca este NPC pelo outro (acontece no pico do piscar, com o ecrã coberto)
    private void SwapNow()
    {
        if (replacementNpc != null)
            replacementNpc.SetActive(true);

        gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!hovering || parts == null) return;

        // Acompanha o sprite atual do idle (e o flip)
        Sprite silhouette = GetSilhouette(sr.sprite);
        foreach (SpriteRenderer p in parts)
        {
            p.sprite = silhouette;
            p.flipX = sr.flipX;
            p.flipY = sr.flipY;
        }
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

        outline = new GameObject("Outline");
        outline.transform.SetParent(transform, false);

        Bounds b = sr.sprite.bounds;
        float t = Mathf.Min(b.size.x, b.size.y) * outlineThickness;

        parts = new SpriteRenderer[OutlineCopies];
        for (int i = 0; i < OutlineCopies; i++)
        {
            float angle = i * Mathf.PI * 2f / OutlineCopies;

            GameObject copy = new GameObject("OutlinePart");
            copy.transform.SetParent(outline.transform, false);
            copy.transform.localPosition = new Vector3(Mathf.Cos(angle) * t, Mathf.Sin(angle) * t, 0f);

            SpriteRenderer osr = copy.AddComponent<SpriteRenderer>();
            osr.color = outlineColor;
            osr.sortingLayerID = sr.sortingLayerID;
            osr.sortingOrder = sr.sortingOrder - 1; // atrás do NPC
            parts[i] = osr;
        }

        outline.SetActive(false);
    }

    // Cópia do sprite toda branca (mantém a transparência), guardada para não repetir o trabalho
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