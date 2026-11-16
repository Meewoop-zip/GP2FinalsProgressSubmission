using UnityEngine;

// Data only. One asset per boss type, so you can tune and swap them without touching code.
[CreateAssetMenu(fileName = "BossSettings", menuName = "FBD/Boss Settings")]
public class BossSettings : ScriptableObject
{
    [Tooltip("Boss speed when the chase begins.")]
    [SerializeField] private float baseSpeed = 3f;
    [Tooltip("Extra speed gained every second of the chase. 0 = constant speed.")]
    [SerializeField] private float speedGainPerSecond = 0.15f;
    [Tooltip("The boss never goes faster than this.")]
    [SerializeField] private float maxSpeed = 9f;
    [Tooltip("Seconds the boss waits before it starts moving (your head start).")]
    [SerializeField] private float startDelay = 2f;

    [Tooltip("Seconds the boss stops chasing after a Shatter-Catch.")]
    [SerializeField] private float stunDuration = 3f;

    public float StunDuration => stunDuration;
    public float BaseSpeed => baseSpeed;
    public float SpeedGainPerSecond => speedGainPerSecond;
    public float MaxSpeed => maxSpeed;
    public float StartDelay => startDelay;
}