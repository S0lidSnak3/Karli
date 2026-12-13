using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.Calculo
{
    /// <summary>
    /// Pescado con un número (1 a 10). Se agarra con el grip y se avienta a la cubeta.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PezNumero : MonoBehaviour
    {
        [Range(1, 10)] public int numero = 1;

        [Tooltip("Si el pez cae por debajo de esta altura (al piso), regresa solo a su lugar.")]
        public float alturaMinima = 0.2f;
        public float segundosAntesDeRegresar = 1.5f;

        /// <summary>True cuando la cubeta ya lo contó (para no contarlo dos veces).</summary>
        public bool Procesado { get; set; }

        XRGrabInteractable grab;
        Rigidbody rb;
        Transform casa;
        float tiempoFuera;

        public XRGrabInteractable Grab => grab != null ? grab : (grab = GetComponent<XRGrabInteractable>());
        public Rigidbody Rb => rb != null ? rb : (rb = GetComponent<Rigidbody>());

        public void AsignarCasa(Transform lugar) => casa = lugar;

        /// <summary>Regresa el pez a su lugar en la mesa, quieto y listo para agarrarse.</summary>
        public void IrACasa(Transform lugar = null)
        {
            if (lugar != null) casa = lugar;
            Grab.enabled = false;
            Rb.isKinematic = true;
            if (casa != null) transform.SetPositionAndRotation(casa.position, casa.rotation);
            Physics.SyncTransforms();
            Rb.isKinematic = false;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Grab.enabled = true;
            Procesado = false;
            tiempoFuera = 0f;
        }

        void Update()
        {
            if (Grab.isSelected || casa == null || Procesado) { tiempoFuera = 0f; return; }

            bool perdido = transform.position.y < alturaMinima ||
                           Vector3.Distance(transform.position, casa.position) > 3f;
            if (perdido)
            {
                tiempoFuera += Time.deltaTime;
                if (tiempoFuera >= segundosAntesDeRegresar) IrACasa();
            }
            else tiempoFuera = 0f;
        }
    }
}
