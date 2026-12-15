using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class SimonPuzzlePopup : MonoBehaviour
{
    public const string DoneFlag = "simon:done";

    public static bool IsOpen { get; private set; }
    private static int closedFrame = -1;

    // Verdadeiro enquanto o puzzle está aberto (e no frame em que fecha)
    public static bool BlocksWorldClicks => IsOpen || Time.frameCount <= closedFrame;

    [Serializable]
    private class Symbol
    {
        public RectTransform rect;
        public AudioClip sound;
        [NonSerialized] public Image image;
    }

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [Tooltip("Contém os símbolos. Treme quando o jogador erra.")]
    [SerializeField] private RectTransform board;
    [SerializeField] private RectTransform closeButton;
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private TMP_Text statusText;

    [Header("Símbolos")]
    [SerializeField] private List<Symbol> symbols = new List<Symbol>();
    [SerializeField] private Color idleColor = new Color(0.7f, 0.7f, 0.7f, 1f);
    [SerializeField] private Color litColor = Color.white;
    [SerializeField] private Color wrongColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color rightColor = new Color(0.55f, 1f, 0.6f, 1f);
    [SerializeField] private float litScale = 1.15f;

    [Header("Fases")]
    [Tooltip("Quantos símbolos tem cada fase. Três valores = três fases.")]
    [SerializeField] private int[] sequenceLengths = { 3, 4, 5 };
    [SerializeField] private float litTime = 0.55f;
    [SerializeField] private float gapTime = 0.25f;
    [SerializeField] private float startDelay = 0.8f;

    [Header("Textos")]
    [SerializeField] private string phaseFormat = "Phase {0}/{1}";
    [SerializeField] private string watchMessage = "Watch...";
    [SerializeField] private string repeatMessage = "Repeat the sequence";
    [SerializeField] private string wrongMessage = "Wrong! Try again";
    [SerializeField] private string phaseDoneMessage = "Correct!";
    [SerializeField] private string completeMessage = "Memory restored";

    [Header("Som (opcional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip wrongClip;
    [SerializeField] private AudioClip rightClip;

    [Header("Ao concluir")]
    [SerializeField] private float completeDelay = 1.5f;
    [Tooltip("Texto exato da tarefa que fica riscada (opcional).")]
    [SerializeField] private string taskToComplete = "";
    [SerializeField] private UnityEvent onCompleted;

    private Coroutine runRoutine;
    private Vector2 boardStart;
    private int openedFrame = -1;
    private int currentPhase;
    private int clickedIndex = -1;
    private bool acceptInput;

    private void Awake()
    {
        IsOpen = false;
        closedFrame = -1;

        foreach (Symbol s in symbols)
            if (s.rect != null) s.image = s.rect.GetComponent<Image>();

        if (board != null) boardStart = board.anchoredPosition;
        panel.SetActive(false);
    }

    [ContextMenu("Abrir (teste)")]
    private void TestOpen()
    {
        Open();
    }

    public void Open()
    {
        if (IsOpen || StoryFlags.Has(DoneFlag)) return;

        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;

        acceptInput = false;
        clickedIndex = -1;
        ResetAll();

        runRoutine = StartCoroutine(Run());
    }

    public void Close()
    {
        if (!IsOpen) return;

        if (runRoutine != null) StopCoroutine(runRoutine);
        runRoutine = null;

        acceptInput = false;
        ResetAll();
        if (board != null) board.anchoredPosition = boardStart;

        panel.SetActive(false);
        IsOpen = false;
        closedFrame = Time.frameCount;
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

        Vector2 screenPos = mouse.position.ReadValue();

        if (closeButton != null &&
            RectTransformUtility.RectangleContainsScreenPoint(closeButton, screenPos, null))
        {
            Close();
            return;
        }

        if (!acceptInput) return;

        for (int i = 0; i < symbols.Count; i++)
        {
            Symbol s = symbols[i];
            if (s.rect != null && RectTransformUtility.RectangleContainsScreenPoint(s.rect, screenPos, null))
            {
                clickedIndex = i;
                acceptInput = false;
                break;
            }
        }
    }

    private IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(startDelay);

        while (currentPhase < sequenceLengths.Length)
        {
            if (phaseText != null)
                phaseText.text = string.Format(phaseFormat, currentPhase + 1, sequenceLengths.Length);

            List<int> seq = Generate(sequenceLengths[currentPhase]);
            bool passed = false;

            while (!passed)
            {
                // 1) Mostra a sequência
                SetStatus(watchMessage);
                acceptInput = false;
                yield return new WaitForSecondsRealtime(0.5f);

                for (int i = 0; i < seq.Count; i++)
                {
                    yield return StartCoroutine(Flash(seq[i], litColor, litTime));
                    yield return new WaitForSecondsRealtime(gapTime);
                }

                // 2) O jogador repete
                SetStatus(repeatMessage);
                bool ok = true;

                for (int i = 0; i < seq.Count; i++)
                {
                    clickedIndex = -1;
                    acceptInput = true;
                    while (clickedIndex < 0) yield return null;

                    int picked = clickedIndex;
                    clickedIndex = -1;

                    yield return StartCoroutine(Flash(picked, litColor, 0.25f));

                    if (picked != seq[i])
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok) passed = true;
                else yield return StartCoroutine(Wrong());
            }

            yield return StartCoroutine(PhaseDone());
            currentPhase++;
        }

        // Concluído
        SetStatus(completeMessage);
        yield return new WaitForSecondsRealtime(completeDelay);

        StoryFlags.Set(DoneFlag);

        if (!string.IsNullOrEmpty(taskToComplete) && TaskListUI.Instance != null)
            TaskListUI.Instance.Complete(taskToComplete);

        onCompleted?.Invoke();

        runRoutine = null;
        Close();
    }

    // Sequência aleatória, sem repetir o mesmo símbolo seguido
    private List<int> Generate(int length)
    {
        List<int> seq = new List<int>();
        int count = symbols.Count;
        int prev = -1;

        for (int i = 0; i < length; i++)
        {
            int n;
            if (count <= 1) n = 0;
            else if (prev < 0) n = Random.Range(0, count);
            else
            {
                n = Random.Range(0, count - 1);
                if (n >= prev) n++;
            }

            seq.Add(n);
            prev = n;
        }

        return seq;
    }

    private IEnumerator Flash(int index, Color color, float time)
    {
        SetState(index, color, litScale);

        Symbol s = symbols[index];
        if (audioSource != null && s.sound != null) audioSource.PlayOneShot(s.sound);

        yield return new WaitForSecondsRealtime(time);

        SetState(index, idleColor, 1f);
    }

    private IEnumerator Wrong()
    {
        SetStatus(wrongMessage);
        if (audioSource != null && wrongClip != null) audioSource.PlayOneShot(wrongClip);

        for (int i = 0; i < symbols.Count; i++) SetState(i, wrongColor, 1f);

        float duration = 0.4f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            if (board != null)
            {
                float k = 1f - t / duration;
                board.anchoredPosition = boardStart + new Vector2(Mathf.Sin(t * 60f) * 18f * k, 0f);
            }
            yield return null;
        }

        if (board != null) board.anchoredPosition = boardStart;
        ResetAll();
        yield return new WaitForSecondsRealtime(0.5f);
    }

    private IEnumerator PhaseDone()
    {
        SetStatus(phaseDoneMessage);
        if (audioSource != null && rightClip != null) audioSource.PlayOneShot(rightClip);

        for (int i = 0; i < symbols.Count; i++) SetState(i, rightColor, 1f);
        yield return new WaitForSecondsRealtime(0.6f);

        ResetAll();
        yield return new WaitForSecondsRealtime(0.4f);
    }

    private void SetState(int index, Color color, float scale)
    {
        Symbol s = symbols[index];
        if (s.rect == null) return;

        if (s.image != null) s.image.color = color;
        s.rect.localScale = Vector3.one * scale;
    }

    private void ResetAll()
    {
        for (int i = 0; i < symbols.Count; i++) SetState(i, idleColor, 1f);
    }

    private void SetStatus(string text)
    {
        if (statusText != null) statusText.text = text;
    }
}