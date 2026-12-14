using UnityEngine;
using Unity.XR.CoreUtils;

namespace MiniGolfVR
{
    public sealed class MiniGolfRig : MonoBehaviour
    {
        [SerializeField] private Transform head;
        private XROrigin origin;

        private void Awake()
        {
            origin = GetComponent<XROrigin>();
            if (origin != null) origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        }

        public void MoverJuntoALaPelota(Vector3 lugar)
        {
            if (origin == null || head == null) return;
            // Movemos el espacio de juego, no la cámara que sigue al visor.
            origin.MoveCameraToWorldLocation(new Vector3(lugar.x, head.position.y, lugar.z));
        }
    }
}
