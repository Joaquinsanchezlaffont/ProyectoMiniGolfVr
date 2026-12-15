using UnityEngine;

namespace MiniGolfVR
{
    [RequireComponent(typeof(Canvas))]
    public class PanelFrenteAlJugador : MonoBehaviour
    {
        private int cuadros;

        private void LateUpdate()
        {
            Camera camara = GetComponent<Canvas>().worldCamera;
            if (camara == null) return;
            Transform cabeza = camara.transform;
            Vector3 frente = Vector3.ProjectOnPlane(cabeza.forward, Vector3.up).normalized;
            if (frente.sqrMagnitude < 0.1f) frente = cabeza.forward;

            // Se acomoda frente al visor al cargar la escena y luego queda quieto
            // para que se pueda tocar el botón sin que se aleje de la mano.
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(cabeza.position + frente * 0.62f - Vector3.up * 0.12f,
                Quaternion.LookRotation(frente, Vector3.up));
            transform.localScale = Vector3.one * 0.00038f;
            cuadros++;
            if (cuadros >= 20) enabled = false;
        }
    }
}
