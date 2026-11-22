using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Left-click throws. Owns the player's daggers: ready, in the air, cooling down, or shattered.
[RequireComponent(typeof(AimPointer))]
public class DaggerThrower : MonoBehaviour
{
    // A small data class (POCO): one dagger and how long until it returns
    private class CooldownEntry
    {
        public Dagger Dagger;
        public float Remaining;

        public CooldownEntry(Dagger dagger, float remaining)
        {
            Dagger = dagger;
            Remaining = remaining;
        }
    }

    [Header("Input")]
    [SerializeField] private InputActionReference throwAction;
    [SerializeField] private InputActionReference hoverThrowAction;

    [Header("Daggers")]
    [SerializeField] private DaggerSettings settings;
    [SerializeField] private Dagger daggerPrefab;
    [SerializeField] private int maxDaggers = 3;

    [Tooltip("Daggers created at start. The most a relic can ever give you (base + bonus).")]
    [SerializeField] private int poolSize = 6;

    [Tooltip("Where daggers spawn. Leave empty to use the player's center.")]
    [SerializeField] private Transform throwOrigin;

    [Header("Optional")]
    [Tooltip("Stops throwing once the player is dead.")]
    [SerializeField] private PlayerHealth health;

    private readonly List<Dagger> ready = new List<Dagger>();
    private readonly List<Dagger> active = new List<Dagger>();
    private readonly List<CooldownEntry> cooling = new List<CooldownEntry>();
    private readonly List<Dagger> shattered = new List<Dagger>();
    private readonly List<Dagger> reserve = new List<Dagger>(); // daggers a relic has taken out of play
    private int totalPool;


    private AimPointer aim;

    public int AvailableDaggers => ready.Count;

    private int TargetTotal => Mathf.Clamp(maxDaggers + PlayerStats.MaxDaggerBonus, 1, Mathf.Max(1, totalPool));
    public int MaxDaggers => TargetTotal;
    public int ShatteredCount => shattered.Count;
    public int Capacity => TargetTotal - shattered.Count; // max minus permanently lost
    public IReadOnlyList<Dagger> ActiveDaggers => active; // read-only view: others can look, not change

    // Observer pattern: the ammo HUD, audio and the Style system listen to these
    public event Action<int, int> AmmoChanged; // ready, capacity
    public event Action Thrown;

    public event Action HoverThrown;
    public event Action DaggerRegenerated;
    public event Action DaggersRefilled; // an anchor recovery brought cooldown daggers back
    public event Action DaggerShattered;



    void Awake()
    {
        aim = GetComponent<AimPointer>();
        if (throwOrigin == null) throwOrigin = transform;

        if (throwAction == null) Debug.LogError("DaggerThrower: throwAction is not assigned.", this);
        if (hoverThrowAction == null) Debug.LogError("DaggerThrower: hoverThrowAction is not assigned.", this);
        if (settings == null) Debug.LogError("DaggerThrower: DaggerSettings is not assigned.", this);
        if (daggerPrefab == null) Debug.LogError("DaggerThrower: daggerPrefab is not assigned.", this);
        if (settings == null || daggerPrefab == null) return;

        BuildPool();
    }

    void OnEnable()
    {
        if (throwAction != null)
        {
            throwAction.action.Enable();
            throwAction.action.performed += OnThrowPerformed;
        }

        if (hoverThrowAction != null)
        {
            hoverThrowAction.action.Enable();
            hoverThrowAction.action.performed += OnHoverThrowPerformed;
        }

        PlayerStats.StatsChanged += OnStatsChanged;
        RefreshCapacity(); // picks up relics claimed while this component was switched off in prep
    }

    void OnDisable()
    {
        if (throwAction != null)
        {
            throwAction.action.performed -= OnThrowPerformed;
            throwAction.action.Disable();
        }

        if (hoverThrowAction != null)
        {
            hoverThrowAction.action.performed -= OnHoverThrowPerformed;
            hoverThrowAction.action.Disable();
        }

        PlayerStats.StatsChanged -= OnStatsChanged;
    }

    void Start()
    {
        NotifyAmmoChanged();
    }

    // Cooldown timers are counted down every frame
    void Update()
    {
        bool changed = false;

        for (int i = cooling.Count - 1; i >= 0; i--)
        {
            CooldownEntry entry = cooling[i];
            entry.Remaining -= Time.deltaTime;
            if (entry.Remaining > 0f) continue;

            ready.Add(entry.Dagger);
            cooling.RemoveAt(i);
            changed = true;
            DaggerRegenerated?.Invoke();
        }

        if (changed) NotifyAmmoChanged();
    }

    // Create every dagger once, hide it, and reuse it forever (object pooling)
    private void BuildPool()
    {
        Transform poolRoot = new GameObject("DaggerPool").transform; // not a child of the player
        totalPool = Mathf.Max(poolSize, maxDaggers);
        int inPlay = TargetTotal;

        for (int i = 0; i < totalPool; i++)
        {
            Dagger dagger = Instantiate(daggerPrefab, poolRoot);
            dagger.Initialize(settings);
            dagger.Retired += OnDaggerRetired;
            dagger.gameObject.SetActive(false);

            if (i < inPlay) ready.Add(dagger);
            else reserve.Add(dagger); // waits for a relic that adds daggers
        }
    }

    private void OnThrowPerformed(InputAction.CallbackContext context)
    {
        TryThrow(false);
    }

    private void OnHoverThrowPerformed(InputAction.CallbackContext context)
    {
        TryThrow(true);
    }

    private void TryThrow(bool hoverThrow)
    {
        if (health != null && health.IsDead) return;
        if (ready.Count == 0) return; // out of daggers

        Dagger dagger = ready[ready.Count - 1];
        ready.RemoveAt(ready.Count - 1);
        active.Add(dagger);

        Vector2 origin = throwOrigin.position;
        Vector2 direction = aim.DirectionFrom(origin);

        if (hoverThrow)
        {
            // Fly to the cursor, but never closer than the min or farther than the max
            float distance = Mathf.Clamp(Vector2.Distance(aim.WorldPoint, origin),
                                         settings.HoverThrowMinRange, settings.HoverThrowMaxRange);
            dagger.LaunchHover(origin, direction, distance);
            HoverThrown?.Invoke();
        }
        else
        {
            dagger.Launch(origin, direction);
        }

        Thrown?.Invoke();
        NotifyAmmoChanged();
    }

    private void OnDaggerRetired(Dagger dagger, DaggerOutcome outcome, float cooldown)
    {
        active.Remove(dagger);

        switch (outcome)
        {
            case DaggerOutcome.Recovered:
                ready.Add(dagger);
                RefillCooldowns(); // anchoring resets every dagger that was cooling down
                break;

            case DaggerOutcome.OnCooldown:
                cooling.Add(new CooldownEntry(dagger, cooldown));
                break;

            case DaggerOutcome.Shattered:
                shattered.Add(dagger); // gone until RestoreShatteredDaggers()
                DaggerShattered?.Invoke();
                break;
        }

        RefreshCapacity();
    }

    private void RefillCooldowns()
    {
        if (cooling.Count == 0) return;

        for (int i = 0; i < cooling.Count; i++)
        {
            ready.Add(cooling[i].Dagger);
        }

        cooling.Clear();
        DaggersRefilled?.Invoke();
    }

    // The extraction event will call this later. Death reloads the scene, which resets everything anyway.
    public void RestoreShatteredDaggers()
    {
        if (shattered.Count == 0) return;

        ready.AddRange(shattered);
        shattered.Clear();
        NotifyAmmoChanged();
    }

    private void OnStatsChanged()
    {
        RefreshCapacity();
    }

    // Moves daggers between play and reserve to match the relics. Daggers in the air are trimmed when they come back.
    private void RefreshCapacity()
    {
        int target = TargetTotal;
        int owned = ready.Count + active.Count + cooling.Count + shattered.Count;

        while (owned < target && reserve.Count > 0)
        {
            ready.Add(reserve[reserve.Count - 1]);
            reserve.RemoveAt(reserve.Count - 1);
            owned++;
        }

        while (owned > target)
        {
            if (ready.Count > 0)
            {
                reserve.Add(ready[ready.Count - 1]);
                ready.RemoveAt(ready.Count - 1);
            }
            else if (cooling.Count > 0)
            {
                reserve.Add(cooling[cooling.Count - 1].Dagger);
                cooling.RemoveAt(cooling.Count - 1);
            }
            else
            {
                break; // the rest are in the air
            }

            owned--;
        }

        NotifyAmmoChanged();
    }
    private void NotifyAmmoChanged()
    {
        Debug.Log($"Daggers: {ready.Count}/{Capacity} (shattered: {shattered.Count})"); // temporary, remove once the HUD exists
        AmmoChanged?.Invoke(ready.Count, Capacity);
    }
}