using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("敌人预制体")]
    public GameObject enemyPrefab;

    [Header("生成数量")]
    public int enemyCount = 3;

    [Header("生成位置")]
    public float spawnRadiusMin = 3f;
    public float spawnRadiusMax = 6f;
    public float spawnYOffset = 0f;

    [Header("触发条件")]
    public float triggerRadius = 5f;
    public bool triggerOnce = true;

    [Header("生成延迟")]
    public float spawnDelay = 0f;
    public float spawnInterval = 0.2f;

    [Header("★ 封锁玩家前进")]
    [Tooltip("生成敌人后，玩家能走到的最右 X 位置")]
    public float playerMaxXWhileFighting = -5f;

    [Tooltip("敌人清空后，玩家能走到的最右 X 位置")]
    public float playerMaxXAfterClear = 999f;

    [Header("★ 摄像机限制")]
    public CameraFollow cameraFollow;

    [Header("调试")]
    public bool debugLog = true;
    public bool drawGizmos = true;

    private bool hasTriggered = false;
    private bool unlocked = false;
    private int spawnedCount = 0;
    private Transform player;
    private float spawnTimer;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
        else
            Debug.LogError("<color=red>[EnemySpawner]</color> 找不到 Tag=Player 的物体！", this);

        if (enemyPrefab == null)
            Debug.LogError("<color=red>[EnemySpawner]</color> enemyPrefab 没有赋值！", this);

        if (cameraFollow == null)
            cameraFollow = FindObjectOfType<CameraFollow>();
    }

    void Update()
    {
        if (player == null) return;

        // 触发检测
        if (!hasTriggered)
        {
            float dx = player.position.x - transform.position.x;
            float dz = player.position.z - transform.position.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist <= triggerRadius) Trigger();
        }

        // 敌人清空检测
        if (hasTriggered && !unlocked && spawnedCount >= enemyCount)
        {
            GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
            if (enemies.Length == 0)
            {
                unlocked = true;

                Player playerScript = player.GetComponent<Player>();
                if (playerScript != null)
                    playerScript.maxXLimit = playerMaxXAfterClear;

                // ★ 解锁摄像机
                if (cameraFollow != null)
                    cameraFollow.SetMaxRightEdgeX(playerMaxXAfterClear);

                Debug.Log($"<color=green>[EnemySpawner]</color> 敌人已清空，玩家和摄像机都可以继续前进！", this);
            }
        }
    }

    void Trigger()
    {
        if (hasTriggered) return;
        hasTriggered = true;
        spawnedCount = 0;
        spawnTimer = spawnDelay;

        Player playerScript = player.GetComponent<Player>();
        if (playerScript != null)
        {
            playerScript.maxXLimit = playerMaxXWhileFighting;
            Debug.Log($"<color=orange>[EnemySpawner]</color> 玩家 X 上限设为 {playerMaxXWhileFighting}", this);
        }

        // ★ 锁摄像机（右边缘对齐玩家上限）
        if (cameraFollow != null)
        {
            cameraFollow.SetMaxRightEdgeX(playerMaxXWhileFighting);
            Debug.Log($"<color=orange>[EnemySpawner]</color> 摄像机右边缘上限设为 {playerMaxXWhileFighting}", this);
        }

        if (debugLog)
            Debug.Log($"<color=green>[EnemySpawner]</color> 触发！准备生成 {enemyCount} 个敌人", this);
    }

    void FixedUpdate()
    {
        if (!hasTriggered) return;
        if (spawnedCount >= enemyCount) return;

        spawnTimer -= Time.fixedDeltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnOne();
            spawnedCount++;
            spawnTimer = spawnInterval;
        }
    }

    void SpawnOne()
    {
        if (enemyPrefab == null || player == null) return;

        float angle = Random.Range(0f, 360f);
        float radius = Random.Range(spawnRadiusMin, spawnRadiusMax);
        float rad = angle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(
            Mathf.Cos(rad) * radius,
            0f,
            Mathf.Sin(rad) * radius);

        Vector3 pos = player.position + offset;
        pos.y = player.position.y + spawnYOffset;

        GameObject enemy = Instantiate(enemyPrefab, pos, Quaternion.identity);
        enemy.name = $"Enemy_{spawnedCount}";
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;

        Gizmos.color = new Color(0f, 1f, 0f, 0.25f);
        Gizmos.DrawSphere(transform.position, triggerRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, triggerRadius);

        // 玩家 X 上限（红线）
        Gizmos.color = Color.red;
        Vector3 lockLine1 = new Vector3(playerMaxXWhileFighting, transform.position.y - 5f, 0);
        Vector3 lockLine2 = new Vector3(playerMaxXWhileFighting, transform.position.y + 5f, 0);
        Gizmos.DrawLine(lockLine1, lockLine2);
    }
}