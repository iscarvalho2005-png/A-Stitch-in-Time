using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class PuzzlePopup : MonoBehaviour
{
    public const string DoneFlag = "puzzle:done";

    public static bool IsOpen { get; private set; }
    private static int closedFrame = -1;

    // Verdadeiro enquanto o puzzle está aberto (e no frame em que fecha)
    public static bool BlocksWorldClicks => IsOpen || Time.frameCount <= closedFrame;

    [Serializable]
    private class Piece
    {
        public RectTransform rect;
        public Vector2 solvedPosition;
        [NonSerialized] public bool placed;
    }

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [Tooltip("Objeto que contém as peças (ocupa o painel todo).")]
    [SerializeField] private RectTransform piecesRoot;
    [Tooltip("Zonas onde as peças começam espalhadas (fora da moldura).")]
    [SerializeField] private RectTransform[] scatterAreas;
    [SerializeField] private RectTransform closeButton;

    [Header("Peças")]
    [SerializeField] private List<Piece> pieces = new List<Piece>();
    [Tooltip("Distância (em unidades do Canvas) a que a peça fica presa no sítio certo.")]
    [SerializeField] private float snapDistance = 60f;
    [Tooltip("Só agarra a peça se clicares na parte visível do desenho (precisa de Read/Write nas imagens).")]
    [SerializeField] private bool useAlphaHitTest = false;

    [Header("Ao concluir")]
    [SerializeField] private float completeDelay = 1.2f;
    [Tooltip("Texto exato da tarefa que fica riscada ao concluir (igual ao da lista de tarefas).")]
    [SerializeField] private string taskToComplete = "";
    [SerializeField] private UnityEvent onPiecePlaced;
    [SerializeField] private UnityEvent onCompleted;
    [Tooltip("Nova tarefa que aparece por baixo da lista quando o puzzle acaba. Vazio = não adiciona nada.")]
[SerializeField] private string newTaskToAdd = "";

    private Piece dragging;
    private Vector2 grabOffset;
    private int openedFrame = -1;
    private bool scattered;
    private bool completing;
    private bool completed;

    private void Awake()
    {
        IsOpen = false;
        closedFrame = -1;
        completed = StoryFlags.Has(DoneFlag);
        panel.SetActive(false);

        if (useAlphaHitTest)
        {
            foreach (Piece p in pieces)
            {
                Image img = p.rect != null ? p.rect.GetComponent<Image>() : null;
                if (img != null) img.alphaHitTestMinimumThreshold = 0.1f;
            }
        }
    }

    public void Open()
    {
        if (IsOpen || completed) return;

        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;

        if (!scattered)
        {
            Scatter();
            scattered = true;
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
        if (!IsOpen || completing || Time.frameCount == openedFrame) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 screenPos = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (closeButton != null &&
                RectTransformUtility.RectangleContainsScreenPoint(closeButton, screenPos, null))
            {
                Close();
                return;
            }

            Piece p = PieceUnder(screenPos);
            if (p != null) BeginDrag(p, screenPos);
        }

        if (dragging != null)
        {
            MoveDragged(screenPos);
            if (mouse.leftButton.wasReleasedThisFrame) Drop();
        }
    }

    // Peça não colocada que está debaixo do rato (a que está mais à frente)
    private Piece PieceUnder(Vector2 screenPos)
    {
        Piece best = null;
        int bestIndex = -1;

        foreach (Piece p in pieces)
        {
            if (p.placed || p.rect == null) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint(p.rect, screenPos, null)) continue;

            if (useAlphaHitTest)
            {
                Image img = p.rect.GetComponent<Image>();
                if (img != null && !((ICanvasRaycastFilter)img).IsRaycastLocationValid(screenPos, null))
                    continue;
            }

            int index = p.rect.GetSiblingIndex();
            if (index > bestIndex)
            {
                best = p;
                bestIndex = index;
            }
        }

        return best;
    }

    private void BeginDrag(Piece p, Vector2 screenPos)
    {
        dragging = p;
        p.rect.SetAsLastSibling(); // a peça agarrada fica por cima das outras

        RectTransformUtility.ScreenPointToLocalPointInRectangle(piecesRoot, screenPos, null, out Vector2 local);
        grabOffset = (Vector2)p.rect.localPosition - local;
    }

    private void MoveDragged(Vector2 screenPos)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(piecesRoot, screenPos, null, out Vector2 local);
        dragging.rect.localPosition = local + grabOffset;
    }

    private void Drop()
    {
        Piece p = dragging;
        dragging = null;

        if (Vector2.Distance(p.rect.localPosition, p.solvedPosition) > snapDistance) return;

        // No sítio certo: fica presa
        p.rect.localPosition = p.solvedPosition;
        p.placed = true;
        p.rect.SetAsFirstSibling(); // as peças soltas ficam sempre por cima das colocadas
        onPiecePlaced?.Invoke();

        foreach (Piece other in pieces)
            if (!other.placed) return;

        StartCoroutine(CompleteRoutine());
    }

        private IEnumerator CompleteRoutine()
    {
        completing = true;
        yield return new WaitForSeconds(completeDelay);

        completed = true;
        StoryFlags.Set(DoneFlag);

        if (TaskListUI.Instance != null)
        {
            // Primeiro adiciona a nova, para a lista nunca ficar "toda concluída"
            if (!string.IsNullOrEmpty(newTaskToAdd))
                TaskListUI.Instance.Add(newTaskToAdd);

            if (!string.IsNullOrEmpty(taskToComplete))
                TaskListUI.Instance.Complete(taskToComplete);
        }

        onCompleted?.Invoke();
        Close();
    }

    private void Scatter()
    {
        foreach (Piece p in pieces)
        {
            if (p.rect == null) continue;
            p.placed = false;

            RectTransform area = (scatterAreas != null && scatterAreas.Length > 0)
                ? scatterAreas[Random.Range(0, scatterAreas.Length)]
                : piecesRoot;

            Rect r = area.rect;
            Vector3 local = new Vector3(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax), 0f);
            Vector3 pos = piecesRoot.InverseTransformPoint(area.TransformPoint(local));
            pos.z = 0f;
            p.rect.localPosition = pos;
        }
    }

    // Menu do componente (⋮): guarda as peças e as posições onde estão agora como "resolvidas"
    [ContextMenu("1. Capturar peças e posições resolvidas")]
    private void CaptureSolvedPositions()
    {
        if (piecesRoot == null)
        {
            Debug.LogWarning("Preenche primeiro o campo Pieces Root.");
            return;
        }

        pieces.Clear();
        foreach (Transform child in piecesRoot)
        {
            RectTransform rt = child as RectTransform;
            if (rt != null && rt.GetComponent<Image>() != null)
                pieces.Add(new Piece { rect = rt, solvedPosition = rt.localPosition });
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log("Puzzle: guardadas " + pieces.Count + " peças com as posições resolvidas.");
    }
}