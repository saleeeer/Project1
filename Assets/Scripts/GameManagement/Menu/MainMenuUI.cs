using UnityEngine;
using UnityEngine.Video;

public class MainMenuUI : MonoBehaviour
{
    [Header("Video")]
    public GameObject videoPanel;
    public VideoPlayer videoPlayer;

    [Header("Video Clips")]
    public VideoClip MenuCanvas;
    public VideoClip SelectionCanvas_1;
    public VideoClip SelectionCanvas_2;

    [Header("Canvas")]
    public GameObject currentCanvas;
    public GameObject DifficultyCanvas;
    public GameObject OptionCanvas;

    GameObject nextCanvas;

    void Start()
    {
        if (videoPanel != null)
            videoPanel.SetActive(false);

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.loopPointReached += OnVideoFinished;
        }
    }

    public void PlayMenu()
    {
        PlayVideo(SelectionCanvas_1, DifficultyCanvas);
    }

    public void PlayOptions()
    {
        PlayVideo(MenuCanvas, OptionCanvas);
    }

    void PlayVideo(VideoClip clip, GameObject canvasToOpen)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.buttonClick
            );
        }

        nextCanvas = canvasToOpen;

        videoPanel.SetActive(true);

        videoPlayer.Stop();
        videoPlayer.clip = clip;
        videoPlayer.Play();
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        if (nextCanvas == null)
            return;

        if (currentCanvas != null)
            currentCanvas.SetActive(false);

        nextCanvas.SetActive(true);
        nextCanvas = null;
    }

    public void ExitGame()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.buttonClick
            );
        }

        Debug.Log("Cerrando juego...");
        Application.Quit();
    }

    void OnDestroy()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }
}