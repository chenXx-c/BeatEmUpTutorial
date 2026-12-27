using UnityEngine;

public class Boomerang : MonoBehaviour
{
    [Header("飞行参数")]
    public float flyOutSpeed = 8f;
    public float spinSpeed = 720f;

    [Tooltip("飞出阶段最长持续时间，超过就自动销毁")]
    public float maxFlyOutTime = 2.0f;

    [Header("追踪")]
    [Tooltip("飞出阶段是否追踪玩家的实时位置")]
    public bool trackPlayerOnFlyOut = true;

    [Tooltip("不追踪玩家时，沿初始方向飞出的固定距离")]
    public float flyOutDistance = 6f;

    [Header("伤害")]
    public float damage = 1f;
    public string hitSourceID = "Boomerang";
    public float hitInvincibilityTime = 0.3f;

    [Header("生命周期")]
    [Tooltip("飞镖存活最长时间（保底销毁）")]
    public float maxLifetime = 5f;

    [Header("击中玩家后立即销毁")]
    public bool destroyOnHitPlayer = true;

    [Header("调试")]
    public bool debugLog = true;

    private Vector3 startPos;
    private float lifeTimer;
    private float flyOutTimer;
    private float nextHitTime;
    private Transform playerTransform;

    void Start()
    {
        startPos = transform.position;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerTransform = p.transform;

        lifeTimer = 0f;
        flyOutTimer = 0f;

        if (debugLog)
            Debug.Log($"<color=cyan>[Boomerang]</color> 生成: start={startPos}, 玩家={(playerTransform != null ? playerTransform.name : "None")}", this);
    }

    void Update()
    {
        lifeTimer += Time.deltaTime;
        if (lifeTimer >= maxLifetime)
        {
            if (debugLog) Debug.Log("<color=orange>[Boomerang]</color> 超时销毁", this);
            Destroy(gameObject);
            return;
        }

        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        flyOutTimer += Time.deltaTime;

        Vector3 targetPos;
        if (trackPlayerOnFlyOut && playerTransform != null)
        {
            targetPos = playerTransform.position;
            targetPos.z = transform.position.z;
        }
        else
        {
            targetPos = startPos + transform.right * flyOutDistance;
        }

        transform.position = Vector3.MoveTowards(
            transform.position, targetPos, flyOutSpeed * Time.deltaTime);

        bool reachedTarget = Vector3.Distance(transform.position, targetPos) < 0.3f;
        bool timedOut = flyOutTimer >= maxFlyOutTime;

        if (reachedTarget || timedOut)
        {
            if (debugLog)
                Debug.Log($"<color=cyan>[Boomerang]</color> 飞出结束，销毁（reachedTarget={reachedTarget}, timedOut={timedOut}）", this);
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (Time.time < nextHitTime) return;

        Player player = other.GetComponent<Player>();
        if (player == null) return;

        nextHitTime = Time.time + hitInvincibilityTime;

        Vector3 dir = (other.transform.position - transform.position).normalized;
        dir.y = 0; dir.z = 0;
        if (dir.sqrMagnitude < 0.0001f) dir = transform.right;
        dir.Normalize();

        player.TookDamage(damage, dir);

        if (debugLog)
            Debug.Log($"<color=lime><b>[Boomerang]</b></color> 命中玩家！方向={dir}", other);

        if (destroyOnHitPlayer)
        {
            if (debugLog) Debug.Log("<color=orange>[Boomerang]</color> 击中玩家，立即销毁", this);
            Destroy(gameObject);
        }
    }
}