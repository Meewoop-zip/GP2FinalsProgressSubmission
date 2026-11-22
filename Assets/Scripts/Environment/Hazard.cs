using UnityEngine;

// The base for anything that hurts the player on touch. Subclasses decide what happens.
[RequireComponent(typeof(Collider2D))]
public abstract class Hazard : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    // Enter AND Stay, so a player standing still on a hazard is hurt again once their invulnerability ends
    void OnTriggerEnter2D(Collider2D other) => Touch(other);
    void OnTriggerStay2D(Collider2D other) => Touch(other);

    private void Touch(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerHealth health) && !health.IsDead)
            Apply(health);
    }

    protected abstract void Apply(PlayerHealth health);
}