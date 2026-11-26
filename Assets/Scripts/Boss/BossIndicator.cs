using TMPro;
using UnityEngine;
using UnityEngine.UI;

// An arrow on the screen edge pointing at the boss, with the distance in meters.
public class BossIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BossChaser boss;
    [SerializeField] private Transform player;
    [SerializeField] private Camera targetCamera;
    [Tooltip("The Canvas's root RectTransform (MainCanvas).")]
    [SerializeField] private RectTransform canvasRect;
    [Tooltip("The child that holds the arrow and the label. It is switched on and off.")]
    [SerializeField] private GameObject visual;
    [Tooltip("The arrow image. Its sprite must point RIGHT.")]
    [SerializeField] private RectTransform arrow;
    [SerializeField] private Image arrowImage;
    [SerializeField] private TMP_Text distanceText;

    [Header("Look")]
    [Tooltip("How far the arrow stays from the screen edge, in canvas units.")]
    [SerializeField] private float edgeMargin = 70f;
    [Tooltip("How far the distance text sits inward from the arrow.")]
    [SerializeField] private float labelOffset = 60f;
    [SerializeField] private Color normalColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color stunnedColor = new Color(0.6f, 0.8f, 1f, 1f);

    [Header("Distance")]
    [Tooltip("World units per meter. 1 = one unit is one meter.")]
    [SerializeField, Min(0.1f)] private float unitsPerMeter = 1f;

    private PhaseController phase;
    private RectTransform self;

    void Awake()
    {
        self = GetComponent<RectTransform>();

        if (boss == null) Debug.LogError("BossIndicator: boss is not assigned.", this);
        if (player == null) Debug.LogError("BossIndicator: player is not assigned.", this);
        if (canvasRect == null) Debug.LogError("BossIndicator: canvasRect is not assigned.", this);
        if (visual == null) Debug.LogError("BossIndicator: visual is not assigned.", this);
        if (arrow == null) Debug.LogError("BossIndicator: arrow is not assigned.", this);
        if (arrowImage == null) Debug.LogError("BossIndicator: arrowImage is not assigned.", this);
        if (distanceText == null) Debug.LogError("BossIndicator: distanceText is not assigned.", this);

        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null) Debug.LogError("BossIndicator: no camera assigned and no Main Camera found.", this);

        SetVisible(false);
    }

    void Start()
    {
        phase = PhaseController.Instance;
    }

    // LateUpdate so it runs after the camera has moved this frame
    void LateUpdate()
    {
        if (!CanShow())
        {
            SetVisible(false);
            return;
        }

        Vector3 viewport = targetCamera.WorldToViewportPoint(boss.transform.position);
        bool onScreen = viewport.z > 0f && viewport.x > 0f && viewport.x < 1f && viewport.y > 0f && viewport.y < 1f;

        if (onScreen)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        PlaceOnEdge(viewport);

        float meters = Vector2.Distance(player.position, boss.transform.position) / unitsPerMeter;
        distanceText.text = $"{meters:0} m";
        arrowImage.color = boss.IsStunned ? stunnedColor : normalColor;
    }

    private bool CanShow()
    {
        if (boss == null || player == null || targetCamera == null || canvasRect == null) return false;
        if (!boss.gameObject.activeInHierarchy || !boss.IsChasing) return false;
        return phase != null && phase.CurrentPhase == GamePhase.Hunt;
    }

    // Finds the point on the screen edge in the boss's direction, and turns the arrow toward it
    private void PlaceOnEdge(Vector3 viewport)
    {
        Vector2 size = canvasRect.rect.size;

        // Direction from the screen center to the boss, in canvas units
        Vector2 direction = new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y);
        if (viewport.z < 0f) direction = -direction; // behind the camera: flip

        if (direction.sqrMagnitude < 0.01f) direction = Vector2.left;

        Vector2 half = size * 0.5f - Vector2.one * edgeMargin;
        float scaleX = Mathf.Abs(direction.x) > 0.001f ? half.x / Mathf.Abs(direction.x) : float.MaxValue;
        float scaleY = Mathf.Abs(direction.y) > 0.001f ? half.y / Mathf.Abs(direction.y) : float.MaxValue;
        Vector2 position = direction * Mathf.Min(scaleX, scaleY);

        self.anchoredPosition = position; // the object's anchors must be at the canvas center

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        arrow.localRotation = Quaternion.Euler(0f, 0f, angle);

        // The text stays upright and sits toward the middle of the screen
        distanceText.rectTransform.anchoredPosition = -direction.normalized * labelOffset;
    }

    private void SetVisible(bool value)
    {
        if (visual != null && visual.activeSelf != value) visual.SetActive(value);
    }
}