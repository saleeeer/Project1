using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class PlanetModifierConfig
{
    public PlanetType planetType;

    [Header("Economy")]
    public int baseIncome = 1;

    [Header("Stat Multipliers")]
    public float powerMultiplier = 1f;
    public float defenseMultiplier = 1f;
    public float accuracyMultiplier = 1f;
    public float moraleMultiplier = 1f;
    public float intelligenceMultiplier = 1f;

    [Header("Sovereignty Time Scaling")]
    public float sovereigntyScalingInterval = 60f;
    public float maxSovereigntyStacks = 2f;

    [Header("Bonus per Interval")]
    public float powerGrowthPerInterval = 0f;
    public float defenseGrowthPerInterval = 0f;
    public float accuracyGrowthPerInterval = 0f;
    public float moraleGrowthPerInterval = 0f;
    public float intelligenceGrowthPerInterval = 0f;

    [Header("Debuff Mitigation")]
    public float debuffMitigationDuration = 120f;
    [Range(0f, 1f)]
    public float minDebuffEffect = 0.25f;
}

public class PlanetData : MonoBehaviour
{
    [Header("Type")]
    public PlanetType planetType;

    [Header("Planet Stats Config")]
    public List<PlanetModifierConfig> planetConfigs = new List<PlanetModifierConfig>()
    {
        new PlanetModifierConfig
        {
            planetType = PlanetType.AstraPrime,
            baseIncome = 5,
            powerMultiplier = 2.0f,
            sovereigntyScalingInterval = 60f,
            maxSovereigntyStacks = 2f,
            powerGrowthPerInterval = 1.0f
        },
        new PlanetModifierConfig
        {
            planetType = PlanetType.Valkurion,
            baseIncome = 4,
            defenseMultiplier = 1.5f,
            sovereigntyScalingInterval = 60f,
            maxSovereigntyStacks = 2f,
            defenseGrowthPerInterval = 1.0f
        },
        new PlanetModifierConfig
        {
            planetType = PlanetType.Novaeon,
            baseIncome = 3,
            accuracyMultiplier = 1.5f,
            sovereigntyScalingInterval = 60f,
            maxSovereigntyStacks = 2f,
            accuracyGrowthPerInterval = 1.0f,
            powerMultiplier = 0.65f
        },
        new PlanetModifierConfig
        {
            planetType = PlanetType.HeliosIX,
            baseIncome = 2,
            intelligenceMultiplier = 1.5f,
            sovereigntyScalingInterval = 60f,
            maxSovereigntyStacks = 2f,
            intelligenceGrowthPerInterval = 1.0f,
            defenseMultiplier = 0.70f
        },
        new PlanetModifierConfig
        {
            planetType = PlanetType.Orionis,
            baseIncome = 1,
            moraleMultiplier = 1.5f,
            sovereigntyScalingInterval = 60f,
            maxSovereigntyStacks = 2f,
            moraleGrowthPerInterval = 1.0f,
            intelligenceMultiplier = 0.70f
        },
        new PlanetModifierConfig
        {
            planetType = PlanetType.Dominia,
            baseIncome = 1,
            powerMultiplier = 1.4f,
            intelligenceMultiplier = 1.4f,
            sovereigntyScalingInterval = 60f,
            maxSovereigntyStacks = 2f,
            powerGrowthPerInterval = 0.5f,
            intelligenceGrowthPerInterval = 0.5f,
            moraleMultiplier = 0.50f,
            accuracyMultiplier = 0.70f
        },
        new PlanetModifierConfig
        {
            planetType = PlanetType.NeutralPlanet,
            baseIncome = 1,
            powerMultiplier = 1.15f,
            defenseMultiplier = 1.15f,
            accuracyMultiplier = 1.15f,
            moraleMultiplier = 1.15f,
            intelligenceMultiplier = 1.15f
        }
    };

    [HideInInspector]
    public int baseIncome = 1;

    [Header("Connections")]
    public List<PlanetData> neighbors = new List<PlanetData>();

    [Header("Ownership")]
    public int ownerEmpireIndex = -1;
    public float ownershipTime = 0f;

    [Header("Units")]
    public int units = 0;
    public int maxUnits = 50;

    [Header("Production")]
    public float spawnInterval = 2f;

    [Header("Fleet Sending")]
    public float sendInterval = 3f;
    public int minUnitsToSend = 5;

    [Header("Sovereignty Max VFX (Shader Particles)")]
    [Tooltip("ParticleSystem con tu shader que se activa al llegar al 100% de soberania.")]
    public ParticleSystem sovereigntyMaxParticles;
    [Tooltip("Si esta activo, tine las particulas con el color del imperio dueno.")]
    public bool tintParticlesWithEmpireColor = true;
    [Tooltip("Cantidad de particulas extra que emite de golpe al alcanzar el 100%.")]
    public int burstOnReachMax = 15;
    public bool playSoundOnMaxSovereignty = true;

    SpriteRenderer sr;
    Collider2D[] planetColliders;
    bool[] originalColliderStates;

    bool isTutorialVisible = true;
    bool interactionEnabled = true;

    float sendTimer;
    PlanetData lastTarget;

    bool isSelected = false;
    bool sovereigntyMaxTriggered = false;

    public bool CanBeTargeted => isTutorialVisible && interactionEnabled;

    [Header("Visuals")]
    public Sprite astraPrimeSprite;
    public Sprite valkurionSprite;
    public Sprite novaeonSprite;
    public Sprite heliosIXSprite;
    public Sprite orionisSprite;
    public Sprite dominiaSprite;
    public Sprite SpriteneutralPlanetSprite;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();

        planetColliders = GetComponents<Collider2D>();
        originalColliderStates = new bool[planetColliders.Length];

        for (int i = 0; i < planetColliders.Length; i++)
            originalColliderStates[i] = planetColliders[i].enabled;

        StopSovereigntyParticles(true);
    }

    void Start()
    {
        AssignPlanetTypeData();
        ApplyPlanetSprite();

        StartCoroutine(ProductionRoutine());
    }

    public void RefreshPlanetType()
    {
        AssignPlanetTypeData();
        ApplyPlanetSprite();
    }

    void Update()
    {
        if (ownerEmpireIndex != -1)
        {
            ownershipTime += Time.deltaTime;
            UpdateSovereigntyFeedback();
        }
        else if (sovereigntyMaxTriggered)
        {
            StopSovereigntyParticles(true);
        }

        HandleSelectionVisual();
        HandleMouseInput();
    }

    // ================= SOBERANIA 100% VFX =================

    public bool HasSovereigntyProgression()
    {
        if (!IsSpecialPlanet())
            return false;

        PlanetModifierConfig cfg = GetActiveConfig();
        if (cfg == null || cfg.maxSovereigntyStacks <= 0f)
            return false;

        return cfg.powerGrowthPerInterval > 0f ||
               cfg.defenseGrowthPerInterval > 0f ||
               cfg.accuracyGrowthPerInterval > 0f ||
               cfg.moraleGrowthPerInterval > 0f ||
               cfg.intelligenceGrowthPerInterval > 0f;
    }

    public float GetSovereigntyNormalized()
    {
        if (ownerEmpireIndex == -1 || !HasSovereigntyProgression())
            return 0f;

        PlanetModifierConfig cfg = GetActiveConfig();
        float fullDuration = Mathf.Max(0.01f, cfg.sovereigntyScalingInterval * cfg.maxSovereigntyStacks);
        return Mathf.Clamp01(ownershipTime / fullDuration);
    }

    void UpdateSovereigntyFeedback()
    {
        if (!HasSovereigntyProgression())
            return;

        float progress = GetSovereigntyNormalized();

        if (progress >= 1f && !sovereigntyMaxTriggered)
        {
            TriggerSovereigntyMaxVFX();
        }
        else if (progress < 1f && sovereigntyMaxTriggered)
        {
            StopSovereigntyParticles(true);
        }
    }

    void TriggerSovereigntyMaxVFX()
    {
        sovereigntyMaxTriggered = true;

        if (sovereigntyMaxParticles != null)
        {
            if (!sovereigntyMaxParticles.gameObject.activeSelf)
                sovereigntyMaxParticles.gameObject.SetActive(true);

            if (tintParticlesWithEmpireColor && GameManager.Instance != null && ownerEmpireIndex != -1)
            {
                Color empColor = GameManager.Instance.GetEmpireColor(ownerEmpireIndex);
                empColor.a = 1f;

                var main = sovereigntyMaxParticles.main;
                main.startColor = empColor;
            }

            sovereigntyMaxParticles.Play(true);

            if (burstOnReachMax > 0)
                sovereigntyMaxParticles.Emit(burstOnReachMax);
        }

        if (GameManager.Instance != null && ownerEmpireIndex != -1)
        {
            GameplayFeedbackEffects.SpawnPlanetConquestWave(
                this,
                GameManager.Instance.GetEmpireColor(ownerEmpireIndex)
            );
        }

        if (playSoundOnMaxSovereignty &&
            AudioManager.Instance != null &&
            GameManager.Instance != null &&
            ownerEmpireIndex == GameManager.Instance.playerEmpireIndex)
        {
            AudioClip clip = AudioManager.Instance.eventSuccess != null
                ? AudioManager.Instance.eventSuccess
                : AudioManager.Instance.tooltipOpen;

            AudioManager.Instance.PlaySFX(clip, false, 1.18f);
        }
    }

    void StopSovereigntyParticles(bool clearExisting)
    {
        sovereigntyMaxTriggered = false;

        if (sovereigntyMaxParticles == null)
            return;

        sovereigntyMaxParticles.Stop(
            true,
            clearExisting ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting
        );
    }

    // ================= CONFIGURACION DESDE INSPECTOR =================

    PlanetModifierConfig GetActiveConfig()
    {
        if (planetConfigs == null)
            return null;

        for (int i = 0; i < planetConfigs.Count; i++)
        {
            if (planetConfigs[i] != null && planetConfigs[i].planetType == planetType)
                return planetConfigs[i];
        }

        return null;
    }

    public void ApplyDynamicModifiers(EmpireStats stats)
    {
        PlanetModifierConfig cfg = GetActiveConfig();
        if (cfg == null)
            return;

        float interval = Mathf.Max(1f, cfg.sovereigntyScalingInterval);
        float maxStacks = Mathf.Max(0f, cfg.maxSovereigntyStacks);
        float sovereigntyStacks = Mathf.Clamp(ownershipTime / interval, 0f, maxStacks);

        float duration = Mathf.Max(1f, cfg.debuffMitigationDuration);
        float debuffMitigation = Mathf.Clamp(1f - (ownershipTime / duration), cfg.minDebuffEffect, 1f);

        stats.power += CalculateStatDelta(cfg.powerMultiplier, cfg.powerGrowthPerInterval, sovereigntyStacks, debuffMitigation);
        stats.defense += CalculateStatDelta(cfg.defenseMultiplier, cfg.defenseGrowthPerInterval, sovereigntyStacks, debuffMitigation);
        stats.accuracy += CalculateStatDelta(cfg.accuracyMultiplier, cfg.accuracyGrowthPerInterval, sovereigntyStacks, debuffMitigation);
        stats.morale += CalculateStatDelta(cfg.moraleMultiplier, cfg.moraleGrowthPerInterval, sovereigntyStacks, debuffMitigation);
        stats.intelligence += CalculateStatDelta(cfg.intelligenceMultiplier, cfg.intelligenceGrowthPerInterval, sovereigntyStacks, debuffMitigation);
    }

    float CalculateStatDelta(float baseMult, float growthPerInterval, float sovereigntyStacks, float debuffMitigation)
    {
        if (baseMult < 1f)
            return Mathf.Lerp(0f, baseMult - 1f, debuffMitigation);

        return (baseMult - 1f) + (growthPerInterval * sovereigntyStacks);
    }

    // ================= SELECCION VISUAL =================

    void HandleSelectionVisual()
    {
        if (GameManager.Instance == null || sr == null)
            return;

        bool selected = GameManager.Instance.selectedOriginPlanet == this;

        if (selected && !isSelected)
        {
            sr.color = Color.white;
            isSelected = true;
        }
        else if (!selected && isSelected)
        {
            UpdateColor();
            isSelected = false;
        }
    }

    // ================= TUTORIAL VISIBILITY =================

    public void SetTutorialVisibility(bool visible, bool canInteract)
    {
        isTutorialVisible = visible;
        interactionEnabled = canInteract;

        if (sr != null)
        {
            sr.enabled = visible;

            if (visible)
                UpdateColor();
        }

        if (planetColliders == null)
            return;

        for (int i = 0; i < planetColliders.Length; i++)
        {
            if (planetColliders[i] != null)
            {
                planetColliders[i].enabled =
                    visible && canInteract && originalColliderStates[i];
            }
        }

        if (!visible)
        {
            isSelected = false;
            StopSovereigntyParticles(true);
        }
    }

    // ================= TYPE =================

    void AssignPlanetTypeData()
    {
        PlanetModifierConfig cfg = GetActiveConfig();
        if (cfg != null)
        {
            baseIncome = cfg.baseIncome;
            return;
        }

        baseIncome = 1;
    }

    public int GetIncome()
    {
        if (GameManager.Instance == null)
            return baseIncome;

        return GameManager.Instance.GetPlanetIncome(this);
    }

    // ================= OWNER =================

    public void SetOwner(int index)
    {
        if (ownerEmpireIndex != index)
        {
            ownerEmpireIndex = index;
            ownershipTime = 0f;
            lastTarget = null;
            StopSovereigntyParticles(true);

            if (index != -1 && GameManager.Instance != null)
                GameplayFeedbackEffects.SpawnPlanetConquestWave(this, GameManager.Instance.GetEmpireColor(index));
        }

        UpdateColor();
    }

    void UpdateColor()
    {
        if (sr == null)
            return;

        if (ownerEmpireIndex == -1)
        {
            sr.color = Color.gray;
            return;
        }

        if (GameManager.Instance == null)
        {
            sr.color = Color.magenta;
            return;
        }

        Color c = GameManager.Instance.GetEmpireColor(ownerEmpireIndex);
        c.a = 1f;
        sr.color = c;
    }

    // ================= PRODUCTION =================
    IEnumerator ProductionRoutine()
    {
        while (true)
        {
            bool isAIPlanet = GameManager.Instance != null &&
                              ownerEmpireIndex != -1 &&
                              ownerEmpireIndex != GameManager.Instance.playerEmpireIndex;

            float currentSpawnInterval = isAIPlanet
                ? spawnInterval * GameManager.Instance.GetAISpawnIntervalMultiplier()
                : spawnInterval;

            yield return new WaitForSeconds(Mathf.Max(0.1f, currentSpawnInterval));

            if (ownerEmpireIndex == -1)
                continue;

            if (units < maxUnits)
                units++;

            if (GameManager.Instance == null)
                continue;

            if (ownerEmpireIndex == GameManager.Instance.playerEmpireIndex)
                continue;

            sendTimer += currentSpawnInterval;

            float currentSendInterval = sendInterval * GameManager.Instance.GetAISendIntervalMultiplier();

            if (sendTimer >= currentSendInterval)
            {
                sendTimer = 0f;
                TrySendFleet();
            }
        }
    }

    // ================= IA =================

    void TrySendFleet()
    {
        if (units < minUnitsToSend)
            return;

        PlanetData target = GetTargetFromNeighbors();

        if (target == null)
            return;

        if (neighbors == null || !neighbors.Contains(target))
            return;

        if (target.units > units * 1.2f)
            return;

        if (target == lastTarget && neighbors.Count > 1)
            return;

        lastTarget = target;
        SendFleet(target);
    }

    PlanetData GetTargetFromNeighbors()
    {
        if (neighbors == null || neighbors.Count == 0)
            return null;

        PlanetData bestTarget = null;
        float bestScore = float.MinValue;

        foreach (PlanetData n in neighbors)
        {
            if (n == null || n.ownerEmpireIndex == ownerEmpireIndex)
                continue;

            float score = n.ownerEmpireIndex == -1 ? 5f : 10f;
            score += (maxUnits - n.units);

            if (units < n.units)
                score -= 20f;

            if (n.units < units * 0.5f)
                score += 10f;

            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = n;
            }
        }

        return bestTarget;
    }

    // ================= FLEET =================

    bool HasBypassShipAtPlanet(int empireIdx)
    {
        if (GameManager.Instance == null)
            return false;

        foreach (ShipMovement ship in GameManager.Instance.allShips)
        {
            if (ship == null || ship.empireIndex != empireIdx)
                continue;

            if (ship.currentPlanet == this && ship.CanReceiveFleetOrder && ship.CanBypassStarlanes())
                return true;
        }

        return false;
    }

    public void SendFleet(PlanetData target)
    {
        if (target == null || target == this)
            return;

        if (!target.interactionEnabled || !target.isTutorialVisible)
            return;

        GameManager gm = GameManager.Instance;
        if (gm == null)
            return;

        int playerEmpire = gm.playerEmpireIndex;
        bool isPlayerBypassFromNeutral = (ownerEmpireIndex == -1) && HasBypassShipAtPlanet(playerEmpire);

        if (ownerEmpireIndex == -1 && !isPlayerBypassFromNeutral)
            return;

        int actingEmpire = isPlayerBypassFromNeutral ? playerEmpire : ownerEmpireIndex;

        List<PlanetData> route = StarlaneNetwork.Instance != null
            ? StarlaneNetwork.Instance.FindPath(this, target, actingEmpire)
            : (neighbors != null && neighbors.Contains(target) ? new List<PlanetData> { target } : null);

        bool canBypassToNeutral = (target.ownerEmpireIndex == -1) && HasBypassShipAtPlanet(actingEmpire);

        if ((route == null || route.Count == 0) && !canBypassToNeutral)
        {
            if (actingEmpire == playerEmpire && AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 0.6f);

            return;
        }

        if (actingEmpire == playerEmpire)
        {
            int requestedAmount = FleetSelectorUI.Instance != null
                ? FleetSelectorUI.Instance.SelectedFleetSize
                : 1;

            int sent = 0;

            foreach (ShipMovement ship in gm.allShips)
            {
                if (ship == null) continue;
                if (ship.empireIndex != playerEmpire) continue;
                if (!ship.isPlayerControlled) continue;
                if (ship.currentPlanet != this) continue;
                if (!ship.CanReceiveFleetOrder) continue;

                // Si no hay ruta normal, solo mandar naves con bypass hacia planetas neutrales
                if ((route == null || route.Count == 0) && !(target.ownerEmpireIndex == -1 && ship.CanBypassStarlanes()))
                    continue;

                ship.SetTarget(target);

                if (ship.targetPlanet == target)
                    sent++;

                if (sent >= requestedAmount)
                    break;
            }

            if (sent > 0 && AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1.15f);

            return;
        }

        PlanetData immediateTarget = (route != null && route.Count > 0) ? route[0] : target;
        int amount = Mathf.Min(units, gm.GetAIMaxFleetSize());
        int spawned = 0;

        for (int i = 0; i < amount; i++)
        {
            if (!gm.CanSpawnShip(ownerEmpireIndex))
                break;

            if (SpawnShip(immediateTarget))
                spawned++;
            else
                break;
        }

        units -= spawned;
    }

    bool SpawnShip(PlanetData target)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null)
            return false;

        int playerEmpire = gm.playerEmpireIndex;
        bool isPlayer = ownerEmpireIndex == playerEmpire;

        ShipType type = isPlayer
            ? gm.selectedShipType
            : gm.GetAIShipType(ownerEmpireIndex);

        GameObject prefab = gm.GetShipPrefab(type, ownerEmpireIndex);
        if (prefab == null)
            return false;

        int cost = gm.GetShipCost(type);
        if (!gm.SpendCredits(ownerEmpireIndex, cost))
            return false;

        Vector2 offset = Random.insideUnitCircle.normalized * 2f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.shipSpawn);

        GameObject ship = Instantiate(
            prefab,
            transform.position + (Vector3)offset,
            Quaternion.identity
        );

        ShipMovement movement = ship.GetComponent<ShipMovement>();
        if (movement != null)
        {
            movement.currentPlanet = this;
            movement.empireIndex = ownerEmpireIndex;
            movement.isPlayerControlled = isPlayer;
            movement.SetTarget(target);
        }

        if (!isPlayer && ship.GetComponent<AIShipController>() == null)
            ship.AddComponent<AIShipController>();

        return true;
    }

    // ================= PLAYER SHIP =================

    public void SpawnPlayerShip()
    {
        if (GameManager.Instance == null)
            return;

        if (ownerEmpireIndex != GameManager.Instance.playerEmpireIndex)
            return;

        if (units <= 0)
            return;

        GameManager gm = GameManager.Instance;

        if (!gm.CanSpawnShip(ownerEmpireIndex))
            return;

        ShipType type = gm.selectedShipType;
        int cost = gm.GetShipCost(type);

        if (!gm.SpendCredits(ownerEmpireIndex, cost))
            return;

        GameObject prefab = gm.GetShipPrefab(type, ownerEmpireIndex);
        if (prefab == null)
            return;

        units--;

        Vector2 offset = Random.insideUnitCircle.normalized * 2f;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.shipSpawn);

        GameObject ship = Instantiate(
            prefab,
            transform.position + (Vector3)offset,
            Quaternion.identity
        );

        ShipMovement movement = ship.GetComponent<ShipMovement>();
        if (movement != null)
        {
            movement.currentPlanet = this;
            movement.empireIndex = ownerEmpireIndex;
            movement.isPlayerControlled = true;
        }
    }

    // ================= SPRITE =================

    void ApplyPlanetSprite()
    {
        if (sr == null)
            sr = GetComponent<SpriteRenderer>();

        if (sr == null)
            return;

        switch (planetType)
        {
            case PlanetType.AstraPrime:
                sr.sprite = astraPrimeSprite;
                break;

            case PlanetType.Valkurion:
                sr.sprite = valkurionSprite;
                break;

            case PlanetType.Novaeon:
                sr.sprite = novaeonSprite;
                break;

            case PlanetType.HeliosIX:
                sr.sprite = heliosIXSprite;
                break;

            case PlanetType.Orionis:
                sr.sprite = orionisSprite;
                break;

            case PlanetType.Dominia:
                sr.sprite = dominiaSprite;
                break;

            case PlanetType.NeutralPlanet:
                sr.sprite = SpriteneutralPlanetSprite;
                break;
        }
    }

    // ================= LECTURA PARA UI / TOOLTIP =================

    public struct StatTooltipEntry
    {
        public bool active;
        public string formattedValue;
        public Color valueColor;
    }

    public struct PlanetTooltipData
    {
        public string creditsText;
        public StatTooltipEntry power;
        public StatTooltipEntry defense;
        public StatTooltipEntry accuracy;
        public StatTooltipEntry intelligence;
        public StatTooltipEntry morale;
        public string footerText;
    }

    public bool IsSpecialPlanet()
    {
        return planetType != PlanetType.NeutralPlanet;
    }

    public string GetDisplayName()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();

        switch (planetType)
        {
            case PlanetType.AstraPrime: return "ASTRA PRIME";
            case PlanetType.Valkurion: return "VALKURION";
            case PlanetType.Novaeon: return "NOVAEON";
            case PlanetType.HeliosIX: return "HELIOS IX";
            case PlanetType.Orionis: return "ORIONIS";
            case PlanetType.Dominia: return "DOMINIA";
            default: return isEn ? "NEUTRAL PLANET" : "PLANETA NEUTRAL";
        }
    }

    public PlanetTooltipData GetTooltipData(bool isOwnedByPlayer)
    {
        PlanetTooltipData data = new PlanetTooltipData();
        PlanetModifierConfig cfg = GetActiveConfig();
        if (cfg == null)
            return data;

        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();

        data.creditsText = isEn
            ? $"Income: +{cfg.baseIncome} credits"
            : $"Ingresos: +{cfg.baseIncome} creditos";

        float interval = Mathf.Max(1f, cfg.sovereigntyScalingInterval);
        float maxStacks = Mathf.Max(0f, cfg.maxSovereigntyStacks);
        float stacks = isOwnedByPlayer ? Mathf.Clamp(ownershipTime / interval, 0f, maxStacks) : 0f;

        float duration = Mathf.Max(1f, cfg.debuffMitigationDuration);
        float mitigation = isOwnedByPlayer ? Mathf.Clamp(1f - (ownershipTime / duration), cfg.minDebuffEffect, 1f) : 1f;

        data.power = BuildStatEntry(cfg.powerMultiplier, cfg.powerGrowthPerInterval, stacks, mitigation, isOwnedByPlayer, cfg.maxSovereigntyStacks);
        data.defense = BuildStatEntry(cfg.defenseMultiplier, cfg.defenseGrowthPerInterval, stacks, mitigation, isOwnedByPlayer, cfg.maxSovereigntyStacks);
        data.accuracy = BuildStatEntry(cfg.accuracyMultiplier, cfg.accuracyGrowthPerInterval, stacks, mitigation, isOwnedByPlayer, cfg.maxSovereigntyStacks);
        data.intelligence = BuildStatEntry(cfg.intelligenceMultiplier, cfg.intelligenceGrowthPerInterval, stacks, mitigation, isOwnedByPlayer, cfg.maxSovereigntyStacks);
        data.morale = BuildStatEntry(cfg.moraleMultiplier, cfg.moraleGrowthPerInterval, stacks, mitigation, isOwnedByPlayer, cfg.maxSovereigntyStacks);

        if (isOwnedByPlayer && stacks > 0.05f)
        {
            int percent = Mathf.RoundToInt((stacks / Mathf.Max(0.01f, maxStacks)) * 100f);
            data.footerText = isEn
                ? $"Active sovereignty: {percent}%"
                : $"Soberania activa: {percent}%";
        }
        else if (!isOwnedByPlayer)
        {
            data.footerText = isEn
                ? "Bonus grows while you control it"
                : "Bono crece mientras lo controles";
        }
        else
        {
            data.footerText = "";
        }

        return data;
    }

    StatTooltipEntry BuildStatEntry(
        float baseMult,
        float growthPerInterval,
        float stacks,
        float mitigation,
        bool isOwnedByPlayer,
        float maxSovereigntyStacks)
    {
        StatTooltipEntry entry = new StatTooltipEntry();

        if (Mathf.Approximately(baseMult, 1f) && Mathf.Approximately(growthPerInterval, 0f))
        {
            entry.active = false;
            return entry;
        }

        entry.active = true;
        float delta = CalculateStatDelta(baseMult, growthPerInterval, stacks, mitigation);
        string sign = delta >= 0f ? "+" : "";
        entry.valueColor = delta >= 0f ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.42f, 0.42f);

        if (!isOwnedByPlayer && growthPerInterval > 0f)
        {
            float maxDelta = (baseMult - 1f) + growthPerInterval * maxSovereigntyStacks;
            entry.formattedValue = $"= {sign}{delta:0.0} (max +{maxDelta:0.0})";
        }
        else
        {
            entry.formattedValue = $"= {sign}{delta:0.0}";
        }

        return entry;
    }

    void HandleMouseInput()
    {
        if (!interactionEnabled || !isTutorialVisible)
            return;

        if (GameManager.Instance == null || Time.timeScale == 0f)
            return;

        if (!Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1))
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 mousePosition = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mousePoint = new Vector2(mousePosition.x, mousePosition.y);

        Collider2D hit = Physics2D.OverlapPoint(mousePoint);
        if (hit == null)
            return;

        PlanetData clickedPlanet = hit.GetComponent<PlanetData>();
        if (clickedPlanet == null)
            clickedPlanet = hit.GetComponentInParent<PlanetData>();

        if (clickedPlanet != this)
            return;

        int playerEmpire = GameManager.Instance.playerEmpireIndex;

        if (Input.GetMouseButtonDown(0))
        {
            bool canSelectNeutralWithBypass = (ownerEmpireIndex == -1) && HasBypassShipAtPlanet(playerEmpire);

            if (ownerEmpireIndex != playerEmpire && !canSelectNeutralWithBypass)
                return;

            GameManager.Instance.selectedOriginPlanet = this;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 0.95f);

            return;
        }

        if (Input.GetMouseButtonDown(1))
        {
            PlanetData origin = GameManager.Instance.selectedOriginPlanet;

            if (origin == null)
                return;

            bool originIsValidNeutral = (origin.ownerEmpireIndex == -1) && origin.HasBypassShipAtPlanet(playerEmpire);

            if (origin.ownerEmpireIndex != playerEmpire && !originIsValidNeutral)
            {
                GameManager.Instance.selectedOriginPlanet = null;
                return;
            }

            if (origin == this)
                return;

            origin.SendFleet(this);
        }
    }
}