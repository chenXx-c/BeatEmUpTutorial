using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("移动")]
    public float maxSpeed = 2.8f;
    public float minHeight = -2f;
    public float maxHeight = 2f;

    [Header("攻击")]
    public float attackRangeX = 0.8f;
    public float attackRangeZ = 0.4f;
    public float attackRate = 1f;
    public GameObject hitBox;
    public Attack hitBoxAttack;

    [Header("hitBox 位置控制")]
    public float hitBoxForwardOffset = 1.0f;
    public float hitBoxVerticalOffset = 0.0f;

    [Header("hitBox 大小控制")]
    public Vector3 hitBoxSize = new Vector3(1.5f, 1.5f, 1.5f);

    [Header("生命")]
    public float maxHealth = 5f;

    [Header("受击无敌")]
    public float hitInvincibilityTime = 0.3f;
    public float startInvincibilityTime = 5f;
    protected float nextHitTime;
    protected float startInvTimer;
    protected string lastHitSource = "";

    // ★ 硬冷却：防止同一次攻击触发多次伤害/动画
    [Header("硬冷却")]
    [Tooltip("两次伤害之间的最小间隔，防止同一攻击触发多次 OnTriggerEnter")]
    public float hardHitCooldown = 0.05f;
    protected float lastHardHitTime = 0f;

    [Header("击退")]
    public float knockbackX = 4f;
    public float knockbackZ = 2f;

    [Header("死亡")]
    public float fallbackDestroyDelay = 5f;
    public float hitDamageDuration = 0.5f;

    [Header("无敌闪烁")]
    public SpriteRenderer spriteRenderer;
    public float blinkInterval = 0.1f;
    protected float blinkTimer;

    [Header("UI 血条")]
    public HealthBar healthBar;
    public GameObject healthBarCanvas;
    public float healthBarShowDuration = 3f;

    [Header("超级护甲")]
    [Tooltip("攻击期间是否免疫被打断")]
    public bool superArmor = false;

    [Header("调试")]
    public bool debugAttackRange = true;

    [Header("动画状态名")]
    public string idleStateName = "Enemy1 Idle";

    protected float currentSpeed;
    protected float currentHealth;
    protected float nextAttackTime;
    protected float debugTimer;

    protected Rigidbody rb;
    protected Animator anim;
    protected Transform target;

    protected bool isDead;
    protected bool damaged;
    protected bool facingRight;
    protected bool lockFacing;
    protected bool isAttacking;
    protected bool pendingDeath;

    protected CanvasGroup healthBarCanvasGroup;
    protected float healthBarHideTimer;

    public bool IsDead => isDead;

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) target = playerObj.transform;
        else Debug.LogError("Enemy: 找不到 Tag 为 Player 的物体！");

        currentSpeed = maxSpeed;
        currentHealth = maxHealth;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        startInvTimer = startInvincibilityTime;

        if (hitBox != null)
        {
            hitBox.SetActive(false);
            if (hitBoxAttack == null) hitBoxAttack = hitBox.GetComponent<Attack>();
            if (hitBoxAttack != null)
            {
                hitBoxAttack.isPlayerAttack = false;
                hitBoxAttack.owner = transform;
            }

            var col = hitBox.GetComponent<BoxCollider>();
            if (col != null)
            {
                col.isTrigger = true;
                col.size = hitBoxSize;
            }

            Collider hitCol = hitBox.GetComponent<Collider>();
            if (hitCol != null)
            {
                Collider[] selfCols = GetComponentsInChildren<Collider>();
                foreach (var c in selfCols)
                {
                    if (c != hitCol) Physics.IgnoreCollision(hitCol, c, true);
                }
            }
        }

        InitHealthBar();
        UpdateHealthBar();
    }

    protected void InitHealthBar()
    {
        if (healthBarCanvas == null && healthBar != null)
            healthBarCanvas = healthBar.gameObject;

        if (healthBarCanvas == null) return;

        healthBarCanvasGroup = healthBarCanvas.GetComponent<CanvasGroup>();
        if (healthBarCanvasGroup == null)
            healthBarCanvasGroup = healthBarCanvas.AddComponent<CanvasGroup>();

        healthBarCanvasGroup.alpha = 0f;
        healthBarHideTimer = 0f;
    }

    protected void ShowHealthBar()
    {
        if (healthBarCanvasGroup == null) return;
        healthBarCanvasGroup.alpha = 1f;
        healthBarHideTimer = healthBarShowDuration;
    }

    protected virtual void Update()
    {
        if (isDead || target == null) return;

        if (startInvTimer > 0) startInvTimer -= Time.deltaTime;
        UpdateBlink(startInvTimer > 0);

        if (healthBarHideTimer > 0)
        {
            healthBarHideTimer -= Time.deltaTime;
            if (healthBarHideTimer <= 0f && healthBarCanvasGroup != null)
                healthBarCanvasGroup.alpha = 0f;
        }

        if (!lockFacing)
        {
            float dx = target.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.2f) facingRight = dx > 0;
        }

        transform.eulerAngles = facingRight ? new Vector3(0, 180, 0) : Vector3.zero;
    }

    protected void UpdateBlink(bool isInvincible)
    {
        if (spriteRenderer == null) return;

        if (isInvincible)
        {
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                spriteRenderer.enabled = !spriteRenderer.enabled;
            }
        }
        else
        {
            if (!spriteRenderer.enabled) spriteRenderer.enabled = true;
            blinkTimer = 0f;
        }
    }

    protected virtual void FixedUpdate()
    {
        if (isDead || damaged || target == null) return;

        Vector3 dist = target.position - transform.position;
        float absX = Mathf.Abs(dist.x);
        float absZ = Mathf.Abs(dist.z);
        bool inRange = absX < attackRangeX && absZ < attackRangeZ;

        if (debugAttackRange)
        {
            debugTimer += Time.fixedDeltaTime;
            if (debugTimer >= 0.5f)
            {
                debugTimer = 0f;
                string color = inRange ? "green" : "yellow";
                Debug.Log(
                    $"<color={color}><b>[Enemy]</b></color> " +
                    $"dist(X={dist.x:F2}, Z={dist.z:F2}) | 攻击中={isAttacking} → " +
                    $"{(inRange ? "攻击" : "靠近")}", this);
            }
        }

        if (isAttacking && !inRange) CancelAttack();

        if (inRange)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            anim.SetFloat("Speed", 0f);
            if (Time.time >= nextAttackTime && !isAttacking) Attack();
            ClampZ();
            return;
        }

        float h = absX > attackRangeX * 0.9f ? Mathf.Sign(dist.x) : 0f;
        float v = absZ > attackRangeZ * 0.9f ? Mathf.Sign(dist.z) : 0f;
        rb.velocity = new Vector3(h * currentSpeed, rb.velocity.y, v * currentSpeed);
        anim.SetFloat("Speed", rb.velocity.magnitude);
        ClampZ();
    }

    protected void ClampZ()
    {
        rb.position = new Vector3(rb.position.x, rb.position.y,
            Mathf.Clamp(rb.position.z, minHeight, maxHeight));
    }

    protected virtual void Attack()
    {
        if (isAttacking) return;
        nextAttackTime = Time.time + attackRate;
        lockFacing = true;
        currentSpeed = 0;
        isAttacking = true;
        rb.velocity = Vector3.zero;
        anim.SetTrigger("Attack");
        if (debugAttackRange) Debug.Log("<color=orange>[Enemy]</color> 开始攻击", this);

        CancelInvoke(nameof(ResetAttackState));
        Invoke(nameof(ResetAttackState), 0.6f);
    }

    protected virtual void ResetAttackState()
    {
        if (isDead) return;
        isAttacking = false;
        lockFacing = false;
        damaged = false;
        currentSpeed = maxSpeed;
        if (hitBox != null) hitBox.SetActive(false);
    }

    protected virtual void CancelAttack()
    {
        isAttacking = false;
        lockFacing = false;
        damaged = false;
        currentSpeed = maxSpeed;
        if (hitBox != null) hitBox.SetActive(false);
        if (anim != null && !string.IsNullOrEmpty(idleStateName))
            anim.CrossFade(idleStateName, 0.1f, 0, 0f);
    }

    // ============================================================
    // 受伤
    // ============================================================
    public virtual void TookDamage(float damage, Vector3 hitDir, string sourceID = "Unknown", bool forcePlayHit = false)
    {
        if (isDead || pendingDeath) return;
        if (startInvTimer > 0) return;

        // ★ 硬冷却：过滤同一攻击触发的多次 OnTriggerEnter
        if (Time.time < lastHardHitTime + hardHitCooldown)
        {
            if (debugAttackRange)
                Debug.Log($"<color=gray>[Enemy]</color> 硬冷却中（间隔 {Time.time - lastHardHitTime:F3}s），忽略本次伤害（来源={sourceID}）", this);
            return;
        }
        lastHardHitTime = Time.time;

        // 同源短时间重复检查
        if (!forcePlayHit)
        {
            if (sourceID == lastHitSource && Time.time < nextHitTime) return;
        }

        lastHitSource = sourceID;
        nextHitTime = Time.time + hitInvincibilityTime;

        bool ignoreInterrupt = superArmor && isAttacking;

        if (!ignoreInterrupt)
        {
            damaged = true;
            lockFacing = true;
            currentSpeed = 0;
            isAttacking = false;
        }

        currentHealth -= damage;
        rb.velocity = Vector3.zero;

        float kbMulti = ignoreInterrupt ? 0.2f : 1f;
        Vector3 dir = new Vector3(hitDir.x, 0, hitDir.z).normalized;
        rb.AddForce(new Vector3(dir.x * knockbackX * kbMulti, 0, dir.z * knockbackZ * kbMulti),
            ForceMode.VelocityChange);

        Debug.Log($"<color=red>[Enemy] 受到来自 {sourceID} 的 {damage} 点伤害，剩余生命 {currentHealth}</color>", this);

        // ★ 播放攻击命中音效（只在真正扣血时播放一次）
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayAttackHit();

        UpdateHealthBar();
        ShowHealthBar();

        if (!ignoreInterrupt)
        {
            anim.ResetTrigger("Attack");
            anim.SetTrigger("HitDamage");
        }

        if (currentHealth <= 0)
        {
            pendingDeath = true;
            CancelInvoke(nameof(ExecutePendingDeath));
            Invoke(nameof(ExecutePendingDeath), hitDamageDuration);
        }
    }

    protected void ExecutePendingDeath()
    {
        if (pendingDeath) { pendingDeath = false; Die(); }
    }

    // ============================================================
    // 死亡
    // ============================================================
    protected virtual void Die()
    {
        isDead = true;
        isAttacking = false;
        rb.velocity = Vector3.zero;
        anim.ResetTrigger("HitDamage");
        anim.ResetTrigger("Attack");

        if (hitBox != null) hitBox.SetActive(false);
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        Debug.Log("<color=red><b>[Enemy] 死亡！</b></color>", this);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayEnemyDeath();
        else
            Debug.LogWarning("[Enemy] AudioManager.Instance 为 null，死亡音效无法播放！");

        anim.SetTrigger("Dead");
        Destroy(gameObject, fallbackDestroyDelay);
    }

    protected void DestroyHealthBar()
    {
        if (healthBarCanvas != null && !healthBarCanvas.transform.IsChildOf(transform))
            Destroy(healthBarCanvas);
    }

    protected void UpdateHealthBar()
    {
        if (healthBar != null)
            healthBar.SetHealth(currentHealth, maxHealth);
    }

    public void DestroySelf()
    {
        DestroyHealthBar();
        Destroy(gameObject);
    }

    public void ResetSpeed()
    {
        damaged = false;
        lockFacing = false;
        currentSpeed = maxSpeed;
        isAttacking = false;
    }

    public void ZeroSpeed() { currentSpeed = 0; lockFacing = true; }

    // ============================================================
    // 动画事件
    // ============================================================
    public virtual void EnableHitBox()
    {
        if (!isAttacking || hitBox == null || target == null) return;

        Vector3 toPlayer = target.position - transform.position;
        toPlayer.y = 0; toPlayer.z = 0;
        if (toPlayer.sqrMagnitude < 0.0001f)
            toPlayer = facingRight ? Vector3.right : Vector3.left;
        else
            toPlayer.Normalize();

        Vector3 hitPos = transform.position + toPlayer * hitBoxForwardOffset;
        hitPos.y += hitBoxVerticalOffset;
        hitBox.transform.position = hitPos;

        var col = hitBox.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
            col.size = hitBoxSize;
            col.center = Vector3.zero;
        }

        hitBox.SetActive(true);
    }

    public virtual void DisableHitBox()
    {
        if (hitBox != null) hitBox.SetActive(false);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
        Vector3 center = transform.position;
        Vector3 size = new Vector3(attackRangeX * 2f, 0.5f, attackRangeZ * 2f);
        Gizmos.DrawCube(center, size);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(center, size);
    }
}