using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Meta.XR.MRUtilityKit;
using DG.Tweening;

/// <summary>
/// SCENE INTERACTION MANAGER — SOLO SPAWN/DESPAWN DE NIVELES
///
/// Este componente:
///   - Construye y mantiene la lista de niveles (LevelConfig).
///   - Spawnea y destruye las instancias de nivel (prefabs + hojas).
///   - Expone helpers de consulta (índice actual, progreso, etc.).
///   - Cachea el transform del plano seleccionado.
///
/// </summary>
public class SceneInteractionManager : MonoBehaviour
{
    [System.Serializable]
    public class LevelConfig
    {
        public GameObject levelPrefab;
        /// <summary>Cuántas hojas correctas debe identificar el jugador para pasar al siguiente nivel.</summary>
        [Min(1)] public int plantsRequired = 1;
    }

    public static SceneInteractionManager Instance { get; private set; }

    [Header("Niveles")]
    [Tooltip("Lista de niveles. Cada elemento define el prefab y cuántas plantas correctas se requieren.")]
    [SerializeField] private List<LevelConfig> levelConfigs = new List<LevelConfig>();
    [SerializeField] private Transform spawnParent;
    [SerializeField] private int currentLevelIndex = 0;

    [Tooltip("Distancia bajo el plano azul donde nacen las hojas y se apoya el terreno (m). " +
             "El plano flota SeparacionVertical sobre la superficie real.")]
    [SerializeField] private float surfaceOffset = 0.03f;


    private readonly List<LevelConfig> _runtimeLevels = new List<LevelConfig>();

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Vector3 targetScale;

    private bool hasBeenActivated = false;

    // Raíz del nivel actual. Todas las hojas son hijas de este objeto.
    private GameObject currentLevelInstance = null;

    // ─────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        BuildRuntimeLevels();
    }

    // ─────────────────────────────────────────────
    // API pública — Usada por GameFlowController
    // ─────────────────────────────────────────────

    /// <summary>
    /// Recibe la posición, rotación y escala del plano seleccionado.
    /// Llamar desde GameFlowController al recibir PlaneSelected.
    /// </summary>
    public void OnAnchorButtonClicked(Vector3 targetPosition, Quaternion targetRotation, Vector3 targetScale)
    {
        CacheSelectedPlaneTransform(targetPosition, targetRotation, targetScale);
        hasBeenActivated = true;
    }

    /// <summary>
    /// Spawnea el nivel actual usando el prefab correspondiente al currentLevelIndex.
    /// Llamar desde GameFlowController cuando el nivel debe aparecer.
    /// </summary>
    public void SpawnCurrentLevel()
    {
        SpawnCurrentLevelObject();
    }

    /// <summary>
    /// Encoge las hojas del nivel actual y lo destruye al terminar la animacion.
    /// Se consume como corrutina desde GameFlowController al completar un nivel.
    /// </summary>
    public IEnumerator DespawnCurrentLevel()
    {
        GameObject level = currentLevelInstance;
        if (level == null) yield break;

        LeavesSpawner spawner = level.GetComponent<LeavesSpawner>();
        float shrinkTime = spawner != null ? spawner.ShrinkOut() : 0f;
        if (shrinkTime > 0f)
            yield return new WaitForSeconds(shrinkTime);

        if (currentLevelInstance == level)
            DestroyCurrentLeaves();
    }

    /// <summary>
    /// Avanza el índice de nivel al siguiente.
    /// </summary>
    public void AdvanceLevelIndex()
    {
        currentLevelIndex++;
    }

    /// <summary>
    /// Prepara el manager para una nueva sesión y comienza en el nivel indicado.
    /// Si el índice queda fuera de la lista, se ajusta al primer o último nivel válido.
    /// preserveSelectedPlane mantiene el transform MR actual para una sesión que
    /// explícitamente omite la selección de plano.
    /// </summary>
    public void PrepareForNextSession(int startingLevelIndex = 0, bool preserveSelectedPlane = false)
    {
        DestroyCurrentLeaves();

        int lastLevelIndex = Mathf.Max(0, _runtimeLevels.Count - 1);
        currentLevelIndex = Mathf.Clamp(startingLevelIndex, 0, lastLevelIndex);
        if (!preserveSelectedPlane)
            hasBeenActivated = false;

        DiseaseSelectionSystem.Instance?.HideAnimated();
    }

    public void ResetToFirstLevel()
    {
        DestroyCurrentLeaves();
        currentLevelIndex = 0;
    }

    // ── Spawn del nivel actual ───────────────────────────────────────────────
    private void SpawnCurrentLevelObject()
    {
        if (_runtimeLevels.Count == 0) { Debug.LogWarning("No hay configuraciones de niveles!"); return; }
        if (currentLevelIndex >= _runtimeLevels.Count) { Debug.Log("¡Todos los niveles completados!"); return; }

        LevelConfig level = _runtimeLevels[currentLevelIndex];
        if (level?.levelPrefab == null) { Debug.LogWarning($"Prefab {currentLevelIndex} es null!"); return; }

        ConfigureLeafSpawn(level.levelPrefab);
    }

    private void ConfigureLeafSpawn(GameObject prefabToSpawn)
    {
        Transform parent = spawnParent != null ? spawnParent : transform;
        parent.rotation = targetRotation;

        // currentLevelInstance es el contenedor raíz. Las hojas van dentro de él.
        currentLevelInstance = Instantiate(prefabToSpawn, Vector3.zero, Quaternion.identity, parent);
        // Mismo origen que SurfaceGroundController: las hojas nacen justo bajo la tapa del terreno.
        currentLevelInstance.transform.position = SelectedSurfacePosition;
        currentLevelInstance.transform.rotation = targetRotation;

        DiseaseSelectionSystem.Instance?.Hide();

        LeavesSpawner leafSpawner = currentLevelInstance.GetComponent<LeavesSpawner>();
        if (leafSpawner == null)
        {
            Debug.LogWarning($"{prefabToSpawn.name} no tiene LeavesSpawner");
            return;
        }

        // FIX: hojas hijas del nivel actual -> se destruyen con el
        // contenedor cuando el nivel termina.
        Vector2 spawnArea = new Vector2(targetScale.x, targetScale.z);
        Debug.Log($"[SceneInteractionManager] Área de spawn (ancho x profundo): {spawnArea}");
        leafSpawner.ConfigureArea(spawnArea, currentLevelInstance.transform);
        leafSpawner.ConfigureDiagnosis(GetCurrentPlantsRequired());

        if (leafSpawner.grassCount == -1)
            leafSpawner.grassCount = Mathf.Max((int)(spawnArea.x * spawnArea.y * 0.7f), 20);

        leafSpawner.Activate();
    }

    /// <summary>
    /// Destruye el nivel actual y todas las hojas hijas.
    /// Mata tweens DOTween pendientes para evitar callbacks sobre objetos destruidos.
    /// </summary>
    private void DestroyCurrentLeaves()
    {
        GrabbableLeafListener.Instance?.ClearAllSelection();

        if (currentLevelInstance != null)
        {
            foreach (Transform child in currentLevelInstance.GetComponentsInChildren<Transform>(true))
                child?.DOKill();

            Destroy(currentLevelInstance);
            currentLevelInstance = null;
            return;
        }

        if (spawnParent == null) return;

        foreach (Transform child in spawnParent)
        {
            if (child == null) continue;
            foreach (Transform descendant in child.GetComponentsInChildren<Transform>(true))
                descendant?.DOKill();
            Destroy(child.gameObject);
        }
    }

    private void CacheSelectedPlaneTransform(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        targetPosition = position;
        targetRotation = rotation;
        targetScale = scale;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    public int GetCurrentLevelIndex() => currentLevelIndex;

    /// <summary>Comprueba antes del inicio que todos los niveles se pueden completar.</summary>
    public bool CanStartSession(DiseaseCatalog catalog, out string error)
    {
        error = "No hay niveles configurados.";
        if (_runtimeLevels.Count == 0) return false;
        foreach (var level in _runtimeLevels)
        {
            var spawner = level.levelPrefab.GetComponent<LeavesSpawner>();
            if (spawner == null)
            {
                error = $"{level.levelPrefab.name}: falta LeavesSpawner.";
                return false;
            }
            if (!spawner.CanDiagnoseWith(catalog, out error))
            {
                error = $"{level.levelPrefab.name}: {error}";
                return false;
            }
        }
        error = null;
        return true;
    }
    public int GetTotalLevels() => _runtimeLevels.Count;
    public string GetLevelProgress() => $"Nivel {currentLevelIndex + 1} de {_runtimeLevels.Count}";

    public int GetCurrentPlantsRequired()
    {
        if (currentLevelIndex < 0 || currentLevelIndex >= _runtimeLevels.Count) return 1;
        return Mathf.Max(1, _runtimeLevels[currentLevelIndex].plantsRequired);
    }

    private void BuildRuntimeLevels()
    {
        _runtimeLevels.Clear();
        
        for (int i = 0; i < levelConfigs.Count; i++)
        {
            var config = levelConfigs[i];
            if (config?.levelPrefab == null) continue;
            _runtimeLevels.Add(new LevelConfig
            {
                levelPrefab = config.levelPrefab,
                plantsRequired = Mathf.Max(1, config.plantsRequired)
            });
        }
        
        if (_runtimeLevels.Count > 0)
        {
            Debug.Log($"[BuildRuntimeLevels] Total niveles cargados: {_runtimeLevels.Count}");
            return;
        }
    }

    public Vector3 SelectedPlanePosition => targetPosition;
    public Quaternion SelectedPlaneRotation => targetRotation;
    public Vector3 SelectedPlaneScale => targetScale;
    public bool HasSelectedPlane => hasBeenActivated;

    /// <summary>Origen donde nacen las hojas y se apoya el terreno: surfaceOffset bajo el plano azul.</summary>
    public Vector3 SelectedSurfacePosition => targetPosition - targetRotation * Vector3.up * surfaceOffset;

    /// <summary>Tamaño mundial del plano seleccionado en metros (ancho X, fondo Z).</summary>
    public Vector2 SelectedSurfaceSize => new Vector2(Mathf.Abs(targetScale.x), Mathf.Abs(targetScale.z));
}
