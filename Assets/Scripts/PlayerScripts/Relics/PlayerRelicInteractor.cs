using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerRelicInteractor : MonoBehaviour
{
    Rigidbody2D rb;
    PlayerMovement movement;
    PlayerDash dash;
    PlatformDrop drop;
    RelicVault nearbyVault;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        dash = GetComponent<PlayerDash>();
        drop = GetComponent<PlatformDrop>();
    }

    public bool CanInteract => !(dash && dash.IsDashing);

    //Called when a puzzle opens (false) and closes (true)
    public void SetInputEnabled(bool on)
    {
        Debug.Log("Movement enabled: " + on + ", Movement locked: " + !on);
        movement.SetMovementLocked(!on);
        if (drop) drop.enabled = on;
        if (!on) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        var v = c.GetComponent<RelicVault>();
        if (v) nearbyVault = v;
    }

    void OnTriggerExit2D(Collider2D c)
    {
        if (c.GetComponent<RelicVault>() == nearbyVault) nearbyVault = null;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !nearbyVault || !CanInteract) return;

        if (kb.eKey.wasPressedThisFrame)
            nearbyVault.Interact(this);
    }
}