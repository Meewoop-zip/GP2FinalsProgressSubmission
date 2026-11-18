using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RelicVault : MonoBehaviour
{
    static readonly List<RelicVault> All = new List<RelicVault>();

    [SerializeField] RelicData relic;
    [SerializeField] RelicPuzzle[] puzzlePool;
    [SerializeField] bool randomPuzzle = true;

    [Header("Closed look")]
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Color closedColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    RelicPuzzle chosen;
    RelicPuzzle activePuzzle;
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
        if (sprite) openColor = sprite.color;

        int i = PuzzleBag.Next(puzzlePool.Length);
        chosen = puzzlePool[i];
        Debug.Log($"[{name}] assigned puzzle: {chosen.name}");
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

    public void Interact(PlayerRelicInteractor player)
    {
        if (closed || !PrepPhaseTimer.IsPrepOpen) return;
        if (opened || lockedOut || busy) return;

        busy = true;
        player.SetInputEnabled(false);

        var puzzle = Instantiate(chosen, UIRoot.Instance.transform);
        activePuzzle = puzzle;

        puzzle.OnSolved += () =>
        {
            Debug.Log($"[{name}] Puzzle Solved");
            activePuzzle = null;
            opened = true;
            busy = false;
            RelicInventory.Add(relic);
            StartCoroutine(EnableNextFrame(player));

            //all relics collected: ends the prep phase early and starts the boss chase
            if (AllOpened() && PrepPhaseTimer.Instance != null)
                PrepPhaseTimer.Instance.EndPrep(PrepEndReason.AllRelicsCollected);
        };
        puzzle.OnFailed += () =>
        {
            Debug.Log($"[{name}] Puzzle Failed");
            activePuzzle = null;
            busy = false;
            StartCoroutine(EnableNextFrame(player));
            StartCoroutine(Lockout(2f));
        };
        puzzle.OnCancelled += () =>
        {
            Debug.Log($"[{name}] Puzzle Cancelled");
            activePuzzle = null;
            busy = false;
            StartCoroutine(EnableNextFrame(player));
        };

        puzzle.Begin(relic.puzzleDifficulty);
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