using UnityEngine;

// Scrolls a background layer at its own speed. Use a Tiled sprite wider than the screen plus one tile.
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [Tooltip("1 = stays fixed on screen (far sky). 0 = moves with the world. In between = parallax.")]
    [SerializeField, Range(0f, 1f)] private float followFactor = 0.7f;
    [Tooltip("Width of ONE repeat of the art, in world units. Makes the layer loop forever. 0 = no looping.")]
    [SerializeField] private float tileWidth = 0f;

    private float startX;
    private float cameraStartX;

    void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null) Debug.LogError("ParallaxLayer: no camera assigned and no Main Camera found.", this);
    }

    void Start()
    {
        if (targetCamera == null) return;

        startX = transform.position.x;
        cameraStartX = targetCamera.transform.position.x;
    }

    void LateUpdate()
    {
        if (targetCamera == null) return;

        float camX = targetCamera.transform.position.x;
        float x;

        if (tileWidth > 0.01f)
            x = camX - Mathf.Repeat(camX * (1f - followFactor), tileWidth); // loops: the jump is one full tile, so it is invisible
        else
            x = startX + (camX - cameraStartX) * followFactor;

        Vector3 p = transform.position;
        transform.position = new Vector3(x, p.y, p.z);
    }
}