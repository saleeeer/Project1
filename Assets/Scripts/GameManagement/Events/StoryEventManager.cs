using UnityEngine;
using UnityEngine.Video;
using System.Collections;

public class StoryEventManager : MonoBehaviour
{
    public static StoryEventManager Instance;

    [Header("Events")]
    public StoryEventData[] possibleEvents;

    [Header("Random Timing")]
    public bool autoTriggerEvents = true;
    public float minEventTime = 20f;
    public float maxEventTime = 40f;

    [Header("Event Intro Video")]
    public GameObject eventVideoPanel;
    public VideoPlayer eventVideoPlayer;
    public VideoClip eventIntroVideo;

    bool eventRunning = false;
    bool videoStartedOrFinished = false;
    StoryEventData pendingEvent;

    public bool IsEventRunning => eventRunning;

    void Awake()
    {
        Instance = this;

        if (eventVideoPanel != null)
            eventVideoPanel.SetActive(false);

        if (eventVideoPlayer != null)
        {
            eventVideoPlayer.playOnAwake = false;
            eventVideoPlayer.isLooping = false;
            eventVideoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        }
    }

    void Start()
    {
        if (eventVideoPlayer != null)
        {
            eventVideoPlayer.loopPointReached += OnVideoFinished;
            eventVideoPlayer.prepareCompleted += OnVideoPrepared;
            eventVideoPlayer.errorReceived += OnVideoError;
            eventVideoPlayer.started += OnVideoStarted;
        }

        StartCoroutine(EventLoop());
    }

    void Update()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.E) && !eventRunning && autoTriggerEvents)
        {
            TriggerRandomEvent();
        }
#endif
    }

    IEnumerator EventLoop()
    {
        while (true)
        {
            float wait = Random.Range(minEventTime, maxEventTime);
            yield return new WaitForSeconds(wait);

            if (autoTriggerEvents && !eventRunning && Time.timeScale > 0f)
            {
                TriggerRandomEvent();
            }
        }
    }

    public void TriggerRandomEvent()
    {
        if (possibleEvents == null || possibleEvents.Length == 0 || eventRunning)
            return;

        int random = Random.Range(0, possibleEvents.Length);
        pendingEvent = possibleEvents[random];

        StartEventIntro();
    }

    public bool TriggerSpecificEvent(StoryEventData eventData)
    {
        if (eventData == null || eventRunning)
            return false;

        pendingEvent = eventData;
        StartEventIntro();
        return true;
    }

    void StartEventIntro()
    {
        eventRunning = true;
        videoStartedOrFinished = false;
        Time.timeScale = 0f;

        if (eventVideoPanel == null || eventVideoPlayer == null || eventIntroVideo == null)
        {
            ShowPendingEvent();
            return;
        }

        eventVideoPanel.SetActive(true);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.eventVideoSound, true);

        eventVideoPlayer.Stop();
        eventVideoPlayer.clip = eventIntroVideo;
        eventVideoPlayer.Prepare();

        StartCoroutine(VideoPrepareTimeout());
    }

    IEnumerator VideoPrepareTimeout()
    {
        yield return new WaitForSecondsRealtime(4f);

        if (!videoStartedOrFinished && eventRunning)
        {
            Debug.LogWarning("Timeout preparando video del evento; mostrando panel directamente.");
            if (eventVideoPanel != null)
                eventVideoPanel.SetActive(false);

            ShowPendingEvent();
        }
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        if (vp != eventVideoPlayer)
            return;

        videoStartedOrFinished = true;
        eventVideoPlayer.Play();
    }

    void OnVideoStarted(VideoPlayer vp)
    {
        videoStartedOrFinished = true;
    }

    void OnVideoFinished(VideoPlayer vp)
    {
        videoStartedOrFinished = true;

        if (eventVideoPanel != null)
            eventVideoPanel.SetActive(false);

        ShowPendingEvent();
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        videoStartedOrFinished = true;
        Debug.LogError("Error en VideoPlayer del evento: " + message);

        if (eventVideoPanel != null)
            eventVideoPanel.SetActive(false);

        ShowPendingEvent();
    }

    void ShowPendingEvent()
    {
        if (pendingEvent == null || EventUIManager.Instance == null)
        {
            Time.timeScale = 1f;
            eventRunning = false;
            return;
        }

        EventUIManager.Instance.ShowEvent(pendingEvent);
    }

    public void NotifyEventClosed()
    {
        eventRunning = false;
        pendingEvent = null;
    }

    void OnDestroy()
    {
        if (eventVideoPlayer != null)
        {
            eventVideoPlayer.loopPointReached -= OnVideoFinished;
            eventVideoPlayer.prepareCompleted -= OnVideoPrepared;
            eventVideoPlayer.errorReceived -= OnVideoError;
            eventVideoPlayer.started -= OnVideoStarted;
        }
    }
}