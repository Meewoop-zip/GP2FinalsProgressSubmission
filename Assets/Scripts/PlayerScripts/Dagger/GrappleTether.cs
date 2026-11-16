using UnityEngine;

// A stretched sprite from the player to the grappled dagger.
// Swap the Sprite on the SpriteRenderer any time. It is stretched using the sprite's real size.
[RequireComponent(typeof(SpriteRenderer))]
public class GrappleTether : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GrappleSystem grapple;
    [Tooltip("Where the tether starts (the player).")]
    [SerializeField] private Transform origin;

    [Header("Look")]
    [Tooltip("How thick the tether is, in world units.")]
    [SerializeField] private float thickness = 0.12f;
    [SerializeField] private Color tint = Color.white;
    [Tooltip("Optional: a marker (hook, flash) placed on the dagger end. Leave empty to skip.")]
    [SerializeField] private Transform endMarker;

    private SpriteRenderer spriteRenderer;
    private bool isActive;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.color = tint;

        if (grapple == null) Debug.LogError("GrappleTether: grapple is not assigned.", this);
        if (origin == null) Debug.LogError("GrappleTether: origin is not assigned.", this);

        Hide();
    }

    void OnEnable()
    {
        if (grapple == null) return;

        grapple.GrappleStarted += OnGrappleStarted;
        grapple.GrappleEnded += OnGrappleEnded;
    }

    void OnDisable()
    {
        if (grapple != null)
        {
            grapple.GrappleStarted -= OnGrappleStarted;
            grapple.GrappleEnded -= OnGrappleEnded;
        }

        isActive = false;
        Hide();
    }

    private void OnGrappleStarted()
    {
        isActive = true;
    }

    private void OnGrappleEnded()
    {
        isActive = false;
        Hide();
    }

    // LateUpdate so the tether follows the player after movement has finished for the frame
    void LateUpdate()
    {
        if (!isActive || grapple == null || origin == null) return;

        Dagger dagger = grapple.Target;
        Sprite sprite = spriteRenderer.sprite;

        if (dagger == null || sprite == null)
        {
            Hide();
            return;
        }

        Vector3 start = origin.position;
        Vector3 end = dagger.GrapplePoint;
        Vector3 delta = end - start;
        float distance = delta.magnitude;

        if (distance < 0.01f)
        {
            Hide();
            return;
        }

        spriteRenderer.enabled = true;

        // Stretch using the sprite's real size, so any sprite you assign later still fits
        Bounds bounds = sprite.bounds;
        float scaleX = distance / bounds.size.x;
        float scaleY = thickness / bounds.size.y;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        transform.localScale = new Vector3(scaleX, scaleY, 1f);

        // Put the middle of the sprite's artwork at the middle of the line, whatever its pivot is
        Vector3 middle = (start + end) * 0.5f;
        Vector3 pivotShift = transform.right * (bounds.center.x * scaleX) + transform.up * (bounds.center.y * scaleY);
        transform.position = new Vector3(middle.x - pivotShift.x, middle.y - pivotShift.y, transform.position.z);

        if (endMarker != null)
        {
            endMarker.gameObject.SetActive(true);
            endMarker.position = new Vector3(end.x, end.y, endMarker.position.z);
        }
    }

    private void Hide()
    {
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (endMarker != null) endMarker.gameObject.SetActive(false);
    }
}