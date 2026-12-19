using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class EmpiresInfo : MonoBehaviour
{
    public static EmpiresInfo Instance;

    [Header("Panel de informacion de imperios")]
    public GameObject menuPanel;

    [Header("Boton que abre el menu (cambia segun el imperio)")]
    public Image openButtonImage;
    public List<Sprite> empireButtonSprites = new List<Sprite>(); // Mismo orden que la lista 'empires' en GameManager

    bool isOpen = false;
    public bool IsOpen => isOpen;

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        UpdateButtonSprite();
    }

    void Start()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);

        isOpen = false;
        UpdateButtonSprite();
    }

    public void UpdateButtonSprite()
    {
        if (openButtonImage == null || empireButtonSprites == null || empireButtonSprites.Count == 0)
            return;

        int empireIndex = (GameManager.Instance != null)
            ? GameManager.Instance.playerEmpireIndex
            : PlayerPrefs.GetInt("SelectedEmpire", 0);

        if (empireIndex < 0 || empireIndex >= empireButtonSprites.Count)
            empireIndex = 0;

        if (empireButtonSprites[empireIndex] != null)
            openButtonImage.sprite = empireButtonSprites[empireIndex];
    }

    public void ToggleMenu()
    {
        if (isOpen)
            CloseMenu();
        else
            OpenMenu();
    }

    public void OpenMenu()
    {
        if (isOpen)
            return;

        // No permitir abrir si hay un evento activo o si el juego ya esta pausado por otro menu
        if (StoryEventManager.Instance != null && StoryEventManager.Instance.IsEventRunning)
            return;

        if (EventUIManager.Instance != null && EventUIManager.Instance.IsEventOpen)
            return;

        if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused)
            return;

        if (Time.timeScale == 0f)
            return;

        isOpen = true;

        if (menuPanel != null)
            menuPanel.SetActive(true);

        Time.timeScale = 0f;
        Cursor.visible = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);
    }

    public void CloseMenu()
    {
        if (!isOpen)
            return;

        isOpen = false;

        if (menuPanel != null)
            menuPanel.SetActive(false);

        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);
    }
}