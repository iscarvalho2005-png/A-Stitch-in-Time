using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class PuzzleDoor : MonoBehaviour
{
    public static bool IsHovering => hoverCount > 0;
    private static int hoverCount;

    [Header("Quando fica ativa")]
    [SerializeField] private string unlockFlag = FinalSequence.DoorUnlockedFlag;
    [Tooltip("Para testes: a porta está ativa logo.")]
    [SerializeField] private bool unlockedFromStart = false;

    [Header("Interação")]
    [SerializeField] private Transform player;
    [SerializeField] private float interactDistance = 250f;
    [SerializeField] private GameObject icon;

    [Header("Puzzle")]
    [SerializeField] private SimonPuzzlePopup puzzle;

    private Collider2D col;
    private Camera cam;
    private bool hovering;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        cam = Camera.main;

        if (player == null)
        {
            ClickToMove mover = FindFirstObjectByType<ClickToMove>();
            if (mover != null) player = mover.transform;
        }

        if (icon != null) icon.SetActive(false);
    }

    private void OnDisable()
    {
        SetHover(false);
    }

    private void Update()
    {
        bool active = (unlockedFromStart || StoryFlags.Has(unlockFlag))
                      && !StoryFlags.Has(SimonPuzzlePopup.DoneFlag);

        if (!active || player == null)
        {
            if (icon != null) icon.SetActive(false);
            SetHover(false);
            return;
        }

        bool near = Vector2.Distance(player.position, col.bounds.center) <= interactDistance;
        if (icon != null) icon.SetActive(near);

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        bool over = false;
        if (near && !DialogueBox.BlocksWorldClicks)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            Vector2 worldPoint = cam.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            over = col.OverlapPoint(worldPoint);
        }

        SetHover(over);

        if (over && mouse.leftButton.wasPressedThisFrame && puzzle != null)
            puzzle.Open();
    }

    private void SetHover(bool value)
    {
        if (hovering == value) return;

        hovering = value;
        hoverCount += value ? 1 : -1;
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = GetComponent<Collider2D>();
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(c != null ? (Vector3)c.bounds.center : transform.position, interactDistance);
    }
}