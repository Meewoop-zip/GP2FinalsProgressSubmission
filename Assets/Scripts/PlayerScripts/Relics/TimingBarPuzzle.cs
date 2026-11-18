using UnityEngine;
using UnityEngine.InputSystem;

public class TimingBarPuzzle : RelicPuzzle
{
    [SerializeField] RectTransform needle, greenZone, bar;

    float speed, t, dir = 1f;
    bool active;

    public override void Begin(int difficulty)
    {
        speed = 1.2f + difficulty * 0.4f;

        float width = Mathf.Lerp(0.30f, 0.10f, difficulty / 5f);
        greenZone.sizeDelta = new Vector2(bar.rect.width * width, greenZone.sizeDelta.y);
        greenZone.anchoredPosition = new Vector2(Random.Range(-0.3f, 0.3f) * bar.rect.width, 0f);

        t = 0f;
        dir = 1f;
        active = true;
    }

    void Update()
    {
        if (CheckCancel() || !active) return;

        t += dir * speed * Time.deltaTime;
        if (t > 1f || t < 0f) {dir *= -1f; t = Mathf.Clamp01(t);}

        float x = Mathf.Lerp(-bar.rect.width / 2f, bar.rect.width / 2f, t);
        needle.anchoredPosition = new Vector2(x, 0f);

        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame)
        {
            active = false;
            float half = greenZone.rect.width / 2f;
            bool hit = Mathf.Abs(x - greenZone.anchoredPosition.x) <= half;
            if (hit) Solve(); else Fail();
        }
    }
}