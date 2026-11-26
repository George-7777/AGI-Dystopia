using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SoundClipDictionary : ISerializationCallbackReceiver
{
    [Serializable]
    public class SoundPair
    {
        public string key;
        public AudioClip value;
    }
    [SerializeField] private List<SoundPair> dict = new();

    private Dictionary<string, AudioClip> _lookup;

    public bool TryGetValue(string key, out AudioClip clip)
    {
        EnsureLookup();
        return _lookup.TryGetValue(key, out clip);
    }

    public void ClearCache()
    {
        _lookup = null;
    }

    private void EnsureLookup()
    {
        if (_lookup != null)
            return;

        _lookup = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        int count = dict.Count;
        for (int i = 0; i < count; i++)
        {
            string key = dict[i].key;
            if (string.IsNullOrEmpty(key))
                continue;

            _lookup[key] = dict[i].value;
        }
    }

    public void OnBeforeSerialize()
    {
    }

    public void OnAfterDeserialize()
    {
        _lookup = null;
    }
}

[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Audio/Sound Library")]
public sealed class SoundLibrary : ScriptableObject
{
    [SerializeField] private SoundClipDictionary sounds = new();

    private void OnEnable()
    {
        sounds?.ClearCache();
    }

    private void OnValidate()
    {
        sounds?.ClearCache();
    }

    // ключ может быть ключом локализации: тогда сначала берём строку из таблицы
    // и ищем звук по её значению. Если ключа в таблице нет - ищем по исходной строке.
    public bool TryGetClip(string key, out AudioClip clip)
    {
        clip = null;
        if (string.IsNullOrEmpty(key) || sounds == null)
            return false;

        if (LocalizationManager.HasKey(key))
        {
            string localizedKey = LocalizationManager.L(key);
            if (sounds.TryGetValue(localizedKey, out clip) && clip != null)
                return true;
        }

        return sounds.TryGetValue(key, out clip) && clip != null;
    }

    public AudioClip GetClip(string key)
    {
        return TryGetClip(key, out AudioClip clip) ? clip : null;
    }
}
