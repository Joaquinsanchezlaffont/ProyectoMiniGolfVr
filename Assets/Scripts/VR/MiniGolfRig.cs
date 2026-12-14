using UnityEngine;
using Unity.XR.CoreUtils;

namespace MiniGolfVR
{
    public sealed class MiniGolfRig : MonoBehaviour
    {
        [SerializeField] private Transform head;
        private XROrigin origin;
        private Bounds piso;
        private bool limitarPiso;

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

        public void LimitarAlPiso(Bounds limites)
        {
            piso = limites;
            limitarPiso = true;
        }

        private void LateUpdate()
        {
            if (!limitarPiso || origin == null || head == null) return;

            Vector3 lugar = head.position;
            lugar.x = Mathf.Clamp(lugar.x, piso.min.x + 0.35f, piso.max.x - 0.35f);
            lugar.z = Mathf.Clamp(lugar.z, piso.min.z + 0.35f, piso.max.z - 0.35f);
            if (lugar.y < piso.min.y - 0.1f) lugar.y = piso.max.y + 1.4f;

            if ((lugar - head.position).sqrMagnitude > 0.0001f)
                origin.MoveCameraToWorldLocation(lugar);
        }
    }
}
