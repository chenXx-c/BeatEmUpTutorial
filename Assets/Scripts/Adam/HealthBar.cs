using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public Image fillImage;          // 拖入 HealthBarFill
    public Gradient gradient;        // 可选：血条颜色渐变

    public void SetHealth(float current, float max)
    {
        Debug.Log($"<color=cyan>[HealthBar]</color> SetHealth: {current}/{max} = {(current / max):P0}", this);
        Debug.Log($"<color=cyan>[HealthBar]</color> color={fillImage.color}, gradient={(gradient != null ? "存在" : "None")}", this);
        if (fillImage == null)
        {
            Debug.LogError("[HealthBar] fillImage 为空！", this);
            return;
        }

        float percent = Mathf.Clamp01(current / max);
        fillImage.fillAmount = percent;
        Debug.Log($"<color=cyan>[HealthBar]</color> fillAmount = {fillImage.fillAmount:F2}", this);
    }
}