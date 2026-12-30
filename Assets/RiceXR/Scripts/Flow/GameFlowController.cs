using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Meta.XR.MRUtilityKit;
using DG.Tweening;

/// <summary>
/// CONTROLADOR CENTRAL DEL FLUJO DE JUEGO
///
/// Única fuente de verdad para la máquina de estados del juego.
/// Orquesta las transiciones: Menu → PlaneSelection → LevelIntro → Tutorial → Niveles → Fin.
///
/// No contiene lógica de presentación (eso es responsabilidad de UIGameListener,
/// UIMessagesController, paneles, etc.).
/// No contiene lógica de spawn de hojas (eso lo hace SceneInteractionManager).
///
/// Escucha eventos del GameEventBus (clase estática) y decide qué transición ocurre a continuación.
/// Los controladores de UI publican eventos al bus; este controlador los consume.
/// </summary>
public class GameFlowController : MonoBehaviour
{
    public static GameFlowController Instance { get; private set; }

    [Header("Referencias de escena")]
    [SerializeField] private SceneInteractionManager sceneInteractionManager;
    [SerializeField] private SessionIntroController sessionIntroController;
    [SerializeField] private LevelIntroController levelIntroController;
    [SerializeField] private TutorialPanelController tutorialPanelController;
    [SerializeField] private PlaneConfigurationSpawner planeSpawner;
    [SerializeField] private MainMenuController mainMenuController;

    [Header("Configuración de flujo")]
    [SerializeField] private bool runSessionIntro = true;
    [SerializeField] private bool runLevelIntro = true;
    [SerializeField] private int tutorialLevelIndex = 0;

    [Header("Tiempos")]
    [SerializeField] private float levelTransitionDelay = 1.1f;
    [SerializeField] private float scaleDuration = 0.5f;

    public FlowState CurrentState { get; private set; } = FlowState.None;

    // ── Estado interno ───────────────────────────────────────────────────────
    private Vector3 _selectedPlanePosition;
    private Quaternion _selectedPlaneRotation;
    private Vector3 _selectedPlaneScale;
    private bool _planeSelected;
    private bool _sessionMetricsStarted;
    private bool _waitingForAllPlants;
    private bool _waitingAnalysisToSpawnLevel;
    private bool _inGameOptionsOpen;
    private int _flowSessionToken;

    private Coroutine _levelTransitionCoroutine;
    private Coroutine _roomWaitCoroutine;

    private const float RoomPollInterval = 0.5f;

    // ─────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        AutoResolveDependencies();
        TransitionTo(FlowState.Idle, "Awake");
    }

    private void OnEnable()
    {
        // Sesión / Flujo
        GameEventBus.OnSessionStartRequested += HandleSessionStartRequested;
        GameEventBus.OnPlaneSelected += HandlePlaneSelected;
        GameEventBus.OnPlanesHidden += HandlePlanesHidden;
        GameEventBus.OnLevelIntroCompleted += HandleLevelIntroCompleted;
        GameEventBus.OnTutorialStarted += HandleTutorialStarted;
        GameEventBus.OnTutorialCompleted += HandleTutorialCompleted;

        // Gameplay
        GameEventBus.OnAllPlantsSelected += HandleAllPlantsSelected;
        GameEventBus.OnDiseaseAnalysisCompleted += HandleDiseaseAnalysisCompleted;

        // End Session
        GameEventBus.OnReturnToMenuRequested += HandleReturnToMenuRequested;
        GameEventBus.OnInGameOptionsToggled += HandleInGameOptionsToggled;
    }

    private void OnDisable()
    {
        GameEventBus.OnSessionStartRequested -= HandleSessionStartRequested;
        GameEventBus.OnPlaneSelected -= HandlePlaneSelected;
        GameEventBus.OnPlanesHidden -= HandlePlanesHidden;
        GameEventBus.OnLevelIntroCompleted -= HandleLevelIntroCompleted;
        GameEventBus.OnTutorialStarted -= HandleTutorialStarted;
        GameEventBus.OnTutorialCompleted -= HandleTutorialCompleted;

        GameEventBus.OnAllPlantsSelected -= HandleAllPlantsSelected;
        GameEventBus.OnDiseaseAnalysisCompleted -= HandleDiseaseAnalysisCompleted;

        GameEventBus.OnReturnToMenuRequested -= HandleReturnToMenuRequested;
        GameEventBus.OnInGameOptionsToggled -= HandleInGameOptionsToggled;

        CancelLevelTransition();
        CancelRoomWait();
    }

    // ─────────────────────────────────────────────
    // Handlers de eventos del bus
    // ─────────────────────────────────────────────

    /// <summary>
    /// El usuario presionó un botón de inicio en el menú principal.
    /// Prepara la sesión y, si corresponde, spawnea los planos de MR.
    /// </summary>
    private void HandleSessionStartRequested(bool skipPlaneSelection)
    {
        if (CurrentState != FlowState.Idle && CurrentState != FlowState.None) return;

        // El índice 0 es el tutorial. Cuando se omite, la sesión empieza en el
        // siguiente nivel.
        int startingLevelIndex = GameOptions.SkipTutorial
            ? tutorialLevelIndex + 1
            : tutorialLevelIndex;

        bool reuseSelectedPlane = skipPlaneSelection
            && sceneInteractionManager != null
            && sceneInteractionManager.HasSelectedPlane;

        sceneInteractionManager?.PrepareForNextSession(startingLevelIndex, reuseSelectedPlane);
        ResetFlowState();
        _inGameOptionsOpen = false;
        int token = _flowSessionToken;

        // La introducción va antes de cualquier seleccion de superficie/plano. Es una presentación del
        // juego, no del entorno.
        if (runSessionIntro && sessionIntroController != null && !GameOptions.SkipIntro)
        {
            TransitionTo(FlowState.SessionIntro, "ShowSessionIntro");
            GameEventBus.PublishSessionIntroStarted();

            sessionIntroController.ShowSequence(() =>
            {
                if (token != _flowSessionToken) return;
                GameEventBus.PublishSessionIntroCompleted();
                ContinueAfterSessionIntro(reuseSelectedPlane);
            });
            return;
        }

        ContinueAfterSessionIntro(reuseSelectedPlane);
    }

    /// <summary>
    /// Bifurcación de plano, una vez pasada (u omitida) la introducción.
    /// </summary>
    private void ContinueAfterSessionIntro(bool reuseSelectedPlane)
    {
        if (reuseSelectedPlane)
        {
            _planeSelected = true;
            BeginPostPlaneFlow();
            return;
        }

        BeginPlaneSelection();
    }

    /// <summary>
    /// Deja el flujo esperando a que el jugador toque un plano y spawnea los planos de MR.
    /// </summary>
    private void BeginPlaneSelection()
    {
        TransitionTo(FlowState.WaitingForPlaneSelection, "SessionStartRequested");
        Debug.Log("[GameFlow] Listo — esperando selección de plano.");

        // Spawnear los planos en el MixedReality
        if (planeSpawner == null)
        {
            Debug.LogWarning("[GameFlow] planeSpawner no asignado.");
            return;
        }

        if (!TrySpawnPlanes())
        {
            Debug.LogWarning("[GameFlow] No se encontró room.");
            GameEventBus.PublishRoomAvailabilityChanged(false);
            _roomWaitCoroutine = StartCoroutine(WaitForRoom());
        }
    }

    /// <summary>
    /// Spawnea los planos sobre la habitación actual. Devuelve false si todavía no hay ninguna.
    /// </summary>
    private bool TrySpawnPlanes()
    {
        MRUKRoom room = MRUK.Instance?.GetCurrentRoom();
        if (room == null) return false;

        planeSpawner.SpawnForRoom(room);
        return true;
    }

    /// <summary>
    /// Consulta periódicamente la habitación mientras dure la selección de plano y, cuando
    /// aparece, spawnea los planos. No avanza con las opciones en partida abiertas.
    /// </summary>
    private IEnumerator WaitForRoom()
    {
        var wait = new WaitForSeconds(RoomPollInterval);

        while (CurrentState == FlowState.WaitingForPlaneSelection)
        {
            yield return wait;
            if (_inGameOptionsOpen || CurrentState != FlowState.WaitingForPlaneSelection) continue;
            if (!TrySpawnPlanes()) continue;

            _roomWaitCoroutine = null;
            GameEventBus.PublishRoomAvailabilityChanged(true);
            yield break;
        }

        _roomWaitCoroutine = null;
    }

    /// <summary>
    /// El usuario seleccionó un plano MR.
    /// Guarda el transform seleccionado y comienza a ocultar los planos.
    /// </summary>
    private void HandlePlaneSelected(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        if (_inGameOptionsOpen || CurrentState != FlowState.WaitingForPlaneSelection) return;

        _selectedPlanePosition = position;
        _selectedPlaneRotation = rotation;
        _selectedPlaneScale = scale;
        _planeSelected = true;

        // Notificar a SceneInteractionManager del plano seleccionado
        sceneInteractionManager?.OnAnchorButtonClicked(position, rotation, scale);

        TransitionTo(FlowState.DisablingPlanes, "PlaneSelected");
        BeginDisablingPlanes();
    }

    /// <summary>
    /// Los planos de MR terminaron de ocultarse.
    /// Avanza al onboarding o al tutorial según configuración.
    /// </summary>
    private void HandlePlanesHidden()
    {
        if (CurrentState != FlowState.DisablingPlanes) return;
        BeginPostPlaneFlow();
    }

    /// <summary>
    /// La intro del nivel se completó.
    /// Para el nivel tutorial: arranca el panel de tutorial.
    /// Para el resto: ya lo maneja AfterLevelIntroCompleted internamente.
    /// </summary>
    private void HandleLevelIntroCompleted()
    {
        // El flujo post-intro se maneja directamente en el callback de ShowIntro.
        // Este handler existe para que otros sistemas puedan escuchar el evento.
    }

    /// <summary>
    /// El tutorial comenzó (panel visible y animado).
    /// Arranca el nivel tutorial para que las hojas aparezcan
    /// mientras el jugador lee las instrucciones del panel.
    /// </summary>
    private void HandleTutorialStarted()
    {
        if (CurrentState != FlowState.Tutorial) return;
        StartCurrentLevelGameplay();
    }

    /// <summary>
    /// El tutorial se completó (el jugador identificó todas las hojas).
    /// NO arranca un nivel nuevo aquí — el avance al siguiente nivel
    /// ya lo gestiona el flujo AllPlantsSelected → DiseaseAnalysisCompleted.
    /// </summary>
    private void HandleTutorialCompleted()
    {
        // Nada que hacer: CompleteLevelAndAdvance ya se encargará del avance.
    }

    /// <summary>
    /// Todas las plantas del nivel actual fueron seleccionadas correctamente.
    /// </summary>
    private void HandleAllPlantsSelected()
    {
        _waitingForAllPlants = true;
        TransitionTo(FlowState.WaitingForLevelCompletion, "AllPlantsSelected");
    }

    /// <summary>
    /// El análisis de enfermedad se completó (barra de progreso terminó, o nivel final listo).
    /// Según el contexto: spawnea el nivel actual, o avanza al siguiente nivel.
    /// </summary>
    private void HandleDiseaseAnalysisCompleted()
    {
        if (_waitingAnalysisToSpawnLevel)
        {
            _waitingAnalysisToSpawnLevel = false;
            sceneInteractionManager?.SpawnCurrentLevel();
            TransitionTo(FlowState.LevelPlaying, "AnalysisCompleteSpawn");
            GameEventBus.PublishLevelSpawned(sceneInteractionManager?.GetCurrentLevelIndex() ?? 0);
            return;
        }

        if (_waitingForAllPlants)
        {
            int idx = sceneInteractionManager?.GetCurrentLevelIndex() ?? 0;
            _waitingForAllPlants = false;
            TransitionTo(FlowState.LevelTransition, "LevelTransition");
            CancelLevelTransition();
            _levelTransitionCoroutine = StartCoroutine(DelayedCompleteLevelAndAdvance(idx, _flowSessionToken));
        }
    }

    private void HandleInGameOptionsToggled(bool isOpen)
    {
        _inGameOptionsOpen = isOpen;

        if (CurrentState == FlowState.WaitingForPlaneSelection)
            SetBluePlanesActive(!isOpen);
    }

    /// <summary>
    /// El usuario quiere volver al menú principal.
    /// </summary>
    private void HandleReturnToMenuRequested()
    {
        bool preserveSelectedPlane = sceneInteractionManager != null
            && sceneInteractionManager.HasSelectedPlane;

        _inGameOptionsOpen = false;
        ResetFlowState();
        ClearActivePlanes();

        sessionIntroController?.ResetState();
        levelIntroController?.ResetState();
        tutorialPanelController?.ResetAndHide();
        sceneInteractionManager?.PrepareForNextSession(0, preserveSelectedPlane);

        TransitionTo(FlowState.Idle, "ReturnToMenu");
    }



    private void BeginDisablingPlanes()
    {
        MRUKRoom room = MRUK.Instance?.GetCurrentRoom();
        if (room == null)
        {
            Debug.LogWarning("[GameFlow] No se encontró room.");
            GameEventBus.PublishPlanesHidden();
            return;
        }

        List<GameObject> planePrefabs = CollectActivePlanePrefabs(room);

        if (planePrefabs.Count == 0)
        {
            GameEventBus.PublishPlanesHidden();
            return;
        }

        int token = _flowSessionToken;
        DisableAllPlanePrefabsWithAnimation(planePrefabs, () =>
        {
            if (token != _flowSessionToken) return;
            GameEventBus.PublishPlanesHidden();
        });
    }

    private void BeginPostPlaneFlow()
    {
        levelIntroController?.ResetState();
        tutorialPanelController?.ResetAndHide();

        StartCurrentLevelFlow();
    }

    /// <summary>
    /// Muestra la intro del nivel actual y, al completarse, continúa con el gameplay.
    /// Si no hay LevelIntroController configurado, avanza directamente.
    /// </summary>
    private void StartCurrentLevelFlow()
    {
        int levelIndex  = sceneInteractionManager?.GetCurrentLevelIndex() ?? 0;
        int totalLevels = sceneInteractionManager?.GetTotalLevels() ?? 0;

        if (!runLevelIntro || levelIntroController == null)
        {
            StartSessionMetricsIfNeeded();
            AfterLevelIntroCompleted(levelIndex, totalLevels);
            return;
        }

        int token = _flowSessionToken;
        TransitionTo(FlowState.LevelIntro, "ShowLevelIntro");
        GameEventBus.PublishLevelIntroStarted();

        levelIntroController.ShowIntro(levelIndex, totalLevels, () =>
        {
            if (token != _flowSessionToken) return;
            GameEventBus.PublishLevelIntroCompleted();
            StartSessionMetricsIfNeeded();
            AfterLevelIntroCompleted(levelIndex, totalLevels);
        });
    }

    /// <summary>
    /// Lógica de arranque del nivel una vez que la intro terminó.
    /// Separa tutorial de niveles normales.
    /// </summary>
    private void AfterLevelIntroCompleted(int levelIndex, int totalLevels)
    {
        int plantsRequired = sceneInteractionManager?.GetCurrentPlantsRequired() ?? 1;

        // Con el tutorial activo, el panel también es quien dispara el inicio del gameplay.
        // Si el usuario lo omitió, se continúa por la ruta normal de arranque del nivel.
        if (levelIndex == tutorialLevelIndex
            && tutorialPanelController != null
            && !GameOptions.SkipTutorial)
        {
            TransitionTo(FlowState.Tutorial, "StartTutorial");
            tutorialPanelController.ShowAndStart();
            return;
        }

        // Nivel normal: publicar LevelStarted y continuar
        TransitionTo(FlowState.LevelStarting, "StartCurrentLevelGameplay");
        GameEventBus.PublishLevelStarted(levelIndex, totalLevels, plantsRequired);

        if (RequiresDiseaseAnalysisBeforeSpawn(levelIndex))
        {
            _waitingAnalysisToSpawnLevel = true;
            DiseaseSelectionSystem.Instance?.HideAnimated();
            TransitionTo(FlowState.WaitingForDiseaseAnalysis, "AwaitDiseaseAnalysis");
            return;
        }

        sceneInteractionManager?.SpawnCurrentLevel();
        TransitionTo(FlowState.LevelPlaying, "SpawnedLevel");
        GameEventBus.PublishLevelSpawned(levelIndex);
    }

    /// <summary>
    /// Spawnea el nivel actual (llamado desde HandleTutorialStarted para el nivel tutorial).
    /// </summary>
    private void StartCurrentLevelGameplay()
    {
        int levelIndex  = sceneInteractionManager?.GetCurrentLevelIndex() ?? 0;
        int totalLevels = sceneInteractionManager?.GetTotalLevels() ?? 0;
        int plantsRequired = sceneInteractionManager?.GetCurrentPlantsRequired() ?? 1;

        TransitionTo(FlowState.LevelStarting, "StartCurrentLevelGameplay");
        GameEventBus.PublishLevelStarted(levelIndex, totalLevels, plantsRequired);

        sceneInteractionManager?.SpawnCurrentLevel();
        TransitionTo(FlowState.LevelPlaying, "SpawnedLevel");
        GameEventBus.PublishLevelSpawned(levelIndex);
    }

    private bool RequiresDiseaseAnalysisBeforeSpawn(int levelIndex)
    {
        if (levelIndex < 0) return false;
        return levelIndex != tutorialLevelIndex;
    }

    private IEnumerator CompleteLevelAndAdvance(int completedIdx)
    {
        int currentIdx = sceneInteractionManager?.GetCurrentLevelIndex() ?? -1;
        if (completedIdx != currentIdx) yield break;

        GameEventBus.PublishLevelCompleted(completedIdx);
        if (sceneInteractionManager != null)
            yield return sceneInteractionManager.DespawnCurrentLevel();

        while (_inGameOptionsOpen)
            yield return null;

        sceneInteractionManager?.AdvanceLevelIndex();

        int newIdx = sceneInteractionManager?.GetCurrentLevelIndex() ?? 0;
        int totalLevels = sceneInteractionManager?.GetTotalLevels() ?? 0;

        if (newIdx >= totalLevels)
        {
            GameEventBus.PublishAllLevelsCompleted();
            DiseaseSelectionSystem.Instance?.HideAnimated();
            TransitionTo(FlowState.AllLevelsCompleted, "AllLevelsCompleted");
            yield break;
        }

        StartCurrentLevelFlow();
    }

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────

    private void StartSessionMetricsIfNeeded()
    {
        if (_sessionMetricsStarted) return;

        if (SessionMetricsTracker.Instance != null)
            SessionMetricsTracker.Instance.StartSession();
        else
            Debug.LogWarning("[GameFlow] SessionMetricsTracker no encontrado.");

        _sessionMetricsStarted = true;
    }

    private void ResetFlowState()
    {
        _flowSessionToken++;
        _planeSelected = false;
        _sessionMetricsStarted = false;
        _waitingForAllPlants = false;
        _waitingAnalysisToSpawnLevel = false;
        CancelLevelTransition();
        CancelRoomWait();
    }

    private IEnumerator DelayedCompleteLevelAndAdvance(int idx, int token)
    {
        float elapsed = 0f;
        while (elapsed < levelTransitionDelay)
        {
            if (token != _flowSessionToken) yield break;
            if (!_inGameOptionsOpen)
                elapsed += Time.deltaTime;
            yield return null;
        }

        while (_inGameOptionsOpen)
        {
            if (token != _flowSessionToken) yield break;
            yield return null;
        }

        if (token != _flowSessionToken) yield break;
        yield return CompleteLevelAndAdvance(idx);

        while (_inGameOptionsOpen)
        {
            if (token != _flowSessionToken) yield break;
            yield return null;
        }

        _levelTransitionCoroutine = null;
    }

    private void CancelLevelTransition()
    {
        if (_levelTransitionCoroutine != null)
        {
            StopCoroutine(_levelTransitionCoroutine);
            _levelTransitionCoroutine = null;
        }
    }

    private void CancelRoomWait()
    {
        if (_roomWaitCoroutine != null)
        {
            StopCoroutine(_roomWaitCoroutine);
            _roomWaitCoroutine = null;
        }
    }

    private void TransitionTo(FlowState nextState, string reason = null)
    {
        if (CurrentState == nextState) return;
        FlowState previous = CurrentState;
        CurrentState = nextState;
        string displayReason = string.IsNullOrEmpty(reason) ? "unspecified" : reason;
        Debug.Log($"[GameFlow] FlowState {previous} -> {nextState} ({displayReason})");
        GameEventBus.PublishFlowStateChanged(previous, nextState, displayReason);
    }

    private void AutoResolveDependencies()
    {
        if (sceneInteractionManager == null)
            sceneInteractionManager = FindObjectOfType<SceneInteractionManager>(true);

        if (sessionIntroController == null)
            sessionIntroController = FindObjectOfType<SessionIntroController>(true);

        if (levelIntroController == null)
            levelIntroController = FindObjectOfType<LevelIntroController>(true);

        if (tutorialPanelController == null)
            tutorialPanelController = FindObjectOfType<TutorialPanelController>(true);

        if (planeSpawner == null)
            planeSpawner = FindObjectOfType<PlaneConfigurationSpawner>(true);

        if (mainMenuController == null)
            mainMenuController = FindObjectOfType<MainMenuController>(true);
    }




    private List<GameObject> CollectActivePlanePrefabs(MRUKRoom room)
    {
        var planePrefabs = new List<GameObject>();
        foreach (var anchor in room.Anchors)
        {
            if (anchor == null || !anchor.gameObject.activeInHierarchy) continue;
            Transform p = FindPlanePrefab(anchor.transform);
            if (p != null) planePrefabs.Add(p.gameObject);
        }
        return planePrefabs;
    }

    private void DisableAllPlanePrefabsWithAnimation(List<GameObject> planePrefabs, System.Action onComplete)
    {
        int remaining = 0;
        foreach (var prefab in planePrefabs)
        {
            if (prefab == null || !prefab.activeInHierarchy) continue;
            remaining++;
            prefab.transform.DOKill();
            prefab.transform
                .DOScale(Vector3.zero, scaleDuration)
                .SetEase(Ease.InBack)
                .SetLink(prefab, LinkBehaviour.KillOnDestroy)
                .OnComplete(() =>
                {
                    if (prefab != null)
                    {
                        prefab.SetActive(false);
                    }
                    remaining--;
                    if (remaining <= 0)
                        onComplete?.Invoke();
                });
        }

        if (remaining == 0)
            onComplete?.Invoke();
    }

    private Transform FindPlanePrefab(Transform parent)
    {
        foreach (Transform child in parent)
            if (child.name.Contains("PlanePrefab")) return child;
        return null;
    }

    private void SetBluePlanesActive(bool active)
    {
        if (planeSpawner != null)
            planeSpawner.SetSpawnedPlanesActive(active);

        MRUKRoom room = MRUK.Instance?.GetCurrentRoom();
        if (room == null) return;

        foreach (MRUKAnchor anchor in room.Anchors)
        {
            if (anchor == null) continue;
            Transform p = FindPlanePrefab(anchor.transform);
            if (p != null)
                p.gameObject.SetActive(active);
        }
    }

    private void ClearActivePlanes()
    {
        if (planeSpawner != null)
            planeSpawner.ClearSpawnedPlanes();

        MRUKRoom room = MRUK.Instance?.GetCurrentRoom();
        if (room == null) return;

        foreach (MRUKAnchor anchor in room.Anchors)
        {
            if (anchor == null) continue;
            Transform p = FindPlanePrefab(anchor.transform);
            if (p != null)
            {
                p.DOKill();
                Destroy(p.gameObject);
            }
        }
    }

    // ── Propiedades públicas ─────────────────────────────────────────────────

    public Vector3 SelectedPlanePosition => _selectedPlanePosition;
    public Quaternion SelectedPlaneRotation => _selectedPlaneRotation;
    public bool HasSelectedPlane => _planeSelected;
}
