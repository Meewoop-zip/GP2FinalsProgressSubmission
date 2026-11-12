using System;
using System.Collections;
using UnityEngine;

// Drops a "breadcrumb" at the player's position on a timer and announces it.
public class PlayerChaseTrail : MonoBehaviour
{
    [Tooltip("Seconds between breadcrumbs.")]
    [SerializeField] private float recordInterval = 0.1f;
    [Tooltip("No breadcrumb is dropped if the player moved less than this since the last one.")]
    [SerializeField] private float minDistance = 0.05f;

    private WaitForSeconds wait;
    private Coroutine recordRoutine;
    private Vector2 lastPoint;

    public bool IsRecording => recordRoutine != null;

    // Observer pattern: bosses listen to this
    public event Action<Vector2> PointRecorded;

    void Awake()
    {
        wait = new WaitForSeconds(recordInterval);
    }

    public void StartRecording()
    {
        if (recordRoutine != null) return; // already recording (another boss started it)

        lastPoint = transform.position;
        PointRecorded?.Invoke(lastPoint); // first breadcrumb: where the player is right now
        recordRoutine = StartCoroutine(RecordRoutine());
    }

    public void StopRecording()
    {
        if (recordRoutine == null) return;

        StopCoroutine(recordRoutine);
        recordRoutine = null;
    }

    void OnDisable()
    {
        recordRoutine = null; // Unity stops coroutines when the object is disabled
    }

    private IEnumerator RecordRoutine()
    {
        while (true)
        {
            yield return wait;

            Vector2 current = transform.position;
            if (Vector2.Distance(current, lastPoint) < minDistance) continue;

            lastPoint = current;
            PointRecorded?.Invoke(current);
        }
    }
}