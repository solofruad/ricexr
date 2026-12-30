using Meta.XR.MRUtilityKit;
using UnityEngine;

/// <summary>
/// Define de dónde obtiene MRUK la habitación según la plataforma. En el visor usa solo la
/// habitación real del dispositivo; en editor y PC conserva el origen configurado en el
/// Inspector. Se ejecuta antes que MRUK, que lee el origen en su Awake.
/// </summary>
[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(MRUK))]
public sealed class RoomSourceSelector : MonoBehaviour
{
    private void Awake()
    {
        MRUK mruk = GetComponent<MRUK>();
        mruk.SceneSettings.DataSource = ResolveSource(
            mruk.SceneSettings.DataSource,
            Application.platform == RuntimePlatform.Android);
    }

    /// <summary>
    /// Devuelve el origen de la habitación: el dispositivo en el visor y el configurado en el resto.
    /// </summary>
    public static MRUK.SceneDataSource ResolveSource(MRUK.SceneDataSource configured, bool isHeadset)
    {
        return isHeadset ? MRUK.SceneDataSource.Device : configured;
    }
}
