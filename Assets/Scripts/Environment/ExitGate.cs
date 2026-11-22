using UnityEngine;

// The extraction point. Touching it ends the hunt.
[RequireComponent(typeof(Collider2D))]
public class ExitGate : MonoBehaviour
{
    [SerializeField] private PhaseController phaseController;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;

        phaseController = PhaseController.Instance;

        if (phaseController == null)
            Debug.LogError("ExitGate: phaseController is not assigned.", this);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (phaseController == null) return;

        if (other.TryGetComponent(out PlayerMovement player))
        {
            phaseController.CompleteRun(); // ignored unless the hunt is running
        }
    }
}