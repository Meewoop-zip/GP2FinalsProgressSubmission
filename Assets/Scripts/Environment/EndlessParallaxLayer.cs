using UnityEngine;

public class EndlessRunnerParallax : MonoBehaviour
{
    [Tooltip("Base speed of your runner/world in units per second.")]
    public float worldSpeed = 10f;

    [Tooltip("0 = completely still (far sky). 1 = moves at full worldSpeed (ground).")]
    [Range(0f, 1f)] public float speedMultiplier = 0.5f;

    [Tooltip("Width of ONE repeat of the sprite in world units (e.g., 19.2 for a 1920px image at 100 PPU).")]
    public float tileWidth = 19.2f;

    private float startX;
    private float distanceScrolled;

    void Start()
    {
        startX = transform.position.x;
    }

    void Update()
    {
        // Accumulate distance over time (great if your runner speeds up!)
        distanceScrolled += worldSpeed * speedMultiplier * Time.deltaTime;

        // Loop seamlessly every tileWidth
        float offset = Mathf.Repeat(distanceScrolled, tileWidth);

        Vector3 pos = transform.position;
        transform.position = new Vector3(startX - offset, pos.y, pos.z);
    }
}