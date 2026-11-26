using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the player's daggers and health. Put it on any object inside the Canvas (e.g. an empty "HUD" child of MainCanvas).
// Daggers: one icon per dagger, in the order Ready, Active (in the air or stuck), Cooldown, Shattered.
// Health: one heart per max health, full or empty.
// Icons are created at runtime, so you only drag sprites into the Inspector. No prefabs needed.
public class PlayerHUD : MonoBehaviour
{
    // A sprite plus a tint. If the sprite is empty, the Ready/Full sprite is reused and only the tint differs.
    [Serializable]
    public class SlotLook
    {
        public Sprite sprite;
        public Color color = Color.white;

        public SlotLook() { }
        public SlotLook(Color color) { this.color = color; }
    }

    [Header("Sources")]
    [SerializeField] private DaggerThrower daggerThrower;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Daggers")]
    [Tooltip("Empty RectTransform in the Canvas. Dagger icons are created inside it.")]
    [SerializeField] private RectTransform daggerContainer;
    [SerializeField] private Vector2 daggerIconSize = new Vector2(48f, 48f);
    [SerializeField] private float daggerSpacing = 8f;
    [Tooltip("In the quiver, ready to throw.")]
    [SerializeField] private SlotLook readyLook = new SlotLook(Color.white);
    [Tooltip("Thrown and still out in the world (flying, hovering, stuck in a wall, falling).")]
    [SerializeField] private SlotLook activeLook = new SlotLook(new Color(1f, 0.85f, 0.3f));
    [Tooltip("Regenerating after a timeout or mid-air grapple.")]
    [SerializeField] private SlotLook cooldownLook = new SlotLook(new Color(0.5f, 0.5f, 0.5f, 0.8f));
    [Tooltip("Lost until the next extraction.")]
    [SerializeField] private SlotLook shatteredLook = new SlotLook(new Color(0.9f, 0.25f, 0.25f, 0.8f));

    [Header("Dagger Counts (optional)")]
    [SerializeField] private TMP_Text readyText;
    [SerializeField] private TMP_Text activeText;
    [SerializeField] private TMP_Text cooldownText;
    [SerializeField] private TMP_Text shatteredText;

    [Header("Health")]
    [Tooltip("Empty RectTransform in the Canvas. Hearts are created inside it.")]
    [SerializeField] private RectTransform heartContainer;
    [SerializeField] private Vector2 heartSize = new Vector2(48f, 48f);
    [SerializeField] private float heartSpacing = 6f;
    [SerializeField] private SlotLook fullHeartLook = new SlotLook(Color.white);
    [SerializeField] private SlotLook emptyHeartLook = new SlotLook(new Color(0.3f, 0.3f, 0.3f, 0.8f));
    [Tooltip("Optional, shows for example 2/3.")]
    [SerializeField] private TMP_Text healthText;

    private readonly List<Image> daggerSlots = new List<Image>();
    private readonly List<Image> heartSlots = new List<Image>();

    void Awake()
    {
        if (daggerThrower == null) Debug.LogWarning("PlayerHUD: daggerThrower is not assigned, the dagger HUD will stay empty.", this);
        if (playerHealth == null) Debug.LogWarning("PlayerHUD: playerHealth is not assigned, the health HUD will stay empty.", this);

        PrepareRow(daggerContainer, daggerSpacing);
        PrepareRow(heartContainer, heartSpacing);
    }

    void OnEnable()
    {
        // Observer pattern: both sources fire an event after every change
        if (daggerThrower != null) daggerThrower.AmmoChanged += OnAmmoChanged;
        if (playerHealth != null) playerHealth.HealthChanged += OnHealthChanged;
    }

    void OnDisable()
    {
        if (daggerThrower != null) daggerThrower.AmmoChanged -= OnAmmoChanged;
        if (playerHealth != null) playerHealth.HealthChanged -= OnHealthChanged;
    }

    void Start()
    {
        // Draw once from the current values, in case an event fired before this HUD was listening
        RefreshDaggers();
        if (playerHealth != null) RefreshHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }

    private void OnAmmoChanged(int ready, int capacity)
    {
        RefreshDaggers();
    }

    private void OnHealthChanged(int current, int max)
    {
        RefreshHealth(current, max);
    }

    // ---------- Daggers ----------

    private void RefreshDaggers()
    {
        if (daggerThrower == null || daggerContainer == null) return;

        int ready = daggerThrower.AvailableDaggers;
        int active = daggerThrower.ActiveDaggers.Count;
        int shattered = daggerThrower.ShatteredCount;
        // The thrower does not expose the cooldown list, but every dagger it owns is in exactly one group
        int cooling = Mathf.Max(0, daggerThrower.MaxDaggers - ready - active - shattered);

        int total = ready + active + cooling + shattered;
        EnsureSlots(daggerSlots, daggerContainer, daggerIconSize, daggerSpacing, "DaggerIcon", total);


        int index = 0;
        index = Fill(daggerSlots, index, ready, readyLook, readyLook);
        index = Fill(daggerSlots, index, active, activeLook, readyLook);
        index = Fill(daggerSlots, index, cooling, cooldownLook, readyLook);
        Fill(daggerSlots, index, shattered, shatteredLook, readyLook);

        if (readyText != null) readyText.text = ready.ToString();
        if (activeText != null) activeText.text = active.ToString();
        if (cooldownText != null) cooldownText.text = cooling.ToString();
        if (shatteredText != null) shatteredText.text = shattered.ToString();
    }

    // ---------- Health ----------

    private void RefreshHealth(int current, int max)
    {
        if (heartContainer != null)
        {
            EnsureSlots(heartSlots, heartContainer, heartSize, heartSpacing, "Heart", max);

            int index = 0;
            index = Fill(heartSlots, index, Mathf.Clamp(current, 0, max), fullHeartLook, fullHeartLook);
            Fill(heartSlots, index, Mathf.Max(0, max - current), emptyHeartLook, fullHeartLook);
        }

        if (healthText != null) healthText.text = current + "/" + max;
    }

    // ---------- Helpers ----------

    // Gives the container a horizontal row layout so the icons line up by themselves
    private static void PrepareRow(RectTransform container, float spacing)
    {
        if (container == null) return;

        // A layout group or fitter would fight with the positions set in EnsureSlots
        LayoutGroup layout = container.GetComponent<LayoutGroup>();
        if (layout != null) layout.enabled = false;

        ContentSizeFitter fitter = container.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
    }

   private static void EnsureSlots(List<Image> slots, RectTransform container, Vector2 size, float spacing, string slotName, int count)
{
    while (slots.Count < count)
    {
        GameObject go = new GameObject(slotName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(container, false);

        Image image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        slots.Add(image);
    }

    for (int i = 0; i < slots.Count; i++)
    {
        slots[i].gameObject.SetActive(i < count);

        RectTransform rt = (RectTransform)slots[i].transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f); // right edge, vertically centered
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = new Vector2(-i * (size.x + spacing), 0f);
    }
}

    // Styles `amount` icons starting at `start`. Returns the next free index.
    private static int Fill(List<Image> slots, int start, int amount, SlotLook look, SlotLook fallback)
    {
        for (int i = 0; i < amount && start + i < slots.Count; i++)
        {
            Image image = slots[start + i];
            image.sprite = look.sprite != null ? look.sprite : fallback.sprite;
            image.color = look.color;
        }

        return start + amount;
    }
}