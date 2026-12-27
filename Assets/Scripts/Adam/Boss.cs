using UnityEngine;

public class Boss : Enemy
{
    [Header("Boss 特有：Boomerang 技能")]
    public GameObject boomerangPrefab;
    public Transform boomerangSpawnPoint;

    [Header("距离判定")]
    [Tooltip("玩家进入这个距离以内，Boss 使用近战攻击（Attack 动画）")]
    public float meleeRange = 1.5f;

    [Tooltip("玩家在这个距离到 meleeRange 之间时，Boss 使用飞镖攻击（Boomerang 动画）")]
    public float boomerangRange = 8f;

    [Header("攻击冷却")]
    [Tooltip("近战攻击之间的冷却时间")]
    public float meleeCooldown = 1f;

    [Tooltip("飞镖发射后的最短间隔（防止刚发出就再次触发）")]
    public float boomerangCooldown = 0.3f;

    [Header("攻击动画时长")]
    [Tooltip("近战攻击动画时长，决定攻击状态持续多久")]
    public float meleeAnimDuration = 0.6f;

    [Tooltip("Boomerang 攻击动画时长")]
    public float boomerangAnimDuration = 1.0f;

    // ============================================================
    // 运行时变量
    // ============================================================

    protected bool isBoomerangAttacking;
    protected float nextMeleeTime;
    protected float nextBoomerangTime;

    // ★ 追踪当前场上的飞镖。只有它为 null 时，才能发下一发
    protected GameObject activeBoomerang;

    // ============================================================
    // Start
    // ============================================================
    protected override void Start()
    {
        base.Start();

        superArmor = true;

        currentHealth = maxHealth;
        UpdateHealthBar();

        Debug.Log($"<color=magenta>[Boss]</color> 初始化完成，血量 {currentHealth}/{maxHealth}", this);
    }

    // ============================================================
    // 检查是否还有活跃的飞镖
    // ============================================================
    bool HasActiveBoomerang()
    {
        if (activeBoomerang == null) return false;
        if (!activeBoomerang.activeInHierarchy)
        {
            activeBoomerang = null;
            return false;
        }
        return true;
    }

    // ============================================================
    // FixedUpdate
    // ============================================================
    protected override void FixedUpdate()
    {
        if (isDead || target == null) return;

        if (damaged)
        {
            anim.SetFloat("Speed", 0f);
            return;
        }

        if (isAttacking)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            anim.SetFloat("Speed", 0f);
            ClampZ();
            return;
        }

        Vector3 dist = target.position - transform.position;
        float absX = Mathf.Abs(dist.x);
        float absZ = Mathf.Abs(dist.z);
        float totalDist = dist.magnitude;

        if (debugAttackRange)
        {
            debugTimer += Time.fixedDeltaTime;
            if (debugTimer >= 0.5f)
            {
                debugTimer = 0f;
                Debug.Log(
                    $"<color=cyan><b>[Boss]</b></color> 距离={totalDist:F2} | 有飞镖={HasActiveBoomerang()}",
                    this);
            }
        }

        if (absX > 0.2f)
        {
            facingRight = dist.x > 0;
            transform.eulerAngles = facingRight ? new Vector3(0, 180, 0) : Vector3.zero;
        }

        if (totalDist <= meleeRange)
        {
            UpdateMeleeBehavior(dist, absX, absZ);
        }
        else if (totalDist <= boomerangRange)
        {
            UpdateBoomerangBehavior();
        }
        else
        {
            UpdateChaseBehavior(dist, absX, absZ);
        }

        ClampZ();
    }

    // ============================================================
    // 近战行为
    // ============================================================
    void UpdateMeleeBehavior(Vector3 dist, float absX, float absZ)
    {
        if (absX <= attackRangeX && absZ <= attackRangeZ)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            anim.SetFloat("Speed", 0f);

            if (Time.time >= nextMeleeTime)
                StartMeleeAttack();
        }
        else
        {
            float h = absX > attackRangeX * 0.9f ? Mathf.Sign(dist.x) : 0f;
            float v = absZ > attackRangeZ * 0.9f ? Mathf.Sign(dist.z) : 0f;
            rb.velocity = new Vector3(h * currentSpeed, rb.velocity.y, v * currentSpeed);
            anim.SetFloat("Speed", rb.velocity.magnitude);
        }
    }

    // ============================================================
    // 飞镖行为
    // ============================================================
    void UpdateBoomerangBehavior()
    {
        rb.velocity = new Vector3(0, rb.velocity.y, 0);
        anim.SetFloat("Speed", 0f);

        if (!HasActiveBoomerang() && Time.time >= nextBoomerangTime)
        {
            StartBoomerangAttack();
        }
    }

    // ============================================================
    // 追逐行为
    // ============================================================
    void UpdateChaseBehavior(Vector3 dist, float absX, float absZ)
    {
        float h = absX > 0.1f ? Mathf.Sign(dist.x) : 0f;
        float v = absZ > 0.1f ? Mathf.Sign(dist.z) : 0f;
        rb.velocity = new Vector3(h * currentSpeed, rb.velocity.y, v * currentSpeed);
        anim.SetFloat("Speed", rb.velocity.magnitude);
    }

    // ============================================================
    // 近战攻击
    // ============================================================
    void StartMeleeAttack()
    {
        nextMeleeTime = Time.time + meleeCooldown;
        lockFacing = true;
        currentSpeed = 0;
        isAttacking = true;
        isBoomerangAttacking = false;
        rb.velocity = Vector3.zero;
        anim.SetTrigger("Attack");

        Debug.Log("<color=orange>[Boss]</color> 近战攻击（玩家靠近）", this);

        CancelInvoke(nameof(ResetAttackState));
        Invoke(nameof(ResetAttackState), meleeAnimDuration);
    }

    // ============================================================
    // Boomerang 攻击
    // ============================================================
    void StartBoomerangAttack()
    {
        nextBoomerangTime = Time.time + boomerangCooldown;
        lockFacing = true;
        currentSpeed = 0;
        isAttacking = true;
        isBoomerangAttacking = true;
        rb.velocity = Vector3.zero;
        anim.SetTrigger("Boomerang");

        Debug.Log("<color=orange>[Boss]</color> Boomerang 攻击（玩家中距离）", this);

        CancelInvoke(nameof(ResetAttackState));
        Invoke(nameof(ResetAttackState), boomerangAnimDuration);
    }

    protected override void ResetAttackState()
    {
        base.ResetAttackState();
        isBoomerangAttacking = false;
    }

    protected override void Attack() { }

    // ============================================================
    // Boomerang 生成（由动画事件调用）
    // ============================================================
    public void SpawnBoomerang()
    {
        if (boomerangPrefab == null)
        {
            Debug.LogError("[Boss] boomerangPrefab 为空！", this);
            return;
        }

        Vector3 spawnPos = boomerangSpawnPoint != null
            ? boomerangSpawnPoint.position
            : transform.position + (facingRight ? Vector3.right : Vector3.left) * 1.2f;

        Vector3 dirToPlayer = target != null
            ? target.position - spawnPos
            : (facingRight ? Vector3.right : Vector3.left);
        dirToPlayer.y = 0;
        dirToPlayer.z = 0;
        if (dirToPlayer.sqrMagnitude < 0.0001f) dirToPlayer = Vector3.right;
        dirToPlayer.Normalize();

        float angle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, 0f, angle);

        GameObject boomerang = Instantiate(boomerangPrefab, spawnPos, rot);

        // ★ 记录当前飞镖引用（不需要再设置 returnTarget）
        activeBoomerang = boomerang;

        Debug.Log($"<color=cyan>[Boss]</color> 生成 Boomerang，方向={dirToPlayer}", this);
    }

    // ============================================================
    // 死亡
    // ============================================================
    protected override void Die()
    {
        Debug.Log("<color=red><b>[Boss] 首领死亡！</b></color>", this);
        base.Die();
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayVictoryMusic();
    }

    // ============================================================
    // Scene 视图可视化
    // ============================================================
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();

        if (boomerangSpawnPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, boomerangSpawnPoint.position);
            Gizmos.DrawWireSphere(boomerangSpawnPoint.position, 0.2f);
        }

        // 近战范围（红色）
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        // 远程范围（黄色）
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, boomerangRange);
    }
}