using UnityEngine;
using UnityEngine.SceneManagement;

namespace MiniGolfVR
{
    public sealed class MenuPrincipalController : MonoBehaviour
    {
        [SerializeField] private GameObject menu;
        [SerializeField] private ResultadosHoyo resultados;

        private void Start()
        {
            if (SesionMinigolf.Resultado == null) MostrarMenu();
            else
            {
                Mostrar(resultados.gameObject);
                resultados.Mostrar(SesionMinigolf.Resultado);
            }
        }

        public void JugarSolo() => AbrirPista();
        public void JugarDeVuelta() => AbrirPista();
        public void Volver() => SceneManager.LoadScene("Inicio");

        public void MostrarMenu()
        {
            SesionMinigolf.Resultado = null;
            Mostrar(menu);
        }

        private void Mostrar(GameObject pantalla)
        {
            menu.SetActive(pantalla == menu);
            resultados.gameObject.SetActive(pantalla == resultados.gameObject);
        }

        private void AbrirPista()
        {
            SesionMinigolf.Preparar(1);
            SceneManager.LoadScene("MinigolfVR");
        }
    }
}
