using UnityEngine;
using System;
using System.Collections.Generic;

public enum GameLanguage
{
    Spanish = 0,
    English = 1
}

[System.Serializable]
public class LocalizedEntry
{
    public string key;
    [TextArea(1, 3)]
    public string spanish;
    [TextArea(1, 3)]
    public string english;
}

[DefaultExecutionOrder(-100)]
public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance;

    private const string PREF_KEY = "GameLanguage";

    [Header("Current Language")]
    public GameLanguage currentLanguage = GameLanguage.Spanish;

    [Header("Dictionary")]
    public List<LocalizedEntry> entries = new List<LocalizedEntry>();

    private Dictionary<string, LocalizedEntry> entryDict = new Dictionary<string, LocalizedEntry>();

    public static event Action<GameLanguage> OnLanguageChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        int saved = PlayerPrefs.GetInt(PREF_KEY, (int)GameLanguage.Spanish);
        currentLanguage = (GameLanguage)Mathf.Clamp(saved, 0, 1);

        BuildDictionary();
    }

    void Start()
    {
        // Avisa a cualquier botón o texto que se haya suscrito en Awake/OnEnable
        OnLanguageChanged?.Invoke(currentLanguage);
    }

    public void BuildDictionary()
    {
        entryDict.Clear();

        if (entries == null)
            return;

        for (int i = 0; i < entries.Count; i++)
        {
            LocalizedEntry entry = entries[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                continue;

            string cleanKey = entry.key.Trim();
            if (!entryDict.ContainsKey(cleanKey))
                entryDict.Add(cleanKey, entry);
        }
    }

    public void SetLanguage(GameLanguage language)
    {
        if (currentLanguage == language)
            return;

        currentLanguage = language;
        PlayerPrefs.SetInt(PREF_KEY, (int)currentLanguage);
        PlayerPrefs.Save();

        OnLanguageChanged?.Invoke(currentLanguage);
    }

    public void ToggleLanguage()
    {
        GameLanguage next = currentLanguage == GameLanguage.Spanish
            ? GameLanguage.English
            : GameLanguage.Spanish;

        SetLanguage(next);
    }

    public string GetText(string key)
    {
        if (string.IsNullOrEmpty(key))
            return "";

        if (entryDict.Count == 0 && entries.Count > 0)
            BuildDictionary();

        string cleanKey = key.Trim();
        if (entryDict.TryGetValue(cleanKey, out LocalizedEntry entry))
        {
            return currentLanguage == GameLanguage.English
                ? entry.english
                : entry.spanish;
        }

        return $"[{cleanKey}]";
    }

    public string GetText(string key, string fallbackSpanish, string fallbackEnglish)
    {
        if (string.IsNullOrEmpty(key))
            return currentLanguage == GameLanguage.English ? fallbackEnglish : fallbackSpanish;

        if (entryDict.Count == 0 && entries.Count > 0)
            BuildDictionary();

        if (entryDict.TryGetValue(key.Trim(), out LocalizedEntry entry))
        {
            return currentLanguage == GameLanguage.English
                ? entry.english
                : entry.spanish;
        }

        return currentLanguage == GameLanguage.English ? fallbackEnglish : fallbackSpanish;
    }

    public bool IsEnglish()
    {
        return currentLanguage == GameLanguage.English;
    }
}