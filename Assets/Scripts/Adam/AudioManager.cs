using UnityEngine;
using System.Collections;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("背景音乐")]
    public AudioClip backgroundMusic;
    [Range(0f, 1f)] public float bgmVolume = 0.5f;

    [Header("Boss 音乐")]
    public AudioClip bossMusic;
    [Range(0f, 1f)] public float bossVolume = 0.6f;

    [Header("胜利音乐")]
    public AudioClip victoryMusic;
    [Range(0f, 1f)] public float victoryVolume = 0.7f;

    [Header("音效")]
    public AudioClip attackHitSound;
    public AudioClip enemyDeathSound;
    public AudioClip playerHurtSound;
    public AudioClip playerDeathSound;

    [Header("★ 拾取音效")]
    public AudioClip pickupSound;                  // 鸡腿拾取音效
    [Range(0f, 1f)] public float pickupVolume = 1f;

    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("淡入淡出")]
    public float fadeDuration = 1.0f;

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private Coroutine fadeCoroutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        bgmSource = GetComponent<AudioSource>();
        if (bgmSource == null)
            bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;
        sfxSource.spatialBlend = 0f;
    }

    void Start()
    {
        PlayBackgroundMusic();
    }

    // ============================================================
    // 背景音乐
    // ============================================================
    public void PlayBackgroundMusic()
    {
        if (backgroundMusic == null) return;
        SwitchMusic(backgroundMusic, bgmVolume);
    }

    public void PlayBossMusic()
    {
        if (bossMusic == null) return;
        SwitchMusic(bossMusic, bossVolume);
    }

    public void PlayVictoryMusic()
    {
        if (victoryMusic == null) return;
        SwitchMusic(victoryMusic, victoryVolume);
    }

    public void StopMusic()
    {
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        bgmSource.Stop();
    }

    // ============================================================
    // 音效
    // ============================================================
    public void PlayAttackHit()
    {
        if (attackHitSound == null)
        {
            Debug.LogWarning("[AudioManager] attackHitSound 没有赋值！");
            return;
        }
        sfxSource.PlayOneShot(attackHitSound, sfxVolume);
    }

    public void PlayEnemyDeath()
    {
        if (enemyDeathSound == null)
        {
            Debug.LogWarning("[AudioManager] enemyDeathSound 没有赋值！");
            return;
        }
        sfxSource.PlayOneShot(enemyDeathSound, sfxVolume);
    }

    public void PlayPlayerHurt()
    {
        if (playerHurtSound == null)
        {
            Debug.LogWarning("[AudioManager] playerHurtSound 没有赋值！");
            return;
        }
        sfxSource.PlayOneShot(playerHurtSound, sfxVolume);
    }

    public void PlayPlayerDeath()
    {
        if (playerDeathSound == null)
        {
            Debug.LogWarning("[AudioManager] playerDeathSound 没有赋值！");
            return;
        }
        sfxSource.PlayOneShot(playerDeathSound, sfxVolume);
    }

    // ★ 拾取音效
    public void PlayPickup()
    {
        if (pickupSound == null)
        {
            Debug.LogWarning("[AudioManager] pickupSound 没有赋值！");
            return;
        }
        sfxSource.PlayOneShot(pickupSound, sfxVolume * pickupVolume);
    }

    // ★ 通用音效（播放任意 AudioClip）
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    // ============================================================
    // 内部：音乐切换
    // ============================================================
    private void SwitchMusic(AudioClip newClip, float targetVolume)
    {
        if (bgmSource.clip == newClip && bgmSource.isPlaying) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeSwitchMusic(newClip, targetVolume));
    }

    private IEnumerator FadeSwitchMusic(AudioClip newClip, float targetVolume)
    {
        float startVolume = bgmSource.volume;

        if (bgmSource.isPlaying)
        {
            for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                bgmSource.volume = Mathf.Lerp(startVolume, 0f, t / fadeDuration);
                yield return null;
            }
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }

        bgmSource.clip = newClip;
        bgmSource.volume = 0f;
        bgmSource.Play();

        for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            bgmSource.volume = Mathf.Lerp(0f, targetVolume, t / fadeDuration);
            yield return null;
        }
        bgmSource.volume = targetVolume;

        fadeCoroutine = null;
    }
}