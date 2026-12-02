using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 30;
    [SerializeField] private int healReward = 15; 
    private int currentHealth;
    private HitFlash flash;

    void Start()
    {
        currentHealth = maxHealth;
        flash = GetComponentInChildren<HitFlash>();
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (flash != null) flash.Flash();
            if (JuiceManager.Instance != null) JuiceManager.Instance.EnemyHurt(transform.position);
        }
    }

    void Die()
    {
        if (JuiceManager.Instance != null) JuiceManager.Instance.EnemyDied(transform.position);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerHealth playerHp = player.GetComponent<PlayerHealth>();
            if (playerHp != null)
            {
                playerHp.Heal(healReward);
            }
        }

        Destroy(gameObject);
    }
}