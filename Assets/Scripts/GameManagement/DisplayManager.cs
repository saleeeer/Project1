using UnityEngine;
using System;
using System.Collections.Generic;

public enum DisplayModeOption
{
    Fullscreen = 0, // Pantalla completa exclusiva
    Borderless = 1, // Ventana sin bordes (ideal para Alt+Tab rápido)
    Windowed = 2    // Modo ventana tradicional
}

[System.Serializable]
public class DisplayModeEntry
{
    public DisplayModeOption mode;
    public string labelEs;
    public string labelEn;
    public string localizationKey;

    public DisplayModeEntry(DisplayModeOption m, string es, string en, string locKey)
    {
        mode = m;
        labelEs = es;
        labelEn = en;
        localizationKey = locKey;
    }

    public string GetLabel()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        string chosen = isEn ? labelEn : labelEs;

        if (!string.IsNullOrEmpty(chosen))
            return chosen;

        return mode.ToString();
    }
}

[DefaultExecutionOrder(-100)]
public class DisplayManager : MonoBehaviour
{
    public static DisplayManager Instance;
    public static event Action<DisplayModeEntry> OnDisplayModeChanged;

    const string PREF_INDEX = "GameDisplayModeIndex";

    [Header("Modos de pantalla disponibles")]
    public List<DisplayModeEntry> displayModes = new List<DisplayModeEntry>()
    {
        new DisplayModeEntry(DisplayModeOption.Fullscreen, "Pantalla Completa", "Fullscreen", "display_fullscreen"),
        new DisplayModeEntry(DisplayModeOption.Borderless, "Sin Bordes", "Borderless", "display_borderless"),
        new DisplayModeEntry(DisplayModeOption.Windowed, "Ventana", "Windowed", "display_windowed")
    };

    [Header("Opciones")]
    public DisplayModeOption defaultMode = DisplayModeOption.Fullscreen;

    [Header("Default Windowed Resolution (si no hay ResolutionManager)")]
    public int windowedWidth = 1280;
    public int windowedHeight = 720;

    int currentIndex = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadAndApply();
    }

    void Start()
    {
        OnDisplayModeChanged?.Invoke(GetCurrentDisplayMode());
    }

    void LoadAndApply()
    {
        if (displayModes == null || displayModes.Count == 0)
            return;

        if (PlayerPrefs.HasKey(PREF_INDEX))
        {
            currentIndex = Mathf.Clamp(PlayerPrefs.GetInt(PREF_INDEX, 0), 0, displayModes.Count - 1);
        }
        else
        {
            int defaultIdx = displayModes.FindIndex(d => d.mode == defaultMode);
            currentIndex = defaultIdx >= 0 ? defaultIdx : 0;
        }

        ApplyCurrentDisplayMode();
    }

    public DisplayModeEntry GetCurrentDisplayMode()
    {
        if (displayModes == null || displayModes.Count == 0)
            return null;

        currentIndex = Mathf.Clamp(currentIndex, 0, displayModes.Count - 1);
        return displayModes[currentIndex];
    }

    public DisplayModeOption GetCurrentModeEnum()
    {
        DisplayModeEntry entry = GetCurrentDisplayMode();
        return entry != null ? entry.mode : defaultMode;
    }

    public int GetCurrentIndex()
    {
        return currentIndex;
    }

    public string GetDisplayModeKey()
    {
        DisplayModeEntry entry = GetCurrentDisplayMode();
        if (entry != null && !string.IsNullOrEmpty(entry.localizationKey))
            return entry.localizationKey;

        return "display_fullscreen";
    }

    public void NextDisplayMode()
    {
        if (displayModes == null || displayModes.Count == 0)
            return;

        currentIndex = (currentIndex + 1) % displayModes.Count;
        SaveAndApply();
    }

    public void PreviousDisplayMode()
    {
        if (displayModes == null || displayModes.Count == 0)
            return;

        currentIndex--;
        if (currentIndex < 0)
            currentIndex = displayModes.Count - 1;

        SaveAndApply();
    }

    public void SetDisplayModeIndex(int index)
    {
        if (displayModes == null || displayModes.Count == 0)
            return;

        currentIndex = Mathf.Clamp(index, 0, displayModes.Count - 1);
        SaveAndApply();
    }

    public void SetDisplayMode(DisplayModeOption mode)
    {
        if (displayModes == null || displayModes.Count == 0)
            return;

        int idx = displayModes.FindIndex(d => d.mode == mode);
        if (idx >= 0)
        {
            currentIndex = idx;
            SaveAndApply();
        }
    }

    void SaveAndApply()
    {
        PlayerPrefs.SetInt(PREF_INDEX, currentIndex);
        PlayerPrefs.Save();

        ApplyCurrentDisplayMode();
    }

    void ApplyCurrentDisplayMode()
    {
        DisplayModeEntry entry = GetCurrentDisplayMode();
        if (entry == null)
            return;

        int targetW = Screen.currentResolution.width;
        int targetH = Screen.currentResolution.height;

        if (ResolutionManager.Instance != null)
        {
            ResolutionOption res = ResolutionManager.Instance.GetCurrentResolution();
            if (res != null)
            {
                targetW = res.width;
                targetH = res.height;
            }
        }
        else if (entry.mode == DisplayModeOption.Windowed)
        {
            targetW = windowedWidth;
            targetH = windowedHeight;
        }

        switch (entry.mode)
        {
            case DisplayModeOption.Fullscreen:
                Screen.SetResolution(targetW, targetH, FullScreenMode.ExclusiveFullScreen);
                break;

            case DisplayModeOption.Borderless:
                Screen.SetResolution(targetW, targetH, FullScreenMode.FullScreenWindow);
                break;

            case DisplayModeOption.Windowed:
                Screen.SetResolution(targetW, targetH, FullScreenMode.Windowed);
                break;
        }

        OnDisplayModeChanged?.Invoke(entry);
    }
}