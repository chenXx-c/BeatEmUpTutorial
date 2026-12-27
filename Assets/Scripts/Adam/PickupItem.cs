using UnityEngine;

public abstract class PickupItem : MonoBehaviour
{
    [Header("清理附近重复物品")]
    public bool clearDuplicates = true;
    public float duplicateRadius = 0.5f;

    [Header("拾取音效（可选）")]
    public AudioClip pickupSound;

    [Header("拾取特效（可选）")]
    public GameObject pickupEffect;

    [Header("浮动动画")]
    public bool doFloat = true;
    public float floatSpeed = 2f;
    public float floatAmount = 0.2f;

    [Header("调试")]
    public bool debugLog = true;

    protected Vector3 startPos;
    protected bool pickedUp = false;

    protected virtual void Start()
    {
        startPos = transform.position;

        Collider col = GetComponent<Collider>();
        if (col == null)
            Debug.LogError($"[{GetType().Name}] 缺少 Collider！", this);
        else if (!col.isTrigger)
        {
            col.isTrigger = true;
            Debug.LogWarning($"[{GetType().Name}] Collider 自动设为 IsTrigger", this);
        }
    }

    protected virtual void Update()
    {
        if (doFloat && !pickedUp)
        {
            float newY = startPos.y + Mathf.Sin(Time.time * floatSpeed) * floatAmount;
            transform.position = new Vector3(startPos.x, newY, startPos.z);
        }
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (pickedUp) return;
        if (!other.CompareTag("Player")) return;

        Player player = other.GetComponent<Player>();
        if (player == null) return;

        // ★ 调用子类重写的判断逻辑（是否能拾取）
        if (!CanPickup(player)) return;

        pickedUp = true;

        // ★ 调用子类重写的拾取逻辑（拾取具体做了什么）
        OnPickup(player);

        // 基类通用逻辑：播放音效、特效、清理重复、销毁自身
        PlayPickupSound();
        if (pickupEffect != null)
            Instantiate(pickupEffect, transform.position, Quaternion.identity);

        if (clearDuplicates)
            ClearNearbyDuplicates();

        // 隐藏所有 Sprite 和 Collider
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false;

        Destroy(transform.root.gameObject);
    }

    // ★ 子类必须重写：判断能否拾取（比如满血不捡鸡腿，有武器不捡武器）
    protected abstract bool CanPickup(Player player);

    // ★ 子类必须重写：拾取时的具体效果（加血 / 装备武器）
    protected abstract void OnPickup(Player player);

    protected virtual void ClearNearbyDuplicates()
    {
        // 查找场景中所有 PickupItem
        PickupItem[] all = FindObjectsOfType<PickupItem>();
        foreach (var other in all)
        {
            if (other == this) continue;
            if (other.pickedUp) continue;
            
            // ★ 关键：只清理跟自己类型完全相同的物品（防止鸡腿把武器清理了）
            if (other.GetType() != GetType()) continue;

            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist <= duplicateRadius)
            {
                if (debugLog)
                    Debug.Log($"<color=yellow>[{GetType().Name}]</color> 销毁附近重复物品 {other.name}", this);

                other.pickedUp = true;
                Destroy(other.transform.root.gameObject);
            }
        }
    }

    protected void PlayPickupSound()
    {
        if (pickupSound != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(pickupSound);
            else
                AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPickup();
    }

    protected virtual void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
        Gizmos.DrawSphere(transform.position, duplicateRadius);
    }
}