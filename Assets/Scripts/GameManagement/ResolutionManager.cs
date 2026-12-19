using UnityEngine;
using System;
using System.Collections.Generic;

[System.Serializable]
public class ResolutionOption
{
    public int width;
    public int height;
    public string label;

    public ResolutionOption(int w, int h)
    {
        width = w;
        height = h;
        label = $"{w} x {h}";
    }

    public string GetLabel()
    {
        if (!string.IsNullOrEmpty(label))
            return label;

        return $"{width} x {height}";
    }
}

public class ResolutionManager : MonoBehaviour
{
    public static ResolutionManager Instance;
    public static event Action<ResolutionOption> OnResolutionChanged;

    const string PREF_INDEX = "GameResolutionIndex";
    const string PREF_FULLSCREEN = "GameFullscreen";

    [Header("Resoluciones disponibles (de menor a mayor)")]
    public List<ResolutionOption> resolutions = new List<ResolutionOption>()
    {
        new ResolutionOption(1280, 720),
        new ResolutionOption(1366, 768),
        new ResolutionOption(1600, 900),
        new ResolutionOption(1920, 1080)
    };

    [Header("Opciones")]
    public bool defaultFullscreen = true;

    int currentIndex = 0;
    bool isFullscreen = true;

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

    void LoadAndApply()
    {
        if (resolutions == null || resolutions.Count == 0)
            return;

        isFullscreen = PlayerPrefs.GetInt(PREF_FULLSCREEN, defaultFullscreen ? 1 : 0) == 1;

        if (PlayerPrefs.HasKey(PREF_INDEX))
        {
            currentIndex = Mathf.Clamp(PlayerPrefs.GetInt(PREF_INDEX, 0), 0, resolutions.Count - 1);
        }
        else
        {
            // Por defecto, elegir la mas cercana a la pantalla actual
            currentIndex = FindClosestResolutionIndex(Screen.currentResolution.width, Screen.currentResolution.height);
        }

        ApplyCurrentResolution();
    }

    int FindClosestResolutionIndex(int targetW, int targetH)
    {
        int bestIdx = resolutions.Count - 1;
        int bestDiff = int.MaxValue;

        for (int i = 0; i < resolutions.Count; i++)
        {
            int diff = Mathf.Abs(resolutions[i].width - targetW) + Mathf.Abs(resolutions[i].height - targetH);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestIdx = i;
            }
        }

        return bestIdx;
    }

    public ResolutionOption GetCurrentResolution()
    {
        if (resolutions == null || resolutions.Count == 0)
            return null;

        currentIndex = Mathf.Clamp(currentIndex, 0, resolutions.Count - 1);
        return resolutions[currentIndex];
    }

    public bool IsFullscreen()
    {
        return isFullscreen;
    }

    public void NextResolution()
    {
        if (resolutions == null || resolutions.Count == 0)
            return;

        currentIndex = (currentIndex + 1) % resolutions.Count;
        SaveAndApply();
    }

    public void PreviousResolution()
    {
        if (resolutions == null || resolutions.Count == 0)
            return;

        currentIndex--;
        if (currentIndex < 0)
            currentIndex = resolutions.Count - 1;

        SaveAndApply();
    }

    public void SetResolutionIndex(int index)
    {
        if (resolutions == null || resolutions.Count == 0)
            return;

        currentIndex = Mathf.Clamp(index, 0, resolutions.Count - 1);
        SaveAndApply();
    }

    public void ToggleFullscreen()
    {
        isFullscreen = !isFullscreen;
        SaveAndApply();
    }

    public void SetFullscreen(bool fullscreen)
    {
        isFullscreen = fullscreen;
        SaveAndApply();
    }

    void SaveAndApply()
    {
        PlayerPrefs.SetInt(PREF_INDEX, currentIndex);
        PlayerPrefs.SetInt(PREF_FULLSCREEN, isFullscreen ? 1 : 0);
        PlayerPrefs.Save();

        ApplyCurrentResolution();
    }

    void ApplyCurrentResolution()
    {
        ResolutionOption opt = GetCurrentResolution();
        if (opt == null)
            return;

        Screen.SetResolution(opt.width, opt.height, isFullscreen);
        OnResolutionChanged?.Invoke(opt);
    }
}