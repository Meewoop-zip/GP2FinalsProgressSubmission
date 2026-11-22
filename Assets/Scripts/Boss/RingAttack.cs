using System.Collections;
using UnityEngine;

// A ring-shaped zone: the strip between an inner and an outer radius around the boss.
[System.Serializable]
public class RingBand
{
    public float innerRadius;
    public float outerRadius;

    public RingBand(float inner, float outer)
    {
        innerRadius = inner;
        outerRadius = outer;
    }
}

// The boss dashes in, then three bands fire from the outside in: A3, A2, A1.
public class RingAttack : BossAttack
{
    private enum BandState { Safe, Windup, LastWindup, Dangerous }

    [Header("Bands (order: A1 inner, A2 middle, A3 outer)")]
    [SerializeField]
    private RingBand[] bands =
    {
        new RingBand(1.5f, 3.5f),
        new RingBand(5f, 7.5f),
        new RingBand(9f, 12f)
    };
    [Tooltip("Smallest allowed gap between two bands, so there is always room to stand.")]
    [SerializeField] private float minGap = 1.5f;
    [SerializeField] private float minBandWidth = 0.5f;

    [Header("Dash In")]
    [SerializeField] private LineTelegraph telegraphPrefab;
    [SerializeField] private float dashInCueTime = 0.6f;
    [SerializeField] private float dashInSpeed = 26f;
    [SerializeField] private float telegraphWidth = 1f;

    [Header("Timing")]
    [Tooltip("All three bands show (harmless) this long before A3 fires.")]
    [SerializeField] private float windupTime = 1f;
    [Tooltip("Time from A3 firing to A2 firing.")]
    [SerializeField] private float a3ToA2 = 0.6f;
    [Tooltip("Time from A2 firing until A2 and A3 clear. A1 then starts its last windup.")]
    [SerializeField] private float a2ToClear = 0.6f;
    [Tooltip("Last windup of A1 after the outer bands clear. 0 = strictly simultaneous.")]
    [SerializeField] private float lastWindupDelay = 0.35f;
    [Tooltip("How long A1's blast stays dangerous.")]
    [SerializeField] private float finalBlastTime = 0.4f;

    [Header("Colors")]
    [SerializeField] private BandIndicator indicatorPrefab;
    [SerializeField] private Color windupColor = new Color(1f, 0.9f, 0.2f, 0.3f);
    [SerializeField] private Color lastWindupColor = new Color(1f, 0.55f, 0.1f, 0.5f);
    [SerializeField] private Color dangerColor = new Color(1f, 0.1f, 0.1f, 0.6f);

    private const int BandCount = 3;

    private readonly BandIndicator[] indicators = new BandIndicator[BandCount];
    private readonly BandState[] states = new BandState[BandCount];
    private readonly float[] inner = new float[BandCount];
    private readonly float[] outer = new float[BandCount];

    private LineTelegraph telegraph;
    private WaitForSeconds dashInCueWait;
    private bool isReady;

    protected override void OnInitialized()
    {
        if (telegraphPrefab == null) Debug.LogError("RingAttack: telegraphPrefab is not assigned.", this);
        if (indicatorPrefab == null) Debug.LogError("RingAttack: indicatorPrefab is not assigned.", this);
        if (bands == null || bands.Length != BandCount) Debug.LogError("RingAttack: needs exactly 3 bands.", this);
        if (telegraphPrefab == null || indicatorPrefab == null || bands == null || bands.Length != BandCount) return;

        BuildRadii();

        telegraph = Instantiate(telegraphPrefab);
        dashInCueWait = new WaitForSeconds(dashInCueTime);

        for (int i = 0; i < BandCount; i++)
        {
            indicators[i] = Instantiate(indicatorPrefab); // not parented: the boss is scaled, which would stretch the rings
        }

        isReady = true;
    }

    // Copies the radii and pushes bands outward if the gap or width is too small
    private void BuildRadii()
    {
        bool adjusted = false;

        for (int i = 0; i < BandCount; i++)
        {
            float innerRadius = Mathf.Max(0f, bands[i].innerRadius);
            float outerRadius = Mathf.Max(innerRadius + minBandWidth, bands[i].outerRadius);

            if (i > 0 && innerRadius < outer[i - 1] + minGap)
            {
                float width = outerRadius - innerRadius;
                innerRadius = outer[i - 1] + minGap;
                outerRadius = innerRadius + width;
                adjusted = true;
            }

            inner[i] = innerRadius;
            outer[i] = outerRadius;
        }

        if (adjusted)
            Debug.LogWarning("RingAttack: bands were pushed outward to keep the minimum gap.", this);
    }

    public override IEnumerator Perform()
    {
        if (!isReady) yield break;

        // 1) Dash in so the player ends up at the middle of the A2 band, enclosed by A3
        Vector2 start = BossPosition;
        Vector2 direction = DirectionToPlayer(start);
        float landingDistance = (inner[1] + outer[1]) * 0.5f;
        Vector2 destination = PlayerPosition - direction * landingDistance;

        telegraph.Show(start, destination, telegraphWidth, windupColor);
        yield return dashInCueWait;
        telegraph.Hide();

        yield return DashTo(destination, dashInSpeed, 0f); // harmless: only the blasts hurt

        // 2) Put the rings on the boss and show all three as a harmless cue
        for (int i = 0; i < BandCount; i++)
        {
            indicators[i].transform.position = new Vector3(boss.position.x, boss.position.y, boss.position.z);
            SetBand(i, BandState.Windup);
        }
        yield return WaitAndCheck(windupTime);

        // 3) A3 fires
        SetBand(2, BandState.Dangerous);
        yield return WaitAndCheck(a3ToA2);

        // 4) A2 fires, A3 is still dangerous
        SetBand(1, BandState.Dangerous);
        yield return WaitAndCheck(a2ToClear);

        // 5) A2 and A3 clear. A1 starts its last windup.
        SetBand(1, BandState.Safe);
        SetBand(2, BandState.Safe);
        SetBand(0, BandState.LastWindup);
        yield return WaitAndCheck(lastWindupDelay);

        // 6) A1 fires
        SetBand(0, BandState.Dangerous);
        yield return WaitAndCheck(finalBlastTime);
        SetBand(0, BandState.Safe);
    }

    // Waits, checking every frame whether a dangerous band is touching the player
    private IEnumerator WaitAndCheck(float seconds)
    {
        float end = Time.time + seconds;

        while (Time.time < end)
        {
            CheckBands();
            yield return null;
        }
    }

    private void CheckBands()
    {
        float distance = Vector2.Distance(BossPosition, PlayerPosition);

        for (int i = 0; i < BandCount; i++)
        {
            if (states[i] == BandState.Dangerous && distance >= inner[i] && distance <= outer[i])
                DamagePlayer(); // the player's invulnerability stops repeat hits
        }
    }

    private void SetBand(int index, BandState state)
    {
        states[index] = state;

        switch (state)
        {
            case BandState.Safe:
                indicators[index].Hide();
                break;
            case BandState.Windup:
                indicators[index].Show(inner[index], outer[index], windupColor);
                break;
            case BandState.LastWindup:
                indicators[index].Show(inner[index], outer[index], lastWindupColor);
                break;
            case BandState.Dangerous:
                indicators[index].Show(inner[index], outer[index], dangerColor);
                break;
        }
    }

    public override void Cancel()
    {
        if (!isReady) return;

        telegraph.Hide();
        for (int i = 0; i < BandCount; i++) SetBand(i, BandState.Safe);
    }
}