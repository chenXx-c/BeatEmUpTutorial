using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("移动与物理")]
    public float maxSpeed = 4f;
    public float jumpForce = 400f;
    public float minHeight, maxHeight;

    [Header("★ X 轴上限")]
    public float maxXLimit = 999f;

    [Header("生命值")]
    public float maxHealth = 55f;
    public float invincibilityTime = 1.5f;
    public float startInvincibilityTime = 5f;

    [Header("★ 命数系统")]
    public int maxLives = 3;
    public float respawnInvincibilityTime = 2f;
    public float respawnDelay = 1.5f;
    public float destroyDelay = 2f;
    public Transform respawnPoint;

    private int currentLives;
    private Vector3 initialSpawnPos;
    private Quaternion initialSpawnRot;

    [Header("攻击")]
    public GameObject hitBox;
    public Attack hitBoxAttack;
    public GameObject footHitBox;
    public Attack footHitBoxAttack;
    public float attackLockDuration = 0.3f;

    [Header("★ 武器系统")]
    [Tooltip("当前是否装备了武器")]
    public bool hasWeapon = false;
    [Tooltip("玩家身上的武器模型（捡到武器后显示）")]
    public GameObject weaponVisual;
    [Tooltip("武器攻击判定框（区别于拳头判定框）")]
    public GameObject weaponHitBox;
    
    private bool hasWeaponAttackParam = false;
    private bool hasIsArmedParam = false;

    [Header("击退")]
    public float knockbackX = 4f;
    public float knockbackZ = 2f;

    [Header("死亡")]
    public float hitDamageDuration = 0.5f;

    [Header("★ 拾取动画")]
    public float catchLockDuration = 0.5f;
    private float catchLockTimer;
    private bool isCatching;

    [Header("无敌闪烁")]
    public SpriteRenderer spriteRenderer;
    public float blinkInterval = 0.1f;
    private float blinkTimer;

    [Header("UI")]
    public HealthBar healthBar;
    public LivesUI livesUI;

    [Header("调试")]
    public bool debugLog = true;

    [Header("★ 位置调试")]
    public bool logPlayerPosition = true;
    public float logInterval = 0.5f;
    private float logTimer;

    private float currentHealth;
    private float invTimer;
    private float currentSpeed;
    private float attackLockTimer;
    private float damageLockTimer;

    private Rigidbody rb;
    private Animator anim;
    private Transform groundCheck;

    private bool onGround;
    private bool isDead;
    private bool isDamaged;
    private bool jump;
    private bool facingRight = true;
    private bool lockFacing;
    private bool pendingDeath;
    private bool isRespawning;

    private bool hasFootAttackParam = false;
    private bool hasDeadParam = false;
    private bool hasCatchingParam = false;

    public int CurrentLives => currentLives;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        groundCheck = transform.Find("GroundCheck");
        currentSpeed = maxSpeed;
        currentHealth = maxHealth;
        SetFacing(true);

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        invTimer = startInvincibilityTime;
        initialSpawnPos = transform.position;
        initialSpawnRot = transform.rotation;
        currentLives = maxLives;

        // 缓存动画参数
        hasFootAttackParam = HasAnimatorParameter("FootAttack");
        hasDeadParam = HasAnimatorParameter("Dead");
        hasCatchingParam = HasAnimatorParameter("Catching");
        hasWeaponAttackParam = HasAnimatorParameter("WeaponAttack");
        hasIsArmedParam = HasAnimatorParameter("IsArmed");

        // 初始化普通攻击判定
        if (hitBox != null)
        {
            hitBox.SetActive(false);
            if (hitBoxAttack == null) hitBoxAttack = hitBox.GetComponent<Attack>();
            if (hitBoxAttack != null) hitBoxAttack.isPlayerAttack = true;
        }

        if (footHitBox != null)
        {
            footHitBox.SetActive(false);
            if (footHitBoxAttack == null) footHitBoxAttack = footHitBox.GetComponent<Attack>();
            if (footHitBoxAttack != null) footHitBoxAttack.isPlayerAttack = true;
        }

        // 初始化武器状态
        if (weaponVisual != null) weaponVisual.SetActive(false);
        if (weaponHitBox != null)
        {
            weaponHitBox.SetActive(false);
            Attack weaponAttackScript = weaponHitBox.GetComponent<Attack>();
            if (weaponAttackScript != null) weaponAttackScript.isPlayerAttack = true;
        }

        UpdateHealthBar();
        UpdateLivesUI();
    }

    bool HasAnimatorParameter(string paramName)
    {
        if (anim == null) return false;
        foreach (var p in anim.parameters)
            if (p.name == paramName) return true;
        return false;
    }

    void Update()
    {
        if (logPlayerPosition)
        {
            logTimer += Time.deltaTime;
            if (logTimer >= logInterval)
            {
                logTimer = 0f;
                Debug.Log($"<color=white>[Player 位置]</color> 世界坐标 = {transform.position}", this);
            }
        }

        if (isDead || isRespawning) return;

        if (invTimer > 0) invTimer -= Time.deltaTime;
        UpdateBlink(invTimer > 0);

        if (damageLockTimer > 0)
        {
            damageLockTimer -= Time.deltaTime;
            if (damageLockTimer <= 0 && !pendingDeath)
            {
                isDamaged = false;
                lockFacing = false;
                currentSpeed = maxSpeed;
            }
        }

        if (attackLockTimer > 0)
        {
            attackLockTimer -= Time.deltaTime;
            if (attackLockTimer <= 0)
            {
                lockFacing = false;
                currentSpeed = maxSpeed;
            }
        }

        if (catchLockTimer > 0)
        {
            catchLockTimer -= Time.deltaTime;
            if (catchLockTimer <= 0)
            {
                isCatching = false;
                lockFacing = false;
                currentSpeed = maxSpeed;
            }
        }

        onGround = Physics.Linecast(transform.position, groundCheck.position,
            1 << LayerMask.NameToLayer("Ground"));

        anim.SetBool("OnGround", onGround);

        if (!isDamaged && !pendingDeath && !isCatching)
        {
            if (Input.GetButtonDown("Jump") && onGround) jump = true;

            if (Input.GetButtonDown("Fire1"))
            {
                // ★ 根据是否持有武器，播放不同攻击动画
                if (hasWeapon && hasWeaponAttackParam)
                {
                    anim.SetTrigger("WeaponAttack");
                    if (debugLog) Debug.Log("<color=cyan>[Player]</color> 武器攻击！", this);
                }
                else
                {
                    anim.SetTrigger("Attack");
                    if (debugLog) Debug.Log("<color=cyan>[Player]</color> 拳头攻击！", this);
                }

                lockFacing = true;
                attackLockTimer = attackLockDuration;
                currentSpeed = 0;
            }

            if (Input.GetButtonDown("Fire2"))
            {
                if (hasFootAttackParam) anim.SetTrigger("FootAttack");
                lockFacing = true;
                attackLockTimer = attackLockDuration;
                currentSpeed = 0;
            }
        }
    }

    void UpdateBlink(bool isInvincible)
    {
        if (spriteRenderer == null) return;

        if (isInvincible)
        {
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= blinkInterval)
            {
                blinkTimer = 0f;
                Color c = spriteRenderer.color;
                c.a = c.a > 0.5f ? 0f : 1f;
                spriteRenderer.color = c;
            }
        }
        else
        {
            if (spriteRenderer.color.a < 1f)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
            blinkTimer = 0f;
        }
    }

    void FixedUpdate()
    {
        if (isDead || isDamaged || pendingDeath || isRespawning || isCatching) return;

        float h = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        if (!lockFacing && Mathf.Abs(h) > 0.1f) SetFacing(h > 0);

        rb.velocity = new Vector3(h * currentSpeed, rb.velocity.y, z * currentSpeed);
        anim.SetFloat("Speed", rb.velocity.magnitude);

        if (jump) { jump = false; rb.AddForce(Vector3.up * jumpForce); }

        float minX = Camera.main.ScreenToWorldPoint(new Vector3(0, 0, 10)).x;
        float screenMaxX = Camera.main.ScreenToWorldPoint(new Vector3(Screen.width, 0, 10)).x;
        float effectiveMaxX = Mathf.Min(screenMaxX - 1, maxXLimit);

        rb.position = new Vector3(
            Mathf.Clamp(rb.position.x, minX + 1, effectiveMaxX),
            rb.position.y,
            Mathf.Clamp(rb.position.z, minHeight, maxHeight));
    }

    void SetFacing(bool faceRight)
    {
        facingRight = faceRight;
        transform.eulerAngles = facingRight ? Vector3.zero : new Vector3(0, 180, 0);
    }

    // ★ 供外部调用：拾取武器
    public void PickUpWeapon()
    {
        if (isDead || pendingDeath || isRespawning) return;

        hasWeapon = true;
        
        // 1. 显示人物身上的武器模型
        if (weaponVisual != null) weaponVisual.SetActive(true);
        
        // 2. 通知 Animator 切换到武器待机/行走
        if (hasIsArmedParam) anim.SetBool("IsArmed", true);

        Debug.Log("<color=orange><b>[Player] 捡到了武器！</b></color>", this);
    }

    // ★ 以下两个方法供武器攻击动画的事件（Animation Event）调用
    public void EnableWeaponHitBox()
    {
        if (weaponHitBox != null)
        {
            weaponHitBox.SetActive(true);
            if (debugLog) Debug.Log("<color=orange>[Player]</color> 武器判定框开启", this);
        }
    }

    public void DisableWeaponHitBox()
    {
        if (weaponHitBox != null) weaponHitBox.SetActive(false);
    }

    public void TookDamage(float damage, Vector3 hitDir)
    {
        if (isDead || pendingDeath || isRespawning || invTimer > 0) return;

        currentHealth -= damage;
        invTimer = invincibilityTime;
        Debug.Log($"<color=red><b>[Player] 被击中！剩余血量 = {currentHealth}</b></color>", this);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerHurt();

        isDamaged = true;
        lockFacing = true;
        currentSpeed = 0;
        anim.SetTrigger("HitDamage");
        damageLockTimer = hitDamageDuration;

        rb.velocity = Vector3.zero;
        Vector3 dir = new Vector3(hitDir.x, 0, hitDir.z).normalized;
        rb.AddForce(new Vector3(dir.x * knockbackX, 0, dir.z * knockbackZ), ForceMode.VelocityChange);

        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            pendingDeath = true;
            CancelInvoke(nameof(ExecutePendingDeath));
            Invoke(nameof(ExecutePendingDeath), hitDamageDuration);
        }
    }

    void ExecutePendingDeath()
    {
        if (pendingDeath) { pendingDeath = false; Die(); }
    }

    void Die()
    {
        isDead = true;
        rb.velocity = Vector3.zero;

        // ★ 死亡掉落武器逻辑
        hasWeapon = false;
        if (hasIsArmedParam) anim.SetBool("IsArmed", false);
        if (weaponVisual != null) weaponVisual.SetActive(false);
        if (weaponHitBox != null) weaponHitBox.SetActive(false);

        if (hasFootAttackParam) anim.ResetTrigger("FootAttack");
        anim.ResetTrigger("HitDamage");
        anim.ResetTrigger("Attack");
        if (hasWeaponAttackParam) anim.ResetTrigger("WeaponAttack");
        if (hasDeadParam) anim.SetTrigger("Dead");

        if (hitBox != null) hitBox.SetActive(false);
        if (footHitBox != null) footHitBox.SetActive(false);
        if (spriteRenderer != null) spriteRenderer.enabled = true;

        Debug.Log("<color=red><b>[Player] 死亡！</b></color>", this);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerDeath();

        currentLives--;
        UpdateLivesUI();

        if (currentLives <= 0)
        {
            Destroy(gameObject, destroyDelay);
            return;
        }

        CancelInvoke(nameof(Respawn));
        Invoke(nameof(Respawn), respawnDelay);
    }

    void Respawn()
    {
        Vector3 spawnPos = (respawnPoint != null) ? respawnPoint.position : initialSpawnPos;
        Quaternion spawnRot = (respawnPoint != null) ? respawnPoint.rotation : initialSpawnRot;
        transform.position = spawnPos;
        transform.rotation = spawnRot;

        currentHealth = maxHealth;
        currentSpeed = maxSpeed;
        isDead = false;
        isDamaged = false;
        pendingDeath = false;
        isRespawning = true;
        lockFacing = false;
        jump = false;
        isCatching = false;
        catchLockTimer = 0f;

        // 复活重置武器状态
        hasWeapon = false;
        if (hasIsArmedParam) anim.SetBool("IsArmed", false);
        if (weaponVisual != null) weaponVisual.SetActive(false);
        if (weaponHitBox != null) weaponHitBox.SetActive(false);

        invTimer = respawnInvincibilityTime;

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        if (hasFootAttackParam) anim.ResetTrigger("FootAttack");
        anim.ResetTrigger("HitDamage");
        anim.ResetTrigger("Attack");
        if (hasWeaponAttackParam) anim.ResetTrigger("WeaponAttack");
        if (hasDeadParam) anim.ResetTrigger("Dead");
        anim.Play("Idle", 0, 0f);

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        UpdateHealthBar();
        UpdateLivesUI();

        CancelInvoke(nameof(EndRespawnLock));
        Invoke(nameof(EndRespawnLock), 0.2f);
    }

    void EndRespawnLock()
    {
        isRespawning = false;
    }

    void UpdateHealthBar()
    {
        if (healthBar != null) healthBar.SetHealth(currentHealth, maxHealth);
    }

    void UpdateLivesUI()
    {
        if (livesUI != null) livesUI.SetLives(currentLives);
    }

    public bool IsFullHealth() => currentHealth >= maxHealth;

    public void Heal(float amount)
    {
        if (isDead || pendingDeath) return;
        float before = currentHealth;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        Debug.Log($"<color=lime><b>[Player]</b></color> 恢复 {currentHealth - before} 点生命", this);
        UpdateHealthBar();
    }

    public void PlayCatchAnimation()
    {
        if (isDead || pendingDeath || !hasCatchingParam) return;
        anim.SetTrigger("Catching");
        isCatching = true;
        catchLockTimer = catchLockDuration;
        currentSpeed = 0;
        lockFacing = true;
    }

    public void ResetSpeed()
    {
        isDamaged = false;
        lockFacing = false;
        currentSpeed = maxSpeed;
        damageLockTimer = 0;
    }

    public void ZeroSpeed() { currentSpeed = 0; lockFacing = true; }
    public void EnableHitBox() { if (hitBox != null) hitBox.SetActive(true); }
    public void DisableHitBox() { if (hitBox != null) hitBox.SetActive(false); }
    public void EnableFootHitBox() { if (footHitBox != null) footHitBox.SetActive(true); }
    public void DisableFootHitBox() { if (footHitBox != null) footHitBox.SetActive(false); }
    public void PlayerRespawn() { }
}