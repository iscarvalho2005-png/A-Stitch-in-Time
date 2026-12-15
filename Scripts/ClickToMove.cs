
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class ClickToMove : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float stopDistance = 0.05f;
    [SerializeField] private LayerMask clickableLayers;
    [SerializeField] private bool ignoreClicksOnUI = false;

    [Header("Animation")]
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Audio")]
[SerializeField] private AudioSource footstepsSource;

    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

    private Rigidbody2D rb;
    private Camera cam;
    [SerializeField] private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Vector2 target;
    private bool isMoving;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main;
        if (animator == null)
    animator = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        target = rb.position;
    }

   private void Update()
{
    Mouse m = Mouse.current;
if (m != null && m.leftButton.wasPressedThisFrame)
{
    Debug.Log($"Popup={PaperPopup.BlocksWorldClicks} Paper={PaperItem.IsHovering} " +
              $"Dialogue={DialogueBox.BlocksWorldClicks} Npc={NpcInteractable.IsHovering} " +
              $"Floating={FloatingItem.IsHovering} Restore={RestoreMemoryStation.IsHovering} " +
              $"OverUI={(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())}");
}
    if (PaperPopup.BlocksWorldClicks || PaperItem.IsHovering ||
    DialogueBox.BlocksWorldClicks || NpcInteractable.IsHovering ||
    FloatingItem.IsHovering || RestoreMemoryStation.IsHovering) return;

    Mouse mouse = Mouse.current;
    if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

    // não andar se o pop-up está aberto ou o rato está sobre o papel
   if (PaperPopup.BlocksWorldClicks || PaperItem.IsHovering ||
    DialogueBox.BlocksWorldClicks || NpcInteractable.IsHovering) return;

    if (ignoreClicksOnUI && EventSystem.current != null &&
        EventSystem.current.IsPointerOverGameObject())
        return;

    Vector2 screenPos = mouse.position.ReadValue();
    Vector2 worldPoint = cam.ScreenToWorldPoint(
        new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));

    Collider2D hit = Physics2D.OverlapPoint(worldPoint, clickableLayers);
    if (hit == null) return;

    target = worldPoint;
    SetMoving(true);
    FaceTarget();
}

    private void FixedUpdate()
    {
        if (!isMoving) return;

        Vector2 current = rb.position;
        if (Vector2.Distance(current, target) <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            SetMoving(false);
            return;
        }

        Vector2 next = Vector2.MoveTowards(current, target, moveSpeed * Time.fixedDeltaTime);
        rb.MovePosition(next);
    }
// Faz o personagem andar sozinho até um ponto
public void WalkTo(Vector2 point)
{
    target = point;
    SetMoving(true);
    FaceTarget();
}
private void FaceTarget()
{
    float dx = target.x - rb.position.x;
    if (Mathf.Abs(dx) < 0.01f) return;

    float dir = dx > 0f ? 1f : -1f;
    if (!spriteFacesRight) dir = -dir;

    Vector3 s = transform.localScale;
    s.x = Mathf.Abs(s.x) * dir;
    transform.localScale = s;
}


private void SetMoving(bool value)
{
    isMoving = value;

    if (animator != null)
        animator.SetBool(IsWalkingHash, value);

    if (footstepsSource != null)
    {
        if (value && !footstepsSource.isPlaying)
            footstepsSource.Play();
        else if (!value)
            footstepsSource.Stop();
    }
}
}