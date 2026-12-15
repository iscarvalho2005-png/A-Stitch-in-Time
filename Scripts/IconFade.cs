using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class IconFade : MonoBehaviour
{
    [SerializeField] private float minAlpha = 0f;
    [SerializeField] private float maxAlpha = 1f;
    [SerializeField] private float speed = 2f;

    private SpriteRenderer sr;
    private float timer;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        // Começa no ponto mais baixo do ciclo: fade in primeiro
        timer = -Mathf.PI * 0.5f;
        ApplyAlpha();
    }

    private void Update()
    {
        timer += Time.deltaTime * speed;
        ApplyAlpha();
    }

    private void ApplyAlpha()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();

        float t = (Mathf.Sin(timer) + 1f) * 0.5f;

        Color c = sr.color;
        c.a = Mathf.Lerp(minAlpha, maxAlpha, t);
        sr.color = c;
    }
}