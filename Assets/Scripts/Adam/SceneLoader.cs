using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [Header("下一个场景的名字（必须和 Build Settings 里一致）")]
    public string nextSceneName = "CharacterSelect";

    [Header("额外延迟（秒）")]
    public float extraDelay = 0f;

    [Header("调试")]
    public bool debugLog = true;

    // 供动画事件调用
    public void LoadNextScene()
    {
        if (debugLog)
            Debug.Log($"<color=cyan>[SceneLoader]</color> 准备切换到 {nextSceneName}", this);

        if (extraDelay > 0f)
            Invoke(nameof(DoLoad), extraDelay);
        else
            DoLoad();
    }

    void DoLoad()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogError("[SceneLoader] nextSceneName 为空！", this);
            return;
        }
        SceneManager.LoadScene(nextSceneName);
    }
}