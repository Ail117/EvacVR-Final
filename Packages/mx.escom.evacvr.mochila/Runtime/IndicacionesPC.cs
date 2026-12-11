using TMPro;
using UnityEngine;

namespace EvacVR
{
    public sealed class IndicacionesPC : MonoBehaviour
    {
        [SerializeField] private ManosJugador manos;
        [SerializeField] private TMP_Text puntos;
        [SerializeField] private TMP_Text objetos;
        [SerializeField] private TMP_Text ayuda;

        private int utiles = -1;
        private int distractores = -1;

        private void LateUpdate()
        {
            Mochila bolsa = manos.Bolsa;
            if (utiles != bolsa.Utiles || distractores != bolsa.Distractores)
            {
                utiles = bolsa.Utiles;
                distractores = bolsa.Distractores;
                puntos.text = bolsa.Puntos + " puntos";
                objetos.text = "Útiles  " + utiles + "     ·     Distractores  " + distractores;
            }
            if (ayuda.text != manos.Indicacion) ayuda.text = manos.Indicacion;
        }
    }
}
