using UnityEngine;
using UnityEngine.UI;

public enum GameDifficulty
{
    Easy = 0,
    Normal = 1,
    Hard = 2
}

public class DifficultySelectorUI : MonoBehaviour
{
    [Header("Optional Buttons (Para resaltar el seleccionado)")]
    public Button easyButton;
    public Button normalButton;
    public Button hardButton;

    void Start()
    {
        int saved = PlayerPrefs.GetInt("SelectedDifficulty", (int)GameDifficulty.Normal);
        SetDifficulty((GameDifficulty)saved, false);
    }

    public void SelectEasy()
    {
        SetDifficulty(GameDifficulty.Easy, true);
    }

    public void SelectNormal()
    {
        SetDifficulty(GameDifficulty.Normal, true);
    }

    public void SelectHard()
    {
        SetDifficulty(GameDifficulty.Hard, true);
    }

    void SetDifficulty(GameDifficulty difficulty, bool playSound)
    {
        PlayerPrefs.SetInt("SelectedDifficulty", (int)difficulty);
        PlayerPrefs.Save();

        if (playSound && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true);
    }
}