using UnityEngine;

// A straight warning line. Used by the lunge, the dashes and the ring's dash-in.
[RequireComponent(typeof(LineRenderer))]
public class LineTelegraph : MonoBehaviour
{
    private LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.enabled = false;
    }

    public void Show(Vector2 from, Vector2 to, float width, Color color)
    {
        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.widthMultiplier = width;
        line.startColor = color;
        line.endColor = color;
        line.enabled = true;
    }

    public void Hide()
    {
        line.enabled = false;
    }
}