using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text label;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        Localization.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Localization.Changed -= Apply;
    }

    private void Apply()
    {
        if (label == null || string.IsNullOrEmpty(key)) return;
        label.text = Localization.Get(key);
    }
}