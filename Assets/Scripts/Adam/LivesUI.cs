using UnityEngine;
using UnityEngine.UI;

public class LivesUI : MonoBehaviour
{
    [Header("显示方式")]
    public bool useText = true;

    [Header("Text 模式")]
    public Text livesText;
    public string prefix = "x ";

    [Header("Image 模式")]
    public Image[] lifeIcons;
    public Color activeColor = Color.white;
    public Color inactiveColor = new Color(1, 1, 1, 0.25f);

    public void SetLives(int lives)
    {
        int displayLives = Mathf.Max(0, lives);

        if (useText)
        {
            if (livesText != null)
                livesText.text = $"{prefix}{displayLives}";
        }
        else
        {
            for (int i = 0; i < lifeIcons.Length; i++)
            {
                if (lifeIcons[i] == null) continue;
                lifeIcons[i].color = (i < displayLives) ? activeColor : inactiveColor;
            }
        }

        Debug.Log($"<color=cyan>[LivesUI]</color> 命数更新为 {displayLives}");
    }
}