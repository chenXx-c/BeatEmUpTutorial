using UnityEngine;

public class MaiController : MonoBehaviour
{
    [Header("移动与物理 (2.5D)")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float jumpForce = 400f;
    
    [Header("攻击连招")]
    public float comboResetTime = 0.5f; 
    public float attackLockTime = 1.0f; 
    public int comboStep = 0;           
    private float lastAttackTime;
    private float attackLockTimer;      
    public bool isAttacking = false;    
    private bool comboQueued = false;   

    [Header("★ 攻击判定框 (HitBox)")]
    public GameObject attack0HitBox; 
    public GameObject attack1HitBox; 

    [Header("地面检测")]
    public Transform groundCheck;
    public float checkRadius = 0.1f;
    public LayerMask groundLayer;

    private Rigidbody rb;
    private Animator anim;
    private bool isGrounded;
    private float moveInputX; 
    private float moveInputZ; 

    private bool hasIsGroundParam;
    private bool hasSpeedParam;
    private bool hasJumpParam;
    private bool hasAttack0Param;
    private bool hasAttack1Param;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();

        if (groundCheck == null) groundCheck = transform.Find("GroundCheck");

        if (rb == null) { Debug.LogError($"[{gameObject.name}] 缺少 Rigidbody 组件！", this); enabled = false; return; }
        if (anim == null) { Debug.LogError($"[{gameObject.name}] 缺少 Animator 组件！", this); enabled = false; return; }
        if (groundCheck == null) { Debug.LogError($"[{gameObject.name}] 找不到 GroundCheck！", this); enabled = false; return; }

        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        hasIsGroundParam = HasParam("IsGround");
        hasSpeedParam = HasParam("Speed");
        hasJumpParam = HasParam("Jump");
        hasAttack0Param = HasParam("Attack0");
        hasAttack1Param = HasParam("Attack1");

        InitHitBox(attack0HitBox);
        InitHitBox(attack1HitBox);
    }

    void InitHitBox(GameObject hitBox)
    {
        if (hitBox != null)
        {
            hitBox.SetActive(false);
            Attack atk = hitBox.GetComponent<Attack>();
            if (atk != null) atk.isPlayerAttack = true; 
        }
    }

    bool HasParam(string name)
    {
        foreach (var p in anim.parameters) if (p.name == name) return true;
        return false;
    }

    void Update()
    {
        // 1. 地面检测
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(groundCheck.position, checkRadius, groundLayer);
            if (hasIsGroundParam) anim.SetBool("IsGround", isGrounded);
        }

        // 2. 获取输入
        moveInputX = Input.GetAxisRaw("Horizontal");
        moveInputZ = Input.GetAxisRaw("Vertical");

        // ★ 调试：如果按了 A/D 没反应，看这里有没有打印
        if (Mathf.Abs(moveInputX) > 0.1f)
        {
            // Debug.Log($"检测到左右输入: {moveInputX}");
        }

        // 3. 攻击锁倒计时
        if (isAttacking)
        {
            attackLockTimer -= Time.deltaTime;
            if (attackLockTimer <= 0) EndAttack();
        }

        // 4. 跳跃
        if (Input.GetButtonDown("Jump") && isGrounded && !isAttacking)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            if (hasJumpParam) anim.SetTrigger("Jump");
        }

        // 5. 攻击
        if (Input.GetButtonDown("Fire1"))
        {
            if (!isAttacking)
            {
                if (Time.time - lastAttackTime > comboResetTime) comboStep = 0; 
                ExecuteAttack();
            }
            else
            {
                comboQueued = true; 
            }
        }

        // 6. ★ 左右翻转逻辑（加了一层防动画覆盖判断）
        if (!isAttacking)
        {
            if (Mathf.Abs(moveInputX) > 0.1f)
            {
                // 如果动画没有覆盖旋转，就用 Transform 旋转
                if (moveInputX > 0) transform.eulerAngles = new Vector3(0, 0, 0);
                else if (moveInputX < 0) transform.eulerAngles = new Vector3(0, 180, 0);

                // ★ 备用方案：如果你的角色图片翻转不好使，可以尝试直接翻转 Sprite Renderer
                // SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
                // if (sr != null) sr.flipX = moveInputX < 0;
            }
        }
    }

    void FixedUpdate()
    {
        if (isAttacking)
        {
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            if (hasSpeedParam) anim.SetFloat("Speed", 0f);
            return; 
        }

        float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        rb.velocity = new Vector3(moveInputX * currentSpeed, rb.velocity.y, moveInputZ * currentSpeed);

        float horizontalSpeed = new Vector2(rb.velocity.x, rb.velocity.z).magnitude;
        if (hasSpeedParam) anim.SetFloat("Speed", horizontalSpeed);
    }

    void ExecuteAttack()
    {
        if (comboStep == 0 && hasAttack0Param)
        {
            anim.SetTrigger("Attack0");
            comboStep = 1;
            isAttacking = true; 
            attackLockTimer = attackLockTime; 
            rb.velocity = new Vector3(0, rb.velocity.y, 0); 
            lastAttackTime = Time.time;
            Debug.Log("<color=orange>[Mai]</color> 攻击第一段 (Attack0)");
        }
        else if (comboStep == 1 && hasAttack1Param)
        {
            anim.SetTrigger("Attack1");
            comboStep = 2;
            isAttacking = true;
            attackLockTimer = attackLockTime; 
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            lastAttackTime = Time.time;
            Debug.Log("<color=orange>[Mai]</color> 攻击第二段 (Attack1)");
        }
    }

    public void EndAttack()
    {
        if (!isAttacking) return;
        if (comboQueued && comboStep == 1)
        {
            comboQueued = false; 
            ExecuteAttack();     
            return;              
        }
        isAttacking = false;
        comboQueued = false;
        comboStep = 0; 
    }

    public void EnableAttack0HitBox() { if (attack0HitBox != null) attack0HitBox.SetActive(true); }
    public void DisableAttack0HitBox() { if (attack0HitBox != null) attack0HitBox.SetActive(false); }
    public void EnableAttack1HitBox() { if (attack1HitBox != null) attack1HitBox.SetActive(true); }
    public void DisableAttack1HitBox() { if (attack1HitBox != null) attack1HitBox.SetActive(false); }

    void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }

        // 红色/蓝色的判定框可视化
        DrawHitBoxGizmo(attack0HitBox, Color.red);
        DrawHitBoxGizmo(attack1HitBox, Color.blue);
    }

    void DrawHitBoxGizmo(GameObject hitBox, Color activeColor)
    {
        if (hitBox == null) return;
        BoxCollider box = hitBox.GetComponent<BoxCollider>();
        if (box != null)
        {
            Gizmos.color = hitBox.activeSelf ? activeColor : new Color(activeColor.r, activeColor.g, activeColor.b, 0.2f);
            Gizmos.DrawCube(hitBox.transform.position + box.center, box.size);
        }
    }
}