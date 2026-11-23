using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover, press and release scale feedback for any UI button.
[RequireComponent(typeof(Button))]
public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float pressScale = 0.94f;
    [SerializeField] private float duration = 0.12f;

    private Button button;
    private Vector3 baseScale = Vector3.one;
    private Tween tween;
    private bool hovering;

    void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        transform.localScale = baseScale;
        hovering = false;
    }

    void OnDisable()
    {
        if (tween != null) tween.Kill();
        transform.localScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData) { hovering = true; ScaleTo(hoverScale); }
    public void OnPointerExit(PointerEventData eventData) { hovering = false; ScaleTo(1f); }
    public void OnPointerDown(PointerEventData eventData) { ScaleTo(pressScale); }
    public void OnPointerUp(PointerEventData eventData) { ScaleTo(hovering ? hoverScale : 1f); }

    private void ScaleTo(float multiplier)
    {
        if (button == null || !button.interactable) return;

        if (tween != null) tween.Kill();
        tween = transform.DOScale(baseScale * multiplier, duration).SetEase(Ease.OutQuad).SetUpdate(true);
    }
}