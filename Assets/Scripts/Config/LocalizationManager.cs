using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class LocalizationManager : MonoBehaviour
{
    // константы для импорта csv
    private const char quoteChar = '"';
    private const char separationChar = ';';
    private static LocalizationManager _instance;

    public static LocalizationManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<LocalizationManager>();
                if (_instance == null)
                {
                    var go = new GameObject("LocalizationManager");
                    _instance = go.AddComponent<LocalizationManager>();
                }
                DontDestroyOnLoad(_instance.gameObject);
                _instance.Initialize();
            }
            return _instance;
        }
    }

    public static string L(string id) => Instance.Get(id);
    public static string L(string id, params object[] args) => Instance.Get(id, args);
    public static bool HasKey(string id) => Instance.ContainsKey(id);

    [Header("CSV")]
    [SerializeField] private string csvResourcePath = "Localization/Localization";
    [SerializeField] private string defaultLanguage = "ru";
    [SerializeField] private string prefsKey = "loc_lang";

    public event Action OnLanguageChanged;

    public string CurrentLanguage => _currentLanguage;
    public IReadOnlyList<string> AvailableLanguages => _availableLanguages;

    private Dictionary<string, Dictionary<string, string>> _table;
    private readonly List<string> _availableLanguages = new();
    private string _currentLanguage;
    private bool _initialized;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        Initialize();
    }

    private void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        LoadCSV();

        string saved = PlayerPrefs.GetString(prefsKey, string.Empty);
        string lang = (!string.IsNullOrEmpty(saved) && _availableLanguages.Contains(saved))
            ? saved
            : (string.IsNullOrEmpty(defaultLanguage) && _availableLanguages.Count > 0
                ? _availableLanguages[0]
                : defaultLanguage);

        SetLanguageInternal(lang, save: false);
    }

    private void LoadCSV()
    {
        _table = new Dictionary<string, Dictionary<string, string>>();
        _availableLanguages.Clear();

        TextAsset csv = Resources.Load<TextAsset>(csvResourcePath);
        if (csv == null)
        {
            Debug.LogError($"[Localization] Не найден CSV по пути Resources/{csvResourcePath}");
            return;
        }

        string text = csv.text;

        if (text.Length > 0 && text[0] == '\uFEFF')
            text = text.Substring(1);

        var rows = ParseCSV(text);
        if (rows.Count < 2)
        {
            Debug.LogError("[Localization] CSV пустой или без данных");
            return;
        }

        var header = rows[0];
        for (int i = 1; i < header.Count; i++)
            _availableLanguages.Add(header[i].Trim());

        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;

            string id = row[0].Trim();
            var translations = new Dictionary<string, string>(header.Count);
            for (int c = 1; c < header.Count && c < row.Count; c++)
                translations[header[c].Trim()] = row[c];

            _table[id] = translations;
        }

        Debug.Log($"[Localization] Загружено строк: {_table.Count}, языков: {_availableLanguages.Count}");
    }

    public void SetLanguage(string lang)
    {
        SetLanguageInternal(lang, save: true);
    }

    private void SetLanguageInternal(string lang, bool save)
    {
        if (_currentLanguage == lang) return;
        _currentLanguage = lang;

        if (save)
        {
            PlayerPrefs.SetString(prefsKey, lang);
            PlayerPrefs.Save();
        }

        OnLanguageChanged?.Invoke();
    }

    public bool ContainsKey(string id)
    {
        return _table != null && !string.IsNullOrEmpty(id) && _table.ContainsKey(id);
    }

    public string Get(string id)
    {
        if (_table != null && _table.TryGetValue(id, out var translations))
        {
            if (translations.TryGetValue(_currentLanguage, out var v)) return v;
            if (translations.TryGetValue(defaultLanguage, out var fb)) return fb;

            foreach (var kv in translations)
                if (!string.IsNullOrEmpty(kv.Value)) return kv.Value;
        }

        Debug.LogWarning($"[Localization] Нет строки: {id}");
        return $"[{id}]";
    }

    public string Get(string id, params object[] args)
    {
        string raw = Get(id);
        try { return string.Format(raw, args); }
        catch (FormatException) { return raw; }
    }

    private static List<List<string>> ParseCSV(string text)
    {
        var result = new List<List<string>>();
        if (string.IsNullOrEmpty(text)) return result;

        var row = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        int i = 0;

        while (i < text.Length)
        {
            char c = text[i];

            if (inQuotes)
            {
                if (c == quoteChar)
                {
                    if (i + 1 < text.Length && text[i + 1] == quoteChar)
                    {
                        field.Append(quoteChar);
                        i += 2;
                        continue;
                    }
                    inQuotes = false;
                    i++;
                    continue;
                }
                field.Append(c);
                i++;
            }
            else
            {
                if (c == quoteChar) { inQuotes = true; i++; continue; }
                if (c == separationChar) { row.Add(field.ToString()); field.Clear(); i++; continue; }
                if (c == '\r') { i++; continue; }
                if (c == '\n')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    result.Add(row);
                    row = new List<string>();
                    i++;
                    continue;
                }
                field.Append(c);
                i++;
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            result.Add(row);
        }

        return result;
    }
}