using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RelicVault : MonoBehaviour
{
    static readonly List<RelicVault> All = new List<RelicVault>();

    [Header("Relic")]
    [SerializeField] RelicPool pool;
    [SerializeField, Range(1, 5)] int puzzleDifficulty = 2;
    [SerializeField] RelicPuzzle[] puzzlePool;

    [Header("Closed look")]
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Color closedColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    [Header("Family look (placeholder colors until you have art)")]
    [Tooltip("Optional: shows the buff's family name above the vault.")]
    [SerializeField] TMP_Text familyLabel;
    [SerializeField] Color speedColor = new Color(0.4f, 0.8f, 1f, 1f);
    [SerializeField] Color healthColor = new Color(1f, 0.45f, 0.45f, 1f);
    [SerializeField] Color daggerColor = new Color(0.8f, 0.8f, 0.4f, 1f);

    [Tooltip("Seconds the vault stays locked after a failed puzzle.")]
    [SerializeField, Min(0f)] float lockoutSeconds = 2f;

    // Observer pattern: the prompt listens. Static, so it needs no reference to any vault.
    public static event System.Action<float> PuzzleFailed; // lockout seconds

    RelicPuzzle chosen;
    RelicPuzzle activePuzzle;
    RelicEffect buff;
    RelicEffect debuff;
    Color openColor = Color.white;
    bool opened, lockedOut, busy, closed;

    static bool AllOpened()
    {
        if (All.Count == 0) return false;
        foreach (var v in All)
            if (!v.opened) return false;
        return true;
    }

    void Awake()
    {
        if (!sprite) sprite = GetComponent<SpriteRenderer>();

        int i = PuzzleBag.Next(puzzlePool.Length);
        chosen = puzzlePool[i];
        Debug.Log($"[{name}] assigned puzzle: {chosen.name}");

        RollRelic();
    }

    // Rolled once when the day loads. The player only sees the buff's family.
    void RollRelic()
    {
        if (pool == null)
        {
            Debug.LogError($"[{name}] RelicVault: pool is not assigned.", this);
            return;
        }

        buff = pool.Roll(false);
        if (buff != null)
        {
            debuff = pool.Roll(true, buff.Family); // a different family than the buff
            if (debuff == null) debuff = pool.Roll(true);
        }

        if (buff == null || debuff == null)
        {
            Debug.LogError($"[{name}] RelicVault: the pool has no buff or debuff to roll.", this);
            return;
        }

        openColor = FamilyColor(buff.Family);
        if (sprite) sprite.color = openColor;
        if (familyLabel) familyLabel.text = buff.Family.ToString();

        Debug.Log($"[{name}] rolled buff: {buff.DisplayName} ({buff.Family}), debuff: {debuff.DisplayName} ({debuff.Family})"); // temporary, spoils the hidden debuff
    }

    Color FamilyColor(RelicFamily family)
    {
        switch (family)
        {
            case RelicFamily.Speed: return speedColor;
            case RelicFamily.Health: return healthColor;
            default: return daggerColor;
        }
    }

    void OnEnable()
    {
        All.Add(this);
        PrepPhaseTimer.OnPrepStarted += ResetForNewRun;
        PrepPhaseTimer.OnPrepEnded += CloseVault;
    }

    void OnDisable()
    {
        All.Remove(this);
        PrepPhaseTimer.OnPrepStarted -= ResetForNewRun;
        PrepPhaseTimer.OnPrepEnded -= CloseVault;
    }

    void ResetForNewRun()
    {
        closed = false;
        opened = false;
        busy = false;
        lockedOut = false;
        if (sprite) sprite.color = openColor;
    }

    void CloseVault()
    {
        closed = true;
        if (activePuzzle) activePuzzle.Cancel(); //closes the puzzle if prep phase ends while it's open
        if (sprite) sprite.color = closedColor;
    }

    // Hands over both effects and ends prep early if this was the last vault
    void Claim()
    {
        opened = true;
        RelicInventory.AddRelic(buff, debuff);

        if (AllOpened() && PrepPhaseTimer.Instance != null)
            PrepPhaseTimer.Instance.EndPrep(PrepEndReason.AllRelicsCollected);
    }

    [ContextMenu("Test Claim (skip puzzle)")]
    void TestClaim()
    {
        if (!opened && buff != null && debuff != null) Claim();
    }

    public void Interact(PlayerRelicInteractor player)
    {
        if (closed || !PrepPhaseTimer.IsPrepOpen) return;
        if (opened || lockedOut || busy) return;
        if (buff == null || debuff == null) return;

        busy = true;
        player.SetInputEnabled(false);

        var puzzle = Instantiate(chosen, UIRoot.Instance.transform);
        activePuzzle = puzzle;

        puzzle.OnSolved += () =>
        {
            Debug.Log($"[{name}] Puzzle Solved");
            activePuzzle = null;
            busy = false;
            Claim();
            StartCoroutine(EnableNextFrame(player));
        };
        puzzle.OnFailed += () =>
        {
            Debug.Log($"[{name}] Puzzle Failed");
            activePuzzle = null;
            busy = false;
            StartCoroutine(EnableNextFrame(player));
            StartCoroutine(Lockout(lockoutSeconds));
            PuzzleFailed?.Invoke(lockoutSeconds);

        };
        puzzle.OnCancelled += () =>
        {
            Debug.Log($"[{name}] Puzzle Cancelled");
            activePuzzle = null;
            busy = false;
            StartCoroutine(EnableNextFrame(player));
        };

        puzzle.Begin(puzzleDifficulty);
    }

    //waits one frame so the key that closed the puzzle isn't read as a jump
    IEnumerator EnableNextFrame(PlayerRelicInteractor p)
    {
        yield return null;
        p.SetInputEnabled(true);
    }

    IEnumerator Lockout(float s)
    {
        lockedOut = true;
        yield return new WaitForSeconds(s);
        lockedOut = false;
    }
}