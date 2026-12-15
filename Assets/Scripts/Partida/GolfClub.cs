using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MiniGolfVR
{
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public sealed class GolfClub : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Collider strikingCollider;
        [SerializeField] private MiniGolfGame game;
        [SerializeField] private XRGrabInteractable grab;
        [SerializeField, Min(FuerzaDelGolpe.VelocidadMinima)] private float velocidadMaxima = 1.8f;

        public float Fuerza { get; private set; }
        private Transform jugador;
        private Vector3 posicionAnterior;
        private Vector3 cabezaAnterior;
        private Vector3 velocidad;
        private Vector3 velocidadSuavizada;
        private float ultimoAvance;
        private bool agarrado;
        private bool golpeDado;
        private float listoDesde;
        private XRSocketInteractor soporte;

        private void Awake()
        {
            if (head == null || strikingCollider == null || grab == null)
            {
                Debug.LogError("Revisá la cabeza, el collider y el agarre del palo.", this);
                enabled = false;
                return;
            }
            strikingCollider.enabled = false;
            cabezaAnterior = head.position;
        }

        private void LateUpdate()
        {
            bool hayMano = false;
            foreach (var interactor in grab.interactorsSelecting)
            {
                if (interactor is XRSocketInteractor socket) soporte = socket;
                else hayMano = true;
            }

            // El soporte guarda el palo al soltarlo, pero no debe sujetarlo junto con las manos.
            if (soporte != null)
            {
                if (hayMano && soporte.enabled) soporte.enabled = false;
                else if (!hayMano && !soporte.enabled) soporte.enabled = true;
            }

            MedirGolpe();
        }

        private void OnDisable()
        {
            if (soporte != null) soporte.enabled = true;
            if (strikingCollider != null) strikingCollider.enabled = false;
        }

        public void RecolocarCercaDe(Vector3 pelota, float lado)
        {
            // Si lo tiene en la mano, el palo acompaña al jugador al teletransportarse.
            foreach (var interactor in grab.interactorsSelecting)
                if (!(interactor is XRSocketInteractor)) return;

            strikingCollider.enabled = false;
            transform.SetPositionAndRotation(
                pelota + new Vector3(lado * 0.42f, 0.88f, -0.08f),
                Quaternion.identity);
            posicionAnterior = head.position;
            cabezaAnterior = head.position;
            Fuerza = 0f;
            velocidadSuavizada = Vector3.zero;
            ultimoAvance = 0f;
            golpeDado = false;
        }

        private void MedirGolpe()
        {
            Transform mano = null;
            int manos = 0;
            foreach (var interactor in grab.interactorsSelecting)
                if (!(interactor is XRSocketInteractor))
                {
                    if (mano == null) mano = interactor.transform.root;
                    manos++;
                }
            bool dosManos = manos >= 2;
            if (dosManos && !agarrado)
            {
                jugador = mano;
                posicionAnterior = jugador.InverseTransformPoint(head.position);
                cabezaAnterior = head.position;
                velocidadSuavizada = Vector3.zero;
                Fuerza = 0f;
                listoDesde = Time.time + 0.12f;
            }
            if (!dosManos) jugador = null;
            // Una mano puede mover el palo, pero el golpe necesita las dos.
            strikingCollider.enabled = dosManos && Time.time >= listoDesde;
            Vector3 posicionActual = jugador != null ? jugador.InverseTransformPoint(head.position) : head.position;
            Vector3 movimiento = posicionActual - posicionAnterior;
            // Caminar o teletransportarse con el palo no cuenta como un swing.
            velocidad = strikingCollider.enabled && agarrado && movimiento.sqrMagnitude < 0.35f * 0.35f
                ? Vector3.ProjectOnPlane(jugador.TransformDirection(movimiento / Mathf.Max(Time.deltaTime, 0.001f)), Vector3.up)
                : Vector3.zero;
            float suavizado = 1f - Mathf.Exp(-Time.deltaTime / 0.035f);
            velocidadSuavizada = Vector3.Lerp(velocidadSuavizada, velocidad, suavizado);
            bool avanzando = strikingCollider.enabled && game != null
                && game.PaloCercaDeLaPelota(cabezaAnterior, velocidad)
                && FuerzaDelGolpe.Medir(velocidad.magnitude, velocidadMaxima) > 0f;
            if (avanzando)
            {
                ultimoAvance = Time.time;
                // En un mismo swing no bajan las casillas por pequeñas variaciones del tracking.
                Fuerza = Mathf.Max(Fuerza, FuerzaDelGolpe.Medir(velocidadSuavizada.magnitude, velocidadMaxima));
            }
            else if (!dosManos || Time.time - ultimoAvance > 0.15f)
            {
                Fuerza = 0f;
                if (!dosManos) velocidadSuavizada = Vector3.zero;
            }
            if (!dosManos || Fuerza == 0f) golpeDado = false;
            // La cabeza puede atravesar la pelota entre dos pasos de física en VR.
            // Revisamos todo el recorrido del cuadro, además del trigger.
            if (!golpeDado && avanzando)
                golpeDado = game.TryStrikeCerca(cabezaAnterior, head.position, velocidad, Fuerza);
            posicionAnterior = posicionActual;
            cabezaAnterior = head.position;
            agarrado = dosManos;
        }

        private void OnTriggerEnter(Collider otro) => ProbarGolpe(otro);
        private void OnTriggerStay(Collider otro) => ProbarGolpe(otro);

        private void ProbarGolpe(Collider otro)
        {
            if (!agarrado || golpeDado || Fuerza <= 0f || game == null) return;
            if (otro.TryGetComponent(out GolfBall pelota))
                golpeDado = game.TryStrikeCerca(cabezaAnterior, head.position, velocidad, Fuerza);
        }
    }
}
