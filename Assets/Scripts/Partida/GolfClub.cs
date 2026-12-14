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
        private Vector3 velocidad;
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
            if (soporte == null) return;
            if (hayMano && soporte.enabled) soporte.enabled = false;
            else if (!hayMano && !soporte.enabled) soporte.enabled = true;
        }

        private void OnDisable()
        {
            if (soporte != null) soporte.enabled = true;
        }

        public void RecolocarCercaDe(Vector3 pelota, float lado)
        {
            // Si lo tiene en la mano, el palo acompaña al jugador al teletransportarse.
            foreach (var interactor in grab.interactorsSelecting)
                if (!(interactor is XRSocketInteractor)) return;

            strikingCollider.enabled = false;
            transform.SetPositionAndRotation(
                pelota + new Vector3(lado * 0.55f, 0.75f, -0.08f),
                Quaternion.identity);
            posicionAnterior = head.position;
            Fuerza = 0f;
            golpeDado = false;
        }

        private void FixedUpdate()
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
                listoDesde = Time.fixedTime + 0.12f;
            }
            if (!dosManos) jugador = null;
            // Una mano puede mover el palo, pero el golpe necesita las dos.
            strikingCollider.enabled = dosManos && Time.fixedTime >= listoDesde;
            Vector3 posicionActual = jugador != null ? jugador.InverseTransformPoint(head.position) : head.position;
            Vector3 movimiento = posicionActual - posicionAnterior;
            // Caminar o teletransportarse con el palo no cuenta como un swing.
            velocidad = strikingCollider.enabled && agarrado && movimiento.sqrMagnitude < 0.25f * 0.25f
                ? Vector3.ProjectOnPlane(jugador.TransformDirection(movimiento / Time.fixedDeltaTime), Vector3.up)
                : Vector3.zero;
            Fuerza = FuerzaDelGolpe.Medir(velocidad.magnitude, velocidadMaxima);
            if (!dosManos || Fuerza == 0f) golpeDado = false;
            posicionAnterior = posicionActual;
            agarrado = dosManos;
        }

        private void OnTriggerEnter(Collider otro) => ProbarGolpe(otro);
        private void OnTriggerStay(Collider otro) => ProbarGolpe(otro);

        private void ProbarGolpe(Collider otro)
        {
            if (!agarrado || golpeDado || Fuerza <= 0f || game == null) return;
            if (otro.TryGetComponent(out GolfBall pelota))
                golpeDado = game.TryStrike(pelota, velocidad, Fuerza);
        }
    }
}
