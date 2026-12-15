using UnityEngine;

namespace MiniGolfVR
{
    [RequireComponent(typeof(Canvas))]
    public class PanelFrenteAlJugador : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera camara = GetComponent<Canvas>().worldCamera;
            if (camara == null) return;
            Transform cabeza = camara.transform;

            // El menú viaja con el visor: si cambia la altura del tracking,
            // sigue frente a los ojos y queda a medio metro de las manos.
            if (transform.parent != cabeza) transform.SetParent(cabeza, false);
            transform.localPosition = new Vector3(0f, -0.06f, 0.5f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * 0.0004f;
            enabled = false;
        }
    }
}
