using System.Collections;
using UnityEngine;

// проигрывает музыку и умеет плавно менять трек и останавливать воспроизведение
public class MusicManager : MonoBehaviour
{
    private const string DefaultSoundLibraryPath = "Audio/MusicLibrary";

    [Header("Библиотека звуков")]
    [SerializeField] private SoundLibrary soundLibrary;

    [Header("События")]
    [SerializeField] private ShopController shopController;
    [SerializeField] private RoundController roundController;

    [Header("Ключи")]
    [SerializeField] private string shopMusic = "music.shop";
    [SerializeField] private string gameMusic = "music.game";

    [Header("Воспроизведение")]
    [SerializeField] private AudioSource firstSource;
    [SerializeField] private AudioSource secondSource;
    [SerializeField, Range(0f, 1f)] private float volume = 0.6f;
    [SerializeField, Min(0f)] private float defaultFadeDuration = 1f;

    private AudioSource _activeSource;
    private AudioSource _inactiveSource;
    private Coroutine _fadeRoutine;
    private string _currentKey;

    public string CurrentKey => _currentKey;

    private void Awake()
    {
        if (soundLibrary == null)
            soundLibrary = Resources.Load<SoundLibrary>(DefaultSoundLibraryPath);

        if (shopController == null)
            shopController = FindFirstObjectByType<ShopController>();

        if (firstSource == null)
            firstSource = CreateSource("MusicSourceA");
        if (secondSource == null)
            secondSource = CreateSource("MusicSourceB");

        _activeSource = firstSource;
        _inactiveSource = secondSource;
    }

    private void OnEnable()
    {
        if (shopController == null)
            shopController = FindFirstObjectByType<ShopController>();

        if (shopController != null)
        {
            shopController.Opened += OnShopOpened;
            shopController.Closed += OnShopClosed;
        }

        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (roundController != null)
        {
            roundController.RoundStarted += OnRoundStarted;
            roundController.RoundEnded += OnRoundEnded;
        }
    }

    private void OnDisable()
    {
        if (shopController != null)
        {
            shopController.Opened -= OnShopOpened;
            shopController.Closed -= OnShopClosed;
        }

        if (roundController != null)
        {
            roundController.RoundStarted -= OnRoundStarted;
            roundController.RoundEnded -= OnRoundEnded;
        }
    }

    private void OnShopOpened()
    {
        PlayMusic(shopMusic);
    }

    private void OnShopClosed()
    {
        StopMusic();
    }

    private void OnRoundStarted()
    {
        PlayMusic(gameMusic);
    }

    private void OnRoundEnded(RoundEndReason reason)
    {
        StopMusic();
    }

    public void PlayMusic(string key)
    {
        PlayMusic(key, defaultFadeDuration);
    }

    public void PlayMusic(string key, float fadeDuration)
    {
        if (string.IsNullOrEmpty(key) || soundLibrary == null)
            return;

        if (!soundLibrary.TryGetClip(key, out AudioClip clip))
        {
            Debug.LogWarning($"[Music] Не найден трек: {key}", this);
            return;
        }

        if (_currentKey == key && _activeSource != null && _activeSource.isPlaying)
            return;

        _currentKey = key;
        StartFade(CrossFade(clip, Mathf.Max(0f, fadeDuration)));
    }

    public void StopMusic()
    {
        StopMusic(defaultFadeDuration);
    }

    public void StopMusic(float fadeDuration)
    {
        _currentKey = null;
        StartFade(FadeOutAndStop(Mathf.Max(0f, fadeDuration)));
    }

    private void StartFade(IEnumerator routine)
    {
        if (_fadeRoutine != null)
            StopCoroutine(_fadeRoutine);

        _fadeRoutine = StartCoroutine(routine);
    }

    private IEnumerator CrossFade(AudioClip clip, float duration)
    {
        AudioSource from = _activeSource;
        AudioSource to = _inactiveSource;

        _activeSource = to;
        _inactiveSource = from;

        to.clip = clip;
        to.loop = true;
        to.volume = 0f;
        to.Play();

        float fromVolume = from != null ? from.volume : 0f;

        if (duration <= 0f)
        {
            if (from != null)
            {
                from.Stop();
                from.volume = 0f;
            }

            to.volume = volume;
            _fadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            to.volume = Mathf.Lerp(0f, volume, t);
            if (from != null)
                from.volume = Mathf.Lerp(fromVolume, 0f, t);

            yield return null;
        }

        if (from != null)
        {
            from.Stop();
            from.volume = 0f;
        }

        to.volume = volume;
        _fadeRoutine = null;
    }

    private IEnumerator FadeOutAndStop(float duration)
    {
        AudioSource from = _activeSource;

        if (_inactiveSource != null)
        {
            _inactiveSource.Stop();
            _inactiveSource.volume = 0f;
        }

        if (from == null || !from.isPlaying)
        {
            _fadeRoutine = null;
            yield break;
        }

        float fromVolume = from.volume;

        if (duration <= 0f)
        {
            from.Stop();
            from.volume = 0f;
            _fadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            from.volume = Mathf.Lerp(fromVolume, 0f, t);
            yield return null;
        }

        from.Stop();
        from.volume = 0f;
        _fadeRoutine = null;
    }

    private AudioSource CreateSource(string sourceName)
    {
        GameObject sourceObject = new(sourceName);
        sourceObject.transform.SetParent(transform, false);

        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        return source;
    }
}
