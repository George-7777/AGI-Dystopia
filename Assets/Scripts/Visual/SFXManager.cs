using System.Collections.Generic;
using UnityEngine;

// проигрывает короткие звуки основного процесса игры
// сам подписывается на игровые события раунда и текущего уровня
public class SFXManager : MonoBehaviour
{
    private const string DefaultSoundLibraryPath = "Audio/SoundLibrary";

    [Header("Библиотека звуков")]
    [SerializeField] private SoundLibrary soundLibrary;

    [Header("События")]
    [SerializeField] private RoundController roundController;
    [SerializeField] private ShopController shopController;
    [SerializeField] private VideoPlayer videoPlayer;

    [Header("Ключи")]
    [SerializeField] private string shockKey = "sfx.shock";
    [SerializeField] private string matchedKey = "sfx.match";
    [SerializeField] private string mismatchedKey = "sfx.mismatch";
    [SerializeField] private string roundStartKey = "sfx.round.start";
    [SerializeField] private string roundSuccessEndKey = "sfx.round.end";

    [Header("Голос диктора")]
    [Tooltip("Писк на каждую букву монолога видео.")]
    [SerializeField] private string narratorKey = "sfx.monolog.dictor";
    [Tooltip("Тон писка для каждой интонации LetterVoice.")]
    [SerializeField] private List<VoicePitch> voicePitches = new()
    {
        new VoicePitch { voice = LetterVoice.Neutral, pitch = 1f },
        new VoicePitch { voice = LetterVoice.Question, pitch = 1.25f },
        new VoicePitch { voice = LetterVoice.Exclamation, pitch = 1.5f },
    };

    [Header("Воспроизведение")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private LevelController _level;
    private readonly Dictionary<LetterVoice, float> _voicePitchLookup = new();

    private void Awake()
    {
        if (soundLibrary == null)
            soundLibrary = Resources.Load<SoundLibrary>(DefaultSoundLibraryPath);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;

        BuildVoicePitchIndex();

        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();
        if (shopController == null)
            shopController = FindFirstObjectByType<ShopController>();
        if (videoPlayer == null)
            videoPlayer = FindFirstObjectByType<VideoPlayer>();
    }

    // Интонация -> тон писка: словарь строится один раз из списка в инспекторе.
    private void BuildVoicePitchIndex()
    {
        _voicePitchLookup.Clear();

        for (int i = 0; i < voicePitches.Count; i++)
        {
            VoicePitch entry = voicePitches[i];
            if (entry != null)
                _voicePitchLookup[entry.voice] = entry.pitch;
        }
    }

    private void OnEnable()
    {
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (shopController != null)
            shopController.ItemPurchased += OnShopItemPurchased;

        if (videoPlayer != null)
            videoPlayer.letterSpeak += OnLetterSpeak;

        if (roundController == null)
            return;

        roundController.ShockOccurred += OnShockOccurred;
        roundController.LevelStarted += OnLevelStarted;
        roundController.LevelEnded += OnLevelEnded;
        roundController.RoundCountdownStarted += OnRoundCountdownStarted;
        roundController.RoundEnded += OnRoundEnded;

        if (roundController.CurrentLevel != null)
            BindLevel(roundController.CurrentLevel);
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.ShockOccurred -= OnShockOccurred;
            roundController.LevelStarted -= OnLevelStarted;
            roundController.LevelEnded -= OnLevelEnded;
            roundController.RoundCountdownStarted -= OnRoundCountdownStarted;
            roundController.RoundEnded -= OnRoundEnded;
        }

        if (shopController != null)
            shopController.ItemPurchased -= OnShopItemPurchased;

        if (videoPlayer != null)
            videoPlayer.letterSpeak -= OnLetterSpeak;

        UnbindLevel();
    }

    // Единственная точка воспроизведения звука.
    public void PlaySound(string key)
    {
        if (soundLibrary == null || audioSource == null)
            return;

        if (soundLibrary.TryGetClip(key, out AudioClip clip))
            audioSource.PlayOneShot(clip, volume);
    }

    // Звук с заданным тоном: pitch подставляется на момент вызова PlayOneShot,
    // после чего возвращается прежний, чтобы не задеть следующие звуки.
    public void PlaySound(string key, float pitch)
    {
        if (soundLibrary == null || audioSource == null)
            return;

        if (!soundLibrary.TryGetClip(key, out AudioClip clip))
            return;

        float previousPitch = audioSource.pitch;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, volume);
        audioSource.pitch = previousPitch;
    }

    private void OnShockOccurred()
    {
        PlaySound(shockKey);
    }

    private void OnLevelStarted(LevelController level)
    {
        UnbindLevel();
        BindLevel(level);
    }

    private void OnLevelEnded()
    {
        UnbindLevel();
    }

    private void OnRoundCountdownStarted()
    {
        PlaySound(roundStartKey);
    }

    private void OnRoundEnded(RoundEndReason reason)
    {
        if (reason == RoundEndReason.Completed)
            PlaySound(roundSuccessEndKey);
    }

    private void OnShopItemPurchased(Item item)
    {
        string key = item != null ? item.SoundId : null;
        if (!string.IsNullOrEmpty(key))
            PlaySound(key);
    }

    // Писк диктора на букву: тон берётся из словаря по интонации строки.
    private void OnLetterSpeak(LetterVoice voice)
    {
        float pitch = _voicePitchLookup.TryGetValue(voice, out float value) ? value : 1f;
        PlaySound(narratorKey, pitch);
    }

    private void OnFigureMatched(FigureModel figure)
    {
        PlaySound(matchedKey);
    }

    private void OnFigureMismatched(FigureModel figure)
    {
        PlaySound(mismatchedKey);
    }

    private void BindLevel(LevelController level)
    {
        _level = level;
        if (_level == null)
            return;

        _level.FigureMatched += OnFigureMatched;
        _level.FigureMismatched += OnFigureMismatched;
    }

    private void UnbindLevel()
    {
        if (_level == null)
            return;

        _level.FigureMatched -= OnFigureMatched;
        _level.FigureMismatched -= OnFigureMismatched;
        _level = null;
    }
}

[System.Serializable]
public sealed class VoicePitch
{
    public LetterVoice voice;
    [Range(0.5f, 2f)] public float pitch = 1f;
}
