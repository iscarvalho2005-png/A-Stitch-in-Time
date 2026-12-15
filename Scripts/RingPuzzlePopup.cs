using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class RingPuzzlePopup : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    private static int closedFrame = -1;

    // Verdadeiro enquanto o puzzle está aberto (e no frame em que fecha)
    public static bool BlocksWorldClicks => IsOpen || Time.frameCount <= closedFrame;

    [Serializable]
    private class Ring
    {
        public RectTransform rect;
        [Tooltip("Graus por passo para este anel. 0 = usa o valor geral.")]
        public float stepDegrees = 0f;
        [Tooltip("Raio exterior do anel em unidades do Canvas. 0 = detetar automaticamente.")]
        public float outerRadiusOverride = 0f;

        [NonSerialized] public float inner;
        [NonSerialized] public float outer;
        [NonSerialized] public float angle;
        [NonSerialized] public float target;
    }

    [Header("Quando abre")]
    [Tooltip("Npc Name do NPC depois de cujo diálogo o puzzle abre.")]
    [SerializeField] private string openAfterSpeaker = "Xavier";
    [Tooltip("Flag que fica ativa quando o puzzle é resolvido. Usa a mesma no 'After Flag' do NPC.")]
    [SerializeField] private string doneFlag = "puzzle2:done";

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [Tooltip("Objeto com o pivô ao centro, que contém os anéis (todos centrados nele).")]
    [SerializeField] private RectTransform board;
    [SerializeField] private RectTransform closeButton;

    [Header("Anéis")]
    [SerializeField] private List<Ring> rings = new List<Ring>();
    [Tooltip("Cada anel roda de X em X graus (e fica preso no múltiplo mais próximo).")]
    [SerializeField] private float stepDegrees = 10f;
    [SerializeField] private float snapSpeed = 540f;
    [Tooltip("Folga (unidades do Canvas) para apanhar o anel mais próximo quando clicas ao lado dele.")]
    [SerializeField] private float hitTolerance = 25f;
    [SerializeField] private bool useMouseWheel = true;
    [Tooltip("Escreve no Console os raios medidos de cada anel.")]
    [SerializeField] private bool logMeasurements = true;

    [Header("Ao concluir")]
    [SerializeField] private float completeDelay = 1.5f;
    [Tooltip("Texto exato da tarefa que fica riscada (opcional).")]
    [SerializeField] private string taskToComplete = "";
    [SerializeField] private UnityEvent onCompleted;

    private Ring dragging;
    private float grabOffset;
    private int openedFrame = -1;
    private bool prepared;
    private bool completing;

    private void Awake()
    {
        IsOpen = false;
        closedFrame = -1;
        panel.SetActive(false);
    }

    private void OnEnable()
    {
        DialogueBox.Closed += OnDialogueClosed;
    }

    private void OnDisable()
    {
        DialogueBox.Closed -= OnDialogueClosed;
    }

    private void OnDialogueClosed(string speaker)
    {
        if (speaker != openAfterSpeaker) return;
        if (StoryFlags.Has(doneFlag)) return;

        Open();
    }

    [ContextMenu("Abrir (teste)")]
    private void TestOpen()
    {
        Open();
    }

    public void Open()
    {
        if (IsOpen || StoryFlags.Has(doneFlag)) return;

        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;
        completing = false;

        if (!prepared)
        {
            Prepare();
            prepared = true;
        }
    }

    public void Close()
    {
        if (!IsOpen) return;

        dragging = null;
        panel.SetActive(false);
        IsOpen = false;
        closedFrame = Time.frameCount;
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        if (!completing)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 screenPos = mouse.position.ReadValue();

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (closeButton != null &&
                        RectTransformUtility.RectangleContainsScreenPoint(closeButton, screenPos, null))
                    {
                        Close();
                        return;
                    }

                    Ring r = RingUnder(screenPos);
                    if (r != null) BeginDrag(r, screenPos);
                }

                if (dragging != null)
                {
                    dragging.angle = PointerAngle(screenPos) + grabOffset;
                    Apply(dragging);

                    if (mouse.leftButton.wasReleasedThisFrame) EndDrag();
                }
                else if (useMouseWheel)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) > 0.01f)
                    {
                        Ring r = RingUnder(screenPos);
                        if (r != null)
                            r.target = Mathf.Repeat(r.target + Mathf.Sign(scroll) * StepOf(r), 360f);
                    }
                }
            }
        }

        // Os anéis soltos deslizam suavemente até ao passo mais próximo
        foreach (Ring r in rings)
        {
            if (r == dragging || r.rect == null) continue;
            r.angle = Mathf.MoveTowardsAngle(r.angle, r.target, snapSpeed * Time.unscaledDeltaTime);
            Apply(r);
        }

        if (!completing && dragging == null && AllSolved())
            StartCoroutine(CompleteRoutine());
    }

    private void BeginDrag(Ring r, Vector2 screenPos)
    {
        dragging = r;
        grabOffset = r.angle - PointerAngle(screenPos);
    }

    private void EndDrag()
    {
        Ring r = dragging;
        dragging = null;

        float step = StepOf(r);
        r.angle = Mathf.Repeat(r.angle, 360f);
        r.target = Mathf.Repeat(Mathf.Round(r.angle / step) * step, 360f);
    }

    private float PointerAngle(Vector2 screenPos)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screenPos, null, out Vector2 local);
        return Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
    }

    // O anel mais próximo do rato (pela distância ao centro). Dentro do anel = distância 0.
    private Ring RingUnder(Vector2 screenPos)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(board, screenPos, null, out Vector2 local);
        float d = local.magnitude;

        Ring best = null;
        float bestGap = hitTolerance;

        foreach (Ring r in rings)
        {
            if (r.rect == null) continue;

            float gap = d < r.inner ? r.inner - d : (d > r.outer ? d - r.outer : 0f);

            if (gap < bestGap || (best != null && Mathf.Approximately(gap, bestGap) && r.outer < best.outer))
            {
                best = r;
                bestGap = gap;
            }
        }

        return best;
    }

    private float StepOf(Ring r)
    {
        float s = r.stepDegrees > 0f ? r.stepDegrees : stepDegrees;
        return Mathf.Max(1f, s);
    }

    private void Apply(Ring r)
    {
        r.rect.localRotation = Quaternion.Euler(0f, 0f, r.angle);
    }

    private bool AllSolved()
    {
        foreach (Ring r in rings)
        {
            if (r.rect == null) continue;
            if (Mathf.Abs(Mathf.DeltaAngle(r.angle, 0f)) > 0.5f) return false;
            if (Mathf.Abs(Mathf.DeltaAngle(r.target, 0f)) > 0.5f) return false;
        }
        return true;
    }

    private IEnumerator CompleteRoutine()
    {
        completing = true;
        yield return new WaitForSecondsRealtime(completeDelay);

        StoryFlags.Set(doneFlag);

        if (!string.IsNullOrEmpty(taskToComplete) && TaskListUI.Instance != null)
            TaskListUI.Instance.Complete(taskToComplete);

        onCompleted?.Invoke();
        Close();
    }

    // Mede cada anel a partir da transparência do desenho, centra o pivô e baralha-os
    private void Prepare()
    {
        foreach (Ring r in rings)
        {
            if (r.rect == null) continue;

            Measure(r);

            if (r.outerRadiusOverride > 0f)
                r.outer = r.outerRadiusOverride;

            if (logMeasurements)
                Debug.Log("RingPuzzle: " + r.rect.name + "  interior = " + r.inner.ToString("F0") +
                          "  exterior = " + r.outer.ToString("F0"));

            float step = StepOf(r);
            int steps = Mathf.Max(2, Mathf.RoundToInt(360f / step));
            r.angle = Random.Range(1, steps) * step;   // nunca fica já resolvido
            r.target = r.angle;
            Apply(r);
        }
    }

    private static float Median(List<float> values)
    {
        if (values.Count == 0) return 0f;
        values.Sort();
        return values[values.Count / 2];
    }

    private void Measure(Ring r)
    {
        Image img = r.rect.GetComponent<Image>();
        Sprite sp = img != null ? img.sprite : null;
        float half = r.rect.rect.width * 0.5f;

        if (sp == null)
        {
            r.inner = 0f;
            r.outer = half;
            return;
        }

        // Copia a textura pela GPU, por isso não precisas de ativar o Read/Write no import
        Texture2D srcTex = sp.texture;
        Rect tr = sp.textureRect;
        int w = Mathf.RoundToInt(tr.width);
        int h = Mathf.RoundToInt(tr.height);

        RenderTexture rt = RenderTexture.GetTemporary(
            srcTex.width, srcTex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        Graphics.Blit(srcTex, rt);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(tr.x, tr.y, w, h), 0, 0);

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Color32[] px = tex.GetPixels32();
        Destroy(tex);

        // 1) Centro verdadeiro do desenho = centro da caixa que envolve os pixels opacos.
        //    (Os PNGs têm uma linha fina na borda, igual nos quatro, que marca o círculo todo.)
        int minX = w, maxX = -1, minY = h, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                if (px[row + x].a <= 30) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }

        if (maxX < 0)
        {
            r.inner = 0f;
            r.outer = half;
            return;
        }

        float cx = (minX + maxX) * 0.5f;
        float cy = (minY + maxY) * 0.5f;

        // Roda à volta do centro verdadeiro (e não do centro da imagem)
        r.rect.pivot = new Vector2((cx + 0.5f) / w, (cy + 0.5f) / h);
        r.rect.anchoredPosition = Vector2.zero;

        // 2) Raio interior e exterior: só conta a PRIMEIRA zona opaca a partir do centro,
        //    por isso a linha fina da borda não conta (tem um espaço transparente antes dela).
        float maxR = Mathf.Min(w, h) * 0.5f;
        const int gapAllowed = 8;
        List<float> starts = new List<float>();
        List<float> ends = new List<float>();

        for (int a = 0; a < 180; a++)
        {
            float rad = a * 2f * Mathf.PI / 180f;
            float dx = Mathf.Cos(rad);
            float dy = Mathf.Sin(rad);

            float start = -1f;
            float end = -1f;
            int gap = 0;

            for (float rr = 0f; rr < maxR; rr += 1f)
            {
                int x = Mathf.RoundToInt(cx + dx * rr);
                int y = Mathf.RoundToInt(cy + dy * rr);
                if (x < 0 || y < 0 || x >= w || y >= h) break;

                bool opaque = px[y * w + x].a > 30;

                if (opaque)
                {
                    if (start < 0f) start = rr;
                    end = rr;
                    gap = 0;
                }
                else if (start >= 0f)
                {
                    gap++;
                    if (gap > gapAllowed) break;   // acabou a primeira zona
                }
            }

            if (start >= 0f)
            {
                starts.Add(start);
                ends.Add(end);
            }
        }

        float scale = r.rect.localScale.x;
        float k = (r.rect.rect.width / w) * scale;   // pixels da imagem -> unidades do Board
        r.inner = Median(starts) * k;
        r.outer = Median(ends) * k;
    }
}