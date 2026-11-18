using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RingAlignPuzzle : RelicPuzzle
{
    [SerializeField] RectTransform[] rings; //outermost ring spins first
    [SerializeField] TMP_Text prompt;

    [Header("Spin")]
    [Tooltip("How many degrees per second it spins at difficulty 1 and at difficulty 5.")]
    [SerializeField] Vector2 spinSpeedRange = new Vector2(100f, 180f);
    [Tooltip("How fast the next ring speeds up compared to the previous, completed, one.")]
    [SerializeField] float speedUpPerRing = 1.5f;
    [Tooltip("Delay before the rings start to spin.")]
    [SerializeField] float startDelay = 0.5f;

    [Header("Alignment")]
    [Tooltip("How many degrees off still counts as aligned at difficulty 1 and at difficulty 5.")]
    [SerializeField] Vector2 toleranceRange = new Vector2(20f, 12f);

    [Header("Colors")]
    [SerializeField] Color activeColor = Color.yellow;
    [SerializeField] Color idleColor = Color.gray;
    [SerializeField] Color lockedColor = Color.green;

    float[] angles;
    float[] directions;
    float baseSpeed, tolerance, delayTimer;
    int ringCount, current;
    bool active;

    public override void Begin(int difficulty)
    {
        for (int i = 0; i < rings.Length; i++)
        {
            if (rings[i] == null)
            {
                Debug.LogError($"RingAlignPuzzle: Rings[{i}] is not assigned or was destroyed. Reassign it on the prefab.", this);
                Cancel();
                return;
            }
        }

        ringCount = Mathf.Clamp(2 + difficulty / 3, 2, rings.Length);

        float t = Mathf.Clamp01(difficulty / 5f);
        baseSpeed = Mathf.Lerp(spinSpeedRange.x, spinSpeedRange.y, t);
        tolerance = Mathf.Lerp(toleranceRange.x, toleranceRange.y, t);

        angles = new float[rings.Length];
        directions = new float[rings.Length];

        for (int i = 0; i < rings.Length; i++)
        {
            rings[i].gameObject.SetActive(i < ringCount);
            angles[i] = Random.Range(60f, 300f); //rings never start aligned to the pointer
            directions[i] = (i % 2 == 0) ? 1f : -1f; //the spin of each ring alternates its direction
            rings[i].localEulerAngles = new Vector3(0f, 0f, angles[i]);
            Tint(i, idleColor);
        }

        current = 0;
        Tint(current, activeColor);
        delayTimer = startDelay;
        if (prompt) prompt.text = "Align the rings to the pointer. Press SPACE to lock a ring.";
        active = true;
    }

    void Update()
    {
        if (CheckCancel() || !active) return;

        //short delay so the puzzle doesn't start spinning the instant it appears
        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            return;
        }

        //so the active ring spins by itself
        float speed = baseSpeed * Mathf.Pow(speedUpPerRing, current);
        angles[current] += directions[current] * speed * Time.deltaTime;
        rings[current].localEulerAngles = new Vector3(0f, 0f, angles[current]);

        var kb = Keyboard.current;
        if (kb == null || !kb.spaceKey.wasPressedThisFrame) return;

        float off = Mathf.Abs(Mathf.DeltaAngle(angles[current], 0f));
        if (off <= tolerance)
        {
            Tint(current, lockedColor);
            current++;

            if (current >= ringCount) { active = false; Solve(); }
            else Tint(current, activeColor);
        }
        else
        {
            active = false;
            Fail();
        }
    }

    void Tint(int i, Color c)
    {
        var img = rings[i].GetComponent<Image>();
        if (img) img.color = c;
    }
}