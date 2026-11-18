using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class SequencePuzzle : RelicPuzzle
{
    [SerializeField] TMP_Text display;
    [SerializeField] TMP_Text prompt;

    static readonly string[] glyphs = {"\u2191", "\u2193", "\u2190", "\u2192"};

    int[] seq;
    int index;
    bool accepting;

    public override void Begin(int difficulty)
    {
        int length = Mathf.Clamp(3 + difficulty, 4, 7);
        float showTime = Mathf.Max(0.8f, length * 0.5f - difficulty * 0.1f);

        seq = new int[length];
        for (int i = 0; i < length; i++) seq[i] = Random.Range(0, 4);

        index = 0;
        StartCoroutine(Run(showTime));
    }

    IEnumerator Run(float showTime)
    {
        prompt.text = "Memorize the pattern!";
        display.text = string.Join(" ", System.Array.ConvertAll(seq, s => glyphs[s]));
        yield return new WaitForSeconds(showTime);

        prompt.text = "Repeat it using your arrow keys!";
        Refresh();
        accepting = true;
    }

    void Refresh()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < seq.Length; i++)
            sb.Append(i < index ? glyphs[seq[i]] : "?").Append(' ');
        display.text = sb.ToString();
    }

    //returns 0 = up, 1 = down, 2 = left, 3 = right, or -1 if nothing was pressed
    static int ReadPress()
    {
        var kb = Keyboard.current;
        if (kb == null) return -1;
        if (kb.upArrowKey.wasPressedThisFrame) return 0;
        if (kb.downArrowKey.wasPressedThisFrame) return 1;
        if (kb.leftArrowKey.wasPressedThisFrame) return 2;
        if (kb.rightArrowKey.wasPressedThisFrame) return 3;
        return -1;
    }

    void Update()
    {
        if (CheckCancel() || !accepting) return;

        int press = ReadPress();
        if (press < 0) return;

        if (seq[index] == press)
        {
            index++;
            Refresh();
            if (index >= seq.Length) {accepting = false; Solve();}
        }
        else
        {
            accepting = false;
            Fail();
        }
    }
}