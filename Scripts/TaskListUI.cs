using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TaskListUI : MonoBehaviour
{
    public static TaskListUI Instance { get; private set; }
    public static event Action AllTasksCompleted;

    [Serializable]
    private class Task
    {
        public string text;
        public bool done;
    }

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text listText;
    [SerializeField] private string title = "Tasks";

    [Header("Quando aparece")]
    [Tooltip("Nome do NPC cujo diálogo faz a lista aparecer. Vazio = qualquer diálogo.")]
    [SerializeField] private string onlyAfterSpeaker = "";
    [Tooltip("Para testes: mostra a lista logo ao arrancar, sem esperar pelo diálogo.")]
    [SerializeField] private bool revealAtStart = false;

    [Header("Quando acaba")]
    [Tooltip("Segundos que a lista fica visível (toda riscada) depois de a última tarefa ser concluída.")]
    [SerializeField] private float hideDelayAfterAllDone = 3f;

    [Header("Tarefas")]
    [SerializeField] private List<Task> tasks = new List<Task>();

    private bool revealed;
    private bool completedFired;
    private bool dismissed;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // DontDestroyOnLoad só funciona em objetos na raiz da Hierarchy
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        revealed = revealAtStart;
        Refresh();
    }

    private void OnEnable()
    {
        DialogueBox.Closed += OnDialogueClosed;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        DialogueBox.Closed -= OnDialogueClosed;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Instance == this) Refresh();
    }

    private void OnDialogueClosed(string speaker)
    {
        if (Instance != this || revealed) return;
        if (!string.IsNullOrEmpty(onlyAfterSpeaker) && speaker != onlyAfterSpeaker) return;

        Reveal();
    }

    public void Reveal()
    {
        revealed = true;
        Refresh();
    }

    // Marca uma tarefa como concluída (o texto tem de ser igual ao da lista)
    public void Complete(string text)
    {
        bool found = false;
        foreach (Task t in tasks)
        {
            if (t.text == text)
            {
                t.done = true;
                found = true;
            }
        }

        if (!found)
            Debug.LogWarning("TaskListUI: não existe nenhuma tarefa com o texto \"" + text + "\"");

        Refresh();
    }

    // Adiciona uma tarefa nova durante o jogo
    public void Add(string text)
    {
        tasks.Add(new Task { text = text, done = false });
        completedFired = false;
        dismissed = false;
        Refresh();
    }

    private void Refresh()
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("<b>").Append(title).Append("</b>");

        int pending = 0;
        foreach (Task t in tasks)
        {
            if (t.done)
            {
                // concluída: riscada e mais clara
                sb.Append("\n<indent=6%><s><alpha=#99>").Append(t.text).Append("</s><alpha=#FF></indent>");
            }
            else
            {
                sb.Append("\n<indent=6%>").Append(t.text).Append("</indent>");
                pending++;
            }
        }

        listText.text = sb.ToString();

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        bool allDone = tasks.Count > 0 && pending == 0;

        if (!revealed || dismissed)
        {
            panel.SetActive(false);
            return;
        }

        panel.SetActive(true);

        if (allDone)
        {
            if (!completedFired)
            {
                completedFired = true;
                AllTasksCompleted?.Invoke();
            }

            hideRoutine = StartCoroutine(HideAfterDelay());
        }
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(hideDelayAfterAllDone);
        dismissed = true;
        panel.SetActive(false);
        hideRoutine = null;
    }
}