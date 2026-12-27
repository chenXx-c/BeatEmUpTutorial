using UnityEngine;
using UnityEngine.SceneManagement;

public class PressAnyKeyToContinue : MonoBehaviour
{
    [Header("按键后进入的下一个场景")]
    public string nextSceneName = "character menu";

    [Header("按键提示（可选）")]
    public GameObject hintObject;    // 比如 "按任意键继续" 的 UI

    [Header("提示闪烁")]
    public bool blinkHint = true;
    public float blinkSpeed = 1.5f;

    [Header("延迟响应（防止进入瞬间误触）")]
    public float inputDelay = 0.5f;

    [Header("调试")]
    public bool debugLog = true;

    private float timer;
    private bool ready = false;

    void Start()
    {
        timer = inputDelay;

        if (hintObject != null)
            hintObject.SetActive(true);
    }

    void Update()
    {
        // 等待一小段时间再接受输入，防止场景加载瞬间的按键误触
        if (!ready)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) ready = true;
            return;
        }

        // 提示闪烁
        if (blinkHint && hintObject != null)
        {
            float a = Mathf.PingPong(Time.time * blinkSpeed, 1f);
            var canvasGroup = hintObject.GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = a;
        }

        // ★ 检测任意键
        if (Input.anyKeyDown)
        {
            if (debugLog)
                Debug.Log("<color=cyan>[PressAnyKey]</color> 检测到按键，进入 {nextSceneName}", this);

            SceneManager.LoadScene(nextSceneName);
        }
    }
}