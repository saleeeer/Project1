using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TutorialManager : MonoBehaviour
{
    private enum TutorialStep
    {
        Intro,
        SpawnShip,
        ExplainShipTypes,
        ShowingShipBanners,
        FleetSelection,
        MoveToNeutral,
        CaptureNeutral,
        ExplainSpecialPlanets,
        TutorialEventIntro,
        TutorialEventActive,
        TutorialEventOutcome,
        OrderAttack,
        Combat,
        Finished
    }

    [Header("UI")]
    public GameObject tutorialPanel;
    public TextMeshProUGUI instructionText;
    public Button actionButton;
    public TextMeshProUGUI actionButtonText;

    [Header("Bloqueo de Interfaz (Opcional)")]
    [Tooltip("Arrastra aca el Canvas que queres bloquear durante las pancartas.")]
    public Canvas uiCanvasToBlock;

    [Header("Pancartas de Naves (Secuencia Automatica)")]
    [Tooltip("Opcional: contenedor padre de las pancartas.")]
    public GameObject shipBannersContainer;
    public GameObject fighterBanner;
    public GameObject bomberBanner;
    public GameObject commanderBanner;
    [Tooltip("Segundos que permanece visible cada pancarta antes de pasar a la siguiente.")]
    public float bannerDisplayDuration = 4f;

    [Header("Efecto Holograma (Igual al Tooltip)")]
    public float bannerOpenDuration = 0.18f;
    public float bannerCloseDuration = 0.14f;
    public float barFillDuration = 0.6f;
    public bool enableBannerFlicker = true;
    public bool playBannerSound = true;

    [Header("Pointer / Guided UI (Opcional)")]
    public TutorialPointer pointer;
    public RectTransform spawnButtonTarget;
    public RectTransform fleetSelectorTarget;

    [Header("Tutorial Planets")]
    public PlanetData playerHome;
    public PlanetData neutralPlanet;
    public PlanetData enemyPlanet;

    [Header("Tutorial Event")]
    [Tooltip("Evento que se disparara en el tutorial. Si queda vacio, usa el primero de StoryEventManager.")]
    public StoryEventData tutorialEvent;

    [Header("Tutorial Setup")]
    public int startingUnits = 20;
    public int startingCredits = 1000;
    public ShipType enemyTutorialShipType = ShipType.Fighter;
    public float enemyDemoAttackRange = 10f;

    [Header("Scene")]
    public string gameplaySceneName = "Level";

    GameManager gm;

    int playerEmpireIndex;
    int enemyEmpireIndex;

    int shipsBeforeSpawn;
    int fleetSelectionVersionBefore;

    ShipMovement tutorialEnemyShip;
    bool enemySpawned = false;
    bool lastEventSucceeded = false;

    TutorialStep currentStep;
    Coroutine shipBannersRoutine;

    readonly Dictionary<Image, float> bannerBarTargets = new Dictionary<Image, float>();

    string currentMessageEs = "";
    string currentMessageEn = "";
    string currentButtonEs = "";
    string currentButtonEn = "";
    bool currentShowButton = false;

    const string HighlightStart = "<b><color=#FFD95A>";
    const string HighlightEnd = "</color></b>";

    string H(string text) => HighlightStart + text + HighlightEnd;

    string L(string spanish, string english)
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        return isEn ? english : spanish;
    }

    void Start()
    {
        if (actionButton != null)
            actionButton.onClick.AddListener(OnActionButtonPressed);

        CacheBannerBarTargets(fighterBanner);
        CacheBannerBarTargets(bomberBanner);
        CacheBannerBarTargets(commanderBanner);

        HideAllShipBanners();
        SetInputBlocked(false);

        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;

        StartCoroutine(InitializeTutorial());
    }

    void HandleLanguageChanged(GameLanguage newLanguage)
    {
        if (tutorialPanel == null || !tutorialPanel.activeSelf)
            return;

        if (instructionText != null)
            instructionText.text = L(currentMessageEs, currentMessageEn);

        if (actionButtonText != null && currentShowButton)
            actionButtonText.text = L(currentButtonEs, currentButtonEn);
    }

    IEnumerator InitializeTutorial()
    {
        yield return null;

        gm = GameManager.Instance;

        if (gm == null)
        {
            Debug.LogError("TutorialManager: falta GameManager.");
            yield break;
        }

        if (gm.empires.Count < 2)
        {
            Debug.LogError("TutorialManager necesita dos imperios configurados.");
            yield break;
        }

        if (playerHome == null || neutralPlanet == null || enemyPlanet == null)
        {
            Debug.LogError("Asigna Player Home, Neutral Planet y Enemy Planet.");
            yield break;
        }

        playerEmpireIndex = gm.playerEmpireIndex;

        if (playerEmpireIndex < 0 || playerEmpireIndex >= gm.empires.Count)
        {
            Debug.LogError("El imperio del jugador no es valido.");
            yield break;
        }

        enemyEmpireIndex = playerEmpireIndex == 0 ? 1 : 0;

        if (pointer == null)
            pointer = TutorialPointer.Instance;

        if (StoryEventManager.Instance != null)
            StoryEventManager.Instance.autoTriggerEvents = false;

        if (EventUIManager.Instance != null)
        {
            EventUIManager.Instance.OnEventResolved += HandleTutorialEventResolved;
            EventUIManager.Instance.OnEventClosed += HandleTutorialEventClosed;
        }

        SetupScenario();

        if (pointer != null)
            pointer.Hide();

        ShowStep(
            TutorialStep.Intro,
            "Bienvenido a Battle in the Stars!\n\n" +
            "En este tutorial aprenderas a construir naves, " +
            "mover tu flota, conquistar planetas y combatir " +
            "contra el imperio rival.\n\n" +
            "Completa cada objetivo para avanzar.",
            "Welcome to Battle in the Stars!\n\n" +
            "In this tutorial you will learn how to build ships, " +
            "move your fleet, conquer planets, and fight " +
            "against the rival empire.\n\n" +
            "Complete each objective to advance.",
            true,
            "Comenzar",
            "Start"
        );
    }

    void SetupScenario()
    {
        ConnectTutorialPlanets();

        playerHome.SetOwner(playerEmpireIndex);
        neutralPlanet.SetOwner(-1);
        enemyPlanet.SetOwner(enemyEmpireIndex);

        playerHome.units = Mathf.Clamp(startingUnits, 0, playerHome.maxUnits);
        neutralPlanet.units = 0;
        enemyPlanet.units = 0;

        int creditsNeeded = startingCredits - gm.GetCredits(playerEmpireIndex);
        if (creditsNeeded > 0)
            gm.AddCredits(playerEmpireIndex, creditsNeeded);

        enemyPlanet.minUnitsToSend = int.MaxValue;
        enemyPlanet.SetTutorialVisibility(false, false);

        gm.selectedOriginPlanet = null;
        gm.selectedPlanet = null;
    }

    void Update()
    {
        if (gm == null)
            return;

        switch (currentStep)
        {
            case TutorialStep.SpawnShip:
                if (pointer != null)
                {
                    if (gm.selectedPlanet == playerHome && spawnButtonTarget != null)
                        pointer.PointAtUI(spawnButtonTarget);
                    else
                        pointer.PointAtWorld(playerHome.transform);
                }

                if (CountPlayerShips() >= shipsBeforeSpawn + 8)
                {
                    if (pointer != null)
                        pointer.Hide();

                    BeginShipTypesStep();
                }
                break;

            case TutorialStep.FleetSelection:
                if (pointer != null)
                {
                    if (fleetSelectorTarget != null && fleetSelectorTarget.gameObject.activeInHierarchy)
                        pointer.PointAtUI(fleetSelectorTarget);
                    else
                        pointer.Hide();
                }

                if (FleetSelectorUI.Instance != null &&
                    FleetSelectorUI.Instance.SelectionVersion > fleetSelectionVersionBefore)
                {
                    if (pointer != null)
                        pointer.Hide();

                    BeginMoveStep();
                }
                break;

            case TutorialStep.MoveToNeutral:
                if (pointer != null)
                    pointer.PointAtWorld(neutralPlanet.transform);

                if (HasPlayerOrderTo(neutralPlanet))
                {
                    if (pointer != null)
                        pointer.Hide();

                    ShowStep(
                        TutorialStep.CaptureNeutral,
                        "Orden de movimiento recibida!\n\n" +
                        "Tus naves viajaran al planeta neutral. " +
                        "Cuando lleguen, comenzaran a capturarlo. " +
                        "Espera a que el planeta pase a ser tuyo.",
                        "Move order received!\n\n" +
                        "Your ships will travel to the neutral planet. " +
                        "When they arrive, they will start capturing it. " +
                        "Wait until the planet becomes yours.",
                        false
                    );
                }
                break;

            case TutorialStep.CaptureNeutral:
                if (neutralPlanet.ownerEmpireIndex == playerEmpireIndex)
                {
                    BeginSpecialPlanetsInfoStep();
                }
                break;

            case TutorialStep.OrderAttack:
                if (pointer != null)
                {
                    if (gm.selectedPlanet == neutralPlanet || gm.selectedOriginPlanet == neutralPlanet)
                        pointer.PointAtWorld(enemyPlanet.transform);
                    else
                        pointer.PointAtWorld(neutralPlanet.transform);
                }

                if (HasPlayerOrderTo(enemyPlanet))
                {
                    if (pointer != null)
                        pointer.Hide();

                    ShowStep(
                        TutorialStep.Combat,
                        "La flota esta en camino!\n\n" +
                        "Cuando las naves enemigas esten dentro " +
                        "del rango de ataque, comenzaran a dispararse " +
                        "automaticamente.\n\n" +
                        "Destrui la nave defensora del otro imperio. " +
                        "Si necesitas refuerzos, podes construir mas " +
                        "naves y volver a dar la orden de ataque.",
                        "The fleet is on its way!\n\n" +
                        "When enemy ships are within " +
                        "attack range, they will start firing " +
                        "automatically.\n\n" +
                        "Destroy the defending ship from the other empire. " +
                        "If you need reinforcements, you can build more " +
                        "ships and give the attack order again.",
                        false
                    );
                }
                break;

            case TutorialStep.Combat:
                if (enemySpawned && tutorialEnemyShip == null)
                {
                    if (pointer != null)
                        pointer.Hide();

                    ShowStep(
                        TutorialStep.Finished,
                        "Tutorial completado!\n\n" +
                        "Ya sabes construir naves, moverlas, " +
                        "capturar planetas estrategicos y combatir contra otro imperio.\n\n" +
                        "Ahora estas listo para conquistar la galaxia.",
                        "Tutorial completed!\n\n" +
                        "You now know how to build ships, move them, " +
                        "capture strategic planets, and fight against another empire.\n\n" +
                        "Now you are ready to conquer the galaxy.",
                        true,
                        "Ir a la partida",
                        "Go to match"
                    );
                }
                break;
        }
    }

    // ================= BLOQUEO DE INTERFAZ =================

    void SetInputBlocked(bool blocked)
    {
        if (uiCanvasToBlock == null)
            return;

        GraphicRaycaster raycaster = uiCanvasToBlock.GetComponent<GraphicRaycaster>();
        if (raycaster != null)
            raycaster.enabled = !blocked;
    }

    // ================= PANCARTAS AUTOMATICAS CON EFECTO HOLOGRAMA =================

    void HideAllShipBanners()
    {
        if (fighterBanner != null) fighterBanner.SetActive(false);
        if (bomberBanner != null) bomberBanner.SetActive(false);
        if (commanderBanner != null) commanderBanner.SetActive(false);
        if (shipBannersContainer != null) shipBannersContainer.SetActive(false);
    }

    bool IsFillBar(Image img, GameObject banner)
    {
        if (img == null || img.gameObject == banner)
            return false;

        if (img.type != Image.Type.Filled)
            return false;

        // Ignorar si tiene otra Image Filled como hija (es un fondo/padre, no el fill)
        Image[] children = img.GetComponentsInChildren<Image>(true);
        foreach (Image child in children)
        {
            if (child != img && child.type == Image.Type.Filled)
                return false;
        }

        return true;
    }

    void CacheBannerBarTargets(GameObject banner)
    {
        if (banner == null)
            return;

        Image[] images = banner.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (IsFillBar(img, banner) && !bannerBarTargets.ContainsKey(img))
            {
                bannerBarTargets[img] = img.fillAmount;
            }
        }
    }

    void ResetBannerBars(GameObject banner)
    {
        if (banner == null)
            return;

        Image[] images = banner.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (IsFillBar(img, banner) && bannerBarTargets.ContainsKey(img))
            {
                img.fillAmount = 0f;
            }
        }
    }

    IEnumerator AnimateBannerBars(GameObject banner)
    {
        if (banner == null)
            yield break;

        Image[] images = banner.GetComponentsInChildren<Image>(true);
        List<Image> barsToAnimate = new List<Image>();

        foreach (Image img in images)
        {
            if (IsFillBar(img, banner) && bannerBarTargets.ContainsKey(img))
            {
                img.fillAmount = 0f;
                barsToAnimate.Add(img);
            }
        }

        if (barsToAnimate.Count == 0)
            yield break;

        float duration = Mathf.Max(0.05f, barFillDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            foreach (Image img in barsToAnimate)
            {
                img.fillAmount = Mathf.Lerp(0f, bannerBarTargets[img], eased);
            }

            yield return null;
        }

        foreach (Image img in barsToAnimate)
        {
            img.fillAmount = bannerBarTargets[img];
        }
    }

    IEnumerator PlayShipBannersSequence()
    {
        currentStep = TutorialStep.ShowingShipBanners;

        // Bloquear la interfaz mientras duren las pancartas
        SetInputBlocked(true);

        // Ocultar el panel de instrucciones mientras se muestran las pancartas
        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        if (shipBannersContainer != null)
            shipBannersContainer.SetActive(true);

        float duration = Mathf.Max(0.5f, bannerDisplayDuration);
        GameObject[] banners = { fighterBanner, bomberBanner, commanderBanner };

        for (int i = 0; i < banners.Length; i++)
        {
            GameObject banner = banners[i];
            if (banner == null)
                continue;

            // Asegurarse de que solo esta pancarta este activa
            for (int j = 0; j < banners.Length; j++)
            {
                if (banners[j] != null)
                    banners[j].SetActive(j == i);
            }

            // Arrancar barras en 0 antes de desplegar el holograma
            ResetBannerBars(banner);

            // Efecto de apertura holografica + sonido de tooltip
            yield return StartCoroutine(PlayBannerOpen(banner));

            // Llenar las barras hasta el limite que les pusiste en el Inspector
            yield return StartCoroutine(AnimateBannerBars(banner));

            // Esperar el tiempo configurado en el Inspector
            yield return new WaitForSecondsRealtime(duration);

            // Efecto de cierre holografico en reversa
            yield return StartCoroutine(PlayBannerClose(banner));

            banner.SetActive(false);
        }

        // Apagar contenedor, desbloquear interfaz y volver al panel de instrucciones
        HideAllShipBanners();
        SetInputBlocked(false);
        shipBannersRoutine = null;

        BeginFleetSelectionStep();
    }

    IEnumerator PlayBannerOpen(GameObject banner)
    {
        RectTransform rect = banner.GetComponent<RectTransform>();
        CanvasGroup cg = banner.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = banner.AddComponent<CanvasGroup>();

        Vector3 baseScale = rect != null ? rect.localScale : banner.transform.localScale;
        if (baseScale == Vector3.zero)
            baseScale = Vector3.one;

        if (playBannerSound && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.tooltipOpen, true);

        float duration = Mathf.Max(0.05f, bannerOpenDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float multX;
            float multY;

            if (t < 0.35f)
            {
                float p = t / 0.35f;
                multX = Mathf.Lerp(0.15f, 1.03f, p);
                multY = 0.04f;
            }
            else
            {
                float p = (t - 0.35f) / 0.65f;
                float easeOut = 1f - Mathf.Pow(1f - p, 3f);
                multX = Mathf.Lerp(1.03f, 1f, easeOut);
                multY = Mathf.Lerp(0.04f, 1f, easeOut);
            }

            Vector3 newScale = new Vector3(
                baseScale.x * multX,
                baseScale.y * multY,
                baseScale.z
            );

            if (rect != null)
                rect.localScale = newScale;
            else
                banner.transform.localScale = newScale;

            if (cg != null)
            {
                if (enableBannerFlicker && t < 0.45f)
                    cg.alpha = Mathf.Sin(t * 75f) > 0f ? 0.95f : 0.35f;
                else
                    cg.alpha = Mathf.Lerp(0.75f, 1f, t);
            }

            yield return null;
        }

        if (rect != null)
            rect.localScale = baseScale;
        else
            banner.transform.localScale = baseScale;

        if (cg != null)
            cg.alpha = 1f;
    }

    IEnumerator PlayBannerClose(GameObject banner)
    {
        RectTransform rect = banner.GetComponent<RectTransform>();
        CanvasGroup cg = banner.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = banner.AddComponent<CanvasGroup>();

        Vector3 baseScale = rect != null ? rect.localScale : banner.transform.localScale;
        if (baseScale == Vector3.zero)
            baseScale = Vector3.one;

        if (playBannerSound && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.tooltipOpen, true, 0.85f);

        float duration = Mathf.Max(0.05f, bannerCloseDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float multX;
            float multY;

            if (t < 0.65f)
            {
                float p = t / 0.65f;
                float easeIn = p * p;
                multX = Mathf.Lerp(1f, 1.03f, easeIn);
                multY = Mathf.Lerp(1f, 0.04f, easeIn);
            }
            else
            {
                float p = (t - 0.65f) / 0.35f;
                multX = Mathf.Lerp(1.03f, 0.15f, p);
                multY = 0.04f;
            }

            Vector3 newScale = new Vector3(
                baseScale.x * multX,
                baseScale.y * multY,
                baseScale.z
            );

            if (rect != null)
                rect.localScale = newScale;
            else
                banner.transform.localScale = newScale;

            if (cg != null)
            {
                if (enableBannerFlicker && t > 0.55f)
                    cg.alpha = Mathf.Sin(t * 75f) > 0f ? 0.65f : 0.15f;
                else
                    cg.alpha = Mathf.Lerp(1f, 0.6f, t);
            }

            yield return null;
        }

        // Restaurar la escala base para la proxima vez que se active
        if (rect != null)
            rect.localScale = baseScale;
        else
            banner.transform.localScale = baseScale;

        if (cg != null)
            cg.alpha = 1f;
    }

    // ================= PASOS =================

    void BeginSpawnStep()
    {
        shipsBeforeSpawn = CountPlayerShips();

        ShowStep(
            TutorialStep.SpawnShip,
            "OBJETIVO 1: CONSTRUIR TU FLOTA\n\n" +
            $"Hace {H("CLICK IZQUIERDO")} sobre tu planeta base " +
            $"y usa el {H("BOTON DE SPAWN")} del HUD para construir naves.\n\n" +
            $"Necesitas construir {H("8 NAVES")} para continuar.\n\n" +
            "Recorda que necesitas unidades disponibles y creditos.",
            "OBJECTIVE 1: BUILD YOUR FLEET\n\n" +
            $"{H("LEFT-CLICK")} on your home planet " +
            $"and use the HUD {H("SPAWN BUTTON")} to build ships.\n\n" +
            $"You need to build {H("8 SHIPS")} to continue.\n\n" +
            "Remember you need available units and credits.",
            false
        );

        if (pointer != null)
            pointer.PointAtWorld(playerHome.transform);
    }

    void BeginShipTypesStep()
    {
        if (pointer != null)
            pointer.Hide();

        HideAllShipBanners();
        SetInputBlocked(false);

        ShowStep(
            TutorialStep.ExplainShipTypes,
            "TIPOS DE NAVES Y CUANDO USARLAS\n\n" +
            $"- {H("CAZA")}: Ideal para explorar temprano y atacar en numero.\n" +
            $"- {H("BOMBARDERO")}: Perfecto para romper defensas pesadas.\n" +
            $"- {H("COMANDO")}: Usala para liderar asaltos grandes.\n\n" +
            "",
            "SHIP TYPES AND WHEN TO USE THEM\n\n" +
            $"- {H("FIGHTER")}: Ideal for early scouting and swarming.\n" +
            $"- {H("BOMBER")}: Perfect for breaking heavy defenses.\n" +
            $"- {H("COMMANDER")}: Use it to lead large assaults.\n\n" +
            "",
            true,
            "Continuar",
            "Continue"
        );
    }

    void BeginFleetSelectionStep()
    {
        HideAllShipBanners();
        SetInputBlocked(false);

        if (FleetSelectorUI.Instance == null)
        {
            Debug.LogError("TutorialManager: no se encontro FleetSelectorUI.");
            return;
        }

        fleetSelectionVersionBefore = FleetSelectorUI.Instance.SelectionVersion;

        ShowStep(
            TutorialStep.FleetSelection,
            "OBJETIVO 2: SELECCIONAR LA CANTIDAD DE NAVES DE TU FLOTA\n\n" +
            "Ahora que tenes varias naves, podes elegir cuantas enviar!\n\n" +
            $"1. Presiona {H("CTRL")} para abrir el selector de flotas.\n" +
            $"2. Elegi entre enviar {H("1, 4 u 8")} naves.\n\n" +
            "Selecciona una de las opciones para continuar.",
            "OBJECTIVE 2: SELECT YOUR FLEET SIZE\n\n" +
            "Now that you have several ships, you can choose how many to send!\n\n" +
            $"1. Press {H("CTRL")} to open the fleet selector.\n" +
            $"2. Choose between sending {H("1, 4, or 8")} ships.\n\n" +
            "Select one of the options to continue.",
            false
        );
    }

    void BeginMoveStep()
    {
        ShowStep(
            TutorialStep.MoveToNeutral,
            "OBJETIVO 3: MOVER TU FLOTA\n\n" +
            $"Hace {H("CLICK DERECHO")} sobre el planeta neutral " +
            "del mapa para enviar la cantidad de naves que elegiste.\n\n" +
            "Las naves viajaran automaticamente y comenzaran " +
            "a capturar el planeta cuando lleguen.",
            "OBJECTIVE 3: MOVE YOUR FLEET\n\n" +
            $"{H("RIGHT-CLICK")} on the neutral planet " +
            "on the map to send the number of ships you chose.\n\n" +
            "Your ships will travel automatically and begin " +
            "capturing the planet upon arrival.",
            false
        );

        if (pointer != null)
            pointer.PointAtWorld(neutralPlanet.transform);
    }

    void BeginSpecialPlanetsInfoStep()
    {
        if (pointer != null)
            pointer.Hide();

        ShowStep(
            TutorialStep.ExplainSpecialPlanets,
            "PLANETA NEUTRAL CAPTURADO!\n\n" +
            $"Los planetas neutrales dan una mejora leve, pero la clave son los {H("PLANETAS ESPECIALES")}:\n\n" +
            "- Dan muchos mas creditos y potenciadores altos.\n" +
            "- Sus bonificaciones crecen mientras los mantengas.\n" +
            "- Te permiten superar eventos galacticos dificiles.",
            "NEUTRAL PLANET CAPTURED!\n\n" +
            $"Neutral planets give a small boost, but the key is {H("SPECIAL PLANETS")}:\n\n" +
            "- They grant far more credits and stronger buffs.\n" +
            "- Their bonuses grow the longer you hold them.\n" +
            "- They help you pass difficult galactic events.",
            true,
            "Continuar",
            "Continue"
        );
    }

    void BeginTutorialEventIntroStep()
    {
        if (pointer != null)
            pointer.Hide();

        ShowStep(
            TutorialStep.TutorialEventIntro,
            "EVENTOS GALACTICOS\n\n" +
            "En partida aparecen eventos donde tenes que elegir una opcion.\n\n" +
            $"Los eventos usan las {H("ESTADISTICAS DE TU IMPERIO")} " +
            "(Poder, Aguante, Precision, Autoestima e Inteligencia) " +
            "para calcular tu probabilidad de exito.\n\n" +
            "Si cumplis los requisitos ganas premios; si fallas, sufris penalizaciones.",
            "GALACTIC EVENTS\n\n" +
            "During a match, events appear forcing you to choose an option.\n\n" +
            $"Events use your {H("EMPIRE STATS")} " +
            "(Power, Defense, Accuracy, Morale, and Intelligence) " +
            "to calculate your chance of success.\n\n" +
            "Meet the requirements to earn rewards; fail and suffer penalties.",
            true,
            "Iniciar evento",
            "Start event"
        );
    }

    void LaunchTutorialEvent()
    {
        if (pointer != null)
            pointer.Hide();

        StoryEventData eventToTrigger = tutorialEvent;

        if (eventToTrigger == null &&
            StoryEventManager.Instance != null &&
            StoryEventManager.Instance.possibleEvents != null &&
            StoryEventManager.Instance.possibleEvents.Length > 0)
        {
            eventToTrigger = StoryEventManager.Instance.possibleEvents[0];
        }

        if (StoryEventManager.Instance == null || eventToTrigger == null)
        {
            Debug.LogWarning("TutorialManager: no hay evento configurado; saltando al combate.");
            BeginEnemyStep();
            return;
        }

        currentStep = TutorialStep.TutorialEventActive;
        lastEventSucceeded = false;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(false);

        if (!StoryEventManager.Instance.TriggerSpecificEvent(eventToTrigger))
        {
            if (tutorialPanel != null)
                tutorialPanel.SetActive(true);

            BeginEnemyStep();
        }
    }

    void HandleTutorialEventResolved(bool success)
    {
        if (currentStep != TutorialStep.TutorialEventActive)
            return;

        lastEventSucceeded = success;
    }

    void HandleTutorialEventClosed()
    {
        if (currentStep != TutorialStep.TutorialEventActive)
            return;

        if (lastEventSucceeded)
        {
            ShowStep(
                TutorialStep.TutorialEventOutcome,
                "EVENTO SUPERADO!\n\n" +
                "Cumpliste los requisitos y ganaste recompensas para tu imperio.",
                "EVENT PASSED!\n\n" +
                "You met the requirements and earned rewards for your empire.",
                true,
                "Continuar",
                "Continue"
            );
        }
        else
        {
            ShowStep(
                TutorialStep.TutorialEventOutcome,
                "FALLASTE EL EVENTO!\n\n" +
                "No alcanzaste las estadisticas minimas y sufriste una penalizacion. Conquista planetas especiales para hacerte mas fuerte.",
                "EVENT FAILED!\n\n" +
                "You did not reach the minimum stats and suffered a penalty. Conquer special planets to grow stronger.",
                true,
                "Continuar",
                "Continue"
            );
        }
    }

    void BeginEnemyStep()
    {
        if (!SpawnTutorialEnemy())
        {
            if (pointer != null)
                pointer.Hide();

            ShowStep(
                TutorialStep.Finished,
                "No se pudo crear la nave enemiga de practica.\n\n" +
                "Revisa que los prefabs de ambos imperios esten " +
                "asignados en el GameManager.",
                "Could not spawn the practice enemy ship.\n\n" +
                "Check that the prefabs for both empires are " +
                "assigned in GameManager.",
                true,
                "Ir a la partida",
                "Go to match"
            );

            return;
        }

        enemyPlanet.SetTutorialVisibility(true, true);

        ShowStep(
            TutorialStep.OrderAttack,
            "OBJETIVO 4: ATACAR AL OTRO IMPERIO\n\n" +
            "El enemigo controla un planeta estrategico. " +
            $"Hace {H("CLICK IZQUIERDO")} sobre tu nuevo planeta para controlar las naves de ahi " +
            $"y {H("CLICK DERECHO")} sobre el planeta enemigo para ordenar el ataque.\n\n" +
            "Hay una nave defensora esperando. " +
            "Las naves comenzaran a combatir automaticamente " +
            "cuando entren en rango.",
            "OBJECTIVE 4: ATTACK THE OTHER EMPIRE\n\n" +
            "The enemy controls a strategic planet. " +
            $"{H("LEFT-CLICK")} on your new planet to control the ships there " +
            $"and {H("RIGHT-CLICK")} on the enemy planet to order the attack.\n\n" +
            "A defending ship is waiting. " +
            "Your ships will start fighting automatically " +
            "once they enter range.",
            false
        );

        if (pointer != null)
            pointer.PointAtWorld(neutralPlanet.transform);
    }

    // ================= CONEXIONES DEL TUTORIAL =================

    void ConnectTutorialPlanets()
    {
        if (playerHome == null || neutralPlanet == null || enemyPlanet == null)
        {
            Debug.LogError("TutorialManager: no se pudieron conectar los planetas. Revisa las referencias.");
            return;
        }

        if (!playerHome.neighbors.Contains(neutralPlanet))
            playerHome.neighbors.Add(neutralPlanet);

        if (!neutralPlanet.neighbors.Contains(playerHome))
            neutralPlanet.neighbors.Add(playerHome);

        if (!neutralPlanet.neighbors.Contains(enemyPlanet))
            neutralPlanet.neighbors.Add(enemyPlanet);

        if (!enemyPlanet.neighbors.Contains(neutralPlanet))
            enemyPlanet.neighbors.Add(neutralPlanet);

        Debug.Log("TutorialManager: conexiones entre planetas del tutorial configuradas correctamente.");
    }

    // ================= ENEMIGO DE PRACTICA =================

    bool SpawnTutorialEnemy()
    {
        GameObject prefab = gm.GetShipPrefab(enemyTutorialShipType, enemyEmpireIndex);

        if (prefab == null)
        {
            Debug.LogError("TutorialManager: no se encontro el prefab enemigo.");
            return false;
        }

        GameObject enemyObject = Instantiate(
            prefab,
            enemyPlanet.transform.position,
            Quaternion.identity
        );

        tutorialEnemyShip = enemyObject.GetComponent<ShipMovement>();

        if (tutorialEnemyShip == null)
        {
            Destroy(enemyObject);
            Debug.LogError("El prefab enemigo necesita ShipMovement.");
            return false;
        }

        tutorialEnemyShip.empireIndex = enemyEmpireIndex;
        tutorialEnemyShip.isPlayerControlled = false;
        tutorialEnemyShip.currentPlanet = enemyPlanet;
        tutorialEnemyShip.targetPlanet = null;

        tutorialEnemyShip.orbitSpeed = 0f;
        tutorialEnemyShip.path.Clear();

        AIShipController enemyAI = enemyObject.GetComponent<AIShipController>();
        if (enemyAI != null)
            enemyAI.enabled = false;

        ShipCombat enemyCombat = enemyObject.GetComponent<ShipCombat>();
        if (enemyCombat != null)
            enemyCombat.attackRange = Mathf.Max(enemyCombat.attackRange, enemyDemoAttackRange);

        enemySpawned = true;
        return true;
    }

    // ================= COMPROBACIONES =================

    int CountPlayerShips()
    {
        int count = 0;

        foreach (ShipMovement ship in gm.allShips)
        {
            if (ship == null)
                continue;

            if (ship.empireIndex == playerEmpireIndex && ship.isPlayerControlled)
                count++;
        }

        return count;
    }

    bool HasPlayerOrderTo(PlanetData planet)
    {
        if (planet == null)
            return false;

        foreach (ShipMovement ship in gm.allShips)
        {
            if (ship == null)
                continue;

            if (ship.empireIndex != playerEmpireIndex || !ship.isPlayerControlled)
                continue;

            if (ship.targetPlanet == planet || ship.currentPlanet == planet)
                return true;
        }

        return false;
    }

    // ================= UI =================

    void ShowStep(
        TutorialStep step,
        string messageEs,
        string messageEn,
        bool showButton,
        string buttonLabelEs = "",
        string buttonLabelEn = ""
    )
    {
        currentStep = step;
        currentMessageEs = messageEs;
        currentMessageEn = messageEn;
        currentShowButton = showButton;
        currentButtonEs = buttonLabelEs;
        currentButtonEn = buttonLabelEn;

        if (tutorialPanel != null)
            tutorialPanel.SetActive(true);

        if (instructionText != null)
            instructionText.text = L(messageEs, messageEn);

        if (actionButton != null)
            actionButton.gameObject.SetActive(showButton);

        if (actionButtonText != null && showButton)
            actionButtonText.text = L(buttonLabelEs, buttonLabelEn);
    }

    public void OnActionButtonPressed()
    {
        if (currentStep == TutorialStep.Intro)
        {
            BeginSpawnStep();
        }
        else if (currentStep == TutorialStep.ExplainShipTypes)
        {
            if (shipBannersRoutine != null)
                StopCoroutine(shipBannersRoutine);

            shipBannersRoutine = StartCoroutine(PlayShipBannersSequence());
        }
        else if (currentStep == TutorialStep.ExplainSpecialPlanets)
        {
            BeginTutorialEventIntroStep();
        }
        else if (currentStep == TutorialStep.TutorialEventIntro)
        {
            LaunchTutorialEvent();
        }
        else if (currentStep == TutorialStep.TutorialEventOutcome)
        {
            BeginEnemyStep();
        }
        else if (currentStep == TutorialStep.Finished)
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    void OnDestroy()
    {
        if (shipBannersRoutine != null)
            StopCoroutine(shipBannersRoutine);

        SetInputBlocked(false);

        if (actionButton != null)
            actionButton.onClick.RemoveListener(OnActionButtonPressed);

        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;

        if (EventUIManager.Instance != null)
        {
            EventUIManager.Instance.OnEventResolved -= HandleTutorialEventResolved;
            EventUIManager.Instance.OnEventClosed -= HandleTutorialEventClosed;
        }
    }
}