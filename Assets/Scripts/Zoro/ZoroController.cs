using UnityEngine;
using System.Collections.Generic; // ★ 引入泛型，用于瞬移路径伤害去重

public class ZoroController : MonoBehaviour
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
    public GameObject attack3HitBox;

    [Header("★ 瞬移攻击设置")]
    public float dashDistance = 5f;    
    public LayerMask enemyLayer;       
    public LayerMask wallLayer;        

    [Header("地面检测")]
    public Transform groundCheck;
    public float checkRadius = 0.1f;
    public LayerMask groundLayer;

    private Rigidbody rb;
    private Animator anim;
    private bool isGrounded;
    private float moveInputX; 
    private float moveInputZ; 
    
    // 记录角色当前的视觉朝向（世界方向）
    private Vector3 facingDir = Vector3.right; 

    private bool hasIsGroundParam;
    private bool hasSpeedParam;
    private bool hasJumpParam;
    private bool hasAttack0Param;
    private bool hasAttack1Param;
    private bool hasAttack3Param;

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
        hasAttack3Param = HasParam("Attack3");

        InitHitBox(attack0HitBox, "Attack0");
        InitHitBox(attack1HitBox, "Attack1");
        InitHitBox(attack3HitBox, "Attack3"); 
    }

    void InitHitBox(GameObject hitBox, string name)
    {
        if (hitBox != null)
        {
            hitBox.SetActive(false);
            
            Collider col = hitBox.GetComponent<Collider>();
            if (col == null) Debug.LogError($"[{name} HitBox] 缺少 Collider 组件！", hitBox);
            else if (!col.isTrigger) Debug.LogError($"[{name} HitBox] Collider 的 IsTrigger 没有勾选！", hitBox);

            Attack atk = hitBox.GetComponent<Attack>();
            if (atk != null) atk.isPlayerAttack = true; 
            else Debug.LogError($"[{name} HitBox] 物体上没有挂载 Attack 脚本！", hitBox);
        }
    }

    bool HasParam(string name)
    {
        foreach (var p in anim.parameters) if (p.name == name) return true;
        return false;
    }

    void Update()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(groundCheck.position, checkRadius, groundLayer);
            if (hasIsGroundParam) anim.SetBool("IsGround", isGrounded);
        }

        moveInputX = Input.GetAxisRaw("Horizontal");
        moveInputZ = Input.GetAxisRaw("Vertical");

        if (isAttacking)
        {
            attackLockTimer -= Time.deltaTime;
            if (attackLockTimer <= 0) EndAttack();
        }

        if (Input.GetButtonDown("Jump") && isGrounded && !isAttacking)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            if (hasJumpParam) anim.SetTrigger("Jump");
        }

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

        if (!isAttacking)
        {
            if (Mathf.Abs(moveInputX) > 0.1f)
            {
                facingDir = moveInputX > 0 ? Vector3.right : Vector3.left;
                if (moveInputX > 0) 
                    transform.eulerAngles = new Vector3(0, 180, 0); 
                else if (moveInputX < 0) 
                    transform.eulerAngles = new Vector3(0, 0, 0);   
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
            Debug.Log("<color=orange>[Zoro]</color> 执行攻击第一段 (Attack0)");
        }
        else if (comboStep == 1 && hasAttack1Param)
        {
            anim.SetTrigger("Attack1");
            comboStep = 2;
            isAttacking = true;
            attackLockTimer = attackLockTime; 
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            lastAttackTime = Time.time;
            Debug.Log("<color=orange>[Zoro]</color> 执行攻击第二段 (Attack1)");
        }
        else if (comboStep == 2 && hasAttack3Param)
        {
            anim.SetTrigger("Attack3");
            comboStep = 3;
            isAttacking = true;
            attackLockTimer = attackLockTime; 
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
            lastAttackTime = Time.time;
            Debug.Log("<color=orange>[Zoro]</color> 执行攻击第三段 (Attack3 - 瞬移)");
        }
    }

    // ★ 核心修复：瞬移并对路径上的敌人造成真实伤害
    public void DashAndDamage()
    {
        Vector3 dashDir = facingDir; 

        float stepDistance = 0.5f; 
        float currentDist = 0f;
        float actualDashDistance = dashDistance; 

        // ★ 使用 List 记录本次瞬移过程中已经打过的敌人，防止一次瞬移多次扣血
        List<GameObject> hitEnemies = new List<GameObject>();

        while (currentDist < dashDistance)
        {
            Vector3 checkPos = transform.position + dashDir * currentDist;
            
            // 墙壁检测
            if (Physics.Raycast(checkPos, dashDir, out RaycastHit wallHit, stepDistance, wallLayer))
            {
                actualDashDistance = currentDist - 0.1f;
                Debug.Log($"<color=red>[Zoro]</color> 前方有墙，在 {actualDashDistance} 米处停下！");
                break;
            }

            // 敌人路径伤害检测
            RaycastHit[] hits = Physics.RaycastAll(checkPos, dashDir, stepDistance, enemyLayer);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.gameObject != gameObject && !hitEnemies.Contains(hit.collider.gameObject))
                {
                    hitEnemies.Add(hit.collider.gameObject); // 记录已打过的敌人

                    // ★ 关键修复：调用敌人的真实扣血方法
                    Enemy enemyScript = hit.collider.GetComponent<Enemy>();
                    if (enemyScript != null)
                    {
                        // 这里假设你的 Enemy.TookDamage 参数是 (伤害值, 击退方向, 伤害来源, 是否强制)
                        enemyScript.TookDamage(10f, dashDir, "Punch", true); 
                        Debug.Log($"<color=red>[Zoro]</color> 瞬移路径击中敌人: {hit.collider.name}，造成真实伤害！");
                    }
                    else
                    {
                        Debug.LogWarning($"<color=yellow>[Zoro]</color> 射线击中了 {hit.collider.name}，但它身上没有挂载 Enemy 脚本！");
                    }
                }
            }
            currentDist += stepDistance;
        }

        // 执行瞬移
        transform.position += dashDir * actualDashDistance;
        Debug.Log($"<color=yellow>[Zoro]</color> 瞬移发动！方向={dashDir}，移动距离：{actualDashDistance}");
    }

    public void EndAttack()
    {
        if (!isAttacking) return;

        if (comboQueued && comboStep == 1) { comboQueued = false; ExecuteAttack(); return; }
        if (comboQueued && comboStep == 2) { comboQueued = false; ExecuteAttack(); return; }

        isAttacking = false;
        comboQueued = false;
        comboStep = 0; 
        Debug.Log("<color=green>[Zoro]</color> 攻击结束，解除移动锁！");
    }

    // ★★★ 动画事件调用区 ★★★
    public void EnableAttack0HitBox() 
    { 
        if (attack0HitBox != null) { attack0HitBox.SetActive(true); Debug.Log("<color=yellow>[Zoro]</color> Attack0 判定框【开启】！"); } 
    }
    public void DisableAttack0HitBox() 
    { 
        if (attack0HitBox != null) { attack0HitBox.SetActive(false); Debug.Log("<color=yellow>[Zoro]</color> Attack0 判定框【关闭】！"); } 
    }
    public void EnableAttack1HitBox() 
    { 
        if (attack1HitBox != null) { attack1HitBox.SetActive(true); Debug.Log("<color=yellow>[Zoro]</color> Attack1 判定框【开启】！"); } 
    }
    public void DisableAttack1HitBox() 
    { 
        if (attack1HitBox != null) { attack1HitBox.SetActive(false); Debug.Log("<color=yellow>[Zoro]</color> Attack1 判定框【关闭】！"); } 
    }
    public void EnableAttack3HitBox() 
    { 
        if (attack3HitBox != null) { attack3HitBox.SetActive(true); Debug.Log("<color=yellow>[Zoro]</color> Attack3 判定框【开启】！"); }  
    }
    public void DisableAttack3HitBox() 
    { 
        if (attack3HitBox != null) { attack3HitBox.SetActive(false); Debug.Log("<color=yellow>[Zoro]</color> Attack3 判定框【关闭】！"); } 
    } 

    void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }

        DrawHitBoxGizmo(attack0HitBox, Color.red);
        DrawHitBoxGizmo(attack1HitBox, Color.blue);
        DrawHitBoxGizmo(attack3HitBox, Color.green);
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