using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One line in the NPC's cleanse list.
public class CleanseRow : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button button;

    private RelicEffect effect;
    private Action<RelicEffect> onClicked;

    void Awake()
    {
        if (label == null) Debug.LogError("CleanseRow: label is not assigned.", this);
        if (costText == null) Debug.LogError("CleanseRow: costText is not assigned.", this);
        if (button == null) Debug.LogError("CleanseRow: button is not assigned.", this);
        else button.onClick.AddListener(OnButtonClicked);
    }

    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnButtonClicked);
    }

    public void Setup(RelicEffect newEffect, bool affordable, Action<RelicEffect> clickCallback)
    {
        effect = newEffect;
        onClicked = clickCallback;

        label.text = $"{effect.DisplayName}\n<size=70%>{effect.Description}</size>";
        costText.text = effect.CleanseCost.ToString();
        button.interactable = affordable;
    }

    private void OnButtonClicked()
    {
        if (onClicked != null) onClicked(effect);
    }
}