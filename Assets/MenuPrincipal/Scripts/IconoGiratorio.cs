using UnityEngine;

namespace Karli.MenuPrincipal
{
    /// <summary>Hace girar y flotar suavemente el ícono de cada juego en el menú.</summary>
    public class IconoGiratorio : MonoBehaviour
    {
        public float gradosPorSegundo = 35f;
        public float amplitud = 0.03f;
        public float velocidad = 1.5f;

        Vector3 posicionBase;
        float fase;

        void Start()
        {
            posicionBase = transform.localPosition;
            fase = Random.value * 10f;
        }

        void Update()
        {
            transform.Rotate(0f, gradosPorSegundo * Time.deltaTime, 0f, Space.World);
            transform.localPosition = posicionBase + Vector3.up * Mathf.Sin((Time.time + fase) * velocidad) * amplitud;
        }
    }
}
