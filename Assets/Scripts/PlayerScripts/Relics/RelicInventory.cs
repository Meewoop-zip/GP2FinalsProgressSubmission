using System;
using System.Collections.Generic;
using UnityEngine;

// The effects the player holds. Static, so they survive the scene reload between days.
// Death clears them (ScoreManager calls Clear).
public static class RelicInventory
{
    private static readonly List<RelicEffect> held = new List<RelicEffect>();

    public static IReadOnlyList<RelicEffect> Held => held;

    // 1 + the bonus of every debuff held
    public static float ScoreMultiplier
    {
        get
        {
            float multiplier = 1f;
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i].IsDebuff) multiplier += held[i].ScoreBonus;
            }
            return multiplier;
        }
    }

    public static event Action Changed;
    public static event Action<RelicEffect, RelicEffect> RelicClaimed; // buff, debuff (for the reveal popup)

    public static void AddRelic(RelicEffect buff, RelicEffect debuff)
    {
        if (buff != null) held.Add(buff);
        if (debuff != null) held.Add(debuff);

        Debug.Log($"Relic claimed: +{(buff != null ? buff.DisplayName : "none")} / -{(debuff != null ? debuff.DisplayName : "none")} (held: {held.Count})"); // temporary
        Changed?.Invoke();
        RelicClaimed?.Invoke(buff, debuff);
    }

    // Single-use effects: returns the total heal and removes those effects
    public static int ConsumeHealOnExtraction()
    {
        int total = 0;

        for (int i = held.Count - 1; i >= 0; i--)
        {
            if (held[i].Stat != StatType.HealOnExtraction) continue;

            total += Mathf.RoundToInt(held[i].Value);
            held.RemoveAt(i);
        }

        if (total > 0) Changed?.Invoke();
        return total;
    }

    public static void Clear()
    {
        held.Clear();
        Changed?.Invoke();
    }

    // The NPC removes one held effect (only the first matching copy)
    public static bool Remove(RelicEffect effect)
    {
        if (effect == null || !held.Remove(effect)) return false;

        Changed?.Invoke(); // PlayerStats recalculates
        return true;
    }
    public static float DebuffBonus
    {
        get
        {
            float total = 0f;
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i].IsDebuff) total += held[i].ScoreBonus;
            }
            return total;
        }
    }
}