using UnityEngine;

// Pits: instant death. Optionally follows the player's X, so one wide zone covers the whole level.
public class KillZone : Hazard
{
    [Tooltip("Optional. The zone follows this object's X and keeps its own Y.")]
    [SerializeField] private Transform followX;

    protected override void Apply(PlayerHealth health)
    {
        health.Kill();
    }

    void LateUpdate()
    {
        if (followX == null) return;

        Vector3 p = transform.position;
        transform.position = new Vector3(followX.position.x, p.y, p.z);
    }
}