using System;
using UnityEngine;

// Day score, banked score and the day number.
// The banked score and the day are static, so they survive the scene reload between days.
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    // Simple persistence: static data survives scene reloads
    private static int currentDay = 1;
    private static int bankedScore;

    [Header("Minimum to leave")]
    [Tooltip("Day's earnings needed to open the gate, for day 1, 2, 3... The last value is used for later days. Waived at dawn.")]
    [SerializeField] private int[] minimumScores = { 100, 150, 220, 300 };

    [Header("Score multiplier")]
    [Tooltip("Everyone earns at this rate. Debuffs add to it, so relics are how you earn faster.")]
    [SerializeField] private float baseMultiplier = 0.5f;

   

    private int dayScore;
    private GameManager gameManager;

    public float CurrentMultiplier => baseMultiplier + RelicInventory.DebuffBonus; // the HUD can show this
    public int DayScore => dayScore;
    public int BankedScore => bankedScore;
    public int CurrentDay => currentDay;
    public int TotalScore => bankedScore + dayScore; // the leaderboard number

    public int MinimumToLeave
    {
        get
        {
            if (minimumScores == null || minimumScores.Length == 0) return 0;
            return minimumScores[Mathf.Clamp(currentDay - 1, 0, minimumScores.Length - 1)];
        }
    }

    // True once the day's earnings reach the minimum, or at dawn when the gate must always work
    public bool CanExtract
    {
        get
        {
            bool dawn = DayClock.Instance != null && DayClock.Instance.IsDawn;
            return dawn || dayScore >= MinimumToLeave;
        }
    }

    // Observer pattern: the HUD, the NPC and the leaderboard listen to these
    public event Action<int, int> ScoreChanged;             // day score, banked score
    public event Action<int, int, int> ExtractionScored;    // earned, toll paid, kept

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        dayScore = 0; // a new day starts at zero. The banked score stays.
    }

    void Start()
    {
        gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.RunEnded += OnPlayerDied;

        ScoreChanged?.Invoke(dayScore, bankedScore);
    }

    void OnDisable()
    {
        if (gameManager != null) gameManager.RunEnded -= OnPlayerDied;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [ContextMenu("Add 1000 Score")]
    public void AddTestScore() => AddScore(1000);
    private float scoreRemainder; // the fraction that has not become a whole point yet

    public void AddScore(float amount)
    {
        if (amount <= 0f) return;

        scoreRemainder += amount * RelicInventory.ScoreMultiplier;
        int whole = Mathf.FloorToInt(scoreRemainder);
        if (whole <= 0) return;

        scoreRemainder -= whole;
        dayScore += whole;
        ScoreChanged?.Invoke(dayScore, bankedScore);
    }

    // Called by PhaseController when the player extracts. Takes the toll from TODAY's earnings only.
    public void Extract()
    {
        float tollPercent = DayClock.Instance != null ? DayClock.Instance.CurrentTollPercent : 0f;
        int toll = Mathf.RoundToInt(dayScore * tollPercent);
        int kept = dayScore - toll;

        bankedScore += kept;
        Debug.Log($"Extracted on day {currentDay}: earned {dayScore}, toll {toll}, kept {kept}, banked {bankedScore}"); // temporary
        ExtractionScored?.Invoke(dayScore, toll, kept);

        currentDay++;
        dayScore = 0;
        ScoreChanged?.Invoke(dayScore, bankedScore);
    }

    // The NPC spends banked score to cleanse a debuff. This lowers rank, as designed.
    public bool SpendBanked(int cost)
    {
        if (cost <= 0 || cost > bankedScore) return false;

        bankedScore -= cost;
        ScoreChanged?.Invoke(dayScore, bankedScore);
        return true;
    }

    // Death: back to day 1. The leaderboard entry will be saved here later.
    private void OnPlayerDied()
    {
        Debug.Log($"Run over. Final score: {TotalScore}, reached day {currentDay}"); // temporary
        currentDay = 1;
        bankedScore = 0;
        dayScore = 0;
        RelicInventory.Clear(); // a new run starts with no relics
    }
}