using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
public class ToggleSpriteSwap : MonoBehaviour
{
    [SerializeField] private Image targetImage; // Ссылка на Image (обычно Background)
    [SerializeField] private Sprite onSprite;   // Спрайт, когда Toggle включен
    [SerializeField] private Sprite offSprite;  // Спрайт, когда Toggle выключен

    private Toggle _toggle;

    private void Awake()
    {
        _toggle = GetComponent<Toggle>();
        
        _toggle.onValueChanged.AddListener(UpdateSprite);
        // Устанавливаем правильный спрайт при старте
        UpdateSprite(_toggle.isOn);
    }

    private void UpdateSprite(bool isOn)
    {
        if (targetImage != null)
        {
            targetImage.sprite = isOn ? onSprite : offSprite;
        }
    }

    private void OnDestroy()
    {
        
        _toggle.onValueChanged.RemoveListener(UpdateSprite);
    }
}
