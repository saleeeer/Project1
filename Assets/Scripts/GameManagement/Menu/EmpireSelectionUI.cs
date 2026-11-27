using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class EmpireSelectionUI : MonoBehaviour
{
    [Header("Transition")]
    public GameObject videoPanel;
    public VideoPlayer videoPlayer;
    public VideoClip transitionVideo;

    [Header("Optional Canvas to Hide")]
    public GameObject selectionCanvas;

    int selectedEmpire;
    bool isStarting = false;
    AsyncOperation preloadOperation;

    public void SelectEmpire(int empireIndex)
    {
        if (isStarting)
            return;

        isStarting = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.buttonClick,
                true
            );
        }

        selectedEmpire = empireIndex;

        PlayerPrefs.SetInt("SelectedEmpire", empireIndex);
        PlayerPrefs.Save();

        if (videoPanel == null || videoPlayer == null || transitionVideo == null)
        {
            SceneManager.LoadScene("Level");
            return;
        }

        // Empezar a precargar Level en segundo plano mientras corre el video
        StartCoroutine(PreloadLevelScene());

        videoPlayer.loopPointReached -= OnVideoFinished;
        videoPlayer.loopPointReached += OnVideoFinished;

        videoPanel.SetActive(true);

        if (selectionCanvas != null)
            selectionCanvas.SetActive(false);

        videoPlayer.Stop();
        videoPlayer.clip = transitionVideo;
        videoPlayer.Play();
    }

    IEnumerator PreloadLevelScene()
    {
        preloadOperation = SceneManager.LoadSceneAsync("Level");
        if (preloadOperation != null)
        {
            preloadOperation.allowSceneActivation = false;
            while (preloadOperation.progress < 0.9f)
                yield return null;
        }
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.Pause(); // Mantiene el ultimo frame visible sin parpadeo
        }

        if (preloadOperation != null)
            preloadOperation.allowSceneActivation = true;
        else
            SceneManager.LoadScene("Level");
    }

    void OnDestroy()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }
}