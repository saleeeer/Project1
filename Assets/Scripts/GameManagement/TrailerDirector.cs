using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TrailerDirector : MonoBehaviour
{
    public static TrailerDirector Instance;

    [Header("General")]
    [Tooltip("Arranca automaticamente la secuencia completa de 60s al darle Play.")]
    public bool autoPlayFullTrailer = false;
    [Tooltip("Muestra las placas de texto cinematografico en pantalla (tecla H para alternar).")]
    public bool showTitleCards = true;

    [Header("Camera")]
    public Camera mainCamera;
    [Tooltip("Si esta activo, respeta exactamente el Orthographic Size que ya tiene Main Camera en la escena.")]
    public bool keepSceneCameraSize = true;
    public float defaultOrthoSize = 11f;
    public float zoomOrthoSize = 11f;
    public float cameraSmoothSpeed = 5.5f;

    [Header("Scene Planets (Asignar en TrailerScene)")]
    [Tooltip("Planeta base de la Coalicion Zarn (Empire 0).")]
    public PlanetData zarnHomePlanet;
    [Tooltip("Planeta enemigo para el choque del Gancho (0:00 - 0:06).")]
    public PlanetData hookEnemyPlanet;
    [Tooltip("Planetas neutrales para conquistar en grupos de 1, 4 y 8 (0:06 - 0:18).")]
    public List<PlanetData> neutralTargetPlanets = new List<PlanetData>();
    [Tooltip("Planeta clave especial: Astra Prime o Dominia (0:32 - 0:44).")]
    public PlanetData specialRiskPlanet;
    [Tooltip("Base principal del Dominio de Eterion (Empire 1) para el contraataque final.")]
    public PlanetData eterionBasePlanet;

    [Header("Story Events (ScriptableObjects)")]
    [Tooltip("Evento galactico que congela la accion en el segundo 4.2.")]
    public StoryEventData hookEvent;
    [Tooltip("Crisis galactica del climax (0:44 - 0:53).")]
    public StoryEventData climaxEvent;

    [Header("UI & HUD References")]
    [Tooltip("Canvas principal del gameplay (se oculta en el cierre 0:53 - 1:00).")]
    public GameObject gameplayHUDRoot;
    [Tooltip("Cursor falso para animar la duda entre opciones en el climax.")]
    public RectTransform fakeTrailerCursor;

    [Header("Title Cards & Closing CTA UI")]
    public CanvasGroup titleCardCanvasGroup;
    public TextMeshProUGUI mainTitleCardText;
    public TextMeshProUGUI subTitleCardText;

    [Space(6)]
    public CanvasGroup closingScreenCanvasGroup;
    public Image gameLogoImage;
    public Image[] shipClassSilhouettes;
    public TextMeshProUGUI closingTitleText;
    public TextMeshProUGUI closingCtaText;

    [Header("Audio (Opcional)")]
    public AudioSource trailerMusicSource;
    public AudioClip trailerSoundtrack;
    public AudioClip glitchAlarmClip;
    public AudioClip retroUIClip;

    Vector3 targetCameraPos;
    float targetCameraSize;
    Coroutine activeSequence;
    Coroutine titleCardRoutine;

    void Awake()
    {
        Instance = this;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null)
        {
            targetCameraPos = mainCamera.transform.position;
            targetCameraSize = mainCamera.orthographicSize;

            if (keepSceneCameraSize)
            {
                defaultOrthoSize = mainCamera.orthographicSize;
                zoomOrthoSize = mainCamera.orthographicSize;
            }
        }

        HideAllOverlaysImmediate();
    }

    void Start()
    {
        // Desactivamos la IA autonoma en escena para que no arruine los encuadres del trailer
        AIShipController[] ais = FindObjectsOfType<AIShipController>();
        for (int i = 0; i < ais.Length; i++)
            ais[i].enabled = false;

        // Desactivamos eventos aleatorios automaticos; los dispara el TrailerDirector
        if (StoryEventManager.Instance != null)
            StoryEventManager.Instance.enabled = false;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.playerEmpireIndex = 0;
            GameManager.Instance.maxShipsPerEmpire = 250;
            GameManager.Instance.AddCredits(0, 99999);
            GameManager.Instance.AddCredits(1, 99999);
        }

        if (autoPlayFullTrailer)
            PlayFullTrailer();
    }

    void Update()
    {
        HandleHotkeys();
        UpdateCameraSmooth();
    }

    void HandleHotkeys()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            PlayFullTrailer();

        if (Input.GetKeyDown(KeyCode.Alpha1))
            StartBeat(Beat1_TheHook());

        if (Input.GetKeyDown(KeyCode.Alpha2))
            StartBeat(Beat2_GameplayLoop());

        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Q))
            StartBeat(Beat3A_ZarnFaction());

        if (Input.GetKeyDown(KeyCode.W))
            StartBeat(Beat3B_EterionFaction());

        if (Input.GetKeyDown(KeyCode.Alpha4))
            StartBeat(Beat4_SpecialPlanetsRisk());

        if (Input.GetKeyDown(KeyCode.Alpha5))
            StartBeat(Beat5_ClimaxAndCounterattack());

        if (Input.GetKeyDown(KeyCode.Alpha6))
            StartBeat(Beat6_ClosingCTA());

        if (Input.GetKeyDown(KeyCode.H))
        {
            showTitleCards = !showTitleCards;
            if (!showTitleCards)
                HideTitleCardImmediate();
        }
    }

    void UpdateCameraSmooth()
    {
        if (mainCamera == null)
            return;

        float dt = Time.unscaledDeltaTime;
        mainCamera.transform.position = Vector3.Lerp(
            mainCamera.transform.position,
            targetCameraPos,
            dt * cameraSmoothSpeed
        );

        if (!keepSceneCameraSize)
        {
            mainCamera.orthographicSize = Mathf.Lerp(
                mainCamera.orthographicSize,
                targetCameraSize,
                dt * cameraSmoothSpeed
            );
        }
    }

    public void PlayFullTrailer()
    {
        StartBeat(FullTrailerTimeline());
    }

    void StartBeat(IEnumerator routine)
    {
        Time.timeScale = 1f;

        if (activeSequence != null)
            StopCoroutine(activeSequence);

        if (EventUIManager.Instance != null && EventUIManager.Instance.IsEventOpen)
            EventUIManager.Instance.HideEvent();

        HideAllOverlaysImmediate();

        if (gameplayHUDRoot != null)
            gameplayHUDRoot.SetActive(true);

        activeSequence = StartCoroutine(routine);
    }

    // =========================================================================
    // SECUENCIA COMPLETA (0:00 - 1:00)
    // =========================================================================
    IEnumerator FullTrailerTimeline()
    {
        if (trailerMusicSource != null && trailerSoundtrack != null)
        {
            trailerMusicSource.clip = trailerSoundtrack;
            trailerMusicSource.volume = 1f;
            trailerMusicSource.Play();
        }

        // 0:00 - 0:06 | El Gancho
        yield return StartCoroutine(Beat1_TheHook());

        if (EventUIManager.Instance != null && EventUIManager.Instance.IsEventOpen)
            EventUIManager.Instance.HideEvent();

        Time.timeScale = 1f;

        // 0:06 - 0:18 | El Bucle Jugable
        yield return StartCoroutine(Beat2_GameplayLoop());

        // 0:18 - 0:32 | Asimetria de Facciones (7s Zarn + 7s Eterion)
        yield return StartCoroutine(Beat3A_ZarnFaction());
        yield return StartCoroutine(Beat3B_EterionFaction());

        // 0:32 - 0:44 | Riesgo de Planetas Especiales
        yield return StartCoroutine(Beat4_SpecialPlanetsRisk());

        // 0:44 - 0:53 | El Climax
        yield return StartCoroutine(Beat5_ClimaxAndCounterattack());

        // 0:53 - 1:00 | Cierre (CTA)
        yield return StartCoroutine(Beat6_ClosingCTA());

        activeSequence = null;
    }

    // =========================================================================
    // 0:00 - 0:06 | EL GANCHO
    // =========================================================================
    IEnumerator Beat1_TheHook()
    {
        ClearAllShips();
        HideTitleCardImmediate();

        if (zarnHomePlanet != null) zarnHomePlanet.SetOwner(0);
        if (hookEnemyPlanet != null) hookEnemyPlanet.SetOwner(1);

        Vector3 focusPoint = hookEnemyPlanet != null
            ? hookEnemyPlanet.transform.position
            : Vector3.zero;

        FocusCamera(focusPoint, zoomOrthoSize, instant: true);

        // Defensores enemigos orbitando el planeta objetivo
        SpawnSquadron(hookEnemyPlanet, 1, 6, 2, 0, forceAbilities: false);

        // Flota grande atacante de Cazas y Bombarderos chocando desde el flanco
        Vector3 attackOrigin = focusPoint + new Vector3(-5.8f, -1.4f, 0f);
        List<ShipMovement> attackers = SpawnSquadronAtPosition(
            attackOrigin,
            null,
            0,
            9,
            4,
            0,
            forceAbilities: true
        );

        // Esperamos 1 frame para que ShipMovement.Start() no los reubique en orbita
        yield return null;

        OrderDirectAssault(attackers, hookEnemyPlanet);

        // Batalla intensa durante 4.2 segundos sin texto
        yield return new WaitForSeconds(4.2f);

        // Corte abrupto: alarma/glitch y congelamiento con Evento Galactico
        if (trailerMusicSource != null)
            trailerMusicSource.Pause();

        if (AudioManager.Instance != null && glitchAlarmClip != null)
            AudioManager.Instance.PlaySFX(glitchAlarmClip, false, 1f);

        if (EventUIManager.Instance != null && hookEvent != null)
            EventUIManager.Instance.ShowEvent(hookEvent, zarnHomePlanet);
        else
            Time.timeScale = 0f;

        yield return new WaitForSecondsRealtime(1.8f);

        if (trailerMusicSource != null && !trailerMusicSource.isPlaying)
            trailerMusicSource.UnPause();
    }

    // =========================================================================
    // 0:06 - 0:18 | EL BUCLE JUGABLE (Grupos de 1, 4 y 8 naves)
    // =========================================================================
    IEnumerator Beat2_GameplayLoop()
    {
        ClearAllShips();
        FocusCamera(Vector3.zero, defaultOrthoSize, instant: false);

        if (zarnHomePlanet != null)
            zarnHomePlanet.SetOwner(0);

        for (int i = 0; i < neutralTargetPlanets.Count; i++)
        {
            if (neutralTargetPlanets[i] != null)
                neutralTargetPlanets[i].SetOwner(-1);
        }

        // Flota en planeta base lista para dividir en grupos de 1, 4 y 8
        SpawnSquadron(zarnHomePlanet, 0, 10, 3, 1, forceAbilities: false);
        yield return null;

        ShowTitleCard("CONQUISTA SISTEMAS", "", 5.5f);

        int[] groupSizes = { 1, 4, 8 };

        for (int step = 0; step < groupSizes.Length; step++)
        {
            int count = groupSizes[step];

            // Selecciona el tamano en la UI del juego para que se vea en camara
            if (FleetSelectorUI.Instance != null)
            {
                if (count == 1) FleetSelectorUI.Instance.SelectOne();
                else if (count == 4) FleetSelectorUI.Instance.SelectFour();
                else if (count == 8) FleetSelectorUI.Instance.SelectEight();
            }

            PlanetData target = (step < neutralTargetPlanets.Count && neutralTargetPlanets[step] != null)
                ? neutralTargetPlanets[step]
                : hookEnemyPlanet;

            if (zarnHomePlanet != null && target != null)
            {
                GameManager.Instance.selectedOriginPlanet = zarnHomePlanet;
                List<ShipMovement> sentShips = SendShipsFromPlanet(zarnHomePlanet, target, 0, count);

                // Si no habia Starlane directa configurada, forzamos la ruta directa
                if (sentShips.Count == 0)
                {
                    List<ShipMovement> fallback = GetOrbitingShips(zarnHomePlanet, 0, count);
                    OrderDirectAssault(fallback, target);
                }
            }

            if (step == 1)
                ShowTitleCard("FORJA TU IMPERIO", "", 5.5f);

            // Cortes cada ~2s hacia el planeta que se conquista y subida de estadisticas
            yield return new WaitForSeconds(2.0f);

            if (target != null && target.ownerEmpireIndex != 0)
            {
                target.SetOwner(0);
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioManager.Instance.planetCaptured, true, 1f);
            }

            // Suben los numeros de las 5 estadisticas a la derecha
            BoostEmpireStats(0, powerDelta: 0.45f, defenseDelta: 0.35f, moraleDelta: 0.35f, accDelta: 0.3f, intDelta: 0.35f);

            yield return new WaitForSeconds(2.0f);
        }
    }

    // =========================================================================
    // 0:18 - 0:25 | ASIMETRIA DE FACCIONES - LA COALICION ZARN (Overdrive + Rapid Fire)
    // =========================================================================
    IEnumerator Beat3A_ZarnFaction()
    {
        ClearAllShips();
        ShowTitleCard("DOS FACCIONES", "LA COALICION ZARN", 6.5f);

        Vector3 arenaCenter = zarnHomePlanet != null ? zarnHomePlanet.transform.position : Vector3.zero;
        FocusCamera(arenaCenter, zoomOrthoSize, instant: true);

        // Escuadron de Zarn (Cazas con Overdrive 100% + Bombarderos con Rapid Fire 100%)
        List<ShipMovement> zarnFleet = SpawnSquadronAtPosition(
            arenaCenter + new Vector3(-1.8f, 0f, 0f),
            zarnHomePlanet,
            0,
            4,
            3,
            0,
            forceAbilities: true
        );

        // Objetivos enemigos a distancia de disparo inmediato
        SpawnSquadronAtPosition(
            arenaCenter + new Vector3(1.8f, 0f, 0f),
            eterionBasePlanet,
            1,
            5,
            2,
            0,
            forceAbilities: false
        );

        yield return new WaitForSeconds(0.2f);

        for (int i = 0; i < zarnFleet.Count; i++)
        {
            if (zarnFleet[i] == null) continue;
            BomberMissileBarrage barrage = zarnFleet[i].GetComponent<BomberMissileBarrage>();
            if (barrage != null)
            {
                barrage.activationChance = 1f;
                barrage.TryActivateRapidFire();
            }
        }

        yield return new WaitForSeconds(6.8f);
    }

    // =========================================================================
    // 0:25 - 0:32 | ASIMETRIA DE FACCIONES - DOMINIO DE ETERION (EMP + Shield Comando)
    // =========================================================================
    IEnumerator Beat3B_EterionFaction()
    {
        ClearAllShips();
        ShowTitleCard("TACTICAS OPUESTAS", "DOMINIO DE ETERION", 6.5f);

        Vector3 arenaCenter = eterionBasePlanet != null ? eterionBasePlanet.transform.position : Vector3.zero;
        FocusCamera(arenaCenter, zoomOrthoSize, instant: true);

        // Formacion de Eterion con Nave Comando (Shield + Battle Aura) y Bombarderos EMP
        SpawnSquadronAtPosition(
            arenaCenter + new Vector3(1.7f, 0f, 0f),
            eterionBasePlanet,
            1,
            3,
            3,
            1,
            forceAbilities: true
        );

        // Atacantes de Zarn que reciben el impacto del EMP y se frenan con arcos electricos
        SpawnSquadronAtPosition(
            arenaCenter + new Vector3(-1.7f, 0f, 0f),
            zarnHomePlanet,
            0,
            5,
            1,
            0,
            forceAbilities: false
        );

        yield return new WaitForSeconds(7.0f);
    }

    // =========================================================================
    // 0:32 - 0:44 | RIESGO DE LOS PLANETAS ESPECIALES (Astra Prime / Dominia)
    // =========================================================================
    IEnumerator Beat4_SpecialPlanetsRisk()
    {
        ClearAllShips();
        ShowTitleCard("CADA PLANETA TIENE UN COSTO", "", 10.5f);

        PlanetData targetSpecial = specialRiskPlanet != null ? specialRiskPlanet : hookEnemyPlanet;
        if (targetSpecial != null)
        {
            targetSpecial.SetOwner(-1);
            FocusCamera(targetSpecial.transform.position, zoomOrthoSize, instant: false);
        }

        Vector3 spawnPos = targetSpecial != null
            ? targetSpecial.transform.position + new Vector3(-3.4f, 1.0f, 0f)
            : Vector3.zero;

        List<ShipMovement> captureSquad = SpawnSquadronAtPosition(
            spawnPos,
            null,
            0,
            4,
            1,
            0,
            forceAbilities: false
        );

        yield return null;
        OrderDirectAssault(captureSquad, targetSpecial);

        // Esperamos a que lleguen y capturen el planeta especial
        yield return new WaitForSeconds(5.0f);

        if (targetSpecial != null && targetSpecial.ownerEmpireIndex != 0)
        {
            targetSpecial.SetOwner(0);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.planetCaptured, true, 1f);
        }

        // Dispara Poder (+2.8) pero penaliza Moral/Autoestima (-2.0) en el panel derecho
        BoostEmpireStats(0, powerDelta: 2.8f, defenseDelta: 0f, moraleDelta: -2.0f, accDelta: 0.4f, intDelta: 0f);

        yield return new WaitForSeconds(7.0f);
    }

    // =========================================================================
    // 0:44 - 0:53 | EL CLIMAX (Decisiones bajo presion + Contraataque final)
    // =========================================================================
    IEnumerator Beat5_ClimaxAndCounterattack()
    {
        ShowTitleCard("TUS ESTADISTICAS DECIDEN TU DESTINO", "", 7.5f);

        // Aseguramos estadisticas altas para cumplir los umbrales de Inteligencia/Poder
        BoostEmpireStats(0, powerDelta: 4.0f, defenseDelta: 2.5f, moraleDelta: 3.0f, accDelta: 2.5f, intDelta: 4.0f);

        if (EventUIManager.Instance != null && climaxEvent != null)
        {
            EventUIManager.Instance.ShowEvent(climaxEvent, zarnHomePlanet);

            EventChoiceButton[] buttons = EventUIManager.Instance.choicesParent.GetComponentsInChildren<EventChoiceButton>();

            if (buttons.Length >= 2)
            {
                Vector3 posA = buttons[0].transform.position;
                Vector3 posB = buttons[1].transform.position;

                if (fakeTrailerCursor != null)
                    fakeTrailerCursor.gameObject.SetActive(true);

                // Duda rapida entre opcion 1 y opcion 2 (cortes cada 0.5s)
                float doubtTime = 2.0f;
                float t = 0f;
                while (t < doubtTime)
                {
                    t += Time.unscaledDeltaTime;
                    float pingPong = Mathf.PingPong(t * 4.0f, 1f);
                    if (fakeTrailerCursor != null)
                        fakeTrailerCursor.position = Vector3.Lerp(posA, posB, pingPong);
                    yield return null;
                }

                if (fakeTrailerCursor != null)
                    fakeTrailerCursor.position = posA;

                // Iluminamos el umbral en verde (#4ADE80) antes de hacer clic
                if (buttons[0].buttonText != null)
                {
                    buttons[0].buttonText.text = buttons[0].buttonText.text.Replace("#FF9AA2", "#4ADE80");
                }

                yield return new WaitForSecondsRealtime(0.45f);
                buttons[0].Click();
            }

            yield return new WaitForSecondsRealtime(1.65f);

            if (fakeTrailerCursor != null)
                fakeTrailerCursor.gameObject.SetActive(false);

            if (EventUIManager.Instance.IsEventOpen)
                EventUIManager.Instance.HideEvent();
        }

        Time.timeScale = 1f;

        // Contraataque final masivo destruyendo la base rival
        PlanetData enemyBase = eterionBasePlanet != null ? eterionBasePlanet : hookEnemyPlanet;
        if (enemyBase != null)
        {
            enemyBase.SetOwner(1);
            FocusCamera(enemyBase.transform.position, zoomOrthoSize, instant: false);

            List<ShipMovement> weakDefenders = SpawnSquadron(enemyBase, 1, 3, 1, 0, forceAbilities: false);
            for (int i = 0; i < weakDefenders.Count; i++)
            {
                if (weakDefenders[i] != null)
                {
                    ShipCombat sc = weakDefenders[i].GetComponent<ShipCombat>();
                    if (sc != null) sc.baseHealth = 5f;
                }
            }

            List<ShipMovement> finalArmada = SpawnSquadronAtPosition(
                enemyBase.transform.position + new Vector3(-4.8f, -1.2f, 0f),
                null,
                0,
                10,
                5,
                2,
                forceAbilities: true
            );

            yield return null;
            OrderDirectAssault(finalArmada, enemyBase);

            for (int i = 0; i < finalArmada.Count; i++)
            {
                if (finalArmada[i] == null) continue;
                BomberMissileBarrage barrage = finalArmada[i].GetComponent<BomberMissileBarrage>();
                if (barrage != null)
                    barrage.TryActivateRapidFire();
            }

            yield return new WaitForSeconds(4.8f);
            enemyBase.SetOwner(0);
        }
        else
        {
            yield return new WaitForSeconds(4.8f);
        }
    }

    // =========================================================================
    // 0:53 - 1:00 | CIERRE (CTA)
    // =========================================================================
    IEnumerator Beat6_ClosingCTA()
    {
        ClearAllShips();
        HideTitleCardImmediate();

        if (gameplayHUDRoot != null)
            gameplayHUDRoot.SetActive(false);

        if (closingScreenCanvasGroup != null)
        {
            closingScreenCanvasGroup.gameObject.SetActive(true);
            closingScreenCanvasGroup.alpha = 0f;
        }

        if (closingTitleText != null)
            closingTitleText.text = "BATTLE IN THE STARS";

        if (closingCtaText != null)
        {
            closingCtaText.text = "JUEGA AHORA EN PC";
            closingCtaText.alpha = 0f;
        }

        float fadeTime = 1.2f;
        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeTime);

            if (closingScreenCanvasGroup != null)
                closingScreenCanvasGroup.alpha = t;

            if (trailerMusicSource != null)
                trailerMusicSource.volume = Mathf.Lerp(1f, 0.2f, t);

            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.8f);

        if (AudioManager.Instance != null && retroUIClip != null)
            AudioManager.Instance.PlaySFX(retroUIClip, false, 1f);

        if (closingCtaText != null)
            closingCtaText.alpha = 1f;

        yield return new WaitForSecondsRealtime(5.0f);
    }

    // =========================================================================
    // UTILIDADES DE ESCENA, FLOTAS Y PLACAS
    // =========================================================================
    void FocusCamera(Vector3 worldPos, float orthoSize, bool instant)
    {
        if (mainCamera == null)
            return;

        targetCameraPos = new Vector3(worldPos.x, worldPos.y, mainCamera.transform.position.z);

        if (!keepSceneCameraSize)
            targetCameraSize = orthoSize;

        if (instant)
        {
            mainCamera.transform.position = targetCameraPos;
            if (!keepSceneCameraSize)
                mainCamera.orthographicSize = targetCameraSize;
        }
    }

    List<ShipMovement> SpawnSquadron(
        PlanetData planet,
        int empireIndex,
        int fighters,
        int bombers,
        int commanders,
        bool forceAbilities)
    {
        Vector3 center = planet != null ? planet.transform.position : Vector3.zero;
        return SpawnSquadronAtPosition(center, planet, empireIndex, fighters, bombers, commanders, forceAbilities);
    }

    List<ShipMovement> SpawnSquadronAtPosition(
        Vector3 center,
        PlanetData homePlanet,
        int empireIndex,
        int fighters,
        int bombers,
        int commanders,
        bool forceAbilities)
    {
        List<ShipMovement> spawned = new List<ShipMovement>();

        SpawnTypeBatch(ShipType.Commander, commanders, center, homePlanet, empireIndex, forceAbilities, spawned);
        SpawnTypeBatch(ShipType.Bomber, bombers, center, homePlanet, empireIndex, forceAbilities, spawned);
        SpawnTypeBatch(ShipType.Fighter, fighters, center, homePlanet, empireIndex, forceAbilities, spawned);

        return spawned;
    }

    void SpawnTypeBatch(
        ShipType type,
        int count,
        Vector3 center,
        PlanetData homePlanet,
        int empireIndex,
        bool forceAbilities,
        List<ShipMovement> results)
    {
        if (GameManager.Instance == null || count <= 0)
            return;

        GameObject prefab = GameManager.Instance.GetShipPrefab(type, empireIndex);
        if (prefab == null)
            return;

        Vector3 nativeScale = prefab.transform.localScale;

        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * 0.45f;
            GameObject obj = Instantiate(prefab, center + (Vector3)offset, Quaternion.identity);
            obj.transform.localScale = nativeScale;

            AIShipController ai = obj.GetComponent<AIShipController>();
            if (ai != null)
                ai.enabled = false;

            ShipMovement sm = obj.GetComponent<ShipMovement>();
            if (sm != null)
            {
                sm.empireIndex = empireIndex;
                sm.isPlayerControlled = (empireIndex == 0);
                sm.currentPlanet = homePlanet;
                results.Add(sm);
            }

            if (forceAbilities)
            {
                FighterOverdrive overdrive = obj.GetComponent<FighterOverdrive>();
                if (overdrive != null) overdrive.activationChance = 1f;

                FighterEvasion evasion = obj.GetComponent<FighterEvasion>();
                if (evasion != null) evasion.evadeChance = 0.85f;

                BomberMissileBarrage barrage = obj.GetComponent<BomberMissileBarrage>();
                if (barrage != null) barrage.activationChance = 1f;
            }
        }
    }

    void OrderDirectAssault(List<ShipMovement> ships, PlanetData target)
    {
        if (ships == null || target == null)
            return;

        for (int i = 0; i < ships.Count; i++)
        {
            if (ships[i] == null) continue;
            ships[i].isOrbiting = false;
            ships[i].targetPlanet = target;
            ships[i].path.Clear();
            ships[i].path.Add(target);
        }
    }

    List<ShipMovement> GetOrbitingShips(PlanetData planet, int empireIndex, int maxCount)
    {
        List<ShipMovement> result = new List<ShipMovement>();
        if (GameManager.Instance == null || planet == null)
            return result;

        for (int i = 0; i < GameManager.Instance.allShips.Count && result.Count < maxCount; i++)
        {
            ShipMovement s = GameManager.Instance.allShips[i];
            if (s != null && s.empireIndex == empireIndex && s.currentPlanet == planet && s.isOrbiting)
                result.Add(s);
        }

        return result;
    }

    List<ShipMovement> SendShipsFromPlanet(PlanetData origin, PlanetData destination, int empireIndex, int maxShips)
    {
        List<ShipMovement> sent = new List<ShipMovement>();
        if (GameManager.Instance == null || origin == null || destination == null)
            return sent;

        for (int i = 0; i < GameManager.Instance.allShips.Count && sent.Count < maxShips; i++)
        {
            ShipMovement ship = GameManager.Instance.allShips[i];
            if (ship == null || ship.empireIndex != empireIndex)
                continue;

            if (ship.currentPlanet == origin && ship.isOrbiting)
            {
                ship.SetTarget(destination);
                if (!ship.isOrbiting)
                    sent.Add(ship);
            }
        }

        return sent;
    }

    void BoostEmpireStats(int empireIndex, float powerDelta, float defenseDelta, float moraleDelta, float accDelta, float intDelta)
    {
        if (GameManager.Instance == null)
            return;

        EmpireStats stats = GameManager.Instance.GetEmpireBaseStats(empireIndex);
        if (stats == null)
            return;

        stats.power += powerDelta;
        stats.defense += defenseDelta;
        stats.morale += moraleDelta;
        stats.accuracy += accDelta;
        stats.intelligence += intDelta;
        stats.ClampMinimums();
    }

    void ClearAllShips()
    {
        if (GameManager.Instance == null)
            return;

        List<ShipMovement> snapshot = new List<ShipMovement>(GameManager.Instance.allShips);
        for (int i = 0; i < snapshot.Count; i++)
        {
            if (snapshot[i] != null)
            {
                GameManager.Instance.UnregisterShip(snapshot[i]);
                Destroy(snapshot[i].gameObject);
            }
        }
    }

    void ShowTitleCard(string mainLine, string subLine, float duration)
    {
        if (!showTitleCards || titleCardCanvasGroup == null)
            return;

        if (titleCardRoutine != null)
            StopCoroutine(titleCardRoutine);

        titleCardRoutine = StartCoroutine(TitleCardRoutine(mainLine, subLine, duration));
    }

    IEnumerator TitleCardRoutine(string mainLine, string subLine, float duration)
    {
        titleCardCanvasGroup.gameObject.SetActive(true);
        if (mainTitleCardText != null) mainTitleCardText.text = mainLine;
        if (subTitleCardText != null) subTitleCardText.text = subLine;

        float fade = 0.35f;
        float t = 0f;
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            titleCardCanvasGroup.alpha = Mathf.Clamp01(t / fade);
            yield return null;
        }

        titleCardCanvasGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, duration - fade * 2f));

        t = 0f;
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            titleCardCanvasGroup.alpha = 1f - Mathf.Clamp01(t / fade);
            yield return null;
        }

        HideTitleCardImmediate();
        titleCardRoutine = null;
    }

    void HideTitleCardImmediate()
    {
        if (titleCardRoutine != null)
        {
            StopCoroutine(titleCardRoutine);
            titleCardRoutine = null;
        }

        if (titleCardCanvasGroup != null)
        {
            titleCardCanvasGroup.alpha = 0f;
            titleCardCanvasGroup.gameObject.SetActive(false);
        }
    }

    void HideAllOverlaysImmediate()
    {
        HideTitleCardImmediate();

        if (closingScreenCanvasGroup != null)
        {
            closingScreenCanvasGroup.alpha = 0f;
            closingScreenCanvasGroup.gameObject.SetActive(false);
        }

        if (fakeTrailerCursor != null)
            fakeTrailerCursor.gameObject.SetActive(false);
    }
}