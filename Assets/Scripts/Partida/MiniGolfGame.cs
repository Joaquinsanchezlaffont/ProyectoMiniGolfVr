using UnityEngine;
using UnityEngine.SceneManagement;

namespace MiniGolfVR
{
    public sealed class MiniGolfGame : MonoBehaviour
    {
        [SerializeField] private Transform tee;
        [SerializeField] private HoleCup cup;
        [SerializeField] private GolfBall ball;
        [SerializeField] private GolfClub palo;
        [SerializeField] private MiniGolfRig jugador;
        [SerializeField] private Collider piso;
        [SerializeField, Min(0.01f)] private float impulsoMaximo = 0.65f;

        private Vector3[] posiciones;
        private float tiempoQuieta;
        private double habilitarGolpe;
        private float fuerzaDelTiro;

        public PartidaHoyo Partida { get; private set; }
        public Vector3 InicioDelTiro => posiciones[Partida.Turno];
        public int GolpesRegistrados { get; private set; }
        public float FuerzaActual => palo != null && Partida != null && !Partida.TiroEnCurso ? palo.Fuerza : 0f;
        public float FuerzaUltimoGolpe => fuerzaDelTiro;
        private static double Ahora => Time.realtimeSinceStartupAsDouble;

        private void Start()
        {
            if (tee == null || cup == null || ball == null || palo == null || jugador == null || piso == null)
            {
                Debug.LogError("Falta asignar una referencia de la pista.", this);
                enabled = false;
                return;
            }
            Partida = new PartidaHoyo(SesionMinigolf.Jugadores, Ahora);
            jugador.LimitarAlPiso(piso.bounds);
            posiciones = new Vector3[Partida.Jugadores];
            for (int i = 0; i < posiciones.Length; i++) posiciones[i] = tee.position;

            // El mango sirve para agarrar el palo. La cabeza es la que golpea la pelota.
            Physics.IgnoreCollision(palo.GetComponent<CapsuleCollider>(), ball.GetComponent<SphereCollider>());
            PrepararTurno(false);
        }

        private void Update()
        {
            Partida.RevisarTiempo(Ahora);
            if (!Partida.Terminada) return;
            enabled = false;
            SesionMinigolf.Resultado = Partida;
            SceneManager.LoadScene("MenuPrincipal");
        }

        public bool TryStrike(GolfBall pelota, Vector3 direccion, float fuerza)
        {
            if (Partida == null || pelota != ball || Ahora < habilitarGolpe || fuerza <= 0) return false;
            direccion.y = 0;
            if (direccion.sqrMagnitude < 0.0001f || !Partida.AnotarGolpe(Ahora)) return false;

            fuerzaDelTiro = Mathf.Clamp01(fuerza);
            GolpesRegistrados++;
            ball.Golpear(direccion.normalized * (fuerzaDelTiro * impulsoMaximo));
            tiempoQuieta = 0f;
            return true;
        }

        public bool PaloCercaDeLaPelota(Vector3 cabeza, Vector3 direccion)
        {
            if (ball == null || Partida == null || Partida.TiroEnCurso) return false;
            Vector3 haciaPelota = ball.Body.position - cabeza;
            if (Mathf.Abs(haciaPelota.y) > 0.27f) return false;
            haciaPelota.y = 0f;
            if (haciaPelota.sqrMagnitude > 0.7f * 0.7f) return false;
            return Vector3.Dot(direccion, haciaPelota) > 0.01f;
        }

        public bool TryStrikeCerca(Vector3 desde, Vector3 hasta, Vector3 direccion, float fuerza)
        {
            if (ball == null || Partida == null || Partida.TiroEnCurso) return false;
            Vector3 recorrido = hasta - desde;
            float largoCuadrado = recorrido.sqrMagnitude;
            if (largoCuadrado < 0.000001f) return false;

            Vector3 centro = ball.Body.position;
            float paso = Mathf.Clamp01(Vector3.Dot(centro - desde, recorrido) / largoCuadrado);
            Vector3 puntoCercano = desde + recorrido * paso;
            float radioPelota = ball.GetComponent<SphereCollider>().radius * ball.transform.lossyScale.x;
            float alcanceCabeza = radioPelota + 0.15f;
            if ((puntoCercano - centro).sqrMagnitude > alcanceCabeza * alcanceCabeza) return false;

            // La bola sale hacia donde viaja el palo, con una pequeña corrección
            // desde el punto de impacto para que los golpes laterales se sientan naturales.
            Vector3 haciaPelota = Vector3.ProjectOnPlane(centro - desde, Vector3.up);
            direccion.y = 0f;
            if (Vector3.Dot(direccion, haciaPelota) <= 0.01f) return false;
            Vector3 normal = Vector3.ProjectOnPlane(centro - puntoCercano, Vector3.up);
            if (normal.sqrMagnitude < 0.0025f) normal = haciaPelota;
            Vector3 salida = direccion.normalized * 0.8f + normal.normalized * 0.2f;
            return TryStrike(ball, salida, fuerza);
        }

        private void FixedUpdate()
        {
            if (Partida == null || !Partida.TiroEnCurso) return;
            if (ball.Body.position.y < tee.position.y - 0.6f)
            {
                // Si sale de la pista conserva el golpe y vuelve a la posición anterior.
                CerrarTiro(false);
                return;
            }
            if (ball.Body.linearVelocity.sqrMagnitude > 0.01f)
            {
                tiempoQuieta = 0f;
                return;
            }

            tiempoQuieta += Time.fixedDeltaTime;
            if (tiempoQuieta < 0.3f) return;
            posiciones[Partida.Turno] = ball.Body.position;
            CerrarTiro(false);
        }

        public void BallEnteredCup(HoleCup hoyo, GolfBall pelota)
        {
            if (hoyo == cup && pelota == ball && Partida != null && Partida.TiroEnCurso)
                CerrarTiro(true);
        }

        private void CerrarTiro(bool entro)
        {
            Partida.CerrarTiro(entro, Ahora);
            if (!Partida.Terminada) PrepararTurno(true);
        }

        private void PrepararTurno(bool moverJugador)
        {
            ball.ResetAt(InicioDelTiro);
            tiempoQuieta = 0f;
            habilitarGolpe = Ahora + 0.45;
            if (!moverJugador) return;

            // La pista es angosta: elegir el lado que queda hacia el centro.
            Vector3 pelota = InicioDelTiro;
            float lado = pelota.x >= 0f ? -1f : 1f;
            Vector3 lugar = new Vector3(
                Mathf.Clamp(pelota.x + lado * 0.48f, -1f, 1f),
                0f,
                Mathf.Clamp(pelota.z - 0.16f, -3.15f, 3.15f));
            jugador.MoverJuntoALaPelota(lugar);
            palo.RecolocarCercaDe(pelota, lado);
        }
    }
}
