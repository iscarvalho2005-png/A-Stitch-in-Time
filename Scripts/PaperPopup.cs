using UnityEngine;
using UnityEngine.InputSystem;

public class PaperPopup : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    private static int closedFrame = -1;

    // Verdadeiro enquanto o pop-up está aberto (e no frame em que fecha),
    // para o clique de fechar não mover o personagem
    public static bool BlocksWorldClicks => IsOpen || Time.frameCount <= closedFrame;

    [SerializeField] private GameObject panel;      // fundo escuro + folha
    [SerializeField] private RectTransform paper;   // só a folha

    private int openedFrame = -1;

    private void Awake()
    {
        IsOpen = false;
        closedFrame = -1;
        panel.SetActive(false);
    }

    public void Open()
    {
        if (IsOpen) return;

        panel.SetActive(true);
        IsOpen = true;
        openedFrame = Time.frameCount;
    }

    public void Close()
    {
        if (!IsOpen) return;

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
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 pos = mouse.position.ReadValue();
            if (!RectTransformUtility.RectangleContainsScreenPoint(paper, pos, null))
                Close();
        }
    }
}