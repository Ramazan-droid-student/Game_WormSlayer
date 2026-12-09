using UnityEngine;
using UnityEngine.Pool;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 6f;
    [SerializeField] private int damage = 10;
    [SerializeField] private float lifetime = 3.0f; // Время жизни в секундах

    private Rigidbody2D rb;
    private ObjectPool<Projectile> pool;   // null, если пуля создана без пула
    private float timeLeft;
    private bool released;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        timeLeft = lifetime;
    }

    // Вызывается пулом при создании пули
    public void SetPool(ObjectPool<Projectile> owner)
    {
        pool = owner;
    }

    // Поставить пулю в точку выстрела (до Initialize)
    public void Place(Vector3 position)
    {
        transform.position = position;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = position;
            rb.linearVelocity = Vector2.zero;
        }
    }

    // Задаёт направление полёта и заново запускает таймер жизни
    public void Initialize(Vector2 direction)
    {
        released = false;
        timeLeft = lifetime;

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = direction * speed;
        }
    }

    // Для босса: своя скорость и поворот спрайта по направлению полёта
    public void Initialize(Vector2 direction, float speedOverride)
    {
        Initialize(direction);
        if (rb != null) rb.linearVelocity = direction.normalized * speedOverride;
        transform.rotation = Quaternion.FromToRotation(Vector3.right, direction);
    }

    // Убрать пулю принудительно (например, когда босс погиб)
    public void Despawn()
    {
        Release();
    }

    void Update()
    {
        // вместо Destroy(gameObject, lifetime): возвращаем пулю в пул через 3 секунды
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) Release();
    }

    private void Release()
    {
        if (released) return;     // чтобы не вернуть одну пулю дважды
        released = true;

        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (pool != null) pool.Release(this);
        else Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        PlayerHealth hp = collision.GetComponentInParent<PlayerHealth>();
        if (hp != null)
        {
            hp.TakeDamage(damage);
            Release();            // попали в игрока
        }
        else if (collision.CompareTag("Ground") || collision.gameObject.layer == LayerMask.NameToLayer("Walls"))
        {
            Release();            // попали в стену
        }
    }
}
