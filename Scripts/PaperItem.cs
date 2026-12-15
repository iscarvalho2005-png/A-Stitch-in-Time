using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class PaperItem : MonoBehaviour
{
    public static bool IsHovering => hoverCount > 0;
    private static int hoverCount;

    [Header("Popup")]
    [SerializeField] private PaperPopup popup;

    [Header("Flutuar (relativo ao tamanho do papel)")]
    [SerializeField] private float floatAmount = 0.05f;
    [SerializeField] private float floatSpeed = 2f;

    [Header("Borda")]
    [SerializeField] private float outlineThickness = 0.04f;
    [SerializeField] private Color outlineColor = Color.white;

    private SpriteRenderer sr;
    private Collider2D col;
    private Camera cam;
    private Vector3 startPos;
    private float bobDistance;
    private GameObject outline;
    private bool hovering;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        cam = Camera.main;
    }

    private void Start()
    {
        startPos = transform.position;
        bobDistance = sr.bounds.size.y * floatAmount;
        CreateOutline();
    }

    private void OnDisable()
    {
        SetHover(false);
    }

    private void Update()
    {
        // Flutuar
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * floatSpeed) * bobDistance);

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        bool over = false;
        if (!PaperPopup.BlocksWorldClicks)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPoint = cam.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            over = col.OverlapPoint(worldPoint);
        }

        SetHover(over);

        if (over && mouse.leftButton.wasPressedThisFrame && popup != null)
            popup.Open();
    }

    private void SetHover(bool value)
    {
        if (hovering == value) return;

        hovering = value;
        hoverCount += value ? 1 : -1;

        if (outline != null)
            outline.SetActive(value);
    }

    private const int OutlineCopies = 16;

private void CreateOutline()
{
    Sprite silhouette = CreateWhiteSilhouette(sr.sprite);
    if (silhouette == null) return;

    outline = new GameObject("Outline");
    outline.transform.SetParent(transform, false);

    // espessura em unidades locais, relativa ao tamanho do papel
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
        osr.sortingOrder = sr.sortingOrder - 1; // atrás do papel
    }

    outline.SetActive(false);
}

// Cria uma cópia do sprite toda branca, mantendo a transparência (o contorno do desenho)
private Sprite CreateWhiteSilhouette(Sprite src)
{
    Texture2D srcTex = src.texture;
    Rect r = src.textureRect;
    int w = Mathf.RoundToInt(r.width);
    int h = Mathf.RoundToInt(r.height);

    // Copia a textura pela GPU, por isso não precisas de ativar o Read/Write no import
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
        pixels[i].b = 255; // o alpha mantém-se
    }
    tex.SetPixels32(pixels);
    tex.filterMode = srcTex.filterMode;
    tex.wrapMode = TextureWrapMode.Clamp;
    tex.Apply();

    Vector2 pivot = new Vector2(src.pivot.x / r.width, src.pivot.y / r.height);
    return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, src.pixelsPerUnit);
}
}