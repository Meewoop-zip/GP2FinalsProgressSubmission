using UnityEngine;

[CreateAssetMenu(menuName = "Relic Data")]
public class RelicData : ScriptableObject
{
    public string relicName;
    public bool isDebuff;
    public float scoreMultiplier = 1f;
    [Range(1, 5)] public int puzzleDifficulty = 1;
}