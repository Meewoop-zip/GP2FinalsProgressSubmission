using UnityEngine;

// Spikes: damage through the player's health, which handles invulnerability and the double-damage debuff.
public class SpikeHazard : Hazard
{
    [SerializeField, Min(1)] private int damage = 1;

    protected override void Apply(PlayerHealth health)
    {
        health.TakeDamage(damage);
    }
}