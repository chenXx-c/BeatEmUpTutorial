using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CharacterSelectMenu : MonoBehaviour
{
    [Header("★ 角色列表")]
    public GameObject[] characters;

    [Tooltip("每个角色对应的名字（用于 UI 显示）")]
    public string[] characterNames;

    [Header("★ 每个角色的 Idle 状态名")]
    public string[] idleStateNames = { "Adam Menu", "Axel Menu" };

    [Header("★ 每个角色的 Attack 状态名")]
    public string[] attackStateNames = { "Adam Menu Attack", "Axel Menu Attack" };

    [Header("★ 攻击动画时长（秒）")]
    [Tooltip("你的攻击动画播完需要几秒。看图里动画长度填，比如 0.4、0.6、1.0")]
    public float attackDuration = 0.6f;

    [Header("★ 攻击冷却（秒）")]
    public float attackCooldown = 0.7f;
    private float lastAttackTime = -999f;

    [Header("★ 背景音乐")]
    public AudioSource bgmSource;
    public AudioClip bgmClip;
    [Range(0f, 1f)] public float bgmVolume = 0.5f;

    [Header("★ 切换音效")]
    public AudioSource sfxSource;
    public AudioClip switchSound;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("★ 键盘控制（A / D 切换）")]
    public KeyCode prevKey = KeyCode.A;
    public KeyCode nextKey = KeyCode.D;

    [Header("★ 角色位置（可选）")]
    public bool autoPositionCharacters = true;
    public float characterSpacing = 3f;

    [Header("★ 选中高亮")]
    public Color selectedColor = Color.white;
    public Color unselectedColor = new Color(0.5f, 0.5f, 0.5f, 1f);

    [Header("★ UI 显示（可选）")]
    public Text nameText;
    public Text hintText;

    [Header("★ 确认进入游戏")]
    [Tooltip("按回车键进入的场景名，必须和 Build Settings 里一致")]
    public string gameSceneName = "Game";

    [Tooltip("每个角色对应的完整玩家预制体（用于在 Game 场景生成）")]
    public GameObject[] characterPrefabs;

    [Tooltip("进入 Game 场景前的延迟（秒）")]
    public float confirmDelay = 0.5f;

    [Tooltip("确认时播放的动画状态名（可选）。留空 = 不播")]
    public string confirmStateName = "";

    [Header("★ 调试")]
    public bool debugLog = true;

    private int currentIndex = 0;
    private Animator[] characterAnimators;
    private SpriteRenderer[] characterSprites;
    private bool isAttacking = false;
    private float attackTimer = 0f;
    private bool isConfirmed = false;

    public static CharacterSelectMenu Instance;

    void Awake() { Instance = this; }

    void Start()
    {
        InitAudio();
        InitCharacters();

        for (int i = 0; i < characters.Length; i++)
            ForceIdle(i);

        SelectCharacter(0, playSound: false);

        if (hintText != null)
            hintText.text = "A / D 切换角色，鼠标左键播放攻击，回车确认";
    }

    void Update()
    {
        // 已确认，忽略后续输入
        if (isConfirmed) return;

        // 攻击计时器
        if (isAttacking)
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                isAttacking = false;
                ForceIdle(currentIndex);
                if (debugLog)
                    Debug.Log($"<color=cyan>[CharacterSelect]</color> 攻击结束，切回 Idle", this);
            }
        }

        // A/D 切换
        if (Input.GetKeyDown(prevKey)) SelectPrev();
        if (Input.GetKeyDown(nextKey)) SelectNext();

        // 鼠标攻击（冷却防止连点）
        if (Input.GetMouseButtonDown(0) && !isAttacking && Time.time - lastAttackTime >= attackCooldown)
        {
            lastAttackTime = Time.time;
            PlayAttackOnCurrent();
        }

        // ★ 回车确认
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ConfirmSelection();
        }
    }

    void InitAudio()
    {
        if (bgmSource == null)
            bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

        if (bgmClip != null)
        {
            bgmSource.clip = bgmClip;
            bgmSource.Play();
        }

        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;
    }

    void InitCharacters()
    {
        if (characters == null || characters.Length == 0)
        {
            Debug.LogError("[CharacterSelect] characters 数组为空！", this);
            return;
        }

        characterAnimators = new Animator[characters.Length];
        characterSprites = new SpriteRenderer[characters.Length];

        for (int i = 0; i < characters.Length; i++)
        {
            if (characters[i] == null) continue;

            characterAnimators[i] = characters[i].GetComponent<Animator>();
            characterSprites[i] = characters[i].GetComponentInChildren<SpriteRenderer>();

            if (characterAnimators[i] == null)
                Debug.LogWarning($"[CharacterSelect] {characters[i].name} 上没有 Animator！", characters[i]);

            if (autoPositionCharacters)
            {
                float offset = (i - (characters.Length - 1) * 0.5f) * characterSpacing;
                Vector3 p = characters[i].transform.position;
                characters[i].transform.position = new Vector3(p.x + offset, p.y, p.z);
            }
        }
    }

    string GetIdleName(int index)
    {
        if (idleStateNames == null || index < 0 || index >= idleStateNames.Length) return "";
        return idleStateNames[index];
    }

    string GetAttackName(int index)
    {
        if (attackStateNames == null || index < 0 || index >= attackStateNames.Length) return "";
        return attackStateNames[index];
    }

    public void SelectPrev()
    {
        if (characters == null || characters.Length == 0) return;
        int newIndex = currentIndex - 1;
        if (newIndex < 0) newIndex = characters.Length - 1;
        SelectCharacter(newIndex, playSound: true);
    }

    public void SelectNext()
    {
        if (characters == null || characters.Length == 0) return;
        int newIndex = currentIndex + 1;
        if (newIndex >= characters.Length) newIndex = 0;
        SelectCharacter(newIndex, playSound: true);
    }

    public void SelectCharacter(int index, bool playSound)
    {
        if (characters == null || characters.Length == 0) return;
        if (index < 0 || index >= characters.Length) return;

        bool changed = (index != currentIndex);

        // 切换时，所有角色都强制切回 Idle（停止任何正在播的攻击）
        for (int i = 0; i < characters.Length; i++)
            ForceIdle(i);

        currentIndex = index;
        isAttacking = false;
        attackTimer = 0f;

        // 高亮
        for (int i = 0; i < characters.Length; i++)
        {
            if (characterSprites[i] == null) continue;
            characterSprites[i].color = (i == currentIndex) ? selectedColor : unselectedColor;
        }

        // 切换音效
        if (playSound && switchSound != null && sfxSource != null)
            sfxSource.PlayOneShot(switchSound, sfxVolume);

        // 名字 UI
        if (nameText != null && characterNames != null && currentIndex < characterNames.Length)
            nameText.text = characterNames[currentIndex];

        if (debugLog && changed)
            Debug.Log($"<color=cyan>[CharacterSelect]</color> 选中角色 {currentIndex}，Idle = {GetIdleName(currentIndex)}", this);
    }

    // 直接用 Play 切到 Attack，用固定计时器控制回 Idle
    void PlayAttackOnCurrent()
    {
        if (characterAnimators == null) return;
        if (currentIndex < 0 || currentIndex >= characterAnimators.Length) return;

        Animator anim = characterAnimators[currentIndex];
        if (anim == null) return;

        string atkName = GetAttackName(currentIndex);
        if (string.IsNullOrEmpty(atkName))
        {
            Debug.LogWarning($"[CharacterSelect] 角色 {currentIndex} 没有配 Attack 状态名！", this);
            return;
        }

        anim.Play(atkName, 0, 0f);
        isAttacking = true;
        attackTimer = attackDuration;

        if (debugLog)
            Debug.Log($"<color=lime>[CharacterSelect]</color> 播放角色 {currentIndex} 的攻击动画：{atkName}，{attackDuration} 秒后切回 Idle", this);
    }

    void ForceIdle(int index)
    {
        if (characterAnimators == null) return;
        if (index < 0 || index >= characterAnimators.Length) return;

        Animator anim = characterAnimators[index];
        if (anim == null) return;

        string idleName = GetIdleName(index);
        if (string.IsNullOrEmpty(idleName)) return;

        anim.Play(idleName, 0, 0f);
    }

    // ============================================================
    // ★ 回车确认，保存选择，切换场景
    // ============================================================
    void ConfirmSelection()
    {
        if (isConfirmed) return;
        if (characters == null || characters.Length == 0) return;

        isConfirmed = true;

        // 保存选择
        SelectedCharacterData.selectedIndex = currentIndex;
        SelectedCharacterData.selectedName = (characterNames != null && currentIndex < characterNames.Length)
            ? characterNames[currentIndex]
            : characters[currentIndex].name;

        SelectedCharacterData.selectedAnimatorController = (characterAnimators[currentIndex] != null)
            ? characterAnimators[currentIndex].runtimeAnimatorController
            : null;

        SelectedCharacterData.selectedCharacterPrefab = (characterPrefabs != null && currentIndex < characterPrefabs.Length)
            ? characterPrefabs[currentIndex]
            : null;

        if (debugLog)
            Debug.Log($"<color=yellow>[CharacterSelect]</color> 确认选择：{SelectedCharacterData.selectedName}（index={currentIndex}）", this);

        // 播确认动画（可选）
        if (!string.IsNullOrEmpty(confirmStateName) && characterAnimators[currentIndex] != null)
        {
            characterAnimators[currentIndex].Play(confirmStateName, 0, 0f);
        }

        // 延迟切换
        Invoke(nameof(LoadGameScene), confirmDelay);
    }

    void LoadGameScene()
    {
        if (string.IsNullOrEmpty(gameSceneName))
        {
            Debug.LogError("[CharacterSelect] gameSceneName 为空！", this);
            return;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    public int GetSelectedIndex() => currentIndex;

    public GameObject GetSelectedCharacter()
    {
        if (characters == null || currentIndex < 0 || currentIndex >= characters.Length) return null;
        return characters[currentIndex];
    }
}