using UnityEngine;

/// <summary>
/// Muestra un aviso frente al jugador cuando no hay ninguna habitación disponible para
/// colocar los planos, y lo retira cuando aparece o al volver al menú.
/// </summary>
[DisallowMultipleComponent]
public class RoomNoticeController : MonoBehaviour
{
    [SerializeField] private PlayerFacingMessagePanel messagePanel;
    [SerializeField] private string title = "No encontramos tu habitación";
    [TextArea]
    [SerializeField] private string body = "Activa el permiso de espacio y escanea la habitación en la configuración del casco. Después vuelve a abrir la aplicación.";

    private void Awake()
    {
        if (messagePanel == null)
            Debug.LogWarning("[RoomNotice] Falta asignar messagePanel; el aviso de habitación no se mostrará.", this);
    }

    private void OnEnable()
    {
        GameEventBus.OnRoomAvailabilityChanged += HandleRoomAvailabilityChanged;
        GameEventBus.OnInGameOptionsToggled += HandleInGameOptionsToggled;
        GameEventBus.OnReturnToMenuRequested += HandleReturnToMenuRequested;
    }

    private void OnDisable()
    {
        GameEventBus.OnRoomAvailabilityChanged -= HandleRoomAvailabilityChanged;
        GameEventBus.OnInGameOptionsToggled -= HandleInGameOptionsToggled;
        GameEventBus.OnReturnToMenuRequested -= HandleReturnToMenuRequested;
    }

    private void HandleRoomAvailabilityChanged(bool available)
    {
        if (available) messagePanel?.Hide();
        else messagePanel?.Show(title, body);
    }

    private void HandleInGameOptionsToggled(bool isOpen)
    {
        messagePanel?.SetSuspended(isOpen);
    }

    private void HandleReturnToMenuRequested()
    {
        messagePanel?.HideImmediate();
    }
}
