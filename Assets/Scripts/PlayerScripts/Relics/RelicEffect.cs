using UnityEngine;

public enum RelicFamily { Speed, Health, Daggers }

public enum StatType
{
    MoveSpeed,        // percent
    DashCooldown,     // percent (negative = shorter)
    GrappleSpeed,     // percent
    MaxHealth,        // flat
    HealOnExtraction, // flat, single use
    HazardDamage,     // +1 = double damage
    MaxDaggers,       // flat
    GrappleReach,     // percent
    DaggerSpeed,      // flat
    DaggerLifetime    // percent (negative = expires faster)
}

// Data only: one buff or one debuff. Create one asset per effect.
[CreateAssetMenu(fileName = "RelicEffect", menuName = "FBD/Relic Effect")]
public class RelicEffect : ScriptableObject
{
    [SerializeField] private string displayName = "New Effect";
    [SerializeField] private RelicFamily family;
    [SerializeField] private bool isDebuff;
    [SerializeField] private StatType stat;
    [Tooltip("Percent stats use fractions (0.1 = +10%, -0.2 = -20%). Flat stats use plain numbers.")]
    [SerializeField] private float value;
    [Tooltip("Debuffs only: added to the score multiplier while you hold it.")]
    [SerializeField] private float scoreBonus = 0.2f;
    [TextArea][SerializeField] private string description;

    public string DisplayName => displayName;
    public RelicFamily Family => family;
    public bool IsDebuff => isDebuff;
    public StatType Stat => stat;
    public float Value => value;
    public float ScoreBonus => scoreBonus;

    [Tooltip("Price at the NPC to remove this debuff (banked score).")]
    [SerializeField, Min(0)] private int cleanseCost = 50;

    public int CleanseCost => cleanseCost;
    public string Description => description;
}