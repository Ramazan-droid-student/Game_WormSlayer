using UnityEngine;
using UnityEngine.UI;

// Кнопка "Смотреть рекламу: лечение". Повесьте на UI Button (например в панели паузы).
// Лечение даётся только после того, как AdsManager вызвал callback награды.
[RequireComponent(typeof(Button))]
public class RewardedHealButton : MonoBehaviour
{
    [SerializeField] private int healAmount = 50;

    private Button button;
    private PlayerHealth playerHealth;
    private float nextCheck;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void OnEnable()
    {
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        Refresh();
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    private void Update()
    {
        // пауза = timeScale 0, поэтому проверяем по реальному времени
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.5f;
        Refresh();
    }

    private void Refresh()
    {
        if (playerHealth == null)
        {
            button.interactable = false;
            return;
        }

        bool needsHeal = playerHealth.CurrentHealth < playerHealth.maxHealth;

        bool ready = AdsManager.Instance != null 
                     && AdsManager.Instance.IsRewardedReady
                     && !playerHealth.IsDead 
                     && needsHeal;

        button.interactable = ready;
    }

    private void OnClick()
    {
        if (AdsManager.Instance == null || playerHealth == null) return;

        button.interactable = false;

        AdsManager.Instance.ShowRewarded(() =>
        {
            if (playerHealth != null)
            {
                playerHealth.Heal(healAmount);
            }
            
            Refresh();
        });
    }
}