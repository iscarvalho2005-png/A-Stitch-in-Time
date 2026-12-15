using UnityEngine;

public class FinalSequence : MonoBehaviour
{
    public const string DoorUnlockedFlag = "final:doorUnlocked";
    private const string StartedFlag = "final:started";

    [Header("Quando começa")]
    [Tooltip("Npc Name do NPC cuja última fala dispara a sequência.")]
    [SerializeField] private string afterSpeaker = "Xavier";
    [Tooltip("Só conta a fala em que esta flag já está ativa (a fala depois do puzzle). Vazio = qualquer fala.")]
    [SerializeField] private string requiredFlag = "puzzle2:done";

    [Header("Fade")]
    [SerializeField] private Color flashColor = Color.black;
    [SerializeField] private float fadeIn = 0.6f;
    [SerializeField] private float fadeOut = 0.9f;
    [Tooltip("Objetos que desaparecem com o ecrã todo preto (opcional, por exemplo o Xavier).")]
    [SerializeField] private GameObject[] hideAtPeak;

    [Header("Mensagem (no topo, na caixa de texto)")]
    [SerializeField] private DialogueBox dialogueBox;
    [TextArea(2, 5)]
    [SerializeField] private string[] message;

    [Header("Depois da mensagem")]
    [SerializeField] private ClickToMove player;
    [Tooltip("Ponto no chão, em frente à porta, até onde o personagem anda sozinho.")]
    [SerializeField] private Transform walkTarget;

    private void OnEnable()
    {
        DialogueBox.Closed += OnDialogueClosed;
    }

    private void OnDisable()
    {
        DialogueBox.Closed -= OnDialogueClosed;
    }

    private void Start()
    {
        if (dialogueBox == null) dialogueBox = FindFirstObjectByType<DialogueBox>();
        if (player == null) player = FindFirstObjectByType<ClickToMove>();
    }

    private void OnDialogueClosed(string speaker)
    {
        // A mensagem do topo fechou: destranca a porta e o personagem vai até lá
        if (speaker == DialogueBox.NarrationSpeaker)
        {
            if (StoryFlags.Has(StartedFlag) && !StoryFlags.Has(DoorUnlockedFlag))
                OnMessageClosed();
            return;
        }

        if (speaker != afterSpeaker) return;
        if (!string.IsNullOrEmpty(requiredFlag) && !StoryFlags.Has(requiredFlag)) return;
        if (StoryFlags.Has(StartedFlag)) return;

        StoryFlags.Set(StartedFlag);
        StartSequence();
    }

    private void StartSequence()
    {
        DialogueBox.ExternalBlock = true;   // sem cliques durante o fade
        ScreenFlash.Play(Peak, flashColor, fadeIn, fadeOut);
    }

    // Corre quando o ecrã está todo preto
    private void Peak()
    {
        if (hideAtPeak != null)
            foreach (GameObject go in hideAtPeak)
                if (go != null) go.SetActive(false);

        DialogueBox.ExternalBlock = false;

        if (dialogueBox != null && message != null && message.Length > 0)
            dialogueBox.ShowNarration(message);
        else
        {
            StoryFlags.Set(StartedFlag);
            OnMessageClosed();
        }
    }

    private void OnMessageClosed()
    {
        StoryFlags.Set(DoorUnlockedFlag);

        if (player != null && walkTarget != null)
            player.WalkTo(walkTarget.position);
    }

    [ContextMenu("Testar sequência (em Play)")]
    private void TestSequence()
    {
        StoryFlags.Set(StartedFlag);
        StartSequence();
    }
}