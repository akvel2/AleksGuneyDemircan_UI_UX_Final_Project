using TMPro;
using UnityEngine;

/// <summary>
/// Shows a toggle's state as a word (ON / OFF) instead of a checkmark.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Toggle))]
public class ToggleText : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private string onText = "ON";
    [SerializeField] private string offText = "OFF";

    private UnityEngine.UI.Toggle toggle;

    public void Configure(TMP_Text labelText)
    {
        label = labelText;
    }

    private void Awake()
    {
        toggle = GetComponent<UnityEngine.UI.Toggle>();
        toggle.onValueChanged.AddListener(Refresh);
        Refresh(toggle.isOn);
    }

    private void OnDestroy()
    {
        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(Refresh);
        }
    }

    public void Refresh(bool isOn)
    {
        if (label != null)
        {
            label.text = isOn ? onText : offText;
        }
    }
}
