using UnityEngine;

public class HealthPickup : PickupItem
{
    [Header("回血设置")]
    public float healAmount = 20f;
    public bool canOverheal = false;

    // ★ 重写父类的判断逻辑
    protected override bool CanPickup(Player player)
    {
        if (!canOverheal && player.IsFullHealth())
        {
            if (debugLog) Debug.Log("<color=gray>[鸡腿]</color> 玩家满血，不拾取", this);
            return false;
        }
        return true;
    }

    // ★ 重写父类的拾取效果
    protected override void OnPickup(Player player)
    {
        player.Heal(healAmount);
        player.PlayCatchAnimation();

        if (debugLog)
            Debug.Log($"<color=lime><b>[鸡腿]</b></color> 玩家拾取鸡腿，恢复 {healAmount} 点生命", this);
    }
}