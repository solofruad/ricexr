using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reproductor de las voces del juego.
/// Mantiene una cola para las secuencias y controla el AudioSource que las reproduce.
/// </summary>
public class NarrationReproductor : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Fuente de audio donde sonarán los clips")]
    [SerializeField] private AudioSource audioSource;

    private readonly Queue<AudioClip> _audioQueue = new Queue<AudioClip>();
    private Coroutine _playCoroutine;
    private bool _isPaused;

    /// <summary>Indica si las voces están habilitadas.</summary>
    public bool VoicesEnabled { get; private set; } = true;

    /// <summary>Indica si la reproducción está pausada temporalmente.</summary>
    public bool IsPaused => _isPaused;

    /// <summary>Velocidad actual aplicada al AudioSource.</summary>
    public float VoicePitch { get; private set; } = 1f;

    private void Awake()
    {
        VoicesEnabled = GameOptions.VoicesEnabled;
        VoicePitch = GameOptions.VoicePitch;
        ApplyAudioSettings();
    }

    /// <summary>
    /// Activa o desactiva las voces. Al desactivarlas se detiene el audio actual
    /// y se descartan las frases que estaban esperando en la cola.
    /// </summary>
    public void SetVoicesEnabled(bool enabled)
    {
        VoicesEnabled = enabled;
        if (!enabled)
            Stop();
    }

    /// <summary>Actualiza la velocidad de reproducción de las voces.</summary>
    public void SetVoicePitch(float pitch)
    {
        VoicePitch = Mathf.Clamp(pitch, 0.5f, 3f);
        ApplyAudioSettings();
    }

    /// <summary>
    /// Pausa o reanuda la narración actual y mantiene en espera la cola de clips.
    /// </summary>
    public void SetPaused(bool paused)
    {
        if (_isPaused == paused) return;
        _isPaused = paused;

        if (audioSource == null) return;

        if (paused)
        {
            if (audioSource.isPlaying)
                audioSource.Pause();
        }
        else if (VoicesEnabled && audioSource.clip != null)
        {
            audioSource.UnPause();
        }
    }

    public void Stop()
    {
        if (_playCoroutine != null)
        {
            StopCoroutine(_playCoroutine);
            _playCoroutine = null;
        }

        _audioQueue.Clear();

        if (audioSource != null)
        {
            // Se detiene sin comprobar isPlaying porque un AudioSource pausado reporta false.
            audioSource.Stop();
            audioSource.clip = null;
        }
    }

    /// <summary>
    /// Detiene lo que esté sonando y reproduce el nuevo audio inmediatamente.
    /// </summary>
    public void Speak(AudioClip clip)
    {
        if (!VoicesEnabled) return;
        Stop();
        EnqueueClip(clip, true);
    }

    /// <summary>
    /// Añade el audio a la cola para que se reproduzca cuando termine el actual.
    /// </summary>
    public void SpeakQueued(AudioClip clip)
    {
        if (!VoicesEnabled) return;
        EnqueueClip(clip, false);
    }

    private void EnqueueClip(AudioClip clip, bool startImmediately)
    {
        if (!VoicesEnabled) return;

        if (clip == null)
        {
            Debug.LogWarning("[NarrationReproductor] Audio nulo.");
            return;
        }

        _audioQueue.Enqueue(clip);

        if (_playCoroutine == null || startImmediately)
        {
            if (_playCoroutine != null)
                StopCoroutine(_playCoroutine);

            _playCoroutine = StartCoroutine(ProcessQueue());
        }
    }

    private IEnumerator ProcessQueue()
    {
        if (audioSource == null)
        {
            Debug.LogWarning("[NarrationReproductor] AudioSource no asignado.");
            _audioQueue.Clear();
            _playCoroutine = null;
            yield break;
        }

        while (_audioQueue.Count > 0)
        {
            while (_isPaused)
                yield return null;

            if (!VoicesEnabled)
            {
                _audioQueue.Clear();
                _playCoroutine = null;
                yield break;
            }

            AudioClip nextClip = _audioQueue.Dequeue();
            audioSource.clip = nextClip;
            audioSource.Play();

            while (_isPaused || (audioSource != null && audioSource.isPlaying))
                yield return null;
        }

        if (audioSource != null && !audioSource.isPlaying)
            audioSource.clip = null;

        _playCoroutine = null;
    }

    private void ApplyAudioSettings()
    {
        if (audioSource != null)
            audioSource.pitch = VoicePitch;
    }
}
