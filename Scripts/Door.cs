using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class Door : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;
    [SerializeField] private Transform player;
    [SerializeField] private float interactDistance = 2f;
    [SerializeField] private GameObject icon;

    private Camera cam;
    private Collider2D doorCollider;
    private bool playerNear;

    private void Awake()
    {
        cam = Camera.main;
        doorCollider = GetComponent<Collider2D>();

        if (player == null)
        {
            ClickToMove mover = FindFirstObjectByType<ClickToMove>();
            if (mover != null) player = mover.transform;
        }

        SetIcon(false);
    }

    private void Update()
    {
        if (player == null) return;

        bool near = Vector2.Distance(player.position, transform.position) <= interactDistance;
        if (near != playerNear)
        {
            playerNear = near;
            SetIcon(near);
        }

        if (!playerNear) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        Vector2 screenPos = mouse.position.ReadValue();
        Vector2 worldPoint = cam.ScreenToWorldPoint(
            new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));

        if (doorCollider.OverlapPoint(worldPoint))
            SceneManager.LoadScene(sceneToLoad);
    }

    private void SetIcon(bool visible)
    {
        if (icon != null)
            icon.SetActive(visible);
    }

    // Mostra o alcance na Scene view quando selecionas a porta
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}