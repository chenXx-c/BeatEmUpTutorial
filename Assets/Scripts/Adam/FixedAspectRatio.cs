using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FixedAspectRatio : MonoBehaviour
{
    [Header("目标宽高比")]
    [Tooltip("16:10 就填 16 和 10")]
    public float targetWidth = 16f;
    public float targetHeight = 10f;

    [Header("是否持续监测屏幕尺寸变化")]
    public bool watchResolution = true;

    private Camera cam;
    private int lastScreenWidth;
    private int lastScreenHeight;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        ApplyAspect();
    }

    void Update()
    {
        if (!watchResolution) return;

        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            ApplyAspect();
        }
    }

    void ApplyAspect()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        float targetAspect = targetWidth / targetHeight;
        float screenAspect = (float)Screen.width / Screen.height;

        // scaleHeight = 1 表示屏幕宽度正好适配目标比例
        // scaleWidth  = 1 表示屏幕高度正好适配目标比例
        float scaleHeight = screenAspect / targetAspect;
        float scaleWidth = targetAspect / screenAspect;

        if (scaleHeight < 1f)
        {
            // 屏幕比目标更宽 → 左右加黑边
            cam.rect = new Rect(
                (1f - scaleHeight) / 2f,
                0f,
                scaleHeight,
                1f);
        }
        else if (scaleWidth < 1f)
        {
            // 屏幕比目标更高 → 上下加黑边
            cam.rect = new Rect(
                0f,
                (1f - scaleWidth) / 2f,
                1f,
                scaleWidth);
        }
        else
        {
            // 正好匹配
            cam.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}
