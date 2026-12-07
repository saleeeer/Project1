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
    PlanetData pendingTargetPlanet;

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
        pendingTargetPlanet = null;

        StartEventIntro();
    }

    public bool TriggerSpecificEvent(StoryEventData eventData, PlanetData preferredTargetPlanet = null)
    {
        if (eventData == null || eventRunning)
            return false;

        pendingEvent = eventData;
        pendingTargetPlanet = preferredTargetPlanet;
        StartEventIntro();
        return true;
    }

    public void ScheduleFollowUpEvent(StoryEventData nextEvent, float delay, PlanetData targetPlanet = null)
    {
        if (nextEvent == null)
            return;

        StartCoroutine(FollowUpRoutine(nextEvent, Mathf.Max(1f, delay), targetPlanet));
    }

    IEnumerator FollowUpRoutine(StoryEventData nextEvent, float delay, PlanetData targetPlanet)
    {
        yield return new WaitForSeconds(delay);

        // Si en ese momento hay otro evento abierto o el juego esta pausado, espera libremente
        while (eventRunning || Time.timeScale <= 0f)
            yield return null;

        if (!eventRunning)
            TriggerSpecificEvent(nextEvent, targetPlanet);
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

        EventUIManager.Instance.ShowEvent(pendingEvent, pendingTargetPlanet);
    }

    public void NotifyEventClosed()
    {
        eventRunning = false;
        pendingEvent = null;
        pendingTargetPlanet = null;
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