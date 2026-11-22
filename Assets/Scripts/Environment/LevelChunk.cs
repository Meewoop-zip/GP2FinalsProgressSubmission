using UnityEngine;

public enum ChunkType { Normal, Exit }

// Describes one hand-built chunk. The generator reads this to join chunks and pick the next one.
public class LevelChunk : MonoBehaviour
{
    [Header("Connectors")]
    [Tooltip("Where the previous chunk's exit connects. Keep it at local (0, 0).")]
    [SerializeField] private Transform entryPoint;
    [Tooltip("Where the next chunk connects. Keep it at local (width, 0).")]
    [SerializeField] private Transform exitPoint;

    [Header("Info")]
    [SerializeField] private ChunkType type = ChunkType.Normal;
    [Tooltip("Easy chunks first. The generator uses this later.")]
    [SerializeField, Range(1, 5)] private int difficulty = 1;
    [Tooltip("This chunk can appear from this day onward.")]
    [SerializeField, Min(1)] private int unlockDay = 1;

    [Header("Size (for the gizmo and checks)")]
    [SerializeField] private float width = 30f;
    [SerializeField] private float heightAbove = 10f;
    [SerializeField] private float heightBelow = 10f;

    public Transform EntryPoint => entryPoint;
    public Transform ExitPoint => exitPoint;
    public ChunkType Type => type;
    public int Difficulty => difficulty;
    public int UnlockDay => unlockDay;
    public float Width => width;

    void Awake()
    {
        if (entryPoint == null) Debug.LogError("LevelChunk: entryPoint is not assigned.", this);
        if (exitPoint == null) Debug.LogError("LevelChunk: exitPoint is not assigned.", this);
    }

    // Warns in the Inspector when the connectors are not where they should be
    void OnValidate()
    {
        if (entryPoint != null && entryPoint.localPosition != Vector3.zero)
            Debug.LogWarning($"{name}: Entry should be at local (0, 0).", this);

        if (exitPoint != null && !Mathf.Approximately(exitPoint.localPosition.x, width))
            Debug.LogWarning($"{name}: Exit should be at local x = {width}.", this);

        if (exitPoint != null && !Mathf.Approximately(exitPoint.localPosition.y, 0f))
            Debug.LogWarning($"{name}: Exit should be at local y = 0, or chunks will drift up or down.", this);
    }

    // Always visible in the Scene view
    // Always visible in the Scene view
    void OnDrawGizmos()
    {
        // Bounds
        Gizmos.color = type == ChunkType.Exit ? new Color(0.3f, 1f, 0.3f, 0.6f) : new Color(1f, 1f, 1f, 0.35f);
        Vector3 center = transform.position + new Vector3(width * 0.5f, (heightAbove - heightBelow) * 0.5f, 0f);
        Gizmos.DrawWireCube(center, new Vector3(width, heightAbove + heightBelow, 0f));

        DrawConnector(entryPoint, Color.green, 1f);   // arrow points into the chunk
        DrawConnector(exitPoint, Color.red, 1f);      // arrow points out of the chunk
    }

    // A sphere, a vertical line, a flat marker on the floor line, and an arrow showing the travel direction
    private void DrawConnector(Transform point, Color color, float arrowDirection)
    {
        if (point == null) return;

        Vector3 p = point.position;
        Gizmos.color = color;

        Gizmos.DrawSphere(p, 0.3f);

        // Vertical line through the connector, so it is easy to see where chunks must meet
        Gizmos.DrawLine(p + Vector3.down * heightBelow, p + Vector3.up * heightAbove);

        // Short horizontal marker on the floor line (y = 0 locally), 2 units wide
        Gizmos.DrawLine(p + Vector3.left, p + Vector3.right);

        // Arrow pointing in the direction the player travels (rightward)
        Vector3 tip = p + Vector3.right * 1.5f;
        Gizmos.DrawLine(p, tip);
        Gizmos.DrawLine(tip, tip + new Vector3(-0.4f, 0.3f, 0f));
        Gizmos.DrawLine(tip, tip + new Vector3(-0.4f, -0.3f, 0f));

#if UNITY_EDITOR
        UnityEditor.Handles.Label(p + new Vector3(0.4f, 0.8f, 0f), color == Color.green ? "ENTRY" : "EXIT");
#endif
    }
}