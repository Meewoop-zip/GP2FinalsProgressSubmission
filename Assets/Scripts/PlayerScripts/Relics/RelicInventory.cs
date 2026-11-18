using System.Collections.Generic;
using UnityEngine;

public static class RelicInventory
{
    public static List<RelicData> Collected = new List<RelicData>();

    public static void Add(RelicData r)
    {
        Collected.Add(r);
        Debug.Log($"Relic collected: {r.relicName} (Total Relics: {Collected.Count})");
    }
    public static void Clear() {Collected.Clear();} //calls at the start of each run
}