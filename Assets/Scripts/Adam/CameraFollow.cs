using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("★ 死区（屏幕中间不跟随的区域）")]
    [Range(0f, 0.9f)]
    public float deadZoneWidthPercent = 0.3f;

    [Header("平滑")]
    public float xSmooth = 5f;
    public float ySmooth = 8f;

    [Header("Y 轴跟随")]
    public bool followY = false;
    public float yOffset = 0f;

    [Header("全局边界（相机中心的坐标范围）")]
    public Vector2 minXAndY = new Vector2(-999f, -999f);
    public Vector2 maxXAndY = new Vector2(999f, 999f);

    [Header("把 Player 拖到这里")]
    public Transform m_Player;

    [Header("★ 右边缘 X 上限（会被 EnemySpawner 动态设置）")]
    public float maxRightEdgeX = 999f;

    private Camera cam;
    private float currentY;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        currentY = transform.position.y;
    }

    private void LateUpdate()
    {
        if (m_Player == null) return;
        TrackPlayer();
    }

    private void TrackPlayer()
    {
        float halfWidth = GetCameraHalfWidth();
        float deadZoneHalf = halfWidth * (deadZoneWidthPercent * 0.5f);

        float cameraX = transform.position.x;
        float playerX = m_Player.position.x;
        float dx = playerX - cameraX;

        float targetX = cameraX;

        if (Mathf.Abs(dx) > deadZoneHalf)
        {
            float edgeOffset = Mathf.Sign(dx) * deadZoneHalf;
            targetX = playerX - edgeOffset;
        }

        // 计算 centerMaxX
        float centerMaxX = maxRightEdgeX - halfWidth;
        centerMaxX = Mathf.Min(centerMaxX, maxXAndY.x);

        // ★ 防止 min > max 导致抖动
        float safeMinX = Mathf.Min(minXAndY.x, centerMaxX);
        float safeMinY = Mathf.Min(minXAndY.y, maxXAndY.y);

        targetX = Mathf.Clamp(targetX, safeMinX, centerMaxX);

        float newX = Mathf.Lerp(cameraX, targetX, xSmooth * Time.deltaTime);

        float newY = currentY;
        if (followY)
        {
            float targetY = m_Player.position.y + yOffset;
            targetY = Mathf.Clamp(targetY, safeMinY, maxXAndY.y);
            newY = Mathf.Lerp(currentY, targetY, ySmooth * Time.deltaTime);
        }
        currentY = newY;

        transform.position = new Vector3(newX, newY, transform.position.z);
    }

    float GetCameraHalfWidth()
    {
        if (cam == null) return 0f;

        if (cam.orthographic)
            return cam.orthographicSize * cam.aspect;

        float distance = Mathf.Abs(cam.transform.position.z);
        float height = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        return height * cam.aspect * 0.5f;
    }

    public void SetMaxRightEdgeX(float x)
    {
        maxRightEdgeX = x;
    }
}