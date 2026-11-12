using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Singleton that runs the flow of a run. For now: death, then restart.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerDash playerDash;
    [SerializeField] private BossChaser[] bosses;

    [Header("Restart")]
    [SerializeField] private float restartDelay = 2f;

    private Rigidbody2D playerBody;
    private bool isRunOver;

    public bool IsRunOver => isRunOver;

    // Observer pattern: the death screen and audio can listen to this later
    public event Action RunEnded;

    void Awake()
    {
        // Singleton: only one GameManager may exist
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerHealth == null) Debug.LogError("GameManager: playerHealth is not assigned.", this);
        if (playerMovement == null) Debug.LogError("GameManager: playerMovement is not assigned.", this);
        if (playerDash == null) Debug.LogError("GameManager: playerDash is not assigned.", this);

        if (playerMovement != null) playerBody = playerMovement.GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        if (playerHealth != null) playerHealth.Died += OnPlayerDied;
    }

    void OnDisable()
    {
        if (playerHealth != null) playerHealth.Died -= OnPlayerDied;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnPlayerDied()
    {
        if (isRunOver) return;
        isRunOver = true;

        FreezePlayer();

        if (bosses != null)
        {
            foreach (BossChaser boss in bosses)
            {
                if (boss != null) boss.StopChase();
            }
        }

        RunEnded?.Invoke();
        StartCoroutine(RestartRoutine());
    }

    // A pause-menu Restart button can call this later
    public void RestartRun()
    {
        StopAllCoroutines();
        StartCoroutine(RestartRoutine());
    }

    private void FreezePlayer()
    {
        // Cancel the dash FIRST, because ending a dash unlocks movement again
        if (playerDash != null) playerDash.CancelDash();
        if (playerMovement != null) playerMovement.SetMovementLocked(true);

        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.simulated = false;
        }
    }

    private IEnumerator RestartRoutine()
    {
        yield return new WaitForSeconds(restartDelay);

        Time.timeScale = 1f; // in case a pause menu left the game paused
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}