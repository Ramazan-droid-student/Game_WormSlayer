using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LanguageButton : MonoBehaviour
{
    [SerializeField] private string languageCode = "en";

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() => Localization.SetLanguage(languageCode));
    }
}