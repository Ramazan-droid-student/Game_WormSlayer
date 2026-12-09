using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Здоровье босса: полоска, вспышка при ударе, взрывы при смерти, появление портала.
// Герой бьёт босса через PlayerController.DealDamage (он ищет BossHealth так же, как EnemyHealth).
public class BossHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 200;
    [SerializeField] private int healReward = 40;

    [Header("UI (необязательно)")]
    [Tooltip("Объект, который показывается, когда бой начался (например, панель с полоской)")]
    [SerializeField] private GameObject healthBarRoot;
    [SerializeField] private Slider healthSlider;

    [Header("После победы")]
    [Tooltip("Портал выключается в начале боя и включается после смерти босса")]
    [SerializeField] private GameObject portalToEnable;

    public bool IsDead { get; private set; }
    public float Percent { get { return maxHealth <= 0 ? 0f : (float)current / maxHealth; } }

    private int current;
    private HitFlash flash;
    private BossAI ai;
    private SpriteRenderer sr;

    private void Awake()
    {
        current = maxHealth;
        flash = GetComponentInChildren<HitFlash>();
        ai = GetComponent<BossAI>();
        sr = GetComponentInChildren<SpriteRenderer>();

        if (healthBarRoot != null) healthBarRoot.SetActive(false);
        if (portalToEnable != null) portalToEnable.SetActive(false);
        Refresh();
    }

    public void ShowBar()
    {
        if (healthBarRoot != null) healthBarRoot.SetActive(true);
        Refresh();
    }

    private void Refresh()
    {
        if (healthSlider == null) return;
        healthSlider.maxValue = maxHealth;
        healthSlider.value = current;
    }

    public void TakeDamage(int damage)
    {
        if (IsDead) return;

        if (ai != null) ai.Activate();      // если ударили раньше, чем игрок вошёл в зону

        current = Mathf.Max(0, current - damage);
        Refresh();

        if (current <= 0)
        {
            Die();
            return;
        }

        if (flash != null) flash.Flash();
        if (JuiceManager.Instance != null) JuiceManager.Instance.EnemyHurt(transform.position);
    }

    private void Die()
    {
        IsDead = true;
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        if (ai != null) ai.Stop();

        // босс больше не наносит урон телом
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;

        // убираем все летящие огненные шары
        foreach (Projectile p in FindObjectsByType<Projectile>(FindObjectsInactive.Exclude)) p.Despawn();

        // серия взрывов по всему телу
        Bounds b = sr != null ? sr.bounds : new Bounds(transform.position, Vector3.one * 3f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 pos = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), 0f);
            if (JuiceManager.Instance != null)
            {
                JuiceManager.Instance.Burst(JuiceFx.Death, pos);
                JuiceManager.Instance.Shake(0.5f, 0.25f);
            }
            yield return new WaitForSeconds(0.15f);
        }

        if (healthBarRoot != null) healthBarRoot.SetActive(false);

        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) player.Heal(healReward);

        if (portalToEnable != null) portalToEnable.SetActive(true);

        Destroy(gameObject);
    }
}
