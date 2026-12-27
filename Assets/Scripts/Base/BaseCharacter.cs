using UnityEngine;

public abstract class BaseCharacter : MonoBehaviour
{
    [Header("基础移动与物理")]
    public float walkSpeed = 2f;
    public float runSpeed = 5f;
    public float jumpForce = 400f;

    [Header("地面检测")]
    public Transform groundCheck;
    public float checkRadius = 0.1f;
    public LayerMask groundLayer;

    protected Rigidbody rb;
    protected Animator anim;
    protected bool isGrounded;
    protected float moveInput;

    // 缓存动画参数
    protected bool hasIsGroundParam;
    protected bool hasSpeedParam;
    protected bool hasJumpParam;

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();

        // ★ 自动查找名为 "GroundCheck" 的子物体
        if (groundCheck == null)
        {
            groundCheck = transform.Find("GroundCheck");
        }

        if (rb == null)
        {
            Debug.LogError($"[{gameObject.name}] 缺少 Rigidbody 组件！", this);
            enabled = false; return;
        }
        if (anim == null)
        {
            Debug.LogError($"[{gameObject.name}] 缺少 Animator 组件！", this);
            enabled = false; return;
        }
        if (groundCheck == null)
        {
            Debug.LogError($"[{gameObject.name}] 请在 Inspector 面板中给 Ground Check 拖拽赋值！", this);
            enabled = false; return;
        }

        // 防止 Rigidbody 导致角色模型摔倒
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        // 缓存参数
        hasIsGroundParam = HasParam("IsGround");
        hasSpeedParam = HasParam("Speed");
        hasJumpParam = HasParam("Jump");
    }

    protected bool HasParam(string name)
    {
        foreach (var p in anim.parameters) if (p.name == name) return true;
        return false;
    }

    protected virtual void Update()
    {
        if (!enabled) return;

        // 1. 地面检测
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(groundCheck.position, checkRadius, groundLayer);
            if (hasIsGroundParam) anim.SetBool("IsGround", isGrounded);
        }

        // 2. 获取输入
        moveInput = Input.GetAxisRaw("Horizontal");

        // 3. 调用子类重写的跳跃、攻击、翻转逻辑
        HandleJump();
        HandleAttack();
        HandleFacing();
    }

    protected virtual void FixedUpdate()
    {
        if (!enabled) return;
        ApplyMovement();
    }

    // 默认移动逻辑，子类可重写
    protected virtual void ApplyMovement()
    {
        float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;
        rb.velocity = new Vector3(moveInput * currentSpeed, rb.velocity.y, 0);
        if (hasSpeedParam) anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
    }

    // 以下三个方法必须由子类重写
    protected abstract void HandleJump();
    protected abstract void HandleAttack();
    protected abstract void HandleFacing();

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }
    }
}