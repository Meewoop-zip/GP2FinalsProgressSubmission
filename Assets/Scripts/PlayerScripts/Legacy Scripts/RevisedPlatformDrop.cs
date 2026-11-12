
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GroundCheck))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class RevisedPlatformDrop : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference dropAction;

    [Header("Platforms")]
    [SerializeField] private LayerMask platformLayers;

    private GroundCheck ground;
    private Collider2D[] playerColliders;
    private Rigidbody2D rb;

    private readonly HashSet<Collider2D> ignoredPlatforms =
        new HashSet<Collider2D>();

    private bool passingThrough;

    void Awake()
    {
        ground = GetComponent<GroundCheck>();
        playerColliders = GetComponentsInChildren<Collider2D>();
        rb = GetComponent<Rigidbody2D>();

        if (dropAction == null)
            Debug.LogError("PlatformDrop: Drop Action is not assigned.", this);

        if (platformLayers.value == 0)
            Debug.LogWarning("PlatformDrop: Platform Layers is empty.", this);

        Debug.Log("PlatformDrop initialized. Player colliders: " +
                  playerColliders.Length);
    }

    void OnEnable()
    {
        if (dropAction != null)
            dropAction.action.Enable();
    }

    void OnDisable()
    {
        StopPassingThrough();
    }

    void Update()
    {
        if (dropAction == null)
            return;

        bool dropHeld = dropAction.action.IsPressed();

        if (dropHeld)
        {
            if (!passingThrough)
            {
                passingThrough = true;
                ground.SetPlatformsIgnored(true);

                Debug.Log("Pass-through started");
            }

            IgnorePlatformsCurrentlyTouching();
        }
        else if (passingThrough)
        {
            StopPassingThrough();
        }
    }

    private void IgnorePlatformsCurrentlyTouching()
    {
        foreach (Collider2D playerCol in playerColliders)
        {
            if (playerCol == null || !playerCol.enabled)
                continue;

            Bounds b = playerCol.bounds;

            // Slightly expand the search area to detect
            // platforms touching the player's feet.
            Vector2 searchSize = new Vector2(
                b.size.x + 0.05f,
                b.size.y + 0.12f
            );

            Collider2D[] platforms = Physics2D.OverlapBoxAll(
                b.center,
                searchSize,
                0f,
                platformLayers
            );

            foreach (Collider2D platform in platforms)
            {
                if (platform == null || !platform.enabled)
                    continue;

                ignoredPlatforms.Add(platform);

                // Ignore this specific Player/Platform pair.
                foreach (Collider2D playerCollider in playerColliders)
                {
                    if (playerCollider != null && playerCollider.enabled)
                    {
                        Physics2D.IgnoreCollision(
                            playerCollider,
                            platform,
                            true
                        );
                    }
                }
            }
        }
    }

    private void StopPassingThrough()
    {
        // Restore collisions with every platform we ignored.
        foreach (Collider2D platform in ignoredPlatforms)
        {
            if (platform == null)
                continue;

            foreach (Collider2D playerCol in playerColliders)
            {
                if (playerCol != null && playerCol.enabled)
                {
                    Physics2D.IgnoreCollision(
                        playerCol,
                        platform,
                        false
                    );
                }
            }
        }

        ignoredPlatforms.Clear();

        if (ground != null)
            ground.SetPlatformsIgnored(false);

        passingThrough = false;
    }
}
