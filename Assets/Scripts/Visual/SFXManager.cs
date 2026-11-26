using UnityEngine;

// проигрывает короткие звуки
// сам подписывается на игровые события раунда и текущего уровня
public class SFXManager : MonoBehaviour
{
    private const string DefaultSoundLibraryPath = "Audio/SoundLibrary";

    [Header("Библиотека звуков")]
    [SerializeField] private SoundLibrary soundLibrary;

    [Header("События")]
    [SerializeField] private RoundController roundController;

    [Header("Ключи")]
    [SerializeField] private string shockKey = "sfx.shock";
    [SerializeField] private string matchedKey = "sfx.match";
    [SerializeField] private string mismatchedKey = "sfx.mismatch";

    [Header("Воспроизведение")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    private LevelController _level;

    private void Awake()
    {
        if (soundLibrary == null)
            soundLibrary = Resources.Load<SoundLibrary>(DefaultSoundLibraryPath);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;

        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();
    }

    private void OnEnable()
    {
        if (roundController == null)
            roundController = FindFirstObjectByType<RoundController>();

        if (roundController == null)
            return;

        roundController.ShockOccurred += OnShockOccurred;
        roundController.LevelStarted += OnLevelStarted;
        roundController.LevelEnded += OnLevelEnded;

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
        }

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
