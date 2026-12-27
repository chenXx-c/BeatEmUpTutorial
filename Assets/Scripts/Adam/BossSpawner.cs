using UnityEngine;

public class BossSpawner : MonoBehaviour
{
    [Header("Boss 预制体")]
    public GameObject bossPrefab;

    [Header("生成位置")]
    [Tooltip("Boss 生成的世界坐标（Y 会被玩家高度覆盖）")]
    public Vector3 spawnPosition = new Vector3(20f, 0f, 0f);

    [Tooltip("是否用玩家的 Y 坐标作为 Boss 高度")]
    public bool usePlayerY = true;

    [Header("触发条件")]
    [Tooltip("玩家进入这个距离才生成 Boss")]
    public float triggerRadius = 5f;

    [Tooltip("是否只触发一次")]
    public bool triggerOnce = true;

    [Header("延迟")]
    [Tooltip("触发后延迟多少秒生成")]
    public float spawnDelay = 0f;

    [Header("★ 封锁玩家前进")]
    [Tooltip("Boss 战斗中，玩家能走到的最右 X 位置")]
    public float playerMaxXWhileFighting = -5f;

    [Tooltip("Boss 死亡后，玩家能走到的最右 X 位置")]
    public float playerMaxXAfterClear = 999f;

    [Header("★ 摄像机限制")]
    public CameraFollow cameraFollow;

    [Header("调试")]
    public bool debugLog = true;
    public bool drawGizmos = true;

    private bool hasTriggered = false;
    private bool bossDead = false;
    private Transform player;
    private GameObject spawnedBoss;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
        else Debug.LogError("BossSpawner: 找不到 Tag=Player 的物体！");

        if (bossPrefab == null)
            Debug.LogError("BossSpawner: bossPrefab 没有赋值！", this);

        // 自动找摄像机
        if (cameraFollow == null)
            cameraFollow = FindObjectOfType<CameraFollow>();
    }

    void Update()
    {
        if (hasTriggered && triggerOnce && bossDead) return;
        if (player == null) return;

        float dist = Vector2.Distance(
            new Vector2(player.position.x, player.position.z),
            new Vector2(transform.position.x, transform.position.z));

        // 触发检测
        if (!hasTriggered && dist <= triggerRadius)
        {
            Trigger();
        }

        // ★ Boss 死亡检测
        if (hasTriggered && !bossDead && spawnedBoss != null)
        {
            // 如果 spawnedBoss 已经被销毁（Destroy），说明它死了
            if (spawnedBoss == null)
            {
                OnBossDefeated();
            }
        }
    }

    void Trigger()
    {
        if (hasTriggered && triggerOnce) return;
        hasTriggered = true;

        // ★ 锁定玩家 X 上限
        Player playerScript = player.GetComponent<Player>();
        if (playerScript != null)
        {
            playerScript.maxXLimit = playerMaxXWhileFighting;
            if (debugLog)
                Debug.Log($"<color=orange>[BossSpawner]</color> 玩家 X 上限设为 {playerMaxXWhileFighting}", this);
        }

        // ★ 锁定摄像机右边缘
        if (cameraFollow != null)
        {
            cameraFollow.SetMaxRightEdgeX(playerMaxXWhileFighting);
            if (debugLog)
                Debug.Log($"<color=orange>[BossSpawner]</color> 摄像机右边缘上限设为 {playerMaxXWhileFighting}", this);
        }

        if (spawnDelay > 0f)
            Invoke(nameof(SpawnBoss), spawnDelay);
        else
            SpawnBoss();
    }

    void SpawnBoss()
    {
        if (bossPrefab == null) return;

        Vector3 pos = spawnPosition;
        if (usePlayerY && player != null)
            pos.y = player.position.y;

        spawnedBoss = Instantiate(bossPrefab, pos, Quaternion.identity);
        Debug.Log($"<color=orange>[生成] {name} Instantiate，调用栈=\n{System.Environment.StackTrace}</color>", this);
        spawnedBoss.name = "Boss";

        // ★ 播放 Boss 战斗音乐
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayBossMusic();

        if (debugLog)
            Debug.Log($"<color=magenta>[BossSpawner]</color> Boss 已生成 at {pos}（玩家Y={player.position.y}）", spawnedBoss);
    }

    // ★ Boss 死亡后解锁
    void OnBossDefeated()
    {
        bossDead = true;

        Player playerScript = player.GetComponent<Player>();
        if (playerScript != null)
            playerScript.maxXLimit = playerMaxXAfterClear;

        if (cameraFollow != null)
            cameraFollow.SetMaxRightEdgeX(playerMaxXAfterClear);

        // ★ 播放胜利音乐
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayVictoryMusic();

        if (debugLog)
            Debug.Log($"<color=green>[BossSpawner]</color> Boss 已被击败，玩家和摄像机解锁！", this);
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;

        // 触发范围（绿圈）
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawSphere(transform.position, triggerRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, triggerRadius);

        // Boss 生成位置（红球）
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(spawnPosition, 0.5f);
        Gizmos.DrawLine(transform.position, spawnPosition);

        // 玩家 X 上限（红线）
        Gizmos.color = Color.red;
        Vector3 lockLine1 = new Vector3(playerMaxXWhileFighting, transform.position.y - 5f, 0);
        Vector3 lockLine2 = new Vector3(playerMaxXWhileFighting, transform.position.y + 5f, 0);
        Gizmos.DrawLine(lockLine1, lockLine2);
    }
}