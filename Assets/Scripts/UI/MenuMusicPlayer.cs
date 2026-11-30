using UnityEngine;

// проигрывает музыку меню: через MusicManager, если он есть в сцене, иначе собственным источником
public sealed class MenuMusicPlayer : MonoBehaviour
{
    [Header("Ключи")]
    [SerializeField] private string menuMusic = "music.menu";

    [Header("Фолбэк, если MusicManager отсутствует в сцене")]
    [SerializeField, Range(0f, 1f)] private float fallbackVolume = 0.6f;

    private AudioSource _fallbackSource;

    private void Awake()
    {
        MusicManager manager = FindFirstObjectByType<MusicManager>();
        if (manager != null)
        {
            manager.PlayMusic(menuMusic);
            return;
        }

        SoundLibrary library = Resources.Load<SoundLibrary>("Audio/MusicLibrary");
        if (library == null || !library.TryGetClip(menuMusic, out AudioClip clip))
        {
            Debug.LogWarning($"[Music] Не найден трек: {menuMusic}", this);
            return;
        }

        _fallbackSource = gameObject.AddComponent<AudioSource>();
        _fallbackSource.clip = clip;
        _fallbackSource.loop = true;
        _fallbackSource.playOnAwake = false;
        _fallbackSource.spatialBlend = 0f;
        _fallbackSource.volume = fallbackVolume;
        _fallbackSource.Play();
    }

    private void OnDestroy()
    {
        if (_fallbackSource != null)
            _fallbackSource.Stop();
    }
}
