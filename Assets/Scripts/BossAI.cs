using System.Collections;
using UnityEngine;

// Огненный червь-босс. Не двигается, поворачивается к игроку и атакует огнём по кругу:
//  0 — веер огненных шаров в игрока
//  1 — огненный дождь сверху
//  2 — низкие шары по земле (нужно перепрыгнуть)
// Во второй фазе (меньше 50% здоровья) атаки чаще и шаров больше.
[RequireComponent(typeof(BossHealth))]
public class BossAI : MonoBehaviour
{
    [Header("Огонь")]
    [Tooltip("Префаб огненного шара: на нём должен быть компонент Projectile, Rigidbody2D и Collider2D (Is Trigger)")]
    [SerializeField] private GameObject fireballPrefab;
    [Tooltip("Где вылетает огонь (в локальных координатах, когда босс смотрит ВПРАВО). Смотрите жёлтую точку в Scene")]
    [SerializeField] private Vector2 mouthOffset = new Vector2(0.25f, 0.12f);
    [SerializeField] private float fireSpeed = 7f;
    [Tooltip("Если исходный спрайт смотрит влево, включите")]
    [SerializeField] private bool spriteFacesLeft = false;

    [Header("Бой")]
    [SerializeField] private float activationRange = 14f;
    [SerializeField] private float attackInterval = 2.5f;
    [SerializeField] private float phase2Interval = 1.5f;
    [SerializeField] private float telegraphTime = 0.6f;

    [Header("Дождь и волна")]
    [SerializeField] private float rainHalfWidth = 5f;
    [SerializeField] private float rainHeight = 6f;
    [SerializeField] private float groundWaveHeight = 0.8f;

    [Header("Касание телом")]
    [SerializeField] private int contactDamage = 15;
    [SerializeField] private float contactCooldown = 1f;

    public bool IsActive { get; private set; }

    private BossHealth health;
    private SpriteRenderer sr;
    private Animator anim;
    private Transform player;
    private Projectile fireProjectile;
    private Color baseColor = Color.white;
    private bool enraged;
    private bool hasAttackTrigger;
    private float nextContactTime;
    private Coroutine fightRoutine;

    private void Awake()
    {
        health = GetComponent<BossHealth>();
        sr = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponent<Animator>();
        if (sr != null) baseColor = sr.color;
        if (fireballPrefab != null) fireProjectile = fireballPrefab.GetComponent<Projectile>();
    }

    private void Start()
    {
        FindPlayer();

        // триггер "Attack" в аниматоре необязателен: используем, только если он есть
        if (anim != null && anim.isActiveAndEnabled && anim.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in anim.parameters)
                if (p.name == "Attack" && p.type == AnimatorControllerParameterType.Trigger) hasAttackTrigger = true;
        }
    }

    private void FindPlayer()
    {
        PlayerHealth hp = FindAnyObjectByType<PlayerHealth>();
        if (hp != null) player = hp.transform;
    }

    private void Update()
    {
        if (health.IsDead) return;
        if (player == null) { FindPlayer(); return; }

        if (!IsActive)
        {
            if (Mathf.Abs(player.position.x - transform.position.x) <= activationRange) Activate();
            return;
        }

        FaceTarget();
    }

    public void Activate()
    {
        if (IsActive || health.IsDead) return;
        IsActive = true;
        health.ShowBar();
        if (JuiceManager.Instance != null) JuiceManager.Instance.Shake(0.3f, 0.5f);   // рёв
        fightRoutine = StartCoroutine(FightLoop());
    }

    public void Stop()
    {
        IsActive = false;
        StopAllCoroutines();
        if (sr != null) sr.color = baseColor;
    }

    private void FaceTarget()
    {
        if (sr == null || player == null) return;
        bool playerOnLeft = player.position.x < transform.position.x;
        // по умолчанию исходный спрайт смотрит вправо: flipX = смотреть влево
        sr.flipX = spriteFacesLeft ? !playerOnLeft : playerOnLeft;
    }

    private Vector3 MouthWorld()
    {
        bool facingLeft = player != null && player.position.x < transform.position.x;
        float dir = facingLeft ? -1f : 1f;
        return transform.TransformPoint(new Vector3(mouthOffset.x * dir, mouthOffset.y, 0f));
    }

    // ---------------- Цикл боя ----------------
    private IEnumerator FightLoop()
    {
        yield return new WaitForSeconds(1f);

        int last = -1;
        while (!health.IsDead)
        {
            if (player == null) { FindPlayer(); yield return null; continue; }

            bool phase2 = health.Percent <= 0.5f;
            if (phase2 && !enraged) EnterPhase2();

            int pattern;
            do { pattern = Random.Range(0, 3); } while (pattern == last);
            last = pattern;

            yield return Telegraph();

            switch (pattern)
            {
                case 0: yield return SpitFan(phase2 ? 5 : 3, phase2 ? 14f : 12f); break;
                case 1: yield return FireRain(phase2 ? 10 : 6, phase2 ? 0.25f : 0.4f); break;
                default: yield return GroundWave(phase2 ? 3 : 2); break;
            }

            yield return new WaitForSeconds(phase2 ? phase2Interval : attackInterval);
        }
    }

    private void EnterPhase2()
    {
        enraged = true;
        baseColor = new Color(1f, 0.75f, 0.7f);    
        if (sr != null) sr.color = baseColor;
        if (JuiceManager.Instance != null) JuiceManager.Instance.Shake(0.4f, 0.6f);
    }

    // предупреждение: босс мигает оранжевым
    private IEnumerator Telegraph()
    {
        if (hasAttackTrigger) anim.SetTrigger("Attack");
        if (JuiceManager.Instance != null) JuiceManager.Instance.Shake(0.12f, 0.3f);

        Color warn = new Color(1f, 0.55f, 0.3f);
        float t = 0f;
        while (t < telegraphTime)
        {
            t += Time.deltaTime;
            if (sr != null) sr.color = Color.Lerp(baseColor, warn, Mathf.PingPong(t * 6f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = baseColor;
    }

    // ---------------- Атаки ----------------
    private void Fire(Vector3 position, Vector2 direction, float speed)
    {
        if (fireProjectile == null) return;
        Projectile p = ProjectilePool.Spawn(fireProjectile, position);
        p.Initialize(direction.normalized, speed);
    }

    private IEnumerator SpitFan(int count, float spreadDegrees)
    {
        Vector3 mouth = MouthWorld();
        Vector2 baseDir = ((player.position + Vector3.up * 0.5f) - mouth).normalized;

        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : (i / (float)(count - 1) - 0.5f) * 2f;   // от -1 до 1
            Vector2 dir = Quaternion.Euler(0f, 0f, t * spreadDegrees) * baseDir;
            Fire(mouth, dir, fireSpeed);
        }
        yield return null;
    }

    private IEnumerator FireRain(int count, float gap)
    {
        for (int i = 0; i < count && !health.IsDead; i++)
        {
            float x = player.position.x + Random.Range(-rainHalfWidth, rainHalfWidth);
            Vector3 pos = new Vector3(x, player.position.y + rainHeight, 0f);
            Fire(pos, Vector2.down, fireSpeed * 0.9f);
            yield return new WaitForSeconds(gap);
        }
    }

    private IEnumerator GroundWave(int count)
    {
        for (int i = 0; i < count && !health.IsDead; i++)
        {
            float dirX = player.position.x < transform.position.x ? -1f : 1f;
            float y = (sr != null ? sr.bounds.min.y : transform.position.y) + groundWaveHeight;
            Vector3 pos = new Vector3(MouthWorld().x, y, 0f);
            Fire(pos, new Vector2(dirX, 0f), fireSpeed * 1.1f);
            yield return new WaitForSeconds(0.6f);
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (health.IsDead || Time.time < nextContactTime) return;

        PlayerHealth hp = collision.collider.GetComponentInParent<PlayerHealth>();
        if (hp == null) return;

        hp.TakeDamage(contactDamage);
        nextContactTime = Time.time + contactCooldown;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.TransformPoint(new Vector3(mouthOffset.x, mouthOffset.y, 0f)), 0.3f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.TransformPoint(new Vector3(-mouthOffset.x, mouthOffset.y, 0f)), 0.3f);

       
        Gizmos.color = new Color(1f, 0.4f, 0f);
        Gizmos.DrawLine(transform.position + Vector3.left * activationRange, transform.position + Vector3.right * activationRange);
    }
}
