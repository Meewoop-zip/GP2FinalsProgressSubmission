using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Follows the player's breadcrumbs and fires an event when it touches the player.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class BossChaser : MonoBehaviour
{
    [SerializeField] private BossSettings settings;
    [SerializeField] private PlayerChaseTrail trail;

    private readonly List<Vector2> path = new List<Vector2>();

    private bool isChasing;
    private bool isMoving;
    private float chaseTime;

    public bool IsChasing => isChasing;
    public float CurrentSpeed { get; private set; }

    // Observer pattern: health/death, audio, and UI can listen to these later
    public event Action ChaseStarted;
    public event Action CaughtPlayer;

    private bool isStunned;
    private Coroutine stunRoutine;
    private WaitForSeconds stunWait;

    public bool IsStunned => isStunned;

    public event Action Stunned;
    public event Action StunEnded;

    void Awake()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic; // moved by code, not by physics
        GetComponent<Collider2D>().isTrigger = true; // touches the player without pushing them

        rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // keeps the touch check running while the boss is stunned

        if (settings != null) stunWait = new WaitForSeconds(settings.StunDuration);

        if (settings == null) Debug.LogError("BossChaser: BossSettings is not assigned.", this);
        if (trail == null) Debug.LogError("BossChaser: PlayerTrail is not assigned.", this);
    }

    void OnDisable()
    {
        if (trail != null) trail.PointRecorded -= OnPointRecorded;
    }

    [ContextMenu("Start Chase")]
    public void StartChase()
    {
        if (settings == null || trail == null || isChasing) return;

        path.Clear();
        chaseTime = 0f;
        CurrentSpeed = settings.BaseSpeed;
        isChasing = true;
        isMoving = false;
        isStunned = false; 
        stunRoutine = null;

        trail.PointRecorded += OnPointRecorded;
        trail.StartRecording();
        StartCoroutine(BeginMovingAfterDelay());

        ChaseStarted?.Invoke();
    }

    [ContextMenu("Stop Chase")]
    public void StopChase()
    {
        isChasing = false;
        isMoving = false;
        StopAllCoroutines();
        isStunned = false; 
        stunRoutine = null;

        if (trail != null) trail.PointRecorded -= OnPointRecorded;
    }

    // The player's head start
    private IEnumerator BeginMovingAfterDelay()
    {
        yield return new WaitForSeconds(settings.StartDelay);
        isMoving = true;
    }

    private void OnPointRecorded(Vector2 point)
    {
        path.Add(point);
    }

    void Update()
    {
        if (!isMoving || isStunned) return;

        chaseTime += Time.deltaTime;
        CurrentSpeed = Mathf.Min(settings.BaseSpeed + settings.SpeedGainPerSecond * chaseTime, settings.MaxSpeed);

        float step = CurrentSpeed * Time.deltaTime;

        // Walk toward the oldest breadcrumb, then remove it once reached
        while (step > 0f && path.Count > 0)
        {
            Vector2 position = transform.position;
            Vector2 target = path[0];
            float distance = Vector2.Distance(position, target);

            if (distance <= step)
            {
                transform.position = target;
                step -= distance;
                path.RemoveAt(0);
            }
            else
            {
                transform.position = Vector2.MoveTowards(position, target, step);
                step = 0f;
            }
        }
    }

    // Called by the Shatter-Catch. The boss stops chasing, and is harmless, for the stun duration.
    public void Stun()
    {
        if (!isChasing || settings == null) return;

        if (stunRoutine != null) StopCoroutine(stunRoutine);
        stunRoutine = StartCoroutine(StunRoutine());
    }

    private IEnumerator StunRoutine()
    {
        isStunned = true;
        Stunned?.Invoke();

        yield return stunWait;

        isStunned = false;
        stunRoutine = null;
        StunEnded?.Invoke();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!isChasing || isStunned) return;

        if (other.TryGetComponent(out PlayerMovement player))
        {
            CaughtPlayer?.Invoke();
        }
    }

    // Select the boss in the Scene view to see the breadcrumbs it still has to follow
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < path.Count; i++)
        {
            Gizmos.DrawSphere(path[i], 0.08f);
        }
    }
}
