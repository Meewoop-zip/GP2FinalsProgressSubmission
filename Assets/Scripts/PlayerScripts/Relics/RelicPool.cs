using System.Collections.Generic;
using UnityEngine;

// Data only: every effect that can appear in a vault.
[CreateAssetMenu(fileName = "RelicPool", menuName = "FBD/Relic Pool")]
public class RelicPool : ScriptableObject
{
    [SerializeField] private List<RelicEffect> effects = new List<RelicEffect>();

    // Picks a random family first, then a random effect inside it
    public RelicEffect Roll(bool debuff, RelicFamily? excludedFamily = null)
    {
        List<RelicFamily> options = new List<RelicFamily>();

        foreach (RelicFamily family in System.Enum.GetValues(typeof(RelicFamily)))
        {
            if (excludedFamily.HasValue && family == excludedFamily.Value) continue;
            if (Count(family, debuff) > 0) options.Add(family);
        }

        if (options.Count == 0) return null;

        RelicFamily chosen = options[UnityEngine.Random.Range(0, options.Count)];
        int pick = UnityEngine.Random.Range(0, Count(chosen, debuff));

        for (int i = 0; i < effects.Count; i++)
        {
            RelicEffect e = effects[i];
            if (e == null || e.Family != chosen || e.IsDebuff != debuff) continue;

            if (pick == 0) return e;
            pick--;
        }

        return null;
    }

    private int Count(RelicFamily family, bool debuff)
    {
        int count = 0;
        for (int i = 0; i < effects.Count; i++)
        {
            if (effects[i] != null && effects[i].Family == family && effects[i].IsDebuff == debuff) count++;
        }
        return count;
    }
}