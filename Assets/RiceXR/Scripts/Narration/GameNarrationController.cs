using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Centraliza la narracion por eventos del juego.
///
/// Diseno:
/// - Un solo controlador (alta cohesion) escucha eventos de flujo.
/// - NarrationReproductor se usa como detalle de infraestructura desacoplado de la logica.
/// - Textos vienen de biblioteca configurable; si falta, usa defaults offline.
/// </summary>
[DisallowMultipleComponent]
public class GameNarrationController : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private NarrationReproductor narrationReproductor;
    [SerializeField] private NarrationLineLibrary lineLibrary;

    [Header("Binding opcional (granularidad fina del tutorial)")]
    [Tooltip("Solo para eventos de actos del tutorial. Los eventos de inicio/fin vienen del bus.")]
    [SerializeField] private TutorialPanelController tutorialPanelController;

    [Header("Comportamiento")]
    [SerializeField] private bool autoFindDependencies = true;
    [SerializeField] private bool stopCurrentBeforeSpeaking = true;
    [SerializeField] private bool verboseLogs = false;
    [SerializeField] private int tutorialLevelIndex = 0;

    /// <summary>
    /// Guion de intro por nivel. Desacopla la narración de una estructura fija de niveles:
    /// añadir o reordenar niveles ya no requiere tocar el código, solo esta lista.
    /// El último nivel (levelIndex == totalLevels - 1) usa siempre "FinalWarning" y no
    /// necesita entrada aquí. El nivel del tutorial se narra por sus propios eventos.
    /// </summary>
    [System.Serializable]
    private class LevelIntroNarration
    {
        public int levelIndex;
        public string[] lineIds;
    }

    [Header("Narración por nivel (data-driven)")]
    [Tooltip("IDs de línea de intro por índice de nivel. El último nivel usa 'FinalWarning' automáticamente.")]
    [SerializeField]
    private List<LevelIntroNarration> levelIntroNarrations = new List<LevelIntroNarration>();

    private readonly HashSet<string> _spokenSession = new HashSet<string>();
    private readonly Dictionary<int, HashSet<string>> _spokenPerLevel = new Dictionary<int, HashSet<string>>();
    private readonly Dictionary<string, float> _lastPlayedAt = new Dictionary<string, float>();
    private readonly HashSet<int> _errorGuidedLevels = new HashSet<int>();

    private TutorialPanelController _boundTutorialPanelController;
    private Coroutine _selectPlaneRoutine;

    private int _currentLevelIndex = -1;
    private int _currentTotalLevels;
    private int _currentPlantsRequired;
    private int _correctDiagnosesThisLevel;
    private bool _sessionActive;
    private bool _tutorialGuidedCompleted;
    private bool _inGameOptionsOpen;

    private void Awake()
    {
        ResolveDependencies();
        EnsureLevelIntroDefaults();
    }

    /// <summary>
    /// Rellena el guion por nivel con los valores por defecto si la lista está vacía
    /// (p. ej. en escenas creadas antes de exponer este campo). Así el comportamiento
    /// es correcto sin necesidad de poblar el asset en el Editor.
    /// </summary>
    private void EnsureLevelIntroDefaults()
    {
        if (levelIntroNarrations != null && levelIntroNarrations.Count > 0) return;

        levelIntroNarrations = new List<LevelIntroNarration>
        {
            new LevelIntroNarration
            {
                levelIndex = 1,
                lineIds = new[] { GameNarrationLineIds.Level2Intro, GameNarrationLineIds.Level2Explain }
            },
            new LevelIntroNarration
            {
                levelIndex = 2,
                lineIds = new[] { GameNarrationLineIds.Level3Intro, GameNarrationLineIds.Level3Explain }
            },
        };
    }

    private string[] GetLevelIntroLines(int levelIndex)
    {
        if (levelIntroNarrations == null) return null;
        foreach (var entry in levelIntroNarrations)
            if (entry != null && entry.levelIndex == levelIndex)
                return entry.lineIds;
        return null;
    }

    private void OnEnable()
    {
        ResolveDependencies();
        SubscribeEvents();
    }

    private void OnDisable()
    {
        StopSelectPlaneRoutine();
        UnsubscribeEvents();
    }

    private void ResolveDependencies()
    {
        if (!autoFindDependencies) return;

        if (narrationReproductor == null)
            narrationReproductor = GetComponent<NarrationReproductor>() ?? FindObjectOfType<NarrationReproductor>(true);

        if (tutorialPanelController == null)
            tutorialPanelController = FindObjectOfType<TutorialPanelController>(true);
    }

    private void SubscribeEvents()
    {
        GameEventBus.OnSessionStartRequested += HandleStartFlowRequested;
        GameEventBus.OnSessionIntroPanelShown += HandleSessionIntroPanelShown;
        GameEventBus.OnDiseaseIntroPanelShown += HandleDiseaseIntroPanelShown;
        GameEventBus.OnDiseaseIntroContinued += HandleDiseaseIntroContinued;
        GameEventBus.OnLevelSpawned += HandleLevelSpawned;
        GameEventBus.OnFlowStateChanged += HandleFlowStateChanged;
        GameEventBus.OnRoomAvailabilityChanged += HandleRoomAvailabilityChanged;
        GameEventBus.OnLevelIntroStarted += HandleLevelIntroStarted;
        GameEventBus.OnTutorialStarted += HandleTutorialStarted;
        GameEventBus.OnTutorialCompleted += HandleTutorialCompleted;

        GameEventBus.OnLevelStarted += HandleLevelStarted;
        GameEventBus.OnPlantSelected += HandlePlantSelected;
        GameEventBus.OnDiagnosisAttemptEvaluated += HandleDiagnosisAttemptEvaluated;
        GameEventBus.OnLevelCompleted += HandleLevelCompleted;
        GameEventBus.OnAllLevelsCompleted += HandleAllLevelsCompleted;

        GameEventBus.OnSaveCompleted += HandleSaveCompleted;
        GameEventBus.OnReturningToMenu += HandleReturningToMenu;
        GameEventBus.OnReturnToMenuRequested += HandleReturnToMenuRequested;
        GameEventBus.OnInGameOptionsToggled += HandleInGameOptionsToggled;

        BindTutorialActEvents();
    }

    private void UnsubscribeEvents()
    {
        GameEventBus.OnSessionStartRequested -= HandleStartFlowRequested;
        GameEventBus.OnSessionIntroPanelShown -= HandleSessionIntroPanelShown;
        GameEventBus.OnDiseaseIntroPanelShown -= HandleDiseaseIntroPanelShown;
        GameEventBus.OnDiseaseIntroContinued -= HandleDiseaseIntroContinued;
        GameEventBus.OnLevelSpawned -= HandleLevelSpawned;
        GameEventBus.OnFlowStateChanged -= HandleFlowStateChanged;
        GameEventBus.OnRoomAvailabilityChanged -= HandleRoomAvailabilityChanged;
        GameEventBus.OnLevelIntroStarted -= HandleLevelIntroStarted;
        GameEventBus.OnTutorialStarted -= HandleTutorialStarted;
        GameEventBus.OnTutorialCompleted -= HandleTutorialCompleted;

        GameEventBus.OnLevelStarted -= HandleLevelStarted;
        GameEventBus.OnPlantSelected -= HandlePlantSelected;
        GameEventBus.OnDiagnosisAttemptEvaluated -= HandleDiagnosisAttemptEvaluated;
        GameEventBus.OnLevelCompleted -= HandleLevelCompleted;
        GameEventBus.OnAllLevelsCompleted -= HandleAllLevelsCompleted;

        GameEventBus.OnSaveCompleted -= HandleSaveCompleted;
        GameEventBus.OnReturningToMenu -= HandleReturningToMenu;
        GameEventBus.OnReturnToMenuRequested -= HandleReturnToMenuRequested;
        GameEventBus.OnInGameOptionsToggled -= HandleInGameOptionsToggled;

        UnbindTutorialActEvents();
    }

    private void BindTutorialActEvents()
    {
        if (tutorialPanelController != null && _boundTutorialPanelController != tutorialPanelController)
        {
            if (_boundTutorialPanelController != null)
            {
                _boundTutorialPanelController.GuidedPhaseCompleted -= HandleTutorialGuidedPhaseCompleted;
                _boundTutorialPanelController.TutorialActChanged -= HandleTutorialActChanged;
            }

            _boundTutorialPanelController = tutorialPanelController;
            _boundTutorialPanelController.GuidedPhaseCompleted += HandleTutorialGuidedPhaseCompleted;
            _boundTutorialPanelController.TutorialActChanged += HandleTutorialActChanged;
        }
    }

    private void UnbindTutorialActEvents()
    {
        if (_boundTutorialPanelController != null)
        {
            _boundTutorialPanelController.GuidedPhaseCompleted -= HandleTutorialGuidedPhaseCompleted;
            _boundTutorialPanelController.TutorialActChanged -= HandleTutorialActChanged;
            _boundTutorialPanelController = null;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Handlers (Se mantienen igual)
    // ═══════════════════════════════════════════════════════════════════════

    private void HandleStartFlowRequested(bool skipPlaneSelection)
    {
        ResolveDependencies();
        BindTutorialActEvents();

        if (_boundTutorialPanelController == null)
            Debug.LogWarning("[Narration] TutorialPanelController no enlazado. La narracion de actos del tutorial no se ejecutara.");

        _inGameOptionsOpen = false;
        narrationReproductor?.SetPaused(false);
        ResetSessionState();
        _sessionActive = true;
        // La frase de selección de plano ya no se dice aquí: con la introducción de por
        // medio pueden pasar varios segundos hasta que esa fase llega de verdad.
        // La dispara HandleFlowStateChanged.
    }

    /// <summary>
    /// Narra la indicación de elegir superficie justo cuando el flujo entra en esa fase,
    /// venga de la introducción o directamente del menú.
    /// </summary>
    private void HandleFlowStateChanged(FlowState previousState, FlowState nextState, string reason)
    {
        if (nextState != FlowState.WaitingForPlaneSelection) return;

        // Se difiere un frame a propósito: según el orden de suscripción al bus, este
        // evento puede llegar antes de que HandleStartFlowRequested haya reiniciado el
        // estado de sesión, y ese reinicio corta la narración en curso.
        RestartSelectPlaneRoutine();
    }

    /// <summary>
    /// Sin habitación no hay superficies que elegir: se cancela la indicación pendiente y
    /// se reprograma cuando la habitación aparece.
    /// </summary>
    private void HandleRoomAvailabilityChanged(bool available)
    {
        if (available) RestartSelectPlaneRoutine();
        else StopSelectPlaneRoutine();
    }

    private void RestartSelectPlaneRoutine()
    {
        StopSelectPlaneRoutine();
        _selectPlaneRoutine = StartCoroutine(SpeakSelectPlaneNextFrame());
    }

    private IEnumerator SpeakSelectPlaneNextFrame()
    {
        yield return null;
        while (_inGameOptionsOpen)
            yield return null;

        _selectPlaneRoutine = null;
        if (!_sessionActive) yield break;

        GameFlowController flow = GameFlowController.Instance;
        if (flow != null && flow.CurrentState != FlowState.WaitingForPlaneSelection)
            yield break;

        SpeakLine(GameNarrationLineIds.StartSelectPlane, true);
    }

    /// <summary>
    /// Cada panel de la introducción publica su id de línea; aquí solo se reproduce.
    /// Así la intro no necesita conocer clips, reglas de repetición ni el reproductor.
    /// </summary>
    private void HandleSessionIntroPanelShown(string narrationLineId)
    {
        if (string.IsNullOrWhiteSpace(narrationLineId)) return;
        SpeakLine(narrationLineId, true);
    }

    /// <summary>
    /// Cada uno de los 3 paneles de la enfermedad publica su id de línea; aquí
    /// solo se reproduce. Igual que la introducción de sesión.
    ///
    /// A diferencia de esa intro, aquí _currentLevelIndex ya tiene valor (lo pone
    /// HandleLevelStarted, que corre antes), así que las reglas oncePerLevel de
    /// NarrationLineLibrary sí filtran en estas líneas.
    /// </summary>
    private void HandleDiseaseIntroPanelShown(string narrationLineId)
    {
        if (string.IsNullOrWhiteSpace(narrationLineId)) return;
        SpeakLine(narrationLineId, true);
    }

    private void HandleDiseaseIntroContinued()
    {
        StopNarration();
    }

    private void HandleLevelIntroStarted()
    {
        SpeakSequence(true,
            GameNarrationLineIds.OnboardingOverview,
            GameNarrationLineIds.OnboardingContinue);
    }

    private void HandleTutorialStarted()
    {
        _tutorialGuidedCompleted = false;
        SpeakLine(GameNarrationLineIds.TutorialBegin, true);
    }

    private void HandleTutorialGuidedPhaseCompleted()
    {
        _tutorialGuidedCompleted = true;
        SpeakLine(GameNarrationLineIds.TutorialFreePractice, true);
    }

    private void HandleTutorialActChanged(TutorialGuidanceAct act)
    {
        switch (act)
        {
            case TutorialGuidanceAct.GRAB_LEAF:
                SpeakLine(GameNarrationLineIds.TutorialGrab, true);
                break;
            case TutorialGuidanceAct.OBSERVE_LEAF:
                SpeakLine(GameNarrationLineIds.TutorialInspect, true);
                break;
            case TutorialGuidanceAct.REVEAL_HINT:
                // La pista tiene una entrada de audio propia. Si aun no se ha
                // grabado, al menos no dejamos sonando la frase de observacion.
                StopNarration();
                SpeakLine(GameNarrationLineIds.TutorialHint, true);
                break;
            case TutorialGuidanceAct.DIAGNOSE_FIRST_LEAF:
                SpeakSequence(true,
                    GameNarrationLineIds.TutorialMenuOpen,
                    GameNarrationLineIds.TutorialSelectDisease,
                    GameNarrationLineIds.TutorialSelectSeverity,
                    GameNarrationLineIds.TutorialConfirm);
                break;
        }
    }

    private void HandleTutorialCompleted()
    {
        SpeakLine(GameNarrationLineIds.TutorialDone, true);
    }

    private void HandleLevelStarted(int levelIndex, int totalLevels, int plantsRequired)
    {
        _currentLevelIndex = levelIndex;
        _currentTotalLevels = totalLevels;
        _currentPlantsRequired = plantsRequired;
        _correctDiagnosesThisLevel = 0;
        if (levelIndex == tutorialLevelIndex)
            // Si se omitió la guía, el nivel tutorial usa las mismas frases de progreso
            // que una prueba normal en lugar de las frases de la fase guiada.
            _tutorialGuidedCompleted = GameOptions.SkipTutorial;
        EnsureLevelBucket(levelIndex);

        if (levelIndex == totalLevels - 1)
        {
            SpeakLine(GameNarrationLineIds.FinalWarning, true);
            return;
        }

        string[] baseLines = GetLevelIntroLines(levelIndex);
        if (baseLines != null && baseLines.Length > 0)
            SpeakSequence(true, baseLines);
    }

    private void HandleLevelSpawned(int levelIndex)
    {
        if (levelIndex != _currentLevelIndex || levelIndex == tutorialLevelIndex) return;
        if (_currentPlantsRequired < 2) return;

        string progressRemainId = GetProgressRemainId(_currentPlantsRequired);
        if (string.IsNullOrEmpty(progressRemainId)) return;

        if (levelIndex == _currentTotalLevels - 1)
            SpeakLineQueued(progressRemainId);
        else
            SpeakLine(progressRemainId, true);
    }

    private void HandlePlantSelected(bool isCorrect, int plantsSelected, int plantsRequired)
    {
        if (!_sessionActive) return;

        // El ultimo acierto de la sesion ya se felicito al diagnosticarlo
        // (HandleDiagnosisAttemptEvaluated) con la felicitacion final.
        if (isCorrect && plantsSelected >= plantsRequired && IsFinalLevel(_currentLevelIndex)) return;

        if (_currentLevelIndex == tutorialLevelIndex)
        {
            if (!_tutorialGuidedCompleted)
            {
                if (!isCorrect) SpeakLine(GameNarrationLineIds.TutorialRetryGuided, true);
                return;
            }

            if (isCorrect && plantsSelected >= plantsRequired)
                SpeakLine(GameNarrationLineIds.ProgressDone, true);
            return;
        }

        if (!isCorrect)
        {
            SpeakFirstErrorOnlyForCurrentLevel();
            return;
        }

        if (plantsRequired <= 1)
        {
            SpeakLine(GameNarrationLineIds.FirstCorrect, true);
            return;
        }

        int remaining = Mathf.Max(0, plantsRequired - plantsSelected);

        if (remaining >= 3)
        {
            string progressRemainId = GetProgressRemainId(remaining);
            if (!string.IsNullOrEmpty(progressRemainId))
                SpeakLine(progressRemainId, true);
            return;
        }

        if (remaining == 2)
        {
            string progressRemainId = GetProgressRemainId(remaining);
            if (!string.IsNullOrEmpty(progressRemainId))
                SpeakSequence(true, GameNarrationLineIds.FirstCorrect, progressRemainId);
            else
                SpeakLine(GameNarrationLineIds.FirstCorrect, true);
            return;
        }

        if (remaining == 1)
        {
            string progressRemainId = GetProgressRemainId(remaining);
            if (!string.IsNullOrEmpty(progressRemainId))
                SpeakSequence(true, GameNarrationLineIds.SecondCorrect, progressRemainId);
            else
                SpeakLine(GameNarrationLineIds.SecondCorrect, true);
            return;
        }

        SpeakSequence(true, GameNarrationLineIds.ThirdCorrect, GameNarrationLineIds.ProgressDone);
    }

    // Cierre de nivel: se encola para no cortar la felicitacion del ultimo acierto.
    // En el ultimo nivel no se narra: "Nivel completado. Preparate para la
    // siguiente fase" no tiene sentido y el cierre lo hace HandleAllLevelsCompleted.
    private void HandleLevelCompleted(int levelIndex)
    {
        _currentLevelIndex = levelIndex;
        if (IsFinalLevel(levelIndex)) return;

        SpeakLineQueued(GameNarrationLineIds.LevelComplete);
    }

    // La felicitacion final suena en el mismo instante del ultimo acierto, junto
    // al mensaje "¡Correcto!". OnPlantSelected llega varios segundos despues,
    // cuando el mensaje ya se oculto, por eso se escucha el intento evaluado.
    // Los intentos sobre hojas ya resueltas no se publican, asi que el conteo
    // solo incluye hojas distintas.
    private void HandleDiagnosisAttemptEvaluated(string disease, int severity, bool isCorrect)
    {
        if (!_sessionActive || !isCorrect) return;

        _correctDiagnosesThisLevel++;
        if (IsFinalLevel(_currentLevelIndex)
            && _correctDiagnosesThisLevel >= Mathf.Max(1, _currentPlantsRequired))
        {
            SpeakLine(GameNarrationLineIds.AllLevelsComplete, true);
        }
    }

    // La peticion de apodo se encola tras la felicitacion final por si esta
    // todavia suena cuando se abre el panel de fin.
    private void HandleAllLevelsCompleted()
    {
        SpeakLineQueued(GameNarrationLineIds.EndSessionPromptSave);
    }

    private void HandleSaveCompleted(bool saved)
    {
        SpeakLine(saved ? GameNarrationLineIds.SaveOk : GameNarrationLineIds.SaveFail, true);
    }

    private void HandleReturningToMenu()
    {
        SpeakLineQueued(GameNarrationLineIds.ReturnMenu);
        _sessionActive = false;
    }

    private void HandleInGameOptionsToggled(bool isOpen)
    {
        _inGameOptionsOpen = isOpen;
        narrationReproductor?.SetPaused(isOpen);
    }

    private void HandleReturnToMenuRequested()
    {
        bool abortingActiveSession = _sessionActive;
        _inGameOptionsOpen = false;
        _sessionActive = false;
        StopSelectPlaneRoutine();
        narrationReproductor?.SetPaused(false);
        ResetSessionState(stopAudio: abortingActiveSession);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Core Reproducción utilizando NarrationReproductor
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Indica si el indice corresponde al ultimo nivel de la sesion.</summary>
    private bool IsFinalLevel(int levelIndex)
    {
        return _currentTotalLevels > 0 && levelIndex == _currentTotalLevels - 1;
    }

    private void SpeakFirstErrorOnlyForCurrentLevel()
    {
        if (_currentLevelIndex < 0) return;
        if (_errorGuidedLevels.Contains(_currentLevelIndex)) return;

        if (SpeakLine(GameNarrationLineIds.FirstErrorOnly, true))
            _errorGuidedLevels.Add(_currentLevelIndex);
    }

    private bool SpeakLine(string lineId, bool interruptCurrent)
    {
        if (_inGameOptionsOpen) return false;
        if (narrationReproductor == null) return false;
        if (!narrationReproductor.VoicesEnabled) return false;
        if (!TryResolveLine(lineId, out NarrationLineEntry line)) return false;
        if (!CanPlay(line)) return false;
        if (!TryGetRandomClip(line, out AudioClip clip)) return false;

        if (interruptCurrent && stopCurrentBeforeSpeaking)
            narrationReproductor.Stop();

        narrationReproductor.Speak(clip);
        
        RegisterPlayed(line);
        Log($"Speak: {lineId}");
        return true;
    }

    private bool SpeakLineQueued(string lineId)
    {
        if (_inGameOptionsOpen) return false;
        if (narrationReproductor == null) return false;
        if (!narrationReproductor.VoicesEnabled) return false;
        if (!TryResolveLine(lineId, out NarrationLineEntry line)) return false;
        if (!CanPlay(line)) return false;
        if (!TryGetRandomClip(line, out AudioClip clip)) return false;

        narrationReproductor.SpeakQueued(clip);

        RegisterPlayed(line);
        Log($"SpeakQueued: {lineId}");
        return true;
    }

    private void SpeakSequence(bool interruptCurrent, params string[] lineIds)
    {
        if (_inGameOptionsOpen) return;
        if (narrationReproductor == null) return;
        if (!narrationReproductor.VoicesEnabled) return;
        if (lineIds == null || lineIds.Length == 0) return;

        List<NarrationLineEntry> playableLines = new List<NarrationLineEntry>();
        List<AudioClip> playableClips = new List<AudioClip>();
        for (int i = 0; i < lineIds.Length; i++)
        {
            string lineId = lineIds[i];
            if (!TryResolveLine(lineId, out NarrationLineEntry line)) continue;
            if (!CanPlay(line)) continue;
            if (!TryGetRandomClip(line, out AudioClip clip)) continue;
            playableLines.Add(line);
            playableClips.Add(clip);
        }

        if (playableLines.Count == 0) return;

        if (interruptCurrent && stopCurrentBeforeSpeaking)
            narrationReproductor.Stop();

        for (int i = 0; i < playableLines.Count; i++)
        {
            NarrationLineEntry line = playableLines[i];
            if (i == 0)
                narrationReproductor.Speak(playableClips[i]); // El primero se reproduce normal
            else
                narrationReproductor.SpeakQueued(playableClips[i]); // Los siguientes se encolan

            RegisterPlayed(line);
            Log($"Queue: {line.id}");
        }
    }

    private bool TryResolveLine(string lineId, out NarrationLineEntry line)
    {
        line = null;
        if (string.IsNullOrWhiteSpace(lineId)) return false;

        if (lineLibrary == null) return false;

        if (lineLibrary.TryGetLine(lineId, out line))
            return line != null;

        Debug.LogWarning($"[Narration] LineId no encontrado: {lineId}");
        return false;
    }

    private bool CanPlay(NarrationLineEntry line)
    {
        if (line == null) return false;
        if (!line.enabled) return false;

        if (line.oncePerSession && _spokenSession.Contains(line.id))
            return false;

        if (line.oncePerLevel && _currentLevelIndex >= 0)
        {
            EnsureLevelBucket(_currentLevelIndex);
            if (_spokenPerLevel[_currentLevelIndex].Contains(line.id))
                return false;
        }

        if (line.cooldownSec > 0f && _lastPlayedAt.TryGetValue(line.id, out float lastPlayed))
        {
            if (Time.time - lastPlayed < line.cooldownSec)
                return false;
        }

        if (line.firstErrorOnly && _currentLevelIndex >= 0 && _errorGuidedLevels.Contains(_currentLevelIndex))
            return false;

        return true;
    }

    private bool TryGetRandomClip(NarrationLineEntry line, out AudioClip clip)
    {
        clip = null;
        if (line == null || line.audioClips == null || line.audioClips.Count == 0)
        {
            Debug.LogWarning($"[Narration] Sin audios para {line?.id}");
            return false;
        }

        int attempts = line.audioClips.Count;
        for (int i = 0; i < attempts; i++)
        {
            int index = Random.Range(0, line.audioClips.Count);
            AudioClip candidate = line.audioClips[index];
            if (candidate != null)
            {
                clip = candidate;
                return true;
            }
        }

        Debug.LogWarning($"[Narration] Audios nulos para {line.id}");
        return false;
    }

    private string GetProgressRemainId(int remaining)
    {
        if (remaining <= 0) return null;

        if (remaining > 10)
            Debug.LogWarning($"[Narration] remaining={remaining} excede el maximo soportado (10). Se usara 10.");

        int clamped = Mathf.Clamp(remaining, 1, 10);
        switch (clamped)
        {
            case 10: return GameNarrationLineIds.ProgressRemain10;
            case 9: return GameNarrationLineIds.ProgressRemain9;
            case 8: return GameNarrationLineIds.ProgressRemain8;
            case 7: return GameNarrationLineIds.ProgressRemain7;
            case 6: return GameNarrationLineIds.ProgressRemain6;
            case 5: return GameNarrationLineIds.ProgressRemain5;
            case 4: return GameNarrationLineIds.ProgressRemain4;
            case 3: return GameNarrationLineIds.ProgressRemain3;
            case 2: return GameNarrationLineIds.ProgressRemain2;
            case 1: return GameNarrationLineIds.ProgressRemain1;
            default: return null;
        }
    }

    private void RegisterPlayed(NarrationLineEntry line)
    {
        _spokenSession.Add(line.id);
        _lastPlayedAt[line.id] = Time.time;

        if ((line.oncePerLevel || line.firstErrorOnly) && _currentLevelIndex >= 0)
        {
            EnsureLevelBucket(_currentLevelIndex);
            _spokenPerLevel[_currentLevelIndex].Add(line.id);
        }

        if (line.firstErrorOnly && _currentLevelIndex >= 0)
            _errorGuidedLevels.Add(_currentLevelIndex);
    }

    private void EnsureLevelBucket(int levelIndex)
    {
        if (!_spokenPerLevel.ContainsKey(levelIndex))
            _spokenPerLevel.Add(levelIndex, new HashSet<string>());
    }

    private void ResetSessionState(bool stopAudio = true)
    {
        StopSelectPlaneRoutine();
        _spokenSession.Clear();
        _spokenPerLevel.Clear();
        _lastPlayedAt.Clear();
        _errorGuidedLevels.Clear();
        _currentLevelIndex = -1;
        _tutorialGuidedCompleted = false;
        if (stopAudio)
            StopNarration();
    }

    private void StopSelectPlaneRoutine()
    {
        if (_selectPlaneRoutine == null) return;
        StopCoroutine(_selectPlaneRoutine);
        _selectPlaneRoutine = null;
    }

    private void StopNarration()
    {
        if (narrationReproductor == null) return;
        narrationReproductor.Stop();
    }

    private void Log(string message)
    {
        if (!verboseLogs) return;
        Debug.Log($"[Narration] {message}");
    }
}
