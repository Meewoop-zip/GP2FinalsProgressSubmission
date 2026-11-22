using System;
using UnityEngine;

// Adds up the held relic effects and exposes ready-to-use multipliers.
// Other scripts multiply their own values by these, so no settings asset is ever edited.
public static class PlayerStats
{
    // Stack caps, so a long run stays playable
    private const float PercentCap = 0.5f;
    private const float HealthCap = 3f;
    private const float DaggerCap = 3f;
    private const float DaggerSpeedCap = 20f;
    private const float HazardDamageCap = 2f;

    private static readonly int StatCount = Enum.GetNames(typeof(StatType)).Length;
    private static readonly float[] totals = new float[StatCount];

    public static event Action StatsChanged;

    static PlayerStats()
    {
        Compute();
        RelicInventory.Changed += OnInventoryChanged;
    }

    private static void OnInventoryChanged()
    {
        Compute();
        StatsChanged?.Invoke();
    }

    private static void Compute()
    {
        for (int i = 0; i < totals.Length; i++) totals[i] = 0f;

        for (int i = 0; i < RelicInventory.Held.Count; i++)
        {
            RelicEffect effect = RelicInventory.Held[i];
            totals[(int)effect.Stat] += effect.Value;
        }
    }

    private static float Capped(StatType stat)
    {
        float v = totals[(int)stat];

        switch (stat)
        {
            case StatType.MaxHealth: return Mathf.Clamp(v, -HealthCap, HealthCap);
            case StatType.MaxDaggers: return Mathf.Clamp(v, -DaggerCap, DaggerCap);
            case StatType.DaggerSpeed: return Mathf.Clamp(v, -DaggerSpeedCap, DaggerSpeedCap);
            case StatType.HazardDamage: return Mathf.Clamp(v, 0f, HazardDamageCap);
            case StatType.HealOnExtraction: return v;
            default: return Mathf.Clamp(v, -PercentCap, PercentCap); // every percent stat
        }
    }

    public static float MoveSpeedMultiplier => 1f + Capped(StatType.MoveSpeed);
    public static float DashCooldownMultiplier => Mathf.Max(0.2f, 1f + Capped(StatType.DashCooldown));
    public static float GrappleSpeedMultiplier => 1f + Capped(StatType.GrappleSpeed);
    public static float GrappleReachMultiplier => 1f + Capped(StatType.GrappleReach);
    public static float DaggerLifetimeMultiplier => Mathf.Max(0.2f, 1f + Capped(StatType.DaggerLifetime));
    public static float HazardDamageMultiplier => 1f + Capped(StatType.HazardDamage);
    public static float DaggerSpeedBonus => Capped(StatType.DaggerSpeed);
    public static int MaxHealthBonus => Mathf.RoundToInt(Capped(StatType.MaxHealth));
    public static int MaxDaggerBonus => Mathf.RoundToInt(Capped(StatType.MaxDaggers));
}