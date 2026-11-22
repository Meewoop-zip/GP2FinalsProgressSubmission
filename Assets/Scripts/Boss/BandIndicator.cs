using UnityEngine;

// A ring-shaped band (a donut) drawn with a LineRenderer: one circle at the middle radius,
// as thick as the band is wide.
[RequireComponent(typeof(LineRenderer))]
public class BandIndicator : MonoBehaviour
{
    [SerializeField, Range(16, 128)] private int segments = 64;

    private LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = segments;
        line.enabled = false;
    }

    public void Show(float innerRadius, float outerRadius, Color color)
    {
        float middle = (innerRadius + outerRadius) * 0.5f;

        for (int i = 0; i < segments; i++)
        {
            float angle = (float)i / segments * Mathf.PI * 2f;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * middle, Mathf.Sin(angle) * middle, 0f));
        }

        line.widthMultiplier = outerRadius - innerRadius;
        line.startColor = color;
        line.endColor = color;
        line.enabled = true;
    }

    public void Hide()
    {
        line.enabled = false;
    }
}