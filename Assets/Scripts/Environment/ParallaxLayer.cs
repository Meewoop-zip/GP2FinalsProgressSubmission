using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [Range(0f, 1f)]
    [SerializeField] private float parallaxEffect = 0.5f;

    private Transform layerRoot;
    private float startCameraX;
    private float startPosX;
    private float tileWidth;

    private void Start()
    {
        if (cameraTransform == null)
            cameraTransform = Camera.main.transform;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            Debug.LogWarning($"No SpriteRenderer found on {gameObject.name}");
            enabled = false;
            return;
        }

        startCameraX = cameraTransform.position.x;
        startPosX = transform.position.x;
        tileWidth = sr.bounds.size.x;

        // Create an unscaled parent container so clones don't double your sprite's scale
        GameObject rootObj = new GameObject($"{gameObject.name}_Root");
        rootObj.transform.SetParent(transform.parent);
        rootObj.transform.position = transform.position;
        layerRoot = rootObj.transform;

        // Place this sprite inside the container, then spawn Left and Right copies
        transform.SetParent(layerRoot, true);
        SpawnCopy(-tileWidth, "Left");
        SpawnCopy(tileWidth, "Right");
    }

    private void SpawnCopy(float offsetX, string suffix)
    {
        GameObject copy = Instantiate(gameObject, layerRoot);
        copy.name = $"{gameObject.name}_{suffix}";
        copy.transform.localPosition = new Vector3(offsetX, 0f, 0f);

        // Remove this script from the visual copies so they don't spawn their own copies
        Destroy(copy.GetComponent<ParallaxLayer>());
    }

    private void LateUpdate()
    {
        float cameraX = cameraTransform.position.x;
        float cameraDeltaX = cameraX - startCameraX;

        // Calculate new X position based on parallax speed
        float currentCenterX = startPosX + (cameraDeltaX * parallaxEffect);
        float distanceFromCamera = cameraX - currentCenterX;

        // Leapfrog the container forward or backward when the camera passes one tile width
        while (distanceFromCamera >= tileWidth)
        {
            startPosX += tileWidth;
            currentCenterX += tileWidth;
            distanceFromCamera -= tileWidth;
        }
        while (distanceFromCamera <= -tileWidth)
        {
            startPosX -= tileWidth;
            currentCenterX -= tileWidth;
            distanceFromCamera += tileWidth;
        }

        Vector3 pos = layerRoot.position;
        pos.x = currentCenterX;
        layerRoot.position = pos;
    }
}