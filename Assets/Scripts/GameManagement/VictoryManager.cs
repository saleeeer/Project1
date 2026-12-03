using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class VictoryManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;

    [Header("Transition Settings")]
    public float victoryAnimDuration = 0.45f;
    public float defeatAnimDuration = 0.55f;
    public float defeatShakeIntensity = 14f;

    bool gameEnded = false;

    Vector3 victoryBaseScale = Vector3.one;
    Vector3 defeatBaseScale = Vector3.one;
    Vector2 defeatBasePos = Vector2.zero;

    void Awake()
    {
        if (victoryPanel != null)
        {
            RectTransform vRect = victoryPanel.GetComponent<RectTransform>();
            if (vRect != null)
                victoryBaseScale = vRect.localScale;
        }

        if (defeatPanel != null)
        {
            RectTransform dRect = defeatPanel.GetComponent<RectTransform>();
            if (dRect != null)
            {
                defeatBaseScale = dRect.localScale;
                defeatBasePos = dRect.anchoredPosition;
            }
        }
    }

    void Start()
    {
        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (defeatPanel != null)
            defeatPanel.SetActive(false);
    }

    void Update()
    {
        if (gameEnded)
            return;

        // ================= TEST =================

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.V))
        {
            Win();
            return;
        }

        if (Input.GetKeyDown(KeyCode.D))
        {
            Lose();
            return;
        }
#endif

        // ================= NORMAL =================

        CheckGameState();
    }

    void CheckGameState()
    {
        GameManager gm = GameManager.Instance;

        if (gm == null)
            return;

        int playerEmpire = gm.playerEmpireIndex;

        // Derrota
        if (!gm.IsEmpireAlive(playerEmpire))
        {
            Lose();
            return;
        }

        // Victoria
        bool enemyAlive = false;

        for (int i = 0; i < gm.empires.Count; i++)
        {
            if (i == playerEmpire)
                continue;

            if (gm.IsEmpireAlive(i))
            {
                enemyAlive = true;
                break;
            }
        }

        if (!enemyAlive)
        {
            Win();
        }
    }

    void Win()
    {
        gameEnded = true;

        StopGameplayMusic();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.victorySound
            );
        }

        Time.timeScale = 0f;

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            StartCoroutine(AnimateVictoryPanel());
        }
    }

    void Lose()
    {
        gameEnded = true;

        StopGameplayMusic();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.defeatSound
            );
        }

        Time.timeScale = 0f;

        if (defeatPanel != null)
        {
            defeatPanel.SetActive(true);
            StartCoroutine(AnimateDefeatPanel());
        }
    }

    void StopGameplayMusic()
    {
        if (AudioManager.Instance == null)
            return;

        AudioSource[] sources = AudioManager.Instance.GetComponentsInChildren<AudioSource>();
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null && sources[i].loop && sources[i].isPlaying)
                sources[i].Stop();
        }
    }

    IEnumerator AnimateVictoryPanel()
    {
        RectTransform rect = victoryPanel.GetComponent<RectTransform>();
        CanvasGroup cg = GetOrAddCanvasGroup(victoryPanel);

        cg.interactable = false;
        cg.blocksRaycasts = true;

        float duration = Mathf.Max(0.1f, victoryAnimDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Ease-out con leve overshoot triunfal (0.72 -> 1.04 -> 1.0)
            float scaleMult;
            if (t < 0.75f)
            {
                float p = t / 0.75f;
                float ease = 1f - Mathf.Pow(1f - p, 3f);
                scaleMult = Mathf.Lerp(0.72f, 1.04f, ease);
            }
            else
            {
                float p = (t - 0.75f) / 0.25f;
                scaleMult = Mathf.Lerp(1.04f, 1f, p);
            }

            if (rect != null)
                rect.localScale = victoryBaseScale * scaleMult;

            cg.alpha = Mathf.Clamp01(t * 2.2f);

            yield return null;
        }

        if (rect != null)
            rect.localScale = victoryBaseScale;

        cg.alpha = 1f;
        cg.interactable = true;
    }

    IEnumerator AnimateDefeatPanel()
    {
        RectTransform rect = defeatPanel.GetComponent<RectTransform>();
        CanvasGroup cg = GetOrAddCanvasGroup(defeatPanel);

        cg.interactable = false;
        cg.blocksRaycasts = true;

        float duration = Mathf.Max(0.1f, defeatAnimDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Descenso pesado + sacudida de fallo de sistema que se va calmando
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            float scaleMult = Mathf.Lerp(1.12f, 1f, ease);

            if (rect != null)
            {
                rect.localScale = defeatBaseScale * scaleMult;

                float damping = 1f - t;
                float shakeX = Mathf.Sin(t * 65f) * defeatShakeIntensity * damping;
                float shakeY = Mathf.Cos(t * 50f) * (defeatShakeIntensity * 0.4f) * damping;
                rect.anchoredPosition = defeatBasePos + new Vector2(shakeX, shakeY);
            }

            // Parpadeo de perdida de senal en el primer tramo
            if (t < 0.55f)
            {
                float flicker = Mathf.Sin(t * 80f) > -0.2f ? 0.9f : 0.25f;
                cg.alpha = flicker * Mathf.Clamp01(t * 3f);
            }
            else
            {
                cg.alpha = Mathf.Lerp(0.85f, 1f, (t - 0.55f) / 0.45f);
            }

            yield return null;
        }

        if (rect != null)
        {
            rect.localScale = defeatBaseScale;
            rect.anchoredPosition = defeatBasePos;
        }

        cg.alpha = 1f;
        cg.interactable = true;
    }

    CanvasGroup GetOrAddCanvasGroup(GameObject target)
    {
        CanvasGroup cg = target.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = target.AddComponent<CanvasGroup>();
        return cg;
    }

    public void Retry()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene("Menu");
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}