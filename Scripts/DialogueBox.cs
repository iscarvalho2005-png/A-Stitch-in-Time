using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueBox : MonoBehaviour
{
    public const string NarrationSpeaker = "(narration)";

    public static event Action<string> Closed;

    // Usado pela sequência final para bloquear cliques durante o fade
    public static bool ExternalBlock;

    public static bool IsOpen { get; private set; }
    private static int closedFrame = -1;

    // Verdadeiro enquanto a caixa está aberta (e no frame em que fecha) ou um puzzle está aberto.
    // Se ainda usas o puzzle de peças, acrescenta:  || PuzzlePopup.BlocksWorldClicks
    public static bool BlocksWorldClicks =>
        IsOpen || ExternalBlock || Time.frameCount <= closedFrame
        || RingPuzzlePopup.BlocksWorldClicks || SimonPuzzlePopup.BlocksWorldClicks;

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("Letras por segundo. 0 = aparece tudo de uma vez.")]
    [SerializeField] private float charsPerSecond = 40f;
    [Tooltip("Na mensagem do topo não há nome. Se sobrar um espaço vazio por cima do texto, sobe-o com este valor.")]
    [SerializeField] private float narrationBodyShiftUp = 0f;

    private string[] currentLines;
    private string currentSpeaker;
    private int index;
    private int openedFrame = -1;
    private bool isTyping;
    private Coroutine typing;

    private RectTransform panelRect;
    private Vector2 origAnchorMin, origAnchorMax, origPivot, origSizeDelta, origAnchoredPos, origBodyPos;

    private void Awake()
    {
        IsOpen = false;
        closedFrame = -1;
        ExternalBlock = false;

        panelRect = panel.GetComponent<RectTransform>();
        origAnchorMin = panelRect.anchorMin;
        origAnchorMax = panelRect.anchorMax;
        origPivot = panelRect.pivot;
        origSizeDelta = panelRect.sizeDelta;
        origAnchoredPos = panelRect.anchoredPosition;
        origBodyPos = bodyText.rectTransform.anchoredPosition;

        panel.SetActive(false);
    }

    public void Show(string speaker, string[] lines)
    {
        Begin(speaker, lines, false);
    }

    // Mensagem sem NPC, mostrada no topo do ecrã
    public void ShowNarration(string[] lines)
    {
        Begin(NarrationSpeaker, lines, true);
    }

    private void Begin(string speaker, string[] lines, bool narration)
    {
        if (IsOpen || lines == null || lines.Length == 0) return;

        currentLines = lines;
        currentSpeaker = speaker;
        index = 0;

        if (narration) ApplyNarrationLayout();
        else
        {
            RestoreLayout();
            nameText.text = speaker;
        }

        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;

        ShowLine();
    }

    // Espelha a caixa na vertical: o que estava em baixo vai para cima
    private void ApplyNarrationLayout()
    {
        panelRect.anchorMin = new Vector2(origAnchorMin.x, 1f - origAnchorMax.y);
        panelRect.anchorMax = new Vector2(origAnchorMax.x, 1f - origAnchorMin.y);
        panelRect.pivot = new Vector2(origPivot.x, 1f - origPivot.y);
        panelRect.sizeDelta = origSizeDelta;
        panelRect.anchoredPosition = new Vector2(origAnchoredPos.x, -origAnchoredPos.y);

        bodyText.rectTransform.anchoredPosition = origBodyPos + Vector2.up * narrationBodyShiftUp;
        nameText.gameObject.SetActive(false);
    }

    private void RestoreLayout()
    {
        panelRect.anchorMin = origAnchorMin;
        panelRect.anchorMax = origAnchorMax;
        panelRect.pivot = origPivot;
        panelRect.sizeDelta = origSizeDelta;
        panelRect.anchoredPosition = origAnchoredPos;

        bodyText.rectTransform.anchoredPosition = origBodyPos;
        nameText.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        if (isTyping)
        {
            // Primeiro clique: mostra a frase toda
            StopCoroutine(typing);
            bodyText.text = currentLines[index];
            isTyping = false;
        }
        else
        {
            index++;
            if (index >= currentLines.Length) Close();
            else ShowLine();
        }
    }

    private void ShowLine()
    {
        if (typing != null) StopCoroutine(typing);

        if (charsPerSecond <= 0f)
        {
            bodyText.text = currentLines[index];
            isTyping = false;
            return;
        }

        typing = StartCoroutine(TypeLine(currentLines[index]));
    }

    private IEnumerator TypeLine(string line)
    {
        isTyping = true;
        bodyText.text = "";

        float delay = 1f / charsPerSecond;
        for (int i = 0; i < line.Length; i++)
        {
            bodyText.text = line.Substring(0, i + 1);
            yield return new WaitForSecondsRealtime(delay);
        }

        isTyping = false;
    }

    private void Close()
    {
        if (typing != null) StopCoroutine(typing);
        isTyping = false;

        panel.SetActive(false);
        RestoreLayout();

        IsOpen = false;
        closedFrame = Time.frameCount;

        Closed?.Invoke(currentSpeaker);
    }
}