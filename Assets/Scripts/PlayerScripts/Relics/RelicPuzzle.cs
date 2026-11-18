using System;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class RelicPuzzle : MonoBehaviour
{
    public event Action OnSolved;
    public event Action OnFailed;
    public event Action OnCancelled;

    public abstract void Begin(int difficulty);

    protected void Solve() {OnSolved?.Invoke(); Close();}
    protected void Fail() {OnFailed?.Invoke(); Close();}
    public void Cancel() {OnCancelled?.Invoke(); Close();}

    protected bool CheckCancel()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return false;
        Cancel();
        return true;
    }

    protected virtual void Close() => Destroy(gameObject);
}