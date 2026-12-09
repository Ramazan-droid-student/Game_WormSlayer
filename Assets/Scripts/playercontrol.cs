using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 6f;

    [Header("Attack")]
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private int attackDamage = 25;
    [Tooltip("Через сколько секунд после нажатия засчитывать удар (кадр, где меч достигает врага)")]
    [SerializeField] private float attackHitDelay = 0.15f;
    [SerializeField] private float attackRadius = 1.0f;    // радиус круга удара
    [SerializeField] private float attackOffsetX = 0.9f;   // насколько впереди героя
    [SerializeField] private float attackOffsetY = 0.3f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Components")]
    [SerializeField] private Animator animator;

    [Header("Animator trigger names (как в Animator → Parameters)")]
    [SerializeField] private string jumpTrigger = "jump";
    [SerializeField] private string attackTrigger = "attack";
    [SerializeField] private string dieTrigger = "die";

    private Rigidbody2D rb;
    private readonly Collider2D[] attackHits = new Collider2D[8];   // без GC на каждый удар
    private ContactFilter2D attackFilter;
    private WaitForSeconds hitDelayWait;

    private float horizontalInput;
    private bool isGrounded;
    private bool isDead;
    private float nextAttackTime;
    private bool wasGrounded = true;
    private float airTime;

    public bool IsDead => isDead;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        attackFilter = ContactFilter2D.noFilter;   // без фильтров: ловим все коллайдеры, включая триггеры
        hitDelayWait = new WaitForSeconds(attackHitDelay);
        if (animator == null) animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        // пыль при приземлении (только после заметного полёта)
        if (!isGrounded) airTime += Time.deltaTime;
        if (isGrounded && !wasGrounded && airTime > 0.2f && !isDead && JuiceManager.Instance != null)
            JuiceManager.Instance.Landed(groundCheck != null ? groundCheck.position : transform.position);
        if (isGrounded) airTime = 0f;
        wasGrounded = isGrounded;

        if (!isDead)
        {
            if (horizontalInput > 0)
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x);
                transform.localScale = scale;
            }
            else if (horizontalInput < 0)
            {
                Vector3 scale = transform.localScale;
                scale.x = -Mathf.Abs(scale.x);
                transform.localScale = scale;
            }
        }

        UpdateAnimations();
    }

    private void FixedUpdate()
    {
        float x = isDead ? 0f : horizontalInput * moveSpeed;
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    // ---------- Input System ----------
    public void OnMove(InputValue value)
    {
        if (isDead) { horizontalInput = 0f; return; }
        Vector2 moveVal = value.Get<Vector2>();
        horizontalInput = moveVal.x;
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed) Jump();
    }

    public void OnAttack(InputValue value)
    {
        if (value.isPressed) Attack();
    }
    public void Jump()
    {
        if (isDead || !isGrounded) return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        if (animator != null) animator.SetTrigger(jumpTrigger);
        if (JuiceManager.Instance != null)
            JuiceManager.Instance.Landed(groundCheck != null ? groundCheck.position : transform.position); // пыль при прыжке

        if (AudioManager.Instance != null) AudioManager.Instance.PlayJump();
    }

    public void Attack()
    {
        if (isDead || Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + attackCooldown;

        if (animator != null) animator.SetTrigger(attackTrigger);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayAttack();

        StartCoroutine(DealDamageDelayed());   // урон в момент удара, а не при нажатии
    }

    private System.Collections.IEnumerator DealDamageDelayed()
    {
        yield return hitDelayWait;
        if (!isDead) DealDamage();
    }

    private Vector2 AttackPoint()
    {
        float facing = transform.localScale.x >= 0f ? 1f : -1f;   // герой разворачивается через localScale.x
        return (Vector2)transform.position + new Vector2(facing * attackOffsetX, attackOffsetY);
    }

    // Удар: круг перед героем, всем врагам и боссу внутри даём урон (каждому по одному разу)
    private static Component FindTarget(Collider2D c)
    {
        BossHealth boss = c.GetComponentInParent<BossHealth>();
        if (boss != null) return boss;
        return c.GetComponentInParent<EnemyHealth>();
    }

    private void DealDamage()
    {
        int count = Physics2D.OverlapCircle(AttackPoint(), attackRadius, attackFilter, attackHits);
        for (int i = 0; i < count; i++)
        {
            Component target = FindTarget(attackHits[i]);
            if (target == null) continue;

            bool alreadyHit = false;                       // у цели может быть несколько коллайдеров
            for (int k = 0; k < i; k++)
                if (attackHits[k] != null && FindTarget(attackHits[k]) == target) { alreadyHit = true; break; }
            if (alreadyHit) continue;

            BossHealth boss = target as BossHealth;
            if (boss != null) boss.TakeDamage(attackDamage);
            else (target as EnemyHealth).TakeDamage(attackDamage);
        }
    }

    // Вызывается из PlayerHealth
    public void Die()
    {
        if (isDead) return;
        isDead = true;
        horizontalInput = 0f;

        if (animator != null) animator.SetTrigger(dieTrigger);
    }

    public void SetMobileHorizontalInput(float input)
    {
        horizontalInput = isDead ? 0f : input;
    }

    private void UpdateAnimations()
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, Mathf.Abs(horizontalInput));
            animator.SetBool(IsGroundedHash, isGrounded);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(AttackPoint(), attackRadius);   // зона удара видна в Scene

        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}