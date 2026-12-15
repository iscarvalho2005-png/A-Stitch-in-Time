using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = Vector2.zero;
    [SerializeField] private float smoothTime = 0.2f;

    [Header("Limits")]
    [Tooltip("Se preenchido, os limites vêm das bordas deste sprite.")]
    [SerializeField] private SpriteRenderer background;
    [SerializeField] private float minX = -10f;
    [SerializeField] private float maxX = 10f;
    [SerializeField] private float minY = -5f;
    [SerializeField] private float maxY = 5f;

    [Tooltip("Impede que a câmara mostre mais do que o fundo (evita a faixa azul).")]
    [SerializeField] private bool fitInsideBackground = true;

    private Camera cam;
    private Vector3 velocity;
    private float baseSize; // o Size que defines na câmara

    private void Awake()
    {
        cam = GetComponent<Camera>();
        baseSize = cam.orthographicSize;

        if (background != null)
        {
            Bounds b = background.bounds;
            minX = b.min.x;
            maxX = b.max.x;
            minY = b.min.y;
            maxY = b.max.y;
        }
    }

    private void Start()
    {
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        ApplyZoom();

        Vector3 desired = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z);

        desired = Clamp(desired);

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        ApplyZoom();

        Vector3 desired = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z);

        transform.position = Clamp(desired);
        velocity = Vector3.zero;
    }

    private void ApplyZoom()
    {
        float size = baseSize;

        if (fitInsideBackground)
        {
            float maxByHeight = (maxY - minY) * 0.5f;
            float maxByWidth = (maxX - minX) * 0.5f / cam.aspect;
            size = Mathf.Min(baseSize, maxByHeight, maxByWidth);
        }

        cam.orthographicSize = size;
    }

    private Vector3 Clamp(Vector3 pos)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        // Se o nível for mais pequeno do que a vista, centra em vez de limitar
        pos.x = (maxX - minX <= halfW * 2f)
            ? (minX + maxX) * 0.5f
            : Mathf.Clamp(pos.x, minX + halfW, maxX - halfW);

        pos.y = (maxY - minY <= halfH * 2f)
            ? (minY + maxY) * 0.5f
            : Mathf.Clamp(pos.y, minY + halfH, maxY - halfH);

        return pos;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        Vector3 size = new Vector3(maxX - minX, maxY - minY, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}