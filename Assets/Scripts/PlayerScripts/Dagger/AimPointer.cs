using UnityEngine;
using UnityEngine.InputSystem;

// Turns the mouse position into a world position. Shared by the thrower and the grapple.
public class AimPointer : MonoBehaviour
{
    [SerializeField] private InputActionReference aimAction;

    [Tooltip("Cursor closer than this to the player throws forward instead of aiming.")]
    [SerializeField] private float deadZoneRadius = 1f;

    private PlayerMovement movement;

    private Camera cam;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        cam = Camera.main;

        if (cam == null) Debug.LogError("AimPointer: no camera tagged MainCamera found.", this);
        if (aimAction == null) Debug.LogError("AimPointer: aimAction is not assigned.", this);
    }

    void OnEnable()
    {
        if (aimAction != null) aimAction.action.Enable();
    }

    void OnDisable()
    {
        if (aimAction != null) aimAction.action.Disable();
    }

    public Vector2 WorldPoint
    {
        get
        {
            if (cam == null || aimAction == null) return transform.position;

            Vector2 screen = aimAction.action.ReadValue<Vector2>();
            return cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        }
    }

    public Vector2 DirectionFrom(Vector2 origin)
    {
        Vector2 toCursor = WorldPoint - origin;

        // Too close to aim reliably: throw the way the player faces
        if (toCursor.magnitude < deadZoneRadius)
        {
            float facing = movement != null ? movement.FacingDirection : 1;
            return new Vector2(facing, 0f);
        }

        return toCursor.normalized;
    }
}