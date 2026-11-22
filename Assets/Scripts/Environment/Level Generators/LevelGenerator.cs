using System;
using System.Collections.Generic;
using UnityEngine;

// Streams hand-built chunks: spawns ahead of the player, removes chunks far behind.
public class LevelGenerator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [Tooltip("Where the first chunk's Entry connects: the right edge of the prep room, on the floor line.")]
    [SerializeField] private Transform startPoint;

    [Header("Chunks (assign the prefabs)")]
    [SerializeField] private LevelChunk[] normalChunks;
    [SerializeField] private LevelChunk[] exitChunks;

    [Header("Streaming")]
    [Tooltip("Keeps spawning until the last chunk's exit is this far ahead of the player.")]
    [SerializeField] private float spawnAhead = 60f;
    [Tooltip("A chunk is removed once its exit is this far behind the player. Keep it larger than the barrier distance.")]
    [SerializeField] private float despawnBehind = 45f;

    [Header("Exits")]
    [SerializeField, Min(1)] private int minNormalBetweenExits = 4;
    [SerializeField, Min(1)] private int maxNormalBetweenExits = 6;
    [Tooltip("During dawn, an exit chunk appears after this many normal chunks.")]
    [SerializeField, Min(0)] private int dawnExitInterval = 1;

    private readonly List<LevelChunk> active = new List<LevelChunk>();
    private readonly List<LevelChunk> bag = new List<LevelChunk>();

    private Transform chunkRoot;
    private Vector3 nextEntry;
    private LevelChunk lastNormal;
    private int normalsSinceExit;
    private int normalsUntilExit;
    private bool forceExit;
    private DayClock clock;

    // Observer pattern: hazard randomizers, audio or the Style system can listen
    public event Action<LevelChunk> ChunkSpawned;

    void Awake()
    {
        if (player == null) Debug.LogError("LevelGenerator: player is not assigned.", this);
        if (startPoint == null) Debug.LogError("LevelGenerator: startPoint is not assigned.", this);
        if (normalChunks == null || normalChunks.Length == 0) Debug.LogError("LevelGenerator: no normal chunks assigned.", this);
        if (exitChunks == null || exitChunks.Length == 0) Debug.LogWarning("LevelGenerator: no exit chunks assigned, the level will have no exits.", this);

        chunkRoot = new GameObject("GeneratedChunks").transform; // keeps the Hierarchy tidy
        if (startPoint != null) nextEntry = startPoint.position;

        normalsUntilExit = RollExitGap();
    }

    void Start()
    {
        // Subscribed here because DayClock.Instance is set in its own Awake
        clock = DayClock.Instance;
        if (clock != null) clock.StageChanged += OnStageChanged;
    }

    void OnDisable()
    {
        if (clock != null) clock.StageChanged -= OnStageChanged;
    }

    void Update()
    {
        if (player == null || startPoint == null) return;

        // The cap stops an endless loop if a chunk is broken
        int safety = 0;
        while (NeedMoreAhead() && safety < 20)
        {
            safety++;
            if (!SpawnNext()) break;
        }

        RemoveOldChunks();
    }

    private bool NeedMoreAhead()
    {
        if (active.Count == 0) return true;

        LevelChunk last = active[active.Count - 1];
        return last.ExitPoint.position.x < player.position.x + spawnAhead;
    }

    private void OnStageChanged(DayStage stage)
    {
        // Dawn is the deadline: make sure an exit is coming up
        if (stage == DayStage.Dawn) forceExit = true;
    }

    private bool SpawnNext()
    {
        LevelChunk prefab = ChooseNext();
        if (prefab == null) return false;

        LevelChunk chunk = Instantiate(prefab, chunkRoot);
        chunk.transform.position += nextEntry - chunk.EntryPoint.position; // Entry lands on the previous Exit
        nextEntry = chunk.ExitPoint.position;

        active.Add(chunk);
        ChunkSpawned?.Invoke(chunk);
        return true;
    }

    private LevelChunk ChooseNext()
    {
        bool dawn = clock != null && clock.IsDawn;
        bool wantExit = forceExit || normalsSinceExit >= normalsUntilExit;

        if (wantExit)
        {
            LevelChunk exit = PickExit();
            if (exit != null)
            {
                normalsSinceExit = 0;
                normalsUntilExit = dawn ? dawnExitInterval : RollExitGap();
                forceExit = false;
                return exit;
            }
        }

        normalsSinceExit++;
        return DrawNormal();
    }

    private int RollExitGap()
    {
        int max = Mathf.Max(minNormalBetweenExits, maxNormalBetweenExits);
        return UnityEngine.Random.Range(minNormalBetweenExits, max + 1);
    }

    private int CurrentDay => ScoreManager.Instance != null ? ScoreManager.Instance.CurrentDay : 1;

    private LevelChunk PickExit()
    {
        if (exitChunks == null || exitChunks.Length == 0) return null;

        List<LevelChunk> options = new List<LevelChunk>();
        for (int i = 0; i < exitChunks.Length; i++)
        {
            if (exitChunks[i] != null && exitChunks[i].UnlockDay <= CurrentDay) options.Add(exitChunks[i]);
        }

        if (options.Count == 0) return exitChunks[0];
        return options[UnityEngine.Random.Range(0, options.Count)];
    }

    // Shuffled bag: every unlocked chunk is used once before any repeats
    private LevelChunk DrawNormal()
    {
        if (bag.Count == 0) RefillBag();
        if (bag.Count == 0) return null;

        LevelChunk next = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        lastNormal = next;
        return next;
    }

    private void RefillBag()
    {
        for (int i = 0; i < normalChunks.Length; i++)
        {
            LevelChunk c = normalChunks[i];
            if (c != null && c.UnlockDay <= CurrentDay) bag.Add(c);
        }

        if (bag.Count == 0)
            Debug.LogWarning("LevelGenerator: no normal chunk is unlocked for this day.", this);

        // Fisher-Yates shuffle
        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            LevelChunk temp = bag[i];
            bag[i] = bag[j];
            bag[j] = temp;
        }

        // Never start a new bag with the chunk that just ran
        if (bag.Count > 1 && bag[bag.Count - 1] == lastNormal)
        {
            LevelChunk temp = bag[bag.Count - 1];
            bag[bag.Count - 1] = bag[0];
            bag[0] = temp;
        }
    }

    private void RemoveOldChunks()
    {
        while (active.Count > 1 && active[0].ExitPoint.position.x < player.position.x - despawnBehind)
        {
            Destroy(active[0].gameObject);
            active.RemoveAt(0);
        }
    }
}