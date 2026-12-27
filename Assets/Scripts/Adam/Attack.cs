using UnityEngine;

public class Attack : MonoBehaviour
{
    public float damage = 1f;
    public bool isPlayerAttack;

    [Header("攻击者本体（用于计算击退方向）")]
    public Transform owner;

    [Header("攻击源标识")]
    public string hitSourceID = "Punch";

    [Header("强制播放受伤动画")]
    public bool forcePlayHit = false;

    [Header("调试")]
    public bool debugLog = true;

    private void OnTriggerEnter(Collider other)
    {
        if (debugLog)
            Debug.Log($"<color=white>[Attack] OnTriggerEnter: other={other.name}, Tag={other.tag}, isPlayerAttack={isPlayerAttack}, 来源={hitSourceID}, 强制={forcePlayHit}, 时间={Time.time:F2}</color>", other);

        // ★ 击退方向 = 攻击者本体 → 被击者
        Vector3 attackerPos = (owner != null) ? owner.position : transform.position;
        Vector3 dir = other.transform.position - attackerPos;
        dir.y = 0;
        dir.z = 0;

        if (dir.sqrMagnitude < 0.0001f)
        {
            Vector3 facing = (owner != null) ? owner.right : transform.right;
            dir = facing;
        }
        dir.Normalize();

        // 玩家攻击敌人
        if (isPlayerAttack && other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TookDamage(damage, dir, hitSourceID, forcePlayHit);
                if (debugLog)
                    Debug.Log($"<color=lime><b>[Attack] 玩家的{hitSourceID}打中敌人！方向={dir}</b></color>", other);
            }
        }
        // 敌人攻击玩家
        else if (!isPlayerAttack && other.CompareTag("Player"))
        {
            Player player = other.GetComponent<Player>();
            if (player != null)
            {
                player.TookDamage(damage, dir);
                if (debugLog)
                    Debug.Log($"<color=orange><b>[Attack] 敌人打中玩家！方向={dir}</b></color>", other);
            }
        }
    }
}