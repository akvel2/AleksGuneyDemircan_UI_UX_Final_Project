using TMPro;
using UnityEngine;

/// <summary>
/// A text button that steps through a list of options each time it is clicked (e.g. quality levels).
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class OptionCycler : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    private string[] options = new string[0];
    private int index;
    private UnityEngine.UI.Button button;

    public event System.Action<int> ValueChanged;

    public int Index => index;

    public void Configure(TMP_Text labelText)
    {
        label = labelText;
    }

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        button.onClick.AddListener(Next);
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Next);
        }
    }

    public void SetOptions(string[] newOptions, int selected)
    {
        options = newOptions ?? new string[0];
        SetIndexWithoutNotify(selected);
    }

    public void SetIndexWithoutNotify(int selected)
    {
        index = options.Length == 0 ? 0 : ((selected % options.Length) + options.Length) % options.Length;
        Refresh();
    }

    private void Next()
    {
        if (options.Length == 0) return;
        index = (index + 1) % options.Length;
        Refresh();
        ValueChanged?.Invoke(index);
    }

    private void Refresh()
    {
        if (label != null && options.Length > 0)
        {
            label.text = $"< {options[index].ToUpperInvariant()} >";
        }
    }
}
