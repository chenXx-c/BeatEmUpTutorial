using UnityEngine;

public class WeaponPickup : PickupItem
{
    [Header("武器拾取设置")]
    [Tooltip("如果为true，玩家满武器时无法拾取")]
    public bool canPickupWhenArmed = false;

    // ★ 重写父类的判断逻辑
    protected override bool CanPickup(Player player)
    {
        if (player.hasWeapon && !canPickupWhenArmed)
        {
            if (debugLog) Debug.Log("<color=gray>[武器]</color> 玩家已持有武器，不拾取", this);
            return false;
        }
        return true;
    }

    // ★ 重写父类的拾取效果
    protected override void OnPickup(Player player)
    {
        // 让玩家装备武器（显示模型，切换武器动画状态）
        player.PickUpWeapon();
        
        // 播放玩家拾取动画
        player.PlayCatchAnimation();

        if (debugLog)
            Debug.Log($"<color=lime><b>[武器]</b></color> 玩家拾取了武器 {name}", this);
    }
}