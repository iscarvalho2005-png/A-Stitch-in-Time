using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class RestoreMemoryStation : MonoBehaviour
{
    public static bool IsHovering => hoverCount > 0 || Time.frameCount <= clickedFrame;
    private static int hoverCount;
    private static int clickedFrame = -1;

    [Header("Quando aparece")]
    [Tooltip("Têm de estar todos concluídos. Usa os Item Id dos itens: collected:item1 e collected:item2.")]
    [SerializeField] private string[] requiredFlags = { "collected:item1", "collected:item2" };

    [Header("Visual")]
    [Tooltip("O filho com o texto 'Restore memory'. Fica escondido até as condições se cumprirem.")]
    [SerializeField] private Transform visual;
    [SerializeField] private float floatAmount = 0.08f;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float hoverScale = 1.1f;

    [Header("Puzzle")]
    [SerializeField] private PuzzlePopup puzzle;

    private Collider2D col;
    private Camera cam;
    private Vector3 baseWorldPos;
    private Vector3 baseScale;
    private float bobDistance;
    private bool initialized;
    private bool shown;
    private bool hovering;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        cam = Camera.main;

        if (visual == null && transform.childCount > 0)
            visual = transform.GetChild(0);

        bobDistance = col.bounds.size.y * floatAmount;
        Hide();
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
        Evaluate();
        initialized = true;
    }

    private void OnFlagSet(string flag)
    {
        if (initialized) Evaluate();
    }

    private void Evaluate()
    {
        // Puzzle já concluído: a opção desaparece para sempre
        if (StoryFlags.Has(PuzzlePopup.DoneFlag))
        {
            Hide();
            return;
        }

        foreach (string flag in requiredFlags)
            if (!StoryFlags.Has(flag)) return;

        Show();
    }

    private void Show()
    {
        if (shown || visual == null) return;

        shown = true;
        visual.gameObject.SetActive(true);
        col.enabled = true;
        baseWorldPos = visual.position;
        baseScale = visual.localScale;
    }

    private void Hide()
    {
        shown = false;
        if (visual != null) visual.gameObject.SetActive(false);
        col.enabled = false;
        SetHover(false);
    }

    private void Update()
    {
        if (!shown) return;

        // Flutua
        visual.position = baseWorldPos + Vector3.up * (Mathf.Sin(Time.time * floatSpeed) * bobDistance);

        Mouse mouse = Mouse.current;
        bool over = false;

        if (mouse != null && !DialogueBox.BlocksWorldClicks)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPoint = cam.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            over = col.OverlapPoint(worldPoint);
        }

        SetHover(over);

        // Cresce um pouco ao passar o rato
        Vector3 targetScale = baseScale * (over ? hoverScale : 1f);
        visual.localScale = Vector3.Lerp(visual.localScale, targetScale, Time.deltaTime * 12f);

        if (over && mouse.leftButton.wasPressedThisFrame && puzzle != null)
        {
            clickedFrame = Time.frameCount;
            puzzle.Open();
        }
    }

    private void SetHover(bool value)
    {
        if (hovering == value) return;

        hovering = value;
        hoverCount += value ? 1 : -1;
    }
}