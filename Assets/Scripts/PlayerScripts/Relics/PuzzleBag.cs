using System.Collections.Generic;
using UnityEngine;

public static class PuzzleBag
{
    static readonly List<int> bag = new List<int>();

    public static int Next(int count)
    {
        if (bag.Count == 0)
        {
            for (int i = 0; i < count; i++) bag.Add(i);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
        }
        int result = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return result;
    }

    public static void Reset() => bag.Clear(); //calls when a new run starts
}