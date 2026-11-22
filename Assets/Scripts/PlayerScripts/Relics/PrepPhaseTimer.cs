using System;
using TMPro;
using UnityEngine;

public enum PrepEndReason {None, TimeUp, AllRelicsCollected, BossRelic}

public class PrepPhaseTimer : MonoBehaviour
{
    public static PrepPhaseTimer Instance {get; private set;}

    [SerializeField] float duration = 60f;
    [SerializeField] TMP_Text timerText;

    float remaining;

    public bool IsActive {get; private set;}
    public float Remaining => remaining;
    public float TimeLeftAtEnd {get; private set; } //remaining time when the prep phase ended
    public PrepEndReason LastEndReason { get; private set; }
    public float Progress01 => duration > 0f ? 1f - remaining / duration : 1f; //0 = just started, 1 = over

    //true while the relic hunt is open
    public static bool IsPrepOpen => Instance == null || Instance.IsActive;

    public static event Action OnPrepStarted;
    public static event Action OnPrepEnded;

    void Awake() {Instance = this;}

    void Start() {StartPrep();}

    //calls again at the start of every run
    public void StartPrep()
    {
        RelicInventory.Clear(); // a new run starts with no relics
        remaining = duration;
        TimeLeftAtEnd = 0f;
        LastEndReason = PrepEndReason.None;
        IsActive = true;
        UpdateText();
        OnPrepStarted?.Invoke();
    }

    public void EndPrep(PrepEndReason reason = PrepEndReason.BossRelic)
    {
        if (!IsActive) return;

        IsActive = false;
        LastEndReason = reason;
        TimeLeftAtEnd = Mathf.Max(0f, remaining);
        remaining = 0f;
        UpdateText();
        Debug.Log($"Preparation Phase ended: {reason} ({TimeLeftAtEnd:0.0}s left)");
        OnPrepEnded?.Invoke();
    }

    // The scene is unloading (death or restart). Resetting here, not in Start, avoids a race with
    // RelicVault.Awake, which draws from the bag before any Start runs.
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        PuzzleBag.Reset();
    }
    void Update()
    {
        if (!IsActive) return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f) EndPrep(PrepEndReason.TimeUp);
        else UpdateText();
    }

    void UpdateText()
    {
        if (timerText) timerText.text = Mathf.CeilToInt(remaining).ToString();
    }
}